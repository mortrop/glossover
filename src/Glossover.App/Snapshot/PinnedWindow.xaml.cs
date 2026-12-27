using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Snapshot;

/// <summary>
/// A translated picture that stays over other windows until the user closes it, for example a
/// map or a list of tasks. Clicking it does not take the focus away from a game.
/// </summary>
public partial class PinnedWindow : Window
{
    private readonly PixelRect _place;

    /// <param name="picture">The place with its translations.</param>
    /// <param name="place">Where it was on the screen, in physical pixels.</param>
    public PinnedWindow(BitmapSource picture, PixelRect place)
    {
        InitializeComponent();
        _place = place;
        Picture.Background = new ImageBrush(picture);
        Picture.Width = picture.Width;
        Picture.Height = picture.Height;
    }

    private nint Handle => new WindowInteropHelper(this).Handle;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowPlacement.KeepInactive(Handle);

        // Otherwise the live translation would read it
        WindowPlacement.HideFromCapture(Handle);

        // On another monitor the size can change, so it is hidden until the size is known
        WindowPlacement.MoveTopmost(Handle, _place);
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        var size = WindowPlacement.GetBounds(Handle);
        WindowPlacement.MoveTopmost(Handle, size with
        {
            X = _place.X - (size.Width - _place.Width) / 2,
            Y = _place.Y - (size.Height - _place.Height) / 2,
        });
        Opacity = 1;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        DragMove();
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        Close();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
