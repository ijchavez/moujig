using MouJig.Core;

namespace MouJig.Desktop;

internal sealed record DesktopTheme(
    Color Background, Color Surface, Color Accent, Color Text, Color ActionText,
    Color Stopped, Color Running, Color Transition, Color Faulted, bool HighContrast)
{
    internal const int Grid = 4;
    internal const string Typeface = "Segoe UI";

    private static readonly DesktopTheme Light = new(
        Color.FromArgb(0xF4, 0xF6, 0xF8), Color.White, Color.FromArgb(0x0F, 0x76, 0x6E),
        Color.FromArgb(0x17, 0x20, 0x33), Color.White, Color.FromArgb(0x47, 0x55, 0x69),
        Color.FromArgb(0x16, 0x65, 0x34), Color.FromArgb(0x92, 0x40, 0x0E),
        Color.FromArgb(0xB9, 0x1C, 0x1C), false);

    private static readonly DesktopTheme DarkPalette = new(
        Color.FromArgb(0x14, 0x18, 0x20), Color.FromArgb(0x23, 0x29, 0x33), Color.FromArgb(0x5E, 0xEA, 0xD4),
        Color.FromArgb(0xF1, 0xF5, 0xF9), Color.FromArgb(0x14, 0x18, 0x20), Color.FromArgb(0xCB, 0xD5, 0xE1),
        Color.FromArgb(0x86, 0xEF, 0xAC), Color.FromArgb(0xFC, 0xD3, 0x4D),
        Color.FromArgb(0xFC, 0xA5, 0xA5), false);

    public static DesktopTheme FromWindows()
    {
        if (SystemInformation.HighContrast)
        {
            return new DesktopTheme(SystemColors.Window, SystemColors.Window, SystemColors.WindowText,
                SystemColors.WindowText, SystemColors.ControlText, SystemColors.WindowText, SystemColors.WindowText,
                SystemColors.WindowText, SystemColors.WindowText, true);
        }

        return System.Windows.Forms.Application.IsDarkModeEnabled ? DarkPalette : Light;
    }

    public Color StatusColor(SessionState state) => state switch
    {
        SessionState.Running => Running,
        SessionState.Starting or SessionState.Stopping => Transition,
        SessionState.Faulted => Faulted,
        _ => Stopped
    };
}
