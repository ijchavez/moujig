using System.ComponentModel;

namespace MouJig.Infrastructure.Windows;

[Flags]
public enum HotkeyModifiers
{
    Alt = 1,
    Control = 2,
    Shift = 4
}

public readonly record struct HotkeyChord(HotkeyModifiers Modifiers, char Key)
{
    public static HotkeyChord Default => new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'J');

    public bool IsValid() => Modifiers is (HotkeyModifiers.Control | HotkeyModifiers.Alt)
        or (HotkeyModifiers.Control | HotkeyModifiers.Shift)
        or (HotkeyModifiers.Alt | HotkeyModifiers.Shift)
        or (HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift) &&
        Key is (>= 'A' and <= 'Z') or (>= '0' and <= '9');
}

public sealed class GlobalHotkey : IDisposable
{
    public const int Message = 0x0312;
    private readonly Func<int, HotkeyChord, int?> _register;
    private readonly Func<int, int?> _unregister;
    private readonly HashSet<int> _registered = [];
    private int _nextId = 1;
    private int? _activeId;
    private bool _disposed;

    public GlobalHotkey(nint window) :
        this((id, chord) => NativeHotkeys.Register(window, id, chord), id => NativeHotkeys.Unregister(window, id))
    {
    }

    internal GlobalHotkey(Func<int, HotkeyChord, int?> register, Func<int, int?> unregister)
    {
        _register = register;
        _unregister = unregister;
    }

    public HotkeyChord? Current { get; private set; }

    public bool Matches(nint id, nint data) => _activeId is { } active && id == active &&
        Current is { } chord && (ushort)data == (ushort)chord.Modifiers &&
        (ushort)(data >> 16) == chord.Key;

    public void Change(HotkeyChord? desired)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Current == desired)
        {
            return;
        }

        int? nextId = null;
        if (desired is { } chord)
        {
            if (!chord.IsValid())
            {
                throw new InvalidOperationException("Choose at least two modifiers and a letter or number for the global shortcut.");
            }

            int id = AllocateId();
            if (_register(id, chord) is { } registrationError)
            {
                throw new Win32Exception(registrationError,
                    "Windows could not register the shortcut. It may already be in use.");
            }

            _registered.Add(id);
            nextId = id;
        }

        if (_activeId is { } previous && Release(previous) is { } releaseError)
        {
            bool candidateRetained = nextId is { } candidate && Release(candidate) is not null;
            throw new Win32Exception(releaseError, candidateRetained
                ? "Windows kept both registrations. The previous shortcut remains active. Exit MouJig to release the unused registration."
                : "Windows could not release the previous shortcut. It remains active.");
        }

        _activeId = nextId;
        Current = desired;
    }

    private int AllocateId()
    {
        const int maximumId = 0xBFFF;
        for (int remaining = maximumId; remaining > 0; remaining--)
        {
            int id = _nextId;
            _nextId = id == maximumId ? 1 : id + 1;
            if (!_registered.Contains(id))
            {
                return id;
            }
        }

        throw new InvalidOperationException("Windows shortcut registrations are exhausted. Reopen MouJig.");
    }

    private int? Release(int id)
    {
        int? error = _unregister(id);
        if (error is null)
        {
            _registered.Remove(id);
        }

        return error;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _activeId = null;
        Current = null;
        foreach (int id in _registered.ToArray())
        {
            Release(id);
        }
    }
}
