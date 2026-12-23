using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Snapshot;

/// <summary>Covers one monitor with a <see cref="SnapshotView"/>.</summary>
public sealed class SnapshotWindow : Window
{
    private readonly PixelRect _monitor;
    private readonly ImageFrame _picture;
    private readonly string _languages;
    private readonly TranslatePicture _translate;

    public SnapshotWindow(PixelRect monitor, ImageFrame picture, string languages, TranslatePicture translate)
    {
        _monitor = monitor;
        _picture = picture;
        _languages = languages;
        _translate = translate;

        Title = "Glossover";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Black;
    }

    private nint Handle => new WindowInteropHelper(this).Handle;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Moving to another monitor can change the scale, so the view is made afterwards
        WindowPlacement.MoveTopmost(Handle, _monitor);
        var view = new SnapshotView(_picture, VisualTreeHelper.GetDpi(this).DpiScaleX, _languages, _translate)
        {
            Focusable = true,
            FocusVisualStyle = null,
        };
        view.CloseRequested += Close;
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
