using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Reply;

public delegate Task<string> TranslateReply(
    string text, IProgress<double> download, CancellationToken cancellationToken);

/// <summary>
/// The user writes in their own language and gets a translation to paste into a game or
/// a chat. The text is translated while it is being written.
/// </summary>
public partial class ReplyWindow : Window
{
    private const double ShadowMargin = 24;
    private const double ScreenMargin = 96;
    private const int BlurFactor = 8;

    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(250);

    private readonly TranslateReply _translate;
    private readonly string _languages;
    private readonly PixelRect _screen;
    private CancellationTokenSource _work = new();

    /// <param name="languages">Shown under the translation, such as "PL → EN".</param>
    /// <param name="translate">Translates the text.</param>
    public ReplyWindow(string languages, TranslateReply translate)
    {
        InitializeComponent();
        _languages = Status.Text = languages;
        _translate = translate;
        _screen = ScreenCapture.CurrentWorkArea();
        Input.Focus();
    }

    private nint Handle => new WindowInteropHelper(this).Handle;

    /// <summary>Uses a blurred picture as the background of the window.</summary>
    /// <param name="behind">What is on the screen under the whole window.</param>
    public void SetBackdrop(ImageFrame behind)
    {
        Glass.BackdropArea = new Rect(-ShadowMargin, -ShadowMargin, ActualWidth, ActualHeight);
        Glass.Backdrop = Blur.Shrink(behind, BlurFactor, radius: 3).ToBitmap();
    }

    /// <summary>Stays above the live translation, which also lies on top of everything.</summary>
    public void BringToFront() => WindowPlacement.MoveTopmost(Handle, WindowPlacement.GetBounds(Handle));

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // The live translation must not read what the user is writing
        WindowPlacement.HideFromCapture(Handle);

        // In the middle, near the bottom of the monitor with the pointer
        WindowPlacement.MoveTopmost(Handle, new PixelRect(_screen.X, _screen.Y, 1, 1));
        UpdateLayout();
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int width = (int)Math.Ceiling(ActualWidth * scale), height = (int)Math.Ceiling(ActualHeight * scale);
        var area = new PixelRect(
            _screen.X + (_screen.Width - width) / 2,
            _screen.Bottom - height - (int)(ScreenMargin * scale), width, height);
        if (ScreenCapture.TryTake(area) is { } behind) SetBackdrop(behind);
        WindowPlacement.MoveTopmost(Handle, area);

        // Load the model while the user is writing
        _ = TranslateAsync(TimeSpan.Zero);
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        Activate();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _work.Cancel();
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
            var result = await _translate(Input.Text, download, token);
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
        if (await TranslateAsync(TimeSpan.Zero) is not { } result) return;
        try
        {
            Clipboard.SetText(result);
            Close();
        }
        catch (ExternalException)
        {
            // Another program is holding the clipboard
            Status.Text = Strings.CopyFailed;
        }
    }

    private async void OnTyped(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await TranslateAsync(TypingPause);
    }

    private async void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        await CopyAsync();
    }

    private async void OnCopyClick(object sender, RoutedEventArgs e) => await CopyAsync();

    private void OnDragStart(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
