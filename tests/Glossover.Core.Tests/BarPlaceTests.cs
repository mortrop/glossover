using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.Core.Tests;

public class BarPlaceTests
{
    private const int Width = 500;
    private const int Height = 100;
    private const int Shadow = 24;

    private static readonly PixelRect Monitor = new(1920, 0, 1920, 1080);

    [Fact]
    public void Is_above_a_small_place() =>
        Assert.Equal(new PixelRect(2630, 716, Width, Height), Next(new PixelRect(2580, 800, 600, 200)));

    [Fact]
    public void Is_below_a_place_at_the_top() =>
        Assert.Equal(new PixelRect(2630, 194, Width, Height), Next(new PixelRect(2580, 10, 600, 200)));

    [Fact]
    public void Is_at_the_top_of_a_large_place() =>
        Assert.Equal(new PixelRect(2630, -16, Width, Height), Next(Monitor));

    [Theory]
    [InlineData(1930, 1904)]
    [InlineData(3630, 3356)]
    public void Stays_on_the_monitor(int place, int bar) =>
        Assert.Equal(bar, Next(new PixelRect(place, 500, 200, 100)).X);

    private static PixelRect Next(PixelRect place)
    {
        var (x, y) = BarPlace.Next(place, Width, Height, Shadow, Monitor, scale: 1);
        return new PixelRect(place.X + x, place.Y + y, Width, Height);
    }
}
