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
        var blocks = Read(frame, frame.Bounds, isQuick: false, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return Translate(frame, blocks, cancellationToken);
    }

    /// <summary>Finds the texts that are worth translating.</summary>
    /// <param name="frame">The whole picture.</param>
    /// <param name="area">The part to read. Positions in the result refer to the whole picture.</param>
    /// <param name="isQuick">Save processor time, at the cost of the smallest letters.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public List<TextBlock> Read(
        ImageFrame frame, PixelRect area, bool isQuick, CancellationToken cancellationToken = default)
    {
        var lines = reader
            .Read(area == frame.Bounds ? frame : frame.Crop(area), isQuick, cancellationToken)
            .Select(line => line with { Bounds = line.Bounds.Offset(area.X, area.Y) })
            .Select(line => line with { IsBold = LetterStrokes.IsBold(frame, line) });
        return [.. LineGrouper.Group(lines).Where(block => TextFilter.IsWorthTranslating(block.Text))];
    }

    /// <summary>Translates texts found in this frame.</summary>
    public IReadOnlyList<TranslatedBlock> Translate(
        ImageFrame frame, List<TextBlock> blocks, CancellationToken cancellationToken = default)
    {
        var translations = translator.Translate(blocks.ConvertAll(block => block.Text), cancellationToken);
        var colors = blocks.ConvertAll(block => TextColors.Sample(frame, block.Bounds));
        var sizes = FontSizes.Even([.. blocks.Zip(colors, (block, color) => FontSizes.Estimate(frame, block, color))]);

        var result = new List<TranslatedBlock>();
        for (var i = 0; i < blocks.Count; i++)
        {
            var (block, translation) = (blocks[i], translations[i].Trim());
            if (translation.Length == 0 || translation == block.Text) continue;

            var area = FreeSpace.Grow(
                frame, block.Bounds, colors[i].Background, ReadingDirection.IsRightToLeft(block.Text),
                limit: block.Bounds.Width, margin: (int)(block.LineHeight / 3));
            result.Add(new TranslatedBlock(block, translation, area, sizes[i], colors[i], colors[i].IsPlain(frame, block.Bounds)));
        }

        return result;
    }
}
