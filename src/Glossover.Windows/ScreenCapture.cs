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

    private static PixelRect ToPixelRect(Rect rect) =>
        PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom);

    private static MonitorInfo CurrentMonitorInfo()
    {
        const uint nearest = 2;
        GetCursorPos(out var point);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromPoint(point, nearest), ref info)) throw new Win32Exception();
        return info;
    }

    /// <summary>Takes a picture of any part of the desktop.</summary>
    public static unsafe ImageFrame Take(PixelRect area)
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
            var pixels = new ReadOnlySpan<byte>(bits, stride * area.Height).ToArray();
            return new ImageFrame(pixels, area.Width, area.Height, stride);
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(memory);
            _ = ReleaseDC(0, screen);
        }
    }
}
