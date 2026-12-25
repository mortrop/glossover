using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;

namespace Glossover.Core.Live;

/// <summary>
/// One text on the screen. It is confirmed when it stays the same for a moment, because
/// subtitles fade in and game dialogues appear letter by letter.
/// </summary>
internal sealed class TrackedText
{
    private const int MaxBackgroundChanges = 2;
    private const int LetterTolerance = 48;
    private const int MostDoubts = 4;

    private TextColors _colors;
    private LetterMap _letters;
    private int _letterPixels;
    private int _backgroundChanges;
    private int _missed;

    // Another way to read the same letters, and how many times in a row it was found
    private string _rival = "";
    private int _rivalCount;
    private int _doubts = 1;

    public TrackedText(TextBlock block, ImageFrame frame, bool isRough, bool isConfirmed)
    {
        IsRough = isRough;
        IsConfirmed = isConfirmed;
        Learn(block, frame);
    }

    /// <summary>The text and the place where it is now.</summary>
    public TextBlock Block { get; private set; }

    /// <summary>The text and the place where it was in the frame that is being read.</summary>
    public TextBlock BlockInReading { get; private set; }

    public bool IsPlain { get; private set; }

    /// <summary>Null when there is nothing to show, for example for a name.</summary>
    public TranslatedBlock? Translation { get; private set; }

    public bool IsTranslated { get; private set; }

    public bool IsConfirmed { get; private set; }

    /// <summary>Read quickly, so a few letters can be wrong.</summary>
    public bool IsRough { get; private set; }

    public bool HasMoved { get; private set; }

    /// <summary>The last reading did not find it.</summary>
    public bool IsMissed => _missed > 0;

    /// <summary>The place where more of this text could appear: to the right and below.</summary>
    private static PixelRect Surroundings(TextBlock block)
    {
        var line = (int)Math.Ceiling(block.LineHeight);
        return block.Bounds with
        {
            Width = block.Bounds.Width + 3 * line,
            Height = block.Bounds.Height + 3 * line / 2,
        };
    }

    public void StartReading() => BlockInReading = Block;

    /// <summary>Uses a translation of <see cref="BlockInReading"/>. It may have moved since then.</summary>
    public void SetTranslation(TranslatedBlock? translation)
    {
        IsTranslated = true;
        Translation = translation?.Offset(
            Block.Bounds.X - BlockInReading.Bounds.X, Block.Bounds.Y - BlockInReading.Bounds.Y);
        if (Translation is not null && !IsPlain) Translation = Translation with { IsPlain = false };
    }

    /// <summary>The same text was read again.</summary>
    public void Found()
    {
        Keep();
        _rivalCount = 0;
    }

    /// <summary>Its letters are still there, although the last reading did not understand them.</summary>
    public void Keep()
    {
        IsConfirmed = true;
        _missed = 0;
    }

    /// <summary>
    /// The same letters were read in another way. Over a moving picture every reading can be
    /// different, so only a result that repeats is better than what is on the screen.
    /// </summary>
    public bool IsBeatenBy(string text)
    {
        _rivalCount = TextSimilarity.AreSame(_rival, text) ? _rivalCount + 1 : 1;
        _rival = text;
        return _rivalCount > _doubts;
    }

    /// <summary>Makes it harder to change, so that two results cannot take turns.</summary>
    public void Replace(TrackedText other) => _doubts = Math.Max(_doubts, Math.Min(MostDoubts, other._doubts * 2));

    /// <summary>The same text was read again, but its letters look different or are in another place.</summary>
    public void Found(TextBlock block, ImageFrame frame, bool isRough)
    {
        Found();
        var place = BlockInReading;
        int x = block.Bounds.X - place.Bounds.X, y = block.Bounds.Y - place.Bounds.Y;
        if (Math.Max(Math.Abs(x), Math.Abs(y)) > block.LineHeight / 2)
        {
            HasMoved = true;
            place = place.Offset(x, y);
        }

        if (IsRough && !isRough)
        {
            IsRough = false;

            // The place and the size of the letters are better known now too, but nobody
            // would see such a small correction, only that something has changed
            if (block.Text != place.Text || !IsClose(block.Bounds, place.Bounds, block.LineHeight / 4))
            {
                place = block;
                IsTranslated = false;
            }
        }

        // It can have moved since this frame was taken
        var (before, wasPlain) = (Block.Bounds, IsPlain);
        var current = place.Offset(before.X - BlockInReading.Bounds.X, before.Y - BlockInReading.Bounds.Y);
        Learn(place, frame);
        IsPlain &= wasPlain;
        Block = current;
        Translation = Translation?.Offset(current.Bounds.X - before.X, current.Bounds.Y - before.Y);
    }

    /// <summary>Returns true when the text is gone for good.</summary>
    public bool Missed() => !IsConfirmed || ++_missed >= 2;

    /// <summary>Hides the translation until the text is found again.</summary>
    public void Doubt() => IsConfirmed = false;

    /// <summary>Its letters are in the frame that is being read.</summary>
    public bool IsInReading(ImageFrame frame) =>
        _letters.CanBeAt(frame, BlockInReading.Bounds.X, BlockInReading.Bounds.Y);

    /// <summary>Tells whether another text read in this place is there because the picture has changed.</summary>
    public bool HasChangedInReading(ImageFrame frame, string text) =>
        (IsPlain && !_letters.IsUnchanged(frame, BlockInReading.Bounds.X, BlockInReading.Bounds.Y))
        || (text.Length > Block.Text.Length && HasGrown(frame, BlockInReading));

    /// <summary>More of the text has appeared next to it.</summary>
    public bool HasGrown(ImageFrame frame) => HasGrown(frame, Block);

    public bool IsAt(ImageFrame frame) => _letters.IsAt(frame, Block.Bounds.X, Block.Bounds.Y, HasMoved);

    /// <summary>Less certain than <see cref="IsAt"/>.</summary>
    public bool CanBeAt(ImageFrame frame) => _letters.CanBeAt(frame, Block.Bounds.X, Block.Bounds.Y);

    /// <summary>Every letter is the same, so there is no need to read it again.</summary>
    public bool IsUnchanged(ImageFrame frame) => _letters.IsUnchanged(frame, Block.Bounds.X, Block.Bounds.Y);

    /// <summary>Confirms the text if it has not changed since it was read and is not being written.</summary>
    public bool TryConfirm(ImageFrame frame)
    {
        if (IsAt(frame) && !HasGrown(frame)) IsConfirmed = true;
        return IsConfirmed;
    }

    /// <summary>Goes after the text. Returns false when it cannot be found nearby.</summary>
    /// <param name="frame">Where to look.</param>
    /// <param name="moves">Moves of other texts, tried first. A new one is added.</param>
    /// <param name="canSearch">Whether to look at every place around. This takes a few milliseconds.</param>
    public bool Follow(ImageFrame frame, List<(int X, int Y)> moves, bool canSearch)
    {
        int x = Block.Bounds.X, y = Block.Bounds.Y;
        (int X, int Y)? found = null;
        foreach (var move in moves)
        {
            found = _letters.TryMove(frame, x, y, move);
            if (found is not null) break;
        }

        if (found is null && canSearch) found = _letters.FindMove(frame, x, y);
        if (found is not { } result) return false;

        if (!moves.Contains(result)) moves.Insert(0, result);
        Move(result.X, result.Y);
        return true;
    }

    /// <summary>Notices when the picture behind the letters changes. Then a cover would never fit.</summary>
    public void CheckBackground(ImageFrame frame)
    {
        if (!IsPlain || _colors.IsPlain(frame, Block.Bounds)) return;

        // A button under the mouse has another colour, but still one
        var colors = _colors with { Background = TextColors.Sample(frame, Block.Bounds).Background };
        _backgroundChanges++;
        if (_backgroundChanges <= MaxBackgroundChanges && colors.IsPlain(frame, Block.Bounds))
        {
            _colors = colors;
            if (Translation is not null) Translation = Translation with { Colors = colors };
            return;
        }

        IsPlain = false;
        if (Translation is not null) Translation = Translation with { IsPlain = false };
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(Block), nameof(BlockInReading), nameof(_letters))]
    private void Learn(TextBlock block, ImageFrame frame)
    {
        Block = BlockInReading = block;
        _colors = TextColors.Sample(frame, block.Bounds);
        _letters = new LetterMap(frame, block.Bounds, _colors.Text, block.LineHeight);
        IsPlain = _colors.IsPlain(frame, block.Bounds);
        _letterPixels = CountLetterPixels(frame, block);
    }

    private bool HasGrown(ImageFrame frame, TextBlock block) =>
        CountLetterPixels(frame, block) > _letterPixels + block.LineHeight * block.LineHeight / 30;

    private static bool IsClose(PixelRect a, PixelRect b, double distance) =>
        Math.Abs(a.X - b.X) <= distance && Math.Abs(a.Y - b.Y) <= distance
        && Math.Abs(a.Right - b.Right) <= distance && Math.Abs(a.Bottom - b.Bottom) <= distance;

    private void Move(int x, int y)
    {
        HasMoved = true;
        Block = Block.Offset(x, y);
        Translation = Translation?.Offset(x, y);
    }

    // Includes the place where more of the text could appear
    private int CountLetterPixels(ImageFrame frame, TextBlock block)
    {
        var area = Surroundings(block).Intersect(frame.Bounds);
        var count = 0;
        for (var y = area.Y; y < area.Bottom; y++)
        {
            for (var x = area.X; x < area.Right; x++)
            {
                if (frame[x, y].DistanceTo(_colors.Text) < LetterTolerance) count++;
            }
        }

        return count;
    }
}
