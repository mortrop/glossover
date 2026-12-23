using Glossover.Core.Imaging;

namespace Glossover.Core.Tests;

public class PixelRectTests
{
    [Fact]
    public void Intersect_returns_the_shared_area()
    {
        var a = new PixelRect(-10, 0, 20, 20);
        var b = new PixelRect(5, 5, 50, 5);

        Assert.Equal(new PixelRect(5, 5, 5, 5), a.Intersect(b));
    }

    [Fact]
    public void Intersect_is_empty_when_rectangles_only_touch()
    {
        var a = new PixelRect(0, 0, 10, 10);
        var b = new PixelRect(10, 0, 10, 10);

        Assert.True(a.Intersect(b).IsEmpty);
    }

    [Fact]
    public void Union_ignores_empty_rectangles()
    {
        var a = new PixelRect(3, 4, 5, 6);

        Assert.Equal(a, a.Union(default));
        Assert.Equal(a, default(PixelRect).Union(a));
    }
}
