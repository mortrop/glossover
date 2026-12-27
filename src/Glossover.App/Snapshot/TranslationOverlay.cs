using System.Windows;
using System.Windows.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.App.Snapshot;

/// <summary>Draws all translations of a place so that they do not cover each other.</summary>
internal static class TranslationOverlay
{
    // Lines of a list can lie at slightly different distances, but should look the same
    private const double MaxShrinkToColumn = 0.8;

    /// <param name="blocks">What to draw.</param>
    /// <param name="limit">Everything stays inside. In physical pixels, like the places of the blocks.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="usesPlates">Whether texts over a picture get a plate, which is dark if possible.</param>
    /// <param name="look">What the user has chosen.</param>
    public static List<FrameworkElement> Draw(
        IReadOnlyList<TranslatedBlock> blocks, PixelRect limit, double scale, bool usesPlates, TextLook look)
    {
        bool IsPlate(TranslatedBlock block) => usesPlates && !block.IsPlain;

        var rooms = PlateRooms.Share(
            [.. blocks.Select(block => IsPlate(block) ? block.Source.Bounds : block.Area)],
            limit,
            width => (int)(TranslationText.PlateGrowth(width / scale) * scale));

        var result = new List<FrameworkElement>();
        for (var i = 0; i < blocks.Count; i++)
        {
            var (block, column) = (blocks[i], FindColumn(i, blocks));
            var heights = column.Select(j => rooms[j].Height).Order().ToList();
            var lineRoom = block.Source.Lines.Count > 1 || heights.Count == 0
                ? rooms[i].Height
                : Math.Max(heights[0], heights[heights.Count / 2] * MaxShrinkToColumn);

            result.Add(IsPlate(block)
                ? TranslationText.CreatePlate(block, rooms[i], lineRoom, scale, look, isInColumn: column.Count > 1)
                : TranslationText.Create(block, rooms[i], lineRoom, scale, look));
        }

        return result;
    }

    public static void Move(FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element, Canvas.GetLeft(element) + x);
        Canvas.SetTop(element, Canvas.GetTop(element) + y);
    }

    // Lines of a similar size that start at the same edge, like a menu or a list of tasks
    private static List<int> FindColumn(int index, IReadOnlyList<TranslatedBlock> blocks)
    {
        var source = blocks[index].Source;
        var line = source.LineHeight;
        return [.. Enumerable.Range(0, blocks.Count).Where(i =>
            blocks[i].Source.Lines.Count == 1
            && Math.Abs(blocks[i].Source.Bounds.X - source.Bounds.X) <= line / 2
            && Math.Abs(blocks[i].Source.LineHeight - line) <= line / 3)];
    }
}
