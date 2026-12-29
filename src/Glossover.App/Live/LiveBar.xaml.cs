using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Services;
using Glossover.Windows;

namespace Glossover.App.Live;

/// <summary>
/// Stays on the screen during live translation, so that there is always a visible way
/// to stop it. Clicking it does not take the focus away from a game or a video.
/// </summary>
public partial class LiveBar : Window
{
    private const double ShadowMargin = 24;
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

    /// <summary>The user wants to read the translations in a separate window, or over the text again.</summary>
    public event Action? WindowRequested;

    /// <summary>The user wants to translate one more place at the same time.</summary>
    public event Action? AddRequested;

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

    /// <summary>Tells whether the translations are in a separate window now.</summary>
    public void ShowInWindow(bool isInWindow)
    {
        WindowButton.Content = isInWindow ? Strings.OverText : Strings.InWindow;
        WindowButton.ToolTip = isInWindow ? Strings.OverTextHelp : Strings.InWindowHelp;
        if (WindowButton.Visibility == Visibility.Visible)
            OriginalButton.Visibility = isInWindow ? Visibility.Collapsed : Visibility.Visible;
        if (IsVisible) PlaceAt(_place);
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

    /// <summary>Lets the user choose one more place, or not.</summary>
    public void ShowAdd(bool canAdd)
    {
        AddButton.Visibility = canAdd ? Visibility.Visible : Visibility.Collapsed;
        if (IsVisible) PlaceAt(_place);
    }

    /// <summary>For one more place, next to the bar that controls all of them.</summary>
    public void ShowOnlyStop()
    {
        Dot.Visibility = Visibility.Collapsed;
        Status.Visibility = Visibility.Collapsed;
        Separator.Visibility = Visibility.Collapsed;
        OriginalButton.Visibility = Visibility.Collapsed;
        WindowButton.Visibility = Visibility.Collapsed;
    }

    public void ShowProblem(string text)
    {
        Dot.Visibility = Status.Visibility = Visibility.Visible;
        Dot.Fill = Brushes.Orange;
        Status.Text = text;
        OriginalButton.Visibility = Visibility.Collapsed;
        WindowButton.Visibility = Visibility.Collapsed;
        RememberButton.Visibility = Visibility.Collapsed;
        AddButton.Visibility = Visibility.Collapsed;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowPlacement.KeepInactive(Handle);
        WindowPlacement.HideFromCapture(Handle);
    }

    private (int X, int Y) DefaultOffset(PixelRect place, PixelRect size)
    {
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        return BarPlace.Next(
            place, size.Width, size.Height, (int)(ShadowMargin * scale), ScreenCapture.MonitorOf(place), scale);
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

    private void OnWindowClick(object sender, RoutedEventArgs e) => WindowRequested?.Invoke();

    private void OnAddClick(object sender, RoutedEventArgs e) => AddRequested?.Invoke();

    private void OnRememberClick(object sender, RoutedEventArgs e) =>
        RememberChanged?.Invoke(RememberButton.IsChecked == true);

    private void OnStopClick(object sender, RoutedEventArgs e) => StopRequested?.Invoke();
}
