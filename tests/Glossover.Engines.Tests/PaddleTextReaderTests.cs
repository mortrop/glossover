using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glossover.Core.Imaging;
using Glossover.Core.Text;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

public class PaddleTextReaderTests
{
    [Fact]
    public async Task Reads_dialogue_and_buttons()
    {
        using var reader = await CreateReader();

        var lines = reader.Read(Load("dialogue.png"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(
            ["The guard at the north gate will not", "let you pass without a letter.", "Continue", "Settings"],
            lines.Select(line => line.Text));
        Assert.All(lines, line => Assert.InRange(line.Bounds.Height, 18, 60));
    }

    [Fact]
    public async Task Quick_reading_finds_the_same()
    {
        using var reader = await CreateReader();
        var picture = Load("dialogue.png");

        var lines = reader.Read(picture, isQuick: true, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(
            ["The guard at the north gate will not", "let you pass without a letter.", "Continue", "Settings"],
            lines.Select(line => line.Text));
        Assert.All(lines, line => Assert.Equal(line.Bounds, line.Bounds.Intersect(picture.Bounds)));
    }

    [Fact]
    public async Task Finds_nothing_in_an_empty_picture()
    {
        using var reader = await CreateReader();

        Assert.Empty(reader.Read(
            new ImageFrame(new byte[50 * 30 * 4], 50, 30, 50 * 4), cancellationToken: TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("ru", "Segoe UI", "Сохранить настройки?")]
    [InlineData("uk", "Segoe UI", "Їжак і ґанок")]
    [InlineData("el", "Segoe UI", "Αποθήκευση ρυθμίσεων")]
    [InlineData("ar", "Segoe UI", "ابحث عن المفتاح في الغابة القديمة")]
    [InlineData("ar", "Segoe UI", "سرعة 120 كم في الساعة")]
    [InlineData("fa", "Segoe UI", "با فروشنده صحبت کنید و دارو بخرید")]
    public async Task Reads_other_scripts(string language, string font, string text)
    {
        using var reader = await CreateReader(language);
        reader.UsesPersianLetters = language == "fa";

        var line = Assert.Single(reader.Read(Draw(text, font), cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(text, line.Text);
    }

    [Fact]
    public void Every_language_has_a_model_or_is_not_offered()
    {
        foreach (var language in TranslationCatalog.Default.SourceLanguages)
        {
            if (PaddleModels.CanRead(language)) Assert.NotNull(PaddleModels.RecognizerFor(language, isAccurate: false));
            else Assert.Throws<NotSupportedException>(() => PaddleModels.RecognizerFor(language, isAccurate: false));
        }
    }

    private static async Task<PaddleTextReader> CreateReader(string language = "en") => new(
        await TestModels.Store.GetAsync(PaddleModels.Detector),
        await TestModels.Store.GetAsync(PaddleModels.RecognizerFor(language, isAccurate: false)));

    private static ImageFrame Draw(string text, string font)
    {
        var isRightToLeft = ReadingDirection.IsRightToLeft(text);
        var direction = isRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var drawn = new FormattedText(
            text, CultureInfo.InvariantCulture, direction, new Typeface(font), 28, Brushes.Black, 1);
        int width = (int)drawn.Width + 40, height = (int)drawn.Height + 30;
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
            context.DrawText(drawn, new Point(isRightToLeft ? width - 20 : 20, 15));
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return ToFrame(bitmap);
    }

    private static ImageFrame Load(string name)
    {
        var file = new Uri(Path.Combine(AppContext.BaseDirectory, "Images", name));
        return ToFrame(new FormatConvertedBitmap(new BitmapImage(file), PixelFormats.Bgra32, null, 0));
    }

    private static ImageFrame ToFrame(BitmapSource image)
    {
        var stride = image.PixelWidth * ImageFrame.BytesPerPixel;
        var pixels = new byte[stride * image.PixelHeight];
        image.CopyPixels(pixels, stride, 0);
        return new ImageFrame(pixels, image.PixelWidth, image.PixelHeight, stride);
    }
}
