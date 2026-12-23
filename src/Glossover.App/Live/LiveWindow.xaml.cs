using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    // Room for translations longer than a small place, in WPF units
    private const double Margins = 56;

    private static readonly TimeSpan ShortestWait = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan OutlineTime = TimeSpan.FromSeconds(3);

    private readonly Target _target;
    private readonly ProcessFrame _process;
    private readonly LiveTranslator _live = new(TimeProvider.System);
    private readonly CancellationTokenSource _stop = new();
    private readonly LiveBar _bar = new();

    private IReadOnlyList<TranslatedBlock> _shown = [];
    private PixelRect _place;
    private bool _mustRestart;
    private ImageFrame? _buffer;

    public LiveWindow(Target target, ProcessFrame process)
    {
        InitializeComponent();
        _target = target;
        _process = process;
        _place = target.Area;
        _bar.StopRequested += Close;
        _bar.RememberChanged += isRemembered => RememberChanged?.Invoke(isRemembered);
    }

    /// <summary>The user wants the translation to start by itself in this program, or not any more.</summary>
    public event Action<bool>? RememberChanged;

    /// <summary>Raised with the translations that have just appeared.</summary>
    public event Action<IEnumerable<TranslatedBlock>>? Translated;

    /// <summary>Hides the translation and stops reading for a while.</summary>
    public bool IsPaused { get; set; }

    private nint Handle => new WindowInteropHelper(this).Handle;

    private double Scale => VisualTreeHelper.GetDpi(this).DpiScaleX;

    /// <summary>Translates everything again, for example into another language.</summary>
    public void Restart() => _mustRestart = true;

    /// <summary>Shows the keys that stop the translation.</summary>
    public void ShowShortcut(string? shortcut) => _bar.ShowShortcut(shortcut);

    /// <summary>Lets the user remember the translated program.</summary>
    public void ShowApp(string name, bool isRemembered) => _bar.ShowApp(name, isRemembered);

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
        _bar.Show();
        _bar.PlaceAt(_place);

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
        Outline.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300))
        {
            BeginTime = OutlineTime,
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _stop.Cancel();
        _bar.Close();
    }

    // Runs until the followed window is closed
    private async Task FollowAsync(CancellationToken cancellationToken)
    {
        while (_target.Window is null or { IsOpen: true })
        {
            // Large areas take longer to capture, so they are checked less often
            var wait = await StepAsync(cancellationToken) * 4;
            await Task.Delay(wait > ShortestWait ? wait : ShortestWait, cancellationToken);
        }
    }

    // Returns the time it took to take and check a picture, without reading it
    private async Task<TimeSpan> StepAsync(CancellationToken cancellationToken)
    {
        var place = _target.CurrentArea;
        var hasMoved = place != _place;
        if (hasMoved)
        {
            MoveTo(place);
            _bar.PlaceAt(place);
        }

        var isInView = !IsPaused && !place.IsEmpty && _target.Window?.IsInView(place) != false;
        var isActive = isInView && !hasMoved && !_bar.ShowsOriginal;
        _bar.Visibility = isInView ? Visibility.Visible : Visibility.Hidden;
        Blocks.Visibility = isActive ? Visibility.Visible : Visibility.Hidden;
        if (!isActive) return TimeSpan.Zero;

        if (_mustRestart)
        {
            _mustRestart = false;
            _live.Reset();
        }

        var watch = Stopwatch.StartNew();
        var frame = _buffer = await Task.Run(() => ScreenCapture.Take(place, _buffer), cancellationToken);
        var hasWork = await Task.Run(() => _live.Glance(frame), cancellationToken);
        var cost = watch.Elapsed;
        ShowBlocks();
        if (!hasWork) return cost;

        await _process(_live, frame, cancellationToken);
        ShowBlocks();
        return cost;
    }

    private void ShowBlocks()
    {
        if (ReferenceEquals(_shown, _live.Visible)) return;
        var added = _live.Visible.Except(_shown, ReferenceEqualityComparer.Instance).Cast<TranslatedBlock>().ToList();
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
        _bar.BringToFront();
        Translated?.Invoke(added);
    }

    private void MoveTo(PixelRect place)
    {
        _place = place;
        var margin = (int)(Margins * Scale);
        WindowPlacement.MoveTopmost(Handle, place.Inflate(2 * margin, margin));

        Canvas.SetLeft(Blocks, 2 * margin / Scale);
        Canvas.SetTop(Blocks, margin / Scale);
        Canvas.SetLeft(Outline, 2 * margin / Scale);
        Canvas.SetTop(Outline, margin / Scale);
        Outline.Width = place.Width / Scale;
        Outline.Height = place.Height / Scale;
    }

    private async Task FailAsync()
    {
        Blocks.Children.Clear();
        _bar.ShowProblem(Strings.Failed);
        await Task.Delay(OutlineTime);
        Close();
    }
}
