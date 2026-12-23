using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class GlossaryTests
{
    [Fact]
    public void Is_the_same_after_writing_and_reading()
    {
        var glossary = new Glossary([new("Hello, you", "Cześć; ty"), new("The \"Pit\"", "Jama"), new("騎士", "Rycerz")]);

        Assert.Equal(glossary.Terms, Glossary.Parse(glossary.ToCsv()).Terms);
        Assert.Equal(glossary.Terms, Glossary.Parse(glossary.ToCsv(';')).Terms);
    }

    [Theory]
    [InlineData("Shrine;Kapliczka\r\nraid;rajd")]
    [InlineData("Shrine\tKapliczka\nraid\trajd\n")]
    [InlineData("\ufeffsource,target\r\nShrine,Kapliczka\r\nraid,rajd,notes\r\n\r\n")]
    public void Reads_tables_from_other_programs(string csv)
    {
        Assert.Equal([new("raid", "rajd"), new("Shrine", "Kapliczka")], Glossary.Parse(csv).Terms);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\r\n\r\n")]
    [InlineData("just one column\r\nand no translations")]
    [InlineData("\"never closed")]
    public void Text_without_terms_gives_an_empty_glossary(string csv) => Assert.Empty(Glossary.Parse(csv).Terms);

    [Fact]
    public void A_new_term_replaces_the_old_one()
    {
        var glossary = new Glossary([new("Shrine", "Świątynia")]).With([new(" shrine ", "Kapliczka")]);

        Assert.Equal(new Term("shrine", "Kapliczka"), Assert.Single(glossary.Terms));
        Assert.Empty(glossary.Without(glossary.Terms[0]).Terms);
    }

    [Fact]
    public void Own_terms_win_over_built_in_phrases()
    {
        var phrases = new PhraseBook([new("Back", "Wstecz")]).With(new Glossary([new("back", "Powrót")]));

        Assert.Equal("Powrót", phrases.Find("Back"));
    }
}
