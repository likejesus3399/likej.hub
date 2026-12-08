using System.Windows.Media;

namespace Likej.Hub;

public static class UiTheme
{
    public static readonly SolidColorBrush Bg = Make("#0B0F14");
    public static readonly SolidColorBrush Panel = Make("#121A22");
    public static readonly SolidColorBrush PanelHi = Make("#18232D");
    public static readonly SolidColorBrush Line = Make("#22303C");
    public static readonly SolidColorBrush Cyan = Make("#4DD0E1");
    public static readonly SolidColorBrush Green = Make("#6EE7A8");
    public static readonly SolidColorBrush Amber = Make("#FFC857");
    public static readonly SolidColorBrush Red = Make("#FF6B6B");
    public static readonly SolidColorBrush TextMain = Make("#E6EDF3");
    public static readonly SolidColorBrush TextDim = Make("#8A9BA8");
    public static readonly SolidColorBrush CyanFaint = Make("#4DD0E1", 0.12);

    public static SolidColorBrush Make(string hex, double alpha = 1.0)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        if (alpha < 1.0) color.A = (byte)Math.Round(alpha * 255);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public static SolidColorBrush WithAlpha(Brush brush, double alpha)
    {
        var color = brush is SolidColorBrush s ? s.Color : Colors.Transparent;
        color.A = (byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255);
        var result = new SolidColorBrush(color);
        result.Freeze();
        return result;
    }
}
