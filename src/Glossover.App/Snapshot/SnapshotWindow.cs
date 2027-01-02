using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Core.Imaging;
using Glossover.Core.Translation;
using Glossover.Services;
using Glossover.Windows;

namespace Glossover.App.Snapshot;

/// <summary>Covers one monitor with a <see cref="SnapshotView"/>.</summary>
public sealed class SnapshotWindow : Window
{
    private readonly PixelRect _monitor;
    private readonly ImageFrame _picture;
    private readonly string _languages;
    private readonly IReadOnlyList<Target> _windows;
    private readonly bool _isForLive;
    private readonly TranslatePicture _translate;
    private readonly ExplainPart _explain;
    private readonly Target? _place;

    /// <param name="monitor">The monitor to cover.</param>
    /// <param name="picture">What is on it.</param>
    /// <param name="languages">Shown on the toolbar.</param>
    /// <param name="windows">Windows to choose with one click.</param>
    /// <param name="isForLive">Only choose what to translate live.</param>
    /// <param name="translate">Translates the marked area.</param>
    /// <param name="explain">Explains a word of a translated text.</param>
    /// <param name="place">Translated at once, without waiting for the user. In screen coordinates.</param>
    public SnapshotWindow(
        PixelRect monitor,
        ImageFrame picture,
        string languages,
        IReadOnlyList<DesktopWindow> windows,
        bool isForLive,
        TranslatePicture translate,
        ExplainPart explain,
        Target? place = null)
    {
        _monitor = monitor;
        _picture = picture;
        _languages = languages;
        _isForLive = isForLive;
        _translate = translate;
        _explain = explain;
        _place = place;
        _windows = [.. windows
            .Select(window => ToPicture(new Target(window.Bounds, window)))
            .Where(target => !target.Area.IsEmpty)];

        Title = "Glossover";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Black;
    }

    /// <summary>How the translations look.</summary>
    public TextLook Look { get; init; } = TextLook.Original;

    /// <summary>A place was marked to be translated here. In screen coordinates.</summary>
    public event Action<Target>? Chosen;

    /// <summary>The user chose what to translate live. In screen coordinates.</summary>
    public event Action<Target>? LiveRequested;

    /// <summary>The user has written a better translation of one text.</summary>
    public event Action<Term>? Corrected;

    private nint Handle => new WindowInteropHelper(this).Handle;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Moving to another monitor can change the scale, so the view is made afterwards
        WindowPlacement.MoveTopmost(Handle, _monitor);
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var view = new SnapshotView(_picture, scale, _languages, _windows, _isForLive, _translate, _explain)
        {
            Focusable = true,
            FocusVisualStyle = null,
            Look = Look,
        };
        view.CloseRequested += Close;
        view.Corrected += term => Corrected?.Invoke(term);
        view.LiveRequested += target =>
        {
            Close();
            LiveRequested?.Invoke(ToScreen(target));
        };
        view.PinRequested += (picture, area) =>
        {
            Close();
            new PinnedWindow(picture, area.Offset(_monitor.X, _monitor.Y)).Show();
        };
        view.Chosen += target => Chosen?.Invoke(ToScreen(target));
        Closed += (_, _) => view.CancelWork();
        Content = view;

        // The event Loaded can come even before this method, when the window gets its size
        Dispatcher.BeginInvoke(() => Start(view));
    }

    private async void Start(SnapshotView view)
    {
        WindowPlacement.MoveTopmost(Handle, _monitor);
        Activate();
        view.Focus();
        if (_place is not null) await view.SelectAsync(ToPicture(_place));
    }

    private Target ToPicture(Target target) =>
        target with { Area = target.CurrentArea.Offset(-_monitor.X, -_monitor.Y).Intersect(_picture.Bounds) };

    private Target ToScreen(Target target) => target with { Area = target.Area.Offset(_monitor.X, _monitor.Y) };
}
