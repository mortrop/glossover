using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Live;

/// <summary>
/// Stays on the screen during live translation, so that there is always a visible way
/// to stop it. Clicking it does not take the focus away from a game or a video.
/// </summary>
public partial class LiveBar : Window
{
    private const double ShadowMargin = 24;
    private const double Gap = 8;
    private const double SmallPlace = 420;
    private const int BlurFactor = 8;

    // Where the user has moved the bar, relative to the translated place
    private (int X, int Y)? _offset;
    private PixelRect _place;

    public LiveBar() => InitializeComponent();

    public event Action? StopRequested;

    /// <summary>The user wants the translation to start by itself in this program, or not any more.</summary>
    public event Action<bool>? RememberChanged;

    /// <summary>The user has clicked the button that switches between the translation and the original.</summary>
    public event Action? OriginalRequested;

    private nint Handle => new WindowInteropHelper(this).Handle;

    /// <summary>Moves the bar to its position next to the translated place.</summary>
    public void PlaceAt(PixelRect place)
    {
        _place = place;
        UpdateLayout();
        var size = WindowPlacement.GetBounds(Handle);
        var (x, y) = _offset ?? DefaultOffset(place, size);
        MoveTo(size with { X = place.X + x, Y = place.Y + y });
    }

    public void BringToFront() => WindowPlacement.MoveTopmost(Handle, WindowPlacement.GetBounds(Handle));

    /// <summary>Shows the keys that stop the translation on the stop button.</summary>
    public void ShowShortcuts(string? stop, string? original)
    {
        StopButton.Tag = stop;
        OriginalButton.ToolTip = original is null ? null : Strings.LiveOriginalHelp(original);
    }

    /// <summary>Tells whether the screen is visible without the translation now.</summary>
    public void ShowOriginal(bool isOriginal)
    {
        OriginalButton.Content = isOriginal ? Strings.Translation : Strings.Original;
        Dot.Opacity = isOriginal ? 0.4 : 1;
    }

    /// <summary>Lets the user remember the translated program.</summary>
    public void ShowApp(string name, bool isRemembered)
    {
        RememberButton.IsChecked = isRemembered;
        RememberButton.Tag = isRemembered ? "\uE73E" : "\uE718";
        RememberButton.Content = isRemembered ? Strings.Remembered : Strings.Remember;
        RememberButton.ToolTip = Strings.RememberHelp(name);
        RememberButton.Visibility = Visibility.Visible;
        if (IsVisible) PlaceAt(_place);
    }

    public void ShowProblem(string text)
    {
        Dot.Fill = Brushes.Orange;
        Status.Text = text;
        OriginalButton.Visibility = Visibility.Collapsed;
        RememberButton.Visibility = Visibility.Collapsed;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowPlacement.KeepInactive(Handle);
        WindowPlacement.HideFromCapture(Handle);
    }

    // At the top of a large place, above a small one, or below it when there is no room
    private (int X, int Y) DefaultOffset(PixelRect place, PixelRect size)
    {
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int shadow = (int)(ShadowMargin * scale), gap = (int)(Gap * scale);
        var x = (place.Width - size.Width) / 2;
        if (place.Height > SmallPlace * scale) return (x, gap - shadow);

        var above = shadow - gap - size.Height;
        var monitor = ScreenCapture.MonitorOf(place);
        return place.Y + above + shadow >= monitor.Y ? (x, above) : (x, place.Height + gap - shadow);
    }

    private void MoveTo(PixelRect area)
    {
        WindowPlacement.MoveTopmost(Handle, area);
        Glass.BackdropArea = new Rect(-ShadowMargin, -ShadowMargin, ActualWidth, ActualHeight);
        if (ScreenCapture.TryTake(area) is { } picture)
            Glass.Backdrop = Blur.Shrink(picture, BlurFactor, radius: 3).ToBitmap();
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        DragMove();
        var area = WindowPlacement.GetBounds(Handle);
        _offset = (area.X - _place.X, area.Y - _place.Y);
        MoveTo(area);
    }

    private void OnOriginalClick(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();

    private void OnRememberClick(object sender, RoutedEventArgs e) =>
        RememberChanged?.Invoke(RememberButton.IsChecked == true);

    private void OnStopClick(object sender, RoutedEventArgs e) => StopRequested?.Invoke();
}
