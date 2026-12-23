using Glossover.Core.Text;

namespace Glossover.Core.Tests;

public class TextFilterTests
{
    [Theory]
    [InlineData("Save")]
    [InlineData("OK")]
    [InlineData("3 items left")]
    [InlineData("剣")]
    [InlineData("Visit https://example.com for help")]
    public void Keeps_words(string text) => Assert.True(TextFilter.IsWorthTranslating(text));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("12:45")]
    [InlineData("100%")]
    [InlineData("X")]
    [InlineData("https://example.com/page")]
    [InlineData("someone@example.com")]
    [InlineData(@"C:\Program Files\App")]
    public void Skips_the_rest(string text) => Assert.False(TextFilter.IsWorthTranslating(text));
}
