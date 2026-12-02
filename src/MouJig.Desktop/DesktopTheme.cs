using MouJig.Core;

namespace MouJig.Desktop;

internal sealed record DesktopTheme(
    Color Background, Color Surface, Color Accent, Color Text, Color ActionText,
    Color Stopped, Color Running, Color Transition, Color Faulted, Color Border,
    Color SecondaryHover, Color StartHover, Color StopHover, Color ReadOnlySurface, bool HighContrast)
{
    internal const int Grid = 4;
    internal const string Typeface = "Segoe UI";

    private static readonly DesktopTheme Light = new(
        Color.FromArgb(0xF4, 0xF6, 0xF8), Color.White, Color.FromArgb(0x0F, 0x76, 0x6E),
        Color.FromArgb(0x17, 0x20, 0x33), Color.White, Color.FromArgb(0x47, 0x55, 0x69),
        Color.FromArgb(0x16, 0x65, 0x34), Color.FromArgb(0x92, 0x40, 0x0E),
        Color.FromArgb(0xB9, 0x1C, 0x1C), Color.FromArgb(0x78, 0x85, 0x96),
        Color.FromArgb(0xE2, 0xE8, 0xF0), Color.FromArgb(0x11, 0x5E, 0x59),
        Color.FromArgb(0x99, 0x1B, 0x1B), Color.FromArgb(0xEA, 0xEF, 0xF4), false);

    private static readonly DesktopTheme DarkPalette = new(
        Color.FromArgb(0x14, 0x18, 0x20), Color.FromArgb(0x23, 0x29, 0x33), Color.FromArgb(0x5E, 0xEA, 0xD4),
        Color.FromArgb(0xF1, 0xF5, 0xF9), Color.FromArgb(0x14, 0x18, 0x20), Color.FromArgb(0xCB, 0xD5, 0xE1),
        Color.FromArgb(0x86, 0xEF, 0xAC), Color.FromArgb(0xFC, 0xD3, 0x4D),
        Color.FromArgb(0xFC, 0xA5, 0xA5), Color.FromArgb(0x76, 0x86, 0x9B),
        Color.FromArgb(0x36, 0x42, 0x53), Color.FromArgb(0x99, 0xF6, 0xE4),
        Color.FromArgb(0xFE, 0xCA, 0xCA), Color.FromArgb(0x2D, 0x36, 0x44), false);

    public static SystemColorMode ColorMode(Appearance appearance) => appearance switch
    {
        Appearance.Light => SystemColorMode.Classic,
        Appearance.Dark => SystemColorMode.Dark,
        _ => SystemColorMode.System
    };

    public static DesktopTheme FromWindows() =>
        Resolve(System.Windows.Forms.Application.IsDarkModeEnabled, SystemInformation.HighContrast);

    public static DesktopTheme Resolve(bool dark, bool highContrast) => highContrast
        ? new DesktopTheme(SystemColors.Window, SystemColors.Window, SystemColors.WindowText,
            SystemColors.WindowText, SystemColors.ControlText, SystemColors.WindowText, SystemColors.WindowText,
            SystemColors.WindowText, SystemColors.WindowText, SystemColors.WindowText, SystemColors.Highlight,
            SystemColors.Highlight, SystemColors.Highlight, SystemColors.Window, true)
        : dark ? DarkPalette : Light;

    public static void ApplyToDialog(Form dialog, Action<DesktopTheme> apply)
    {
        Refresh();
        dialog.SystemColorsChanged += (_, _) => Refresh();

        void Refresh()
        {
            DesktopTheme theme = FromWindows();
            dialog.BackColor = theme.Background;
            dialog.ForeColor = theme.Text;
            apply(theme);
        }
    }

    public void StyleSelector(ComboBox selector)
    {
        selector.BackColor = Surface;
        selector.ForeColor = Text;
    }

    public void StyleLink(LinkLabel link)
    {
        link.LinkColor = Accent;
        link.VisitedLinkColor = Accent;
        link.ActiveLinkColor = Text;
    }

    public void StyleButton(Button button, SessionCommand? command = null)
    {
        bool primary = command is not null;
        bool stop = command == SessionCommand.Stop;
        button.FlatStyle = HighContrast ? FlatStyle.Standard : FlatStyle.Flat;
        button.UseVisualStyleBackColor = HighContrast;
        button.BackColor = HighContrast ? SystemColors.Control : stop ? Faulted : primary ? Accent : Surface;
        button.ForeColor = HighContrast ? SystemColors.ControlText : primary ? ActionText : Text;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = stop ? StopHover : primary ? StartHover : SecondaryHover;
        button.FlatAppearance.MouseDownBackColor = button.FlatAppearance.MouseOverBackColor;
    }

    public static void AddButtonFocusIndicator(Button button)
    {
        button.GotFocus += (_, _) => button.Invalidate();
        button.LostFocus += (_, _) => button.Invalidate();
        button.Paint += (_, e) =>
        {
            if (button.Focused && !SystemInformation.HighContrast)
            {
                int inset = Math.Max(2, 3 * button.DeviceDpi / 96);
                Rectangle bounds = Rectangle.Inflate(button.ClientRectangle, -inset, -inset);
                using Pen pen = new(button.ForeColor, Math.Max(1F, 2F * button.DeviceDpi / 96));
                e.Graphics.DrawRectangle(pen, bounds);
            }
        };
    }

    public Color StatusColor(SessionState state) => state switch
    {
        SessionState.Running => Running,
        SessionState.Starting or SessionState.Stopping => Transition,
        SessionState.Faulted => Faulted,
        _ => Stopped
    };
}
