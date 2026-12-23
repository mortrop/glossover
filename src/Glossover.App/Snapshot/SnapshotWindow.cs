using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Core.Translation;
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

    public SnapshotWindow(
        PixelRect monitor,
        ImageFrame picture,
        string languages,
        IReadOnlyList<DesktopWindow> windows,
        bool isForLive,
        TranslatePicture translate)
    {
        _monitor = monitor;
        _picture = picture;
        _languages = languages;
        _isForLive = isForLive;
        _translate = translate;
        _windows = [.. windows
            .Select(window => new Target(
                window.Bounds.Offset(-monitor.X, -monitor.Y).Intersect(picture.Bounds), window))
            .Where(target => !target.Area.IsEmpty)];

        Title = "Glossover";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Black;
    }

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
        var view = new SnapshotView(_picture, scale, _languages, _windows, _isForLive, _translate)
        {
            Focusable = true,
            FocusVisualStyle = null,
        };
        view.CloseRequested += Close;
        view.Corrected += term => Corrected?.Invoke(term);
        view.LiveRequested += target =>
        {
            Close();
            LiveRequested?.Invoke(target with { Area = target.Area.Offset(_monitor.X, _monitor.Y) });
        };
        Closed += (_, _) => view.CancelWork();
        Content = view;
        Loaded += (_, _) =>
        {
            WindowPlacement.MoveTopmost(Handle, _monitor);
            Activate();
            view.Focus();
        };
    }
}
