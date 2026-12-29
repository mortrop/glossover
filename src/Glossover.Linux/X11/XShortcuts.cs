using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Glossover.Core.Input;
using Glossover.Linux.Shortcuts;

namespace Glossover.Linux.X11;

/// <summary>
/// Shortcuts on desktops without Wayland. X11 sends the keys to the app itself, so nothing has to
/// be added to the desktop, and they work only as long as the app does.
/// </summary>
internal sealed unsafe partial class XShortcuts : IDesktopShortcuts
{
    private const uint Shift = 1 << 0, CapsLock = 1 << 1, Control = 1 << 2, Alt = 1 << 3, NumLock = 1 << 4, Super = 1 << 6;

    private static volatile bool _hasFailed;

    private readonly nint _display;
    private readonly nint _root;
    private readonly Action<string> _run;
    private volatile Dictionary<(uint Modifiers, uint Key), string> _commands = [];

    private XShortcuts(nint display, Action<string> run)
    {
        _display = display;
        _root = DefaultRootWindow(display);
        _run = run;

        // Otherwise a held key looks as if it was pressed many times
        SetRepeat(display, 1, 0);
        new Thread(Listen) { IsBackground = true, Name = "X11 shortcuts" }.Start();
    }

    public bool IsOptional => false;

    public bool AreAdded => true;

    /// <param name="run">Called on another thread with the command of the pressed shortcut.</param>
    public static XShortcuts? TryCreate(Action<string> run) => OpenDisplay(0) is not 0 and var display ? new XShortcuts(display, run) : null;

    public bool IsTaken(HotkeyModifiers modifiers, HotkeyKey key)
    {
        var (state, code) = ToX11(modifiers, key);
        if (code == 0 || _commands.ContainsKey((state, code))) return false;
        var isFree = TryGrab(state, code);
        foreach (var locks in Locks) _ = Release(_display, (int)code, state | locks, _root);
        _ = Synchronize(_display, 0);
        return !isFree;
    }

    public bool Set(IReadOnlyCollection<DesktopShortcut> shortcuts)
    {
        const int anyKey = 0;
        const uint anyModifiers = 1 << 15;
        _ = Release(_display, anyKey, anyModifiers, _root);

        var commands = new Dictionary<(uint, uint), string>();
        foreach (var shortcut in shortcuts)
        {
            var keys = ToX11(shortcut.Modifiers, shortcut.Key);

            // Another program may have the same keys. The other shortcuts have to work even then.
            if (keys.Key != 0 && TryGrab(keys.Modifiers, keys.Key)) commands[keys] = shortcut.Command;
        }

        _commands = commands;
        return true;
    }

    // X11 does not ignore the locks by itself
    private static ReadOnlySpan<uint> Locks => [0, CapsLock, NumLock, CapsLock | NumLock];

    private bool TryGrab(uint modifiers, uint key)
    {
        const int asynchronous = 1;
        _hasFailed = false;
        _ = Synchronize(_display, 0);
        var previous = SetErrorHandler(&OnError);
        foreach (var locks in Locks) _ = Grab(_display, (int)key, modifiers | locks, _root, 0, asynchronous, asynchronous);
        _ = Synchronize(_display, 0);
        SetErrorHandler(previous);
        return !_hasFailed;
    }

    private (uint Modifiers, uint Key) ToX11(HotkeyModifiers modifiers, HotkeyKey key)
    {
        uint state = 0;
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) state |= Shift;
        if (modifiers.HasFlag(HotkeyModifiers.Control)) state |= Control;
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) state |= Alt;
        if (modifiers.HasFlag(HotkeyModifiers.Windows)) state |= Super;
        return (state, FindKey(_display, FindSymbol(KeyNames.ToXkb(key))));
    }

    private void Listen()
    {
        const int pressed = 2, released = 3;
        uint held = 0;
        while (true)
        {
            _ = NextEvent(_display, out var change);
            if (change.Type == released && change.Key == held) held = 0;
            if (change.Type != pressed || change.Key == held) continue;
            held = change.Key;
            if (_commands.TryGetValue((change.State & (Shift | Control | Alt | Super), change.Key), out var command)) _run(command);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int OnError(nint display, nint error)
    {
        _hasFailed = true;
        return 0;
    }

    [LibraryImport("libX11.so.6", EntryPoint = "XOpenDisplay")]
    private static partial nint OpenDisplay(nint name);

    [LibraryImport("libX11.so.6", EntryPoint = "XDefaultRootWindow")]
    private static partial nint DefaultRootWindow(nint display);

    [LibraryImport("libX11.so.6", EntryPoint = "XSync")]
    private static partial int Synchronize(nint display, int discard);

    [LibraryImport("libX11.so.6", EntryPoint = "XSetErrorHandler")]
    private static partial delegate* unmanaged[Cdecl]<nint, nint, int> SetErrorHandler(delegate* unmanaged[Cdecl]<nint, nint, int> handler);

    [LibraryImport("libX11.so.6", EntryPoint = "XkbSetDetectableAutoRepeat")]
    private static partial int SetRepeat(nint display, int isDetectable, nint isSupported);

    [LibraryImport("libX11.so.6", EntryPoint = "XStringToKeysym", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nuint FindSymbol(string name);

    [LibraryImport("libX11.so.6", EntryPoint = "XKeysymToKeycode")]
    private static partial byte FindKey(nint display, nuint symbol);

    [LibraryImport("libX11.so.6", EntryPoint = "XGrabKey")]
    private static partial int Grab(nint display, int key, uint modifiers, nint window, int alsoToOwner, int pointerMode, int keyboardMode);

    [LibraryImport("libX11.so.6", EntryPoint = "XUngrabKey")]
    private static partial int Release(nint display, int key, uint modifiers, nint window);

    [LibraryImport("libX11.so.6", EntryPoint = "XNextEvent")]
    private static partial int NextEvent(nint display, out KeyChange change);

    // As large as any message of X11
    [StructLayout(LayoutKind.Sequential, Size = 192)]
    private struct KeyChange
    {
        public int Type;
        public nuint Serial;
        public int IsSent;
        public nint Display;
        public nint Window;
        public nint Root;
        public nint Child;
        public nuint Time;
        public int X;
        public int Y;
        public int RootX;
        public int RootY;
        public uint State;
        public uint Key;
    }
}
