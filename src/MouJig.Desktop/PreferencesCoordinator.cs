using System.ComponentModel;
using System.Security;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal sealed class PreferencesCoordinator(
    PreferencesStore store, LoadedPreferences loaded, StartupRegistration startup)
{
    private LoadedPreferences _saved = loaded;
    private string? _writeError;
    private string? _startupWarning;
    private string? _hotkeyWarning;

    public Preferences Current { get; private set; } = loaded.Value;
    public string? WriteError => _writeError;
    public string Message => string.Join(Environment.NewLine, new[] { _writeError ?? _saved.Message,
        _startupWarning, _hotkeyWarning }.OfType<string>());

    public void SetSession(SessionSettings settings)
    {
        if (settings.IsValid)
        {
            Current = Current with { Session = settings };
        }
    }

    public void InitializeIntegrations(GlobalHotkey hotkey)
    {
        try
        {
            if (Current.EnableHotkey)
            {
                hotkey.Change(Current.Hotkey);
            }
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            _hotkeyWarning = $"The saved global shortcut is unavailable. {ex.Message}";
        }

        RefreshStartupWarning();
    }

    public async Task FlushOperationalAsync()
    {
        Preferences pending = Current;
        if (pending.Session == _saved.Value.Session)
        {
            // A user can undo an unsaved operational change by restoring the saved values.
            _writeError = null;
            return;
        }

        try
        {
            using PreferencesStore.PendingWrite write = await Task.Run(() => store.Prepare(_saved, pending));
            _saved = await Task.Run(write.Commit);
            _writeError = null;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            _writeError = $"Operational settings are in use for this launch and could not be saved. {ex.Message}";
        }
    }

    // The UI serializes edits and calls this on the hotkey window's owning thread.
    public async Task<string?> SaveDraftAsync(Preferences draft, bool recover, bool applyStartup, GlobalHotkey hotkey)
    {
        try
        {
            using PreferencesStore.PendingWrite write = await Task.Run(() => store.Prepare(_saved, draft, recover));
            string? failure = await ApplyAndCommitAsync(write, draft, applyStartup, hotkey);
            if (failure is not null)
            {
                RefreshStartupWarning();
                return failure;
            }

            Current = draft;
            _writeError = null;
            _hotkeyWarning = null;
            RefreshStartupWarning();
            return null;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            return $"Settings could not be saved. {ex.Message}";
        }
    }

    private async Task<string?> ApplyAndCommitAsync(PreferencesStore.PendingWrite write, Preferences draft,
        bool applyStartup, GlobalHotkey hotkey)
    {
        HotkeyChord? previousHotkey = hotkey.Current;
        Action? undoStartup = null;
        try
        {
            hotkey.Change(draft.EnableHotkey ? draft.Hotkey : null);
            if (applyStartup || draft.LaunchWithWindows != Current.LaunchWithWindows)
            {
                undoStartup = await Task.Run(() => startup.Change(draft.LaunchWithWindows));
            }

            _saved = await Task.Run(write.Commit);
            return null;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            List<string> messages = [$"Settings could not be saved. {ex.Message}"];
            if (undoStartup is not null)
            {
                try
                {
                    await Task.Run(undoStartup);
                }
                catch (Exception undoError) when (IsExpected(undoError))
                {
                    messages.Add($"Windows startup could not be rolled back. {undoError.Message}");
                }
            }

            try
            {
                hotkey.Change(previousHotkey);
            }
            catch (Exception undoError) when (IsExpected(undoError))
            {
                string effectiveShortcut = hotkey.Current is { } active
                    ? $"The effective shortcut is {active.Modifiers} + {active.Key}."
                    : "No shortcut is registered.";
                messages.Add($"The previous global shortcut could not be restored. {effectiveShortcut} {undoError.Message}");
            }

            if (hotkey.Current != (Current.EnableHotkey ? Current.Hotkey : (HotkeyChord?)null))
            {
                _hotkeyWarning = messages[^1];
            }

            return string.Join(Environment.NewLine, messages);
        }
    }

    private void RefreshStartupWarning()
    {
        try
        {
            _startupWarning = startup.GetWarning(Current.LaunchWithWindows);
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            _startupWarning = $"Windows startup could not be verified. {ex.Message}";
        }
    }

    private static bool IsExpected(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException or Win32Exception;
}
