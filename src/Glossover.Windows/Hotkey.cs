using Glossover.Core.Input;
using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

/// <summary>A key combination that works in every program, until it is disposed.</summary>
public sealed class Hotkey : IDisposable
{
    private static int _lastId;

    private readonly nint _window;
    private readonly int _id;
    private readonly HotkeyKey _key;

    private Hotkey(nint window, int id, HotkeyKey key)
    {
        _window = window;
        _id = id;
        _key = key;
    }

    /// <summary>Whether the main key is still held. Windows does not report when it is released.</summary>
    public bool IsHeld => GetAsyncKeyState((int)_key) < 0;

    /// <summary>Returns null when another program already uses the combination.</summary>
    /// <param name="window">Handle of the window that receives the messages.</param>
    /// <param name="modifiers">Keys to hold.</param>
    /// <param name="key">The main key.</param>
    public static Hotkey? TryRegister(nint window, HotkeyModifiers modifiers, HotkeyKey key)
    {
        var id = Interlocked.Increment(ref _lastId);
        return RegisterHotKey(window, id, (uint)modifiers | ModNoRepeat, (uint)key)
            ? new Hotkey(window, id, key)
            : null;
    }

    /// <summary>Tells whether a window message means that this combination was pressed.</summary>
    public bool Matches(int message, nint wParam) => message == WmHotkey && wParam == _id;

    public void Dispose() => UnregisterHotKey(_window, _id);
}
