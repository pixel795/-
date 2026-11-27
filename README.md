# LC Filter Designer (Windows)

An independent, local desktop LC filter design and analysis application. It is not affiliated with Marki Microwave and does not copy their source code or assets.

## Features

- Desktop UI using Python/Tkinter, with plots rendered by Matplotlib.
- Low-pass, high-pass, band-pass, and band-stop analog responses.
- Butterworth, Chebyshev Type I, elliptic, and Bessel response prototypes (SciPy analog prototypes).
- Configurable order, cutoff/band edges, ripple, stopband attenuation, and equal source/load impedance.
- Response plots for ideal transfer magnitude, phase, and group delay; calculated prototype LC ladder values for low-pass and high-pass Butterworth/Chebyshev-I designs.
- Export response samples as CSV and Touchstone S2P.

> Engineering note: S21 plots are the ideal normalized analog transfer response. The S11 curve and exported S2P are derived using a lossless complementary-magnitude approximation, not a full arbitrary-termination network solution. Values do not model parasitics, component Q, self-resonance, or layout. Bessel/elliptic and band-pass/band-stop component ladder synthesis is not yet implemented; the app reports this rather than inventing component values. Validate designs in an RF circuit simulator before fabrication.

## Run on Windows

1. Install Python 3.10+ and enable **Add Python to PATH**.
2. Open PowerShell in this folder.
3. Run:

   ```powershell
   py -m venv .venv
   .\.venv\Scripts\Activate.ps1
   python -m pip install --upgrade pip
   pip install -r requirements.txt
   python lc_filter_designer.py
   ```

If PowerShell blocks activation, run `.venv\Scripts\python.exe -m pip install -r requirements.txt` then `.venv\Scripts\python.exe lc_filter_designer.py`.

## Build a Windows executable

```powershell
pip install pyinstaller
pyinstaller --noconfirm --clean --windowed --name LCFilterDesigner lc_filter_designer.py
```

The executable is created under `dist\LCFilterDesigner\` (or as a single file if `--onefile` is added).
