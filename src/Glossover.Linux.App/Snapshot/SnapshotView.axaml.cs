using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Translation;
using Glossover.Engines.Text;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Snapshot;

public delegate Task<IReadOnlyList<TranslatedBlock>> TranslatePicture(
    ImageFrame picture, CancellationToken cancellationToken);

/// <summary>Finds what a part of a translated text means. Null when there is nothing to say.</summary>
public delegate Task<WordMeaning?> ExplainPart(
    string text, int start, int length, CancellationToken cancellationToken);

/// <summary>A frozen picture of the screen where the user marks an area and sees it translated.</summary>
public sealed partial class SnapshotView : UserControl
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
    private bool _isSpaceDown;

    /// <param name="picture">The whole monitor.</param>
    /// <param name="scale">Physical pixels per unit of the interface.</param>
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
        SizeChanged += (_, _) => UpdateSelection(_selection);
        Toolbar.SizeChanged += (_, _) => PlaceToolbar();
        LayoutUpdated += (_, _) =>
        {
            AlignBackdrop(HintGlass);
            AlignBackdrop(ToolbarGlass);
            AlignBackdrop(EditorGlass);
        };
        AttachedToVisualTree += (_, _) => Shade.Opacity = 1;

        // The button handles these events itself, so they are taken before it
        PeekButton.AddHandler(PointerPressedEvent, (_, _) => Peek(true), RoutingStrategies.Tunnel);
        PeekButton.AddHandler(PointerReleasedEvent, (_, _) => Peek(false), RoutingStrategies.Tunnel);
        PeekButton.PointerCaptureLost += (_, _) => Peek(false);
        Editor.AddHandler(KeyDownEvent, OnEditorKeyDown, RoutingStrategies.Tunnel);
        EditorSource.AddHandler(PointerReleasedEvent, OnSourceReleased, handledEventsToo: true);
    }

    /// <summary>How the translations look.</summary>
    public TextLook Look { get; init; } = TextLook.Original;

    public event Action? CloseRequested;

    /// <summary>A place was marked to be translated here. Relative to the picture.</summary>
    public event Action<Target>? Chosen;

    /// <summary>The user wants to keep translating this place. Relative to the picture.</summary>
    public event Action<Target>? LiveRequested;

    /// <summary>The user wants to leave this translation on the screen. The place is relative to the picture.</summary>
    public event Action<Bitmap, PixelRect>? PinRequested;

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

        Hint.IsVisible = false;
        UpdateSelection(ToUnits(area));
        ShowStatus(Strings.Translating, canUse: false);
        Toolbar.IsVisible = true;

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

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (Toolbar.IsPointerOver || Hint.IsPointerOver || Editor.IsPointerOver) return;
        if (_edited is not null)
        {
            CloseEditor();
            return;
        }

        _dragStart = e.GetPosition(this);
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var point = e.GetPosition(this);
        if (_dragStart is not { } start)
        {
            if (_chosen is null && !Hint.IsPointerOver) Hover(point);
            else if (_edited is null) OutlineBlock(BlockAt(point));
            return;
        }

        var area = Mark(start, point);
        if (Math.Max(area.Width, area.Height) < MinSelection) return;

        _work.Cancel();
        _result = [];
        _chosen = null;
        _hovered = null;
        Blocks.Children.Clear();
        Blocks.Opacity = 0;
        OutlineBlock(null);
        Hint.IsVisible = false;
        Toolbar.IsVisible = false;
        UpdateSelection(area);
    }

    protected override async void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            CloseRequested?.Invoke();
            return;
        }

        if (_dragStart is not { } start) return;
        var end = e.GetPosition(this);
        e.Pointer.Capture(null);
        _dragStart = null;

        var area = Mark(start, end);
        if (Math.Max(area.Width, area.Height) < MinSelection)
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
            Hint.IsVisible = true;
            return;
        }

        await SelectAsync(new Target(PixelRect.FromEdges(
            (int)(area.Left * _scale), (int)(area.Top * _scale),
            (int)(area.Right * _scale), (int)(area.Bottom * _scale)).Intersect(_picture.Bounds)));
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_edited is not null) return;
        if (e.Key == Key.Escape) CloseRequested?.Invoke();
        else if (e.Key == Key.Space && !_isSpaceDown) Peek(_isSpaceDown = true);
        else if (e.Key == Key.Enter) await SelectAsync(new Target(_picture.Bounds));
        else if (e is { Key: Key.C, KeyModifiers: KeyModifiers.Control }) await CopyAsync(block => block.Translation);
        else if (e is { Key: Key.C, KeyModifiers: KeyModifiers.Control | KeyModifiers.Shift })
            await CopyAsync(block => block.Source.Text);
        else if (e is { Key: Key.P, KeyModifiers: KeyModifiers.Control }) Pin();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key != Key.Space || !_isSpaceDown) return;
        Peek(_isSpaceDown = false);
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Escape or Key.Enter)) return;
        e.Handled = true;
        if (e.Key == Key.Escape) CloseEditor();
        else SaveCorrection();
    }

    private Rect Mark(Point start, Point end) => new Rect(start, end).Normalize().Intersect(new Rect(Bounds.Size));

    private Rect ToUnits(PixelRect area) =>
        new(area.X / _scale, area.Y / _scale, area.Width / _scale, area.Height / _scale);

    // Marks the window under the pointer
    private void Hover(Point point)
    {
        var pixel = new PixelRect((int)(point.X * _scale), (int)(point.Y * _scale), 1, 1);
        var window = _windows.FirstOrDefault(w => !w.Area.Intersect(pixel).IsEmpty);
        if (window == _hovered) return;

        _hovered = window;
        UpdateSelection(window is null ? default : ToUnits(window.Area));
    }

    private void ShowResult(IReadOnlyList<TranslatedBlock> result, PixelRect area)
    {
        _result = result;
        DrawBlocks(area);
        Blocks.Opacity = 1;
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
        if (Toolbar.IsPointerOver) return null;
        var pixel = new PixelRect((int)(point.X * _scale) - _area.X, (int)(point.Y * _scale) - _area.Y, 1, 1);
        return _result.FirstOrDefault(block => !block.Area.Intersect(pixel).IsEmpty);
    }

    private void OutlineBlock(TranslatedBlock? block)
    {
        Cursor = new Cursor(block is null ? StandardCursorType.Cross : StandardCursorType.Hand);
        BlockOutline.Data = block is null ? null : new RectangleGeometry(PlaceOf(block), Corner / 2, Corner / 2);
    }

    private Rect PlaceOf(TranslatedBlock block) => ToUnits(block.Area.Offset(_area.X, _area.Y).Inflate(2, 2));

    private void OpenEditor(TranslatedBlock block)
    {
        _edited = block;
        OutlineBlock(block);
        EditorSource.Text = block.Source.Text;
        EditorSource.ClearSelection();
        Meaning.Text = Strings.ClickWord;
        EditorBox.Text = block.Translation;
        Editor.IsVisible = true;
        UpdateLayout();
        PlaceNear(PlaceOf(block), Editor);
        EditorBox.Focus();
        EditorBox.SelectAll();
    }

    private void CloseEditor()
    {
        _explaining.Cancel();
        _edited = null;
        OutlineBlock(null);
        Editor.IsVisible = false;
        Focus();
    }

    // A click chooses a word, and dragging chooses a few
    private async void OnSourceReleased(object? sender, PointerReleasedEventArgs e)
    {
        var text = EditorSource.Text ?? "";
        var start = Math.Min(EditorSource.SelectionStart, EditorSource.SelectionEnd);
        var end = Math.Max(EditorSource.SelectionStart, EditorSource.SelectionEnd);
        var words = start < end ? WordFinder.FindAll(text, start, end - start) : WordFinder.Find(text, LetterAt(e));
        if (words is { } found) await ExplainAsync(text, found.Start, found.Length);
    }

    private int LetterAt(PointerEventArgs e)
    {
        var presenter = EditorSource.GetVisualDescendants().OfType<TextPresenter>().First();
        var hit = presenter.TextLayout.HitTestPoint(e.GetPosition(presenter));
        return hit.IsInside ? hit.CharacterHit.FirstCharacterIndex : -1;
    }

    private async Task ExplainAsync(string text, int start, int length)
    {
        _explaining.Cancel();
        _explaining = new CancellationTokenSource();
        var token = _explaining.Token;
        (EditorSource.SelectionStart, EditorSource.SelectionEnd) = (start, start + length);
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

        Meaning.Text = null;
        Meaning.Inlines!.Clear();
        Meaning.Inlines.Add(new Run(word + "  →  "));
        Meaning.Inlines.Add(new Run(meaning.InText ?? meaning.Alone) { Foreground = EditorBox.Foreground });
        if (meaning is { InText: not null, Alone: not null }) Meaning.Inlines.Add(new Run("  ·  " + meaning.Alone));

        // The same words in the translation, ready to be replaced. The user may have changed it already.
        var translation = EditorBox.Text ?? "";
        var isThere = meaning is { InText: not null, Place: >= 0 }
            && string.CompareOrdinal(translation, meaning.Place, meaning.InText, 0, meaning.InText.Length) == 0;
        EditorBox.Focus();
        EditorBox.SelectionStart = isThere ? meaning.Place : translation.Length;
        EditorBox.SelectionEnd = EditorBox.SelectionStart + (isThere ? meaning.InText!.Length : 0);
    }

    private void SaveCorrection()
    {
        var translation = EditorBox.Text?.Trim() ?? "";
        if (_edited is not { } edited || translation.Length == 0) return;
        CloseEditor();
        if (translation == edited.Translation) return;

        _result = [.. _result.Select(block =>
            block.Source.Text == edited.Source.Text ? block with { Translation = translation } : block)];
        DrawBlocks(_area);
        Status.Text = Strings.AddedToGlossary;
        Corrected?.Invoke(new Term(edited.Source.Text, translation));
    }

    private void ShowStatus(string text, bool canUse)
    {
        Status.Text = text;
        PinButton.IsVisible = CanPin;
        Actions.IsVisible = canUse;
    }

    private void UpdateSelection(Rect selection)
    {
        _selection = selection;
        var hole = new RectangleGeometry(selection, Corner, Corner);
        Shade.Data = new CombinedGeometry(
            GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(Bounds.Size)), hole);
        Outline.Data = hole;
        Blocks.Clip = hole;
        PlaceToolbar();
    }

    private void PlaceToolbar()
    {
        PlaceNear(_selection, Toolbar);

        // On a full screen it lies at the bottom, where subtitles are, so then the top is better
        var place = new Rect(new Point(Canvas.GetLeft(Toolbar), Canvas.GetTop(Toolbar)), Toolbar.Bounds.Size);
        var atTop = place.WithY(_selection.Top + Gap);
        if (_selection.Contains(place) && CoversText(place) && !CoversText(atTop)) Canvas.SetTop(Toolbar, atTop.Y);
    }

    private bool CoversText(Rect place) => Blocks.Children.Any(block =>
        place.Intersects(new Rect(Canvas.GetLeft(block), Canvas.GetTop(block), block.Width, block.Height)));

    // Below the place, above it when there is no room, or inside when it fills the screen
    private void PlaceNear(Rect place, Control panel)
    {
        var (width, height) = panel.Bounds.Size;
        var x = place.Left + (place.Width - width) / 2;
        var y = place.Bottom + Gap;
        if (y + height + Gap > Bounds.Height) y = place.Top - Gap - height;
        if (y < Gap) y = place.Bottom - Gap - height;

        Canvas.SetLeft(panel, Math.Round(Math.Max(Gap, Math.Min(x, Bounds.Width - width - Gap))));
        Canvas.SetTop(panel, Math.Round(y));
    }

    private void AlignBackdrop(GlassPanel panel)
    {
        if (!panel.IsEffectivelyVisible || panel.TranslatePoint(default, this) is not { } origin) return;
        var area = new Rect(-origin.X, -origin.Y, Bounds.Width, Bounds.Height);
        if (area == panel.BackdropArea) return;
        panel.BackdropArea = area;
        panel.InvalidateVisual();
    }

    private void Peek(bool showsOriginal) => Blocks.Opacity = showsOriginal || _result.Count == 0 ? 0 : 1;

    private async Task CopyAsync(Func<TranslatedBlock, string> text)
    {
        if (_result.Count == 0 || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard) return;
        try
        {
            await clipboard.SetTextAsync(string.Join(Environment.NewLine, _result.Select(text)));
            Status.Text = Strings.Copied;
        }
        catch (Exception)
        {
            Status.Text = Strings.CopyFailed;
        }
    }

    // A whole monitor would cover everything, so it cannot be pinned
    private bool CanPin => _result.Count > 0 && _area != _picture.Bounds;

    private void Pin()
    {
        if (!CanPin) return;

        var canvas = new Canvas { Background = new ImageBrush(_picture.Crop(_area).ToBitmap()) };
        canvas.Children.AddRange(DrawResult(_area));
        var size = new Size(_area.Width / _scale, _area.Height / _scale);
        canvas.Measure(size);
        canvas.Arrange(new Rect(size));
        var picture = new RenderTargetBitmap(new PixelSize(_area.Width, _area.Height), new Vector(96, 96) * _scale);
        picture.Render(canvas);
        PinRequested?.Invoke(picture, _area);
    }

    private List<Control> DrawResult(PixelRect area) =>
        TranslationOverlay.Draw(_result, new PixelRect(0, 0, area.Width, area.Height), _scale, usesPlates: false, Look);

    private async void OnCopyClick(object? sender, RoutedEventArgs e) => await CopyAsync(block => block.Translation);

    private void OnPinClick(object? sender, RoutedEventArgs e) => Pin();

    private async void OnFullScreenClick(object? sender, RoutedEventArgs e) =>
        await SelectAsync(new Target(_picture.Bounds));

    private void OnLiveClick(object? sender, RoutedEventArgs e)
    {
        if (_chosen is { } target) LiveRequested?.Invoke(target);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e) => SaveCorrection();

    private void OnCloseClick(object? sender, RoutedEventArgs e) => CloseRequested?.Invoke();
}
