using System.Diagnostics;
using System.Security.Principal;

namespace MouJig.Desktop;

internal sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;

    public SingleInstance(string name)
    {
        _mutex = new Mutex(false, name + ".Owner", new NamedWaitHandleOptions
        {
            CurrentUserOnly = true,
            CurrentSessionOnly = true
        });
        try
        {
            IsPrimary = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            // Windows granted ownership when the previous owner died.
            IsPrimary = true;
        }
        catch
        {
            _mutex.Dispose();
            throw;
        }
    }

    public bool IsPrimary { get; }

    public static string NameForCurrentSession()
    {
        using Process process = Process.GetCurrentProcess();
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        if (!Environment.UserInteractive || process.SessionId == 0 || identity.User is not { } user)
        {
            throw new InvalidOperationException("MouJig requires an interactive Windows session.");
        }

        return $"MouJig.{user.Value}.{process.SessionId}";
    }

    // The admission and release belong to the same STA thread.
    public void Dispose()
    {
        if (IsPrimary)
        {
            _mutex.ReleaseMutex();
        }

        _mutex.Dispose();
    }
}
