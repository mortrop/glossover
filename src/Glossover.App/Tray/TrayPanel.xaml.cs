using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;
using Glossover.Windows;

namespace Glossover.App.Tray;

/// <summary>The small panel that opens from the tray icon. It holds all settings.</summary>
public partial class TrayPanel : Window
{
    private const double ShadowMargin = 24;
    private const double ScreenMargin = 12;
    private const int BlurFactor = 8;

    private bool _isReady;

    public TrayPanel(Settings settings, string status, bool isLive)
    {
        InitializeComponent();
        Status.Text = status;
        AreaKeys.Text = settings.AreaShortcut?.ToString();
        LiveKeys.Text = settings.LiveShortcut?.ToString();
        ReplyKeys.Text = settings.ReplyShortcut?.ToString();
        LiveText.Text = isLive ? Strings.StopLive : Strings.TranslateLive;
        if (isLive)
        {
            LiveButton.Style = (Style)FindResource("PrimaryButton");
            AreaButton.Style = (Style)FindResource("FlatButton");
        }
        var detect = new LanguageOption(TranslationService.Detect, Strings.DetectLanguage);
        FromList.ItemsSource = Languages(TranslationCatalog.Default.SourceLanguages.Where(PaddleModels.CanRead)).Prepend(detect);
        ToList.ItemsSource = Languages(TranslationCatalog.Default.TargetLanguages);
        FromList.SelectedItem = settings.From == detect.Code ? detect : LanguageOption.FromCode(settings.From);
        ToList.SelectedItem = LanguageOption.FromCode(settings.To);
        FromList.SelectionChanged += (_, _) => OnLanguagesChanged();
        ToList.SelectionChanged += (_, _) => OnLanguagesChanged();
        _isReady = true;
    }

    public event Action<string, string>? LanguagesChanged;

    public event Action? TranslateRequested;

    public event Action? LiveRequested;

    public event Action? ReplyRequested;

    public event Action? GlossaryRequested;

    public event Action? HistoryRequested;

    public event Action? OnlineRequested;

    public event Action? SettingsRequested;

    public event Action? UpdateRequested;

    public event Action? QuitRequested;

    public void ShowStatus(string status) => Status.Text = status;

    /// <summary>Offers a new version that is ready to install.</summary>
    public void OfferUpdate(string version)
    {
        UpdateButton.Content = Strings.InstallUpdate(version);
        UpdateButton.Visibility = Visibility.Visible;
    }

    /// <summary>Uses a blurred picture as the background of the panel.</summary>
    /// <param name="behind">What is on the screen under the whole window.</param>
    public void SetBackdrop(ImageFrame behind)
    {
        Glass.BackdropArea = new Rect(-ShadowMargin, -ShadowMargin, ActualWidth, ActualHeight);
        Glass.Backdrop = Blur.Shrink(behind, BlurFactor, radius: 3).ToBitmap();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        Activate();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Bottom right corner of the monitor with the pointer, next to the clock
        var screen = ScreenCapture.CurrentWorkArea();
        var handle = new WindowInteropHelper(this).Handle;
        WindowPlacement.MoveTopmost(handle, new PixelRect(screen.X, screen.Y, 1, 1));
        UpdateLayout();

        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int width = (int)Math.Ceiling(ActualWidth * scale), height = (int)Math.Ceiling(ActualHeight * scale);
        var inset = (int)((ScreenMargin - ShadowMargin) * scale);
        var area = new PixelRect(screen.Right - width - inset, screen.Bottom - height - inset, width, height);
        SetBackdrop(ScreenCapture.Take(area));
        WindowPlacement.MoveTopmost(handle, area);
    }

    // Closing also deactivates the window, which must not close it again
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        _isReady = false;
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (_isReady) Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close();
    }

    private static List<LanguageOption> Languages(IEnumerable<string> codes) =>
        [.. codes.Select(LanguageOption.FromCode).OrderBy(language => language.Name, StringComparer.CurrentCulture)];

    private void OnLanguagesChanged()
    {
        if (FromList.SelectedItem is LanguageOption from && ToList.SelectedItem is LanguageOption to)
            LanguagesChanged?.Invoke(from.Code, to.Code);
    }

    private void OnTranslateClick(object sender, RoutedEventArgs e)
    {
        Close();
        TranslateRequested?.Invoke();
    }

    private void OnLiveClick(object sender, RoutedEventArgs e)
    {
        Close();
        LiveRequested?.Invoke();
    }

    private void OnReplyClick(object sender, RoutedEventArgs e)
    {
        Close();
        ReplyRequested?.Invoke();
    }

    private void OnGlossaryClick(object sender, RoutedEventArgs e)
    {
        Close();
        GlossaryRequested?.Invoke();
    }

    private void OnHistoryClick(object sender, RoutedEventArgs e)
    {
        Close();
        HistoryRequested?.Invoke();
    }

    private void OnOnlineClick(object sender, RoutedEventArgs e)
    {
        Close();
        OnlineRequested?.Invoke();
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        Close();
        SettingsRequested?.Invoke();
    }

    private void OnUpdateClick(object sender, RoutedEventArgs e) => UpdateRequested?.Invoke();

    private void OnQuitClick(object sender, RoutedEventArgs e) => QuitRequested?.Invoke();
}
