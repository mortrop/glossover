using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Glossover.Linux.App.Tutorial;

/// <summary>Evening hills, like in a game. Fills its width and keeps the bottom of the picture.</summary>
public sealed class Landscape : Control
{
    private const double PictureWidth = 1280;
    private const double PictureHeight = 720;
    private const double Corner = 14;

    private static readonly IImmutableBrush Sky = new ImmutableLinearGradientBrush(
        [
            new(0, Color.FromRgb(28, 36, 66)),
            new(0.5, Color.FromRgb(92, 72, 104)),
            new(0.8, Color.FromRgb(214, 132, 92)),
        ],
        startPoint: RelativePoint.TopLeft,
        endPoint: new RelativePoint(0, 1, RelativeUnit.Relative));

    private static readonly IImmutableBrush Sun = Paint(255, 214, 150);

    private static readonly (IImmutableBrush Color, Geometry Shape)[] Ground =
    [
        (Paint(94, 66, 92), Hills(450, 46, 0.006, 1)),
        (Paint(58, 46, 74), Hills(520, 40, 0.009, 3)),
        (Paint(28, 28, 48), Hills(610, 26, 0.012, 5)),
        .. Enumerable.Range(0, 26).Select(index => (Paint(20, 22, 38), Tree(index))),
    ];

    public override void Render(DrawingContext context)
    {
        var scale = Bounds.Width / PictureWidth;
        using var clip = context.PushClip(new RoundedRect(new Rect(Bounds.Size), Corner, Corner, 0, 0));
        using var transform = context.PushTransform(
            Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(0, Bounds.Height - PictureHeight * scale));
        context.DrawRectangle(Sky, null, new Rect(0, 0, PictureWidth, PictureHeight));
        context.DrawEllipse(Sun, null, new Point(1010, 360), 46, 46);
        foreach (var (color, shape) in Ground) context.DrawGeometry(color, null, shape);
    }

    private static ImmutableSolidColorBrush Paint(byte red, byte green, byte blue) => new(Color.FromRgb(red, green, blue));

    private static PolylineGeometry Hills(double top, double height, double frequency, double phase)
    {
        var points = new List<Point> { new(0, PictureHeight) };
        for (var x = 0; x <= PictureWidth; x += 8)
        {
            points.Add(new Point(
                x, top + Math.Sin(x * frequency + phase) * height + Math.Sin(x * frequency * 2.7 + phase) * height * 0.35));
        }

        points.Add(new Point(PictureWidth, PictureHeight));
        return new PolylineGeometry(points, isFilled: true);
    }

    private static PolylineGeometry Tree(int index)
    {
        double x = index * 52 + index * 37 % 23, height = 50 + index * 29 % 46;
        var ground = 640 + Math.Sin(x * 0.012 + 5) * 22;
        return new PolylineGeometry(
            [new(x, ground - height), new(x + height * 0.26, ground + 14), new(x - height * 0.26, ground + 14)], isFilled: true);
    }
}
