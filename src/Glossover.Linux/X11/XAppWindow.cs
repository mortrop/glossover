using Glossover.Core.Imaging;
using Glossover.Core.Screen;

namespace Glossover.Linux.X11;

/// <summary>A window of an X11 program. Its state is asked for every time.</summary>
internal sealed class XAppWindow(XScreen screen, nint handle, string? title, string? program) : IAppWindow, IEquatable<XAppWindow>
{
    public nint Handle => handle;

    public string? Program => program;

    public string? ProgramName => title ?? program;

    public bool IsOpen => screen.IsOpen(handle);

    /// <summary>Whether the user can see it, unless something covers it.</summary>
    public bool IsShown => screen.IsShown(handle);

    public PixelRect Bounds => screen.BoundsOf(handle);

    public bool IsInView(PixelRect area) =>
        IsShown && !screen.IsUnknownInUse && !area.IsCoveredBy(screen.PlacesOver(this));

    public bool Equals(XAppWindow? other) => other?.Handle == handle;

    public override bool Equals(object? obj) => Equals(obj as XAppWindow);

    public override int GetHashCode() => handle.GetHashCode();
}
