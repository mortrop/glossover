using Glossover.Core.Imaging;

namespace Glossover.Core.Screen;

/// <summary>A window of another program. Two objects are equal when they mean the same window.</summary>
public interface IAppWindow
{
    bool IsOpen { get; }

    /// <summary>The visible frame, without the shadow. In physical pixels of the screen.</summary>
    PixelRect Bounds { get; }

    /// <summary>What the program is remembered by, or null when it is not known.</summary>
    string? Program { get; }

    /// <summary>Name of the program to show to the user.</summary>
    string? ProgramName { get; }

    /// <summary>Tells whether the window is on the screen and not under other windows.</summary>
    bool IsInView(PixelRect area);
}
