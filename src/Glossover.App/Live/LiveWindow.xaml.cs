using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Glossover.App.Services;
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
    private const double CalmOutline = 0.6;

    private static readonly TimeSpan CalmWait = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan BusyWait = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan MovingWait = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan LockedWait = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan OutlineTime = TimeSpan.FromSeconds(3);

    private readonly Target _target;
    private readonly ProcessFrame _process;
    private readonly LiveTranslator _live = new(TimeProvider.System);
    private readonly CancellationTokenSource _stop = new();
    private readonly LiveBar _bar = new();

    private readonly LiveOverlay _overlay = new();
    private IReadOnlyList<TranslatedBlock> _shown = [];
    private bool _mustArrange;
    private PixelRect _place;
    private bool _mustRestart;
    private bool _showsOriginal;
    private DesktopWindow? _front;

    // One picture is being read while the next ones are taken
    private Task _reading = Task.CompletedTask;
    private ImageFrame? _readFrame;
    private ImageFrame? _buffer;

    public LiveWindow(Target target, ProcessFrame process)
    {
        InitializeComponent();
        _target = target;
        _process = process;
        _place = target.Area;
        _bar.StopRequested += Close;
        _bar.OriginalRequested += () => ShowsOriginal = !ShowsOriginal;
        _bar.RememberChanged += isRemembered => RememberChanged?.Invoke(isRemembered);
    }

    /// <summary>The user wants the translation to start by itself in this program, or not any more.</summary>
    public event Action<bool>? RememberChanged;

    /// <summary>Raised with the translations that have just appeared.</summary>
    public event Action<IEnumerable<TranslatedBlock>>? Translated;

    /// <summary>How the translations look.</summary>
    public TextLook Look
    {
        get => _overlay.Look;
        set
        {
            _mustArrange |= value != _overlay.Look;
            _overlay.Look = value;
        }
    }

    /// <summary>Hides the translation and stops reading for a while.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The user wants to see the screen without the translation. Nothing is read then.</summary>
    public bool ShowsOriginal
    {
        get => _showsOriginal;
        set
        {
            _showsOriginal = value;
            _bar.ShowOriginal(value);

            // The next step decides whether to show them again
            if (value) Blocks.Visibility = Visibility.Hidden;
        }
    }

    private nint Handle => new WindowInteropHelper(this).Handle;

    private double Scale => VisualTreeHelper.GetDpi(this).DpiScaleX;

    /// <summary>Translates everything again, for example into another language.</summary>
    public void Restart() => _mustRestart = true;

    /// <summary>Shows the keys that stop the translation or hide it.</summary>
    public void ShowShortcuts(string? stop, string? original) => _bar.ShowShortcuts(stop, original);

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

        // Nothing else shows where a chosen place is. A window or a full screen has its own edges.
        var isWhole = _target.Window is null ? ScreenCapture.MonitorOf(_place) == _place : _target.Part == RelativeRect.Whole;
        Outline.BeginAnimation(OpacityProperty, new DoubleAnimation(1, isWhole ? 0 : CalmOutline, TimeSpan.FromMilliseconds(300))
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
            var cost = await StepAsync(cancellationToken);
            var (wait, shortest) = _live.IsMoving ? (cost, MovingWait)
                : !_reading.IsCompleted ? (cost * 2, BusyWait)
                : (cost * 4, CalmWait);
            await Task.Delay(wait > shortest ? wait : shortest, cancellationToken);
        }
    }

    // Returns the time it took to take and check a picture, without reading it. The next one waits accordingly.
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
        var isActive = isInView && !hasMoved && !ShowsOriginal;
        _bar.Visibility = isInView ? Visibility.Visible : Visibility.Hidden;
        if (!isActive) Blocks.Visibility = Visibility.Hidden;
        if (DesktopWindow.Foreground() is { } front && !front.Equals(_front))
        {
            _front = front;
            if (isInView) BringToFront();
        }

        if (!isActive) return TimeSpan.Zero;

        if (_mustRestart)
        {
            _mustRestart = false;
            _live.Reset();
        }

        var watch = Stopwatch.StartNew();
        var frame = await Task.Run(() => ScreenCapture.TryTake(place, _buffer), cancellationToken);
        if (frame is null) return LockedWait;

        _buffer = frame;
        var hasWork = await Task.Run(() => _live.Glance(frame), cancellationToken);
        var cost = watch.Elapsed;
        ShowBlocks();

        // Not earlier, because the texts may have changed while the translations were hidden
        Blocks.Visibility = ShowsOriginal ? Visibility.Hidden : Visibility.Visible;
        await StartReadingAsync(frame, hasWork, cancellationToken);
        return cost;
    }

    // Translations have to move with their texts also during the reading, so it is not awaited
    private async Task StartReadingAsync(ImageFrame frame, bool hasWork, CancellationToken cancellationToken)
    {
        if (!_reading.IsCompleted) return;

        // Throws if it has failed
        await _reading;
        if (!hasWork) return;

        _buffer = _readFrame;
        _readFrame = frame;
        _reading = _process(_live, frame, cancellationToken);
    }

    private void ShowBlocks()
    {
        var (previous, isMoving) = (_shown, _live.IsMoving);
        _shown = _live.Visible;
        if (ReferenceEquals(previous, _shown) && (isMoving || !_mustArrange)) return;

        // Texts that move differently can come close to each other, which is checked when they stop
        _mustArrange = isMoving;
        if (isMoving && _overlay.TryMove(_shown, Scale)) return;

        var limit = new PixelRect(0, 0, _place.Width, _place.Height).Inflate(0, (int)(Margins * Scale));
        var elements = _overlay.Arrange(_shown, limit, Scale);
        foreach (var old in Blocks.Children.OfType<FrameworkElement>().Except(elements).ToList()) Blocks.Children.Remove(old);
        foreach (var added in elements.Where(element => element.Parent is null)) Blocks.Children.Add(added);
        BringToFront();

        var known = previous.Select(block => (block.Source.Text, block.Translation)).ToHashSet();
        Translated?.Invoke(_shown.Where(block => !known.Contains((block.Source.Text, block.Translation))));
    }

    // Some games put themselves on top again
    private void BringToFront()
    {
        MoveTo(_place);
        _bar.BringToFront();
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
