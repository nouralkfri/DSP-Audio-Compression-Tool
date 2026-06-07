namespace WinFormsApp3
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            groupBox1 = new GroupBox();
            panel1 = new Panel();
            button2 = new Button();
            button1 = new Button();
            groupBox2 = new GroupBox();
            btnPause = new Button();
            button4 = new Button();
            btnCancel = new Button();
            btnDecompresss = new Button();
            button3 = new Button();
            btnCompress = new Button();
            groupBox3 = new GroupBox();
            label6 = new Label();
            label5 = new Label();
            label4 = new Label();
            label3 = new Label();
            label2 = new Label();
            label1 = new Label();
            cmbAlgorithms = new ComboBox();
            numQuantLevels = new NumericUpDown();
            progressBar1 = new ProgressBar();
            txtReport = new TextBox();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            groupBox3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numQuantLevels).BeginInit();
            SuspendLayout();
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(panel1);
            groupBox1.Controls.Add(button2);
            groupBox1.Controls.Add(button1);
            groupBox1.Location = new Point(12, 12);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(201, 230);
            groupBox1.TabIndex = 0;
            groupBox1.TabStop = false;
            groupBox1.Text = "File Controls";
            // 
            // panel1
            // 
            panel1.Location = new Point(6, 77);
            panel1.Name = "panel1";
            panel1.Size = new Size(189, 147);
            panel1.TabIndex = 2;
            // 
            // button2
            // 
            button2.Location = new Point(106, 26);
            button2.Name = "button2";
            button2.Size = new Size(94, 29);
            button2.TabIndex = 1;
            button2.Text = "♻️ Reset";
            button2.UseVisualStyleBackColor = true;
            button2.Click += btnClear_Click;
            // 
            // button1
            // 
            button1.Location = new Point(6, 26);
            button1.Name = "button1";
            button1.Size = new Size(94, 29);
            button1.TabIndex = 0;
            button1.Text = "📂 Browse";
            button1.UseVisualStyleBackColor = true;
            button1.Click += btnBrowse_Click;
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(btnPause);
            groupBox2.Controls.Add(button4);
            groupBox2.Controls.Add(btnCancel);
            groupBox2.Controls.Add(btnDecompresss);
            groupBox2.Controls.Add(button3);
            groupBox2.Controls.Add(btnCompress);
            groupBox2.Location = new Point(238, 7);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(250, 125);
            groupBox2.TabIndex = 1;
            groupBox2.TabStop = false;
            groupBox2.Text = "Audio Preview";
            // 
            // btnPause
            // 
            btnPause.Location = new Point(140, 90);
            btnPause.Name = "btnPause";
            btnPause.Size = new Size(94, 29);
            btnPause.TabIndex = 9;
            btnPause.Text = "Unpause";
            btnPause.UseVisualStyleBackColor = true;
            btnPause.Click += btnPause_Click1;
            // 
            // button4
            // 
            button4.Location = new Point(20, 54);
            button4.Name = "button4";
            button4.Size = new Size(94, 29);
            button4.TabIndex = 1;
            button4.Text = "⏹️ Stop";
            button4.UseVisualStyleBackColor = true;
            button4.Click += btnStop_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(20, 90);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(94, 29);
            btnCancel.TabIndex = 8;
            btnCancel.Text = "❌ Cancel";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += btnCancel_Click;
            // 
            // btnDecompresss
            // 
            btnDecompresss.Location = new Point(128, 58);
            btnDecompresss.Name = "btnDecompresss";
            btnDecompresss.Size = new Size(106, 29);
            btnDecompresss.TabIndex = 6;
            btnDecompresss.Text = "Decompress";
            btnDecompresss.UseVisualStyleBackColor = true;
            // 
            // button3
            // 
            button3.Location = new Point(20, 23);
            button3.Name = "button3";
            button3.Size = new Size(94, 29);
            button3.TabIndex = 0;
            button3.Text = "▶️ Play";
            button3.UseVisualStyleBackColor = true;
            button3.Click += btnPlay_Click;
            // 
            // btnCompress
            // 
            btnCompress.Location = new Point(128, 23);
            btnCompress.Name = "btnCompress";
            btnCompress.Size = new Size(106, 29);
            btnCompress.TabIndex = 5;
            btnCompress.Text = "Compress";
            btnCompress.UseVisualStyleBackColor = true;
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(label6);
            groupBox3.Controls.Add(label5);
            groupBox3.Controls.Add(label4);
            groupBox3.Controls.Add(label3);
            groupBox3.Controls.Add(label2);
            groupBox3.Controls.Add(label1);
            groupBox3.Location = new Point(517, 24);
            groupBox3.Name = "groupBox3";
            groupBox3.Size = new Size(261, 175);
            groupBox3.TabIndex = 2;
            groupBox3.TabStop = false;
            groupBox3.Text = "Audio Properties";
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new Point(15, 135);
            label6.Name = "label6";
            label6.Size = new Size(84, 20);
            label6.TabIndex = 5;
            label6.Text = "Encoding: -";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(15, 110);
            label5.Name = "label5";
            label5.Size = new Size(74, 20);
            label5.TabIndex = 4;
            label5.Text = "Bit Rate: -";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(15, 88);
            label4.Name = "label4";
            label4.Size = new Size(81, 20);
            label4.TabIndex = 3;
            label4.Text = "Channels: -";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(15, 66);
            label3.Name = "label3";
            label3.Size = new Size(106, 20);
            label3.TabIndex = 2;
            label3.Text = "Sample Rate: -";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(15, 44);
            label2.Name = "label2";
            label2.Size = new Size(80, 20);
            label2.TabIndex = 1;
            label2.Text = "Duration: -";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(15, 22);
            label1.Name = "label1";
            label1.Size = new Size(76, 20);
            label1.TabIndex = 0;
            label1.Text = "File Size: -";
            // 
            // cmbAlgorithms
            // 
            cmbAlgorithms.FormattingEnabled = true;
            cmbAlgorithms.Items.AddRange(new object[] { "Nonlinear Quantization (μ-Law)", "Delta Modulation (DM)", "Adaptive Delta Modulation (ADM)", "Differential Pulse Code Modulation (DPCM) ", "Predictive Differential Coding (PDC)" });
            cmbAlgorithms.Location = new Point(242, 173);
            cmbAlgorithms.Name = "cmbAlgorithms";
            cmbAlgorithms.Size = new Size(230, 28);
            cmbAlgorithms.TabIndex = 3;
            // 
            // numQuantLevels
            // 
            numQuantLevels.Increment = new decimal(new int[] { 100, 0, 0, 0 });
            numQuantLevels.Location = new Point(242, 243);
            numQuantLevels.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            numQuantLevels.Minimum = new decimal(new int[] { 100, 0, 0, 0 });
            numQuantLevels.Name = "numQuantLevels";
            numQuantLevels.Size = new Size(230, 27);
            numQuantLevels.TabIndex = 4;
            numQuantLevels.Value = new decimal(new int[] { 500, 0, 0, 0 });
            // 
            // progressBar1
            // 
            progressBar1.Location = new Point(238, 138);
            progressBar1.Name = "progressBar1";
            progressBar1.Size = new Size(250, 29);
            progressBar1.TabIndex = 7;
            // 
            // txtReport
            // 
            txtReport.Location = new Point(18, 276);
            txtReport.Multiline = true;
            txtReport.Name = "txtReport";
            txtReport.ScrollBars = ScrollBars.Vertical;
            txtReport.Size = new Size(470, 176);
            txtReport.TabIndex = 9;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(txtReport);
            Controls.Add(progressBar1);
            Controls.Add(numQuantLevels);
            Controls.Add(cmbAlgorithms);
            Controls.Add(groupBox3);
            Controls.Add(groupBox2);
            Controls.Add(groupBox1);
            Name = "Form1";
            Text = "Audio Compression Tool";
            groupBox1.ResumeLayout(false);
            groupBox2.ResumeLayout(false);
            groupBox3.ResumeLayout(false);
            groupBox3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numQuantLevels).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private GroupBox groupBox1;
        private Button button2;
        private Button button1;
        private Panel panel1;
        private GroupBox groupBox2;
        private Button button4;
        private Button button3;
        private GroupBox groupBox3;
        private Label label6;
        private Label label5;
        private Label label4;
        private Label label3;
        private Label label2;
        private Label label1;
        private ComboBox cmbAlgorithms;
        private NumericUpDown numQuantLevels;
        private Button btnCompress;
        private Button btnDecompresss;
        private ProgressBar progressBar1;
        private Button btnCancel;
        private TextBox txtReport;
        private Button btnPause;
    }
}