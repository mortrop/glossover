using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using SkiaSharp;

namespace Glossover.Engines.Tests;

public class LetterStrokesTests
{
    private const string Text = "Load a saved game";

    // The first one that is installed
    private static readonly string[] Fonts = ["Segoe UI", "Noto Sans", "Liberation Sans", "DejaVu Sans"];

    public static TheoryData<int, bool, bool, bool> Cases()
    {
        var cases = new TheoryData<int, bool, bool, bool>();
        foreach (var size in new[] { 14, 22, 32 })
        {
            foreach (var isForFlatScreens in new[] { true, false })
            {
                cases.Add(size, true, isForFlatScreens, true);
                cases.Add(size, false, isForFlatScreens, true);

                // Dark letters are drawn thinner, so in some fonts small bold ones cannot be told from regular
                cases.Add(size, false, isForFlatScreens, false);
            }
        }

        return cases;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Smoothing_does_not_make_letters_bold(int size, bool isBold, bool isForFlatScreens, bool isDark)
    {
        var frame = Draw(size, isBold, isForFlatScreens, isDark);

        Assert.Equal(isBold, LetterStrokes.IsBold(frame, new TextLine(Text, frame.Bounds)));
    }

    private static ImageFrame Draw(int size, bool isBold, bool isForFlatScreens, bool isDark)
    {
        var family = Fonts.First(name => SKFontManager.Default.FontFamilies.Contains(name));
        using var typeface = SKTypeface.FromFamilyName(family, isBold ? SKFontStyle.Bold : SKFontStyle.Normal);
        using var font = new SKFont(typeface, size)
        {
            Edging = isForFlatScreens ? SKFontEdging.SubpixelAntialias : SKFontEdging.Antialias,
        };
        using var paint = new SKPaint { Color = isDark ? SKColors.White : SKColors.Black, IsAntialias = true };
        var info = new SKImageInfo((int)font.MeasureText(Text) + 8, (int)(size * 1.4), SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var surface = SKSurface.Create(info, new SKSurfaceProperties(SKPixelGeometry.RgbHorizontal));
        surface.Canvas.Clear(isDark ? new SKColor(32, 36, 44) : new SKColor(239, 230, 208));
        surface.Canvas.DrawText(Text, 4, 2 - font.Metrics.Ascent, font, paint);

        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        return new ImageFrame(bitmap.Bytes, info.Width, info.Height, bitmap.RowBytes);
    }
}
