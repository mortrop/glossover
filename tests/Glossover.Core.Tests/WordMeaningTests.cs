using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class WordMeaningTests
{
    private const string Text = "The guard at the gate, and a light.";

    [Fact]
    public void Gives_the_meaning_in_the_text_and_alone()
    {
        var meaning = Find("gate", "Brama.", (18, "bramie, "));

        Assert.Equal(new WordMeaning("bramie", 18, "brama"), meaning);
    }

    [Fact]
    public void Skips_what_stands_before_the_word()
    {
        Assert.Equal(new WordMeaning("światło", 7, null), Find("light", "Światło", (5, ", światło")));
    }

    [Fact]
    public void Has_no_place_when_the_word_became_two()
    {
        Assert.Equal(new WordMeaning("przy … od", -1, "przy"), Find("at", "Przy przy", (9, "przy"), (30, "od"), (40, ".")));
    }

    [Fact]
    public void Prefers_own_words_and_the_phrase_book()
    {
        Assert.Equal("wartownik", Find("guard", "Strażnik")?.Alone);
    }

    [Fact]
    public void Says_nothing_about_a_word_without_a_meaning()
    {
        Assert.Null(Find("the", "the"));
        Assert.Null(Find("the", "…", (3, ",")));
    }

    [Fact]
    public void Keeps_a_word_that_is_the_same_in_both_languages()
    {
        Assert.Equal(new WordMeaning("radio", 4, null), Find("light", "radio", (4, "radio")));
    }

    [Fact]
    public void Reads_capitals_as_a_normal_sentence()
    {
        var engine = new Engine("gra", [(5, "gra")]);

        WordMeaning.Find(engine, new PhraseBook([]), "NEW GAME", 4, 4);

        Assert.Equal(("New game", "game"), (engine.Text, engine.Word));
    }

    private static WordMeaning? Find(string word, string alone, params (int, string)[] pieces) => WordMeaning.Find(
        new Engine(alone, pieces),
        new PhraseBook([KeyValuePair.Create("guard", "wartownik")]),
        Text,
        Text.IndexOf(word, StringComparison.Ordinal),
        word.Length);

    private sealed class Engine(string alone, IReadOnlyList<(int Start, string Text)> pieces) : IPartTranslator
    {
        public string? Text { get; private set; }

        public string? Word { get; private set; }

        public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Word = Assert.Single(texts);
            return [alone];
        }

        public IReadOnlyList<(int Start, string Text)> TranslatePart(string text, int start, int length)
        {
            Text = text;
            return pieces;
        }

        public void Dispose()
        {
        }
    }
}
