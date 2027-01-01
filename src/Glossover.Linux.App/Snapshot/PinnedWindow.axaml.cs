using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Glossover.Linux.App.Controls;

namespace Glossover.Linux.App.Snapshot;

/// <summary>
/// A translated picture that stays over other windows until the user closes it, for example a
/// map or a list of tasks. Clicking it does not take the focus away from a game.
/// </summary>
public sealed partial class PinnedWindow : FloatingWindow
{
    private const double ShadowMargin = 24;

    /// <param name="picture">The place with its translations.</param>
    /// <param name="place">Where it was on the screen, in physical pixels.</param>
    public PinnedWindow(Bitmap picture, PixelRect place)
    {
        InitializeComponent();
        Picture.Background = new ImageBrush(picture);
        Picture.Width = picture.Size.Width;
        Picture.Height = picture.Size.Height;
        var margin = (int)(ShadowMargin * Scale);
        MoveTo(place.X - margin, place.Y - margin);
        Closed += (_, _) => picture.Dispose();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Right) Close();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
