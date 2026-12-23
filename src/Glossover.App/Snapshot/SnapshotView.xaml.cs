using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.App.Snapshot;

public delegate Task<IReadOnlyList<TranslatedBlock>> TranslatePicture(
    ImageFrame picture, CancellationToken cancellationToken);

/// <summary>A frozen picture of the screen where the user marks an area and sees it translated.</summary>
public partial class SnapshotView : UserControl
{
    private const int BlurFactor = 8;
    private const double Gap = 8;
    private const double Corner = 8;
    private const double MinSelection = 8;

    private readonly ImageFrame _picture;
    private readonly TranslatePicture _translate;
    private readonly double _scale;
    private readonly string _languages;
    private readonly IReadOnlyList<Target> _windows;
    private readonly bool _isForLive;

    private CancellationTokenSource _work = new();
    private IReadOnlyList<TranslatedBlock> _result = [];
    private Point? _dragStart;
    private Rect _selection;
    private Target? _hovered;
    private Target? _chosen;

    /// <param name="picture">The whole monitor.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="languages">Shown on the toolbar, such as "EN → PL".</param>
    /// <param name="windows">Windows to choose with one click, from the top one. Relative to the picture.</param>
    /// <param name="isForLive">Only choose what to translate live, without showing a result here.</param>
    /// <param name="translate">Translates the marked area.</param>
    public SnapshotView(
        ImageFrame picture,
        double scale,
        string languages,
        IReadOnlyList<Target> windows,
        bool isForLive,
        TranslatePicture translate)
    {
        InitializeComponent();
        _picture = picture;
        _scale = scale;
        _languages = languages;
        _windows = windows;
        _isForLive = isForLive;
        _translate = translate;

        HintText.Text = isForLive ? Strings.LiveHint : Strings.SelectHint;
        Picture.Source = picture.ToBitmap();
        HintGlass.Backdrop = ToolbarGlass.Backdrop =
            Blur.Shrink(picture, BlurFactor, radius: 3).ToBitmap();
        SizeChanged += (_, _) => UpdateSelection(_selection);
        LayoutUpdated += (_, _) =>
        {
            AlignBackdrop(HintGlass);
            AlignBackdrop(ToolbarGlass);
        };
        Shade.BeginAnimation(OpacityProperty, Fade(0, 1));
    }

    public event Action? CloseRequested;

    /// <summary>The user wants to keep translating this place. Relative to the picture.</summary>
    public event Action<Target>? LiveRequested;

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

        var area = target.Area;
        _work.Cancel();
        _work = new CancellationTokenSource();
        var token = _work.Token;

        Hint.Visibility = Visibility.Collapsed;
        UpdateSelection(new Rect(area.X / _scale, area.Y / _scale, area.Width / _scale, area.Height / _scale));
        ShowStatus(Strings.Translating, canUse: false);
        Toolbar.Visibility = Visibility.Visible;

        try
        {
            var result = await _translate(_picture.Crop(area), token);
            if (token.IsCancellationRequested) return;
            ShowResult(result, area);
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
        if (Toolbar.IsMouseOver || Hint.IsMouseOver) return;
        _dragStart = e.GetPosition(this);
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragStart is not { } start)
        {
            if (_chosen is null && !Hint.IsMouseOver) Hover(e.GetPosition(this));
            return;
        }

        var area = Rect.Intersect(new Rect(start, e.GetPosition(this)), new Rect(RenderSize));
        if (area.IsEmpty || Math.Max(area.Width, area.Height) < MinSelection) return;

        _work.Cancel();
        _result = [];
        _chosen = null;
        _hovered = null;
        Blocks.Children.Clear();
        Hint.Visibility = Visibility.Collapsed;
        Toolbar.Visibility = Visibility.Hidden;
        UpdateSelection(area);
    }

    protected override async void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_dragStart is not { } start) return;
        _dragStart = null;
        ReleaseMouseCapture();

        var end = e.GetPosition(this);
        if (Math.Abs(end.X - start.X) < MinSelection || Math.Abs(end.Y - start.Y) < MinSelection)
        {
            if (_hovered is { } window) await SelectAsync(window);
            else CloseRequested?.Invoke();
            return;
        }

        await SelectAsync(new Target(PixelRect.FromEdges(
            (int)(_selection.Left * _scale), (int)(_selection.Top * _scale),
            (int)(_selection.Right * _scale), (int)(_selection.Bottom * _scale)).Intersect(_picture.Bounds)));
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        CloseRequested?.Invoke();
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) CloseRequested?.Invoke();
        else if (e.Key == Key.Space && !e.IsRepeat) Peek(true);
        else if (e.Key == Key.Enter) await SelectAsync(new Target(_picture.Bounds));
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) CopyResult();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key == Key.Space) Peek(false);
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
        Blocks.Children.Clear();
        foreach (var block in result)
        {
            Blocks.Children.Add(TranslationText.Create(
                block, area.X, area.Y, _scale, VisualTreeHelper.GetDpi(this).PixelsPerDip));
        }

        Blocks.BeginAnimation(OpacityProperty, Fade(0, 1));
        ShowStatus(result.Count == 0 ? Strings.NothingFound : _languages, canUse: result.Count > 0);
    }

    private void ShowStatus(string text, bool canUse)
    {
        Status.Text = text;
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

    // Below the selection, above it when there is no room, or inside when it fills the screen
    private void PlaceToolbar()
    {
        double width = Toolbar.ActualWidth, height = Toolbar.ActualHeight;
        var x = _selection.Left + (_selection.Width - width) / 2;
        var y = _selection.Bottom + Gap;
        if (y + height + Gap > ActualHeight) y = _selection.Top - Gap - height;
        if (y < Gap) y = _selection.Bottom - Gap - height;

        Canvas.SetLeft(Toolbar, Math.Round(Math.Max(Gap, Math.Min(x, ActualWidth - width - Gap))));
        Canvas.SetTop(Toolbar, Math.Round(y));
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

    private void CopyResult()
    {
        if (_result.Count == 0) return;
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, _result.Select(block => block.Translation)));
            Status.Text = Strings.Copied;
        }
        catch (ExternalException)
        {
            // Another program is holding the clipboard
            Status.Text = Strings.CopyFailed;
        }
    }

    private void OnToolbarSizeChanged(object sender, SizeChangedEventArgs e) => PlaceToolbar();

    private void OnCopyClick(object sender, RoutedEventArgs e) => CopyResult();

    private async void OnFullScreenClick(object sender, RoutedEventArgs e) =>
        await SelectAsync(new Target(_picture.Bounds));

    private void OnLiveClick(object sender, RoutedEventArgs e)
    {
        if (_chosen is { } target) LiveRequested?.Invoke(target);
    }

    private void OnPeekStart(object sender, MouseButtonEventArgs e) => Peek(true);

    private void OnPeekEnd(object sender, MouseEventArgs e) => Peek(false);

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();
}
