using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Glossover.Core.Imaging;
using Glossover.Core.Live;
using Glossover.Core.Overlay;
using Glossover.Core.Screen;
using Glossover.Linux.App.Controls;
using Glossover.Linux.X11;
using Glossover.Services;

namespace Glossover.Linux.App.Live;

public delegate Task ProcessFrame(LiveTranslator live, ImageFrame frame, CancellationToken cancellationToken);

/// <summary>
/// Lies over a window or a part of it and keeps its translation up to date. The mouse goes
/// through it. Pictures are taken of the window below, so they do not contain it.
/// </summary>
public sealed partial class LiveWindow : OverlayWindow, ILiveView
{
    // Room for translations longer than a small place, in units of the interface
    private const double Margins = 56;
    private const double CalmOutline = 0.6;

    private static readonly TimeSpan CalmWait = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan BusyWait = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan MovingWait = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan NoPictureWait = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan OutlineTime = TimeSpan.FromSeconds(3);

    private readonly IAppWindow _window;
    private readonly Target _target;
    private readonly IDesktop _desktop;
    private readonly ProcessFrame _process;
    private readonly LiveTranslator _live = new(TimeProvider.System);
    private readonly CancellationTokenSource _stop = new();
    private readonly LiveBar _bar = new();

    private readonly LiveOverlay _overlay = new();
    private bool _mustArrange;
    private PixelRect _place;
    private bool _mustRestart;
    private bool _showsOriginal;
    private IAppWindow? _front;

    // One picture is being read while the next ones are taken
    private Task _reading = Task.CompletedTask;
    private ImageFrame? _readFrame;
    private ImageFrame? _buffer;

    /// <param name="target">A part of a window.</param>
    /// <param name="desktop">Takes the pictures.</param>
    /// <param name="process">Reads and translates a picture.</param>
    public LiveWindow(Target target, IDesktop desktop, ProcessFrame process)
    {
        InitializeComponent();
        _target = target;
        _window = target.Window ?? throw new ArgumentException("Only windows can be followed.", nameof(target));
        _desktop = desktop;
        _process = process;
        MoveTo(target.CurrentArea);
        _bar.StopRequested += Close;
        _bar.OriginalRequested += () => OriginalRequested?.Invoke();
        _bar.WindowRequested += () => WindowRequested?.Invoke();
        _bar.AddRequested += () => AddRequested?.Invoke();
        _bar.RememberChanged += isRemembered => RememberChanged?.Invoke(isRemembered);
    }

    public event Action? OriginalRequested;

    public event Action? AddRequested;

    public event Action? WindowRequested;

    public event Action<bool>? RememberChanged;

    public event Action<IEnumerable<TranslatedBlock>>? Translated;

    public event Action? ShownChanged;

    public IReadOnlyList<TranslatedBlock> Shown { get; private set; } = [];

    public Target Target => _target;

    public bool IsWhole => _target.Part == RelativeRect.Whole;

    public TextLook Look
    {
        get => _overlay.Look;
        set
        {
            _mustArrange |= value != _overlay.Look;
            _overlay.Look = value;
        }
    }

    public bool IsPaused
    {
        get;
        set
        {
            field = value;
            if (value) ShowParts(false);
        }
    }

    public bool ShowsOriginal
    {
        get => _showsOriginal;
        set
        {
            _showsOriginal = value;
            _bar.ShowOriginal(value);

            // The next step decides whether to show them again
            if (value) Blocks.IsVisible = false;
        }
    }

    public bool IsInWindow
    {
        get;
        set
        {
            field = value;
            _bar.ShowInWindow(value);
            _mustArrange = true;
            if (value) Blocks.IsVisible = false;
        }
    }

    public void Restart() => _mustRestart = true;

    public void ShowShortcuts(string? stop, string? original) => _bar.ShowShortcuts(stop, original);

    public void ShowApp(string name, bool isRemembered) => _bar.ShowApp(name, isRemembered);

    public void ShowAdd(bool canAdd) => _bar.ShowAdd(canAdd);

    public void ShowOnlyStop() => _bar.ShowOnlyStop();

    private void CutOutBlocks() => XWindow.CutOut(Handle, Blocks.IsVisible
        ? Blocks.Children.Select(block => block.Bounds.Translate(Blocks.Bounds.Position) * Scale)
            .Select(place => new PixelRect((int)place.X, (int)place.Y, (int)Math.Ceiling(place.Width), (int)Math.Ceiling(place.Height)))
        : []);

    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (Handle != 0) XWindow.MakeClickThrough(Handle);
        if (Handle != 0 && !XWindow.CanBeTransparent) Blocks.LayoutUpdated += (_, _) => CutOutBlocks();
        _bar.Show();
        _bar.PlaceAt(_place);

        // Nothing else shows where a chosen place is. A window has its own edges.
        DispatcherTimer.RunOnce(
            () => Outline.Opacity = IsWhole ? 0 : CalmOutline, OutlineTime);

        try
        {
            using var capture = await Task.Run(() => _desktop.Capture(_window));
            if (capture is null)
            {
                await FailAsync();
                return;
            }

            await FollowAsync(capture, _stop.Token);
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

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _stop.Cancel();
        _bar.Close();
    }

    // Runs until the followed window is closed
    private async Task FollowAsync(IWindowCapture capture, CancellationToken cancellationToken)
    {
        while (_window.IsOpen)
        {
            // Large areas take longer to capture, so they are checked less often
            var cost = await StepAsync(capture, cancellationToken);
            var (wait, shortest) = _live.IsMoving ? (cost, MovingWait)
                : !_reading.IsCompleted ? (cost * 2, BusyWait)
                : (cost * 4, CalmWait);
            await Task.Delay(wait > shortest ? wait : shortest, cancellationToken);
        }
    }

    // Returns the time it took to take and check a picture, without reading it. The next one waits accordingly.
    private async Task<TimeSpan> StepAsync(IWindowCapture capture, CancellationToken cancellationToken)
    {
        var place = _target.CurrentArea;
        var hasMoved = place != _place;
        if (hasMoved && !place.IsEmpty)
        {
            MoveTo(place);
            _bar.PlaceAt(place);
        }

        var isInView = !IsPaused && !place.IsEmpty && _window.IsInView(place);
        var isActive = isInView && !hasMoved && !ShowsOriginal;
        ShowParts(isInView);
        if (!isActive) Blocks.IsVisible = false;
        if (_desktop.Foreground is { } front && !front.Equals(_front))
        {
            _front = front;
            if (isInView) RaiseAll();
        }

        if (!isActive) return TimeSpan.Zero;

        if (_mustRestart)
        {
            _mustRestart = false;
            _live.Reset();
        }

        var watch = Stopwatch.StartNew();
        var frame = await Task.Run(() => capture.Take(place, _buffer), cancellationToken);
        if (frame is null) return NoPictureWait;

        _buffer = frame;
        var hasWork = await Task.Run(() => _live.Glance(frame), cancellationToken);
        var cost = watch.Elapsed;
        ShowBlocks();

        // Not earlier, because the texts may have changed while the translations were hidden
        Blocks.IsVisible = !ShowsOriginal && !IsInWindow;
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
        var (previous, isMoving) = (Shown, _live.IsMoving);
        Shown = _live.Visible;
        var isSame = ReferenceEquals(previous, Shown);
        if (!isSame) ShownChanged?.Invoke();
        if (IsInWindow)
        {
            if (!isSame) ReportNew(previous);
            return;
        }

        if (isSame && (isMoving || !_mustArrange)) return;

        // Texts that move differently can come close to each other, which is checked when they stop
        _mustArrange = isMoving;
        if (isMoving && _overlay.TryMove(Shown, Scale)) return;

        var limit = new PixelRect(0, 0, _place.Width, _place.Height).Inflate(0, (int)(Margins * Scale));
        var elements = _overlay.Arrange(Shown, limit, Scale);
        foreach (var old in Blocks.Children.Except(elements).ToList()) Blocks.Children.Remove(old);
        Blocks.Children.AddRange(elements.Where(element => element.Parent is null));

        ReportNew(previous);
    }

    private void ReportNew(IReadOnlyList<TranslatedBlock> previous)
    {
        var known = previous.Select(block => (block.Source.Text, block.Translation)).ToHashSet();
        Translated?.Invoke(Shown.Where(block => !known.Contains((block.Source.Text, block.Translation))));
    }

    private void ShowParts(bool isInView)
    {
        Outline.IsVisible = isInView;
        if (!isInView) Blocks.IsVisible = false;
        if (isInView == _bar.IsVisible) return;
        if (isInView) _bar.Show();
        else _bar.Hide();
    }

    private void RaiseAll()
    {
        BringToFront();
        _bar.BringToFront();
    }

    private new void MoveTo(PixelRect place)
    {
        _place = place;
        var margin = (int)(Margins * Scale);
        base.MoveTo(place.Inflate(2 * margin, margin));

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
