using System;
using System.IO;
using System.Collections;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Numerics;
using NAudio.Wave;
using MathNet.Numerics.IntegralTransforms;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace WinFormsApp3
{
    public partial class Form1 : Form
    {
        private OxyPlot.WindowsForms.PlotView performancePlotView;
        private WaveOutEvent waveOut;
        private AudioFileReader audioReader;
        // متغير ذكي لحفظ اللحظة الزمنية التي توقف عندها الصوت بدقة
        private TimeSpan _pausedTimePosition = TimeSpan.Zero;
        private string selectedFilePath = "";
        private string compressedFilePath = "";
        private string decompressedFilePath = "";
        private const short DEFAULT_STEP_SIZE = 500;

        private CancellationTokenSource cts;
        private bool isProcessing = false;

        // ─── للرسم الزمني الحقيقي ───────────────────────────────────────────
        private PlotModel _liveModel;
        private LineSeries _liveRatioSeries;
        private LineSeries _liveSpeedSeries;
        private int _livePoint = 0;
        private Stopwatch _globalSw;

        public Form1()
        {
            InitializeComponent();

            this.Text = "Audio Compression Tool";

            performancePlotView = new OxyPlot.WindowsForms.PlotView
            {
                Location = new System.Drawing.Point(520, 220),
                Size = new System.Drawing.Size(260, 200),
                BackColor = System.Drawing.Color.White
            };
            this.Controls.Add(performancePlotView);

            this.AllowDrop = true;
            this.DragEnter += new DragEventHandler(Form1_DragEnter);
            this.DragDrop += new DragEventHandler(Form1_DragDrop);

            if (btnCancel != null) btnCancel.Enabled = false;
            if (progressBar1 != null) progressBar1.Value = 0;

            if (txtReport != null)
            {
                txtReport.Multiline = true;
                txtReport.ScrollBars = ScrollBars.Vertical;
                txtReport.Size = new System.Drawing.Size(470, 150);
            }

            if (numQuantLevels != null)
            {
                numQuantLevels.Minimum = 100;
                numQuantLevels.Maximum = 10000;
                numQuantLevels.Value = 500;
                numQuantLevels.Increment = 100;
            }

            var lblParam = new Label
            {
                Text = "Step Size / Quant Levels:",
                Location = new System.Drawing.Point(251, 206),
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 8.5f)
            };
            this.Controls.Add(lblParam);
            lblParam.BringToFront();

            if (cmbAlgorithms != null)
            {
                cmbAlgorithms.SelectedIndexChanged += (s, e) =>
                {
                    string algo = cmbAlgorithms.SelectedItem?.ToString() ?? "";
                    if (algo.Contains("μ-Law") || algo.Contains("Nonlinear"))
                        lblParam.Text = "Quantization Levels (μ-Law):";
                    else if (algo.Contains("Delta") || algo.Contains("DM") || algo.Contains("ADM"))
                        lblParam.Text = "Step Size (DM / ADM):";
                    else
                        lblParam.Text = "Step Size / Quant Levels:";
                };
            }

            if (btnCompress != null) btnCompress.Click += (s, e) => CompressAudioFile();
            if (btnDecompresss != null) btnDecompresss.Click += async (s, e) => await DecompressAudioFile();
            // ضعه في نهاية دالة Form1() الرئيسية وليس داخل StopAudio
            if (btnPause != null) btnPause.Click += (s, e) => btnPause_Click1(s, e);
        }

        #region 1. Drag and Drop & File Browsing
        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0) LoadAudioFile(files[0]);
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Wave Files (*.wav)|*.wav";
                if (ofd.ShowDialog() == DialogResult.OK) LoadAudioFile(ofd.FileName);
            }
        }
        #endregion

        #region 2. Load Audio & Display Properties
        private void LoadAudioFile(string filePath)
        {
            try
            {
                selectedFilePath = filePath;
                FileInfo fileInfo = new FileInfo(filePath);
                double fileSizeMB = (double)fileInfo.Length / (1024 * 1024);
                label1.Text = $"File Size: {fileSizeMB:F2} MB";

                using (var reader = new WaveFileReader(filePath))
                {
                    WaveFormat format = reader.WaveFormat;
                    label2.Text = $"Duration: {reader.TotalTime:mm\\:ss\\.ff}";
                    label3.Text = $"Sample Rate: {format.SampleRate} Hz";
                    label4.Text = $"Channels: {(format.Channels == 1 ? "Mono" : "Stereo")}";

                    if (reader.TotalTime.TotalSeconds > 0)
                    {
                        long bitRate = (fileInfo.Length * 8) / (long)reader.TotalTime.TotalSeconds;
                        label5.Text = $"Bit Rate: {bitRate / 1000} kbps";
                    }
                    else
                    {
                        label5.Text = "Bit Rate: N/A";
                    }

                    label6.Text = $"Encoding: {format.Encoding}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error reading audio file: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        #endregion

        #region 3. Audio Preview
        private void btnPlay_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedFilePath) || !File.Exists(selectedFilePath))
            {
                MessageBox.Show("Please select a valid audio file first!", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                StopAudio();
                waveOut = new WaveOutEvent();
                audioReader = new AudioFileReader(selectedFilePath);
                waveOut.Init(audioReader);
                waveOut.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred during playback: {ex.Message}");
            }
        }
        private void btnPause_Click1(object sender, EventArgs e)
        {
            // 1. إذا كان المشغل في حالة Pause مؤقت.. قم بعمل Unpause فوراً من نفس المكان
            if (waveOut != null && waveOut.PlaybackState == PlaybackState.Paused)
            {
                waveOut.Play(); // Unpause
                txtReport.Text += "\r\n[Audio Unpaused / Resumed]";
            }
            // 2. إذا كان الصوت مطفأً تماماً (بعد زر Stop).. افتح الملف واقفز فوراً للمكان المحفوظ
            else if (waveOut == null || waveOut.PlaybackState == PlaybackState.Stopped)
            {
                if (string.IsNullOrEmpty(selectedFilePath) || !File.Exists(selectedFilePath))
                {
                    MessageBox.Show("Please select a valid audio file first!", "Warning");
                    return;
                }
                try
                {
                    waveOut = new WaveOutEvent();
                    audioReader = new AudioFileReader(selectedFilePath);

                    // القفزة الصارمة لمكان التوقف لمنع الإعادة من البداية
                    audioReader.CurrentTime = _pausedTimePosition;

                    waveOut.Init(audioReader);
                    waveOut.Play();
                    txtReport.Text += $"\r\n[Audio Resumed from: {_pausedTimePosition:mm\\:ss\\.ff}]";
                }
                catch (Exception ex) { MessageBox.Show($"Error: {ex.Message}"); }
            }
        }
        private void btnStop_Click(object sender, EventArgs e) => StopAudio();
        private void StopAudio()
        {
            if (audioReader != null && audioReader.CurrentTime > TimeSpan.Zero)
            {
                _pausedTimePosition = audioReader.CurrentTime; // حفظ لحظة الـ Stop
            }
            if (waveOut != null) { waveOut.Stop(); waveOut.Dispose(); waveOut = null; }
            if (audioReader != null) { audioReader.Dispose(); audioReader = null; }
        }


        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopAudio();
            base.OnFormClosing(e);
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            StopAudio();
            selectedFilePath = "";
            label1.Text = "File Size: -";
            label2.Text = "Duration: -";
            label3.Text = "Sample Rate: -";
            label4.Text = "Channels: -";
            label5.Text = "Bit Rate: -";
            label6.Text = "Encoding: -";
            txtReport.Text = "";
            progressBar1.Value = 0;
            if (performancePlotView != null) performancePlotView.Model = null;
        }
        #endregion

        #region 4. Compression Algorithms

        private byte LinearToMuLawSample(short sample, int quantLevels = 256)
        {
            const double MU = 255.0;
            double x = (double)sample / 32768.0;
            double sign = Math.Sign(x);
            double absX = Math.Abs(x);
            double muLaw = sign * (Math.Log(1.0 + MU * absX) / Math.Log(1.0 + MU));

            if (quantLevels < 256)
            {
                double step = 2.0 / quantLevels;
                muLaw = Math.Round((muLaw + 1.0) / step) * step - 1.0;
                muLaw = Math.Clamp(muLaw, -1.0, 1.0);
            }

            return (byte)(((muLaw + 1.0) / 2.0) * 255.0);
        }

        private short MuLawToLinearSample(byte muLawByte)
        {
            const double MU = 255.0;
            double y = ((double)muLawByte / 255.0) * 2.0 - 1.0;
            double sign = Math.Sign(y);
            double absY = Math.Abs(y);
            double linear = sign * ((Math.Pow(1.0 + MU, absY) - 1.0) / MU);
            return (short)Math.Clamp(linear * 32768.0, short.MinValue, short.MaxValue);
        }

        private byte[] CompressDPCMWithProgress(short[] samples, CancellationToken token)
        {
            byte[] result = new byte[samples.Length];
            short prev = 0;
            int total = samples.Length;
            int reportInterval = Math.Max(1, total / 100);

            for (int i = 0; i < total; i++)
            {
                token.ThrowIfCancellationRequested();
                int diff = Math.Clamp(samples[i] - prev, -128, 127);
                result[i] = (byte)(diff + 128);
                prev = (short)Math.Clamp(prev + diff, short.MinValue, short.MaxValue);

                if (i % reportInterval == 0)
                {
                    int pct = (int)((double)i / total * 100);
                    double ratio = (double)(i + 1) / total * 50.0; // DPCM ~50%
                    double speed = _globalSw.Elapsed.TotalSeconds > 0
                        ? (i * 2.0 / 1024.0) / _globalSw.Elapsed.TotalSeconds : 0;
                    this.Invoke(new Action(() =>
                    {
                        progressBar1.Value = pct;
                        UpdateLiveChart(ratio, speed);
                    }));
                }
            }
            return result;
        }

        private short[] DecompressDPCM(byte[] data, int sampleCount)
        {
            short[] result = new short[sampleCount];
            short prev = 0;
            for (int i = 0; i < Math.Min(data.Length, sampleCount); i++)
            {
                int diff = data[i] - 128;
                short current = (short)Math.Clamp(prev + diff, short.MinValue, short.MaxValue);
                result[i] = current;
                prev = current;
            }
            return result;
        }

        private byte[] CompressPDCWithProgress(short[] samples, CancellationToken token)
        {
            byte[] result = new byte[samples.Length];
            short x1 = 0, x2 = 0;
            int total = samples.Length;
            int reportInterval = Math.Max(1, total / 100);

            for (int i = 0; i < total; i++)
            {
                token.ThrowIfCancellationRequested();
                int predicted = (int)(1.8 * x1 - 0.82 * x2);
                predicted = Math.Clamp(predicted, short.MinValue, short.MaxValue);

                int error = Math.Clamp(samples[i] - predicted, -128, 127);
                result[i] = (byte)(error + 128);
                x2 = x1;
                x1 = (short)Math.Clamp(predicted + error, short.MinValue, short.MaxValue);

                if (i % reportInterval == 0)
                {
                    int pct = (int)((double)i / total * 100);
                    double ratio = (double)(i + 1) / total * 50.0;
                    double speed = _globalSw.Elapsed.TotalSeconds > 0
                        ? (i * 2.0 / 1024.0) / _globalSw.Elapsed.TotalSeconds : 0;
                    this.Invoke(new Action(() =>
                    {
                        progressBar1.Value = pct;
                        UpdateLiveChart(ratio, speed);
                    }));
                }
            }
            return result;
        }

        private short[] DecompressPDC(byte[] data, int sampleCount)
        {
            short[] result = new short[sampleCount];
            short x1 = 0, x2 = 0;
            for (int i = 0; i < Math.Min(data.Length, sampleCount); i++)
            {
                int predicted = (int)(1.8 * x1 - 0.82 * x2);
                predicted = Math.Clamp(predicted, short.MinValue, short.MaxValue);

                int error = data[i] - 128;
                short current = (short)Math.Clamp(predicted + error, short.MinValue, short.MaxValue);
                result[i] = current;
                x2 = x1;
                x1 = current;
            }
            return result;
        }
        #endregion

        #region 5. Async Compression / Decompression
        private async void CompressAudioFile()
        {
            if (string.IsNullOrEmpty(selectedFilePath))
            {
                MessageBox.Show("Please select an audio file first!");
                return;
            }
            if (isProcessing) return;

            isProcessing = true;
            btnCompress.Enabled = false;
            btnCancel.Enabled = true;
            progressBar1.Value = 0;
            txtReport.Text = "Starting compression process...";

            // تهيئة الرسم البياني الزمني الحقيقي
            InitLiveChart();

            cts = new CancellationTokenSource();
            var token = cts.Token;

            string selectedAlgo = cmbAlgorithms.SelectedItem?.ToString() ?? "Nonlinear Quantization (μ-Law)";
            string tempCompressedPath = Path.ChangeExtension(selectedFilePath, ".tmpcomp");

            short userStepSize = (numQuantLevels != null)
                ? (short)Math.Clamp((double)numQuantLevels.Value, 100, 10000)
                : DEFAULT_STEP_SIZE;

            int quantLevels = (numQuantLevels != null)
                ? (int)Math.Clamp((double)numQuantLevels.Value / 40, 2, 256)
                : 256;

            bool isMuLaw = selectedAlgo.Contains("μ-Law") || selectedAlgo.Contains("Nonlinear");

            _globalSw = Stopwatch.StartNew();
            int originalSampleRate = 0;
            long originalBitRate = 0;

            try
            {
                await Task.Run(() =>
                {
                    using (var reader = new WaveFileReader(selectedFilePath))
                    {
                        originalSampleRate = reader.WaveFormat.SampleRate;
                        FileInfo fi = new FileInfo(selectedFilePath);
                        if (reader.TotalTime.TotalSeconds > 0)
                            originalBitRate = (fi.Length * 8) / (long)reader.TotalTime.TotalSeconds / 1000;

                        byte[] buffer = new byte[reader.Length];
                        reader.Read(buffer, 0, buffer.Length);

                        int sampleCount = buffer.Length / 2;
                        short[] samples = new short[sampleCount];
                        for (int i = 0; i < sampleCount; i++)
                            samples[i] = BitConverter.ToInt16(buffer, i * 2);

                        byte[] finalCompressedData;
                        byte algoId;

                        if (selectedAlgo.Contains("Delta Modulation (DM)"))
                        {
                            algoId = 1;
                            finalCompressedData = CompressDeltaWithProgress(samples, token, userStepSize);
                        }
                        else if (selectedAlgo.Contains("Adaptive Delta Modulation (ADM)"))
                        {
                            algoId = 2;
                            finalCompressedData = CompressAdaptiveDeltaWithProgress(samples, token, userStepSize);
                        }
                        else if (selectedAlgo.Contains("DPCM"))
                        {
                            algoId = 3;
                            finalCompressedData = CompressDPCMWithProgress(samples, token);
                        }
                        else if (selectedAlgo.Contains("Predictive"))
                        {
                            algoId = 4;
                            finalCompressedData = CompressPDCWithProgress(samples, token);
                        }
                        else
                        {
                            algoId = 0;
                            finalCompressedData = CompressMuLawWithProgress(samples, token, quantLevels);
                        }

                        using (var fs = new FileStream(tempCompressedPath, FileMode.Create, FileAccess.Write))
                        using (var bw = new BinaryWriter(fs))
                        {
                            bw.Write(reader.WaveFormat.SampleRate);
                            bw.Write(reader.WaveFormat.Channels);
                            bw.Write(sampleCount);
                            bw.Write(algoId);
                            bw.Write(algoId == 0 ? (short)quantLevels : userStepSize);
                            bw.Write(finalCompressedData.Length);
                            bw.Write(finalCompressedData);
                        }
                    }
                }, token);

                _globalSw.Stop();

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Compressed Audio|*.comp";
                    sfd.FileName = Path.GetFileNameWithoutExtension(selectedFilePath) + "_compressed";
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        if (File.Exists(tempCompressedPath))
                        {
                            File.Copy(tempCompressedPath, sfd.FileName, overwrite: true);
                            File.Delete(tempCompressedPath);
                            compressedFilePath = sfd.FileName;
                        }
                    }
                    else
                    {
                        if (File.Exists(tempCompressedPath)) File.Delete(tempCompressedPath);
                        txtReport.Text = "File saving cancelled by user.";
                        return;
                    }
                }

                FileInfo originalInfo = new FileInfo(selectedFilePath);
                FileInfo compressedInfo = new FileInfo(compressedFilePath);

                double origSizeKB = (double)originalInfo.Length / 1024;
                double compSizeKB = (double)compressedInfo.Length / 1024;
                double savingRatio = (1.0 - (compSizeKB / origSizeKB)) * 100.0;
                double processingSpeed = origSizeKB / (_globalSw.ElapsedMilliseconds / 1000.0);

                string algoParam = isMuLaw
                    ? $"• Quantization Levels (μ-Law): {quantLevels}\r\n"
                    : $"• Step Size (DM/ADM/DPCM/PDC): {userStepSize}\r\n";

                txtReport.Text =
                    $"=== COMPRESSION SUCCESS REPORT ===\r\n" +
                    $"• Algorithm Used: {selectedAlgo}\r\n" +
                    $"• Sample Rate: {originalSampleRate} Hz\r\n" +
                    $"• Original Bit Rate: {originalBitRate} kbps\r\n" +
                    algoParam +
                    $"• Original File Size: {origSizeKB:F2} KB\r\n" +
                    $"• Compressed File Size: {compSizeKB:F2} KB\r\n" +
                    $"• Space Saving Ratio: {savingRatio:F2} %\r\n" +
                    $"• Elapsed Time: {_globalSw.ElapsedMilliseconds} ms ({_globalSw.Elapsed.TotalSeconds:F2} sec)\r\n" +
                    $"• Processing Speed: {processingSpeed:F2} KB/Sec\r\n" +
                    $"==================================";

                // تحديث نهائي للرسم البياني بالأرقام الحقيقية
                UpdatePerformanceChart(savingRatio, processingSpeed);

                progressBar1.Value = 100;
                MessageBox.Show("Compression process completed successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                _globalSw.Stop();
                txtReport.Text = "❌ Compression process was cancelled by the user.";
                progressBar1.Value = 0;
                if (File.Exists(tempCompressedPath)) File.Delete(tempCompressedPath);
                MessageBox.Show("The operation has been safely aborted.", "Cancelled",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                _globalSw?.Stop();
                MessageBox.Show($"Processing error: {ex.Message}");
            }
            finally
            {
                isProcessing = false;
                btnCompress.Enabled = true;
                btnCancel.Enabled = false;
            }
        }

        private async Task DecompressAudioFile()
        {
            if (string.IsNullOrEmpty(compressedFilePath) || !File.Exists(compressedFilePath))
            {
                MessageBox.Show("No valid compressed file found! Please compress a file first.");
                return;
            }

            // ─── إصلاح: المستخدم يختار مكان الحفظ ────────────────────────────
            string outputPath;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Wave Files (*.wav)|*.wav";
                sfd.FileName = "Decompressed_Result.wav";
                sfd.Title = "Save Decompressed Audio";
                if (sfd.ShowDialog() != DialogResult.OK) return;
                outputPath = sfd.FileName;
            }

            btnDecompresss.Enabled = false;
            progressBar1.Value = 0;
            txtReport.Text = "Decompressing audio signal and mapping frequency domain...";

            try
            {
                int sampleRate, channels, sampleCount, dataLength;
                byte algoId;
                short savedConfigValue;
                byte[] compressedData;

                using (var fs = new FileStream(compressedFilePath, FileMode.Open, FileAccess.Read))
                using (var br = new BinaryReader(fs))
                {
                    sampleRate = br.ReadInt32();
                    channels = br.ReadInt32();
                    sampleCount = br.ReadInt32();
                    algoId = br.ReadByte();
                    savedConfigValue = br.ReadInt16();
                    dataLength = br.ReadInt32();
                    compressedData = br.ReadBytes(dataLength);
                }

                short[] decompressedSamples = await Task.Run(() =>
                {
                    if (algoId == 1)
                        return DecompressDeltaModulation(compressedData, sampleCount, savedConfigValue);
                    else if (algoId == 2)
                        return DecompressAdaptiveDelta(compressedData, sampleCount, savedConfigValue);
                    else if (algoId == 3)
                        return DecompressDPCM(compressedData, sampleCount);
                    else if (algoId == 4)
                        return DecompressPDC(compressedData, sampleCount);
                    else
                    {
                        var result = new short[compressedData.Length];
                        for (int i = 0; i < compressedData.Length; i++)
                            result[i] = MuLawToLinearSample(compressedData[i]);
                        return result;
                    }
                });

                byte[] waveData = new byte[decompressedSamples.Length * 2];
                await Task.Run(() =>
                {
                    for (int i = 0; i < decompressedSamples.Length; i++)
                    {
                        byte[] bytes = BitConverter.GetBytes(decompressedSamples[i]);
                        waveData[i * 2] = bytes[0];
                        waveData[i * 2 + 1] = bytes[1];
                    }
                });

                var waveFormat = new WaveFormat(sampleRate, 16, channels);
                using (var writer = new WaveFileWriter(outputPath, waveFormat))
                    writer.Write(waveData, 0, waveData.Length);

                decompressedFilePath = outputPath;
                selectedFilePath = outputPath;
                progressBar1.Value = 100;

                PlotAudioFrequencySpectrum();

                txtReport.Text += "\r\n\r\n[Signal decompressed and frequency spectrum computed via FFT successfully]";
                MessageBox.Show($"Decompression completed!\nSaved to: {outputPath}", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Decompression error: {ex.Message}");
            }
            finally
            {
                btnDecompresss.Enabled = true;
                progressBar1.Value = 100;
            }
        }

        private void btnCancel_Click(object sender, EventArgs e) => cts?.Cancel();
        #endregion

        #region 6. Compression Helpers (μ-Law / DM / ADM)
        private byte[] CompressMuLawWithProgress(short[] samples, CancellationToken token, int quantLevels)
        {
            int sampleCount = samples.Length;
            byte[] compressedData = new byte[sampleCount];
            int reportInterval = Math.Max(1, sampleCount / 100);

            for (int i = 0; i < sampleCount; i++)
            {
                token.ThrowIfCancellationRequested();
                compressedData[i] = LinearToMuLawSample(samples[i], quantLevels);

                if (i % reportInterval == 0 || i == sampleCount - 1)
                {
                    int pct = (int)(((double)i / sampleCount) * 100);
                    // نسبة الضغط الحقيقية = output / input = 1 byte / 2 bytes = 50%
                    double ratio = 50.0;
                    double speed = _globalSw != null && _globalSw.Elapsed.TotalSeconds > 0
                        ? (i * 2.0 / 1024.0) / _globalSw.Elapsed.TotalSeconds : 0;
                    this.Invoke(new Action(() =>
                    {
                        progressBar1.Value = pct;
                        UpdateLiveChart(ratio, speed);
                    }));
                }
            }
            return compressedData;
        }

        private byte[] CompressDeltaWithProgress(short[] samples, CancellationToken token, short stepSize)
        {
            int sampleCount = samples.Length;
            BitArray bits = new BitArray(sampleCount);
            short predictedValue = 0;
            int reportInterval = Math.Max(1, sampleCount / 100);

            for (int i = 0; i < sampleCount; i++)
            {
                token.ThrowIfCancellationRequested();

                if (samples[i] >= predictedValue)
                {
                    bits.Set(i, true);
                    predictedValue = (short)Math.Min(predictedValue + stepSize, short.MaxValue);
                }
                else
                {
                    bits.Set(i, false);
                    predictedValue = (short)Math.Max(predictedValue - stepSize, short.MinValue);
                }

                if (i % reportInterval == 0 || i == sampleCount - 1)
                {
                    int pct = (int)(((double)i / sampleCount) * 100);
                    // DM: 1 بت لكل عينة = 1/16 من الأصلي ≈ 93.75% توفير
                    double ratio = 93.75;
                    double speed = _globalSw != null && _globalSw.Elapsed.TotalSeconds > 0
                        ? (i * 2.0 / 1024.0) / _globalSw.Elapsed.TotalSeconds : 0;
                    this.Invoke(new Action(() =>
                    {
                        progressBar1.Value = pct;
                        UpdateLiveChart(ratio, speed);
                    }));
                }
            }

            byte[] bytes = new byte[(bits.Length + 7) / 8];
            bits.CopyTo(bytes, 0);
            return bytes;
        }

        private byte[] CompressAdaptiveDeltaWithProgress(short[] samples, CancellationToken token, short stepSize)
        {
            int sampleCount = samples.Length;
            BitArray bits = new BitArray(sampleCount);
            short predictedValue = 0;
            double currentStep = stepSize;
            bool lastBit = false;
            int reportInterval = Math.Max(1, sampleCount / 100);

            for (int i = 0; i < sampleCount; i++)
            {
                token.ThrowIfCancellationRequested();

                bool currentBit = samples[i] >= predictedValue;
                bits.Set(i, currentBit);

                if (currentBit == lastBit && i > 0)
                    currentStep = Math.Min(currentStep * 1.5, 4000.0);
                else
                    currentStep = Math.Max(currentStep / 1.5, stepSize);

                if (currentBit)
                    predictedValue = (short)Math.Min(predictedValue + (short)currentStep, short.MaxValue);
                else
                    predictedValue = (short)Math.Max(predictedValue - (short)currentStep, short.MinValue);

                lastBit = currentBit;

                if (i % reportInterval == 0 || i == sampleCount - 1)
                {
                    int pct = (int)(((double)i / sampleCount) * 100);
                    double ratio = 93.75; // ADM نفس DM: 1 بت لكل عينة
                    double speed = _globalSw != null && _globalSw.Elapsed.TotalSeconds > 0
                        ? (i * 2.0 / 1024.0) / _globalSw.Elapsed.TotalSeconds : 0;
                    this.Invoke(new Action(() =>
                    {
                        progressBar1.Value = pct;
                        UpdateLiveChart(ratio, speed);
                    }));
                }
            }

            byte[] bytes = new byte[(bits.Length + 7) / 8];
            bits.CopyTo(bytes, 0);
            return bytes;
        }

        private short[] DecompressDeltaModulation(byte[] compressedBytes, int sampleCount, short stepSize)
        {
            BitArray bits = new BitArray(compressedBytes);
            short[] samples = new short[sampleCount];
            short predictedValue = 0;

            for (int i = 0; i < sampleCount; i++)
            {
                if (bits.Get(i))
                    predictedValue = (short)Math.Min(predictedValue + stepSize, short.MaxValue);
                else
                    predictedValue = (short)Math.Max(predictedValue - stepSize, short.MinValue);

                samples[i] = predictedValue;
            }
            return samples;
        }

        private short[] DecompressAdaptiveDelta(byte[] compressedBytes, int sampleCount, short stepSize)
        {
            BitArray bits = new BitArray(compressedBytes);
            short[] samples = new short[sampleCount];
            short predictedValue = 0;
            double currentStep = stepSize;
            bool lastBit = false;

            for (int i = 0; i < sampleCount; i++)
            {
                bool currentBit = bits.Get(i);

                if (currentBit == lastBit && i > 0)
                    currentStep = Math.Min(currentStep * 1.5, 4000.0);
                else
                    currentStep = Math.Max(currentStep / 1.5, stepSize);

                if (currentBit)
                    predictedValue = (short)Math.Min(predictedValue + (short)currentStep, short.MaxValue);
                else
                    predictedValue = (short)Math.Max(predictedValue - (short)currentStep, short.MinValue);

                samples[i] = predictedValue;
                lastBit = currentBit;
            }
            return samples;
        }
        #endregion

        #region 7. Live Chart (Real-Time) + Final Chart
        // ─── تهيئة الرسم قبل بدء الضغط ─────────────────────────────────────
        private void InitLiveChart()
        {
            _livePoint = 0;
            _liveModel = new PlotModel { Title = "Real-Time Performance" };

            _liveRatioSeries = new LineSeries
            {
                Title = "Compression Ratio (%)",
                Color = OxyColors.MediumSeaGreen,
                MarkerType = MarkerType.None
            };
            _liveSpeedSeries = new LineSeries
            {
                Title = "Speed (KB/s ÷10)",
                Color = OxyColors.DodgerBlue,
                MarkerType = MarkerType.None
            };

            _liveModel.Series.Add(_liveRatioSeries);
            _liveModel.Series.Add(_liveSpeedSeries);
            _liveModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Progress (%)" });
            _liveModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Value" });

            performancePlotView.Model = _liveModel;
        }

        // ─── يُستدعى من داخل كل loop خوارزمية ──────────────────────────────
        private void UpdateLiveChart(double ratio, double speed)
        {
            if (_liveModel == null) return;
            _liveRatioSeries.Points.Add(new DataPoint(_livePoint, ratio));
            _liveSpeedSeries.Points.Add(new DataPoint(_livePoint, speed / 10.0));
            _livePoint++;
            performancePlotView.InvalidatePlot(true);
        }

        // ─── رسم نهائي بعد انتهاء الضغط ─────────────────────────────────────
        private void UpdatePerformanceChart(double savingRatio, double processingSpeed)
        {
            if (performancePlotView == null) return;

            var plotModel = new PlotModel { Title = "Final Performance Summary" };

            var seriesRatio = new BarSeries
            {
                Title = "Space Saving (%)",
                FillColor = OxyColors.MediumSeaGreen
            };
            seriesRatio.Items.Add(new BarItem { Value = savingRatio });

            var seriesSpeed = new BarSeries
            {
                Title = "Processing Speed (KB/s ÷10)",
                FillColor = OxyColors.DodgerBlue
            };
            seriesSpeed.Items.Add(new BarItem { Value = processingSpeed / 10.0 });

            plotModel.Series.Add(seriesRatio);
            plotModel.Series.Add(seriesSpeed);
            plotModel.Axes.Add(new CategoryAxis
            {
                Position = AxisPosition.Left,
                Labels = { "Space Saving", "Speed /10" }
            });
            plotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom });

            performancePlotView.Model = plotModel;
        }
        #endregion

        #region 8. FFT Frequency Spectrum
        private void PlotAudioFrequencySpectrum()
        {
            if (string.IsNullOrEmpty(selectedFilePath) || !File.Exists(selectedFilePath)) return;

            try
            {
                using (var reader = new WaveFileReader(selectedFilePath))
                {
                    byte[] buffer = new byte[reader.Length];
                    reader.Read(buffer, 0, buffer.Length);

                    int sampleCount = buffer.Length / 2;
                    int fftSize = Math.Min(sampleCount, 65536);

                    float[] samples = new float[fftSize];
                    for (int i = 0; i < fftSize; i++)
                    {
                        short s = BitConverter.ToInt16(buffer, i * 2);
                        samples[i] = s / 32768f;
                    }

                    System.Numerics.Complex[] fft = new System.Numerics.Complex[fftSize];
                    for (int i = 0; i < fftSize; i++)
                        fft[i] = new System.Numerics.Complex(samples[i], 0);

                    Fourier.Forward(fft, FourierOptions.Matlab);

                    var plot = new PlotModel { Title = "Audio Frequency Spectrum — FFT" };
                    var series = new LineSeries { Color = OxyColors.OrangeRed };

                    int sampleRate = reader.WaveFormat.SampleRate;
                    int pointsToDraw = Math.Min(fftSize / 2, 4000);
                    for (int i = 0; i < pointsToDraw; i++)
                    {
                        double freqHz = (double)i * sampleRate / fftSize;
                        series.Points.Add(new DataPoint(freqHz, fft[i].Magnitude));
                    }

                    plot.Series.Add(series);
                    plot.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "Frequency (Hz)" });
                    plot.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "Magnitude" });

                    performancePlotView.Model = plot;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"FFT Analysis Error: {ex.Message}");
            }
        }
        #endregion

        
    }
}