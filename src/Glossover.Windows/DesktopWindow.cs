using System.Runtime.InteropServices;
using Glossover.Core.Imaging;
using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

/// <summary>A window of another program.</summary>
public sealed class DesktopWindow
{
    private const int FrameBounds = 9;
    private const int Cloaked = 14;

    // Points checked in each direction to find out if something covers the window
    private const int CoverChecks = 5;
    private const int AllowedCovered = 2;

    private readonly nint _handle;
    private readonly uint _process;

    private DesktopWindow(nint handle)
    {
        _handle = handle;
        _ = GetWindowThreadProcessId(handle, out _process);
    }

    public bool IsOpen => IsWindow(_handle) && IsWindowVisible(_handle);

    /// <summary>The visible frame, without the shadow.</summary>
    public PixelRect Bounds =>
        DwmGetWindowAttribute(_handle, FrameBounds, out Rect rect, Marshal.SizeOf<Rect>()) == 0
            ? PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom)
            : default;

    /// <summary>Windows visible to the user, from the top one, without those of this app.</summary>
    public static unsafe IReadOnlyList<DesktopWindow> All()
    {
        var handles = new List<nint>();
        var data = GCHandle.Alloc(handles);
        try
        {
            EnumWindows(&Collect, GCHandle.ToIntPtr(data));
        }
        finally
        {
            data.Free();
        }

        return [.. handles
            .Where(handle => IsWindowVisible(handle) && !IsIconic(handle) && !IsCloaked(handle)
                && (GetWindowLongPtr(handle, ExtendedStyle) & StyleTransparent) == 0)
            .Select(handle => new DesktopWindow(handle))
            .Where(window => window._process != Environment.ProcessId && !window.Bounds.IsEmpty)];
    }

    /// <summary>Tells whether the window is on the screen and not under other windows.</summary>
    public bool IsInView(PixelRect area)
    {
        if (IsIconic(_handle) || IsCloaked(_handle)) return false;

        var covered = 0;
        for (var row = 0; row < CoverChecks; row++)
        {
            for (var column = 0; column < CoverChecks; column++)
            {
                var point = new Point
                {
                    X = area.X + area.Width * (2 * column + 1) / (2 * CoverChecks),
                    Y = area.Y + area.Height * (2 * row + 1) / (2 * CoverChecks),
                };
                _ = GetWindowThreadProcessId(WindowFromPoint(point), out var process);
                var isCovered = process != _process && process != Environment.ProcessId;
                if (isCovered && ++covered > AllowedCovered) return false;
            }
        }

        return true;
    }

    [UnmanagedCallersOnly]
    private static int Collect(nint window, nint data)
    {
        ((List<nint>)GCHandle.FromIntPtr(data).Target!).Add(window);
        return 1;
    }

    private static bool IsCloaked(nint window) =>
        DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
}
