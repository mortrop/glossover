using System.Runtime.InteropServices;
using Glossover.Core.Imaging;

namespace Glossover.Linux.X11;

/// <summary>
/// Monitors as X11 programs see them. Under Wayland their places can differ from the ones of
/// the compositor, but the names are the same.
/// </summary>
internal static unsafe partial class XMonitors
{
    public static IReadOnlyList<Monitor> Read()
    {
        var display = OpenDisplay(0);
        if (display == 0) return [];
        try
        {
            var found = GetMonitors(display, DefaultRootWindow(display), 1, out var count);
            var result = new List<Monitor>();
            for (var i = 0; i < count; i++)
            {
                var name = GetAtomName(display, found[i].Name);
                result.Add(new Monitor(
                    Marshal.PtrToStringUTF8(name) ?? "", new PixelRect(found[i].X, found[i].Y, found[i].Width, found[i].Height)));
                _ = Free(name);
            }

            if (found is not null) FreeMonitors(found);
            return result;
        }
        finally
        {
            _ = CloseDisplay(display);
        }
    }

    [LibraryImport("libX11.so.6", EntryPoint = "XOpenDisplay")]
    private static partial nint OpenDisplay(nint name);

    [LibraryImport("libX11.so.6", EntryPoint = "XCloseDisplay")]
    private static partial int CloseDisplay(nint display);

    [LibraryImport("libX11.so.6", EntryPoint = "XDefaultRootWindow")]
    private static partial nint DefaultRootWindow(nint display);

    [LibraryImport("libX11.so.6", EntryPoint = "XGetAtomName")]
    private static partial nint GetAtomName(nint display, nint atom);

    [LibraryImport("libX11.so.6", EntryPoint = "XFree")]
    private static partial int Free(nint data);

    [LibraryImport("libXrandr.so.2", EntryPoint = "XRRGetMonitors")]
    private static partial MonitorInfo* GetMonitors(nint display, nint window, int onlyActive, out int count);

    [LibraryImport("libXrandr.so.2", EntryPoint = "XRRFreeMonitors")]
    private static partial void FreeMonitors(MonitorInfo* monitors);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public nint Name;
        public int IsPrimary, IsAutomatic, OutputCount;
        public int X, Y, Width, Height;
        public int WidthInMillimeters, HeightInMillimeters;
        public nint Outputs;
    }
}
