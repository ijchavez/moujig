namespace MouJig.Desktop;

internal sealed class WindowPlacement
{
    public FormWindowState RestoreState { get; private set; } = FormWindowState.Normal;

    public bool HideOnResize(FormWindowState state)
    {
        if (state == FormWindowState.Minimized)
        {
            return true;
        }

        RestoreState = state;
        return false;
    }
}
