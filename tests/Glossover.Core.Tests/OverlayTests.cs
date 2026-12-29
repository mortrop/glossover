using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class OverlayTests
{
    private static readonly Rgb Dark = new(20, 22, 28);
    private static readonly Rgb Light = new(240, 240, 240);

    [Fact]
    public void Samples_background_and_text_colours()
    {
        var frame = Picture(200, 40);
        Fill(frame, new PixelRect(20, 10, 60, 5), Light);

        var colors = TextColors.Sample(frame, new PixelRect(10, 5, 100, 20));

        Assert.Equal(new TextColors(Dark, Light), colors);
    }

    [Fact]
    public void Coloured_edges_of_letters_do_not_change_the_colour_of_the_text()
    {
        // Smoothing for flat screens: black strokes with a brown edge on the left and a blue one on the right
        var paper = new Rgb(239, 230, 208);
        var frame = Picture(200, 40);
        Fill(frame, frame.Bounds, paper);
        for (var x = 20; x < 80; x += 6)
        {
            Fill(frame, new PixelRect(x, 10, 1, 12), new Rgb(150, 70, 0));
            Fill(frame, new PixelRect(x + 1, 10, 1, 12), new Rgb(0, 40, 110));
        }

        Assert.Equal(new TextColors(paper, new Rgb(0, 40, 0)), TextColors.Sample(frame, new PixelRect(10, 5, 100, 20)));
    }

    [Fact]
    public void Bold_letters_on_a_picture_are_not_the_background()
    {
        // Every column has another shade, so the letters are the most common colour
        var frame = Picture(200, 40);
        for (var x = 0; x < 200; x++) Fill(frame, new PixelRect(x, 0, 1, 40), new Rgb((byte)(20 + x / 2), 60, (byte)(120 - x / 2)));
        for (var x = 12; x < 190; x += 12) Fill(frame, new PixelRect(x, 10, 5, 20), new Rgb(255, 255, 255));

        var colors = TextColors.SampleForCover(frame, new PixelRect(5, 5, 190, 30));

        Assert.Equal(new Rgb(255, 255, 255), colors.Text);
        Assert.True(colors.Background.Luminance < 0.5);
    }

    [Fact]
    public void Picks_a_readable_colour_when_there_is_no_contrast()
    {
        var colors = TextColors.Sample(Picture(50, 20), new PixelRect(0, 0, 50, 20));

        Assert.Equal(new Rgb(255, 255, 255), colors.Text);
    }

    [Fact]
    public void A_dark_picture_is_not_a_black_one()
    {
        var black = new ImageFrame(new byte[30 * 20 * 4], 30, 20, 30 * 4);
        Fill(black, black.Bounds, new Rgb(0, 0, 0));
        Assert.True(black.IsBlack());

        Fill(black, new PixelRect(29, 19, 1, 1), new Rgb(0, 0, 1));
        Assert.False(black.IsBlack());
    }

    [Fact]
    public void Text_grows_until_the_next_obstacle()
    {
        var frame = Picture(300, 40);
        Fill(frame, new PixelRect(150, 0, 2, 40), Light);

        var area = FreeSpace.Grow(frame, new PixelRect(10, 10, 50, 20), Dark, toLeft: false, limit: 200, margin: 5);

        Assert.Equal(new PixelRect(10, 10, 135, 20), area);
    }

    [Fact]
    public void Text_does_not_grow_past_the_limit_or_the_picture()
    {
        var frame = Picture(300, 40);

        Assert.Equal(90, FreeSpace.Grow(frame, new(10, 10, 50, 20), Dark, toLeft: false, limit: 30, margin: 5).Right);
        Assert.Equal(300, FreeSpace.Grow(frame, new(10, 10, 50, 20), Dark, toLeft: false, limit: 900, margin: 5).Right);
    }

    [Fact]
    public void Text_from_the_right_grows_to_the_left()
    {
        var frame = Picture(300, 40);
        Fill(frame, new PixelRect(98, 0, 2, 40), Light);
        var original = new PixelRect(240, 10, 50, 20);

        var area = FreeSpace.Grow(frame, original, Dark, toLeft: true, limit: 200, margin: 5);

        Assert.Equal(PixelRect.FromEdges(105, 10, 290, 30), area);
        Assert.Equal(210, FreeSpace.Grow(frame, original, Dark, toLeft: true, limit: 30, margin: 0).X);
    }

    [Fact]
    public void Text_never_gets_narrower()
    {
        var frame = Picture(300, 40);
        Fill(frame, new PixelRect(61, 0, 2, 40), Light);
        var original = new PixelRect(10, 10, 50, 20);

        Assert.Equal(original, FreeSpace.Grow(frame, original, Dark, toLeft: false, limit: 100, margin: 5));
    }

    [Fact]
    public void Translation_of_a_column_grows_to_both_sides()
    {
        var frame = Picture(300, 140);
        Fill(frame, new PixelRect(50, 0, 2, 140), Light);
        Fill(frame, new PixelRect(200, 0, 2, 140), Light);
        var column = new TextLine("Settings", new PixelRect(110, 10, 24, 120)) { IsVertical = true };
        var translator = new PictureTranslator(new FakeReader(column), new FakeTranslator());

        var block = Assert.Single(translator.Translate(frame, TestContext.Current.CancellationToken));

        Assert.Equal(PixelRect.FromEdges(60, 10, 192, 130), block.Area);
    }

    [Fact]
    public void Translates_only_what_needs_it()
    {
        var reader = new FakeReader(
            new TextLine("Settings", new PixelRect(10, 5, 80, 20)),
            new TextLine("12:45", new PixelRect(200, 5, 50, 20)),
            new TextLine("OpenGL", new PixelRect(10, 60, 80, 20)));
        var translator = new PictureTranslator(reader, new FakeTranslator());

        var block = Assert.Single(translator.Translate(Picture(300, 100), TestContext.Current.CancellationToken));

        Assert.Equal("Ustawienia", block.Translation);
        Assert.Equal(Dark, block.Colors.Background);
    }

    [Fact]
    public void Similar_font_sizes_become_equal() =>
        Assert.Equal([25, 25, 60, 25], FontSizes.Even([24, 26, 60, 25]));

    [Fact]
    public void New_texts_take_over_a_similar_size_from_the_screen() =>
        Assert.Equal([23, 60, 23], FontSizes.Even([24, 60, 26], inUse: [23, 40]));

    [Theory]
    [InlineData("New", 71)]
    [InlineData("new", 52)]
    [InlineData("Settings", 92)]
    public void Font_size_depends_on_which_letters_are_used(string text, int inkHeight)
    {
        var frame = Picture(300, 200);
        Fill(frame, new PixelRect(20, 40, 200, inkHeight), Light);
        var block = LineGrouper.Group([new TextLine(text, new PixelRect(10, 20, 220, 150))]).Single();

        Assert.Equal(100, FontSizes.Estimate(frame, block, new TextColors(Dark, Light)), tolerance: 0.5);
    }

    [Fact]
    public void Font_size_of_a_column_comes_from_its_width()
    {
        var frame = Picture(200, 300);
        Fill(frame, new PixelRect(50, 20, 44, 250), Light);
        var line = new TextLine("この剣は", new PixelRect(40, 10, 64, 270)) { IsVertical = true };

        Assert.Equal(50, FontSizes.Estimate(frame, line, new TextColors(Dark, Light)), tolerance: 0.5);
    }

    [Fact]
    public void Recognises_centred_text()
    {
        TextBlock Block(int secondLineX) => LineGrouper.Group(
        [
            new TextLine("I told you not to go,", new PixelRect(100, 0, 210, 20)),
            new TextLine("but you did.", new PixelRect(secondLineX, 25, 120, 20)),
        ]).Single();

        Assert.True(Block(145).IsCentered);
        Assert.False(Block(100).IsCentered);
    }

    [Fact]
    public void Crop_keeps_the_right_pixels()
    {
        var frame = Picture(100, 50);
        Fill(frame, new PixelRect(90, 40, 1, 1), Light);

        var crop = frame.Crop(new PixelRect(80, 30, 50, 50));

        Assert.Equal((20, 20), (crop.Width, crop.Height));
        Assert.Equal(Light, crop[10, 10]);
        Assert.Equal(Dark, crop[11, 10]);
    }

    [Fact]
    public void Turned_crop_starts_with_the_top_edge()
    {
        var frame = Picture(40, 60);
        Fill(frame, new PixelRect(12, 10, 1, 1), Light);

        var turned = frame.CropTurned(new PixelRect(10, 10, 20, 50));

        Assert.Equal((50, 20), (turned.Width, turned.Height));
        Assert.Equal(Light, turned[0, 17]);
        Assert.Equal(Dark, turned[1, 17]);
    }

    private static ImageFrame Picture(int width, int height)
    {
        var frame = new ImageFrame(new byte[width * height * 4], width, height, width * 4);
        Fill(frame, frame.Bounds, Dark);
        return frame;
    }

    private static void Fill(ImageFrame frame, PixelRect area, Rgb color)
    {
        for (var y = area.Y; y < area.Bottom; y++)
        {
            for (var x = area.X; x < area.Right; x++)
            {
                var i = y * frame.Stride + x * 4;
                (frame.Pixels[i], frame.Pixels[i + 1], frame.Pixels[i + 2]) = (color.B, color.G, color.R);
            }
        }
    }

    private sealed class FakeReader(params TextLine[] lines) : ITextReader
    {
        public IReadOnlyList<TextLine> Read(
            ImageFrame frame,
            bool isQuick,
            Func<IReadOnlyList<PixelRect>, List<PixelRect>>? choose,
            CancellationToken cancellationToken) => lines;

        public void Dispose()
        {
        }
    }

    private sealed class FakeTranslator : ITranslator
    {
        public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default) =>
            [.. texts.Select(text => text == "Settings" ? "Ustawienia" : text)];

        public void Dispose()
        {
        }
    }
}
