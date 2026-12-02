namespace MouJig.Desktop;

internal sealed class WindowPlacement
{
    public FormWindowState RestoreState { get; private set; } = FormWindowState.Normal;

    public bool HideOnResize(FormWindowState state, bool minimizeToTray = true)
    {
        if (state == FormWindowState.Minimized)
        {
            return minimizeToTray;
        }

        RestoreState = state;
        return false;
    }
}
