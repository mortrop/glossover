using Glossover.Core.Imaging;

namespace Glossover.Core.Overlay;

/// <summary>
/// Divides the space between texts that lie close to each other, so that their
/// translations can be larger than the originals but never overlap.
/// </summary>
public static class PlateRooms
{
    /// <summary>Returns the largest area for each place. The areas have no common pixels.</summary>
    /// <param name="places">Places of the texts.</param>
    /// <param name="limit">Everything has to stay inside.</param>
    /// <param name="widen">How much a place of this width may grow to each side.</param>
    public static PixelRect[] Share(IReadOnlyList<PixelRect> places, PixelRect limit, Func<int, int> widen)
    {
        var rooms = new PixelRect[places.Count];

        // First to the sides, up to half of the way to the next text in the same row
        for (var i = 0; i < places.Count; i++)
        {
            var place = places[i];
            var growth = widen(place.Width);
            int left = Math.Max(limit.X, place.X - growth), right = Math.Min(limit.Right, place.Right + growth);
            for (var j = 0; j < places.Count; j++)
            {
                if (i == j || !ShareRow(place, places[j])) continue;
                if (IsBefore(place.X, place.Right, i, places[j].X, places[j].Right, j))
                    right = Math.Min(right, Middle(place.Right, places[j].X));
                else
                    left = Math.Max(left, Middle(places[j].Right, place.X));
            }

            rooms[i] = PixelRect.FromEdges(left, place.Y, Math.Max(left, right), place.Bottom);
        }

        // Then up and down, up to half of the way to anything above or below the new width
        var result = new PixelRect[places.Count];
        for (var i = 0; i < places.Count; i++)
        {
            var room = rooms[i];
            int top = limit.Y, bottom = limit.Bottom;
            for (var j = 0; j < places.Count; j++)
            {
                if (i == j || ShareRow(places[i], places[j])) continue;
                if (Math.Min(room.Right, rooms[j].Right) <= Math.Max(room.X, rooms[j].X)) continue;
                if (places[j].Y > places[i].Y) bottom = Math.Min(bottom, Middle(places[i].Bottom, places[j].Y));
                else top = Math.Max(top, Middle(places[j].Bottom, places[i].Y));
            }

            result[i] = PixelRect.FromEdges(room.X, top, room.Right, Math.Max(top, bottom));
        }

        return result;
    }

    private static bool ShareRow(PixelRect a, PixelRect b)
    {
        var shared = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y);
        var isBeside = a.Right <= b.X || b.Right <= a.X;

        // Found areas have margins, so lines under each other can overlap a little
        return shared > (isBeside ? 0 : Math.Min(a.Height, b.Height) / 2);
    }

    private static bool IsBefore(int left, int right, int index, int otherLeft, int otherRight, int otherIndex) =>
        (left + right, index).CompareTo((otherLeft + otherRight, otherIndex)) < 0;

    private static int Middle(int end, int start) => (int)Math.Floor((end + start) / 2.0);
}
