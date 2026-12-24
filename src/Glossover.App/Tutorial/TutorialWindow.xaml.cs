using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
    Places,
}

/// <summary>Shows how to use the app when it is started for the first time. Every shortcut can be tried here.</summary>
public partial class TutorialWindow : GlassWindow
{
    private static readonly TimeSpan SubtitleTime = TimeSpan.FromSeconds(4);
    private static readonly TutorialStep[] Steps = Enum.GetValues<TutorialStep>();

    private readonly DispatcherTimer _film = new() { Interval = SubtitleTime };
    private readonly HashSet<TutorialStep> _done = [];
    private Settings _settings;
    private PracticeText? _practice;
    private TutorialStep _step;
    private int _line;
    private bool _isReady;

    public TutorialWindow(Settings settings, string status)
    {
        InitializeComponent();
        _settings = settings;
        Logo.Source = ((BitmapFrame)Icon).Decoder.Frames.MaxBy(frame => frame.PixelWidth);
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
        Closed += (_, _) =>
        {
            _film.Stop();
            PracticeEnded?.Invoke();
        };

        ShowStatus(status);
        ShowSettings(settings);
    }

    public event Action<string, string>? LanguagesChanged;

    public event Action? TranslateRequested;

    public event Action? LiveRequested;

    public event Action? ReplyRequested;

    /// <summary>The user has left a step, so what was turned on there is not needed any more.</summary>
    public event Action? PracticeEnded;

    /// <summary>The user has gone through all steps.</summary>
    public event Action? Finished;

    public void ShowStatus(string status) => Status.Text = status;

    /// <summary>Uses the languages and the shortcuts from the settings.</summary>
    public void ShowSettings(Settings settings)
    {
        _isReady = false;
        _settings = settings;
        FromList.SelectedItem = LanguageOption.FromCode(settings.From);
        ToList.SelectedItem = LanguageOption.FromCode(settings.To);
        _isReady = true;

        _practice = PracticeText.Find(settings.From, settings.To);
        LetterTitle.Text = _practice?.Title;
        LetterText.Text = _practice?.Letter;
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
        ShowStep();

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

    private void ShowStep()
    {
        (Heading.Text, Explanation.Text) = _step switch
        {
            TutorialStep.Languages => (Strings.Welcome, Strings.WelcomeHelp),
            TutorialStep.Area => (Strings.TranslateArea, Strings.AreaLesson),
            TutorialStep.Live => (Strings.TranslateLive, Strings.LiveLesson),
            TutorialStep.Reply => (Strings.Reply, Strings.ReplyLesson),
            _ => (Strings.Places, Strings.PlacesHelp),
        };

        var shortcut = _step switch
        {
            TutorialStep.Area => _settings.AreaShortcut,
            TutorialStep.Live => _settings.LiveShortcut,
            TutorialStep.Reply => _settings.ReplyShortcut,
            _ => null,
        };
        Keys.ItemsSource = shortcut?.ToString().Split('+');
        TryButton.Content = shortcut is null ? Strings.TryHere : Strings.OrTryHere;
        DoneMark.Visibility = VisibleIf(_done.Contains(_step));

        LanguagesPage.Visibility = VisibleIf(_step == TutorialStep.Languages);
        PracticePage.Visibility = VisibleIf(_step is TutorialStep.Area or TutorialStep.Live or TutorialStep.Reply);
        PlacesPage.Visibility = VisibleIf(_step == TutorialStep.Places);

        LetterCard.Visibility = VisibleIf(_step == TutorialStep.Area && _practice is not null);
        FilmCard.Visibility = VisibleIf(_step == TutorialStep.Live && _practice is not null);
        ChatCard.Visibility = VisibleIf(_step == TutorialStep.Reply);
        QuestionBubble.Visibility = VisibleIf(_practice is not null);
        OwnTextCard.Visibility = VisibleIf(_step is TutorialStep.Area or TutorialStep.Live && _practice is null);
        _film.IsEnabled = FilmCard.Visibility == Visibility.Visible;

        BackButton.Visibility = VisibleIf(_step != Steps[0]);
        GuideButton.Visibility = VisibleIf(_step == Steps[^1]);
        NextText.Text = _step == Steps[^1] ? Strings.Finish : Strings.Next;
        for (var i = 0; i < Steps.Length; i++)
            ((Ellipse)Dots.Children[i]).Fill = (Brush)FindResource(Steps[i] == _step ? "Text" : "Hover");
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
