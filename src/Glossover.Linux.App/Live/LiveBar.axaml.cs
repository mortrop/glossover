using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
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
    private const double Gap = 8;
    private const double SmallPlace = 420;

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

    /// <summary>Lets the user remember the translated program.</summary>
    public void ShowApp(string name, bool isRemembered)
    {
        _isRemembered = isRemembered;
        RememberLabel.Icon = (Geometry)this.FindResource(isRemembered ? "CheckIcon" : "PinIcon")!;
        RememberLabel.Text = isRemembered ? Strings.Remembered : Strings.Remember;
        ToolTip.SetTip(RememberButton, Strings.RememberHelp(name));
        RememberButton.IsVisible = true;
    }

    public void ShowProblem(string text)
    {
        Dot.Fill = Brushes.Orange;
        Status.Text = text;
        OriginalButton.IsVisible = false;
        RememberButton.IsVisible = false;
    }

    protected override void OnMoved(int x, int y) => _offset = (x - _place.X, y - _place.Y);

    // At the top of a large place, above a small one, or below it when there is no room
    private (int X, int Y) DefaultOffset(PixelRect place, PixelRect size)
    {
        int shadow = (int)(ShadowMargin * Scale), gap = (int)(Gap * Scale);
        var x = (place.Width - size.Width) / 2;
        if (place.Height > SmallPlace * Scale) return (x, gap - shadow);

        var above = shadow - gap - size.Height;
        var top = Screens.ScreenFromPoint(new PixelPoint(place.X, place.Y))?.Bounds.Y ?? 0;
        return place.Y + above + shadow >= top ? (x, above) : (x, place.Height + gap - shadow);
    }

    private void OnOriginalClick(object? sender, RoutedEventArgs e) => OriginalRequested?.Invoke();

    private void OnRememberClick(object? sender, RoutedEventArgs e) => RememberChanged?.Invoke(!_isRemembered);

    private void OnStopClick(object? sender, RoutedEventArgs e) => StopRequested?.Invoke();
}
