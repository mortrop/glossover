using System.Runtime.InteropServices;
using Glossover.Core.Imaging;

namespace Glossover.Linux.X11;

/// <summary>
/// Changes windows of this app in ways that the interface library does not know. They are X11
/// windows also under Wayland, because Wayland does not let a program lay a window over others.
/// </summary>
public static unsafe partial class XWindow
{
    private const int VisibleShape = 0, InputShape = 2;

    // The connection of the interface library cannot be used from here
    private static readonly Lazy<nint> Connection = new(() => OpenDisplay(0));

    private static nint _keyboardUser;

    /// <summary>The window with the keyboard.</summary>
    public static nint Focused
    {
        get
        {
            _ = GetInputFocus(Display, out var window, out _);
            return window;
        }
    }

    /// <summary>Whether windows can be transparent. Without a compositor, for example in a bare i3, they are black there.</summary>
    public static bool CanBeTransparent => GetOwner(Display, InternAtom(Display, "_NET_WM_CM_S0", 0)) != 0;

    private static nint Display => Connection.Value;

    /// <summary>
    /// Puts the window over everything, also over a game on the full screen, and lets nothing but
    /// the app move it. Has to be called before the window is shown.
    /// </summary>
    public static void MakeOverlay(nint window)
    {
        const nuint overrideRedirect = 1 << 9;
        const int offset = 88, size = 112;
        var attributes = stackalloc byte[size];
        new Span<byte>(attributes, size).Clear();
        *(int*)(attributes + offset) = 1;
        _ = ChangeAttributes(Display, window, overrideRedirect, attributes);
        _ = Sync(Display, 0);
    }

    /// <summary>Lets the mouse through.</summary>
    public static void MakeClickThrough(nint window)
    {
        SetShape(Display, window, InputShape, 0, 0, 0, 0, 0, 0);
        _ = Sync(Display, 0);
    }

    /// <summary>Cuts everything but these places out of the window. They are measured from its corner.</summary>
    public static void CutOut(nint window, IEnumerable<PixelRect> places)
    {
        ShortRect[] parts = [.. places.Select(place => new ShortRect((short)place.X, (short)place.Y, (ushort)place.Width, (ushort)place.Height))];
        fixed (ShortRect* first = parts) SetShape(Display, window, VisibleShape, 0, 0, (nint)first, parts.Length, 0, 0);
        _ = Sync(Display, 0);
    }

    /// <summary>Gives the keyboard to the window.</summary>
    /// <returns>The window that had it, to give it back later. X11 would not do that on its own.</returns>
    public static nint Focus(nint window)
    {
        const int revertToPointerRoot = 1;
        var previous = Focused;
        _ = SetInputFocus(Display, window, revertToPointerRoot, 0);
        _ = Sync(Display, 0);
        _keyboardUser = window;
        return previous;
    }

    /// <summary>
    /// Whether the window belongs to a program. When no X11 program has the keyboard, a window manager
    /// gives it to a tiny window of its own or to none.
    /// </summary>
    public static bool IsWindow(nint window)
    {
        if (window <= 1) return false;
        if (GetGeometry(Display, window, out _, out _, out _, out var width, out var height, out _, out _) == 0) return false;
        if (width > 1 || height > 1) return true;

        // Programs also have such windows for the keyboard, but inside of others
        if (QueryTree(Display, window, out var root, out var parent, out var children, out _) == 0) return false;
        if (children != 0) _ = Free(children);
        return parent != root;
    }

    /// <summary>
    /// Tells the window that got the keyboard from <see cref="Focus"/> about a key. A compositor
    /// may have taken the focus away from it in the meantime.
    /// </summary>
    /// <param name="key">Its number in the kernel.</param>
    /// <param name="state">Modifiers and the layout.</param>
    /// <param name="isPressed">False when it has been released.</param>
    public static void SendKey(uint key, uint state, bool isPressed)
    {
        const int press = 2, release = 3, firstKey = 8;
        var window = _keyboardUser;
        if (!IsWindow(window)) return;
        var message = new KeyMessage
        {
            Type = isPressed ? press : release,
            Display = Display,
            Window = window,
            Root = DefaultRootWindow(Display),
            Time = (nuint)(uint)Environment.TickCount,
            State = state,
            Key = key + firstKey,
            IsSameScreen = 1,
        };
        _ = SendEvent(Display, window, 0, 0, &message);
        _ = Sync(Display, 0);
    }

    /// <summary>
    /// Tells the compositor again where the window is. COSMIC learns that it is an overlay only when
    /// it appears, and forgets the places from before that.
    /// </summary>
    public static void RepeatPosition(nint window, int x, int y)
    {
        // Without a change there would be no message
        _ = Move(Display, window, x + 1, y);
        _ = Move(Display, window, x, y);
        _ = Sync(Display, 0);
    }

    public static void BringToFront(nint window)
    {
        _ = Raise(Display, window);
        _ = Sync(Display, 0);
    }

    [LibraryImport("libX11.so.6", EntryPoint = "XOpenDisplay")]
    private static partial nint OpenDisplay(nint name);

    [LibraryImport("libX11.so.6", EntryPoint = "XSync")]
    private static partial int Sync(nint display, int discard);

    [LibraryImport("libX11.so.6", EntryPoint = "XChangeWindowAttributes")]
    private static partial int ChangeAttributes(nint display, nint window, nuint mask, byte* attributes);

    [LibraryImport("libX11.so.6", EntryPoint = "XDefaultRootWindow")]
    private static partial nint DefaultRootWindow(nint display);

    [LibraryImport("libX11.so.6", EntryPoint = "XSendEvent")]
    private static partial int SendEvent(nint display, nint window, int propagate, nint mask, KeyMessage* message);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetInputFocus")]
    private static partial int GetInputFocus(nint display, out nint window, out int revertTo);

    [LibraryImport("libX11.so.6", EntryPoint = "XSetInputFocus")]
    private static partial int SetInputFocus(nint display, nint window, int revertTo, nint time);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetGeometry")]
    private static partial int GetGeometry(
        nint display, nint window, out nint root, out int x, out int y, out uint width, out uint height, out uint border, out uint depth);

    [LibraryImport("libX11.so.6", EntryPoint = "XQueryTree")]
    private static partial int QueryTree(nint display, nint window, out nint root, out nint parent, out nint children, out uint count);

    [LibraryImport("libX11.so.6", EntryPoint = "XFree")]
    private static partial int Free(nint data);

    [LibraryImport("libX11.so.6", EntryPoint = "XMoveWindow")]
    private static partial int Move(nint display, nint window, int x, int y);

    [LibraryImport("libX11.so.6", EntryPoint = "XRaiseWindow")]
    private static partial int Raise(nint display, nint window);

    [LibraryImport("libXext.so.6", EntryPoint = "XShapeCombineRectangles")]
    private static partial void SetShape(
        nint display, nint window, int kind, int x, int y, nint rectangles, int count, int operation, int order);

    [LibraryImport("libX11.so.6", EntryPoint = "XInternAtom", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint InternAtom(nint display, string name, int onlyIfExists);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetSelectionOwner")]
    private static partial nint GetOwner(nint display, nint selection);

    private readonly record struct ShortRect(short X, short Y, ushort Width, ushort Height);

    // As large as any message of X11
    [StructLayout(LayoutKind.Sequential, Size = 192)]
    private struct KeyMessage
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
        public int IsSameScreen;
    }
}
