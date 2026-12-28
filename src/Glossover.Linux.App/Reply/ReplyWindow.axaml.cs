using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Reply;

public delegate Task<string> TranslateReply(
    string text, IProgress<double> download, CancellationToken cancellationToken);

/// <summary>
/// The user writes in their own language and gets a translation to paste into a game or
/// a chat. The text is translated while it is being written.
/// </summary>
public sealed partial class ReplyWindow : FloatingWindow
{
    private const double ScreenMargin = 72;

    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(250);

    private readonly TranslateReply _translate;
    private readonly string _languages;
    private readonly IDesktop _desktop;
    private readonly PixelRect _monitor;
    private CancellationTokenSource _work = new();

    /// <param name="monitor">Where to open. In the middle, near the bottom.</param>
    /// <param name="languages">Shown under the translation, such as "PL → EN".</param>
    /// <param name="translate">Translates the text.</param>
    public ReplyWindow(IDesktop desktop, PixelRect monitor, string languages, TranslateReply translate)
    {
        InitializeComponent();
        _desktop = desktop;
        _monitor = monitor;
        _languages = Status.Text = languages;
        _translate = translate;
        MoveTo(monitor.X, monitor.Y);
        Input.TextChanged += async (_, _) => await TranslateAsync(TypingPause);
        Input.AddHandler(KeyDownEvent, OnInputKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>Gives the keyboard back to this window.</summary>
    public void Focus()
    {
        BringToFront();
        TakeKeyboard(_desktop);
        Input.Focus();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        var size = Place;
        MoveTo(
            _monitor.X + (_monitor.Width - size.Width) / 2,
            _monitor.Bottom - size.Height - (int)(ScreenMargin * Scale));
        Focus();

        // Load the model while the user is writing
        _ = TranslateAsync(TimeSpan.Zero);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _work.Cancel();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsActive) Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close();
    }

    // Returns the translation of the current text, or null when there is none
    private async Task<string?> TranslateAsync(TimeSpan delay)
    {
        _work.Cancel();
        _work = new CancellationTokenSource();
        var token = _work.Token;
        try
        {
            await Task.Delay(delay, token);
            var download = new Progress<double>(part =>
            {
                if (!token.IsCancellationRequested) Status.Text = $"{Strings.Downloading} {part:P0}";
            });
            var result = await _translate(Input.Text ?? "", download, token);
            token.ThrowIfCancellationRequested();
            Result.Text = result;
            CopyButton.IsEnabled = result.Length > 0;
            Status.Text = _languages;
            return result.Length > 0 ? result : null;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            if (!token.IsCancellationRequested)
            {
                Status.Text = e switch
                {
                    HttpRequestException => Strings.Offline,
                    NotSupportedException => Strings.NotSupported,
                    _ => Strings.Failed,
                };
            }
        }

        return null;
    }

    private async Task CopyAsync()
    {
        // The last letters may not be translated yet
        if (await TranslateAsync(TimeSpan.Zero) is not { } result || Clipboard is null) return;
        try
        {
            await Clipboard.SetTextAsync(result);
            Close();
        }
        catch (Exception)
        {
            Status.Text = Strings.CopyFailed;
        }
    }

    private async void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        await CopyAsync();
    }

    private async void OnCopyClick(object? sender, RoutedEventArgs e) => await CopyAsync();

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
