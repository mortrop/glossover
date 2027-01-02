using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Glossover.App.Controls;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Translation;
using Glossover.Engines.Text;
using Glossover.Services;

namespace Glossover.App.Snapshot;

public delegate Task<IReadOnlyList<TranslatedBlock>> TranslatePicture(
    ImageFrame picture, CancellationToken cancellationToken);

/// <summary>Finds what a part of a translated text means. Null when there is nothing to say.</summary>
public delegate Task<WordMeaning?> ExplainPart(
    string text, int start, int length, CancellationToken cancellationToken);

/// <summary>A frozen picture of the screen where the user marks an area and sees it translated.</summary>
public partial class SnapshotView : UserControl
{
    private const int BlurFactor = 8;
    private const double Gap = 8;
    private const double Corner = 8;
    private const double MinSelection = 8;

    private readonly ImageFrame _picture;
    private readonly TranslatePicture _translate;
    private readonly ExplainPart _explain;
    private readonly double _scale;
    private readonly string _languages;
    private readonly IReadOnlyList<Target> _windows;
    private readonly bool _isForLive;

    private CancellationTokenSource _work = new();
    private CancellationTokenSource _explaining = new();
    private IReadOnlyList<TranslatedBlock> _result = [];
    private Point? _dragStart;
    private Rect _selection;
    private Target? _hovered;
    private Target? _chosen;
    private PixelRect _area;
    private TranslatedBlock? _edited;

    /// <param name="picture">The whole monitor.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="languages">Shown on the toolbar, such as "EN → PL".</param>
    /// <param name="windows">Windows to choose with one click, from the top one. Relative to the picture.</param>
    /// <param name="isForLive">Only choose what to translate live, without showing a result here.</param>
    /// <param name="translate">Translates the marked area.</param>
    /// <param name="explain">Explains a word of a translated text.</param>
    public SnapshotView(
        ImageFrame picture,
        double scale,
        string languages,
        IReadOnlyList<Target> windows,
        bool isForLive,
        TranslatePicture translate,
        ExplainPart explain)
    {
        InitializeComponent();
        _picture = picture;
        _scale = scale;
        _languages = languages;
        _windows = windows;
        _isForLive = isForLive;
        _translate = translate;
        _explain = explain;

        HintText.Text = isForLive ? Strings.LiveHint : Strings.SelectHint;
        Picture.Source = picture.ToBitmap();
        HintGlass.Backdrop = ToolbarGlass.Backdrop = EditorGlass.Backdrop =
            Blur.Shrink(picture, BlurFactor, radius: 3).ToBitmap();
        EditorSource.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnSourceReleased), handledEventsToo: true);
        SizeChanged += (_, _) => UpdateSelection(_selection);
        LayoutUpdated += (_, _) =>
        {
            AlignBackdrop(HintGlass);
            AlignBackdrop(ToolbarGlass);
            AlignBackdrop(EditorGlass);
        };
        Shade.BeginAnimation(OpacityProperty, Fade(0, 1));
    }

    /// <summary>How the translations look.</summary>
    public TextLook Look { get; init; } = TextLook.Original;

    public event Action? CloseRequested;

    /// <summary>A place was marked to be translated here. Relative to the picture.</summary>
    public event Action<Target>? Chosen;

    /// <summary>The user wants to keep translating this place. Relative to the picture.</summary>
    public event Action<Target>? LiveRequested;

    /// <summary>The user wants to leave this translation on the screen. The place is relative to the picture.</summary>
    public event Action<BitmapSource, PixelRect>? PinRequested;

    /// <summary>The user has written a better translation of one text.</summary>
    public event Action<Term>? Corrected;

    /// <summary>Marks a place and translates it, or passes it on for live translation.</summary>
    public async Task SelectAsync(Target target)
    {
        _chosen = target;
        _hovered = null;
        if (_isForLive)
        {
            LiveRequested?.Invoke(target);
            return;
        }

        Chosen?.Invoke(target);
        var area = _area = target.Area;
        _work.Cancel();
        _work = new CancellationTokenSource();
        var token = _work.Token;

        Hint.Visibility = Visibility.Collapsed;
        UpdateSelection(new Rect(area.X / _scale, area.Y / _scale, area.Width / _scale, area.Height / _scale));
        ShowStatus(Strings.Translating, canUse: false);
        Toolbar.Visibility = Visibility.Visible;

        try
        {
            var picture = _picture.Crop(area);
            var result = await _translate(picture, token);
            if (token.IsCancellationRequested) return;
            ShowResult(result, area);
            if (picture.IsBlack()) ShowStatus(Strings.BlackPicture, canUse: false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) ShowStatus(Strings.Failed, canUse: false);
        }
    }

    public void CancelWork() => _work.Cancel();

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (Toolbar.IsMouseOver || Hint.IsMouseOver || Editor.IsMouseOver) return;
        if (_edited is not null)
        {
            CloseEditor();
            return;
        }

        _dragStart = e.GetPosition(this);
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragStart is not { } start)
        {
            if (_chosen is null && !Hint.IsMouseOver) Hover(e.GetPosition(this));
            else if (_edited is null) OutlineBlock(BlockAt(e.GetPosition(this)));
            return;
        }

        var area = Rect.Intersect(new Rect(start, e.GetPosition(this)), new Rect(RenderSize));
        if (area.IsEmpty || Math.Max(area.Width, area.Height) < MinSelection) return;

        _work.Cancel();
        _result = [];
        _chosen = null;
        _hovered = null;
        Blocks.Children.Clear();
        OutlineBlock(null);
        Hint.Visibility = Visibility.Collapsed;
        Toolbar.Visibility = Visibility.Hidden;
        UpdateSelection(area);
    }

    protected override async void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_dragStart is not { } start) return;
        var end = e.GetPosition(this);

        // Releasing the mouse reports a move at once. It still belongs to the drag, otherwise
        // the window under the pointer would replace the marked area.
        ReleaseMouseCapture();
        _dragStart = null;

        var area = Rect.Intersect(new Rect(start, end), new Rect(RenderSize));
        if (area.IsEmpty || Math.Max(area.Width, area.Height) < MinSelection)
        {
            if (_hovered is { } window) await SelectAsync(window);
            else if (BlockAt(end) is { } block) OpenEditor(block);
            else CloseRequested?.Invoke();
            return;
        }

        // Too thin for any text, so let the user try again
        if (Math.Min(area.Width, area.Height) < MinSelection)
        {
            UpdateSelection(default);
            Hint.Visibility = Visibility.Visible;
            return;
        }

        await SelectAsync(new Target(PixelRect.FromEdges(
            (int)(area.Left * _scale), (int)(area.Top * _scale),
            (int)(area.Right * _scale), (int)(area.Bottom * _scale)).Intersect(_picture.Bounds)));
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        CloseRequested?.Invoke();
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_edited is not null)
        {
            if (e.Key == Key.Escape) CloseEditor();
            else if (e.Key == Key.Enter) SaveCorrection();
        }
        else if (e.Key == Key.Escape) CloseRequested?.Invoke();
        else if (e.Key == Key.Space && !e.IsRepeat) Peek(true);
        else if (e.Key == Key.Enter) await SelectAsync(new Target(_picture.Bounds));
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) Copy(block => block.Translation);
        else if (e.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            Copy(block => block.Source.Text);
        else if (e.Key == Key.P && Keyboard.Modifiers == ModifierKeys.Control) Pin();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key == Key.Space && _edited is null) Peek(false);
    }

    private static DoubleAnimation Fade(double from, double to) =>
        new(from, to, TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 120 : 0));

    // Marks the window under the pointer
    private void Hover(Point point)
    {
        var pixel = new PixelRect((int)(point.X * _scale), (int)(point.Y * _scale), 1, 1);
        var window = _windows.FirstOrDefault(w => !w.Area.Intersect(pixel).IsEmpty);
        if (window == _hovered) return;

        _hovered = window;
        UpdateSelection(window is null ? default : new Rect(
            window.Area.X / _scale, window.Area.Y / _scale,
            window.Area.Width / _scale, window.Area.Height / _scale));
    }

    private void ShowResult(IReadOnlyList<TranslatedBlock> result, PixelRect area)
    {
        _result = result;
        DrawBlocks(area);
        Blocks.BeginAnimation(OpacityProperty, Fade(0, 1));
        ShowStatus(result.Count == 0 ? Strings.NothingFound : _languages, canUse: result.Count > 0);
        PlaceToolbar();
    }

    private void DrawBlocks(PixelRect area)
    {
        Blocks.Children.Clear();
        foreach (var element in DrawResult(area))
        {
            TranslationOverlay.Move(element, area.X / _scale, area.Y / _scale);
            Blocks.Children.Add(element);
        }
    }

    private TranslatedBlock? BlockAt(Point point)
    {
        if (Toolbar.IsMouseOver) return null;
        var pixel = new PixelRect((int)(point.X * _scale) - _area.X, (int)(point.Y * _scale) - _area.Y, 1, 1);
        return _result.FirstOrDefault(block => !block.Area.Intersect(pixel).IsEmpty);
    }

    private void OutlineBlock(TranslatedBlock? block)
    {
        Cursor = block is null ? Cursors.Cross : Cursors.Hand;
        BlockOutline.Data = block is null ? null : new RectangleGeometry(PlaceOf(block), Corner / 2, Corner / 2);
    }

    private Rect PlaceOf(TranslatedBlock block)
    {
        var place = block.Area.Offset(_area.X, _area.Y).Inflate(2, 2);
        return new Rect(place.X / _scale, place.Y / _scale, place.Width / _scale, place.Height / _scale);
    }

    private void OpenEditor(TranslatedBlock block)
    {
        _edited = block;
        OutlineBlock(block);
        EditorSource.Text = block.Source.Text;
        Meaning.Text = Strings.ClickWord;
        EditorBox.Text = block.Translation;
        Editor.Visibility = Visibility.Visible;
        Editor.UpdateLayout();
        PlaceNear(PlaceOf(block), Editor);
        EditorBox.Focus();
        EditorBox.SelectAll();
    }

    private void CloseEditor()
    {
        _explaining.Cancel();
        _edited = null;
        OutlineBlock(null);
        Editor.Visibility = Visibility.Hidden;
        Focus();
    }

    // A click chooses a word, and dragging chooses a few
    private async void OnSourceReleased(object sender, MouseButtonEventArgs e)
    {
        var text = EditorSource.Text;
        var words = EditorSource.SelectionLength > 0
            ? WordFinder.FindAll(text, EditorSource.SelectionStart, EditorSource.SelectionLength)
            : WordFinder.Find(text, EditorSource.GetCharacterIndexFromPoint(e.GetPosition(EditorSource), snapToText: false));
        if (words is { } found) await ExplainAsync(text, found.Start, found.Length);
    }

    private async Task ExplainAsync(string text, int start, int length)
    {
        _explaining.Cancel();
        _explaining = new CancellationTokenSource();
        var token = _explaining.Token;
        EditorSource.Select(start, length);
        try
        {
            var meaning = await _explain(text, start, length, token);
            if (!token.IsCancellationRequested) ShowMeaning(text.Substring(start, length), meaning);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) Meaning.Text = Strings.Failed;
        }
    }

    private void ShowMeaning(string word, WordMeaning? meaning)
    {
        if (meaning is null)
        {
            Meaning.Text = Strings.NoMeaning;
            return;
        }

        Meaning.Inlines.Clear();
        Meaning.Inlines.Add(new Run(word + "  →  "));
        Meaning.Inlines.Add(new Run(meaning.InText ?? meaning.Alone) { Foreground = EditorBox.Foreground });
        if (meaning is { InText: not null, Alone: not null }) Meaning.Inlines.Add(new Run("  ·  " + meaning.Alone));

        // The same words in the translation, ready to be replaced. The user may have changed it already.
        var translation = EditorBox.Text;
        var isThere = meaning is { InText: not null, Place: >= 0 }
            && string.CompareOrdinal(translation, meaning.Place, meaning.InText, 0, meaning.InText.Length) == 0;
        EditorBox.Focus();
        EditorBox.Select(isThere ? meaning.Place : translation.Length, isThere ? meaning.InText!.Length : 0);
    }

    private void SaveCorrection()
    {
        var translation = EditorBox.Text.Trim();
        if (_edited is not { } edited || translation.Length == 0) return;
        CloseEditor();
        if (translation == edited.Translation) return;

        _result = [.. _result.Select(block =>
            block.Source.Text == edited.Source.Text ? block with { Translation = translation } : block)];
        DrawBlocks(_area);
        try
        {
            Corrected?.Invoke(new Term(edited.Source.Text, translation));
            Status.Text = Strings.AddedToGlossary;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status.Text = Strings.FileFailed;
        }
    }

    private void ShowStatus(string text, bool canUse)
    {
        Status.Text = text;
        PinButton.Visibility = CanPin ? Visibility.Visible : Visibility.Collapsed;
        Actions.Visibility = canUse ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateSelection(Rect selection)
    {
        _selection = selection;
        var hole = new RectangleGeometry(selection, Corner, Corner);
        Shade.Data = new CombinedGeometry(
            GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(RenderSize)), hole);
        Outline.Data = hole;
        Blocks.Clip = hole;
        PlaceToolbar();
    }

    private void PlaceToolbar()
    {
        PlaceNear(_selection, Toolbar);

        // On a full screen it lies at the bottom, where subtitles are, so then the top is better
        var place = new Rect(Canvas.GetLeft(Toolbar), Canvas.GetTop(Toolbar), Toolbar.ActualWidth, Toolbar.ActualHeight);
        var atTop = place with { Y = _selection.Top + Gap };
        if (_selection.Contains(place) && CoversText(place) && !CoversText(atTop)) Canvas.SetTop(Toolbar, atTop.Y);
    }

    private bool CoversText(Rect place) => Blocks.Children.OfType<FrameworkElement>().Any(block =>
        place.IntersectsWith(new Rect(Canvas.GetLeft(block), Canvas.GetTop(block), block.Width, block.Height)));

    // Below the place, above it when there is no room, or inside when it fills the screen
    private void PlaceNear(Rect place, FrameworkElement panel)
    {
        double width = panel.ActualWidth, height = panel.ActualHeight;
        var x = place.Left + (place.Width - width) / 2;
        var y = place.Bottom + Gap;
        if (y + height + Gap > ActualHeight) y = place.Top - Gap - height;
        if (y < Gap) y = place.Bottom - Gap - height;

        Canvas.SetLeft(panel, Math.Round(Math.Max(Gap, Math.Min(x, ActualWidth - width - Gap))));
        Canvas.SetTop(panel, Math.Round(y));
    }

    private void AlignBackdrop(GlassPanel panel)
    {
        if (!panel.IsVisible) return;
        var origin = panel.TranslatePoint(default, this);
        var area = new Rect(-origin.X, -origin.Y, ActualWidth, ActualHeight);
        if (area == panel.BackdropArea) return;
        panel.BackdropArea = area;
        panel.InvalidateVisual();
    }

    private void Peek(bool showOriginal) =>
        Blocks.BeginAnimation(OpacityProperty, Fade(Blocks.Opacity, showOriginal ? 0 : 1));

    private void Copy(Func<TranslatedBlock, string> text)
    {
        if (_result.Count == 0) return;
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, _result.Select(text)));
            Status.Text = Strings.Copied;
        }
        catch (ExternalException)
        {
            // Another program is holding the clipboard
            Status.Text = Strings.CopyFailed;
        }
    }

    // A whole monitor would cover everything, so it cannot be pinned
    private bool CanPin => _result.Count > 0 && _area != _picture.Bounds;

    private void Pin()
    {
        if (!CanPin) return;

        var canvas = new Canvas { Background = new ImageBrush(_picture.Crop(_area).ToBitmap()) };
        foreach (var element in DrawResult(_area)) canvas.Children.Add(element);
        var size = new Size(_area.Width / _scale, _area.Height / _scale);
        canvas.Measure(size);
        canvas.Arrange(new Rect(size));
        var picture = new RenderTargetBitmap(
            _area.Width, _area.Height, 96 * _scale, 96 * _scale, PixelFormats.Pbgra32);
        picture.Render(canvas);
        picture.Freeze();
        PinRequested?.Invoke(picture, _area);
    }

    private List<FrameworkElement> DrawResult(PixelRect area) =>
        TranslationOverlay.Draw(_result, new PixelRect(0, 0, area.Width, area.Height), _scale, usesPlates: false, Look);

    private void OnToolbarSizeChanged(object sender, SizeChangedEventArgs e) => PlaceToolbar();

    private void OnCopyClick(object sender, RoutedEventArgs e) => Copy(block => block.Translation);

    private void OnPinClick(object sender, RoutedEventArgs e) => Pin();

    private async void OnFullScreenClick(object sender, RoutedEventArgs e) =>
        await SelectAsync(new Target(_picture.Bounds));

    private void OnLiveClick(object sender, RoutedEventArgs e)
    {
        if (_chosen is { } target) LiveRequested?.Invoke(target);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e) => SaveCorrection();

    private void OnPeekStart(object sender, MouseButtonEventArgs e) => Peek(true);

    private void OnPeekEnd(object sender, MouseEventArgs e) => Peek(false);

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();
}
