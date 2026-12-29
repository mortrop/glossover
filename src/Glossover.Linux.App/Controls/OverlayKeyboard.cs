using Glossover.Linux.X11;

namespace Glossover.Linux.App.Controls;

/// <summary>
/// Which overlay has the keyboard. The desktop does not know about overlays, so the app gives the
/// keyboard to them and at the end back to the program that had it.
/// </summary>
internal static class OverlayKeyboard
{
    // The one with the keyboard is the last
    private static readonly List<nint> Overlays = [];

    private static nint _program;
    private static IDisposable? _borrowed;

    public static void Give(IDesktop desktop, nint overlay)
    {
        var isFirst = Overlays.Count == 0;
        var previous = XWindow.Focus(overlay);

        // The user may have gone to another program since the first overlay
        if (isFirst || _borrowed is null && !Overlays.Contains(previous)) _program = previous;
        if (isFirst) _borrowed = desktop.BorrowKeyboard(XWindow.IsWindow(previous));
        Overlays.Remove(overlay);
        Overlays.Add(overlay);
    }

    /// <summary>Has to be called when the overlay is closed.</summary>
    public static void TakeBack(nint overlay)
    {
        if (!Overlays.Remove(overlay)) return;
        var focused = XWindow.Focused;
        var isElsewhere = _borrowed is null && focused != overlay && XWindow.IsWindow(focused);
        if (Overlays.Count > 0)
        {
            if (!isElsewhere) XWindow.Focus(Overlays[^1]);
            return;
        }

        _borrowed?.Dispose();
        _borrowed = null;
        if (!isElsewhere) XWindow.Focus(_program);
    }
}
