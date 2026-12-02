using System.Drawing.Drawing2D;
using MouJig.Core;

namespace MouJig.Desktop;

internal static class DesktopGlyphs
{
    public static Bitmap CreateAction(SessionCommand command, Color color, int dpi)
    {
        int side = 16 * dpi / 96;
        Bitmap bitmap = new(side, side);
        using Graphics graphics = Graphics.FromImage(bitmap);
        DrawStatus(graphics, bitmap.Size,
            command == SessionCommand.Start ? SessionState.Running : SessionState.Stopped, color);
        return bitmap;
    }

    public static void DrawLogo(Graphics graphics, Size size, DesktopTheme theme)
    {
        SetCanvas(graphics, size, 100);
        using Pen outline = CreatePen(theme.Text, 4);
        using Pen accent = CreatePen(theme.Accent, 4);
        using SolidBrush wheel = new(theme.Accent);
        using GraphicsPath mouse = new();
        mouse.AddArc(28, 12, 44, 44, 180, 180);
        mouse.AddArc(28, 44, 44, 44, 0, 180);
        mouse.CloseFigure();
        graphics.DrawPath(outline, mouse);
        graphics.DrawLine(outline, 50, 13, 50, 38);
        graphics.FillRoundedRectangle(wheel, new RectangleF(46, 23, 8, 16), new SizeF(4, 4));
        graphics.DrawLines(accent, [new Point(19, 39), new Point(9, 50), new Point(19, 61)]);
        graphics.DrawLines(accent, [new Point(81, 39), new Point(91, 50), new Point(81, 61)]);
    }

    public static void DrawStatus(Graphics graphics, Size size, SessionState state, Color color)
    {
        SetCanvas(graphics, size, 24);
        using Pen pen = CreatePen(color, 1.6F);
        switch (state)
        {
            case SessionState.Running:
                graphics.DrawPolygon(pen, [new Point(8, 5), new Point(19, 12), new Point(8, 19)]);
                break;
            case SessionState.Starting:
            case SessionState.Stopping:
                graphics.DrawEllipse(pen, 4, 4, 16, 16);
                graphics.DrawLines(pen, [new Point(12, 8), new Point(12, 12), new Point(15, 14)]);
                break;
            case SessionState.Faulted:
                graphics.DrawPolygon(pen, [new Point(12, 4), new Point(21, 20), new Point(3, 20)]);
                graphics.DrawLine(pen, 12, 10, 12, 14);
                graphics.DrawLine(pen, 12, 17, 12, 17.1F);
                break;
            default:
                graphics.DrawRectangle(pen, 6, 6, 12, 12);
                break;
        }
    }

    private static Pen CreatePen(Color color, float width) => new(color, width)
    {
        StartCap = LineCap.Round,
        EndCap = LineCap.Round,
        LineJoin = LineJoin.Round
    };

    private static void SetCanvas(Graphics graphics, Size size, int units)
    {
        float side = Math.Min(size.Width, size.Height);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TranslateTransform((size.Width - side) / 2, (size.Height - side) / 2);
        graphics.ScaleTransform(side / units, side / units);
    }
}
