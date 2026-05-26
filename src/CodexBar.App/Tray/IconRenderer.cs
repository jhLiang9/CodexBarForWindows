using System.Drawing;
using Icon = System.Drawing.Icon;
using Bitmap = System.Drawing.Bitmap;
using Color = System.Drawing.Color;

namespace CodexBar.App.Tray;

public static class IconRenderer
{
    private const int IconSize = 16;

    public static Icon Render(IconState state)
    {
        return RenderWithUsage(0, 0, false);
    }

    public static Icon RenderWithUsage(double sessionPercent, double weeklyPercent, bool hasError, bool hasData = true)
    {
        var state = hasError ? IconState.Error : IconState.Normal;
        using var bmp = new Bitmap(IconSize, IconSize);
        using var g = System.Drawing.Graphics.FromImage(bmp);

        var bgColor = state == IconState.Error ? Color.FromArgb(60, 30, 30) : Color.FromArgb(30, 30, 30);
        g.Clear(bgColor);

        if (!hasData)
        {
            g.FillRectangle(new SolidBrush(Color.FromArgb(50, 50, 50)), 2, 2, 12, 5);
            g.FillRectangle(new SolidBrush(Color.FromArgb(50, 50, 50)), 2, 8, 12, 2);
            return Icon.FromHandle(bmp.GetHicon());
        }

        var barColor = state == IconState.Error ? Color.FromArgb(200, 80, 80) : Color.FromArgb(80, 200, 120);
        var sessionColor = GetDrawingMeterColor(sessionPercent, state);
        var weeklyColor = GetDrawingMeterColor(weeklyPercent, state);

        g.FillRectangle(new SolidBrush(barColor), 2, 2, 12, 5);
        var sessionWidth = (int)(12 * Math.Clamp(sessionPercent, 0, 1));
        if (sessionWidth > 0)
            g.FillRectangle(new SolidBrush(sessionColor), 2, 2, sessionWidth, 5);

        g.FillRectangle(new SolidBrush(barColor), 2, 8, 12, 2);
        var weeklyWidth = (int)(12 * Math.Clamp(weeklyPercent, 0, 1));
        if (weeklyWidth > 0)
            g.FillRectangle(new SolidBrush(weeklyColor), 2, 8, weeklyWidth, 2);

        return Icon.FromHandle(bmp.GetHicon());
    }

    private static Color GetDrawingMeterColor(double percent, IconState state)
    {
        if (state == IconState.Error) return Color.FromArgb(240, 120, 120);
        if (percent > 0.80) return Color.FromArgb(240, 80, 80);
        if (percent > 0.50) return Color.FromArgb(240, 200, 80);
        return Color.FromArgb(120, 220, 160);
    }
}
