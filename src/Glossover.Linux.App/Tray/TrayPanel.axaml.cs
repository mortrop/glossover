using Avalonia.Controls;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Tray;

/// <summary>What the user can choose in the panel.</summary>
public enum PanelAction
{
    TranslateArea,
    TranslateLive,
    Reply,
    AddShortcuts,
    Update,
    OpenGlossary,
    OpenHistory,
    OpenOnline,
    OpenSettings,
    Quit,
}

/// <summary>The small panel that opens from the tray icon. The languages are chosen here.</summary>
public sealed partial class TrayPanel : GlassWindow
{
    private bool _isClosing;

    /// <param name="settings">For the languages and the names of keys.</param>
    /// <param name="status">Shown next to the name of the app.</param>
    /// <param name="isLive">Whether live translation is running.</param>
    /// <param name="shortcuts">Whether shortcuts work, or null when this desktop has none for programs.</param>
    public TrayPanel(Settings settings, string status, bool isLive, bool? shortcuts)
    {
        InitializeComponent();
        Status.Text = status;
        if (shortcuts == true)
        {
            AreaKeys.Text = settings.AreaShortcut?.ToString();
            LiveKeys.Text = settings.LiveShortcut?.ToString();
            ReplyKeys.Text = settings.ReplyShortcut?.ToString();
        }

        ShortcutsButton.IsVisible = shortcuts == false;
        LiveText.Text = isLive ? Strings.StopLive : Strings.TranslateLive;
        (isLive ? LiveButton : AreaButton).Classes.Add("primary");

        FromList.ItemsSource = LanguageOption.Sources;
        ToList.ItemsSource = LanguageOption.Targets;
        FromList.SelectedItem = LanguageOption.FromCode(settings.From);
        ToList.SelectedItem = LanguageOption.FromCode(settings.To);
        FromList.SelectionChanged += (_, _) => OnLanguagesChanged();
        ToList.SelectionChanged += (_, _) => OnLanguagesChanged();

        SetUp(AreaButton, PanelAction.TranslateArea);
        SetUp(LiveButton, PanelAction.TranslateLive);
        SetUp(ReplyButton, PanelAction.Reply);
        SetUp(ShortcutsButton, PanelAction.AddShortcuts);
        SetUp(UpdateButton, PanelAction.Update);
        SetUp(GlossaryButton, PanelAction.OpenGlossary);
        SetUp(HistoryButton, PanelAction.OpenHistory);
        SetUp(OnlineButton, PanelAction.OpenOnline);
        SetUp(SettingsButton, PanelAction.OpenSettings);
        SetUp(QuitButton, PanelAction.Quit);

        // Closing also deactivates the window, which must not close it again
        Closing += (_, _) => _isClosing = true;
        Deactivated += (_, _) =>
        {
            if (!_isClosing) Close();
        };
    }

    public event Action<string, string>? LanguagesChanged;

    /// <summary>Raised after the panel has closed.</summary>
    public event Action<PanelAction>? Chosen;

    public void OfferUpdate(string version)
    {
        UpdateButton.Content = Strings.InstallUpdate(version);
        UpdateButton.IsVisible = true;
    }

    public void ShowStatus(string status) => Status.Text = status;

    private void SetUp(Button button, PanelAction action) => button.Click += (_, _) =>
    {
        Close();
        Chosen?.Invoke(action);
    };

    private void OnLanguagesChanged()
    {
        if (FromList.SelectedItem is LanguageOption from && ToList.SelectedItem is LanguageOption to)
            LanguagesChanged?.Invoke(from.Code, to.Code);
    }
}
