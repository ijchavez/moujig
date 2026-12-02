using Microsoft.Win32;

namespace MouJig.Infrastructure.Windows;

public sealed class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MouJig";
    private const string StartupArgument = "\" --moujig-windows-startup";
    private readonly Func<Entry> _read;
    private readonly Action<Entry, string?> _replace;
    private readonly string _command;

    public StartupRegistration(string executablePath) : this(executablePath, ReadEntry, ReplaceEntry)
    {
    }

    internal StartupRegistration(string executablePath, Func<Entry> read, Action<Entry, string?> replace)
    {
        if (!Path.IsPathFullyQualified(executablePath) || executablePath.Contains('"'))
        {
            throw new ArgumentException("Windows startup requires an absolute MouJig executable path.", nameof(executablePath));
        }

        _command = $"\"{executablePath}{StartupArgument}";
        _read = read;
        _replace = replace;
    }

    public string? GetWarning(bool requested)
    {
        Entry current = _read();
        if (!current.IsMissing && !IsOwned(current))
        {
            return "The MouJig startup entry is occupied by an unrecognized value. It has been left in place.";
        }

        if (requested && !IsCurrent(current))
        {
            return current.IsMissing
                ? "The saved startup preference is on, but its Windows entry is missing. Select Apply Windows startup preference to restore it."
                : "The Windows startup entry points to another MouJig location. Select Apply Windows startup preference to update it.";
        }

        return !requested && !current.IsMissing
            ? "A MouJig startup entry exists while the saved preference is off. Select Apply Windows startup preference to remove it."
            : null;
    }

    public Action? Change(bool enable)
    {
        Entry before = _read();
        if (enable ? IsCurrent(before) : before.IsMissing)
        {
            return null;
        }

        if (!before.IsMissing && !IsOwned(before))
        {
            throw new InvalidOperationException("MouJig cannot change an unrecognized Windows startup entry.");
        }

        if (enable && !string.Equals(Path.GetExtension(_command[1..^StartupArgument.Length]), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Open the MouJig executable to enable Windows startup.");
        }

        if (enable && _command.Length > 260)
        {
            throw new InvalidOperationException("The MouJig path is too long for Windows startup. Move it to a shorter path before enabling startup.");
        }

        string? desired = enable ? _command : null;
        _replace(before, desired);
        return () => _replace(new Entry(desired), before.Command);
    }

    private bool IsCurrent(Entry entry) =>
        string.Equals(entry.Command, _command, StringComparison.OrdinalIgnoreCase);

    private static bool IsOwned(Entry entry)
    {
        if (entry.Command is not { } command || !command.StartsWith('"') ||
            !command.EndsWith(StartupArgument, StringComparison.Ordinal) ||
            command.Length <= StartupArgument.Length + 1)
        {
            return false;
        }

        string path = command[1..^StartupArgument.Length];
        return !path.Contains('"') && Path.IsPathFullyQualified(path) &&
            string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase);
    }

    private static Entry ReadEntry()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
        return ReadEntry(key);
    }

    private static Entry ReadEntry(RegistryKey? key) =>
        key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) switch
        {
            null => new Entry(null),
            string text when key.GetValueKind(ValueName) == RegistryValueKind.String => new Entry(text),
            _ => new Entry(null, IsForeign: true)
        };

    private static void ReplaceEntry(Entry expected, string? command)
    {
        using RegistryKey? key = command is null
            ? Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
            : Registry.CurrentUser.CreateSubKey(RunKey);
        if (ReadEntry(key) != expected)
        {
            throw new InvalidOperationException("The Windows startup entry changed. Review Settings before trying again.");
        }

        if (command is null)
        {
            key?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        else
        {
            (key ?? throw new IOException("MouJig could not open the Windows startup key."))
                .SetValue(ValueName, command, RegistryValueKind.String);
        }
    }

    internal sealed record Entry(string? Command, bool IsForeign = false)
    {
        public bool IsMissing => Command is null && !IsForeign;
    }
}
