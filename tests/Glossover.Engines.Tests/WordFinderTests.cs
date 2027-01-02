using Glossover.Engines.Text;

namespace Glossover.Engines.Tests;

public class WordFinderTests
{
    [Theory]
    [InlineData("Don't open the gate.", 1, "Don't")]
    [InlineData("Don't open the gate.", 15, "gate")]
    [InlineData("Don't open the gate.", 18, "gate")]
    [InlineData("城門の衛兵は、隊長の手紙", 0, "城門")]
    [InlineData("城門の衛兵は、隊長の手紙", 4, "衛兵")]
    [InlineData("守卫不会让你通过城门。", 9, "城门")]
    public void Finds_the_word_at_a_letter(string text, int index, string word)
    {
        var (start, length) = WordFinder.Find(text, index)!.Value;

        Assert.Equal(word, text.Substring(start, length));
    }

    [Theory]
    [InlineData("He walked into the sea.", "alked int", "walked into")]
    [InlineData("He walked into the sea.", " walked ", "walked")]
    [InlineData("He walked into the sea.", "a.", "sea")]
    [InlineData("城門の衛兵は", "門の衛", "城門の衛兵")]
    public void Finds_all_marked_words(string text, string marked, string words)
    {
        var (start, length) = WordFinder.FindAll(
            text, text.IndexOf(marked, StringComparison.Ordinal), marked.Length)!.Value;

        Assert.Equal(words, text.Substring(start, length));
    }

    [Fact]
    public void Finds_no_words_in_a_space() => Assert.Null(WordFinder.FindAll("a - b", 1, 3));

    [Theory]
    [InlineData(5)]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(-1)]
    public void Finds_nothing_between_words(int index) => Assert.Null(WordFinder.Find("Don't open the gate.", index));
}
