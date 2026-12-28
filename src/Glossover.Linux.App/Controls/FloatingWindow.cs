using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Glossover.Linux.X11;

namespace Glossover.Linux.App.Controls;

/// <summary>
/// A small window over everything that can be dragged by any empty place. While it is dragged, only
/// its picture moves: desktops do not agree on where the pointer is in a window that is moving.
/// </summary>
public abstract class FloatingWindow : OverlayWindow
{
    private Point? _start;
    private PixelPoint _offset;
    private MovingPicture? _picture;

    /// <summary>The user has put the window somewhere else.</summary>
    protected virtual void OnMoved(int x, int y)
    {
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!Dragging.IsStart(this, e)) return;
        _start = e.GetPosition(this);
        _offset = default;
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_start is not { } start) return;
        _offset = PixelPoint.FromPoint((Point)(e.GetPosition(this) - start), Scale);
        if (_picture is null)
        {
            if (_offset == default) return;
            _picture = new MovingPicture(this);
            _picture.Show();
            Opacity = 0;
        }

        _picture.MoveBy(_offset);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        e.Pointer.Capture(null);
        Drop();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Drop();
    }

    protected override void OnClosed(EventArgs e)
    {
        _picture?.Close();
        base.OnClosed(e);
    }

    private void Drop()
    {
        _start = null;
        if (_picture is not { } picture) return;
        _picture = null;
        var place = Position + _offset;
        MoveTo(place.X, place.Y);
        Opacity = 1;
        OnMoved(place.X, place.Y);

        // The window has to be there first, or the place would be empty for a moment
        RequestAnimationFrame(_ => RequestAnimationFrame(_ => picture.Close()));
    }

    private sealed class MovingPicture : OverlayWindow
    {
        private readonly PixelPoint _from;

        public MovingPicture(FloatingWindow window)
        {
            _from = window.Position;
            var size = window.Place;
            var bitmap = new RenderTargetBitmap(new PixelSize(size.Width, size.Height), new Vector(96, 96) * window.Scale);
            foreach (var part in window.GetVisualChildren()) bitmap.Render(part);
            Content = new Image { Source = bitmap };
            MoveTo(size);
            if (Handle != 0) XWindow.MakeClickThrough(Handle);
            Closed += (_, _) => bitmap.Dispose();
        }

        public void MoveBy(PixelPoint offset) => MoveTo(_from.X + offset.X, _from.Y + offset.Y);
    }
}
