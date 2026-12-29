using System.Runtime.InteropServices;
using Glossover.Core.Imaging;

namespace Glossover.Linux.X11;

/// <summary>Windows of X11 programs, as the window manager lists them, and pictures of them.</summary>
internal sealed unsafe partial class XScreen
{
    private readonly Lock _lock = new();
    private readonly nint _display;
    private readonly nint _root;
    private readonly string _ownApp;
    private readonly Dictionary<string, nint> _names = [];

    private XScreen(nint display, string ownApp)
    {
        _display = display;
        _root = DefaultRootWindow(display);
        _ownApp = ownApp;
        new Thread(ListenForChanges) { IsBackground = true, Name = "X11 windows" }.Start();
    }

    /// <summary>Raised on another thread when the user switches to another window.</summary>
    public event Action? ForegroundChanged;

    /// <summary>Windows that the user can see, from the top to the bottom. Some may be covered.</summary>
    public IReadOnlyList<XAppWindow> Windows
    {
        get
        {
            lock (_lock) return [.. ReadNumbers(_root, "_NET_CLIENT_LIST_STACKING").Reverse().Select(Describe).Where(window => window.IsShown)];
        }
    }

    /// <summary>The window that the user works in. Null when it does not belong to an X11 program.</summary>
    public XAppWindow? Foreground
    {
        get
        {
            // Under Wayland the desktop may write there a window of its own, which is not in the list
            lock (_lock) return Active is not 0 and var window && IsOpen(window) ? Describe(window) : null;
        }
    }

    /// <summary>
    /// Whether the user works in a window that X11 does not know. It may cover all others, and nothing
    /// tells where it is.
    /// </summary>
    public bool IsUnknownInUse
    {
        get
        {
            // Overlays of this app are not in the list either
            lock (_lock) return CurrentDesktop.IsWayland && Active is var window && !IsOpen(window) && IsForeign(Describe(window));
        }
    }

    private nint Active => ReadNumbers(_root, "_NET_ACTIVE_WINDOW") is [var window, ..] ? window : 0;

    /// <param name="ownApp">The class of windows of this app.</param>
    public static XScreen? TryOpen(string ownApp) => OpenDisplay(0) is not 0 and var display ? new XScreen(display, ownApp) : null;

    public bool IsForeign(XAppWindow window) => window.Program != _ownApp;

    public bool IsOpen(nint window)
    {
        lock (_lock) return ReadNumbers(_root, "_NET_CLIENT_LIST").Contains(window);
    }

    /// <summary>Whether the user can see the window, unless something covers it.</summary>
    public bool IsShown(nint window)
    {
        const nint everyWorkspace = -1;
        lock (_lock)
        {
            var kinds = ReadNumbers(window, "_NET_WM_WINDOW_TYPE");
            return !ReadNumbers(window, "_NET_WM_STATE").Contains(Name("_NET_WM_STATE_HIDDEN"))
                && !kinds.Contains(Name("_NET_WM_WINDOW_TYPE_DESKTOP"))
                && !kinds.Contains(Name("_NET_WM_WINDOW_TYPE_DOCK"))
                && (ReadNumbers(window, "_NET_WM_DESKTOP") is not [var workspace, ..]
                    || (int)workspace == everyWorkspace
                    || ReadNumbers(_root, "_NET_CURRENT_DESKTOP") is not [var current, ..]
                    || workspace == current)
                && !BoundsOf(window).IsEmpty;
        }
    }

    /// <summary>The window with its frame, but without a shadow.</summary>
    public PixelRect BoundsOf(nint window)
    {
        lock (_lock)
        {
            // Left, right, top and bottom. The shadow is inside the window when a program draws the frame itself.
            var place = PlaceOf(window);
            if (ReadNumbers(window, "_GTK_FRAME_EXTENTS") is [var left, var right, var top, var bottom])
                return PixelRect.FromEdges(place.X + (int)left, place.Y + (int)top, place.Right - (int)right, place.Bottom - (int)bottom);
            return ReadNumbers(window, "_NET_FRAME_EXTENTS") is [var before, var after, var above, var below]
                ? PixelRect.FromEdges(place.X - (int)before, place.Y - (int)above, place.Right + (int)after, place.Bottom + (int)below)
                : place;
        }
    }

    /// <summary>Places of windows of other programs that lie over this one.</summary>
    public IEnumerable<PixelRect> PlacesOver(XAppWindow window) =>
        Windows.TakeWhile(other => !other.Equals(window)).Where(IsForeign).Select(other => other.Bounds);

    /// <summary>Takes a picture of a part of the window, also when something lies over it.</summary>
    /// <param name="area">A place on the screen.</param>
    /// <returns>Null when it is not possible.</returns>
    public ImageFrame? Take(XAppWindow window, PixelRect area)
    {
        const int automatic = 0;
        lock (_lock)
        {
            // Only the outermost window has a picture. The window manager may have put this one into a frame.
            var outermost = window.Handle;
            while (QueryTree(_display, outermost, out _, out var parent, out var children, out _) != 0)
            {
                if (children != 0) _ = Free(children);
                if (parent == _root || parent == 0) break;
                outermost = parent;
            }

            var place = PlaceOf(outermost);
            area = area.Intersect(place);
            if (area.IsEmpty) return null;

            // A window has a new picture after every change of its size
            RedirectWindow(_display, outermost, automatic);
            var picture = NameWindowPixmap(_display, outermost);
            var result = Read(picture, area.Offset(-place.X, -place.Y));
            _ = FreePixmap(_display, picture);
            return result;
        }
    }

    /// <summary>Takes a picture of everything in a place on the screen. Works only without Wayland.</summary>
    public ImageFrame? Take(PixelRect area)
    {
        lock (_lock) return Read(_root, area);
    }

    private ImageFrame? Read(nint drawable, PixelRect area)
    {
        const int pixmapFormat = 2;
        var image = GetImage(_display, drawable, area.X, area.Y, (uint)area.Width, (uint)area.Height, nuint.MaxValue, pixmapFormat);
        if (image is null) return null;
        try
        {
            if (image->BitsPerPixel != ImageFrame.BytesPerPixel * 8) return null;
            var pixels = new Span<byte>(image->Data, image->BytesPerLine * image->Height).ToArray();
            return new ImageFrame(pixels, image->Width, image->Height, image->BytesPerLine);
        }
        finally
        {
            _ = DestroyImage(image);
        }
    }

    // The name of the program itself is the second one in its class
    private XAppWindow Describe(nint window) => new(
        this,
        window,
        ReadText(window, "_NET_WM_NAME") ?? ReadText(window, "WM_NAME"),
        ReadText(window, "WM_CLASS")?.Split('\0') is [_, { Length: > 0 } program, ..] ? program : null);

    private PixelRect PlaceOf(nint window)
    {
        if (GetGeometry(_display, window, out _, out _, out _, out var width, out var height, out _, out _) == 0) return default;
        _ = TranslateCoordinates(_display, window, _root, 0, 0, out var x, out var y, out _);
        return new PixelRect(x, y, (int)width, (int)height);
    }

    private string? ReadText(nint window, string property) =>
        ReadProperty(window, property, sizeof(byte)) is { Length: > 0 } text ? System.Text.Encoding.UTF8.GetString(text).TrimEnd('\0') : null;

    private nint[] ReadNumbers(nint window, string property) =>
        MemoryMarshal.Cast<byte, nint>(ReadProperty(window, property, sizeof(nint))).ToArray();

    private byte[] ReadProperty(nint window, string property, int itemSize)
    {
        const int longest = 4096, success = 0;
        if (GetWindowProperty(
            _display, window, Name(property), 0, longest, 0, 0, out _, out var bits, out var count, out _, out var data) != success) return [];

        // Numbers of 32 bits come in the size of a pointer
        var isExpected = bits == (itemSize == sizeof(byte) ? 8 : 32);
        var result = isExpected ? new Span<byte>(data, (int)count * itemSize).ToArray() : [];
        if (data is not null) _ = Free((nint)data);
        return result;
    }

    private nint Name(string name)
    {
        if (!_names.TryGetValue(name, out var number)) _names[name] = number = InternAtom(_display, name, 0);
        return number;
    }

    private void ListenForChanges()
    {
        const nint propertyChanges = 1 << 22;
        const int propertyChanged = 28;
        var display = OpenDisplay(0);
        if (display == 0) return;
        var active = InternAtom(display, "_NET_ACTIVE_WINDOW", 0);
        _ = SelectInput(display, DefaultRootWindow(display), propertyChanges);
        while (true)
        {
            _ = NextEvent(display, out var change);
            if (change.Type == propertyChanged && change.Property == active) ForegroundChanged?.Invoke();
        }
    }

    [LibraryImport("libX11.so.6", EntryPoint = "XOpenDisplay")]
    private static partial nint OpenDisplay(nint name);

    [LibraryImport("libX11.so.6", EntryPoint = "XDefaultRootWindow")]
    private static partial nint DefaultRootWindow(nint display);

    [LibraryImport("libX11.so.6", EntryPoint = "XInternAtom", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint InternAtom(nint display, string name, int onlyIfExists);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetWindowProperty")]
    private static partial int GetWindowProperty(
        nint display, nint window, nint property, nint offset, nint length, int delete, nint wantedType,
        out nint type, out int bits, out nuint count, out nuint rest, out byte* data);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetGeometry")]
    private static partial int GetGeometry(
        nint display, nint drawable, out nint root, out int x, out int y, out uint width, out uint height, out uint border, out uint depth);

    [LibraryImport("libX11.so.6", EntryPoint = "XTranslateCoordinates")]
    private static partial int TranslateCoordinates(nint display, nint from, nint to, int x, int y, out int newX, out int newY, out nint child);

    [LibraryImport("libX11.so.6", EntryPoint = "XQueryTree")]
    private static partial int QueryTree(nint display, nint window, out nint root, out nint parent, out nint children, out uint count);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetImage")]
    private static partial Image* GetImage(nint display, nint drawable, int x, int y, uint width, uint height, nuint planes, int format);

    [LibraryImport("libX11.so.6", EntryPoint = "XDestroyImage")]
    private static partial int DestroyImage(Image* image);

    [LibraryImport("libX11.so.6", EntryPoint = "XFreePixmap")]
    private static partial int FreePixmap(nint display, nint pixmap);

    [LibraryImport("libX11.so.6", EntryPoint = "XFree")]
    private static partial int Free(nint data);

    [LibraryImport("libX11.so.6", EntryPoint = "XSelectInput")]
    private static partial int SelectInput(nint display, nint window, nint kinds);

    [LibraryImport("libX11.so.6", EntryPoint = "XNextEvent")]
    private static partial int NextEvent(nint display, out PropertyChange change);

    [LibraryImport("libXcomposite.so.1", EntryPoint = "XCompositeRedirectWindow")]
    private static partial void RedirectWindow(nint display, nint window, int update);

    [LibraryImport("libXcomposite.so.1", EntryPoint = "XCompositeNameWindowPixmap")]
    private static partial nint NameWindowPixmap(nint display, nint window);

    // As large as any message of X11
    [StructLayout(LayoutKind.Sequential, Size = 192)]
    private struct PropertyChange
    {
        public int Type;
        public nuint Serial;
        public int IsSent;
        public nint Display;
        public nint Window;
        public nint Property;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Image
    {
        public int Width, Height;
        public int Offset, Format;
        public byte* Data;
        public int ByteOrder, BitmapUnit, BitOrder, BitmapPad;
        public int Depth, BytesPerLine, BitsPerPixel;
    }
}
