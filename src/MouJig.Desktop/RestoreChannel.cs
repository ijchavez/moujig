using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal sealed class RestoreChannel : IDisposable
{
    private const byte Restore = 1;
    private const byte Restored = 2;
    private static readonly TimeSpan ClientTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(2);
    private readonly CancellationTokenSource _shutdown = new();
    private readonly Task _listening;

    public RestoreChannel(string name, Func<CancellationToken, Task<bool>> restoreWindow)
        : this(CurrentSessionValidator(), CreateServer(name), restoreWindow)
    {
    }

    internal RestoreChannel(Func<SafePipeHandle, bool> isClientInSession, NamedPipeServerStream pipe,
        Func<CancellationToken, Task<bool>> restoreWindow)
    {
        _listening = ListenAsync(pipe, isClientInSession, restoreWindow, _shutdown.Token);
    }

    public static async Task<bool> RequestRestoreAsync(string name, CancellationToken cancellationToken = default)
    {
        using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(ClientTimeout);
        CancellationToken token = deadline.Token;

        try
        {
            using NamedPipeClientStream pipe = new(".", PipeName(name), PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, TokenImpersonationLevel.Identification);
            await pipe.ConnectAsync(token).ConfigureAwait(false);
            pipe.ReadMode = PipeTransmissionMode.Message;
            byte[] frame = [Restore];
            await pipe.WriteAsync(frame, token).ConfigureAwait(false);
            return await pipe.ReadAsync(frame, token).ConfigureAwait(false) == 1 &&
                pipe.IsMessageComplete && frame[0] == Restored;
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or
            UnauthorizedAccessException or InvalidOperationException)
        {
            // Windows can disconnect a rejected pipe while .NET validates its owner or sets the read mode.
            return false;
        }
    }

    internal static string PipeName(string name) => name + ".Restore";

    private static NamedPipeServerStream CreateServer(string name)
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        SecurityIdentifier user = identity.User ?? throw new InvalidOperationException("The Windows account is unavailable.");
        return NamedPipeServerStreamAcl.Create(PipeName(name), PipeDirection.InOut, 1,
            PipeTransmissionMode.Message, PipeOptions.Asynchronous | PipeOptions.FirstPipeInstance,
            0, 0, CreateSecurity(user));
    }

    internal static PipeSecurity CreateSecurity(SecurityIdentifier user)
    {
        PipeSecurity security = new();
        security.SetOwner(user);
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(user,
            PipeAccessRights.ReadWrite | PipeAccessRights.Synchronize | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        return security;
    }

    private static Func<SafePipeHandle, bool> CurrentSessionValidator()
    {
        using Process process = Process.GetCurrentProcess();
        int sessionId = process.SessionId;
        return handle => NamedPipeSession.IsClientInSession(handle, sessionId);
    }

    private static async Task ListenAsync(NamedPipeServerStream pipe, Func<SafePipeHandle, bool> isClientInSession,
        Func<CancellationToken, Task<bool>> restoreWindow,
        CancellationToken shutdown)
    {
        using (pipe)
        {
            try
            {
                while (!shutdown.IsCancellationRequested)
                {
                    await pipe.WaitForConnectionAsync(shutdown).ConfigureAwait(false);
                    try
                    {
                        if (isClientInSession(pipe.SafePipeHandle))
                        {
                            await ServeAsync(pipe, restoreWindow, shutdown).ConfigureAwait(false);
                        }
                    }
                    catch (IOException)
                    {
                        // The peer can disconnect while the request is in progress.
                    }
                    catch (InvalidOperationException exception)
                    {
                        // The window handle may be unavailable when a request reaches UI dispatch.
                        Trace.WriteLine(exception);
                    }
                    finally
                    {
                        pipe.Disconnect();
                    }
                }
            }
            catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
            {
            }
            catch (IOException exception)
            {
                Trace.WriteLine(exception);
            }
        }
    }

    private static async Task ServeAsync(NamedPipeServerStream pipe, Func<CancellationToken, Task<bool>> restoreWindow,
        CancellationToken shutdown)
    {
        using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(shutdown);
        deadline.CancelAfter(ConnectionTimeout);
        CancellationToken token = deadline.Token;
        byte[] frame = new byte[1];

        try
        {
            if (await pipe.ReadAsync(frame, token).ConfigureAwait(false) != 1 || !pipe.IsMessageComplete || frame[0] != Restore ||
                !await restoreWindow(token).WaitAsync(token).ConfigureAwait(false))
            {
                return;
            }

            frame[0] = Restored;
            await pipe.WriteAsync(frame, token).ConfigureAwait(false);
            // Hold the connection until the client reads and closes, or until its deadline.
            await pipe.ReadAsync(frame, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Canceled dispatch, shutdown, and the connection deadline end only this request.
        }
    }

    public void Dispose()
    {
        _shutdown.Cancel();
        try
        {
            // Called after the message loop. Cancellation releases any pending UI dispatch.
            _listening.GetAwaiter().GetResult();
        }
        finally
        {
            _shutdown.Dispose();
        }
    }
}
