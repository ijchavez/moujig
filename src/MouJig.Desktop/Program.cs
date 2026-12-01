using MouJig.Application;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        System.Windows.Forms.Application.SetColorMode(SystemColorMode.System);
        DesktopSession session = new(
            new SessionEngine(),
            options => new MouseJigglerStrategy(options),
            options => new KeepAwakeStrategy(options));
        System.Windows.Forms.Application.Run(new MainForm(session));
    }
}
