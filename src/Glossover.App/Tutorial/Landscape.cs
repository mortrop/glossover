using System.Windows;
using System.Windows.Media;

namespace Glossover.App.Tutorial;

/// <summary>Evening hills, like in a game. Fills its width and keeps the bottom of the picture.</summary>
public sealed class Landscape : FrameworkElement
{
    private const double PictureWidth = 1280;
    private const double PictureHeight = 720;
    private const double Corner = 14;

    private static readonly DrawingGroup Picture = Draw();

    protected override void OnRender(DrawingContext drawing)
    {
        var scale = ActualWidth / PictureWidth;
        drawing.PushClip(RoundedTop(ActualWidth, ActualHeight));
        drawing.PushTransform(new MatrixTransform(scale, 0, 0, scale, 0, ActualHeight - (PictureHeight * scale)));
        drawing.DrawDrawing(Picture);
        drawing.Pop();
        drawing.Pop();
    }

    private static CombinedGeometry RoundedTop(double width, double height) => new(
        GeometryCombineMode.Union,
        new RectangleGeometry(new Rect(0, 0, width, height), Corner, Corner),
        new RectangleGeometry(new Rect(0, height / 2, width, height / 2)));

    private static DrawingGroup Draw()
    {
        var picture = new DrawingGroup();
        using (var drawing = picture.Open())
        {
            var sky = new LinearGradientBrush(
                [new(Color.FromRgb(28, 36, 66), 0), new(Color.FromRgb(92, 72, 104), 0.5), new(Color.FromRgb(214, 132, 92), 0.8)], 90);
            drawing.DrawRectangle(sky, null, new Rect(0, 0, PictureWidth, PictureHeight));
            drawing.DrawEllipse(Paint(255, 214, 150), null, new Point(1010, 360), 46, 46);
            drawing.DrawGeometry(Paint(94, 66, 92), null, Hills(450, 46, 0.006, 1));
            drawing.DrawGeometry(Paint(58, 46, 74), null, Hills(520, 40, 0.009, 3));
            drawing.DrawGeometry(Paint(28, 28, 48), null, Hills(610, 26, 0.012, 5));
            for (var i = 0; i < 26; i++) drawing.DrawGeometry(Paint(20, 22, 38), null, Tree(i));
        }

        picture.Freeze();
        return picture;
    }

    private static SolidColorBrush Paint(byte red, byte green, byte blue) => new(Color.FromRgb(red, green, blue));

    private static StreamGeometry Hills(double top, double height, double frequency, double phase)
    {
        var shape = new StreamGeometry();
        using var line = shape.Open();
        line.BeginFigure(new Point(0, PictureHeight), isFilled: true, isClosed: true);
        for (var x = 0; x <= PictureWidth; x += 8)
        {
            var y = top + (Math.Sin((x * frequency) + phase) * height) + (Math.Sin((x * frequency * 2.7) + phase) * height * 0.35);
            line.LineTo(new Point(x, y), isStroked: false, isSmoothJoin: false);
        }

        line.LineTo(new Point(PictureWidth, PictureHeight), isStroked: false, isSmoothJoin: false);
        return shape;
    }

    private static StreamGeometry Tree(int index)
    {
        double x = (index * 52) + (index * 37 % 23), height = 50 + (index * 29 % 46);
        var ground = 640 + (Math.Sin((x * 0.012) + 5) * 22);
        var shape = new StreamGeometry();
        using var line = shape.Open();
        line.BeginFigure(new Point(x, ground - height), isFilled: true, isClosed: true);
        line.LineTo(new Point(x + (height * 0.26), ground + 14), isStroked: false, isSmoothJoin: false);
        line.LineTo(new Point(x - (height * 0.26), ground + 14), isStroked: false, isSmoothJoin: false);
        return shape;
    }
}
