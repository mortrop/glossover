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

    private static readonly TimeSpan CalmWait = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan BusyWait = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan MovingWait = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan OutlineTime = TimeSpan.FromSeconds(3);

    private readonly Target _target;
    private readonly ProcessFrame _process;
    private readonly LiveTranslator _live = new(TimeProvider.System);
    private readonly CancellationTokenSource _stop = new();
    private readonly LiveBar _bar = new();

    private IReadOnlyList<TranslatedBlock> _shown = [];
    private List<FrameworkElement> _elements = [];
    private bool _mustArrange;
    private PixelRect _place;
    private bool _mustRestart;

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
            var cost = await StepAsync(cancellationToken);
            var (wait, shortest) = _live.IsMoving ? (cost, MovingWait)
                : !_reading.IsCompleted ? (cost * 2, BusyWait)
                : (cost * 4, CalmWait);
            await Task.Delay(wait > shortest ? wait : shortest, cancellationToken);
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
        if (isMoving && TryMove(previous, _shown)) return;

        _mustArrange = isMoving;
        var limit = new PixelRect(0, 0, _place.Width, _place.Height).Inflate(0, (int)(Margins * Scale));
        _elements = TranslationOverlay.Draw(_shown, limit, Scale, usesPlates: true);
        Blocks.Children.Clear();
        _elements.ForEach(element => Blocks.Children.Add(element));

        // Some games put themselves on top again
        MoveTo(_place);
        _bar.BringToFront();

        var known = previous.Select(block => (block.Source.Text, block.Translation)).ToHashSet();
        Translated?.Invoke(_shown.Where(block => !known.Contains((block.Source.Text, block.Translation))));
    }

    // Arranging everything again would be slow, and translations would change their size on the way
    private bool TryMove(IReadOnlyList<TranslatedBlock> before, IReadOnlyList<TranslatedBlock> after)
    {
        static bool IsSame((TranslatedBlock Before, TranslatedBlock After) pair) =>
            pair.Before.Translation == pair.After.Translation
            && pair.Before.IsPlain == pair.After.IsPlain
            && pair.Before.Colors == pair.After.Colors
            && pair.Before.Source.Bounds with { X = 0, Y = 0 } == pair.After.Source.Bounds with { X = 0, Y = 0 };

        if (before.Count != after.Count || !before.Zip(after).All(IsSame)) return false;

        for (var i = 0; i < after.Count; i++)
        {
            PixelRect from = before[i].Source.Bounds, to = after[i].Source.Bounds;
            if (from != to) TranslationOverlay.Move(_elements[i], (to.X - from.X) / Scale, (to.Y - from.Y) / Scale);
        }

        _mustArrange = true;
        return true;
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
