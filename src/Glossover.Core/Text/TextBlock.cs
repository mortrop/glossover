using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>Lines that belong together and are translated as one text.</summary>
public sealed record TextBlock(string Text, PixelRect Bounds, IReadOnlyList<TextLine> Lines)
{
    public TextBlock Offset(int x, int y) => this with
    {
        Bounds = Bounds.Offset(x, y),
        Lines = [.. Lines.Select(line => line with { Bounds = line.Bounds.Offset(x, y) })],
    };

    public double LineHeight => Lines.Average(line => line.Bounds.Height);

    public bool IsBold => Lines.Count(line => line.IsBold == true) > Lines.Count / 2;

    /// <summary>True for subtitles and other text with ragged edges on both sides.</summary>
    public bool IsCentered =>
        Lines.Count > 1
        && Spread(line => line.Bounds.X) > LineHeight / 2
        && Spread(line => line.Bounds.Right) > LineHeight / 2
        && CanBeCentered;

    /// <summary>True also for lines of the same length, which look centered and aligned at once.</summary>
    public bool CanBeCentered => Spread(line => line.Bounds.X + line.Bounds.Width / 2) < LineHeight / 2;

    private int Spread(Func<TextLine, int> position) => Lines.Max(position) - Lines.Min(position);
}
