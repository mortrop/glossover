using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;
using Glossover.Linux.App;
using Glossover.Linux.App.Controls;
using Glossover.Linux.App.Live;
using Glossover.Linux.App.Preferences;
using Glossover.Linux.App.Snapshot;
using Glossover.Linux.App.Tray;
using Glossover.Linux.App.Tutorial;
using Glossover.Linux.Shortcuts;
using Glossover.Services;
using PixelRect = Glossover.Core.Imaging.PixelRect;
using TextBlock = Avalonia.Controls.TextBlock;

namespace Glossover.Linux.Tests;

/// <summary>
/// Opens windows without a screen. When GLOSSOVER_PICTURES is a folder, it also saves there how they look.
/// </summary>
public sealed class WindowTests : IDisposable
{
    private static readonly string? Pictures = Environment.GetEnvironmentVariable("GLOSSOVER_PICTURES");
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(TestApp));

    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("panel")]
    [InlineData("settings")]
    [InlineData("glossary")]
    [InlineData("history")]
    [InlineData("online")]
    [InlineData("live")]
    [InlineData("text")]
    [InlineData("tutorial")]
    public Task Opens(string name) => Run(() =>
    {
        Window window = name switch
        {
            "panel" => new TrayPanel(new Settings(), "Ready", isLive: false, shortcuts: true),
            "settings" => new SettingsWindow(
                new Settings(), new CosmicShortcuts(PathOf("custom"), PathOf("defaults")), usesShortcuts: false, new AppProfiles(PathOf("apps.json"))),
            "glossary" => new GlossaryWindow(new GlossaryStore(_folder), "en", "pl"),
            "history" => new HistoryWindow(new TranslationHistory(TimeProvider.System)),
            "online" => new OnlineWindow(new OnlineEngine(TimeProvider.System, _folder)),
            "tutorial" => new TutorialWindow(new Settings(), usesShortcuts: false, "Ready"),
            "text" => new TextWindow(last: null, new PixelRect(0, 0, 400, 100), new FakeHelp()),
            _ => new LiveBar(),
        };
        window.Show();
        Save(window, name);
        Assert.True(window.Bounds is { Width: > 100, Height: > 40 });
        window.Close();
    });

    [Fact]
    public Task The_tutorial_keeps_its_size_in_every_step() => Run(() =>
    {
        var window = new TutorialWindow(new Settings(), usesShortcuts: true, "Ready");
        window.Show();
        window.UpdateLayout();
        var size = window.Bounds.Size;
        foreach (var step in Enum.GetValues<TutorialStep>())
        {
            window.GoTo(step);
            window.Complete(step);
            window.UpdateLayout();
            Assert.Equal(size, window.Bounds.Size);
        }

        window.Close();
    });

    [Fact]
    public Task A_click_on_a_word_in_the_separate_window_explains_it() => Run(() =>
    {
        var help = new FakeHelp();
        var window = new TextWindow(last: null, new PixelRect(0, 0, 400, 100), help);
        var place = new PixelRect(0, 0, 200, 20);
        var original = LineGrouper.Group([new TextLine("The guard at the gate", place)]).Single();
        window.Show();
        window.Update([new TranslatedBlock(original, "Strażnik przy bramie", place, 14, default, IsPlain: false)]);
        window.UpdateLayout();
        var source = window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == original.Text);
        var start = window.Position;

        foreach (var letter in new[] { 17, 20 })
        {
            var bounds = source.TextLayout.HitTestTextPosition(letter);
            window.MouseDown(source.TranslatePoint(bounds.Center, window)!.Value, MouseButton.Left);
            window.MouseUp(source.TranslatePoint(bounds.Center, window)!.Value, MouseButton.Left);
        }

        Assert.Equal(["gate", "gate"], help.Asked);
        Assert.Equal(start, window.Position);
        var meaning = window.GetVisualDescendants().OfType<MeaningLine>().Single();
        Assert.Contains(meaning.GetVisualDescendants().OfType<TextBlock>(), text => text.Inlines?.Count == 3);

        window.UpdateLayout();
        var button = meaning.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "SpeakButton");
        window.MouseDown(button.TranslatePoint(new Point(16, 16), window)!.Value, MouseButton.Left);
        window.MouseUp(button.TranslatePoint(new Point(16, 16), window)!.Value, MouseButton.Left);
        Assert.Equal("gate", help.Spoken);

        meaning.MoreButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Save(window, "text-word");

        window.Close();
        Assert.Null(help.Spoken);
    });

    [Fact]
    public Task A_word_of_the_original_is_marked_in_the_translation() => Run(async () =>
    {
        const string original = "The guard at the gate will not let you pass without a letter.";
        const string translation = "Stoi bramie strażnik i nie przepuści cię bez listu.";
        var picture = new ImageFrame(new byte[800 * 400 * 4], 800, 400, 800 * 4);
        var place = new PixelRect(20, 20, 520, 24);
        var block = new TranslatedBlock(
            LineGrouper.Group([new TextLine(original, place)]).Single(), translation, place, 18,
            new TextColors(Background: new Rgb(239, 230, 208), Text: new Rgb(20, 20, 20)), IsPlain: true);
        var view = new SnapshotView(
            picture, 1, "EN → PL", [], isForLive: false,
            (_, _) => Task.FromResult<IReadOnlyList<TranslatedBlock>>([block]), new FakeHelp());
        var window = new Window { Content = view, Width = 800, Height = 400 };
        window.Show();
        await view.SelectAsync(new Target(new PixelRect(100, 40, 600, 120)));
        view.OpenEditor(block);
        window.UpdateLayout();

        await view.ExplainAsync(original, original.IndexOf("gate", StringComparison.Ordinal), 4);
        await Task.Delay(200);
        Save(window, "word");

        Assert.Equal("gate", view.EditorSource.SelectedText);
        Assert.Equal("bramie", view.EditorBox.SelectedText);

        view.Meaning.MoreButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        await Task.Delay(200);
        Save(window, "word-more");

        // Another word needs another explanation
        Assert.StartsWith("Tutaj „gate”", view.Meaning.MoreText.Text);
        await view.ExplainAsync(original, original.IndexOf("guard", StringComparison.Ordinal), 5);
        Assert.False(view.Meaning.More.IsVisible);
        window.Close();
    });

    [Fact]
    public Task A_pinned_translation_goes_where_the_user_drags_it() => Run(() =>
    {
        var picture = new WriteableBitmap(new PixelSize(200, 100), new Vector(96, 96));
        var window = new PinnedWindow(picture, new PixelRect(300, 200, 200, 100));
        window.Show();
        var start = window.Position;

        window.MouseDown(new Point(60, 60), MouseButton.Left);
        window.MouseMove(new Point(160, 40), RawInputModifiers.LeftMouseButton);

        // Until the end only its picture moves
        Assert.Equal(start, window.Position);
        window.MouseUp(new Point(160, 40), MouseButton.Left);
        Assert.Equal(start + new PixelVector(100, -20), window.Position);
        Assert.Equal(1, window.Opacity);
        window.Close();
    });

    private static void Save(Window window, string name)
    {
        if (Pictures is null) return;
        Directory.CreateDirectory(Pictures);
        window.CaptureRenderedFrame()?.Save(Path.Combine(Pictures, name + ".png"), PngBitmapEncoderOptions.Default);
    }

    private static Task Run(Func<Task> test) =>
        Session.Dispatch(async () =>
        {
            await test();
            return true;
        }, TestContext.Current.CancellationToken);

    private static Task Run(Action test) => Session.Dispatch(test, TestContext.Current.CancellationToken);

    private string PathOf(string file) => Path.Combine(_folder, file);

    private sealed class FakeHelp : IWordHelp
    {
        public List<string> Asked { get; } = [];

        public string? Spoken { get; private set; }

        public Task<WordMeaning?> ExplainAsync(string text, int start, int length, CancellationToken cancellationToken)
        {
            Asked.Add(text.Substring(start, length));
            return Task.FromResult<WordMeaning?>(new WordMeaning("bramie", 5, "brama"));
        }

        public bool CanTellMore => true;

        public Task<string> TellMoreAsync(string text, string part, CancellationToken cancellationToken) =>
            Task.FromResult($"Tutaj „{part}” to brama miasta. Strażnik przepuszcza przez nią tylko tych, którzy mają list.");

        public Task<bool> CanSpeakAsync() => Task.FromResult(true);

        public void Speak(string text) => Spoken = text;

        public void Stop() => Spoken = null;
    }

    private static class TestApp
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder
            .Configure(() => new LinuxApp(commands: null!, firstCommand: ""))
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
