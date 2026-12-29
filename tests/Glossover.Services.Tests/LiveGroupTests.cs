using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Screen;
using Glossover.Core.Text;

namespace Glossover.Services.Tests;

public class LiveGroupTests
{
    private static readonly Target Dialogue = new(new PixelRect(100, 600, 800, 200));
    private static readonly Target Tasks = new(new PixelRect(1000, 100, 200, 400));

    private readonly List<View> _views = [];

    [Fact]
    public void Adding_a_place_keeps_the_others() =>
        Assert.Equal([Dialogue, Tasks], LiveGroup.Add([Dialogue], Tasks));

    [Fact]
    public void A_place_replaces_the_one_that_it_overlaps()
    {
        var larger = new Target(new PixelRect(90, 580, 830, 230));

        Assert.Equal([larger, Tasks], LiveGroup.Add([Dialogue, Tasks], larger));
    }

    [Fact]
    public void Places_can_touch()
    {
        var below = new Target(new PixelRect(100, 795, 800, 100));

        Assert.Equal([Dialogue, below], LiveGroup.Add([Dialogue], below));
    }

    [Fact]
    public void The_first_bar_controls_all_of_them()
    {
        var group = Create(Dialogue, Tasks);

        _views[0].PressOriginal();
        Assert.All(_views, view => Assert.True(view.ShowsOriginal));

        group.IsPaused = true;
        group.Look = TextLook.Original with { Size = 1.5 };
        Assert.All(_views, view => Assert.True(view.IsPaused));
        Assert.All(_views, view => Assert.Equal(1.5, view.Look.Size));
        Assert.Equal([false, true], _views.Select(view => view.HasOnlyStop));
    }

    [Fact]
    public void Closing_the_first_place_closes_all()
    {
        var group = Create(Dialogue, Tasks);
        var closed = 0;
        group.Closed += () => closed++;

        _views[0].Close();

        Assert.All(_views, view => Assert.True(view.IsClosed));
        Assert.Equal(1, closed);
    }

    [Fact]
    public void Closing_another_place_leaves_the_rest()
    {
        var group = Create(Dialogue, Tasks);
        bool isClosed = false, isRemoved = false;
        group.Closed += () => isClosed = true;
        group.PlaceRemoved += () => isRemoved = true;

        _views[1].Close();

        Assert.True(isRemoved);
        Assert.False(isClosed);
        Assert.False(_views[0].IsClosed);
        Assert.Equal([Dialogue], group.Places);
    }

    [Fact]
    public void Nothing_can_be_added_to_a_whole_window()
    {
        Create(Dialogue);
        Assert.True(_views[0].CanAdd);

        _views.Clear();
        Create(Dialogue with { Part = RelativeRect.Whole, Window = new Window() });
        Assert.False(_views[0].CanAdd);
    }

    [Fact]
    public void There_is_a_limit_of_places()
    {
        var group = Create([.. Enumerable.Range(0, 7).Select(i => new Target(new PixelRect(i * 100, 0, 90, 50)))]);

        Assert.Equal(5, group.Places.Count);
        Assert.False(_views[0].CanAdd);

        _views[4].Close();
        Assert.True(_views[0].CanAdd);
    }

    [Fact]
    public void In_a_window_nothing_covers_the_original()
    {
        var group = Create(Dialogue, Tasks);
        var requests = 0;
        group.WindowRequested += () => requests++;
        group.ShowsOriginal = true;

        _views[0].PressWindow();
        group.IsInWindow = true;
        Assert.Equal(1, requests);
        Assert.All(_views, view => Assert.True(view.IsInWindow));
        Assert.All(_views, view => Assert.False(view.ShowsOriginal));

        group.ShowsOriginal = true;
        Assert.All(_views, view => Assert.False(view.ShowsOriginal));
    }

    [Fact]
    public void Translations_of_all_places_are_read_from_the_top()
    {
        var group = Create(Dialogue, Tasks);
        IEnumerable<string> shown = [];
        group.ShownChanged += () => shown = [.. group.Shown.Select(block => block.Translation)];

        _views[1].Translate(("task 2", 50), ("task 1", 10));
        _views[0].Translate(("dialogue", 700));
        Assert.Equal(["dialogue", "task 1", "task 2"], shown);

        _views[1].Close();
        Assert.Equal(["dialogue"], shown);
    }

    private LiveGroup Create(params Target[] places) => new(places, place =>
    {
        _views.Add(new View(place));
        return _views[^1];
    });

    private sealed class Window : IAppWindow
    {
        public PixelRect Bounds => new(0, 0, 1280, 800);
        public bool IsOpen => true;
        public string? Program => "game";
        public string? ProgramName => "Game";
        public bool IsInView(PixelRect area) => true;
        public bool Equals(IAppWindow? other) => ReferenceEquals(this, other);
    }

    private sealed class View(Target target) : ILiveView
    {
        public event EventHandler? Closed;
        public event Action? OriginalRequested;
        public event Action? WindowRequested;
        public event Action? ShownChanged;
        public event Action? AddRequested { add { } remove { } }
        public event Action<bool>? RememberChanged { add { } remove { } }
        public event Action<IEnumerable<TranslatedBlock>>? Translated { add { } remove { } }

        public Target Target => target;
        public bool IsWhole => target.Window is not null && target.Part == RelativeRect.Whole;
        public TextLook Look { get; set; } = TextLook.Original;
        public bool IsPaused { get; set; }
        public bool ShowsOriginal { get; set; }
        public bool IsInWindow { get; set; }
        public IReadOnlyList<TranslatedBlock> Shown { get; private set; } = [];
        public bool IsClosed { get; private set; }
        public bool CanAdd { get; private set; }
        public bool HasOnlyStop { get; private set; }

        public void PressOriginal() => OriginalRequested?.Invoke();

        public void PressWindow() => WindowRequested?.Invoke();

        public void Translate(params (string Text, int Y)[] texts)
        {
            Shown = [.. texts.Select(text => new TranslatedBlock(
                new TextBlock(text.Text, new PixelRect(0, text.Y, 100, 20), []),
                text.Text, default, 16, default, IsPlain: true))];
            ShownChanged?.Invoke();
        }

        public void Close()
        {
            IsClosed = true;
            Closed?.Invoke(this, EventArgs.Empty);
        }

        public void ShowAdd(bool canAdd) => CanAdd = canAdd;
        public void ShowOnlyStop() => HasOnlyStop = true;
        public void Show() { }
        public void Restart() { }
        public void ShowShortcuts(string? stop, string? original) { }
        public void ShowApp(string name, bool isRemembered) { }
    }
}
