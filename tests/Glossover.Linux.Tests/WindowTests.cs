using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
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

/// <summary>Opens windows without a screen.</summary>
public sealed class WindowTests : IDisposable
{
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
            "text" => new TextWindow(last: null, new PixelRect(0, 0, 400, 100), NoMeaning),
            _ => new LiveBar(),
        };
        window.Show();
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
        var asked = new List<string>();
        var window = new TextWindow(last: null, new PixelRect(0, 0, 400, 100), (text, start, length, _) =>
        {
            asked.Add(text.Substring(start, length));
            return Task.FromResult<WordMeaning?>(new WordMeaning("bramie", 0, "brama"));
        });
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

        Assert.Equal(["gate", "gate"], asked);
        Assert.Equal(start, window.Position);
        Assert.Contains(window.GetVisualDescendants().OfType<MeaningText>(), text => text is { IsVisible: true, Inlines.Count: 3 });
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

    private static Task<WordMeaning?> NoMeaning(string text, int start, int length, CancellationToken token) =>
        Task.FromResult<WordMeaning?>(null);

    private static Task Run(Action test) => Session.Dispatch(test, TestContext.Current.CancellationToken);

    private string PathOf(string file) => Path.Combine(_folder, file);

    private static class TestApp
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder
            .Configure(() => new LinuxApp(commands: null!, firstCommand: ""))
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
