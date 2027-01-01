using Glossover.Core.Imaging;

namespace Glossover.Core.Overlay;

/// <summary>Colours that make a translation look like the text it covers.</summary>
public readonly record struct TextColors(Rgb Background, Rgb Text)
{
    private const int MinContrast = 60;
    private const int PlainTolerance = 16;
    private const double PlainShare = 0.9;
    private const double MinEdgeShare = 0.1;

    /// <summary>Takes the most common colour as the background and the most distant one as the text.</summary>
    public static TextColors Sample(ImageFrame frame, PixelRect area)
    {
        area = area.Intersect(frame.Bounds);
        if (area.IsEmpty) return default;

        var pixels = PixelsOf(frame, area);
        return FromBackground(MostCommon(pixels), pixels);
    }

    /// <summary>
    /// Colours for a cover of the text. On a picture with many shades the most common colour can be
    /// the one of the letters. Then it is hardly ever at the edge, and the cover takes its colour from there.
    /// </summary>
    public static TextColors SampleForCover(ImageFrame frame, PixelRect area)
    {
        area = area.Intersect(frame.Bounds);
        if (area.IsEmpty) return default;

        var pixels = PixelsOf(frame, area);
        List<Rgb> edge = [.. PixelsOf(frame, area with { Height = 1 }), .. PixelsOf(frame, area with { Y = area.Bottom - 1, Height = 1 })];
        var background = MostCommon(pixels);
        var isAtEdge = edge.Count(p => p.DistanceTo(background) <= PlainTolerance) >= edge.Count * MinEdgeShare;
        return FromBackground(isAtEdge ? background : MostCommon(edge), pixels);
    }

    private static List<Rgb> PixelsOf(ImageFrame frame, PixelRect area)
    {
        // Look at no more than about 4000 pixels
        var step = Math.Max(1, (int)Math.Sqrt((double)area.Width * area.Height / 4000));
        var pixels = new List<Rgb>();
        for (var y = area.Y; y < area.Bottom; y += step)
        {
            for (var x = area.X; x < area.Right; x += step) pixels.Add(frame[x, y]);
        }

        return pixels;
    }

    private static TextColors FromBackground(Rgb background, List<Rgb> pixels)
    {
        // Edges of letters are blended with the background, so only the extremes count
        var extremes = Math.Max(1, pixels.Count / 50);
        var text = Average(pixels.OrderByDescending(p => p.DistanceTo(background)).Take(extremes));

        // Smoothing for flat screens colours the edges, but each channel is still between the two colours
        text = new Rgb(
            Extreme(pixels.Select(p => p.R), background.R, text.R, extremes),
            Extreme(pixels.Select(p => p.G), background.G, text.G, extremes),
            Extreme(pixels.Select(p => p.B), background.B, text.B, extremes));

        if (text.DistanceTo(background) < MinContrast)
            text = background.Luminance > 0.5 ? new Rgb(0, 0, 0) : new Rgb(255, 255, 255);

        return new TextColors(background, text);
    }

    /// <summary>
    /// Tells whether the text lies on one colour, like in a window, and not on a picture.
    /// Looks at the edge of the area, where there are hardly any letters.
    /// </summary>
    public bool IsPlain(ImageFrame frame, PixelRect area)
    {
        area = area.Intersect(frame.Bounds);
        if (area.IsEmpty) return true;

        var background = Background;
        int plain = 0, count = 0;
        void Check(int x, int y)
        {
            count++;
            if (frame[x, y].DistanceTo(background) <= PlainTolerance) plain++;
        }

        for (var x = area.X; x < area.Right; x++)
        {
            Check(x, area.Y);
            Check(x, area.Bottom - 1);
        }

        for (var y = area.Y; y < area.Bottom; y++)
        {
            Check(area.X, y);
            Check(area.Right - 1, y);
        }

        return plain >= count * PlainShare;
    }

    // Average of the values that are the farthest from the background on the side of the text
    private static byte Extreme(IEnumerable<byte> values, byte background, byte text, int count)
    {
        if (Math.Abs(text - background) < PlainTolerance) return text;
        var ordered = text > background ? values.OrderDescending() : values.Order();
        return (byte)ordered.Take(count).Average(value => value);
    }

    // Similar shades count together, then the exact one is taken to avoid visible seams
    private static Rgb MostCommon(IEnumerable<Rgb> pixels) => pixels
        .GroupBy(p => (p.R >> 4, p.G >> 4, p.B >> 4))
        .MaxBy(group => group.Count())!
        .GroupBy(p => p)
        .MaxBy(group => group.Count())!
        .Key;

    private static Rgb Average(IEnumerable<Rgb> pixels)
    {
        int r = 0, g = 0, b = 0, count = 0;
        foreach (var p in pixels)
        {
            r += p.R;
            g += p.G;
            b += p.B;
            count++;
        }

        return new Rgb((byte)(r / count), (byte)(g / count), (byte)(b / count));
    }
}
