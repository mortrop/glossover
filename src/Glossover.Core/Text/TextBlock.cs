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

    /// <summary>True for columns that are read from the top to the bottom, starting on the right.</summary>
    public bool IsVertical => Lines[0].IsVertical;

    /// <summary>True for a single line, whose translation should stay in one line too.</summary>
    public bool IsLabel => Lines.Count == 1 && !IsVertical;

    /// <summary>Height of a line, or width of a column.</summary>
    public double LineHeight => Lines.Average(line => IsVertical ? line.Bounds.Width : line.Bounds.Height);

    /// <summary>Distance between the lines that a translation should have.</summary>
    public double LineStep => IsVertical || Lines.Count == 1
        ? LineHeight
        : (Bounds.Height - LineHeight) / (Lines.Count - 1);

    public bool IsBold => Lines.Count(line => line.IsBold == true) > Lines.Count / 2;

    /// <summary>True for subtitles, speech bubbles and other text with ragged edges on both sides.</summary>
    public bool IsCentered =>
        IsVertical
        || (Lines.Count > 1
            && Spread(line => line.Bounds.X) > LineHeight / 2
            && Spread(line => line.Bounds.Right) > LineHeight / 2
            && CanBeCentered);

    /// <summary>True also for lines of the same length, which look centered and aligned at once.</summary>
    public bool CanBeCentered => IsVertical || Spread(line => line.Bounds.X + line.Bounds.Width / 2) < LineHeight / 2;

    private int Spread(Func<TextLine, int> position) => Lines.Max(position) - Lines.Min(position);
}
