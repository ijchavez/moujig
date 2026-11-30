using System.Runtime.ExceptionServices;
using MouJig.Application;
using MouJig.Core;

namespace MouJig.Infrastructure.Windows;

/// <summary>Owns one Windows power request at a time for a single session engine.</summary>
public sealed class KeepAwakeStrategy : ISessionStrategy
{
    private readonly KeepAwakeOptions _options;
    private readonly IPowerRequests _power;
    private SafePowerRequestHandle? _request;
    private bool _systemSet;
    private bool _displaySet;
    private Exception? _releaseFailure;

    public KeepAwakeStrategy(KeepAwakeOptions options)
        : this(options, new NativePowerRequests())
    {
    }

    internal KeepAwakeStrategy(KeepAwakeOptions options, IPowerRequests power)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _power = power;
    }

    public Task StartAsync(SessionOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Mode != SessionMode.KeepAwake)
        {
            throw new ArgumentException("The Keep Awake strategy requires Keep Awake session options.", nameof(options));
        }

        // Queue the synchronous Win32 calls so the engine can observe Stop during startup.
        return Task.Run(() => Acquire(cancellationToken), cancellationToken);
    }

    public Task RunAsync(CancellationToken cancellationToken) =>
        Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

    public Task StopAsync() => Task.Run(Release);

    private void Acquire(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_request is not null || _releaseFailure is not null)
        {
            throw new InvalidOperationException("The previous power request has not been released successfully.");
        }

        _request = _power.Create();
        cancellationToken.ThrowIfCancellationRequested();
        _power.Set(_request, PowerRequestType.SystemRequired);
        _systemSet = true;

        if (_options.KeepDisplayOn)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _power.Set(_request, PowerRequestType.DisplayRequired);
            _displaySet = true;
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private void Release()
    {
        if (_releaseFailure is not null)
        {
            ExceptionDispatchInfo.Throw(_releaseFailure);
        }

        if (_request is not { } request)
        {
            return;
        }

        List<Exception> failures = [];
        if (_displaySet)
        {
            TryClear(request, PowerRequestType.DisplayRequired, failures);
        }

        if (_systemSet)
        {
            TryClear(request, PowerRequestType.SystemRequired, failures);
        }

        try
        {
            request.CloseChecked();
            _request = null;
            _systemSet = false;
            _displaySet = false;
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }

        if (failures.Count > 0)
        {
            _releaseFailure = failures.Count == 1 ? failures[0] : new AggregateException(failures);
            ExceptionDispatchInfo.Throw(_releaseFailure);
        }
    }

    private void TryClear(SafePowerRequestHandle request, PowerRequestType type, List<Exception> failures)
    {
        try
        {
            _power.Clear(request, type);
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }
    }
}
