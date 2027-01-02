using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Glossover.Linux.App.Controls;
using Glossover.Linux.Shortcuts;
using Glossover.Services;

namespace Glossover.Linux.App.Preferences;

/// <summary>All settings except the languages, which are in the tray panel. Changes work at once.</summary>
public sealed partial class SettingsWindow : GlassWindow
{
    private readonly IDesktopShortcuts? _shortcuts;
    private readonly AppProfiles _profiles;
    private Settings _settings;

    /// <param name="settings">Current settings.</param>
    /// <param name="shortcuts">Shortcuts of the desktop, or null when it has none for programs.</param>
    /// <param name="usesShortcuts">Whether the user has added the ones of this app.</param>
    /// <param name="profiles">Remembered programs.</param>
    public SettingsWindow(Settings settings, IDesktopShortcuts? shortcuts, bool usesShortcuts, AppProfiles profiles)
    {
        InitializeComponent();
        _settings = settings;
        _shortcuts = shortcuts;
        _profiles = profiles;
        _profiles.Changed += ShowApps;
        Closed += (_, _) => _profiles.Changed -= ShowApps;
        ShowApps();

        ShortcutsRow.IsVisible = shortcuts?.IsOptional != false;
        ShortcutsSwitch.IsEnabled = shortcuts is not null;
        ShortcutsSwitch.IsChecked = usesShortcuts;
        ShortcutsSwitch.IsCheckedChanged += (_, _) => ShortcutsSwitched?.Invoke(ShortcutsSwitch.IsChecked == true);
        SetUp(AreaBox, settings.AreaShortcut, shortcut => _settings with { AreaShortcut = shortcut });
        SetUp(AgainBox, settings.AgainShortcut, shortcut => _settings with { AgainShortcut = shortcut });
        SetUp(LiveBox, settings.LiveShortcut, shortcut => _settings with { LiveShortcut = shortcut });
        SetUp(OriginalBox, settings.OriginalShortcut, shortcut => _settings with { OriginalShortcut = shortcut });
        SetUp(ReplyBox, settings.ReplyShortcut, shortcut => _settings with { ReplyShortcut = shortcut });
        SetUp(GamepadList, settings.GamepadAction, action => _settings with { GamepadAction = action },
            (Strings.GamepadOff, GamepadAction.Off), (Strings.GamepadAgain, GamepadAction.Again),
            (Strings.TranslateLive, GamepadAction.Live));

        AccurateSwitch.IsChecked = settings.IsAccurate;
        AccurateSwitch.IsCheckedChanged += (_, _) => Change(_settings with { IsAccurate = AccurateSwitch.IsChecked == true });

        SetUp(SizeList, settings.TextSize, size => _settings with { TextSize = size },
            (Strings.LikeOriginal, 1), (Strings.Larger, 1.25), (Strings.Largest, 1.5));
        SetUp(ColorList, settings.Colors, colors => _settings with { Colors = colors },
            (Strings.LikeOriginal, LookColors.Original),
            (Strings.LightOnDark, LookColors.LightOnDark),
            (Strings.DarkOnLight, LookColors.DarkOnLight));

        LanguageOption[] languages = [new("", Strings.SameAsSystem), .. LanguageOption.Interface];
        LanguageList.ItemsSource = languages;
        LanguageList.SelectedItem = languages.FirstOrDefault(
            language => language.Code == settings.InterfaceLanguage, languages[0]);
        LanguageList.SelectionChanged += (_, _) =>
        {
            var code = ((LanguageOption)LanguageList.SelectedItem!).Code;
            Change(_settings with { InterfaceLanguage = code.Length == 0 ? null : code });
        };

        Heading.Details = $"Glossover {typeof(SettingsWindow).Assembly.GetName().Version!.ToString(3)}";
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
        AutostartSwitch.IsCheckedChanged += (_, _) => Autostart.IsEnabled = AutostartSwitch.IsChecked == true;
        MenuSwitch.IsChecked = AppMenu.IsAdded;
        MenuSwitch.IsCheckedChanged += (_, _) => ShowInMenu(MenuSwitch.IsChecked == true);
        UpdateSwitch.IsChecked = settings.ChecksForUpdates;
        UpdateSwitch.IsCheckedChanged += (_, _) => Change(_settings with { ChecksForUpdates = UpdateSwitch.IsChecked == true });
    }

    /// <summary>Raised with the new settings after every change.</summary>
    public event Action<Settings>? Changed;

    /// <summary>The user wants the shortcuts in the settings of the desktop, or not any more.</summary>
    public event Action<bool>? ShortcutsSwitched;

    /// <summary>True while the window waits for keys, so shortcuts must not work then.</summary>
    public event Action<bool>? RecordingChanged;

    public event Action? TutorialRequested;

    internal void ShowGamepadAvailability(bool isAvailable) => GamepadUnavailable.IsVisible = !isAvailable;

    internal static void ShowInMenu(bool isShown)
    {
        if (!isShown)
        {
            AppMenu.Remove();
            return;
        }

        using var icon = AssetLoader.Open(new Uri("avares://glossover/Glossover.png"));
        AppMenu.Add(icon);
    }

    internal static void OpenInBrowser(string address) =>
        Process.Start(new ProcessStartInfo("xdg-open", [address]))?.Dispose();

    private void ShowApps()
    {
        AppList.ItemsSource = _profiles.All;
        AppsGroup.IsVisible = _profiles.All.Count > 0;
    }

    private void OnRemoveAppClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: AppProfile profile }) _profiles.Remove(profile.App);
    }

    private void OnTutorialClick(object? sender, RoutedEventArgs e) => TutorialRequested?.Invoke();

    private void OnGuideClick(object? sender, RoutedEventArgs e) => OpenInBrowser(Strings.HelpAddress);

    private void OnReportClick(object? sender, RoutedEventArgs e) =>
        OpenInBrowser(ProblemReport.Address(_settings, ProblemReport.Describe(
            $"{RuntimeInformation.OSDescription}, {Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP")}",
            Screens.All.Select(screen => (screen.Bounds.Width, screen.Bounds.Height)),
            RenderScaling)));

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
        list.ItemsSource = choices.Select(choice => choice.Name).ToList();
        list.SelectedIndex = Math.Max(0, Array.FindIndex(choices, choice => choice.Value.Equals(current)));
        list.SelectionChanged += (_, _) => Change(change(choices[list.SelectedIndex].Value));
    }

    private void OnRecordingChanged(bool isRecording)
    {
        if (isRecording) ShowMessage(Strings.ShortcutHelp, isProblem: false);
        RecordingChanged?.Invoke(isRecording);
    }

    private bool Accept(Shortcut? shortcut, IEnumerable<Shortcut?> others)
    {
        // Ctrl+Alt types letters only in Windows
        var problem = shortcut?.Problem switch
        {
            null => null,
            ShortcutProblem.NeedsModifier => Strings.NeedsModifier,
            ShortcutProblem.Reserved => Strings.ReservedBySystem,
            _ when others.Contains(shortcut) => Strings.UsedTwice,
            _ when _shortcuts?.IsTaken(shortcut.Modifiers, shortcut.Key) == true => Strings.Taken,
            _ => null,
        };

        ShowMessage(problem ?? Strings.ShortcutHelp, isProblem: problem is not null);
        return problem is null;
    }

    private void ShowMessage(string text, bool isProblem)
    {
        ShortcutMessage.Text = text;
        ShortcutMessage.Classes.Set("warning", isProblem);
    }
}
