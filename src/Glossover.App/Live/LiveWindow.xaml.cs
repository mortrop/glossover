using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.App.Snapshot;
using Glossover.Core.Imaging;
using Glossover.Core.Live;
using Glossover.Core.Overlay;
using Glossover.Windows;

namespace Glossover.App.Live;

public delegate Task ProcessFrame(LiveTranslator live, ImageFrame frame, CancellationToken cancellationToken);

/// <summary>
/// Lies over a window or a part of the screen and keeps its translation up to date.
/// The mouse goes through it, and screen captures do not contain it.
/// </summary>
public partial class LiveWindow : Window
{
    private const int BlurFactor = 8;
    private const double NarrowPlace = 420;

    // Room for the notice next to a small place, in WPF units
    private const double Margins = 56;

    private static readonly TimeSpan ShortestWait = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan NoticeTime = TimeSpan.FromSeconds(3);

    private readonly Target _target;
    private readonly ProcessFrame _process;
    private readonly LiveTranslator _live = new(TimeProvider.System);
    private readonly CancellationTokenSource _stop = new();

    private IReadOnlyList<TranslatedBlock> _shown = [];
    private PixelRect _place;
    private bool _mustRestart;

    public LiveWindow(Target target, ProcessFrame process)
    {
        InitializeComponent();
        _target = target;
        _process = process;
        _place = target.Area;
    }

    /// <summary>Hides the translation and stops reading for a while.</summary>
    public bool IsPaused { get; set; }

    private nint Handle => new WindowInteropHelper(this).Handle;

    private double Scale => VisualTreeHelper.GetDpi(this).DpiScaleX;

    /// <summary>Translates everything again, for example into another language.</summary>
    public void Restart() => _mustRestart = true;

    protected override async void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowPlacement.MakeClickThrough(Handle);
        if (!WindowPlacement.HideFromCapture(Handle))
        {
            await FailAsync();
            return;
        }

        MoveTo(_place);
        PillGlass.Backdrop = Blur.Shrink(ScreenCapture.Take(_place), BlurFactor, radius: 3).ToBitmap();

        try
        {
            await FollowAsync(_stop.Token);
            Close();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            await FailAsync();
        }
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        ShowNotice();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _stop.Cancel();
    }

    // Runs until the followed window is closed
    private async Task FollowAsync(CancellationToken cancellationToken)
    {
        while (_target.Window is null or { IsOpen: true })
        {
            var watch = Stopwatch.StartNew();
            await StepAsync(cancellationToken);

            // Large areas take longer to capture, so they are checked less often
            var wait = watch.Elapsed * 3;
            await Task.Delay(wait > ShortestWait ? wait : ShortestWait, cancellationToken);
        }
    }

    private async Task StepAsync(CancellationToken cancellationToken)
    {
        var place = _target.Window?.Bounds ?? _target.Area;
        var hasMoved = place != _place;
        if (hasMoved) MoveTo(place);

        var isInView = !IsPaused && !place.IsEmpty && _target.Window?.IsInView(place) != false;
        Blocks.Visibility = isInView && !hasMoved ? Visibility.Visible : Visibility.Hidden;
        if (!isInView || hasMoved) return;

        if (_mustRestart)
        {
            _mustRestart = false;
            _live.Reset();
        }

        var frame = await Task.Run(() => ScreenCapture.Take(place), cancellationToken);
        var hasWork = await Task.Run(() => _live.Glance(frame), cancellationToken);
        ShowBlocks();
        if (!hasWork) return;

        await _process(_live, frame, cancellationToken);
        ShowBlocks();
    }

    private void ShowBlocks()
    {
        if (ReferenceEquals(_shown, _live.Visible)) return;
        _shown = _live.Visible;

        var scale = Scale;
        Blocks.Children.Clear();
        foreach (var block in _shown)
        {
            Blocks.Children.Add(block.IsPlain
                ? TranslationText.Create(block, 0, 0, scale, VisualTreeHelper.GetDpi(this).PixelsPerDip)
                : TranslationText.CreatePlate(block, scale, _place.Width / scale));
        }

        // Some games put themselves on top again
        MoveTo(_place);
    }

    private void MoveTo(PixelRect place)
    {
        _place = place;
        var margin = (int)(Margins * Scale);
        WindowPlacement.MoveTopmost(Handle, place.Inflate(2 * margin, margin));

        Canvas.SetLeft(Blocks, 2 * margin / Scale);
        Canvas.SetTop(Blocks, margin / Scale);
        Canvas.SetLeft(Notice, 2 * margin / Scale);
        Canvas.SetTop(Notice, margin / Scale);
        Notice.Width = place.Width / Scale;
        Notice.Height = place.Height / Scale;
    }

    private void ShowNotice()
    {
        // Above a small place, so that it does not cover the subtitles
        if (Notice.Height < NarrowPlace && ScreenCapture.CurrentMonitor().Y < _place.Y - Margins * Scale)
            Pill.Margin = new Thickness(-2 * Margins, -Margins + 8, -2 * Margins, 0);
        UpdateLayout();
        var origin = PillGlass.TranslatePoint(default, Notice);
        PillGlass.BackdropArea = new Rect(-origin.X, -origin.Y, Notice.Width, Notice.Height);
        PillGlass.InvalidateVisual();

        Notice.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300))
        {
            BeginTime = NoticeTime,
        });
    }

    private async Task FailAsync()
    {
        Blocks.Children.Clear();
        Notice.BeginAnimation(OpacityProperty, null);
        PillText.Text = Strings.Failed;
        await Task.Delay(NoticeTime);
        Close();
    }
}
