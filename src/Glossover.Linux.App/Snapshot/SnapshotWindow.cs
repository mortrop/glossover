using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Glossover.Core.Imaging;
using Glossover.Core.Screen;
using Glossover.Core.Translation;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Snapshot;

/// <summary>Covers one monitor with a <see cref="SnapshotView"/>.</summary>
public sealed class SnapshotWindow : OverlayWindow
{
    private readonly IDesktop _desktop;
    private readonly PixelRect _monitor;
    private readonly ImageFrame _picture;
    private readonly SnapshotView _view;

    /// <param name="desktop">The screen.</param>
    /// <param name="monitor">The monitor to cover.</param>
    /// <param name="picture">What is on it.</param>
    /// <param name="languages">Shown on the toolbar.</param>
    /// <param name="windows">Windows to choose with one click.</param>
    /// <param name="isForLive">Only choose what to translate live.</param>
    /// <param name="look">How the translations look.</param>
    /// <param name="translate">Translates the marked area.</param>
    /// <param name="explain">Explains a word of a translated text.</param>
    public SnapshotWindow(
        IDesktop desktop,
        PixelRect monitor,
        ImageFrame picture,
        string languages,
        IReadOnlyList<IAppWindow> windows,
        bool isForLive,
        TextLook look,
        TranslatePicture translate,
        ExplainPart explain)
    {
        _desktop = desktop;
        _monitor = monitor;
        _picture = picture;
        Background = Brushes.Black;
        MoveTo(monitor);

        var targets = windows
            .Select(window => ToPicture(new Target(window.Bounds, window)))
            .Where(target => !target.Area.IsEmpty);
        Content = _view = new SnapshotView(picture, Scale, languages, [.. targets], isForLive, translate, explain) { Look = look };
        _view.CloseRequested += Close;
        _view.Corrected += term => Corrected?.Invoke(term);
        _view.LiveRequested += target =>
        {
            Close();
            LiveRequested?.Invoke(ToScreen(target));
        };
        _view.PinRequested += (pinned, area) =>
        {
            Close();
            PinRequested?.Invoke(pinned, area.Offset(_monitor.X, _monitor.Y));
        };
        _view.Chosen += target => Chosen?.Invoke(ToScreen(target));
    }

    /// <summary>A place was marked to be translated here. In screen coordinates.</summary>
    public event Action<Target>? Chosen;

    /// <summary>The user chose what to translate live. In screen coordinates.</summary>
    public event Action<Target>? LiveRequested;

    /// <summary>The user wants to leave a translation on the screen. In screen coordinates.</summary>
    public event Action<Bitmap, PixelRect>? PinRequested;

    /// <summary>The user has written a better translation of one text.</summary>
    public event Action<Term>? Corrected;

    /// <summary>Translates a place at once, without waiting for the user. In screen coordinates.</summary>
    public Task SelectAsync(Target place) => _view.SelectAsync(ToPicture(place));

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        TakeKeyboard(_desktop);
        _view.Focus();
    }

    // With many monitors the keys belong to the one that the user points at
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        if (!IsActive) TakeKeyboard(_desktop);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _view.CancelWork();
    }

    private Target ToPicture(Target target) =>
        target with { Area = target.CurrentArea.Offset(-_monitor.X, -_monitor.Y).Intersect(_picture.Bounds) };

    private Target ToScreen(Target target) => target with { Area = target.Area.Offset(_monitor.X, _monitor.Y) };
}
