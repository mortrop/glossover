using System.ComponentModel;
using System.Runtime.InteropServices;
using Glossover.Core.Imaging;
using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

/// <summary>Takes pictures of the screen. All positions are in physical pixels.</summary>
public static class ScreenCapture
{
    /// <summary>The monitor under the mouse pointer.</summary>
    public static PixelRect CurrentMonitor() => ToPixelRect(CurrentMonitorInfo().Bounds);

    /// <summary>The same monitor without the taskbar.</summary>
    public static PixelRect CurrentWorkArea() => ToPixelRect(CurrentMonitorInfo().WorkArea);

    /// <summary>The monitor that contains the middle of an area.</summary>
    public static PixelRect MonitorOf(PixelRect area) => ToPixelRect(
        InfoAt(new Point { X = area.X + area.Width / 2, Y = area.Y + area.Height / 2 }).Bounds);

    /// <summary>All the monitors.</summary>
    public static unsafe IReadOnlyList<PixelRect> Monitors()
    {
        var monitors = new List<PixelRect>();
        var data = GCHandle.Alloc(monitors);
        try
        {
            EnumDisplayMonitors(0, 0, &Collect, GCHandle.ToIntPtr(data));
        }
        finally
        {
            data.Free();
        }

        return monitors;
    }

    [UnmanagedCallersOnly]
    private static unsafe int Collect(nint monitor, nint context, Rect* bounds, nint data)
    {
        ((List<PixelRect>)GCHandle.FromIntPtr(data).Target!).Add(ToPixelRect(*bounds));
        return 1;
    }

    private static PixelRect ToPixelRect(Rect rect) =>
        PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom);

    private static MonitorInfo CurrentMonitorInfo()
    {
        GetCursorPos(out var point);
        return InfoAt(point);
    }

    private static MonitorInfo InfoAt(Point point)
    {
        const uint nearest = 2;
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromPoint(point, nearest), ref info)) throw new Win32Exception();
        return info;
    }

    /// <summary>
    /// Like <see cref="Take"/>, but returns null when the desktop is not on the screen,
    /// because the computer is locked or Windows asks for the consent of an administrator.
    /// </summary>
    public static ImageFrame? TryTake(PixelRect area, ImageFrame? reuse = null)
    {
        try
        {
            return IsDesktopShown() ? Take(area, reuse) : null;
        }
        catch (Win32Exception) when (!IsDesktopShown())
        {
            return null;
        }
    }

    private static bool IsDesktopShown()
    {
        const int receivesInput = 6;
        return !GetUserObjectInformation(
            GetThreadDesktop(GetCurrentThreadId()), receivesInput, out var isShown, sizeof(int), out _) || isShown != 0;
    }

    /// <summary>Takes a picture of any part of the desktop.</summary>
    /// <param name="area">What to capture.</param>
    /// <param name="reuse">An old frame that may be overwritten if it has the same size.</param>
    public static unsafe ImageFrame Take(PixelRect area, ImageFrame? reuse = null)
    {
        var header = new BitmapInfoHeader
        {
            Size = sizeof(BitmapInfoHeader),
            Width = area.Width,
            Height = -area.Height, // negative means that the first row is at the top
            Planes = 1,
            BitCount = 32,
        };

        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var bitmap = CreateDIBSection(memory, header, 0, out var bits, 0, 0);
        try
        {
            if (bitmap == 0) throw new Win32Exception();
            var previous = SelectObject(memory, bitmap);
            var copied = BitBlt(
                memory, 0, 0, area.Width, area.Height, screen, area.X, area.Y, SrcCopy);
            var error = Marshal.GetLastPInvokeError();
            GdiFlush();
            SelectObject(memory, previous);
            if (!copied) throw new Win32Exception(error);

            var stride = area.Width * ImageFrame.BytesPerPixel;
            var frame = reuse is not null && (reuse.Width, reuse.Height) == (area.Width, area.Height)
                ? reuse
                : new ImageFrame(new byte[stride * area.Height], area.Width, area.Height, stride);
            new ReadOnlySpan<byte>(bits, stride * area.Height).CopyTo(frame.Pixels);
            return frame;
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(memory);
            _ = ReleaseDC(0, screen);
        }
    }
}
