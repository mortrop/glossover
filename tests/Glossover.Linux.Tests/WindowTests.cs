using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Glossover.Core.Translation
;
using Glossover.Linux.App;
using Glossover.Linux.App.Live;
using Glossover.Linux.App.Preferences;
using Glossover.Linux.App.Snapshot;
using Glossover.Linux.App.Tray;
using Glossover.Linux.App.Tutorial;
using Glossover.Linux.Shortcuts;
using Glossover.Services;
using PixelRect = Glossover.Core.Imaging.PixelRect;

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
            "text" => new TextWindow(last: null, new PixelRect(0, 0, 400, 100)),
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
