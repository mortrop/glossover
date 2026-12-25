using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;

namespace Glossover.Core.Live;

/// <summary>
/// Follows a part of the screen and keeps its translation up to date. It reads only the
/// places that have changed, and rests between readings in proportion to their cost.
/// <see cref="Glance"/> can be called while <see cref="Process"/> is running on another thread,
/// so translations move with their texts all the time.
/// </summary>
public sealed class LiveTranslator(TimeProvider clock)
{
    private const int ReadingMargin = 32;
    private const int LargeArea = 1_000_000;
    private const int MaxSearches = 3;
    private const int MaxFamiliar = 500;
    private const double CoveredShare = 0.7;
    private const double OverlappingShare = 0.5;
    private const double RivalShare = 0.3;

    // Letters of a dialogue appear faster than that
    private static readonly TimeSpan TimeToConfirm = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ShortestCalmRest = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan LongestRest = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan TimeBetweenFullReadings = TimeSpan.FromSeconds(5);

    private readonly Lock _lock = new();
    private readonly List<TrackedText> _texts = [];

    // Texts that were confirmed before, so they do not have to wait when they come back
    private readonly HashSet<string> _familiar = [];

    // The frame as it was when each part of it was last read
    private ImageFrame? _known;
    private long _shownAt;
    private long _readAt;
    private long _fullyReadAt;
    private TimeSpan _cost;
    private bool _isRough;
    private bool _isBusy;
    private int _generation;

    /// <summary>What should be on the screen now. A new list whenever it changes.</summary>
    public IReadOnlyList<TranslatedBlock> Visible { get; private set; } = [];

    /// <summary>Some translation has moved in the last frame, so the next one should be taken soon.</summary>
    public bool IsMoving { get; private set; }

    /// <summary>
    /// A quick look without any models. Moves translations with their texts and hides those
    /// whose original is gone. Returns true when it is time to call <see cref="Process"/>.
    /// </summary>
    public bool Glance(ImageFrame frame)
    {
        lock (_lock)
        {
            if (_known is null || (_known.Width, _known.Height) != (frame.Width, frame.Height))
            {
                Forget();
                return !_isBusy;
            }

            var areas = FrameDiff.ChangedAreas(_known, frame);
            var isUrgent = Follow(frame, areas) | Confirm(frame);

            // The picture has stopped, so the last reading was right
            if (areas.Count == 0 && !_isBusy) _texts.RemoveAll(text => text.IsMissed && !text.IsUnchanged(frame));

            UpdateVisible();
            if (_isBusy) return false;
            if (_texts.Exists(IsWaiting)) return true;
            if (areas.Count == 0 && !_isRough) return false;

            var rest = _cost * 2;
            if (!isUrgent && Visible.Count > 0 && areas.Count > 0)
                rest = _cost * 6 > ShortestCalmRest ? _cost * 6 : ShortestCalmRest;
            return clock.GetElapsedTime(_readAt) >= (rest < LongestRest ? rest : LongestRest);
        }
    }

    /// <summary>Reads and translates what has changed. Calls block.</summary>
    /// <param name="frame">The frame given to <see cref="Glance"/> before. It must not change while this runs.</param>
    /// <param name="reader">Finds texts.</param>
    /// <param name="translator">Translates them.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public void Process(
        ImageFrame frame, ITextReader reader, ITranslator translator, CancellationToken cancellationToken = default)
    {
        int generation;
        lock (_lock)
        {
            generation = _generation;
            _isBusy = true;
        }

        try
        {
            var pictures = new PictureTranslator(reader, translator);
            if (Read(frame, pictures, generation, cancellationToken))
                Translate(frame, pictures, generation, cancellationToken);
        }
        finally
        {
            lock (_lock) _isBusy = false;
        }
    }

    /// <summary>Forgets everything, for example after the language has changed.</summary>
    public void Reset()
    {
        lock (_lock) Forget();
    }

    private static bool IsWaiting(TrackedText text) => text is { IsConfirmed: true, IsTranslated: false };

    private static bool Touches(List<PixelRect> areas, PixelRect place) =>
        areas.Exists(area => !area.Intersect(place).IsEmpty);

    private void Forget()
    {
        _generation++;
        _known = null;
        _texts.Clear();
        _familiar.Clear();
        UpdateVisible();
    }

    // Returns true when some text was lost
    private bool Follow(ImageFrame frame, List<PixelRect> areas)
    {
        IsMoving = false;
        var isAnyLost = false;
        var moves = new List<(int X, int Y)>();
        var searches = MaxSearches;
        foreach (var text in _texts.Where(text => text.HasMoved || Touches(areas, text.Block.Bounds)))
        {
            if (text.IsAt(frame))
            {
                text.CheckBackground(frame);
                continue;
            }

            if (text.Follow(frame, moves, canSearch: searches > 0))
            {
                IsMoving = true;
                continue;
            }

            searches--;
            isAnyLost = true;

            // Over a moving picture this can be a false alarm, so there a reading decides
            if ((text.IsPlain || text.HasMoved) && !text.CanBeAt(frame)) text.Doubt();
        }

        return isAnyLost;
    }

    // Returns true when some text is still not certain
    private bool Confirm(ImageFrame frame)
    {
        var uncertain = _texts.Where(text => !text.IsConfirmed).ToList();
        if (uncertain.Count == 0) return false;
        if (clock.GetElapsedTime(_shownAt) < TimeToConfirm) return true;

        var confirmed = uncertain.Where(text => text.TryConfirm(frame)).ToList();
        if (confirmed.Count > 0) RemoveOverlapping();
        return confirmed.Count < uncertain.Count;
    }

    // Returns false when the result is not needed any more
    private bool Read(ImageFrame frame, PictureTranslator pictures, int generation, CancellationToken cancellationToken)
    {
        List<PixelRect> areas;
        List<(TrackedText Text, TextBlock Block)> certain;
        bool isFull;
        var start = clock.GetTimestamp();
        lock (_lock)
        {
            if (generation != _generation) return false;
            _texts.ForEach(text => text.StartReading());

            // Texts that are ready to be translated should not wait for another reading
            if (_texts.Exists(IsWaiting)) return true;
            if (_known is null)
            {
                _known = frame.Crop(frame.Bounds);
                areas = [frame.Bounds];
                isFull = false;
            }
            else
            {
                areas = FrameDiff.ChangedAreas(_known, frame);
                isFull = _isRough && (areas.Count == 0 || clock.GetElapsedTime(_fullyReadAt) > TimeBetweenFullReadings);
                areas = isFull ? [frame.Bounds] : Extend(areas, frame.Bounds);
            }

            if (areas.Count == 0) return true;
            _shownAt = start;
            certain = [.. _texts
                .Where(text => text.IsConfirmed && !(isFull && text.IsRough) && text.IsUnchanged(frame) && !text.HasGrown(frame))
                .Select(text => (text, text.Block))];
        }

        var kept = new HashSet<TrackedText>();
        var found = new List<TextBlock>();

        // Finding small letters on a large screen takes long, so they are read later
        var isQuick = !isFull && areas.Exists(area => area.Width * area.Height > LargeArea);
        foreach (var area in areas)
        {
            found.AddRange(pictures.Read(frame, area, isQuick, lines => SkipCertain(lines, certain, kept), cancellationToken));
        }

        lock (_lock)
        {
            if (generation != _generation) return false;
            _isRough = isQuick || (_isRough && !isFull);
            Match(found, areas, frame, isQuick, kept);
            areas.ForEach(area => frame.CopyTo(_known, area));

            _readAt = clock.GetTimestamp();
            if (isFull) _fullyReadAt = _readAt;
            _cost = clock.GetElapsedTime(start);
            UpdateVisible();
            return true;
        }
    }

    // Texts that look the same as before are not read again
    private static List<PixelRect> SkipCertain(
        IReadOnlyList<PixelRect> lines, List<(TrackedText Text, TextBlock Block)> certain, HashSet<TrackedText> kept)
    {
        var places = certain.ConvertAll(item =>
        {
            var margin = (int)(item.Block.LineHeight / 2);
            return item.Block.Bounds.Inflate(margin, margin);
        });
        bool IsCovered(PixelRect line, PixelRect place)
        {
            var common = line.Intersect(place);
            return (double)common.Width * common.Height >= CoveredShare * line.Width * line.Height;
        }

        certain.ForEach(item => kept.Add(item.Text));
        return [.. lines.Where(line => !places.Exists(place => IsCovered(line, place)))];
    }

    // Large texts first, a few at a time, so that something is on the screen soon
    private void Translate(ImageFrame frame, PictureTranslator pictures, int generation, CancellationToken cancellationToken)
    {
        List<TrackedText> waiting;
        List<double> sizes;
        lock (_lock)
        {
            sizes = [.. Visible.Select(block => block.FontSize).Distinct()];
            waiting = [.. _texts.Where(IsWaiting).OrderByDescending(text => text.Block.LineHeight)];
            foreach (var text in waiting) Remember(text.Block.Text);
        }

        var blocks = waiting.ConvertAll(text => text.BlockInReading);
        var done = 0;
        foreach (var part in pictures.TranslateInParts(frame, blocks, sizes, cancellationToken))
        {
            lock (_lock)
            {
                if (generation != _generation) return;
                foreach (var translation in part) waiting[done++].SetTranslation(translation);
                RemoveOverlapping();
                UpdateVisible();
            }
        }
    }

    private void Remember(string text)
    {
        if (_familiar.Count >= MaxFamiliar) _familiar.Clear();
        _familiar.Add(text);
    }

    // Adds a margin and whole texts, so that nothing is cut in half, and joins what overlaps
    private List<PixelRect> Extend(List<PixelRect> areas, PixelRect limit)
    {
        var result = new List<PixelRect>();
        foreach (var changed in areas)
        {
            var area = changed.Inflate(ReadingMargin, ReadingMargin).Intersect(limit);
            for (var previous = default(PixelRect); area != previous;)
            {
                previous = area;
                foreach (var text in _texts)
                {
                    var place = text.Block.Bounds.Intersect(limit);
                    if (!area.Intersect(place).IsEmpty) area = area.Union(place);
                }

                foreach (var other in result.Where(other => !other.Intersect(area).IsEmpty).ToList())
                {
                    area = area.Union(other);
                    result.Remove(other);
                }
            }

            result.Add(area);
        }

        return result;
    }

    private void Match(List<TextBlock> blocks, List<PixelRect> areas, ImageFrame frame, bool isRough, HashSet<TrackedText> kept)
    {
        var expected = new List<TrackedText>();
        foreach (var text in _texts.Where(text => Touches(areas, text.BlockInReading.Bounds)))
        {
            if (kept.Contains(text)) text.Found();
            else expected.Add(text);
        }

        // Texts at their old places first, because some words can be on the screen many times
        var added = new List<TrackedText>();
        var moved = new List<TextBlock>();
        var changed = new HashSet<TrackedText>();
        foreach (var block in blocks)
        {
            var known = expected.Find(text => TextSimilarity.AreSame(text.BlockInReading, block));
            if (known is null)
            {
                moved.Add(block);
                continue;
            }

            expected.Remove(known);
            known.Found(block, frame, isRough);
        }

        foreach (var block in moved)
        {
            var known = expected
                .Where(text => TextSimilarity.AreSame(text.Block.Text, block.Text))
                .MinBy(text => Math.Abs(text.BlockInReading.Bounds.X - block.Bounds.X)
                    + Math.Abs(text.BlockInReading.Bounds.Y - block.Bounds.Y));
            if (known is null)
            {
                Add(block);
                continue;
            }

            expected.Remove(known);
            known.Found(block, frame, isRough);
        }

        foreach (var text in expected)
        {
            if (!changed.Contains(text) && IsStillThere(text)) text.Keep();
            else if (text.Missed()) _texts.Remove(text);
        }

        _texts.AddRange(added);
        RemoveOverlapping();

        // A quick reading can be wrong, so a full one does not have to agree with it
        bool IsStillThere(TrackedText text) => text.IsConfirmed && (isRough || !text.IsRough) && text.IsInReading(frame);

        // What is on the screen stays there, unless its letters have really changed
        void Add(TextBlock block)
        {
            var isConfirmed = _familiar.Contains(block.Text);
            var rivals = _texts.FindAll(text => Overlap(text.BlockInReading, block) > RivalShare && IsStillThere(text));
            foreach (var text in rivals.Where(text => !text.HasChangedInReading(frame, block.Text)))
            {
                if (!text.IsBeatenBy(block.Text))
                {
                    _isRough = true;
                    return;
                }

                isConfirmed = true;
            }

            var result = new TrackedText(block, frame, isRough, isConfirmed);
            rivals.ForEach(result.Replace);
            changed.UnionWith(rivals);
            added.Add(result);
        }
    }

    // The same line can be found once whole and once in parts. The whole one is better.
    private void RemoveOverlapping()
    {
        var best = new List<TrackedText>();
        foreach (var text in _texts
            .Where(text => text.IsConfirmed)
            .OrderBy(text => text.IsMissed)
            .ThenByDescending(text => text.Block.Text.Length))
        {
            // The old translation stays until the new one is ready
            var isNeeded = text.Translation is not null;
            if (best.Exists(other => (other.IsTranslated || !isNeeded) && Overlap(text.Block, other.Block) > OverlappingShare))
                _texts.Remove(text);
            else best.Add(text);
        }
    }

    // Compares lines, because short ones leave a place for other texts next to them
    private static double Overlap(TextBlock a, TextBlock b)
    {
        static int Size(PixelRect area) => area.Width * area.Height;
        var common = a.Lines.Sum(line => b.Lines.Sum(other => Size(line.Bounds.Intersect(other.Bounds))));
        return (double)common / Math.Max(1, Math.Min(
            a.Lines.Sum(line => Size(line.Bounds)), b.Lines.Sum(line => Size(line.Bounds))));
    }

    private void UpdateVisible()
    {
        var visible = _texts
            .Where(text => text is { IsConfirmed: true, Translation: not null })
            .Select(text => text.Translation!)
            .ToList();
        if (!visible.SequenceEqual(Visible, ReferenceEqualityComparer.Instance)) Visible = visible;
    }
}
