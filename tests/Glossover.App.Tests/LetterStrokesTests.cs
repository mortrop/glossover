using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;

namespace Glossover.App.Tests;

public class LetterStrokesTests
{
    public static TheoryData<string, double, bool, bool> Cases()
    {
        var cases = new TheoryData<string, double, bool, bool>();
        foreach (var font in new[] { "Segoe UI", "Arial", "Verdana", "Georgia" })
        {
            foreach (var size in new[] { 14.0, 24, 40 })
            {
                foreach (var isBold in new[] { true, false })
                {
                    cases.Add(font, size, isBold, true);
                    cases.Add(font, size, isBold, false);
                }
            }
        }

        return cases;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Tells_bold_from_regular(string font, double size, bool isBold, bool isDark)
    {
        var frame = Draw("Load the last game", font, size, isBold, isDark);
        var block = new TextBlock("Load the last game", frame.Bounds, [new TextLine("Load the last game", frame.Bounds)]);
        var colors = TextColors.Sample(frame, frame.Bounds);
        var fontSize = FontSizes.Estimate(frame, block, colors);

        Assert.Equal(isBold, LetterStrokes.IsBold(frame, block, colors, fontSize));
    }

    [Theory]
    [InlineData("Times New Roman")]
    [InlineData("Bahnschrift")]
    [InlineData("Consolas")]
    public void Does_not_take_other_regular_fonts_for_bold(string font) =>
        Tells_bold_from_regular(font, 20, isBold: false, isDark: true);

    private static ImageFrame Draw(string text, string font, double size, bool isBold, bool isDark)
    {
        var (background, letters) = isDark ? (Brushes.Black, Brushes.White) : (Brushes.White, Brushes.Black);
        var face = new Typeface(
            new FontFamily(font), FontStyles.Normal, isBold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        var drawn = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, letters, 1);
        int width = (int)drawn.Width + 8, height = (int)drawn.Height + 4;

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(background, null, new Rect(0, 0, width, height));
            context.DrawText(drawn, new Point(4, 2));
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);
        return new ImageFrame(pixels, width, height, width * 4);
    }
}
