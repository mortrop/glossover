using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.Core.Tests;

public class PlateRoomsTests
{
    private static readonly PixelRect Limit = new(0, 0, 1000, 500);

    [Fact]
    public void A_lonely_text_can_grow_in_all_directions() =>
        Assert.Equal([new PixelRect(350, 0, 300, 500)], Share(new PixelRect(400, 200, 200, 20)));

    [Fact]
    public void Neighbours_share_the_space_between_them()
    {
        var rooms = Share(new(100, 100, 100, 20), new(220, 100, 100, 20), new(100, 130, 100, 20));

        Assert.Equal(210, rooms[0].Right);
        Assert.Equal(210, rooms[1].X);
        Assert.Equal(125, rooms[0].Bottom);
        Assert.Equal(125, rooms[2].Y);
    }

    [Fact]
    public void Rooms_never_overlap()
    {
        var random = new Random(1);
        for (var round = 0; round < 200; round++)
        {
            var places = new List<PixelRect>();
            for (var i = 0; i < 60; i++)
            {
                var place = new PixelRect(
                    random.Next(800), random.Next(440), random.Next(20, 200), random.Next(12, 60));
                if (places.TrueForAll(other => other.Intersect(place).IsEmpty)) places.Add(place);
            }

            var rooms = Share([.. places]);

            for (var i = 0; i < rooms.Length; i++)
            {
                Assert.Equal(places[i], places[i].Intersect(rooms[i]));
                for (var j = 0; j < i; j++) Assert.True(rooms[i].Intersect(rooms[j]).IsEmpty);
            }
        }
    }

    private static PixelRect[] Share(params PixelRect[] places) => PlateRooms.Share(places, Limit, _ => 50);
}
