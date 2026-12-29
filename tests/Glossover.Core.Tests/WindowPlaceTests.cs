using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.Core.Tests;

public class WindowPlaceTests
{
    private static readonly PixelRect Main = new(0, 0, 1920, 1080);
    private static readonly PixelRect Side = new(1920, 0, 1280, 1024);
    private static readonly PixelRect Subtitles = new(400, 900, 1000, 100);

    [Fact]
    public void Starts_in_the_middle_of_another_monitor()
    {
        var place = WindowPlace.Choose(null, Subtitles, [Main, Side], 1);

        Assert.Equal(Side.X + (Side.Width - place.Width) / 2, place.X);
        Assert.Equal(Side.Y + (Side.Height - place.Height) / 2, place.Y);
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(1500, false)]
    public void On_the_only_monitor_it_starts_on_the_side_without_the_text(int x, bool isOnTheRight)
    {
        var place = WindowPlace.Choose(null, new PixelRect(x, 500, 300, 100), [Main], 1.5);

        Assert.Equal(isOnTheRight ? Main.Right - (int)(place.Width * 1.5) : 0, place.X);
    }

    [Fact]
    public void Stays_where_the_user_has_left_it()
    {
        var last = new WindowPlace(2000, 100, 500, 600);

        Assert.Equal(last, WindowPlace.Choose(last, Subtitles, [Main, Side], 1));
    }

    [Fact]
    public void Comes_back_when_its_monitor_is_gone()
    {
        var last = new WindowPlace(2000, 100, 500, 600);

        Assert.True(WindowPlace.Choose(last, Subtitles, [Main], 1).X < Main.Right);
    }
}
