using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8,
}

/// <summary>A key combination that works in every program, until it is disposed.</summary>
public sealed class Hotkey : IDisposable
{
    private static int _lastId;

    private readonly nint _window;
    private readonly int _id;

    private Hotkey(nint window, int id)
    {
        _window = window;
        _id = id;
    }

    /// <summary>Returns null when another program already uses the combination.</summary>
    /// <param name="window">Handle of the window that receives the messages.</param>
    /// <param name="modifiers">Keys to hold.</param>
    /// <param name="virtualKey">Windows code of the main key.</param>
    public static Hotkey? TryRegister(nint window, HotkeyModifiers modifiers, int virtualKey)
    {
        var id = Interlocked.Increment(ref _lastId);
        return RegisterHotKey(window, id, (uint)modifiers | ModNoRepeat, (uint)virtualKey)
            ? new Hotkey(window, id)
            : null;
    }

    /// <summary>Tells whether a window message means that this combination was pressed.</summary>
    public bool Matches(int message, nint wParam) => message == WmHotkey && wParam == _id;

    public void Dispose() => UnregisterHotKey(_window, _id);
}
