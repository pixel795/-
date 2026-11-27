using System.Numerics;

namespace LcFilterDesigner;

internal static class FilterMath
{
    public static Complex[] Poles(string prototype, int n, double ripple)
    {
        var p = new Complex[n];
        if (prototype == "Butterworth")
        {
            for (int k = 1; k <= n; k++) { double a = Math.PI * (2 * k + n - 1) / (2 * n); p[k - 1] = Complex.FromPolarCoordinates(1, a); }
        }
        else
        {
            double eps = Math.Sqrt(Math.Pow(10, ripple / 10) - 1), mu = Math.Asinh(1 / eps) / n;
            for (int k = 1; k <= n; k++) { double t = Math.PI * (2 * k - 1) / (2 * n); p[k - 1] = new Complex(-Math.Sinh(mu) * Math.Sin(t), Math.Cosh(mu) * Math.Cos(t)); }
        }
        return p;
    }
    public static Complex Response(string kind, Complex[] poles, int order, double w, double w1, double w2, double ripple)
    {
        Complex s = new(0, w), x;
        if (kind == "低通") x = s / w1;
        else if (kind == "高通") x = w1 / s;
        else if (kind == "带通") x = (s * s + w1 * w2) / ((w2 - w1) * s);
        else x = (w2 - w1) * s / (s * s + w1 * w2);
        Complex prod = Complex.One; foreach (var pole in poles) prod *= x - pole;
        double target = (order % 2 == 1 && ripple > 0) ? Math.Pow(10, -ripple / 20) : 1;
        Complex dcProduct = Complex.One; foreach (var pole in poles) dcProduct *= -pole;
        double gain = target * dcProduct.Magnitude;
        return gain / prod;
    }
    public static double[] GValues(string prototype, int n, double ripple)
    {
        if (prototype == "Butterworth") return Enumerable.Range(1, n).Select(k => 2 * Math.Sin((2 * k - 1) * Math.PI / (2 * n))).ToArray();
        double eps = Math.Sqrt(Math.Pow(10, ripple / 10) - 1), beta = Math.Asinh(1 / eps), gamma = Math.Sinh(beta / (2 * n));
        var a = Enumerable.Range(1, n).Select(k => Math.Sin((2 * k - 1) * Math.PI / (2 * n))).ToArray();
        var b = Enumerable.Range(1, n).Select(k => gamma * gamma + Math.Pow(Math.Sin(k * Math.PI / n), 2)).ToArray();
        var g = new double[n]; g[0] = 2 * a[0] / gamma;
        for (int k = 1; k < n; k++) g[k] = 4 * a[k - 1] * a[k] / (b[k - 1] * g[k - 1]);
        return g;
    }
    public static double[] Unwrap(double[] phase)
    {
        var result = (double[])phase.Clone(); double offset = 0;
        for (int i = 1; i < result.Length; i++) { double d = phase[i] - phase[i - 1]; if (d > Math.PI) offset -= 2 * Math.PI; else if (d < -Math.PI) offset += 2 * Math.PI; result[i] += offset; }
        return result;
    }
}
