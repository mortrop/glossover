using System.Text.RegularExpressions;
using Glossover.Core.Imaging;
using Glossover.Core.Text;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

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
    [InlineData("ru", "Сохранить настройки?")]
    [InlineData("uk", "Їжак і ґанок")]
    [InlineData("el", "Αποθήκευση ρυθμίσεων")]
    [InlineData("ar", "ابحث عن المفتاح في الغابة القديمة")]
    [InlineData("ar", "سرعة 120 كم في الساعة")]
    [InlineData("fa", "با فروشنده صحبت کنید و دارو بخرید")]
    public async Task Reads_other_scripts(string language, string text)
    {
        using var reader = await CreateReader(language);
        reader.UsesPersianLetters = language == "fa";

        var line = Assert.Single(reader.Read(Draw(text), cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(text, line.Text);
    }

    [Fact]
    public async Task Reads_columns_and_rows_of_Japanese()
    {
        using var reader = await CreateReader("ja");
        reader.ReadsColumns = true;

        var lines = reader.Read(Load("bubble.png"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(["この剣は伝説の勇者のものだ。", "第1話"], LineGrouper.Group(lines).Select(block => block.Text));
        Assert.Equal("第1話", Assert.Single(lines, line => !line.IsVertical).Text);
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

    private static async Task<PaddleTextReader> CreateReader(string language = "en")
    {
        var recognizer = PaddleModels.RecognizerFor(language, isAccurate: false);
        return new PaddleTextReader(
            await TestModels.Store.GetAsync(PaddleModels.Detector),
            await TestModels.Store.GetAsync(recognizer),
            PaddleModels.AlphabetOf(recognizer) is { } alphabet ? await TestModels.Store.GetAsync(alphabet) : null);
    }

    // Usual fonts of Windows and Linux
    private static readonly string[] Fonts = ["Segoe UI", "Noto Sans", "Noto Sans Arabic"];

    private static ImageFrame Draw(string text)
    {
        using var typeface = Fonts.Select(SKFontManager.Default.MatchFamily).FirstOrDefault(font => font?.ContainsGlyphs(text) == true)
            ?? SKFontManager.Default.MatchCharacter(text[0]);
        using var font = new SKFont(typeface, 28);
        using var shaper = new SKShaper(typeface);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };

        // Numbers are written from the left also in Arabic, which the shaper does not know
        if (ReadingDirection.IsRightToLeft(text))
            text = Regex.Replace(text, @"\d+", number => string.Concat(number.Value.Reverse()));
        var (width, height) = ((int)shaper.Shape(text, font).Width + 40, 70);

        using var bitmap = NewBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        canvas.DrawShapedText(shaper, text, 20, 45, SKTextAlign.Left, font, paint);
        return ToFrame(bitmap);
    }

    private static ImageFrame Load(string name)
    {
        using var file = SKBitmap.Decode(Path.Combine(AppContext.BaseDirectory, "Images", name));
        using var bitmap = NewBitmap(file.Width, file.Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.DrawBitmap(file, 0, 0);
        return ToFrame(bitmap);
    }

    private static SKBitmap NewBitmap(int width, int height) =>
        new(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);

    private static ImageFrame ToFrame(SKBitmap image) => new(image.Bytes, image.Width, image.Height, image.RowBytes);
}
