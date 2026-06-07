# 🎵 Real-Time Audio Compression & Spectral Analysis Tool

An advanced .NET Windows Forms application designed for processing, compressing, and analyzing audio signals (WAV files) in real-time. This project implements multiple classic and modern quantization and differential compression algorithms while providing a real-time performance benchmark and post-decompression Fourier spectral analysis.

## ✨ Key Features
* **Multi-Algorithm Support:** Implements DPCM, Delta Modulation (DM), Adaptive Delta Modulation (ADM), and Nonlinear $\mu$-Law Quantization.
* **Real-Time Performance Plotting:** Live updates showing space-saving ratios (%) and processing throughput (KB/s) utilizing `OxyPlot`.
* **Advanced Spectral Analysis:** Fast Fourier Transform (FFT) analysis mapped directly into the frequency domain post-decompression to analyze audio magnitude spectrum up to 4000 Hz.
* **Smart Playback Controls:** Fully-featured audio player containing Play, Stop, and a custom **Smart Resume / Unpause** capability that remembers the exact audio frame position across different playback states.
* **Drag & Drop Workspace:** Supports seamless file importing by dragging audio files directly into the application window.

## ⚙️ Core Architecture & Math Summary
1. **Adaptive Delta Modulation (ADM):** Dynamically resizes the quantization step size (multiplied or divided by $1.5$) based on bit history to prevent slope overload distortion and minimize granular noise.
2. **Frequency Mapping (FFT):** Normalizes 16-bit PCM binary samples into floating-point range $[-1.0, 1.0]$, applies a forward discrete Fourier transform (`Fourier.Forward`), and computes the complex absolute value (`Magnitude`) to isolate specific tone components.

## 🛠️ Dependencies & Libraries
The project leverages the following professional audio and numerical packages via NuGet:
* **NAudio:** For robust low-level audio stream parsing and device playback management.
* **MathNet.Numerics:** Provides heavy-duty, optimized implementations of the Fast Fourier Transform (FFT).
* **OxyPlot.WindowsForms:** Handles high-performance, dynamic real-time graphics rendering for both line series and summaries.

## 🚀 How to Run & Build
1. Clone or download this repository to your local machine.
2. Open the solution file (`WinFormsApp3.sln`) inside **Visual Studio 2022**.
3. Press **`F5`** or click the **Start** button. Visual Studio will automatically restore all NuGet dependencies (`NAudio`, `MathNet.Numerics`, `OxyPlot`) during the build sequence.

## 📊 Application Preview
![Application Execution Interface](screenshot.png)

---
*Developed as an academic project for Multimedia Systems and Audio Signal Processing Engineering (2026).*
