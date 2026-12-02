using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private readonly Action _execute;

    public HotkeyWindow(Action execute)
    {
        _execute = execute;
        // HWND_MESSAGE keeps the registration independent of main form visibility and handle recreation.
        CreateHandle(new CreateParams { Parent = new IntPtr(-3), Caption = "MouJig hotkey" });
        Registration = new GlobalHotkey(Handle);
    }

    public GlobalHotkey Registration { get; }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == GlobalHotkey.Message && Registration?.Matches(message.WParam, message.LParam) == true)
        {
            _execute();
            return;
        }

        base.WndProc(ref message);
    }

    public void Dispose()
    {
        Registration.Dispose();
        DestroyHandle();
    }
}
