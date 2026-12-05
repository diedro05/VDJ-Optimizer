# VDJ Optimizer v1.0

![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0078D6?logo=windows)
![.NET](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?logo=dotnet)
![Release](https://img.shields.io/badge/Release-v1.0-E11D48)
![License](https://img.shields.io/badge/License-MIT-10B981)

Native Windows performance utility built with **.NET 8 (WPF)** to safely manage `settings.xml` profiles, optimize Stems & audio engine parameters, and enforce CPU thread affinity and Windows process priority for **VirtualDJ**.

---
<img width="2560" height="1440" alt="screenshot" src="https://github.com/user-attachments/assets/4ae81cdb-75b6-43af-9265-6abeef7f0fbb" />

## Key Features

- **Safe `settings.xml` Profile Management**: Applies curated performance presets (*Live / Zero Spikes*, *Balanced / Stream*, *Batch Preparation*, *Maximum Quality*, or user-defined custom profiles) without touching audio device routing or MIDI controller mappings, creating timestamped backups before every write.
- **Stems & DSP Optimization**: Fine-tunes real-time Stems separation (`Prepared`, `Automatic`, `Disabled`), GPU acceleration, disk caching, track loading priority, RAM preload limits, and automatic tag/cover fetching.
- **Background Process Watcher (`AutoEnforceService`)**: Monitors `virtualdj.exe` in real time and automatically enforces the configured logical CPU thread affinity and Windows process priority, with system tray support (`--tray`) and one-click desktop shortcut launcher (`--launch`).
- **Hardware Profiler**: Detects CPU thread count, physical/available RAM, dedicated vs. integrated GPU, and form factor (desktop vs. laptop) to recommend the safest profile.
- **Bilingual UI (`🌐 EN` / `🌐 ES`)**: Defaults to **English** on first launch with instant one-click switching between English and Spanish.
- **Built-in GitHub Auto-Updater**: Checks [`diedro05/VDJ-Optimizer`](https://github.com/diedro05/VDJ-Optimizer/releases) on startup or on demand, downloading and installing new releases with a single click.

---

## Download & Usage

1. Go to the [**Releases**](https://github.com/diedro05/VDJ-Optimizer/releases/latest) page.
2. Download **`VDJOptimizer.exe`** (standalone self-contained Windows 10/11 x64 executable — no .NET runtime installation required).
3. Double-click `VDJOptimizer.exe` to run.
> **Note on Windows SmartScreen:** Because `VDJOptimizer.exe` is an independent open-source binary without a commercial code-signing certificate, Windows Defender SmartScreen may display a *"Windows protected your PC"* prompt on first launch. Click **More info** → **Run anyway** to proceed.
---

## Build from Source

### Requirements
- Windows 10 / 11 (x64)
- [.NET 8.0 SDK (x64)](https://dotnet.microsoft.com/download/dotnet/8.0)

### Build Instructions
Run **`build_exe.bat`** or execute the following command in your terminal:

```bash
dotnet publish "VDJOptimizer.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "Build_v1.0"
```

The standalone executable will be generated at `Build_v1.0\VDJOptimizer.exe`.
