using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;

namespace Glossover.Core.Live;

/// <summary>
/// One text on the screen. It counts as settled after two readings in a row, because
/// subtitles fade in and game dialogues appear letter by letter.
/// </summary>
internal sealed class TrackedText
{
    private const int LetterTolerance = 48;
    private const double MaxChangedLetters = 0.12;

    private readonly Rgb _color;
    private int _seen = 1;
    private int _missed;

    public TrackedText(TextBlock block, ImageFrame frame)
    {
        Block = block;
        var colors = TextColors.Sample(frame, block.Bounds);
        _color = colors.Text;
        IsPlain = colors.IsPlain(frame, block.Bounds);
    }

    public TextBlock Block { get; }

    public bool IsPlain { get; }

    /// <summary>Null when there is nothing to show, for example for a name.</summary>
    public TranslatedBlock? Translation { get; private set; }

    public bool IsTranslated { get; private set; }

    public bool IsConfirmed => _seen >= 2;

    public bool IsSettled => IsConfirmed && _missed == 0;

    /// <summary>The place where more of this text could appear: to the right and below.</summary>
    public PixelRect Surroundings
    {
        get
        {
            var line = (int)Math.Ceiling(Block.LineHeight);
            return Block.Bounds with
            {
                Width = Block.Bounds.Width + 3 * line,
                Height = Block.Bounds.Height + 3 * line / 2,
            };
        }
    }

    public void SetTranslation(TranslatedBlock? translation)
    {
        Translation = translation;
        IsTranslated = true;
    }

    public void Found()
    {
        _seen++;
        _missed = 0;
    }

    /// <summary>Returns true when the text is gone for good.</summary>
    public bool Missed() => !IsConfirmed || ++_missed >= 2;

    /// <summary>The picture did not change since the last reading, so its result is final.</summary>
    /// <returns>True when the text is gone for good.</returns>
    public bool Settle()
    {
        _seen = 2;
        return _missed > 0;
    }

    /// <summary>Hides the translation until the text is found again.</summary>
    public void Doubt() => _seen = 0;

    /// <summary>
    /// True for a settled text on one colour with the same pixels as before. Over a moving
    /// picture letters can disappear without a clear trace, so there it is never certain.
    /// </summary>
    public bool IsUnchanged(ImageFrame before, ImageFrame after) =>
        IsConfirmed && IsPlain && !HasChanged(before, after);

    /// <summary>
    /// Compares only the pixels in the colour of the letters, because behind subtitles
    /// the picture changes all the time.
    /// </summary>
    public bool HasChanged(ImageFrame before, ImageFrame after)
    {
        var area = Block.Bounds;
        int count = 0, changed = 0;
        for (var y = area.Y; y < area.Bottom; y++)
        {
            for (var x = area.X; x < area.Right; x++)
            {
                var was = before[x, y].DistanceTo(_color) < LetterTolerance;
                var now = after[x, y].DistanceTo(_color) < LetterTolerance;
                if (was) count++;
                if (was != now) changed++;
            }
        }

        return changed > count * MaxChangedLetters;
    }
}
