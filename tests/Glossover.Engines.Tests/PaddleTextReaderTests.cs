using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glossover.Core.Imaging;
using Glossover.Engines.Ocr;

namespace Glossover.Engines.Tests;

public class PaddleTextReaderTests
{
    [Fact]
    public async Task Reads_dialogue_and_buttons()
    {
        using var reader = await CreateReader();

        var lines = reader.Read(Load("dialogue.png"), TestContext.Current.CancellationToken);

        Assert.Equal(
            ["The guard at the north gate will not", "let you pass without a letter.", "Continue", "Settings"],
            lines.Select(line => line.Text));
        Assert.All(lines, line => Assert.InRange(line.Bounds.Height, 18, 60));
    }

    [Fact]
    public async Task Finds_nothing_in_an_empty_picture()
    {
        using var reader = await CreateReader();

        Assert.Empty(reader.Read(
            new ImageFrame(new byte[50 * 30 * 4], 50, 30, 50 * 4), TestContext.Current.CancellationToken));
    }

    private static async Task<PaddleTextReader> CreateReader() => new(
        await TestModels.Store.GetAsync(PaddleModels.Detector),
        await TestModels.Store.GetAsync(PaddleModels.FastRecognizer));

    private static ImageFrame Load(string name)
    {
        var file = new Uri(Path.Combine(AppContext.BaseDirectory, "Images", name));
        var image = new FormatConvertedBitmap(new BitmapImage(file), PixelFormats.Bgra32, null, 0);
        var stride = image.PixelWidth * ImageFrame.BytesPerPixel;
        var pixels = new byte[stride * image.PixelHeight];
        image.CopyPixels(pixels, stride, 0);
        return new ImageFrame(pixels, image.PixelWidth, image.PixelHeight, stride);
    }
}
