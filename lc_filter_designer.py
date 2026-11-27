"""Local LC filter design and analysis desktop application."""
from __future__ import annotations

import csv
import math
import tkinter as tk
from tkinter import filedialog, messagebox, ttk

import numpy as np
from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg
from matplotlib.figure import Figure
from scipy import signal


FILTER_TYPES = ("Low-pass", "High-pass", "Band-pass", "Band-stop")
PROTOTYPES = ("Butterworth", "Chebyshev I", "Elliptic", "Bessel")


def prototype_g(prototype: str, order: int, ripple_db: float) -> list[float]:
    """Normalized low-pass ladder g values for Butterworth/Chebyshev-I."""
    if prototype == "Butterworth":
        return [2.0 * math.sin((2 * k - 1) * math.pi / (2 * order))
                for k in range(1, order + 1)]
    if prototype != "Chebyshev I":
        raise ValueError("Ladder element synthesis is implemented only for Butterworth and Chebyshev I.")
    eps = math.sqrt(10 ** (ripple_db / 10) - 1)
    beta = math.asinh(1 / eps)
    gamma = math.sinh(beta / (2 * order))
    a = [math.sin((2 * k - 1) * math.pi / (2 * order)) for k in range(1, order + 1)]
    b = [gamma * gamma + math.sin(k * math.pi / order) ** 2 for k in range(1, order + 1)]
    g = [2 * a[0] / gamma]
    for k in range(1, order):
        g.append(4 * a[k - 1] * a[k] / (b[k - 1] * g[k - 1]))
    return g


def design_response(kind: str, prototype: str, order: int, f: np.ndarray,
                    f1: float, f2: float, ripple: float, attenuation: float):
    """Return the ideal analog transfer response evaluated at frequencies in Hz."""
    w = 2 * np.pi * f
    w1, w2 = 2 * np.pi * f1, 2 * np.pi * f2
    if prototype == "Butterworth":
        z, p, k = signal.butter(order, w1, btype="low", analog=True, output="zpk")
    elif prototype == "Chebyshev I":
        z, p, k = signal.cheby1(order, ripple, w1, btype="low", analog=True, output="zpk")
    elif prototype == "Elliptic":
        z, p, k = signal.ellip(order, ripple, attenuation, w1, btype="low", analog=True, output="zpk")
    else:
        z, p, k = signal.bessel(order, w1, btype="low", analog=True, norm="phase", output="zpk")

    if kind == "High-pass":
        z, p, k = signal.lp2hp_zpk(z, p, k, wo=w1)
    elif kind == "Band-pass":
        z, p, k = signal.lp2bp_zpk(z, p, k, wo=math.sqrt(w1 * w2), bw=w2 - w1)
    elif kind == "Band-stop":
        z, p, k = signal.lp2bs_zpk(z, p, k, wo=math.sqrt(w1 * w2), bw=w2 - w1)

    _, h = signal.freqs_zpk(z, p, k, worN=w)
    return h


def format_value(value: float, unit: str) -> str:
    scales = [(1e-12, "p"), (1e-9, "n"), (1e-6, "µ"), (1e-3, "m"), (1, "")]
    magnitude = abs(value)
    for scale, prefix in scales:
        if magnitude < scale * 1000 or scale == 1:
            return f"{value / scale:.6g} {prefix}{unit}"
    return f"{value:g} {unit}"


class LCFilterApp:
    def __init__(self, root: tk.Tk):
        self.root = root
        root.title("LC Filter Designer")
        root.geometry("1180x760")
        root.minsize(900, 600)
        self.data = None

        outer = ttk.Frame(root, padding=12)
        outer.pack(fill="both", expand=True)
        panel = ttk.Frame(outer, width=290)
        panel.pack(side="left", fill="y", padx=(0, 12))
        panel.pack_propagate(False)
        ttk.Label(panel, text="LC Filter Designer", font=("Segoe UI", 17, "bold")).pack(anchor="w", pady=(0, 12))

        self.vars = {
            "kind": tk.StringVar(value=FILTER_TYPES[0]),
            "prototype": tk.StringVar(value=PROTOTYPES[0]),
            "order": tk.StringVar(value="5"),
            "f1": tk.StringVar(value="100"),
            "f2": tk.StringVar(value="200"),
            "ripple": tk.StringVar(value="0.5"),
            "attenuation": tk.StringVar(value="40"),
            "impedance": tk.StringVar(value="50"),
        }
        fields = [
            ("Response", "kind", FILTER_TYPES),
            ("Prototype", "prototype", PROTOTYPES),
            ("Order (1–20)", "order", None),
            ("Cutoff / lower edge (MHz)", "f1", None),
            ("Upper edge (MHz), band filters", "f2", None),
            ("Passband ripple (dB)", "ripple", None),
            ("Stopband attenuation (dB)", "attenuation", None),
            ("Equal source/load impedance (Ω)", "impedance", None),
        ]
        for label, key, choices in fields:
            ttk.Label(panel, text=label).pack(anchor="w", pady=(5, 1))
            if choices:
                ttk.Combobox(panel, textvariable=self.vars[key], values=choices,
                             state="readonly").pack(fill="x")
            elif key == "order":
                ttk.Spinbox(panel, from_=1, to=20, textvariable=self.vars[key]).pack(fill="x")
            else:
                ttk.Entry(panel, textvariable=self.vars[key]).pack(fill="x")

        ttk.Button(panel, text="Calculate / Update", command=self.calculate).pack(fill="x", pady=(14, 5))
        ttk.Button(panel, text="Export CSV…", command=self.export_csv).pack(fill="x", pady=3)
        ttk.Button(panel, text="Export Touchstone S2P…", command=self.export_s2p).pack(fill="x", pady=3)
        self.info = tk.Text(panel, height=13, wrap="word", font=("Segoe UI", 9), state="disabled")
        self.info.pack(fill="both", expand=True, pady=(10, 0))

        plot_frame = ttk.Frame(outer)
        plot_frame.pack(side="right", fill="both", expand=True)
        self.fig = Figure(figsize=(8, 6), dpi=100, constrained_layout=True)
        self.ax_mag = self.fig.add_subplot(311)
        self.ax_phase = self.fig.add_subplot(312, sharex=self.ax_mag)
        self.ax_delay = self.fig.add_subplot(313, sharex=self.ax_mag)
        self.canvas = FigureCanvasTkAgg(self.fig, master=plot_frame)
        self.canvas.get_tk_widget().pack(fill="both", expand=True)
        self.calculate()

    def calculate(self):
        try:
            v = self.vars
            kind, proto = v["kind"].get(), v["prototype"].get()
            order = int(v["order"].get())
            f1, f2 = float(v["f1"].get()) * 1e6, float(v["f2"].get()) * 1e6
            ripple, attenuation = float(v["ripple"].get()), float(v["attenuation"].get())
            impedance = float(v["impedance"].get())
            if not 1 <= order <= 20 or f1 <= 0 or f2 <= 0 or impedance <= 0:
                raise ValueError("Order must be 1–20; frequencies and impedance must be positive.")
            if f2 <= f1:
                raise ValueError("Upper frequency must be greater than lower frequency.")
            if not 0 < ripple < 30 or not 0 < attenuation < 180:
                raise ValueError("Ripple must be 0–30 dB and stopband attenuation 0–180 dB.")
            if kind in ("Low-pass", "High-pass"):
                f2 = f1 * 2
            f = np.geomspace(max(f1 / 100, 1), f2 * 100, 1200)
            h = design_response(kind, proto, order, f, f1, f2, ripple, attenuation)
            mag = np.maximum(np.abs(h), 1e-12)
            s21_db = 20 * np.log10(mag)
            phase = np.unwrap(np.angle(h)) * 180 / np.pi
            omega = 2 * np.pi * f
            group_delay = -np.gradient(np.unwrap(np.angle(h)), omega) * 1e9
            # Lossless complementary approximation; not a full two-port network synthesis.
            s11_db = 20 * np.log10(np.maximum(np.sqrt(np.maximum(0, 1 - np.minimum(mag, 1) ** 2)), 1e-12))
            self.data = (f, s21_db, s11_db, phase, group_delay, kind, proto, order, f1, f2, impedance)
            self.draw()
            self.show_summary()
        except Exception as exc:
            messagebox.showerror("Invalid design", str(exc))

    def draw(self):
        f, s21, s11, phase, delay, kind, proto, *_ = self.data
        x = f / 1e6
        self.ax_mag.clear(); self.ax_phase.clear(); self.ax_delay.clear()
        self.ax_mag.semilogx(x, s21, label="S21 (ideal transfer)")
        self.ax_mag.semilogx(x, s11, "--", label="S11 (complementary approximation)")
        self.ax_mag.set_ylabel("Magnitude (dB)"); self.ax_mag.set_ylim(-100, 5); self.ax_mag.grid(True, which="both", alpha=.3); self.ax_mag.legend(loc="best")
        self.ax_phase.semilogx(x, phase, color="tab:orange"); self.ax_phase.set_ylabel("Phase (°)"); self.ax_phase.grid(True, which="both", alpha=.3)
        self.ax_delay.semilogx(x, delay, color="tab:green"); self.ax_delay.set_ylabel("Delay (ns)"); self.ax_delay.set_xlabel("Frequency (MHz)"); self.ax_delay.grid(True, which="both", alpha=.3)
        self.fig.suptitle(f"{kind} — {proto}, order {self.data[7]}")
        self.canvas.draw_idle()

    def show_summary(self):
        *_, kind, proto, order, f1, f2, impedance = self.data
        lines = [f"{kind} {proto}, order {order}", f"Frequency edges: {f1/1e6:g}, {f2/1e6:g} MHz", f"Equal terminations: {impedance:g} Ω", "", "Model limitations:", "• Ideal analog transfer response; no parasitics or component Q.", "• S11 is complementary-magnitude approximation.", "• S2P export is an estimate, not a calibrated network solution.", ""]
        if proto in ("Butterworth", "Chebyshev I") and kind in ("Low-pass", "High-pass"):
            try:
                gs = prototype_g(proto, order, float(self.vars["ripple"].get()))
                w0 = 2 * math.pi * f1
                lines.append("Normalized ladder elements (series first):")
                for idx, g in enumerate(gs, 1):
                    series = idx % 2 == 1
                    if kind == "Low-pass":
                        value = g * impedance / w0 if series else g / (impedance * w0)
                        name, unit = (("L", "H") if series else ("C", "F"))
                    else:
                        value = 1 / (g * impedance * w0) if series else impedance / (g * w0)
                        name, unit = (("C", "F") if series else ("L", "H"))
                    lines.append(f"{name}{idx} {'series' if series else 'shunt'}: {format_value(value, unit)}")
            except ValueError:
                lines.append("No LC ladder synthesis for this prototype.")
        else:
            lines.append("LC ladder synthesis for this response/prototype is not implemented yet.")
        self.info.configure(state="normal"); self.info.delete("1.0", "end"); self.info.insert("1.0", "\n".join(lines)); self.info.configure(state="disabled")

    def export_csv(self):
        if self.data is None: return
        path = filedialog.asksaveasfilename(defaultextension=".csv", filetypes=[("CSV", "*.csv")])
        if not path: return
        f, s21, s11, phase, delay, *_ = self.data
        with open(path, "w", newline="", encoding="utf-8") as file:
            writer = csv.writer(file); writer.writerow(["frequency_Hz", "S21_dB", "S11_approx_dB", "phase_deg", "group_delay_ns"])
            writer.writerows(zip(f, s21, s11, phase, delay))
        messagebox.showinfo("Export complete", f"Saved {path}")

    def export_s2p(self):
        if self.data is None: return
        path = filedialog.asksaveasfilename(defaultextension=".s2p", filetypes=[("Touchstone S2P", "*.s2p")])
        if not path: return
        f, s21, s11, phase, *_ = self.data
        impedance = self.data[-1]
        # S11 phase is set to zero: this is explicitly an approximate file.
        with open(path, "w", encoding="ascii") as file:
            file.write("! Approximation only: S11 phase assumed 0; validate before use.\n")
            file.write(f"# Hz S DB R {impedance:g}\n")
            for freq, db21, db11, deg in zip(f, s21, s11, phase):
                file.write(f"{freq:.9g} {db11:.8g} 0 {db21:.8g} {deg:.8g} {db21:.8g} {deg:.8g} {db11:.8g} 0\n")
        messagebox.showwarning("Approximate export", "The S2P is an idealized complementary-magnitude estimate, not a rigorous circuit S-parameter solution.")


if __name__ == "__main__":
    root = tk.Tk()
    LCFilterApp(root)
    root.mainloop()
