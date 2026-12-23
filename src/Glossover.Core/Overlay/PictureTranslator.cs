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
        return [.. blocks
            .Zip(translations)
            .Where(pair => pair.First.Text != pair.Second && !string.IsNullOrWhiteSpace(pair.Second))
            .Select(pair => Prepare(frame, pair.First, pair.Second))];
    }

    private static TranslatedBlock Prepare(ImageFrame frame, TextBlock block, string translation)
    {
        var colors = TextColors.Sample(frame, block.Bounds);
        var area = FreeSpace.GrowRight(
            frame, block.Bounds, colors.Background, limit: block.Bounds.Width, margin: block.LineHeight / 3);
        return new TranslatedBlock(block, translation.Trim(), area, colors);
    }
}
