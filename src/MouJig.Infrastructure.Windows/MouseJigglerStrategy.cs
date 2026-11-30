using System.ComponentModel;
using MouJig.Application;
using MouJig.Core;

namespace MouJig.Infrastructure.Windows;

/// <summary>Runs bounded, motion-only attempts under the lifecycle of one session engine.</summary>
public sealed class MouseJigglerStrategy : ISessionStrategy
{
    // Allow room for acceleration and pointer scaling. This is a preflight margin, not a Win32 limit.
    private const int EdgeMarginFactor = 8;
    private readonly MouseJigglerOptions _options;
    private readonly IMouseInput _mouse;
    private readonly TimeProvider _timeProvider;
    private bool _started;

    public MouseJigglerStrategy(MouseJigglerOptions options, TimeProvider? timeProvider = null)
        : this(options, new NativeMouseInput(), timeProvider)
    {
    }

    internal MouseJigglerStrategy(MouseJigglerOptions options, IMouseInput mouse, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _mouse = mouse;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task StartAsync(SessionOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Mode != SessionMode.MouseJiggler)
        {
            throw new ArgumentException("The Mouse Jiggler strategy requires Mouse Jiggler session options.", nameof(options));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        if (_started)
        {
            throw new InvalidOperationException("The Mouse Jiggler session has already started.");
        }

        _started = true;
        return Task.CompletedTask;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!_started)
        {
            throw new InvalidOperationException("Start the Mouse Jiggler session before running it.");
        }

        int preferredDelta = _options.DisplacementPixels;
        while (true)
        {
            // Delay from the end of each attempt so a slow native call cannot create a burst.
            await Task.Delay(_options.Interval, _timeProvider, cancellationToken).ConfigureAwait(false);
            int insertedDelta = await Task.Run(() => TryMove(preferredDelta, cancellationToken), cancellationToken)
                .ConfigureAwait(false);
            if (insertedDelta != 0)
            {
                preferredDelta = -insertedDelta;
            }
        }
    }

    public Task StopAsync()
    {
        // SessionEngine waits for RunAsync. Each attempt owns all work and retains no native handles.
        _started = false;
        return Task.CompletedTask;
    }

    private int TryMove(int preferredDelta, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_mouse.IsInteractiveDesktop(cancellationToken)
            || !_mouse.TryGetActivity(out InputActivity first, cancellationToken)
            || !first.IsIdle
            || !_mouse.TryGetPosition(out CursorPoint origin, cancellationToken)
            || !_mouse.TryGetClipBounds(out ScreenRectangle clip, cancellationToken)
            || !clip.Contains(origin))
        {
            return 0;
        }

        nint monitor = _mouse.GetMonitorAt(origin, cancellationToken);
        if (monitor == 0)
        {
            return 0;
        }

        int delta = Fits(preferredDelta) ? preferredDelta : -preferredDelta;
        if ((delta != preferredDelta && !Fits(delta))
            || !_mouse.IsInteractiveDesktop(cancellationToken)
            || !_mouse.IsForegroundPointerAvailable(cancellationToken)
            || !_mouse.TryGetPosition(out CursorPoint current, cancellationToken)
            || current != origin
            || !_mouse.TryGetActivity(out InputActivity latest, cancellationToken)
            || latest.LastInputTick != first.LastInputTick
            || !latest.IsIdle)
        {
            return 0;
        }

        cancellationToken.ThrowIfCancellationRequested();
        (uint inserted, int error) = _mouse.InsertHorizontalMove(delta, cancellationToken);
        return inserted switch
        {
            1 => delta,
            0 => throw new Win32Exception(error, $"SendInput inserted 0 of 1 mouse movements (Win32 error {error})."),
            _ => throw new InvalidOperationException($"SendInput reported {inserted} events for one mouse movement.")
        };

        bool Fits(int horizontalDelta)
        {
            long x = (long)origin.X + (horizontalDelta * EdgeMarginFactor);
            if (x is < int.MinValue or > int.MaxValue)
            {
                return false;
            }

            var end = new CursorPoint((int)x, origin.Y);
            return clip.Contains(end) && _mouse.GetMonitorAt(end, cancellationToken) == monitor;
        }
    }
}
