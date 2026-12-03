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
    public void StartupRejectsInvalidOrOversizedPathsBeforeChangingTheEntry()
    {
        StartupRegistration.Entry missing = new(null);
        Action<StartupRegistration.Entry, string?> rejectWrite = (_, _) => Assert.Fail("Unexpected registry write.");
        Assert.Throws<ArgumentException>("executablePath",
            () => new StartupRegistration("MouJig.exe", () => missing, rejectWrite));

        StartupRegistration longPath = new($@"C:\{new string('x', 250)}\MouJig.exe", () => missing, rejectWrite);
        Assert.Contains("too long", Assert.Throws<InvalidOperationException>(() => longPath.Change(enable: true)).Message);
    }

    [Fact]
    public void StartupCompensationPreservesAnExternallyChangedEntry()
    {
        StartupRegistration.Entry entry = new(null);
        StartupRegistration startup = new(@"C:\MouJig.exe", () => entry, (expected, value) =>
        {
            if (entry != expected)
            {
                throw new InvalidOperationException("The entry changed.");
            }

            entry = new(value);
        });
        Action undo = Assert.IsType<Action>(startup.Change(enable: true));
        StartupRegistration.Entry external = new(@"C:\Other.exe");
        entry = external;

        Assert.Throws<InvalidOperationException>(undo);
        Assert.Same(external, entry);
        Assert.Contains("unrecognized", startup.GetWarning(requested: false));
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

    [Fact]
    public void RetainedCandidateNeverDispatchesAndIsReleasedOnDispose()
    {
        HotkeyChord original = HotkeyChord.Default;
        HotkeyChord candidate = original with { Key = 'X' };
        Dictionary<int, HotkeyChord> acquired = [];
        bool refuseRelease = true;
        using GlobalHotkey hotkey = new((id, chord) =>
        {
            acquired.Add(id, chord);
            return null;
        }, id =>
        {
            if (refuseRelease)
            {
                return 5;
            }

            Assert.True(acquired.Remove(id));
            return null;
        });
        hotkey.Change(original);

        Assert.Contains("both registrations", Assert.Throws<Win32Exception>(() => hotkey.Change(candidate)).Message);
        Assert.Equal(2, acquired.Count);
        int originalId = Assert.Single(acquired, registration => registration.Value == original).Key;
        int candidateId = Assert.Single(acquired, registration => registration.Value == candidate).Key;
        Assert.True(hotkey.Matches(originalId, MessageData(original)));
        Assert.False(hotkey.Matches(candidateId, MessageData(candidate)));

        refuseRelease = false;
        hotkey.Dispose();
        Assert.Empty(acquired);
        Assert.False(hotkey.Matches(originalId, MessageData(original)));
    }

    [Theory]
    [InlineData(0, 'A')]
    [InlineData(8, 'A')]
    [InlineData(2, '?')]
    [InlineData(1, 'A')]
    [InlineData(2, 'C')]
    [InlineData(4, 'A')]
    [InlineData(11, 'J')]
    [InlineData(3, '?')]
    public void InvalidShortcutNeverReachesWindows(int modifiers, char key)
    {
        using GlobalHotkey hotkey = new((_, _) => throw new InvalidOperationException("Unexpected native call."), _ => null);
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => hotkey.Change(new HotkeyChord((HotkeyModifiers)modifiers, key)));
        Assert.Contains("Choose at least two modifiers", ex.Message);
    }

    [Theory]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'J')]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Shift, '7')]
    [InlineData(HotkeyModifiers.Alt | HotkeyModifiers.Shift, 'A')]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 'Z')]
    public void SupportedModifierPairsAndTripleReachRegistration(HotkeyModifiers modifiers, char key)
    {
        HotkeyChord chord = new(modifiers, key);
        using GlobalHotkey hotkey = new((_, candidate) =>
        {
            Assert.Equal(chord, candidate);
            return null;
        }, _ => null);
        hotkey.Change(chord);
        Assert.Equal(chord, hotkey.Current);
    }

    private static nint MessageData(HotkeyChord chord) => (nint)((chord.Key << 16) | (int)chord.Modifiers);
}
