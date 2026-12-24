using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class LanguageFollowerTests
{
    private const string German = "de: Ich habe dir gesagt, dass du hier warten sollst.";
    private const string Danish = "da nb: Jeg sagde, at du skulle vente her på mig.";
    private const string Polish = "pl: Mówiłem ci, żebyś tu na mnie zaczekał.";
    private const string Unknown = "xx: Something that cannot be translated at all.";

    // The first words of a text say what it "looks like"
    private readonly LanguageFollower _follower = new(
        text => text.Split(':')[0].Split(' '), language => language != "xx", "en");

    [Fact]
    public void Follows_a_long_text()
    {
        Assert.Equal([true], _follower.Follow([German], "pl"));
        Assert.Equal("de", _follower.Language);
    }

    [Theory]
    [InlineData("de: Ja")]
    [InlineData(Unknown)]
    public void Keeps_the_language_when_it_is_not_sure(string text)
    {
        _follower.Follow([text], "pl");
        Assert.Equal("en", _follower.Language);
    }

    [Theory]
    [InlineData("de en: Der Wächter am Tor lässt dich nicht durch.")]
    [InlineData("xx de: Der Wächter am Tor lässt dich nicht durch.")]
    public void Takes_the_most_likely_language_that_can_be_translated(string text)
    {
        _follower.Follow([text], "pl");
        Assert.Equal("de", _follower.Language);
    }

    [Fact]
    public void Does_not_jump_between_similar_languages()
    {
        _follower.Follow(["nb: Jeg sa at du skulle vente her på meg."], "pl");
        _follower.Follow([Danish], "pl");
        Assert.Equal("nb", _follower.Language);
    }

    [Fact]
    public void Leaves_texts_in_the_language_of_the_user()
    {
        Assert.Equal([false, true, true], _follower.Follow([Polish, German, "OK"], "pl"));
        Assert.Equal("de", _follower.Language);

        Assert.Equal([false], _follower.Follow([Polish], "pl"));
        Assert.Equal("de", _follower.Language);
    }
}
