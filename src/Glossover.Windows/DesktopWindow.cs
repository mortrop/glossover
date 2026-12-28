using System.Diagnostics;
using System.Runtime.InteropServices;
using Glossover.Core.Imaging;
using Glossover.Core.Screen;
using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

/// <summary>A window of another program.</summary>
public sealed class DesktopWindow : IAppWindow, IEquatable<DesktopWindow>
{
    private const int FrameBounds = 9;
    private const int Cloaked = 14;

    // Points checked in each direction to find out if something covers the window
    private const int CoverChecks = 5;
    private const int AllowedCovered = 2;

    private const uint QueryLimitedInformation = 0x1000;
    private const int LongestPath = 32768;

    // They show the desktop, folders and windows of many Store apps
    private static readonly string[] SharedPrograms = ["explorer.exe", "ApplicationFrameHost.exe"];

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

    /// <summary>
    /// Full path of the program, or null when Windows does not tell it or the program
    /// shows windows of many others.
    /// </summary>
    public string? Program => field ??= FindProgram();

    /// <summary>Name of the program to show to the user.</summary>
    public string? ProgramName
    {
        get
        {
            if (Program is not { } path) return null;
            try
            {
                var name = FileVersionInfo.GetVersionInfo(path).FileDescription;
                if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }

            return Path.GetFileNameWithoutExtension(path);
        }
    }

    /// <summary>The window that the user works in, or null when it belongs to this app.</summary>
    public static DesktopWindow? Foreground()
    {
        var handle = GetForegroundWindow();
        if (handle == 0) return null;
        var window = new DesktopWindow(handle);
        return window._process == Environment.ProcessId ? null : window;
    }

    /// <summary>The top window in the middle of this area, or null when it belongs to this app.</summary>
    public static DesktopWindow? At(PixelRect area)
    {
        var middle = new PixelRect(area.X + area.Width / 2, area.Y + area.Height / 2, 1, 1);
        var top = Visible().FirstOrDefault(window => !window.Bounds.Intersect(middle).IsEmpty);
        return top?._process == Environment.ProcessId ? null : top;
    }

    /// <summary>Windows visible to the user, from the top one, without those of this app.</summary>
    public static IReadOnlyList<DesktopWindow> All() =>
        [.. Visible().Where(window => window._process != Environment.ProcessId)];

    private static unsafe IEnumerable<DesktopWindow> Visible()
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

        return handles
            .Where(handle => IsWindowVisible(handle) && !IsIconic(handle) && !IsCloaked(handle)
                && (GetWindowLongPtr(handle, ExtendedStyle) & StyleTransparent) == 0)
            .Select(handle => new DesktopWindow(handle))
            .Where(window => !window.Bounds.IsEmpty);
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

    public bool Equals(DesktopWindow? other) => other is not null && _handle == other._handle && _process == other._process;

    public override bool Equals(object? other) => Equals(other as DesktopWindow);

    public override int GetHashCode() => _handle.GetHashCode();

    private unsafe string? FindProgram()
    {
        var process = OpenProcess(QueryLimitedInformation, false, _process);
        if (process == 0) return null;
        try
        {
            var buffer = new char[LongestPath];
            var length = buffer.Length;
            fixed (char* start = buffer)
            {
                if (!QueryFullProcessImageName(process, 0, start, ref length)) return null;
            }

            var path = new string(buffer, 0, length);
            return SharedPrograms.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase) ? null : path;
        }
        finally
        {
            CloseHandle(process);
        }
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
