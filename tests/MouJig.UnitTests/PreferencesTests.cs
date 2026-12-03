using System.Text.Json.Nodes;
using MouJig.Application;
using MouJig.Core;
using MouJig.Desktop;
using MouJig.Infrastructure.Windows;
using Xunit;
using FormWindowState = System.Windows.Forms.FormWindowState;

namespace MouJig.UnitTests;

public sealed class PreferencesTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("MouJig-settings-").FullName;
    private string FilePath => Path.Combine(_directory, "settings.json");
    private PreferencesStore Store => new(FilePath);

    [Fact]
    public void FirstLaunchUsesTheApprovedDefaultsWithoutWriting()
    {
        LoadedPreferences loaded = Store.Load();
        Assert.Equal(SettingsFileState.Missing, loaded.State);
        Assert.Equal(new SessionSettings(SessionMode.MouseJiggler, TimeSpan.FromSeconds(30), 2,
            TimeSpan.FromMinutes(30), false), loaded.Value.Session);
        Assert.Equal(Appearance.System, loaded.Value.Appearance);
        Assert.True(loaded.Value.MinimizeToTray);
        Assert.False(loaded.Value.LaunchWithWindows);
        Assert.False(loaded.Value.EnableHotkey);
        Assert.Equal(new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'J'), loaded.Value.Hotkey);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_directory));
    }

    [Fact]
    public void AllPreferencesRoundTripWithAnExplicitNullDuration()
    {
        Preferences customized = Preferences.Default with
        {
            Session = new SessionSettings(SessionMode.KeepAwake, TimeSpan.FromSeconds(15), 4, null, true),
            Appearance = Appearance.Dark,
            MinimizeToTray = false,
            LaunchWithWindows = true,
            EnableHotkey = true,
            Hotkey = new HotkeyChord(HotkeyModifiers.Control | HotkeyModifiers.Shift, '7')
        };
        Write(customized);

        LoadedPreferences reopened = Store.Load();
        Assert.Equal(SettingsFileState.Valid, reopened.State);
        Assert.Equal(customized, reopened.Value);
        JsonNode document = JsonNode.Parse(File.ReadAllText(FilePath))!;
        Assert.Equal(1, (int)document["schemaVersion"]!);
        JsonObject session = document["preferences"]!["session"]!.AsObject();
        Assert.True(session.ContainsKey("maximumDuration"));
        Assert.Null(session["maximumDuration"]);
        Assert.Equal(5, session.Count);
        Assert.Equal(SessionState.Stopped, new SessionEngine().GetStatus().Snapshot.State);
    }

    [Fact]
    public void InvalidJsonRequiresExplicitRecoveryAndKeepsTheOriginalBytes()
    {
        byte[] malformed = [0x7B, 0x00, 0xFF];
        File.WriteAllBytes(FilePath, malformed);
        LoadedPreferences loaded = Store.Load();
        Assert.Equal(SettingsFileState.Invalid, loaded.State);
        Assert.Equal(Preferences.Default, loaded.Value);
        Assert.Throws<InvalidOperationException>(() => Store.Prepare(loaded, Preferences.Default));
        Assert.Equal(malformed, File.ReadAllBytes(FilePath));

        using (PreferencesStore.PendingWrite recovery = Store.Prepare(loaded, Preferences.Default, recover: true))
        {
            Assert.Contains("original file was preserved", recovery.Commit().Message);
        }

        string backup = Assert.Single(Directory.EnumerateFiles(_directory, "settings.recovery-*.json"));
        Assert.Equal(malformed, File.ReadAllBytes(backup));
        Assert.Equal(SettingsFileState.Valid, Store.Load().State);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("2147483648")]
    [InlineData("\"future\"")]
    public void UnknownSchemaCannotBeOverwrittenEvenByRecovery(string schema)
    {
        string contents = $$"""{"schemaVersion":{{schema}},"preferences":{} }""";
        File.WriteAllText(FilePath, contents);
        LoadedPreferences loaded = Store.Load();
        Assert.Equal(SettingsFileState.Unsupported, loaded.State);
        Assert.Throws<InvalidOperationException>(() => Store.Prepare(loaded, Preferences.Default, recover: true));
        Assert.Equal(contents, File.ReadAllText(FilePath));
    }

    [Theory]
    [InlineData("interval", "00:00:07")]
    [InlineData("maximumDuration", "00:24:00")]
    [InlineData("mode", "unknown")]
    [InlineData("displacement", "2")]
    public void InvalidValuesRecoverAsOneDocument(string property, string invalid)
    {
        Write(Preferences.Default with { Appearance = Appearance.Light });
        JsonNode document = JsonNode.Parse(File.ReadAllText(FilePath))!;
        document["preferences"]!["session"]![property] = invalid;
        File.WriteAllText(FilePath, document.ToJsonString());
        Assert.Equal(SettingsFileState.Invalid, Store.Load().State);
        Assert.Equal(Preferences.Default, Store.Load().Value);
    }

    [Fact]
    public void InterruptedWriteLeavesTheEarlierFileIntact()
    {
        Write(Preferences.Default);
        byte[] before = File.ReadAllBytes(FilePath);
        using (Store.Prepare(Store.Load(), Preferences.Default with { Appearance = Appearance.Dark }))
        {
            Assert.Single(Directory.EnumerateFiles(_directory, "*.tmp"));
            Assert.Equal(before, File.ReadAllBytes(FilePath));
        }

        Assert.Equal(before, File.ReadAllBytes(FilePath));
        Assert.Empty(Directory.EnumerateFiles(_directory, "*.tmp"));
    }

    [Fact]
    public void OversizedDocumentIsPreservedEvenDuringExplicitRecovery()
    {
        byte[] original = new byte[64 * 1024 + 1];
        File.WriteAllBytes(FilePath, original);

        LoadedPreferences loaded = Store.Load();
        Assert.Equal(SettingsFileState.Unreadable, loaded.State);
        Assert.Equal(Preferences.Default, loaded.Value);
        Assert.Throws<InvalidOperationException>(() => Store.Prepare(loaded, Preferences.Default, recover: true));
        Assert.Equal(original, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public void ReplacementFailurePreservesTheOriginalAndReleasesTheWriteLock()
    {
        Write(Preferences.Default);
        byte[] original = File.ReadAllBytes(FilePath);
        LoadedPreferences loaded = Store.Load();
        Preferences updated = Preferences.Default with { Appearance = Appearance.Dark };
        using (PreferencesStore.PendingWrite pending = Store.Prepare(loaded, updated))
        using (FileStream reader = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<IOException>(() => pending.Commit());
        }

        Assert.Equal(original, File.ReadAllBytes(FilePath));
        Assert.Empty(Directory.EnumerateFiles(_directory, "*.tmp"));
        using PreferencesStore.PendingWrite retry = Store.Prepare(loaded, updated);
        retry.Commit();
        Assert.Equal(updated, Store.Load().Value);
    }

    [Fact]
    public void LegacySingleModifierShortcutIsInvalidAndItsFileIsPreserved()
    {
        Write(Preferences.Default with { EnableHotkey = true });
        JsonNode document = JsonNode.Parse(File.ReadAllText(FilePath))!;
        document["preferences"]!["hotkey"]!["modifiers"] = "control";
        string original = document.ToJsonString();
        File.WriteAllText(FilePath, original);

        LoadedPreferences loaded = Store.Load();
        Assert.Equal(SettingsFileState.Invalid, loaded.State);
        Assert.False(loaded.Value.EnableHotkey);
        Assert.Equal(HotkeyChord.Default, loaded.Value.Hotkey);
        Assert.Equal(original, File.ReadAllText(FilePath));
    }

    [Fact]
    public void ConcurrentWriterIsRejectedWhileLockedAndStaleAfterCommit()
    {
        PreferencesStore first = Store;
        PreferencesStore second = Store;
        LoadedPreferences stale = second.Load();
        Preferences current = Preferences.Default with { Appearance = Appearance.Light };
        using (PreferencesStore.PendingWrite pending = first.Prepare(first.Load(), current))
        {
            Assert.Throws<IOException>(() => second.Prepare(stale, Preferences.Default));
            pending.Commit();
        }

        Assert.Throws<InvalidOperationException>(() => second.Prepare(stale, Preferences.Default));
        Assert.Equal(current, second.Load().Value);
    }

    [Fact]
    public void FileAccessFailureLeavesPreferencesUsableAndPreventsWriting()
    {
        Write(Preferences.Default);
        byte[] before = File.ReadAllBytes(FilePath);
        using (FileStream locked = File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            LoadedPreferences loaded = Store.Load();
            Assert.Equal(SettingsFileState.Unreadable, loaded.State);
            Assert.Equal(Preferences.Default, loaded.Value);
            Assert.Throws<InvalidOperationException>(() => Store.Prepare(loaded, Preferences.Default));
        }

        Assert.Equal(before, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public async Task DiscardingDraftDoesNotChangePreferencesAndSaveCanRestoreAllDefaults()
    {
        Preferences saved = Preferences.Default with
        {
            Appearance = Appearance.Dark,
            MinimizeToTray = false,
            Session = SessionSettings.Default with { Displacement = 4 }
        };
        Write(saved);
        PreferencesCoordinator coordinator = CreateCoordinator(out _);
        Preferences discardedDraft = coordinator.Current with { Appearance = Appearance.Light };
        Assert.NotEqual(discardedDraft, coordinator.Current);
        Assert.Equal(saved, Store.Load().Value);

        using GlobalHotkey hotkey = new((_, _) => null, _ => null);
        Assert.Null(await coordinator.SaveDraftAsync(Preferences.Default, true, false, hotkey));
        Assert.Equal(Preferences.Default, coordinator.Current);
        Assert.Equal(Preferences.Default, Store.Load().Value);
    }

    [Fact]
    public async Task FailedCommitRollsBackWindowsIntegrationsAndPreservesTheSavedFile()
    {
        Write(Preferences.Default);
        byte[] before = File.ReadAllBytes(FilePath);
        StartupRegistration.Entry entry = new(null);
        FileStream? denyReplace = null;
        StartupRegistration startup = new(@"C:\MouJig Test\MouJig.exe", () => entry, (expected, next) =>
        {
            Assert.Equal(expected, entry);
            entry = new(next);
            if (next is not null)
            {
                denyReplace = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
        });
        PreferencesCoordinator coordinator = new(Store, Store.Load(), startup);
        using GlobalHotkey hotkey = new((_, _) => null, _ => null);
        try
        {
            string? result = await coordinator.SaveDraftAsync(
                Preferences.Default with { LaunchWithWindows = true, EnableHotkey = true }, false, true, hotkey);
            Assert.Contains("could not be saved", result);
            Assert.True(entry.IsMissing);
            Assert.Null(hotkey.Current);
            Assert.Equal(Preferences.Default, coordinator.Current);
        }
        finally
        {
            denyReplace?.Dispose();
        }

        Assert.Equal(before, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public async Task OperationalEditsPersistAndSupplyAValidatedSnapshotForTheNextStart()
    {
        PreferencesCoordinator coordinator = CreateCoordinator(out _);
        SessionSettings updated = SessionSettings.Default with { Interval = TimeSpan.FromSeconds(10), Displacement = 3 };
        coordinator.SetSession(updated);
        await coordinator.FlushOperationalAsync();
        SessionSettings reopened = Store.Load().Value.Session;
        Assert.Equal(updated, reopened);
        Assert.Equal(3, reopened.CreateMouseOptions().DisplacementPixels);
        Assert.Equal(TimeSpan.FromSeconds(10), reopened.CreateMouseOptions().Interval);
        coordinator.SetSession(updated with { Interval = TimeSpan.FromSeconds(7) });
        Assert.Equal(updated, coordinator.Current.Session);
    }

    [Fact]
    public void EditingBlocksStartButPreservesAnAvailableStopAndTheEngineAdmissionDecision()
    {
        SessionDisplay ready = new(SessionState.Stopped, null, "Start", true, SessionCommand.Start, null, null, null);
        Assert.Null(ready.WithSettingsGate(editing: true, closing: false).Command);
        Assert.Null(ready.WithSettingsGate(editing: false, closing: true).Command);
        SessionDisplay running = ready with { State = SessionState.Running, CanConfigure = false, Command = SessionCommand.Stop };
        Assert.Equal(SessionCommand.Stop, running.WithSettingsGate(editing: true, closing: false).Command);
        SessionDisplay blocked = ready with { State = SessionState.Faulted, CanConfigure = false, Command = null };
        Assert.False(TrayDisplay.From(blocked.WithSettingsGate(false, false), SessionMode.MouseJiggler).CanOpenSettings);
    }

    [Fact]
    public void TaskbarMinimizeKeepsTheSavedRestoreState()
    {
        WindowPlacement placement = new();
        Assert.False(placement.HideOnResize(FormWindowState.Maximized, minimizeToTray: false));
        Assert.False(placement.HideOnResize(FormWindowState.Minimized, minimizeToTray: false));
        Assert.Equal(FormWindowState.Maximized, placement.RestoreState);
        Assert.True(placement.HideOnResize(FormWindowState.Minimized, minimizeToTray: true));
    }

    private PreferencesCoordinator CreateCoordinator(out StartupRegistration startup)
    {
        startup = new StartupRegistration(@"C:\MouJig Test\MouJig.exe", () => new(null),
            (_, _) => throw new InvalidOperationException("This test must not change startup."));
        return new(Store, Store.Load(), startup);
    }

    private void Write(Preferences preferences)
    {
        using PreferencesStore.PendingWrite write = Store.Prepare(Store.Load(), preferences);
        write.Commit();
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
