using System.Globalization;
using System.Numerics;
using System.Text;
using Microsoft.Win32;
using System.Windows;

namespace LcFilterDesigner;

public partial class MainWindow : Window
{
    private FilterResult? _result;
    public MainWindow()
    {
        InitializeComponent();
        FilterType.ItemsSource = new[] { "低通", "高通", "带通", "带阻" }; FilterType.SelectedIndex = 0;
        Prototype.ItemsSource = new[] { "Butterworth", "Chebyshev I" }; Prototype.SelectedIndex = 0;
        Calculate();
    }
    private void Calculate_Click(object sender, RoutedEventArgs e) => Calculate();
    private static double Number(string s, string name)
    {
        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
            throw new ArgumentException($"{name} 必须是有效数字（小数点使用 .）。");
        return value;
    }
    private void Calculate()
    {
        try
        {
            var kind = (string)FilterType.SelectedItem; var proto = (string)Prototype.SelectedItem;
            var n = (int)Number(OrderBox.Text, "阶数"); var f1 = Number(F1Box.Text, "截止/下边缘") * 1e6;
            var f2 = Number(F2Box.Text, "上边缘") * 1e6; var ripple = Number(RippleBox.Text, "纹波");
            var attenuation = Number(AttenuationBox.Text, "阻带衰减"); var z0 = Number(ImpedanceBox.Text, "阻抗");
            if (n is < 1 or > 20 || f1 <= 0 || f2 <= f1 || z0 <= 0 || ripple <= 0 || attenuation <= 0)
                throw new ArgumentException("请检查：阶数 1–20，频率/阻抗/纹波/衰减均须为正，且上边缘大于下边缘。");
            var upper = kind is "低通" or "高通" ? f1 * 2 : f2;
            var min = Math.Max(f1 / 100, 1); var max = upper * 100;
            var freq = Enumerable.Range(0, 1200).Select(i => min * Math.Pow(max / min, i / 1199.0)).ToArray();
            var poles = FilterMath.Poles(proto, n, ripple);
            var h = freq.Select(f => FilterMath.Response(kind, poles, n, 2 * Math.PI * f, 2 * Math.PI * f1, 2 * Math.PI * upper, ripple)).ToArray();
            var phase = FilterMath.Unwrap(h.Select(x => Math.Atan2(x.Imaginary, x.Real)).ToArray());
            var mag = h.Select(x => Math.Max(x.Magnitude, 1e-14)).ToArray();
            var s21 = mag.Select(m => 20 * Math.Log10(m)).ToArray();
            var s11 = mag.Select(m => 20 * Math.Log10(Math.Max(Math.Sqrt(Math.Max(0, 1 - Math.Min(m, 1) * Math.Min(m, 1))), 1e-14))).ToArray();
            var delay = new double[freq.Length];
            for (int i = 1; i < freq.Length - 1; i++) delay[i] = -(phase[i + 1] - phase[i - 1]) / (2 * Math.PI * (freq[i + 1] - freq[i])) * 1e9;
            delay[0] = delay[1]; delay[^1] = delay[^2];
            _result = new(freq, s21, s11, phase.Select(x => x * 180 / Math.PI).ToArray(), delay, kind, proto, n, f1, upper, z0);
            Plot.SetData(_result); ShowSummary(_result, ripple, attenuation);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "设计参数无效", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    private void ShowSummary(FilterResult r, double ripple, double attenuation)
    {
        var b = new StringBuilder(); b.AppendLine($"{r.Kind} · {r.Prototype} · {r.Order} 阶");
        b.AppendLine($"频率边缘：{r.F1 / 1e6:G6} / {r.F2 / 1e6:G6} MHz"); b.AppendLine($"等端接阻抗：{r.Z0:G6} Ω");
        b.AppendLine($"纹波：{ripple:G4} dB；阻带衰减设置：{attenuation:G4} dB"); b.AppendLine();
        b.AppendLine("理想模拟传递函数。S11 使用互补幅度近似，非完整两端口网络综合。未考虑元件损耗、寄生参数和 PCB 布局。");
        b.AppendLine("LC 梯形值（Butterworth/Chebyshev I 低通或高通，串联元件起始）：");
        if (r.Kind is "低通" or "高通")
        {
            var gs = FilterMath.GValues(r.Prototype, r.Order, ripple); var w = 2 * Math.PI * r.F1;
            for (int i = 0; i < gs.Length; i++)
            {
                bool series = i % 2 == 0; double value; string name, unit;
                if (r.Kind == "低通") { value = series ? gs[i] * r.Z0 / w : gs[i] / (r.Z0 * w); name = series ? "L" : "C"; unit = series ? "H" : "F"; }
                else { value = series ? 1 / (gs[i] * r.Z0 * w) : r.Z0 / (gs[i] * w); name = series ? "C" : "L"; unit = series ? "F" : "H"; }
                b.AppendLine($"{name}{i + 1} {(series ? "串联" : "并联")}: {Format(value, unit)}");
            }
        }
        else b.AppendLine("带通/带阻的 LC 梯形元件综合尚未实现；目前提供响应分析。");
        SummaryBox.Text = b.ToString();
    }
    private static string Format(double value, string unit)
    {
        double[] scales = [1e-12, 1e-9, 1e-6, 1e-3, 1]; string[] prefixes = ["p", "n", "µ", "m", ""];
        for (int i = 0; i < scales.Length; i++) if (Math.Abs(value) < scales[i] * 1000 || i == scales.Length - 1) return $"{value / scales[i]:G6} {prefixes[i]}{unit}";
        return value.ToString("G6", CultureInfo.InvariantCulture) + " " + unit;
    }
    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_result is null) return; var dlg = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", DefaultExt = ".csv" }; if (dlg.ShowDialog() != true) return;
        using var w = new StreamWriter(dlg.FileName, false, new UTF8Encoding(true)); w.WriteLine("frequency_Hz,S21_dB,S11_approx_dB,phase_deg,group_delay_ns");
        for (int i = 0; i < _result.F.Length; i++) w.WriteLine(string.Join(',', _result.F[i].ToString("G10", CultureInfo.InvariantCulture), _result.S21[i].ToString("G10", CultureInfo.InvariantCulture), _result.S11[i].ToString("G10", CultureInfo.InvariantCulture), _result.Phase[i].ToString("G10", CultureInfo.InvariantCulture), _result.Delay[i].ToString("G10", CultureInfo.InvariantCulture)));
    }
    private void ExportS2p_Click(object sender, RoutedEventArgs e)
    {
        if (_result is null) return; var dlg = new SaveFileDialog { Filter = "Touchstone S2P (*.s2p)|*.s2p", DefaultExt = ".s2p" }; if (dlg.ShowDialog() != true) return;
        using var w = new StreamWriter(dlg.FileName, false, Encoding.ASCII); w.WriteLine("! Approximation only: S11 phase assumed 0; not a rigorous circuit solution."); w.WriteLine($"# Hz S DB R {_result.Z0.ToString("G8", CultureInfo.InvariantCulture)}");
        for (int i = 0; i < _result.F.Length; i++) { string a = _result.S11[i].ToString("G8", CultureInfo.InvariantCulture), b = _result.S21[i].ToString("G8", CultureInfo.InvariantCulture), p = _result.Phase[i].ToString("G8", CultureInfo.InvariantCulture); w.WriteLine($"{_result.F[i]:G9} {a} 0 {b} {p} {b} {p} {a} 0"); }
        MessageBox.Show(this, "文件已导出。该 S2P 是理想近似，不是严谨电路网络解。", "近似导出", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

internal sealed record FilterResult(double[] F, double[] S21, double[] S11, double[] Phase, double[] Delay, string Kind, string Prototype, int Order, double F1, double F2, double Z0);
