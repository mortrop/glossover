using Glossover.Core.Imaging;

namespace Glossover.Linux.Tests;

public class PictureScalingTests
{
    [Fact]
    public void Keeps_the_picture_in_place()
    {
        // Dark on the left and bright on the right
        var pixels = new byte[4 * 2 * 4];
        for (var i = 0; i < pixels.Length; i++) pixels[i] = (byte)(i / 4 % 4 < 2 ? 0 : 200);
        var frame = new ImageFrame(pixels, 4, 2, 16);

        var larger = frame.Resize(8, 4);

        Assert.Equal((8, 4), (larger.Width, larger.Height));
        Assert.Equal(new Rgb(0, 0, 0), larger[1, 3]);
        Assert.Equal(new Rgb(200, 200, 200), larger[6, 0]);
        Assert.Same(frame, frame.Resize(4, 2));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_picture_without_the_title_bar_begins_below_it(int scale)
    {
        // The title bar has 36 rows, but the picture only the 560 below
        PixelRect window = new(100, 50, 900, 596);
        PixelRect Part(PixelRect area) => PictureScaling.PartBelowTitle(900 * scale, 560 * scale, area, window);

        Assert.Equal(new PixelRect(0, -36 * scale, 900 * scale, 596 * scale), Part(window));
        Assert.Equal(new PixelRect(10 * scale, 64 * scale, 200 * scale, 20 * scale), Part(new PixelRect(110, 150, 200, 20)));
    }

    [Fact]
    public void A_whole_picture_begins_at_the_top() => Assert.Equal(
        new PixelRect(0, 0, 900, 596), PictureScaling.PartBelowTitle(900, 596, new PixelRect(0, 0, 900, 596), new PixelRect(0, 0, 900, 596)));
}
