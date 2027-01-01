using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Glossover.Linux.App.Controls;
using Glossover.Linux.App.Preferences;
using Glossover.Services;

namespace Glossover.Linux.App.Tutorial;

public enum TutorialStep
{
    Languages,
    System,
    Area,
    Live,
    Reply,
    Finish,
}

/// <summary>Shown at the end, so that the user can remember them.</summary>
public sealed record ShortcutHint(string Keys, string Name);

/// <summary>Shows how to use the app when it is started for the first time. Every shortcut can be tried here.</summary>
public sealed partial class TutorialWindow : GlassWindow
{
    private static readonly TimeSpan SubtitleTime = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan DemoTime = TimeSpan.FromSeconds(2.5);
    private static readonly TutorialStep[] Steps = Enum.GetValues<TutorialStep>();

    private static readonly Animation Appear = new()
    {
        Duration = TimeSpan.FromMilliseconds(240),
        Children =
        {
            new KeyFrame { Cue = new Cue(0), Setters = { new Setter(OpacityProperty, 0d) } },
            new KeyFrame { Cue = new Cue(1), Setters = { new Setter(OpacityProperty, 1d) } },
        },
    };

    private readonly DispatcherTimer _film = new() { Interval = SubtitleTime };
    private readonly DispatcherTimer _demo = new() { Interval = DemoTime };
    private readonly HashSet<TutorialStep> _done = [];
    private Settings _settings = new();
    private bool? _usesShortcuts;
    private PracticeText? _practice;
    private TutorialStep _step;
    private string _status;
    private int _line;
    private bool _isDemoTranslated;
    private bool _isReady;

    /// <param name="settings">For the languages and the names of keys.</param>
    /// <param name="usesShortcuts">Whether shortcuts work, or null when this desktop has none for programs.</param>
    /// <param name="status">Shown instead of advice when something has to be downloaded.</param>
    public TutorialWindow(Settings settings, bool? usesShortcuts, string status)
    {
        InitializeComponent();
        _status = status;
        Clock.Text = $"{DateTime.Now:t}";
        foreach (var _ in Steps) Dots.Children.Add(new Ellipse { Width = 8, Height = 8, Margin = new Thickness(4, 0) });

        FromList.ItemsSource = LanguageOption.Sources;
        ToList.ItemsSource = LanguageOption.Targets;
        FromList.SelectionChanged += (_, _) => OnLanguagesChanged();
        ToList.SelectionChanged += (_, _) => OnLanguagesChanged();

        MenuSwitch.IsChecked = AppMenu.IsAdded;
        MenuSwitch.IsCheckedChanged += (_, _) => SettingsWindow.ShowInMenu(MenuSwitch.IsChecked == true);
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
        AutostartSwitch.IsCheckedChanged += (_, _) => Autostart.IsEnabled = AutostartSwitch.IsChecked == true;
        ShortcutsSwitch.IsCheckedChanged += (_, _) =>
        {
            if (_isReady) ShortcutsSwitched?.Invoke(ShortcutsSwitch.IsChecked == true);
        };

        _film.Tick += (_, _) =>
        {
            _line++;
            ShowSubtitle();
        };
        _demo.Tick += (_, _) =>
        {
            _isDemoTranslated = !_isDemoTranslated;
            ShowDemo();
        };
        Closed += (_, _) =>
        {
            _film.Stop();
            _demo.Stop();
            PracticeEnded?.Invoke();
        };

        ShowSettings(settings, usesShortcuts);
        FitScreen();
    }

    public event Action<string, string>? LanguagesChanged;

    /// <summary>Whether the user can turn the shortcuts on and off.</summary>
    public bool AreShortcutsOptional
    {
        init => ShortcutsRow.IsVisible = value;
    }

    /// <summary>The user wants the shortcuts in the settings of the desktop, or not any more.</summary>
    public event Action<bool>? ShortcutsSwitched;

    public event Action? TranslateRequested;

    public event Action? LiveRequested;

    public event Action? ReplyRequested;

    /// <summary>The user has left a step, so what was turned on there is not needed any more.</summary>
    public event Action? PracticeEnded;

    /// <summary>The user has gone through all steps.</summary>
    public event Action? Finished;

    public void ShowStatus(string status)
    {
        _status = status;
        ShowStep();
    }

    /// <summary>Uses the languages and the shortcuts from the settings.</summary>
    public void ShowSettings(Settings settings, bool? usesShortcuts)
    {
        _isReady = false;
        _settings = settings;
        _usesShortcuts = usesShortcuts;
        FromList.SelectedItem = LanguageOption.FromCode(settings.From);
        ToList.SelectedItem = LanguageOption.FromCode(settings.To);
        ShortcutsSwitch.IsChecked = usesShortcuts == true;
        _isReady = true;

        _practice = PracticeText.Find(settings.From, settings.To);
        Question.Text = _practice?.Question;
        OwnText.Text = Strings.PracticeOnOwnText(LanguageOption.FromCode(settings.From).Name);
        ShowSubtitle();
        ShowStep();
    }

    /// <summary>Marks the step as done, if the user is in it.</summary>
    public void Complete(TutorialStep step)
    {
        if (step != _step) return;
        _done.Add(step);
        ShowStep();
    }

    public void GoTo(TutorialStep step)
    {
        if (step == _step) return;
        PracticeEnded?.Invoke();
        _step = step;
        _isDemoTranslated = false;
        ShowStep();
        _ = Appear.RunAsync(Scene);
        _ = Appear.RunAsync(Lesson);
        FocusAnswer();
    }

    /// <summary>Lets the user paste the translated answer at once.</summary>
    public void FocusAnswer()
    {
        if (_step == TutorialStep.Reply) AnswerBox.Focus();
    }

    // Esc also closes the translations tried here, so a second press must not close the tutorial
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) e.Handled = true;
        base.OnKeyDown(e);
    }

    // On a small or strongly scaled screen everything becomes smaller, so that no button is cut off
    private void FitScreen()
    {
        Root.Measure(Size.Infinity);
        var scale = MaxHeight / Root.DesiredSize.Height;
        if (scale < 1) Root.LayoutTransform = new ScaleTransform(scale, scale);
    }

    private Shortcut? Working(Shortcut? shortcut) => _usesShortcuts == true ? shortcut : null;

    private void ShowStep()
    {
        var shortcut = Working(_step switch
        {
            TutorialStep.Area => _settings.AreaShortcut,
            TutorialStep.Live => _settings.LiveShortcut,
            TutorialStep.Reply => _settings.ReplyShortcut,
            _ => null,
        });
        var isPractice = _step is TutorialStep.Area or TutorialStep.Live or TutorialStep.Reply;
        var isDone = _done.Contains(_step);
        ShowLesson(shortcut, isDone);
        ShowScene();

        Languages.IsVisible = _step == TutorialStep.Languages;
        Practice.IsVisible = isPractice;
        Keys.ItemsSource = shortcut?.ToString().Split('+');
        Or.IsVisible = shortcut is not null;
        var hints = new (Shortcut? Shortcut, string Name)[]
        {
            (Working(_settings.AreaShortcut), Strings.AreaShort),
            (Working(_settings.LiveShortcut), Strings.Live),
            (Working(_settings.ReplyShortcut), Strings.ReplyShort),
        }
        .Where(item => item.Shortcut is not null)
        .Select(item => new ShortcutHint(item.Shortcut!.ToString(), item.Name))
        .ToList();
        Shortcuts.ItemsSource = hints;
        Shortcuts.IsVisible = _step == TutorialStep.Finish;
        Controls.IsVisible = _step switch
        {
            TutorialStep.System => false,
            TutorialStep.Finish => hints.Count > 0,
            _ => true,
        };

        // Only one button is blue: the next thing to do
        var mustTry = isPractice && !isDone;
        TryButton.Content = isDone ? Strings.TryAgain : Strings.Try;
        TryButton.Classes.Set("primary", mustTry);
        TryButton.Classes.Set("value", !mustTry);
        NextButton.Classes.Set("primary", !mustTry);
        NextButton.IsDefault = !mustTry;
        NextButton.Content = _step == Steps[^1] ? Strings.Finish : mustTry ? Strings.Skip : Strings.Next;

        BackButton.IsVisible = _step != Steps[0];
        GuideButton.IsVisible = _step == Steps[^1];
        for (var i = 0; i < Steps.Length; i++)
            ((Ellipse)Dots.Children[i]).Fill = Brush(Steps[i] == _step ? "Text" : "Hover");
    }

    private void ShowLesson(Shortcut? shortcut, bool isDone)
    {
        var hasShortcut = shortcut is not null;
        var hasPicture = _practice is not null;
        (Heading.Text, var text, var hint) = (_step, isDone) switch
        {
            (TutorialStep.Languages, _) => (Strings.Welcome, Strings.WelcomeHelp, Strings.ReadyOffline),
            (TutorialStep.System, _) => (Strings.AtHand, Strings.AtHandHelp, ""),
            (TutorialStep.Area, false) => (Strings.AreaTitle, hasPicture ? Strings.AreaLesson(hasShortcut) : Strings.OwnTextLesson(hasShortcut), Strings.AreaTip),
            (TutorialStep.Area, true) => (Strings.AreaTitle, Strings.AreaDone, Strings.AreaDoneTip),
            (TutorialStep.Live, false) => (Strings.TranslateLive, hasPicture ? Strings.LiveLesson(hasShortcut) : Strings.OwnTextLesson(hasShortcut), Strings.LiveTip),
            (TutorialStep.Live, true) => (Strings.TranslateLive, Strings.LiveDone(shortcut?.ToString()), Strings.LiveTip),
            (TutorialStep.Reply, false) => (Strings.ReplyTitle, Strings.ReplyLesson(hasShortcut), Strings.ReplyTip),
            (TutorialStep.Reply, true) => (Strings.ReplyTitle, Strings.ReplyDone, ""),
            _ => (Strings.AllSet, Strings.InPanelHelp, Strings.NoIconHelp),
        };

        Explanation.Inlines!.Clear();
        if (isDone)
        {
            Explanation.Inlines.Add(new PathIcon
            {
                Data = (Geometry)this.FindResource("CheckIcon")!,
                Foreground = Brush("Success"),
                Margin = new Thickness(0, 0, 8, -3),
            });
        }

        Explanation.Inlines.Add(new Run(text));

        // A download or a problem is more important than advice
        Hint.Text = _status == Strings.Ready || _status.Length == 0 || _step == Steps[^1] ? hint : _status;
    }

    private void ShowScene()
    {
        var hasPractice = _practice is not null;
        Letter.IsVisible = _step == TutorialStep.Languages || (_step == TutorialStep.Area && hasPractice);
        SystemCard.IsVisible = _step == TutorialStep.System;
        Subtitle.IsVisible = _step == TutorialStep.Live && hasPractice;
        ChatCard.IsVisible = _step == TutorialStep.Reply;
        Question.IsVisible = hasPractice;
        OwnTextCard.IsVisible = _step is TutorialStep.Area or TutorialStep.Live && !hasPractice;
        DesktopPanel.IsVisible = _step == TutorialStep.Finish;
        _film.IsEnabled = Subtitle.IsVisible;

        // The first step shows what the app does, also for languages without a text
        var letter = _step == TutorialStep.Languages ? _practice ?? PracticeText.Find(TranslationService.Detect, _settings.To) : _practice;
        (LetterTitle.Text, LetterText.Text) = (letter?.Title, letter?.Letter);
        var translated = PracticeText.Find(_settings.To, _settings.To);
        (TranslatedTitle.Text, TranslatedText.Text) = (translated?.Title, translated?.Letter);
        _demo.IsEnabled = _step == TutorialStep.Languages && translated is not null && translated != letter;
        if (!_demo.IsEnabled) _isDemoTranslated = false;
        ShowDemo();
    }

    private void ShowDemo()
    {
        Original.Opacity = _isDemoTranslated ? 0 : 1;
        Translated.Opacity = Selection.Opacity = _isDemoTranslated ? 1 : 0;
    }

    private void ShowSubtitle() => Subtitle.Text = _practice?.Subtitles[_line % _practice.Subtitles.Count];

    private IBrush Brush(string name) => (IBrush)this.FindResource(name)!;

    private void OnLanguagesChanged()
    {
        if (_isReady && FromList.SelectedItem is LanguageOption from && ToList.SelectedItem is LanguageOption to)
            LanguagesChanged?.Invoke(from.Code, to.Code);
    }

    private void OnTryClick(object? sender, RoutedEventArgs e)
    {
        var request = _step switch
        {
            TutorialStep.Area => TranslateRequested,
            TutorialStep.Live => LiveRequested,
            _ => ReplyRequested,
        };
        request?.Invoke();
    }

    private void OnAnswerChanged(object? sender, TextChangedEventArgs e)
    {
        if (AnswerBox.Text?.Length > 0) Complete(TutorialStep.Reply);
    }

    private void OnBackClick(object? sender, RoutedEventArgs e) => GoTo(_step - 1);

    private void OnNextClick(object? sender, RoutedEventArgs e)
    {
        if (_step != Steps[^1])
        {
            GoTo(_step + 1);
            return;
        }

        // The panel has to be active before this window is gone, or it would close at once
        Finished?.Invoke();
        Close();
    }

    private void OnGuideClick(object? sender, RoutedEventArgs e) => SettingsWindow.OpenInBrowser(Strings.GuideAddress);

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
