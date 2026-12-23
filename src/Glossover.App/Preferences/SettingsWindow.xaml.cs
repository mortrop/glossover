using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Preferences;

/// <summary>All settings except the languages, which are in the tray panel. Changes work at once.</summary>
public partial class SettingsWindow : Window
{
    private const double ShadowMargin = 24;
    private const int BlurFactor = 8;

    private readonly Func<Shortcut, bool> _isFree;
    private readonly AppProfiles _profiles;
    private Settings _settings;

    /// <param name="settings">Current settings.</param>
    /// <param name="isFree">Checks that no other program uses a shortcut.</param>
    /// <param name="profiles">Remembered programs.</param>
    public SettingsWindow(Settings settings, Func<Shortcut, bool> isFree, AppProfiles profiles)
    {
        InitializeComponent();
        _settings = settings;
        _isFree = isFree;
        _profiles = profiles;
        _profiles.Changed += ShowApps;
        Closed += (_, _) => _profiles.Changed -= ShowApps;
        ShowApps();

        SetUp(AreaBox, settings.AreaShortcut, shortcut => _settings with { AreaShortcut = shortcut });
        SetUp(LiveBox, settings.LiveShortcut, shortcut => _settings with { LiveShortcut = shortcut });
        SetUp(ReplyBox, settings.ReplyShortcut, shortcut => _settings with { ReplyShortcut = shortcut });

        AccurateSwitch.IsChecked = settings.IsAccurate;
        AccurateSwitch.Click += (_, _) => Change(_settings with { IsAccurate = AccurateSwitch.IsChecked == true });

        LanguageOption[] languages =
            [new("", Strings.SameAsWindows), LanguageOption.FromCode("en"), LanguageOption.FromCode("pl")];
        LanguageList.ItemsSource = languages;
        LanguageList.SelectedItem = languages.FirstOrDefault(
            language => language.Code == settings.InterfaceLanguage, languages[0]);
        LanguageList.SelectionChanged += (_, _) =>
        {
            var code = ((LanguageOption)LanguageList.SelectedItem).Code;
            Change(_settings with { InterfaceLanguage = code.Length == 0 ? null : code });
        };

        VersionText.Text = $"Glossover {typeof(SettingsWindow).Assembly.GetName().Version!.ToString(3)}";
        UpdateSwitch.IsChecked = settings.ChecksForUpdates;
        UpdateSwitch.Click += (_, _) => Change(_settings with { ChecksForUpdates = UpdateSwitch.IsChecked == true });
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
        AutostartSwitch.Click += (_, _) => Autostart.IsEnabled = AutostartSwitch.IsChecked == true;
    }

    /// <summary>Raised with the new settings after every change.</summary>
    public event Action<Settings>? Changed;

    /// <summary>True while the window waits for keys, so shortcuts must not work then.</summary>
    public event Action<bool>? RecordingChanged;

    /// <summary>Uses a blurred picture as the background of the window.</summary>
    /// <param name="behind">What is on the screen under the whole window.</param>
    public void SetBackdrop(ImageFrame behind)
    {
        Glass.BackdropArea = new Rect(-ShadowMargin, -ShadowMargin, ActualWidth, ActualHeight);
        Glass.Backdrop = Blur.Shrink(behind, BlurFactor, radius: 3).ToBitmap();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        UpdateLayout();
        var area = WindowPlacement.GetBounds(new WindowInteropHelper(this).Handle);
        if (!area.IsEmpty) SetBackdrop(ScreenCapture.Take(area));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled) Close();
    }

    private void ShowApps()
    {
        AppList.ItemsSource = _profiles.All;
        AppsGroup.Visibility = _profiles.All.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnRemoveAppClick(object sender, RoutedEventArgs e) =>
        _profiles.Remove(((AppProfile)((FrameworkElement)sender).DataContext).App);

    private void Change(Settings settings)
    {
        _settings = settings;
        Changed?.Invoke(settings);
    }

    private void SetUp(ShortcutBox box, Shortcut? current, Func<Shortcut?, Settings> change)
    {
        box.Shortcut = current;
        box.RecordingChanged += OnRecordingChanged;
        box.Entered += shortcut =>
        {
            var others = new[] { AreaBox, LiveBox, ReplyBox }.Where(other => other != box);
            if (!Accept(shortcut, others.Select(other => other.Shortcut))) return;
            box.Shortcut = shortcut;
            Change(change(shortcut));
        };
    }

    private void OnRecordingChanged(bool isRecording)
    {
        if (isRecording) ShowMessage(Strings.ShortcutHelp, isProblem: false);
        RecordingChanged?.Invoke(isRecording);
    }

    private bool Accept(Shortcut? shortcut, IEnumerable<Shortcut?> others)
    {
        var problem = shortcut?.Problem switch
        {
            null => null,
            ShortcutProblem.NeedsModifier => Strings.NeedsModifier,
            ShortcutProblem.TypesLetters => Strings.TypesLetters,
            ShortcutProblem.Reserved => Strings.Reserved,
            _ when others.Contains(shortcut) => Strings.UsedTwice,
            _ when !_isFree(shortcut) => Strings.Taken,
            _ => null,
        };

        ShowMessage(problem ?? Strings.ShortcutHelp, isProblem: problem is not null);
        return problem is null;
    }

    private void ShowMessage(string text, bool isProblem)
    {
        ShortcutMessage.Text = text;
        ShortcutMessage.Foreground = (Brush)FindResource(isProblem ? "Warning" : "SecondaryText");
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
