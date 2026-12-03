using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using MouJig.Desktop;
using Xunit;

namespace MouJig.UnitTests;

public sealed class SingleInstanceTests
{
    [Fact]
    public async Task SimultaneousAdmissionProducesOnePrimary()
    {
        string name = UniqueName();
        using Barrier barrier = new(2);
        CancellationToken token = TestContext.Current.CancellationToken;
        Task<bool> Compete() => Task.Factory.StartNew(() =>
        {
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5), token));
            using SingleInstance instance = new(name);
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5), token));
            return instance.IsPrimary;
        }, token, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        Assert.Single(await Task.WhenAll(Compete(), Compete()), primary => primary);
        using SingleInstance next = new(name);
        Assert.True(next.IsPrimary);
    }

    [Fact]
    public void AdmissionRecoversAnAbandonedOwner()
    {
        string name = UniqueName();
        using Mutex mutex = new(false, name + ".Owner", new NamedWaitHandleOptions
        {
            CurrentUserOnly = true,
            CurrentSessionOnly = true
        });
        bool acquired = false;
        Thread owner = new(() => acquired = mutex.WaitOne(0));
        owner.Start();
        Assert.True(owner.Join(TimeSpan.FromSeconds(5)));
        Assert.True(acquired);

        using SingleInstance recovered = new(name);
        Assert.True(recovered.IsPrimary);
    }

    [Fact]
    public async Task RestoreAcknowledgementWaitsForTheWindow()
    {
        string name = UniqueName();
        TaskCompletionSource received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> displayed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using RestoreChannel channel = OpenTestChannel(name, _ =>
        {
            received.SetResult();
            return displayed.Task;
        });

        CancellationToken token = TestContext.Current.CancellationToken;
        Task<bool> request = RestoreChannel.RequestRestoreAsync(name, token);
        await received.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        Assert.False(request.IsCompleted);
        displayed.SetResult(true);
        Assert.True(await request);
    }

    [Theory]
    [InlineData(new byte[] { 99 })]
    [InlineData(new byte[] { 1, 1 })]
    public async Task InvalidFramesAreRejectedAndTheListenerRemainsAvailable(byte[] frame)
    {
        string name = UniqueName();
        int requests = 0;
        using RestoreChannel channel = OpenTestChannel(name, _ =>
        {
            Interlocked.Increment(ref requests);
            return Task.FromResult(true);
        });

        using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        CancellationToken token = deadline.Token;
        using (NamedPipeClientStream pipe = new(".", RestoreChannel.PipeName(name), PipeDirection.InOut,
            PipeOptions.Asynchronous))
        {
            await pipe.ConnectAsync(token);
            try
            {
                await pipe.WriteAsync(frame, token);
                Assert.Equal(0, await pipe.ReadAsync(new byte[1], token));
            }
            catch (IOException)
            {
                // Windows can report the rejected connection as a broken pipe instead of EOF.
            }
        }

        Assert.Equal(0, Volatile.Read(ref requests));
        Assert.True(await RestoreChannel.RequestRestoreAsync(name, token));
        Assert.Equal(1, Volatile.Read(ref requests));
    }

    [Fact]
    public async Task UnavailableChannelDoesNotReportRestore()
    {
        using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromMilliseconds(100));
        Assert.False(await RestoreChannel.RequestRestoreAsync(UniqueName(), deadline.Token));
    }

    [Fact]
    public async Task WindowDecliningRestoreDoesNotReturnSuccess()
    {
        string name = UniqueName();
        using RestoreChannel channel = OpenTestChannel(name, _ => Task.FromResult(false));
        Assert.False(await RestoreChannel.RequestRestoreAsync(name, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RestoreCanRetryAfterTheWindowDispatchFails()
    {
        string name = UniqueName();
        int dispatches = 0;
        using RestoreChannel channel = OpenTestChannel(name, _ => Interlocked.Increment(ref dispatches) == 1
            ? Task.FromException<bool>(new InvalidOperationException("The window handle is unavailable."))
            : Task.FromResult(true));

        CancellationToken token = TestContext.Current.CancellationToken;
        Assert.False(await RestoreChannel.RequestRestoreAsync(name, token));
        Assert.True(await RestoreChannel.RequestRestoreAsync(name, token));
        Assert.Equal(2, Volatile.Read(ref dispatches));
    }

    [Fact]
    public async Task DisposingChannelCancelsPendingDispatchAndReleasesItsName()
    {
        string name = UniqueName();
        TaskCompletionSource received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = TestContext.Current.CancellationToken;
        Task<bool> request;
        using (RestoreChannel channel = OpenTestChannel(name, _ =>
        {
            received.SetResult();
            return pending.Task;
        }))
        {
            request = RestoreChannel.RequestRestoreAsync(name, token);
            await received.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        }

        Assert.False(await request);
        using RestoreChannel restarted = OpenTestChannel(name, _ => Task.FromResult(true));
        Assert.True(await RestoreChannel.RequestRestoreAsync(name, token));
    }

    [Fact]
    public async Task ClientFromAnotherWindowsSessionCannotRestoreTheWindow()
    {
        string name = UniqueName();
        int requests = 0;
        int rejectedConnections = 0;
        using RestoreChannel channel = OpenTestChannel(name, _ =>
        {
            Interlocked.Increment(ref requests);
            return Task.FromResult(true);
        }, () =>
        {
            Interlocked.Increment(ref rejectedConnections);
            return false;
        });

        const int attempts = 16;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            Assert.False(await RestoreChannel.RequestRestoreAsync(name, TestContext.Current.CancellationToken));
        }

        Assert.Equal(attempts, Volatile.Read(ref rejectedConnections));
        Assert.Equal(0, Volatile.Read(ref requests));
    }

    [Fact]
    public void ProductionPipeAclAllowsOnlyTheOwnerAndDeniesNetworkLogons()
    {
        SecurityIdentifier user = new("S-1-5-21-100-200-300-1001");
        SecurityIdentifier network = new(WellKnownSidType.NetworkSid, null);
        PipeSecurity security = RestoreChannel.CreateSecurity(user);
        Assert.Equal(user, security.GetOwner(typeof(SecurityIdentifier)));
        PipeAccessRule[] rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).OfType<PipeAccessRule>().ToArray();
        Assert.Equal(2, rules.Length);
        Assert.Contains(rules, rule => rule.AccessControlType == AccessControlType.Allow && rule.IdentityReference.Equals(user));
        Assert.Contains(rules, rule => rule.AccessControlType == AccessControlType.Deny && rule.IdentityReference.Equals(network));
    }

    private static RestoreChannel OpenTestChannel(string name, Func<CancellationToken, Task<bool>> restore,
        Func<bool>? isClientInSession = null)
    {
        // Exercise the real message transport without relying on the CI host's interactive session.
        NamedPipeServerStream pipe = new(RestoreChannel.PipeName(name), PipeDirection.InOut, 1,
            PipeTransmissionMode.Message, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        return new RestoreChannel(_ => isClientInSession?.Invoke() ?? true, pipe, restore);
    }

    private static string UniqueName() => $"MouJig.Test.{Guid.NewGuid():N}";
}
