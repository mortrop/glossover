using Glossover.Core.Imaging;
using Glossover.Core.Screen;

namespace Glossover.Linux;

/// <summary>A monitor and its place. All places are the ones that X11 windows see.</summary>
public sealed record Monitor(string Name, PixelRect Bounds);

/// <summary>What the app needs to know about the screen. Every kind of desktop has its own way.</summary>
public interface IDesktop : IDisposable
{
    /// <summary>Raised on any thread when the user switches to another window.</summary>
    event Action? ForegroundChanged;

    IReadOnlyList<Monitor> Monitors { get; }

    /// <summary>Windows of other programs that are visible, the one in use first.</summary>
    IReadOnlyList<IAppWindow> Windows { get; }

    /// <summary>The window of another program that the user works in.</summary>
    IAppWindow? Foreground { get; }

    /// <summary>The window of this app that the user works in.</summary>
    IAppWindow? OwnForeground { get; }

    /// <summary>Takes a picture of everything on a monitor, or returns null when it is not possible.</summary>
    ImageFrame? Take(Monitor monitor);

    /// <summary>
    /// Starts capturing one window without anything that lies over it, so also without the
    /// translations of this app. Returns null when it is not possible.
    /// </summary>
    IWindowCapture? Capture(IAppWindow window);

    /// <summary>
    /// Gives the keys to the overlay that took the focus last, because X11 alone cannot always do that.
    /// They go back at the end. Returns null when it is not needed or not possible.
    /// </summary>
    /// <param name="isX11Used">Whether the program in use is an X11 one too.</param>
    IDisposable? BorrowKeyboard(bool isX11Used);
}

/// <summary>Takes pictures of one window. Can be used on any thread, but not on two at once.</summary>
public interface IWindowCapture : IDisposable
{
    /// <param name="area">A place on the screen inside the window.</param>
    /// <param name="reuse">An old frame that may be overwritten if it has the same size.</param>
    /// <returns>Null when there is no picture now, for example because the window is closing.</returns>
    ImageFrame? Take(PixelRect area, ImageFrame? reuse = null);
}
