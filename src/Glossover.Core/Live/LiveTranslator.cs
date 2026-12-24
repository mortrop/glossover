using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;

namespace Glossover.Core.Live;

/// <summary>
/// Follows a part of the screen and keeps its translation up to date. It reads only the
/// places that have changed, and rests between readings in proportion to their cost.
/// </summary>
public sealed class LiveTranslator(TimeProvider clock)
{
    private const int ReadingMargin = 32;
    private const int LargeArea = 1_000_000;
    private static readonly TimeSpan LongestRest = TimeSpan.FromSeconds(1.5);

    private readonly List<TrackedText> _texts = [];

    // The frame as it was when each part of it was last read
    private ImageFrame? _known;
    private long _readAt;
    private TimeSpan _cost;

    /// <summary>What should be on the screen now. A new list whenever it changes.</summary>
    public IReadOnlyList<TranslatedBlock> Visible { get; private set; } = [];

    /// <summary>
    /// A quick look without any models. Hides translations whose original is gone.
    /// Returns true when it is time to call <see cref="Process"/>.
    /// </summary>
    public bool Glance(ImageFrame frame)
    {
        if (_known is null || (_known.Width, _known.Height) != (frame.Width, frame.Height))
        {
            Reset();
            return true;
        }

        var areas = FrameDiff.ChangedAreas(_known, frame);
        if (areas.Count == 0) return _texts.Any(text => !text.IsSettled);

        var isUrgent = _texts.Any(text => !text.IsSettled);
        foreach (var text in _texts.Where(text => Touches(areas, text.Block.Bounds)))
        {
            if (!text.HasChanged(_known, frame)) continue;
            isUrgent = true;

            // Over a moving picture this can be a false alarm, so there a reading decides
            if (text.IsPlain) text.Doubt();
        }

        UpdateVisible();
        var rest = _cost * (isUrgent || Visible.Count == 0 ? 4 : 8);
        return clock.GetElapsedTime(_readAt) >= (rest < LongestRest ? rest : LongestRest);
    }

    /// <summary>Reads and translates what has changed. Calls block.</summary>
    public void Process(
        ImageFrame frame, ITextReader reader, ITranslator translator, CancellationToken cancellationToken = default)
    {
        var start = clock.GetTimestamp();
        var pictures = new PictureTranslator(reader, translator);

        List<PixelRect> areas;
        var isFirst = _known is null;
        if (_known is null)
        {
            _known = frame.Crop(frame.Bounds);
            areas = [frame.Bounds];
        }
        else
        {
            areas = FrameDiff.ChangedAreas(_known, frame);
            _texts.RemoveAll(text => !Touches(areas, text.Surroundings) && text.Settle());
            areas = Extend(areas, frame.Bounds);
        }

        foreach (var area in areas)
        {
            // Behind a game or a video everything moves, so the whole screen is read again and again
            var isQuick = !isFirst && area.Width * area.Height > LargeArea;
            Match(pictures.Read(frame, area, isQuick), area, frame);
            frame.CopyTo(_known, area);
        }

        // Waiting for an online service does not tire the computer
        _cost = clock.GetElapsedTime(start);
        var added = _texts.Where(text => text is { IsConfirmed: true, IsTranslated: false }).ToList();
        var translations = pictures.Translate(frame, added.ConvertAll(text => text.Block), cancellationToken);
        foreach (var text in added)
            text.SetTranslation(translations.FirstOrDefault(t => ReferenceEquals(t.Source, text.Block)));

        UpdateVisible();
        _readAt = clock.GetTimestamp();
    }

    /// <summary>Forgets everything, for example after the language has changed.</summary>
    public void Reset()
    {
        _known = null;
        _texts.Clear();
        UpdateVisible();
    }

    private static bool Touches(List<PixelRect> areas, PixelRect place) =>
        areas.Exists(area => !area.Intersect(place).IsEmpty);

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
                    if (!area.Intersect(text.Block.Bounds).IsEmpty) area = area.Union(text.Block.Bounds);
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

    private void Match(List<TextBlock> blocks, PixelRect area, ImageFrame frame)
    {
        var expected = _texts.Where(text => !text.Block.Bounds.Intersect(area).IsEmpty).ToList();

        // Two readings of the same letters can differ a little when something moves next to
        // them. A text whose pixels are the same stays, unless more of it has appeared.
        foreach (var text in expected.Where(text => text.IsUnchanged(_known!, frame)).ToList())
        {
            var margin = (int)(text.Block.LineHeight / 2);
            var place = text.Block.Bounds.Inflate(margin, margin);
            var overlapping = blocks.Where(block => !block.Bounds.Intersect(text.Block.Bounds).IsEmpty).ToList();
            if (overlapping.Exists(block => block.Bounds.Intersect(place) != block.Bounds)) continue;

            text.Found();
            expected.Remove(text);
            blocks.RemoveAll(overlapping.Contains);
        }

        foreach (var block in blocks)
        {
            if (expected.Find(text => TextSimilarity.AreSame(text.Block, block)) is { } known)
            {
                known.Found();
                expected.Remove(known);
            }
            else
            {
                _texts.Add(new TrackedText(block, frame));
            }
        }

        foreach (var text in expected.Where(text => text.Missed())) _texts.Remove(text);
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
