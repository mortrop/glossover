using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;

namespace Glossover.Linux.App.Controls;

/// <summary>
/// An ordinary window made of a <see cref="GlassPanel"/>. It can be dragged by any empty place
/// and closed with Esc.
/// </summary>
public abstract class GlassWindow : Window
{
    protected GlassWindow()
    {
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SizeToContent = SizeToContent.WidthAndHeight;
        if (Screens.Primary is { } screen) MaxHeight = screen.WorkingArea.Height / screen.Scaling;
        using var icon = AssetLoader.Open(new Uri("avares://glossover/Glossover.png"));
        Icon = new WindowIcon(icon);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled) Close();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Dragging.IsStart(this, e)) BeginMoveDrag(e);
    }
}
