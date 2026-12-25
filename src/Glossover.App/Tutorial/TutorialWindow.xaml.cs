using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Glossover.App.Controls;
using Glossover.App.Services;

namespace Glossover.App.Tutorial;

public enum TutorialStep
{
    Languages,
    Area,
    Live,
    Reply,
    Finish,
}

/// <summary>Shows how to use the app when it is started for the first time. Every shortcut can be tried here.</summary>
public partial class TutorialWindow : GlassWindow
{
    private static readonly TimeSpan SubtitleTime = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan DemoTime = TimeSpan.FromSeconds(2.5);
    private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(240);
    private static readonly TutorialStep[] Steps = Enum.GetValues<TutorialStep>();

    private readonly DispatcherTimer _film = new() { Interval = SubtitleTime };
    private readonly DispatcherTimer _demo = new() { Interval = DemoTime };
    private readonly HashSet<TutorialStep> _done = [];
    private Settings _settings;
    private PracticeText? _practice;
    private TutorialStep _step;
    private string _status = "";
    private int _line;
    private bool _isDemoTranslated;
    private bool _isReady;

    public TutorialWindow(Settings settings, string status)
    {
        InitializeComponent();
        _settings = settings;
        Logo.Source = ((BitmapFrame)Icon).Decoder.Frames.MaxBy(frame => frame.PixelWidth);
        Clock.Text = $"{DateTime.Now:t}\n{DateTime.Now:d}";
        foreach (var _ in Steps) Dots.Children.Add(new Ellipse { Width = 8, Height = 8, Margin = new Thickness(4, 0, 4, 0) });

        FromList.ItemsSource = LanguageOption.Sources;
        ToList.ItemsSource = LanguageOption.Targets;
        FromList.SelectionChanged += (_, _) => OnLanguagesChanged();
        ToList.SelectionChanged += (_, _) => OnLanguagesChanged();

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

        ShowStatus(status);
        ShowSettings(settings);
        FitScreen();
    }

    public event Action<string, string>? LanguagesChanged;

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
    public void ShowSettings(Settings settings)
    {
        _isReady = false;
        _settings = settings;
        FromList.SelectedItem = LanguageOption.FromCode(settings.From);
        ToList.SelectedItem = LanguageOption.FromCode(settings.To);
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
        FadeIn(Scene);
        FadeIn(Lesson);

        // The translated answer can be pasted at once
        if (step == TutorialStep.Reply) AnswerBox.Focus();
    }

    // Esc also closes the translations tried here, so a second press must not close the tutorial
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) e.Handled = true;
        base.OnKeyDown(e);
    }

    private static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;

    private static void FadeIn(UIElement element)
    {
        if (SystemParameters.ClientAreaAnimation) element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, FadeTime));
    }

    private static void Fade(UIElement element, bool isVisible) => element.BeginAnimation(
        OpacityProperty, new DoubleAnimation(isVisible ? 1 : 0, SystemParameters.ClientAreaAnimation ? FadeTime : TimeSpan.Zero));

    // On a small or strongly scaled screen everything becomes smaller, so that no button is cut off
    private void FitScreen()
    {
        Root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var scale = MaxHeight / Root.DesiredSize.Height;
        if (scale < 1) Root.LayoutTransform = new ScaleTransform(scale, scale);
    }

    private void ShowStep()
    {
        var shortcut = _step switch
        {
            TutorialStep.Area => _settings.AreaShortcut,
            TutorialStep.Live => _settings.LiveShortcut,
            TutorialStep.Reply => _settings.ReplyShortcut,
            _ => null,
        };
        var isPractice = _step is TutorialStep.Area or TutorialStep.Live or TutorialStep.Reply;
        var isDone = _done.Contains(_step);
        ShowLesson(shortcut, isDone);
        ShowScene();

        Languages.Visibility = VisibleIf(_step == TutorialStep.Languages);
        Practice.Visibility = VisibleIf(isPractice);
        Shortcuts.Visibility = VisibleIf(_step == TutorialStep.Finish);
        Keys.ItemsSource = shortcut?.ToString().Split('+');
        Or.Visibility = VisibleIf(shortcut is not null);
        Shortcuts.ItemsSource = new[]
        {
            (Shortcut: _settings.AreaShortcut, Name: Strings.AreaShort),
            (Shortcut: _settings.LiveShortcut, Name: Strings.Live),
            (Shortcut: _settings.ReplyShortcut, Name: Strings.ReplyShort),
        }
        .Where(item => item.Shortcut is not null)
        .Select(item => new { Keys = item.Shortcut!.ToString(), item.Name });

        // Only one button is blue: the next thing to do
        var mustTry = isPractice && !isDone;
        TryButton.Content = isDone ? Strings.TryAgain : Strings.Try;
        TryButton.Style = (Style)FindResource(mustTry ? "PrimaryButton" : "ValueButton");
        TryButton.MinWidth = 0;
        NextButton.Style = (Style)FindResource(mustTry ? "FlatButton" : "PrimaryButton");
        NextButton.IsDefault = !mustTry;
        NextText.Text = _step == Steps[^1] ? Strings.Finish : mustTry ? Strings.Skip : Strings.Next;

        BackButton.Visibility = VisibleIf(_step != Steps[0]);
        GuideButton.Visibility = VisibleIf(_step == Steps[^1]);
        for (var i = 0; i < Steps.Length; i++)
            ((Ellipse)Dots.Children[i]).Fill = (Brush)FindResource(Steps[i] == _step ? "Text" : "Hover");
    }

    private void ShowLesson(Shortcut? shortcut, bool isDone)
    {
        var hasShortcut = shortcut is not null;
        var hasPicture = _practice is not null;
        (Heading.Text, var text, var hint) = (_step, isDone) switch
        {
            (TutorialStep.Languages, _) => (Strings.Welcome, Strings.WelcomeHelp, Strings.ReadyOffline),
            (TutorialStep.Area, false) => (Strings.AreaTitle, hasPicture ? Strings.AreaLesson(hasShortcut) : Strings.OwnTextLesson(hasShortcut), Strings.AreaTip),
            (TutorialStep.Area, true) => (Strings.AreaTitle, Strings.AreaDone, Strings.AreaDoneTip),
            (TutorialStep.Live, false) => (Strings.TranslateLive, hasPicture ? Strings.LiveLesson(hasShortcut) : Strings.OwnTextLesson(hasShortcut), Strings.LiveTip),
            (TutorialStep.Live, true) => (Strings.TranslateLive, Strings.LiveDone(shortcut?.ToString()), Strings.LiveDoneTip),
            (TutorialStep.Reply, false) => (Strings.ReplyTitle, Strings.ReplyLesson(hasShortcut), Strings.ReplyTip),
            (TutorialStep.Reply, true) => (Strings.ReplyTitle, Strings.ReplyDone, ""),
            _ => (Strings.AllSet, Strings.AllSetHelp, Strings.TrayIconHelp),
        };

        Explanation.Inlines.Clear();
        if (isDone)
        {
            Explanation.Inlines.Add(new Run("\uE73E")
            {
                FontFamily = (FontFamily)FindResource("IconFont"),
                Foreground = (Brush)FindResource("Success"),
            });
            text = "  " + text;
        }

        Explanation.Inlines.Add(new Run(text));

        // A download or a problem is more important than advice
        Hint.Text = _status == Strings.Ready || _status.Length == 0 || _step == Steps[^1] ? hint : _status;
    }

    private void ShowScene()
    {
        var hasPractice = _practice is not null;
        Letter.Visibility = VisibleIf(_step == TutorialStep.Languages || (_step == TutorialStep.Area && hasPractice));
        Subtitle.Visibility = VisibleIf(_step == TutorialStep.Live && hasPractice);
        ChatCard.Visibility = VisibleIf(_step == TutorialStep.Reply);
        Question.Visibility = VisibleIf(hasPractice);
        OwnTextCard.Visibility = VisibleIf(_step is TutorialStep.Area or TutorialStep.Live && !hasPractice);
        Taskbar.Visibility = VisibleIf(_step == TutorialStep.Finish);
        _film.IsEnabled = Subtitle.Visibility == Visibility.Visible;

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
        Fade(Original, !_isDemoTranslated);
        Fade(Translated, _isDemoTranslated);
        Fade(Selection, _isDemoTranslated);
    }

    private void ShowSubtitle() => Subtitle.Text = _practice?.Subtitles[_line % _practice.Subtitles.Count];

    private void OnLanguagesChanged()
    {
        if (_isReady && FromList.SelectedItem is LanguageOption from && ToList.SelectedItem is LanguageOption to)
            LanguagesChanged?.Invoke(from.Code, to.Code);
    }

    private void OnTryClick(object sender, RoutedEventArgs e)
    {
        var request = _step switch
        {
            TutorialStep.Area => TranslateRequested,
            TutorialStep.Live => LiveRequested,
            _ => ReplyRequested,
        };
        request?.Invoke();
    }

    private void OnAnswerChanged(object sender, TextChangedEventArgs e)
    {
        if (AnswerBox.Text.Length > 0) Complete(TutorialStep.Reply);
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => GoTo(_step - 1);

    private void OnNextClick(object sender, RoutedEventArgs e)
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

    private void OnGuideClick(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(Strings.GuideAddress) { UseShellExecute = true })?.Dispose();
}
