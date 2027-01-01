using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Glossover.Core.Overlay;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Live;

/// <summary>
/// Stays on the screen during live translation, so that there is always a visible way
/// to stop it. Clicking it does not take the focus away from a game or a video.
/// </summary>
public sealed partial class LiveBar : FloatingWindow
{
    private const double ShadowMargin = 24;

    // Where the user has moved the bar, relative to the translated place
    private (int X, int Y)? _offset;
    private PixelRect _place;
    private bool _isRemembered;

    public LiveBar()
    {
        InitializeComponent();
        SizeChanged += (_, _) => PlaceAt(_place);
    }

    public event Action? StopRequested;

    /// <summary>The user wants the translation to start by itself in this program, or not any more.</summary>
    public event Action<bool>? RememberChanged;

    /// <summary>The user has clicked the button that switches between the translation and the original.</summary>
    public event Action? OriginalRequested;

    /// <summary>The user wants to read the translations in a separate window, or over the text again.</summary>
    public event Action? WindowRequested;

    /// <summary>The user wants to translate one more place at the same time.</summary>
    public event Action? AddRequested;

    /// <summary>Moves the bar to its position next to the translated place.</summary>
    public void PlaceAt(PixelRect place)
    {
        _place = place;
        var (x, y) = _offset ?? DefaultOffset(place, Place);
        MoveTo(place.X + x, place.Y + y);
    }

    /// <summary>Shows the keys that stop the translation on the stop button.</summary>
    public void ShowShortcuts(string? stop, string? original)
    {
        StopLabel.Hint = stop;
        ToolTip.SetTip(OriginalButton, original is null ? null : Strings.LiveOriginalHelp(original));
    }

    /// <summary>Tells whether the screen is visible without the translation now.</summary>
    public void ShowOriginal(bool isOriginal)
    {
        OriginalLabel.Text = isOriginal ? Strings.Translation : Strings.Original;
        Dot.Opacity = isOriginal ? 0.4 : 1;
    }

    /// <summary>Tells whether the translations are in a separate window now.</summary>
    public void ShowInWindow(bool isInWindow)
    {
        WindowLabel.Text = isInWindow ? Strings.OverText : Strings.InWindow;
        ToolTip.SetTip(WindowButton, isInWindow ? Strings.OverTextHelp : Strings.InWindowHelp);
        OriginalButton.IsVisible = !isInWindow && WindowButton.IsVisible;
    }

    /// <summary>Lets the user remember the translated program.</summary>
    public void ShowApp(string name, bool isRemembered)
    {
        _isRemembered = isRemembered;
        RememberLabel.Icon = (Geometry)this.FindResource(isRemembered ? "CheckIcon" : "PinIcon")!;
        RememberLabel.Text = isRemembered ? Strings.Remembered : Strings.Remember;
        ToolTip.SetTip(RememberButton, Strings.RememberHelp(name));
        RememberButton.IsVisible = true;
    }

    /// <summary>Lets the user choose one more place, or not.</summary>
    public void ShowAdd(bool canAdd)
    {
        AddButton.IsVisible = canAdd;
    }

    /// <summary>For one more place, next to the bar that controls all of them.</summary>
    public void ShowOnlyStop()
    {
        Dot.IsVisible = false;
        Status.IsVisible = false;
        Separator.IsVisible = false;
        OriginalButton.IsVisible = false;
        WindowButton.IsVisible = false;
    }

    public void ShowProblem(string text)
    {
        Dot.IsVisible = Status.IsVisible = true;
        Dot.Fill = Brushes.Orange;
        Status.Text = text;
        OriginalButton.IsVisible = false;
        WindowButton.IsVisible = false;
        RememberButton.IsVisible = false;
        AddButton.IsVisible = false;
    }

    protected override void OnMoved(int x, int y) => _offset = (x - _place.X, y - _place.Y);

    private (int X, int Y) DefaultOffset(PixelRect place, PixelRect size) => BarPlace.Next(
        place,
        size.Width,
        size.Height,
        (int)(ShadowMargin * Scale),
        MonitorOf(place),
        Scale);

    private PixelRect MonitorOf(PixelRect place) =>
        Screens.ScreenFromPoint(new PixelPoint(place.X + place.Width / 2, place.Y + place.Height / 2)) is { Bounds: var monitor }
            ? new PixelRect(monitor.X, monitor.Y, monitor.Width, monitor.Height)
            : place;

    private void OnOriginalClick(object? sender, RoutedEventArgs e) => OriginalRequested?.Invoke();

    private void OnWindowClick(object? sender, RoutedEventArgs e) => WindowRequested?.Invoke();

    private void OnAddClick(object? sender, RoutedEventArgs e) => AddRequested?.Invoke();

    private void OnRememberClick(object? sender, RoutedEventArgs e) => RememberChanged?.Invoke(!_isRemembered);

    private void OnStopClick(object? sender, RoutedEventArgs e) => StopRequested?.Invoke();
}
