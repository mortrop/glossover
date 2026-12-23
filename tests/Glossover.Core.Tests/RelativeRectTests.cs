using Glossover.Core.Imaging;

namespace Glossover.Core.Tests;

public class RelativeRectTests
{
    private static readonly PixelRect Window = new(100, 50, 1920, 1080);

    [Fact]
    public void Gives_the_same_area_back()
    {
        var area = new PixelRect(433, 817, 1211, 197);

        Assert.Equal(area, RelativeRect.Of(area, Window).In(Window));
    }

    [Fact]
    public void Grows_with_the_window()
    {
        var part = RelativeRect.Of(new PixelRect(100, 860, 1920, 270), Window);

        Assert.Equal(new PixelRect(0, 1080, 2560, 360), part.In(new PixelRect(0, 0, 2560, 1440)));
    }

    [Fact]
    public void Leaves_out_what_is_outside_the_window()
    {
        Assert.Equal(RelativeRect.Whole, RelativeRect.Of(new PixelRect(0, 0, 2560, 1440), Window));
        Assert.Equal(new RelativeRect(0, 0, 0.5, 1), RelativeRect.Of(new PixelRect(0, 0, 1060, 1440), Window));
    }
}
