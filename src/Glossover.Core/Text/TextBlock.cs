using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>Lines that belong together and are translated as one text.</summary>
public sealed record TextBlock(string Text, PixelRect Bounds, IReadOnlyList<TextLine> Lines)
{
    public int LineHeight => (int)Math.Round(Lines.Average(line => line.Bounds.Height));
}
