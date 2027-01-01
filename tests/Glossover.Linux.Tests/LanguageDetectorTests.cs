using Glossover.Linux.App;

namespace Glossover.Linux.Tests;

public class LanguageDetectorTests
{
    [Theory]
    [InlineData("en", "The guard at the gate will not let you pass without a letter.")]
    [InlineData("pl", "Strażnik przy bramie nie pozwoli ci przejść bez listu.")]
    [InlineData("zh", "门口的守卫不会让你通过，没有队长的信。")]
    [InlineData("hbs", "Čuvar na vratima neće vas pustiti da prođete bez pisma.")]
    public void Recognises_sentences(string language, string text) =>
        Assert.Equal(language, LanguageDetector.Detect(text)[0]);

    [Theory]
    [InlineData("")]
    [InlineData("123 456")]
    public void Says_nothing_about_texts_without_words(string text) => Assert.Empty(LanguageDetector.Detect(text));
}
