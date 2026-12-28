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
}
