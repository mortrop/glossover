using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>One line of text found in a picture.</summary>
public sealed record TextLine(string Text, PixelRect Bounds, float Confidence = 1);
