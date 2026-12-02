using System.ComponentModel;
using MouJig.Infrastructure.Windows;
using Xunit;

namespace MouJig.UnitTests;

public sealed class WindowsSettingsTests
{
    [Fact]
    public void StartupRequiresAnExplicitWriteAndQuotesAnExecutablePathWithSpaces()
    {
        StartupRegistration.Entry entry = new(null);
        StartupRegistration startup = new(@"C:\Portable Apps\MouJig.exe", () => entry, (_, value) => entry = new(value));
        Assert.NotNull(startup.GetWarning(requested: true));
        Assert.True(entry.IsMissing);
        Action undo = Assert.IsType<Action>(startup.Change(enable: true));
        Assert.Equal("\"C:\\Portable Apps\\MouJig.exe\" --moujig-windows-startup", entry.Command);
        Assert.Null(startup.GetWarning(requested: true));
        undo();
        Assert.True(entry.IsMissing);
    }

    [Fact]
    public void StartupDetectsAMovedExecutableAndRequiresExplicitCorrection()
    {
        StartupRegistration.Entry entry = new("\"C:\\Previous Folder\\MouJig.exe\" --moujig-windows-startup");
        StartupRegistration startup = new(@"C:\Current Folder\MouJig.exe", () => entry, (expected, next) =>
        {
            Assert.Equal(expected, entry);
            entry = new(next);
        });
        Assert.Contains("another MouJig location", startup.GetWarning(requested: true));
        Assert.Contains("Previous Folder", entry.Command);
        startup.Change(enable: true);
        Assert.Contains("Current Folder", entry.Command);
        startup.Change(enable: false);
        Assert.True(entry.IsMissing);
    }

    [Theory]
    [InlineData("\"C:\\Another App\\Other.exe\"")]
    [InlineData(null)]
    public void StartupPreservesForeignValues(string? command)
    {
        StartupRegistration.Entry entry = new(command, IsForeign: command is null);
        StartupRegistration startup = new(@"C:\MouJig.exe", () => entry, (_, _) => Assert.Fail("Unexpected registry write."));
        Assert.Contains("unrecognized", startup.GetWarning(requested: false));
        Assert.Throws<InvalidOperationException>(() => startup.Change(enable: true));
        Assert.Throws<InvalidOperationException>(() => startup.Change(enable: false));
    }

    [Fact]
    public void HotkeyConflictKeepsPreviousRegistrationAndChangeReleasesIt()
    {
        HotkeyChord original = HotkeyChord.Default;
        HotkeyChord conflicting = original with { Key = 'K' };
        HotkeyChord replacement = original with { Key = 'L' };
        Dictionary<int, HotkeyChord> acquired = [];
        GlobalHotkey hotkey = new((id, chord) =>
        {
            if (chord == conflicting)
            {
                return 1409;
            }

            acquired.Add(id, chord);
            return null;
        }, id =>
        {
            Assert.True(acquired.Remove(id));
            return null;
        });

        using (hotkey)
        {
            hotkey.Change(original);
            int originalId = Assert.Single(acquired).Key;
            Assert.Throws<Win32Exception>(() => hotkey.Change(conflicting));
            Assert.Equal(original, hotkey.Current);
            Assert.True(hotkey.Matches(originalId, MessageData(original)));

            hotkey.Change(replacement);
            int replacementId = Assert.Single(acquired).Key;
            Assert.False(hotkey.Matches(originalId, MessageData(original)));
            Assert.False(hotkey.Matches(replacementId, MessageData(original)));
            Assert.True(hotkey.Matches(replacementId, MessageData(replacement)));
            hotkey.Change(null);
            Assert.Empty(acquired);
            hotkey.Change(original);
        }

        Assert.Empty(acquired);
    }

    [Fact]
    public void FailedShortcutReleaseKeepsOriginalAndDiscardsCandidate()
    {
        HotkeyChord original = HotkeyChord.Default;
        HotkeyChord replacement = original with { Key = 'X' };
        Dictionary<int, HotkeyChord> acquired = [];
        bool refuseRelease = true;
        using GlobalHotkey hotkey = new((id, chord) =>
        {
            acquired.Add(id, chord);
            return null;
        }, id =>
        {
            if (refuseRelease && acquired[id] == original)
            {
                return 5;
            }

            acquired.Remove(id);
            return null;
        });
        hotkey.Change(original);
        Assert.Throws<Win32Exception>(() => hotkey.Change(replacement));
        Assert.Equal(original, Assert.Single(acquired).Value);
        Assert.Equal(original, hotkey.Current);
        refuseRelease = false;
        hotkey.Change(null);
        Assert.Empty(acquired);
    }

    [Theory]
    [InlineData(0, 'A')]
    [InlineData(8, 'A')]
    [InlineData(2, '?')]
    public void InvalidShortcutNeverReachesWindows(int modifiers, char key)
    {
        using GlobalHotkey hotkey = new((_, _) => throw new InvalidOperationException("Unexpected native call."), _ => null);
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => hotkey.Change(new HotkeyChord((HotkeyModifiers)modifiers, key)));
        Assert.Contains("Choose a modifier", ex.Message);
    }

    private static nint MessageData(HotkeyChord chord) => (nint)((chord.Key << 16) | (int)chord.Modifiers);
}
