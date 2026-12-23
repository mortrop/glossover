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
        var blocks = LineGrouper.Group(reader.Read(frame, cancellationToken))
            .Where(block => TextFilter.IsWorthTranslating(block.Text))
            .ToList();
        cancellationToken.ThrowIfCancellationRequested();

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
            result.Add(new TranslatedBlock(block, translation, area, sizes[i], colors[i]));
        }

        return result;
    }
}
