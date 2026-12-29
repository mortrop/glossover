using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>One line of text found in a picture.</summary>
public sealed record TextLine(string Text, PixelRect Bounds, float Confidence = 1)
{
    /// <summary>Null when it cannot be told, as for text over a picture.</summary>
    public bool? IsBold { get; init; }

    /// <summary>True for a column of Japanese or Chinese, read from the top to the bottom.</summary>
    public bool IsVertical { get; init; }
}
