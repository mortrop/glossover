using System.Windows;
using System.Windows.Controls;
using Glossover.App.Services;
using Glossover.App.Snapshot;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.App.Live;

/// <summary>
/// Keeps drawn translations as they are while others come and go around them. Drawing all
/// of them again would change their sizes, although nothing has changed on the screen.
/// </summary>
public sealed class LiveOverlay
{
    // Edges of neighbours can touch
    private const double AllowedOverlap = 1;

    private List<Item> _items = [];

    /// <summary>What the user has chosen. After a change everything is drawn again.</summary>
    public TextLook Look
    {
        get;
        set
        {
            if (value != field) _items = [];
            field = value;
        }
    } = TextLook.Original;

    private sealed record Item(TranslatedBlock Block, FrameworkElement Element)
    {
        public Rect Place => new(
            Canvas.GetLeft(Element), Canvas.GetTop(Element),
            double.IsNaN(Element.Width) ? Element.DesiredSize.Width : Element.Width,
            double.IsNaN(Element.Height) ? Element.DesiredSize.Height : Element.Height);
    }

    /// <summary>Returns an element for each translation, the same one as before if possible.</summary>
    /// <param name="blocks">What to draw.</param>
    /// <param name="limit">Everything stays inside. In physical pixels, like the places of the blocks.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    public IReadOnlyList<FrameworkElement> Arrange(IReadOnlyList<TranslatedBlock> blocks, PixelRect limit, double scale)
    {
        var known = blocks.Select(Take).ToList();
        var drawn = TranslationOverlay.Draw(blocks, limit, scale, usesPlates: true, Look);
        _items = [.. blocks.Select((block, i) => known[i] is { } item ? Move(item, block, scale) : new Item(block, drawn[i]))];

        // An old element has to give way when a new text needs its place
        for (var hasChanged = true; hasChanged;)
        {
            hasChanged = false;
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Element == drawn[i] || !Collides(_items[i], _items)) continue;
                _items[i] = new Item(blocks[i], drawn[i]);
                hasChanged = true;
            }
        }

        return Elements;
    }

    /// <summary>
    /// Only moves the elements, which is much faster than <see cref="Arrange"/>. Returns false when
    /// something else has changed too.
    /// </summary>
    public bool TryMove(IReadOnlyList<TranslatedBlock> blocks, double scale)
    {
        if (blocks.Count != _items.Count || !_items.Zip(blocks).All(pair => LooksSame(pair.First.Block, pair.Second)))
            return false;

        _items = [.. _items.Zip(blocks, (item, block) => Move(item, block, scale))];
        return true;
    }

    private IReadOnlyList<FrameworkElement> Elements => _items.ConvertAll(item => item.Element);

    private static bool LooksSame(TranslatedBlock a, TranslatedBlock b) =>
        a.Translation == b.Translation
        && a.IsPlain == b.IsPlain
        && a.Colors == b.Colors
        && a.Source.Bounds with { X = 0, Y = 0 } == b.Source.Bounds with { X = 0, Y = 0 };

    private static Item Move(Item item, TranslatedBlock block, double scale)
    {
        PixelRect from = item.Block.Source.Bounds, to = block.Source.Bounds;
        if (from != to) TranslationOverlay.Move(item.Element, (to.X - from.X) / scale, (to.Y - from.Y) / scale);
        return new Item(block, item.Element);
    }

    private static bool Collides(Item item, List<Item> others)
    {
        var place = item.Place;
        return others.Exists(other =>
        {
            if (other.Element == item.Element) return false;
            var common = Rect.Intersect(place, other.Place);
            return !common.IsEmpty && common.Width > AllowedOverlap && common.Height > AllowedOverlap;
        });
    }

    // The same words can be on the screen many times
    private Item? Take(TranslatedBlock block)
    {
        static int Distance(PixelRect a, PixelRect b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        var found = _items
            .Where(item => LooksSame(item.Block, block))
            .MinBy(item => Distance(item.Block.Source.Bounds, block.Source.Bounds));
        if (found is not null) _items.Remove(found);
        return found;
    }
}
