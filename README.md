# LC Filter Designer — Windows C# desktop app

This repository now includes a native WPF desktop application in `src/LcFilterDesigner`. It has no third-party NuGet dependencies. The published Windows x64 executable bundles the .NET runtime and runs without an internet connection.

## Build the offline-ready EXE

Install the .NET 8 SDK on the build machine, open PowerShell in this repository, then run:

```powershell
.\publish-windows.ps1
```

The self-contained single-file app is written to `publish\win-x64\LCFilterDesigner.exe`. It runs offline on 64-bit Windows 10/11 and does not require Python, SciPy, or a separately installed .NET runtime. The build machine needs the .NET SDK; the target PC does not. The executable is Windows-specific and must be built on a machine with the .NET SDK and the Windows targeting packs available. If Windows Defender SmartScreen warns, the unsigned app can be allowed via the normal Windows confirmation flow.

## Current functions

- Local WPF interface; all computation is on-device.
- Low-pass, high-pass, band-pass, and band-stop analog responses.
- Butterworth and Chebyshev Type I responses, orders 1–20.
- Passband ripple, cutoff/band edges, and equal source/load impedance parameters.
- Ideal response plots for S21, approximate S11, phase, and group delay.
- LC ladder values for low-pass/high-pass Butterworth and Chebyshev-I prototypes.
- CSV and Touchstone S2P export.

## Important engineering limitations

This is an independent implementation and is not affiliated with Marki Microwave. The plots are ideal analog transfer responses. S11 and Touchstone export use a complementary magnitude approximation and do **not** represent a rigorously synthesized two-port circuit. Component Q, parasitics, self-resonance, layout, and arbitrary unequal source/load impedances are not modeled. Band-pass/band-stop LC ladder synthesis and elliptic/Bessel responses are not implemented in this C# version; the UI exposes only implemented Butterworth/Chebyshev I prototypes. Validate any design with a circuit simulator and component models before fabrication.

The previous Python prototype (`lc_filter_designer.py`) is retained as a legacy reference; the C# WPF project is the Windows application going forward.
