using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Glossover.App.Controls;
using Glossover.App.Live;
using Glossover.App.Preferences;
using Glossover.App.Snapshot;
using Glossover.App.Tray;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;
using Glossover.Services;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Glossover.App.Tests;

/// <summary>
/// Opens windows. When GLOSSOVER_PICTURES is a folder, it also saves there how they look.
/// </summary>
public sealed class WindowTests : IDisposable
{
    private const string Original = "The guard at the gate will not let you pass without a letter.";
    private const string Translation = "Strażnik przy bramie nie przepuści cię bez listu.";

    private static readonly string? Pictures = Environment.GetEnvironmentVariable("GLOSSOVER_PICTURES");
    private static readonly Dispatcher Interface = StartInterface();

    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("panel")]
    [InlineData("settings")]
    [InlineData("glossary")]
    [InlineData("history")]
    [InlineData("online")]
    public Task Opens(string name) => Run(async () =>
    {
        Window window = name switch
        {
            "panel" => new TrayPanel(new Settings(), "Ready", isLive: false),
            "settings" => new SettingsWindow(new Settings(), _ => true, new AppProfiles(Path.Combine(_folder, "apps.json"))),
            "glossary" => new GlossaryWindow(new GlossaryStore(_folder), "en", "pl"),
            "history" => new HistoryWindow(CreateHistory()),
            _ => new OnlineWindow(new OnlineEngine(TimeProvider.System, _folder)),
        };
        window.Show();
        await SaveAsync(window, name);

        Assert.True(window is { ActualWidth: > 100, ActualHeight: > 40 });
        window.Close();
    });

    [Fact]
    public Task The_separate_window_explains_a_word() => Run(async () =>
    {
        var window = new TextWindow(last: null, new PixelRect(0, 0, 400, 100), new FakeHelp());
        window.Show();
        window.Update([CreateBlock()], []);
        window.UpdateLayout();
        var source = Find<TextBlock>(window).Single(text => text.Text == Original);

        await window.ExplainAsync(source, CenterOf(source, Original.IndexOf("gate", StringComparison.Ordinal) + 3))!;
        await SaveAsync(window, "text");

        var meaning = Find<MeaningLine>(window).Single();
        Assert.True(meaning.SpeakButton.IsVisible);
        Assert.Equal("gate  →  bramie  ·  brama", new TextRange(meaning.Line.ContentStart, meaning.Line.ContentEnd).Text);
        window.Close();
    });

    [Fact]
    public Task A_word_of_the_original_is_marked_in_the_translation() => Run(async () =>
    {
        var view = new SnapshotView(
            CreatePicture(800, 400), 1, "EN → PL", [], isForLive: false,
            (_, _) => Task.FromResult<IReadOnlyList<TranslatedBlock>>([CreateBlock()]), new FakeHelp());
        var window = new Window
        {
            Content = view,
            Width = 800,
            Height = 400,
            WindowStyle = WindowStyle.None,
            ShowActivated = false,
        };
        window.Show();
        await view.SelectAsync(new Target(new PixelRect(100, 40, 600, 120)));
        view.OpenEditor(CreateBlock());

        // The user has clicked it
        view.EditorSource.Focus();
        await view.ExplainAsync(Original, Original.IndexOf("gate", StringComparison.Ordinal), 4);
        await SaveAsync(window, "word");

        Assert.Equal("gate", view.EditorSource.SelectedText);
        Assert.Equal("bramie", view.EditorBox.SelectedText);

        view.Meaning.MoreButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await SaveAsync(window, "word-more");

        // Another word needs another explanation
        Assert.StartsWith("Tutaj „gate”", view.Meaning.MoreText.Text);
        await view.ExplainAsync(Original, Original.IndexOf("guard", StringComparison.Ordinal), 5);
        Assert.False(view.Meaning.More.IsVisible);
        window.Close();
    });

    [Theory]
    [InlineData(Original)]
    [InlineData("城門の衛兵は、隊長の手紙がなければ通してくれません。")]
    public Task Finds_the_letter_on_both_of_its_halves(string original) => Run(() =>
    {
        var text = new TextBlock { Text = original, TextWrapping = TextWrapping.Wrap, FontSize = 16 };
        text.Measure(new Size(150, 400));
        text.Arrange(new Rect(0, 0, 150, 400));

        for (var i = 0; i < original.Length; i++)
        {
            if (original[i] == ' ') continue;
            var place = PlaceOf(text, i);
            var y = place.Top + place.Height / 2;
            Assert.Equal(i, MeaningLine.LetterAt(text, new Point(place.Left + place.Width * 0.2, y)));
            Assert.Equal(i, MeaningLine.LetterAt(text, new Point(place.Left + place.Width * 0.8, y)));
        }

        return Task.CompletedTask;
    });

    private static TranslatedBlock CreateBlock()
    {
        var place = new PixelRect(20, 20, 520, 24);
        return new TranslatedBlock(
            LineGrouper.Group([new TextLine(Original, place)]).Single(), Translation, place, 18,
            new TextColors(Background: new Rgb(239, 230, 208), Text: new Rgb(20, 20, 20)), IsPlain: true);
    }

    private static TranslationHistory CreateHistory()
    {
        var history = new TranslationHistory(TimeProvider.System);
        history.Add(Original, Translation);
        history.Add("Load a saved game", "Wczytaj zapisaną grę");
        return history;
    }

    private static ImageFrame CreatePicture(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        Array.Fill(pixels, (byte)90);
        return new ImageFrame(pixels, width, height, width * 4);
    }

    private static Point CenterOf(TextBlock text, int letter)
    {
        var place = PlaceOf(text, letter);
        return new Point(place.Left + place.Width / 2, place.Top + place.Height / 2);
    }

    private static Rect PlaceOf(TextBlock text, int letter)
    {
        var run = text.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var start = run.GetPositionAtOffset(letter, LogicalDirection.Forward)!.GetCharacterRect(LogicalDirection.Forward);
        var end = run.GetPositionAtOffset(letter + 1, LogicalDirection.Backward)!.GetCharacterRect(LogicalDirection.Backward);
        return new Rect(start.TopLeft, end.BottomRight);
    }

    private static IEnumerable<T> Find<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found) yield return found;
            foreach (var deeper in Find<T>(child)) yield return deeper;
        }
    }

    private static async Task SaveAsync(Window window, string name)
    {
        // Everything is drawn by then, also what fades in
        await Task.Delay(300);
        if (Pictures is null) return;

        var visual = (Visual)VisualTreeHelper.GetChild(window, 0);
        var picture = new RenderTargetBitmap(
            (int)window.ActualWidth * 2, (int)window.ActualHeight * 2, 192, 192, PixelFormats.Pbgra32);
        picture.Render(visual);
        var encoder = new PngBitmapEncoder { Frames = { BitmapFrame.Create(picture) } };
        Directory.CreateDirectory(Pictures);
        await using var file = File.Create(Path.Combine(Pictures, name + ".png"));
        encoder.Save(file);
    }

    private static Task Run(Func<Task> test) => Interface.InvokeAsync(test).Task.Unwrap();

    // All windows need the styles of the app, and there can be only one app
    private static Dispatcher StartInterface()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Glossover;component/Theme.xaml"),
            });
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        {
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }

    private sealed class FakeHelp : IWordHelp
    {
        public Task<WordMeaning?> ExplainAsync(string text, int start, int length, CancellationToken cancellationToken) =>
            Task.FromResult<WordMeaning?>(new WordMeaning(
                "bramie", Translation.IndexOf("bramie", StringComparison.Ordinal), "brama"));

        public bool CanTellMore => true;

        public Task<string> TellMoreAsync(string text, string part, CancellationToken cancellationToken) =>
            Task.FromResult($"Tutaj „{part}” to brama miasta. Strażnik przepuszcza przez nią tylko tych, którzy mają list.");

        public Task<bool> CanSpeakAsync() => Task.FromResult(true);

        public void Speak(string text)
        {
        }

        public void Stop()
        {
        }
    }
}
