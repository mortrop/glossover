using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Services;
using Glossover.Windows;

namespace Glossover.App.Preferences;

/// <summary>All settings except the languages, which are in the tray panel. Changes work at once.</summary>
public partial class SettingsWindow : GlassWindow
{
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
        SetUp(AgainBox, settings.AgainShortcut, shortcut => _settings with { AgainShortcut = shortcut });
        SetUp(LiveBox, settings.LiveShortcut, shortcut => _settings with { LiveShortcut = shortcut });
        SetUp(OriginalBox, settings.OriginalShortcut, shortcut => _settings with { OriginalShortcut = shortcut });
        SetUp(ReplyBox, settings.ReplyShortcut, shortcut => _settings with { ReplyShortcut = shortcut });
        SetUp(GamepadList, settings.GamepadAction, action => _settings with { GamepadAction = action },
            (Strings.GamepadOff, GamepadAction.Off), (Strings.GamepadAgain, GamepadAction.Again),
            (Strings.TranslateLive, GamepadAction.Live));

        AccurateSwitch.IsChecked = settings.IsAccurate;
        AccurateSwitch.Click += (_, _) => Change(_settings with { IsAccurate = AccurateSwitch.IsChecked == true });

        SetUp(SizeList, settings.TextSize, size => _settings with { TextSize = size },
            (Strings.LikeOriginal, 1), (Strings.Larger, 1.25), (Strings.Largest, 1.5));
        SetUp(ColorList, settings.Colors, colors => _settings with { Colors = colors },
            (Strings.LikeOriginal, LookColors.Original),
            (Strings.LightOnDark, LookColors.LightOnDark),
            (Strings.DarkOnLight, LookColors.DarkOnLight));

        LanguageOption[] languages =
            [new("", Strings.SameAsWindows), .. LanguageOption.Interface];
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

    public event Action? TutorialRequested;

    private void ShowApps()
    {
        AppList.ItemsSource = _profiles.All;
        AppsGroup.Visibility = _profiles.All.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnRemoveAppClick(object sender, RoutedEventArgs e) =>
        _profiles.Remove(((AppProfile)((FrameworkElement)sender).DataContext).App);

    private void OnTutorialClick(object sender, RoutedEventArgs e)
    {
        Close();
        TutorialRequested?.Invoke();
    }

    private void OnGuideClick(object sender, RoutedEventArgs e) => OpenInBrowser(Strings.HelpAddress);

    private void OnReportClick(object sender, RoutedEventArgs e) =>
        OpenInBrowser(ProblemReport.Address(_settings, ProblemReport.Describe(
            ProblemReport.WindowsName(Environment.OSVersion.Version.Build),
            System.Windows.Forms.Screen.AllScreens.Select(screen => (screen.Bounds.Width, screen.Bounds.Height)),
            VisualTreeHelper.GetDpi(this).DpiScaleX)));

    private static void OpenInBrowser(string address) =>
        Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();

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
            var others = new[] { AreaBox, AgainBox, LiveBox, OriginalBox, ReplyBox }.Where(other => other != box);
            if (!Accept(shortcut, others.Select(other => other.Shortcut))) return;
            box.Shortcut = shortcut;
            Change(change(shortcut));
        };
    }

    private void SetUp<T>(ComboBox list, T current, Func<T, Settings> change, params (string Name, T Value)[] choices)
        where T : struct
    {
        list.ItemsSource = choices.Select(choice => KeyValuePair.Create(choice.Name, choice.Value)).ToList();
        list.SelectedValue = current;
        list.SelectionChanged += (_, _) => Change(change((T)list.SelectedValue));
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
}
