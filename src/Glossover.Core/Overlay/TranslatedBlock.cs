using Glossover.Core.Imaging;
using Glossover.Core.Text;

namespace Glossover.Core.Overlay;

/// <summary>A translation with everything needed to draw it over the original.</summary>
/// <param name="Source">The original text and its place.</param>
/// <param name="Translation">The text to draw.</param>
/// <param name="Area">The space the translation may take, at least the original's.</param>
/// <param name="FontSize">Size of the original letters, in pixels per em.</param>
/// <param name="Colors">Colours of the original.</param>
/// <param name="IsPlain">Whether the original lies on one colour and not on a picture.</param>
public sealed record TranslatedBlock(
    TextBlock Source,
    string Translation,
    PixelRect Area,
    double FontSize,
    TextColors Colors,
    bool IsPlain)
{
    public TranslatedBlock Offset(int x, int y) =>
        (x, y) == (0, 0) ? this : this with { Source = Source.Offset(x, y), Area = Area.Offset(x, y) };
}
