using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LcFilterDesigner;

public sealed class ResponsePlot : FrameworkElement
{
    private FilterResult? _data;
    public void SetData(FilterResult result) { _data = result; InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc); dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight));
        if (_data is null || ActualWidth < 100 || ActualHeight < 100) return;
        double left = 64, right = ActualWidth - 18, paneH = (ActualHeight - 55) / 3, xMin = Math.Log10(_data.F[0]), xMax = Math.Log10(_data.F[^1]);
        DrawPane(dc, _data.S21, _data.S11, "Magnitude (dB)", 0, paneH, left, right, xMin, xMax, -80, 5, true);
        DrawPane(dc, _data.Phase, null, "Phase (deg)", paneH + 10, paneH, left, right, xMin, xMax, double.NaN, double.NaN, false);
        DrawPane(dc, _data.Delay, null, "Delay (ns)", 2 * (paneH + 10), paneH, left, right, xMin, xMax, double.NaN, double.NaN, false);
        DrawText(dc, "Frequency (Hz, log scale)", (left + right) / 2 - 60, ActualHeight - 22, Brushes.Black, 12);
    }
    private void DrawPane(DrawingContext dc, double[] y1, double[]? y2, string title, double top, double height, double left, double right, double xMin, double xMax, double low, double high, bool magnitude)
    {
        double yLo = magnitude ? low : y1.Min(), yHi = magnitude ? high : y1.Max(); if (Math.Abs(yHi - yLo) < 1e-10) { yLo -= 1; yHi += 1; }
        double pad = magnitude ? 0 : (yHi - yLo) * 0.1; yLo -= pad; yHi += pad;
        double X(int i) => left + (Math.Log10(_data!.F[i]) - xMin) / (xMax - xMin) * (right - left);
        double Y(double value) => top + (yHi - value) / (yHi - yLo) * (height - 24);
        var grid = new Pen(new SolidColorBrush(Color.FromRgb(225, 230, 235)), 1); var axis = new Pen(Brushes.Gray, 1);
        for (int k = 0; k <= 4; k++) { double yy = top + k * (height - 24) / 4; dc.DrawLine(grid, new Point(left, yy), new Point(right, yy)); double val = yHi - k * (yHi-yLo)/4; DrawText(dc, val.ToString("G4"), 4, yy - 8, Brushes.DimGray, 10); }
        dc.DrawLine(axis, new Point(left, top), new Point(left, top + height - 24)); dc.DrawLine(axis, new Point(left, top + height - 24), new Point(right, top + height - 24));
        DrawText(dc, title, 4, top + 3, Brushes.Black, 11);
        DrawLine(dc, y1, X, Y, Brushes.DodgerBlue, 1.7);
        if (y2 is not null) DrawLine(dc, y2, X, Y, Brushes.IndianRed, 1.2);
        DrawText(dc, "S21", right - 80, top + 4, Brushes.DodgerBlue, 10); if (y2 is not null) DrawText(dc, "S11 approx.", right - 45, top + 4, Brushes.IndianRed, 10);
    }
    private static void DrawLine(DrawingContext dc, double[] values, Func<int,double> x, Func<double,double> y, Brush brush, double thickness)
    {
        var geometry = new StreamGeometry(); using (var ctx = geometry.Open()) { ctx.BeginFigure(new Point(x(0), y(values[0])), false, false); for (int i = 1; i < values.Length; i++) ctx.LineTo(new Point(x(i), y(values[i])), true, false); } geometry.Freeze(); dc.DrawGeometry(null, new Pen(brush, thickness), geometry);
    }
    private static void DrawText(DrawingContext dc, string text, double x, double y, Brush brush, double size)
    {
        var ft = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, brush, VisualTreeHelper.GetDpi(Application.Current.MainWindow).PixelsPerDip); dc.DrawText(ft, new Point(x, y));
    }
}
