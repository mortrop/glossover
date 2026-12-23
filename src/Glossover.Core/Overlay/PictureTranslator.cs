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
        var blocks = Read(frame, frame.Bounds, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return Translate(frame, blocks);
    }

    /// <summary>Finds the texts that are worth translating.</summary>
    /// <param name="frame">The whole picture.</param>
    /// <param name="area">The part to read. Positions in the result refer to the whole picture.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public List<TextBlock> Read(
        ImageFrame frame, PixelRect area, CancellationToken cancellationToken = default)
    {
        var lines = reader
            .Read(area == frame.Bounds ? frame : frame.Crop(area), cancellationToken)
            .Select(line => line with { Bounds = line.Bounds.Offset(area.X, area.Y) });
        return [.. LineGrouper.Group(lines).Where(block => TextFilter.IsWorthTranslating(block.Text))];
    }

    /// <summary>Translates texts found in this frame.</summary>
    public IReadOnlyList<TranslatedBlock> Translate(ImageFrame frame, List<TextBlock> blocks)
    {
        var translations = translator.Translate(blocks.ConvertAll(block => block.Text));
        var colors = blocks.ConvertAll(block => TextColors.Sample(frame, block.Bounds));
        var sizes = FontSizes.Even([.. blocks.Zip(colors, (block, color) => FontSizes.Estimate(frame, block, color))]);

        var result = new List<TranslatedBlock>();
        for (var i = 0; i < blocks.Count; i++)
        {
            var (block, translation) = (blocks[i], translations[i].Trim());
            if (translation.Length == 0 || translation == block.Text) continue;

            var area = FreeSpace.GrowRight(
                frame, block.Bounds, colors[i].Background,
                limit: block.Bounds.Width, margin: (int)(block.LineHeight / 3));
            var isPlain = colors[i].IsPlain(frame, block.Bounds);
            var isBold = isPlain && LetterStrokes.IsBold(frame, block, colors[i], sizes[i]);
            result.Add(new TranslatedBlock(block, translation, area, sizes[i], colors[i], isBold, isPlain));
        }

        return result;
    }
}
