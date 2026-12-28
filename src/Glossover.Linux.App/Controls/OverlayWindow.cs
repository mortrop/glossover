using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Glossover.Linux.X11;

namespace Glossover.Linux.App.Controls;

/// <summary>
/// A window that lies over everything, also over a game on the full screen. The desktop does not
/// know about it, so the app decides where it is and whether it gets the keyboard.
/// </summary>
public abstract class OverlayWindow : Window
{
    // For every overlay with the keyboard: the window of another program that had it before
    private static readonly Dictionary<nint, nint> KeyboardOwners = [];

    private IDisposable? _borrowed;

    // A closed window does not know its number any more
    private nint _keyboardUser;

    protected OverlayWindow()
    {
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        CanResize = false;
        ShowInTaskbar = false;
        ShowActivated = false;
        Title = "Glossover";
        if (Handle != 0) XWindow.MakeOverlay(Handle);
    }

    /// <summary>Zero in tests, where windows are not real.</summary>
    protected nint Handle => TryGetPlatformHandle() is { HandleDescriptor: "XID" } window ? window.Handle : 0;

    /// <summary>Physical pixels per unit of the interface.</summary>
    protected double Scale => RenderScaling;

    /// <summary>Its place on the screen in physical pixels.</summary>
    protected PixelRect Place => new(
        Position.X, Position.Y, (int)Math.Ceiling(ClientSize.Width * Scale), (int)Math.Ceiling(ClientSize.Height * Scale));

    public void BringToFront()
    {
        if (Handle != 0) XWindow.BringToFront(Handle);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (Handle != 0) XWindow.RepeatPosition(Handle, Position.X, Position.Y);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _borrowed?.Dispose();
        if (KeyboardOwners.Remove(_keyboardUser, out var owner)) XWindow.Focus(owner);
    }

    /// <summary>Gives the keyboard to this window until it is closed.</summary>
    protected void TakeKeyboard(IDesktop desktop)
    {
        if (Handle == 0) return;
        _keyboardUser = Handle;
        var previous = XWindow.Focus(_keyboardUser);
        var owner = KeyboardOwners.GetValueOrDefault(previous, previous);
        if (KeyboardOwners.TryAdd(_keyboardUser, owner) && !XWindow.IsWindow(owner)) _borrowed = desktop.BorrowKeyboard();
    }

    protected void MoveTo(int x, int y) => Position = new PixelPoint(x, y);

    protected void MoveTo(PixelRect area)
    {
        MoveTo(area.X, area.Y);
        Width = area.Width / Scale;
        Height = area.Height / Scale;
    }
}
