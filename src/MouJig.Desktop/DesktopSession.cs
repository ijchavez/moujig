using System.Globalization;
using MouJig.Application;
using MouJig.Core;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal sealed class DesktopSession(
    SessionEngine engine,
    Func<MouseJigglerOptions, ISessionStrategy> createMouseStrategy,
    Func<KeepAwakeOptions, ISessionStrategy> createKeepAwakeStrategy)
{
    public bool IsClosing { get; private set; }

    public SessionDisplay GetDisplay()
    {
        (SessionSnapshot snapshot, bool canStart) = engine.GetStatus();
        string action = snapshot.State switch
        {
            SessionState.Starting => "Cancel startup",
            SessionState.Running => "Stop session",
            SessionState.Stopping => "Stopping…",
            SessionState.Faulted when !canStart => "Session unavailable",
            _ => "Start session"
        };
        string? elapsed = snapshot.State == SessionState.Running || snapshot.Elapsed > TimeSpan.Zero
            ? string.Create(CultureInfo.InvariantCulture,
                $"{(long)snapshot.Elapsed.TotalHours:00}:{snapshot.Elapsed.Minutes:00}:{snapshot.Elapsed.Seconds:00}")
            : null;
        string? error = snapshot.Failure is null
            ? null
            : canStart ? "The session ended with an error." : "Resource cleanup could not be confirmed.";
        SessionCommand? command = snapshot.State switch
        {
            SessionState.Starting or SessionState.Running => SessionCommand.Stop,
            _ when canStart => SessionCommand.Start,
            _ => null
        };

        return new SessionDisplay(snapshot.State, elapsed, action, !IsClosing && canStart,
            IsClosing ? null : command, error, snapshot.Failure, snapshot.Options?.Mode);
    }

    public Task ExecuteActionAsync(SessionCommand command, SessionSettings settings)
    {
        if (IsClosing)
        {
            return Task.CompletedTask;
        }

        (SessionSnapshot snapshot, bool canStart) = engine.GetStatus();
        if (command == SessionCommand.Stop)
        {
            return snapshot.State is SessionState.Starting or SessionState.Running
                ? engine.StopAsync()
                : Task.CompletedTask;
        }

        if (!canStart)
        {
            return Task.CompletedTask;
        }

        SessionOptions options = settings.CreateSessionOptions();
        ISessionStrategy strategy = options.Mode == SessionMode.MouseJiggler
            ? createMouseStrategy(settings.CreateMouseOptions())
            : createKeepAwakeStrategy(settings.CreateKeepAwakeOptions());
        return engine.StartAsync(options, strategy);
    }

    public async Task<bool> CloseAsync(Func<bool> confirmStop, Func<bool> confirmUnresolvedCleanup)
    {
        if (IsClosing)
        {
            return false;
        }

        IsClosing = true;
        bool confirmed = false;
        try
        {
            (SessionSnapshot snapshot, bool canStart) = engine.GetStatus();
            if (canStart)
            {
                confirmed = true;
                return true;
            }

            if (snapshot.State != SessionState.Faulted && !confirmStop())
            {
                return false;
            }

            try
            {
                await engine.StopAsync();
                confirmed = true;
            }
            catch (Exception)
            {
                // Stop reports cleanup failures, which remain available in the engine snapshot.
                confirmed = confirmUnresolvedCleanup();
            }

            return confirmed;
        }
        finally
        {
            IsClosing = confirmed;
        }
    }
}

internal sealed record SessionDisplay(
    SessionState State,
    string? Elapsed,
    string Action,
    bool CanConfigure,
    SessionCommand? Command,
    string? Error,
    Exception? Failure,
    SessionMode? Mode)
{
    public SessionDisplay WithSettingsGate(bool editing, bool closing) => this with
    {
        CanConfigure = CanConfigure && !editing && !closing,
        Command = Command == SessionCommand.Start && (editing || closing) ? null : Command
    };
}

internal enum SessionCommand
{
    Start,
    Stop
}
