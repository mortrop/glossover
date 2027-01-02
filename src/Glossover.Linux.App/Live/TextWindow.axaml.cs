using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Glossover.Core.Live;
using Glossover.Core.Overlay;
using Glossover.Engines.Text;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Live;

/// <summary>
/// Shows live translations away from the text, for example on another monitor. Clicking it does not
/// take the focus away from a game.
/// </summary>
public sealed partial class TextWindow : FloatingWindow
{
    private const double LetterSize = 17;

    private readonly Transcript _transcript = new(TimeProvider.System);
    private readonly ExplainPart _explain;

    // Unless the user has scrolled up to read something again
    private bool _followsEnd = true;

    /// <param name="last">Where the user has left the window before.</param>
    /// <param name="translated">The translated place, which should not be covered.</param>
    /// <param name="explain">Explains a word of an original.</param>
    public TextWindow(WindowPlace? last, PixelRect translated, ExplainPart explain)
    {
        InitializeComponent();
        _explain = explain;
        var monitors = Screens.All.Select(screen => screen.Bounds)
            .Select(monitor => new PixelRect(monitor.X, monitor.Y, monitor.Width, monitor.Height));
        var place = WindowPlace.Choose(last, translated, [.. monitors], Scale);
        Lines.ItemsSource = _transcript.Lines;
        Scroll.ScrollChanged += OnScrolled;
        MoveTo(place.X, place.Y);
        Width = Math.Max(place.Width, MinWidth);
        Height = Math.Max(place.Height, MinHeight);
    }

    /// <summary>The user has moved the window or changed its size.</summary>
    public event Action<WindowPlace>? PlaceChanged;

    public TextLook Look
    {
        set => Lines.FontSize = LetterSize * value.Size;
    }

    /// <summary>Adds the translations that are new and marks those that are gone.</summary>
    public void Update(IEnumerable<TranslatedBlock> blocks)
    {
        _transcript.Update(blocks);
        EmptyText.IsVisible = _transcript.Lines.Count == 0;
    }

    protected override void OnMoved(int x, int y) => PlaceChanged?.Invoke(new WindowPlace(x, y, Width, Height));

    private void OnScrolled(object? sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentDelta.Y == 0 && e.ViewportDelta.Y == 0) _followsEnd = Scroll.Offset.Y >= Scroll.ScrollBarMaximum.Y - 1;
        else if (_followsEnd) Scroll.ScrollToEnd();
    }

    // Any other place, also between the words, moves the window
    private async void OnSourcePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not TextBlock { Text: { } text } source) return;
        if (!e.GetCurrentPoint(source).Properties.IsLeftButtonPressed) return;
        if (WordFinder.Find(text, MeaningText.LetterAt(source.TextLayout, e.GetPosition(source))) is not { } word) return;
        e.Handled = true;
        Meaning.IsVisible = true;
        await Meaning.ExplainAsync(_explain, text, word.Start, word.Length);
    }

    private void OnResize(object? sender, VectorEventArgs e)
    {
        Width = Math.Max(Width + e.Vector.X, MinWidth);
        Height = Math.Max(Height + e.Vector.Y, MinHeight);
    }

    private void OnResized(object? sender, VectorEventArgs e) => OnMoved(Position.X, Position.Y);
}
