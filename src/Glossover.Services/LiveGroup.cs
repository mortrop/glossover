using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.Services;

/// <summary>The live translation of one place on the screen.</summary>
public interface ILiveView
{
    event EventHandler? Closed;

    /// <summary>The user wants to switch between the translation and the original.</summary>
    event Action? OriginalRequested;

    /// <summary>The user wants to translate one more place at the same time.</summary>
    event Action? AddRequested;

    /// <summary>The user wants to read the translations in a separate window, or over the text again.</summary>
    event Action? WindowRequested;

    /// <summary>The user wants the translation to start by itself in this program, or not any more.</summary>
    event Action<bool>? RememberChanged;

    /// <summary>Raised with the translations that have just appeared.</summary>
    event Action<IEnumerable<TranslatedBlock>>? Translated;

    /// <summary>Raised when <see cref="Shown"/> has changed.</summary>
    event Action? ShownChanged;

    /// <summary>All the current translations.</summary>
    IReadOnlyList<TranslatedBlock> Shown { get; }

    Target Target { get; }

    /// <summary>Whether it translates a whole window or screen, so nothing can be added to it.</summary>
    bool IsWhole { get; }

    /// <summary>How the translations look.</summary>
    TextLook Look { get; set; }

    /// <summary>Hides the translation and stops reading for a while.</summary>
    bool IsPaused { get; set; }

    /// <summary>The user wants to see the screen without the translation. Nothing is read then.</summary>
    bool ShowsOriginal { get; set; }

    /// <summary>The translations are in a separate window, so nothing lies over the text.</summary>
    bool IsInWindow { get; set; }

    void Show();

    void Close();

    /// <summary>Translates everything again, for example into another language.</summary>
    void Restart();

    /// <summary>Shows the keys that stop the translation or hide it.</summary>
    void ShowShortcuts(string? stop, string? original);

    /// <summary>Lets the user remember the translated program.</summary>
    void ShowApp(string name, bool isRemembered);

    /// <summary>Lets the user choose one more place, or not.</summary>
    void ShowAdd(bool canAdd);

    /// <summary>Leaves only the button that stops the translation of this place.</summary>
    void ShowOnlyStop();
}

/// <summary>
/// Live translations of several places at the same time, for example of a dialogue and a list of
/// tasks. The first one has the bar that controls all of them, and closing it closes the others.
/// </summary>
public sealed class LiveGroup
{
    private const int MaxPlaces = 5;
    private const double OverlappingShare = 0.2;

    private readonly List<ILiveView> _views;

    public LiveGroup(IReadOnlyList<Target> places, Func<Target, ILiveView> create)
    {
        _views = [.. places.Take(MaxPlaces).Select(create)];
        foreach (var view in _views)
        {
            view.Closed += (_, _) => OnClosed(view);
            view.Translated += blocks => Translated?.Invoke(blocks);
            view.ShownChanged += () => ShownChanged?.Invoke();
        }

        First.OriginalRequested += () => ShowsOriginal = !ShowsOriginal;
        First.WindowRequested += () => WindowRequested?.Invoke();
        First.AddRequested += () => AddRequested?.Invoke();
        First.RememberChanged += isRemembered => RememberChanged?.Invoke(isRemembered);
        foreach (var view in _views.Skip(1)) view.ShowOnlyStop();
        ShowAdd();
    }

    /// <summary>Raised once, when nothing is translated any more.</summary>
    public event Action? Closed;

    /// <inheritdoc cref="ILiveView.AddRequested"/>
    public event Action? AddRequested;

    /// <inheritdoc cref="ILiveView.WindowRequested"/>
    public event Action? WindowRequested;

    /// <inheritdoc cref="ILiveView.RememberChanged"/>
    public event Action<bool>? RememberChanged;

    /// <summary>The user has closed one of the places, and the others are still translated.</summary>
    public event Action? PlaceRemoved;

    /// <inheritdoc cref="ILiveView.Translated"/>
    public event Action<IEnumerable<TranslatedBlock>>? Translated;

    /// <inheritdoc cref="ILiveView.ShownChanged"/>
    public event Action? ShownChanged;

    /// <summary>All the current translations, place by place, from the top.</summary>
    public IEnumerable<TranslatedBlock> Shown =>
        _views.SelectMany(view => view.Shown.OrderBy(block => block.Source.Bounds.Y));

    public IReadOnlyList<Target> Places => [.. _views.Select(view => view.Target)];

    /// <inheritdoc cref="ILiveView.IsPaused"/>
    public bool IsPaused
    {
        set => _views.ForEach(view => view.IsPaused = value);
    }

    /// <inheritdoc cref="ILiveView.ShowsOriginal"/>
    public bool ShowsOriginal
    {
        get => First.ShowsOriginal;

        // The original is not covered when the translations are in a window
        set => _views.ForEach(view => view.ShowsOriginal = value && !view.IsInWindow);
    }

    /// <inheritdoc cref="ILiveView.IsInWindow"/>
    public bool IsInWindow
    {
        set
        {
            if (value) ShowsOriginal = false;
            _views.ForEach(view => view.IsInWindow = value);
        }
    }

    /// <inheritdoc cref="ILiveView.Look"/>
    public TextLook Look
    {
        set => _views.ForEach(view => view.Look = value);
    }

    private ILiveView First => _views[0];

    /// <summary>
    /// Adds a place to those that are translated already. It takes the place of those that it
    /// overlaps, because their translations would cover each other.
    /// </summary>
    public static IReadOnlyList<Target> Add(IReadOnlyList<Target> places, Target added)
    {
        var before = places.TakeWhile(place => !Overlap(place, added)).ToList();
        return [.. before, added, .. places.Skip(before.Count).Where(place => !Overlap(place, added))];
    }

    public void Show() => _views.ForEach(view => view.Show());

    public void Close() => First.Close();

    /// <inheritdoc cref="ILiveView.Restart"/>
    public void Restart() => _views.ForEach(view => view.Restart());

    /// <inheritdoc cref="ILiveView.ShowShortcuts"/>
    public void ShowShortcuts(string? stop, string? original) => First.ShowShortcuts(stop, original);

    /// <inheritdoc cref="ILiveView.ShowApp"/>
    public void ShowApp(string name, bool isRemembered) => First.ShowApp(name, isRemembered);

    private static bool Overlap(Target one, Target other)
    {
        PixelRect a = one.CurrentArea, b = other.CurrentArea, common = a.Intersect(b);
        return !common.IsEmpty
            && Size(common) > OverlappingShare * Math.Min(Size(a), Size(b));
    }

    private static double Size(PixelRect area) => (double)area.Width * area.Height;

    private void ShowAdd() => First.ShowAdd(_views.Count < MaxPlaces && !_views.Exists(view => view.IsWhole));

    private void OnClosed(ILiveView view)
    {
        var isFirst = _views.Count > 0 && view == First;
        if (!_views.Remove(view)) return;
        if (!isFirst)
        {
            ShowAdd();
            ShownChanged?.Invoke();
            PlaceRemoved?.Invoke();
            return;
        }

        var others = _views.ToList();
        _views.Clear();
        others.ForEach(other => other.Close());
        Closed?.Invoke();
    }
}
