using Glossover.App.Services;
using Glossover.App.Tutorial;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;

namespace Glossover.App.Tests;

public sealed class PracticeTextTests
{
    [Fact]
    public void Can_be_read_and_translated()
    {
        Assert.All(PracticeText.Languages, language =>
        {
            Assert.True(PaddleModels.CanRead(language));
            Assert.Contains(language, TranslationCatalog.Default.SourceLanguages);
        });
    }

    [Theory]
    [InlineData("pl", "en")]
    [InlineData("en", "es")]
    public void Is_foreign_when_the_language_is_detected(string to, string expected) =>
        Assert.Same(PracticeText.Find(expected, to), PracticeText.Find(TranslationService.Detect, to));

    [Fact]
    public void Is_missing_in_other_languages() => Assert.Null(PracticeText.Find("hu", "pl"));
}
