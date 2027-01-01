using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Glossover.Linux.App.Controls;

internal static class Dragging
{
    /// <summary>
    /// Whether the user has pressed a place of the window that does nothing else. Lists do not say
    /// that they need the event, so everything that can be used is left alone.
    /// </summary>
    public static bool IsStart(Window window, PointerPressedEventArgs e) =>
        !e.Handled
        && e.GetCurrentPoint(window).Properties.IsLeftButtonPressed
        && e.Source is Visual source
        && !source.GetSelfAndVisualAncestors().TakeWhile(visual => visual != window)
            .Any(visual => visual is InputElement { Focusable: true } or Button);
}
