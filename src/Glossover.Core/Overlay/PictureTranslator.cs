using Glossover.Core.Imaging;
using Glossover.Core.Text;
using Glossover.Core.Translation;

namespace Glossover.Core.Overlay;

/// <summary>The whole way from a picture to translations ready to draw. Calls block.</summary>
public sealed class PictureTranslator(ITextReader reader, ITranslator translator)
{
    public IReadOnlyList<TranslatedBlock> Translate(
        ImageFrame frame, CancellationToken cancellationToken = default)
    {
        var blocks = Read(frame, frame.Bounds, isQuick: false, choose: null, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return [.. TranslateInParts(frame, blocks, cancellationToken: cancellationToken).SelectMany(part => part).OfType<TranslatedBlock>()];
    }

    /// <summary>Finds the texts that are worth translating.</summary>
    /// <param name="frame">The whole picture.</param>
    /// <param name="area">The part to read. Positions in the result refer to the whole picture.</param>
    /// <param name="isQuick">Save processor time, at the cost of the smallest letters.</param>
    /// <param name="choose">Gets the places of all lines and returns those that should be read.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public List<TextBlock> Read(
        ImageFrame frame,
        PixelRect area,
        bool isQuick,
        Func<IReadOnlyList<PixelRect>, List<PixelRect>>? choose = null,
        CancellationToken cancellationToken = default)
    {
        List<PixelRect> Choose(IReadOnlyList<PixelRect> places) =>
            choose!([.. places.Select(place => place.Offset(area.X, area.Y))])
                .ConvertAll(place => place.Offset(-area.X, -area.Y));

        var lines = reader
            .Read(area == frame.Bounds ? frame : frame.Crop(area), isQuick, choose is null ? null : Choose, cancellationToken)
            .AsParallel().AsOrdered()
            .Select(line => line with { Bounds = line.Bounds.Offset(area.X, area.Y) })
            .Select(line => line with { IsBold = LetterStrokes.IsBold(frame, line) })
            .ToList();
        return [.. LineGrouper.Group(lines).Where(block => TextFilter.IsWorthTranslating(block.Text))];
    }

    /// <summary>
    /// Translates texts found in this frame, a few at a time if the translator prefers it.
    /// Gives null for a text that stays the same.
    /// </summary>
    /// <param name="frame">The whole picture.</param>
    /// <param name="blocks">Texts to translate.</param>
    /// <param name="sizesInUse">Sizes of letters already on the screen. New texts take them over if they are similar.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public IEnumerable<IReadOnlyList<TranslatedBlock?>> TranslateInParts(
        ImageFrame frame,
        List<TextBlock> blocks,
        IReadOnlyCollection<double>? sizesInUse = null,
        CancellationToken cancellationToken = default)
    {
        var colors = blocks.ConvertAll(block => TextColors.SampleForCover(frame, block.Bounds));
        var sizes = FontSizes.Even([.. blocks.Zip(colors, (block, color) => FontSizes.Estimate(frame, block, color))], sizesInUse);

        foreach (var part in Enumerable.Range(0, blocks.Count).Chunk(Math.Min(translator.BatchSize, Math.Max(1, blocks.Count))))
        {
            var translations = translator.Translate([.. part.Select(i => blocks[i].Text)], cancellationToken);
            yield return [.. part.Zip(translations, (i, text) => Create(frame, blocks[i], text.Trim(), sizes[i], colors[i]))];
        }
    }

    private static TranslatedBlock? Create(
        ImageFrame frame, TextBlock block, string translation, double size, TextColors colors)
    {
        if (translation.Length == 0 || translation == block.Text) return null;

        PixelRect Grow(PixelRect area, bool toLeft, int limit) =>
            FreeSpace.Grow(frame, area, colors.Background, toLeft, limit, (int)(block.LineHeight / 3), block.IsVertical);

        // Columns are narrow, so a translation in lines needs the space on both sides
        var area = block.IsVertical
            ? Grow(Grow(block.Bounds, toLeft: true, block.Bounds.Height / 2), toLeft: false, block.Bounds.Height / 2)
            : Grow(block.Bounds, ReadingDirection.IsRightToLeft(block.Text), block.Bounds.Width);
        return new TranslatedBlock(block, translation, area, size, colors, colors.IsPlain(frame, block.Bounds));
    }
}
