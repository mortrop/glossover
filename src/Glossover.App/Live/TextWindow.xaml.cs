using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Core.Imaging;
using Glossover.Core.Live;
using Glossover.Core.Overlay;
using Glossover.Engines.Text;
using Glossover.Services;
using Glossover.Windows;

namespace Glossover.App.Live;

/// <summary>
/// Shows live translations away from the text, for example on another monitor. Clicking it does not
/// take the focus away from a game. Recordings show it, unless it covers a translated place.
/// </summary>
public partial class TextWindow : Window
{
    private const double LetterSize = 17;

    private readonly Transcript _transcript = new(TimeProvider.System);
    private readonly ExplainPart _explain;
    private readonly WindowPlace? _last;
    private IReadOnlyList<PixelRect> _translated;

    // Unless the user has scrolled up to read something again
    private bool _followsEnd = true;
    private bool _isHidden;

    /// <param name="last">Where the user has left the window before.</param>
    /// <param name="translated">The translated place, which should not be covered.</param>
    /// <param name="explain">Explains a word of an original.</param>
    public TextWindow(WindowPlace? last, PixelRect translated, ExplainPart explain)
    {
        InitializeComponent();
        _explain = explain;
        _last = last;
        _translated = [translated];
        Lines.ItemsSource = _transcript.Lines;
    }

    /// <summary>The user has moved the window or changed its size.</summary>
    public event Action<WindowPlace>? PlaceChanged;

    /// <summary>The user has closed the window to see the translations over the text again.</summary>
    public event Action? OverTextRequested;

    public TextLook Look
    {
        set => Lines.FontSize = LetterSize * value.Size;
    }

    private nint Handle => new WindowInteropHelper(this).Handle;

    /// <summary>Adds the translations that are new and marks those that are gone.</summary>
    /// <param name="blocks">Everything that is translated now.</param>
    /// <param name="translated">The translated places.</param>
    public void Update(IEnumerable<TranslatedBlock> blocks, IReadOnlyList<PixelRect> translated)
    {
        _transcript.Update(blocks);
        EmptyText.Visibility = _transcript.Lines.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _translated = translated;
        HideFromReading();
    }

    public void BringToFront() => WindowPlacement.MoveTopmost(Handle, WindowPlacement.GetBounds(Handle));

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowPlacement.KeepInactive(Handle);

        // The scale is known only after the window is on its monitor
        var monitors = ScreenCapture.Monitors();
        var place = WindowPlace.Choose(_last, _translated[0], monitors, VisualTreeHelper.GetDpi(this).DpiScaleX);
        WindowPlacement.MoveTopmost(Handle, WindowPlacement.GetBounds(Handle) with { X = place.X, Y = place.Y });
        Width = Math.Max(place.Width, MinWidth);
        Height = Math.Max(place.Height, MinHeight);
        HideFromReading();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        DragMove();
        ReportPlace();
    }

    // The live translation reads the screen, so it would translate its own translations
    private void HideFromReading()
    {
        var area = WindowPlacement.GetBounds(Handle);
        var isOver = _translated.Any(place => !place.Intersect(area).IsEmpty);
        if (isOver == _isHidden) return;
        _isHidden = isOver;
        WindowPlacement.HideFromCapture(Handle, isOver);
    }

    private void ReportPlace()
    {
        HideFromReading();
        var area = WindowPlacement.GetBounds(Handle);
        PlaceChanged?.Invoke(new WindowPlace(area.X, area.Y, Width, Height));
    }

    private void OnScrolled(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0)
            _followsEnd = Scroll.VerticalOffset >= Scroll.ScrollableHeight - 1;
        else if (_followsEnd) Scroll.ScrollToEnd();
    }

    /// <returns>Null when there is no word at this point.</returns>
    internal Task? ExplainAsync(TextBlock source, Point point)
    {
        if (WordFinder.Find(source.Text, MeaningText.LetterAt(source, point)) is not { } word) return null;
        Meaning.Visibility = Visibility.Visible;
        return Meaning.ExplainAsync(_explain, source.Text, word.Start, word.Length);
    }

    // Any other place, also between the words, moves the window
    private async void OnSourcePressed(object sender, MouseButtonEventArgs e)
    {
        var source = (TextBlock)sender;
        var explaining = ExplainAsync(source, e.GetPosition(source));
        e.Handled = explaining is not null;
        if (explaining is not null) await explaining;
    }

    private void OnResize(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(Width + e.HorizontalChange, MinWidth);
        Height = Math.Max(Height + e.VerticalChange, MinHeight);
    }

    private void OnResized(object sender, DragCompletedEventArgs e) => ReportPlace();

    private void OnCloseClick(object sender, RoutedEventArgs e) => OverTextRequested?.Invoke();
}
