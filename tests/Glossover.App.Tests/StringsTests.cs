using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Glossover.App.Services;

namespace Glossover.App.Tests;

public sealed partial class StringsTests
{
    public static TheoryData<string> Languages => [.. Strings.Languages];

    [Fact]
    public void English_has_a_text_for_every_member()
    {
        var texts = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(member => member.PropertyType == typeof(string));

        Assert.All(texts, member => Assert.NotEqual("", member.GetValue(null)));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_language_has_the_same_texts(string language)
    {
        var english = Load("en");
        var texts = Load(language);

        Assert.Equal(english.Keys, texts.Keys);
        Assert.All(texts, text =>
        {
            Assert.False(string.IsNullOrWhiteSpace(text.Value));
            Assert.Equal(Placeholders(english[text.Key]), Placeholders(text.Value));
        });
    }

    [Theory]
    [InlineData("pl-PL", "pl")]
    [InlineData("de-AT", "de")]
    [InlineData("es-MX", "es")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("fi-FI", "en")]
    [InlineData("", "en")]
    public void Follows_the_language_of_Windows(string windows, string expected) =>
        Assert.Equal(expected, Strings.Choose(CultureInfo.GetCultureInfo(windows)));

    private static Dictionary<string, string> Load(string language)
    {
        using var file = typeof(Strings).Assembly.GetManifestResourceStream($"Languages.{language}.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(file)!;
    }

    private static IEnumerable<string> Placeholders(string text) =>
        Placeholder().Matches(text).Select(match => match.Value);

    [GeneratedRegex(@"\{.*?\}")]
    private static partial Regex Placeholder();
}
