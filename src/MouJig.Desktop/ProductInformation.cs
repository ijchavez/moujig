using System.Diagnostics;
using System.Reflection;

namespace MouJig.Desktop;

internal static class ProductInformation
{
    public static string Version { get; } = typeof(ProductInformation).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+', 2)[0];

    public static void OpenRepository(IWin32Window owner)
    {
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo("https://github.com/ijchavez/moujig")
            {
                UseShellExecute = true
            });
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(owner, "Windows could not open the repository in a browser.", "Open repository",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
