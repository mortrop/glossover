using Glossover.Core.Imaging;
using Glossover.Core.Text;

namespace Glossover.Core.Tests;

public class LineGrouperTests
{
    // 10 px per character, 20 px high, 30 px from line to line
    private static TextLine Line(string text, int row, int x = 0) =>
        new(text, new PixelRect(x, row * 30, text.Length * 10, 20));

    private static string[] Group(params TextLine[] lines) =>
        [.. LineGrouper.Group(lines).Select(block => block.Text)];

    [Fact]
    public void Wrapped_sentence_becomes_one_block()
    {
        var blocks = LineGrouper.Group(
        [
            Line("The guard will not let you", 0),
            Line("pass without a letter.", 1),
        ]);

        var block = Assert.Single(blocks);
        Assert.Equal("The guard will not let you pass without a letter.", block.Text);
        Assert.Equal(new PixelRect(0, 0, 260, 50), block.Bounds);
    }

    [Fact]
    public void Line_wrapped_before_a_name_is_joined() =>
        Assert.Equal(
            ["You should go and speak to Margaret about it."],
            Group(Line("You should go and speak to", 0), Line("Margaret about it.", 1)));

    [Fact]
    public void Lines_that_start_on_the_right_are_joined()
    {
        const string First = "الحارس لن يسمح لك بالمرور من", Second = "هنا بدون رسالة";

        var block = Assert.Single(LineGrouper.Group(
            [Line(First, 0, x: 100), Line(Second, 1, x: 100 + 10 * (First.Length - Second.Length))]));

        Assert.Equal($"{First} {Second}", block.Text);
        Assert.False(block.IsCentered);
    }

    [Fact]
    public void Parts_of_a_row_are_joined_from_the_right() =>
        Assert.Equal(["ابحث عن المفتاح"], Group(Line("المفتاح", 0), Line("ابحث عن", 0, x: 72)));

    [Fact]
    public void Menu_entries_stay_separate() =>
        Assert.Equal(
            ["New game", "Load game", "Settings", "Exit"],
            Group(Line("New game", 0), Line("Load game", 1), Line("Settings", 2), Line("Exit", 3)));

    [Fact]
    public void Long_entries_of_a_list_stay_separate()
    {
        string[] tasks =
        [
            "Return the stolen sword to the smith",
            "Collect five healing herbs in the wood",
            "Speak to the guard at the northern gate",
        ];

        Assert.Equal(tasks, Group([.. tasks.Select((task, row) => Line(task, row))]));
    }

    [Fact]
    public void Lines_of_a_chat_stay_separate()
    {
        string[] lines =
        [
            "You receive item: [Red Mageweave Bag]",
            "You receive item: [Red Mageweave Bag]",
            "You receive loot: [Tough Hunk of Bread]",
        ];

        Assert.Equal(lines, Group([.. lines.Select((line, row) => Line(line, row))]));
    }

    [Fact]
    public void Numbered_titles_stay_separate()
    {
        string[] titles = ["43 The Ogres of the Old Mountain", "45 A New Cloak", "46 Return to the Witch Doctor"];

        Assert.Equal(titles, Group([.. titles.Select((title, row) => Line(title, row))]));
    }

    [Fact]
    public void Numbers_and_badges_in_a_list_stay_separate() =>
        Assert.Equal(
            ["41", "The Crown of Will", "ELITE", "42", "Skullsplitter Tusks"],
            Group(
                Line("41", 0), Line("The Crown of Will", 0, x: 22), Line("ELITE", 0, x: 194),
                Line("42", 1), Line("Skullsplitter Tusks", 1, x: 22)));

    [Fact]
    public void German_paragraph_is_joined() =>
        Assert.Single(Group(
            Line("Die Wache am Tor lässt dich ohne", 0),
            Line("Brief des Kapitäns im Hafen nicht", 1),
            Line("Durch das Tor gehen.", 2)));

    [Fact]
    public void Paragraph_with_a_name_at_the_start_of_a_line_is_joined() =>
        Assert.Single(Group(
            Line("You should go and speak to", 0), Line("Margaret or perhaps to the", 1), Line("guard about it.", 2)));

    [Fact]
    public void Number_after_a_sentence_stays_separate() =>
        Assert.Equal(["40 We have been robbed!", "41"], Group(Line("40 We have been robbed!", 0), Line("41", 1)));

    [Fact]
    public void Two_speakers_stay_separate() =>
        Assert.Equal(
            ["- Where have you been all day?", "- At the harbour, as usual."],
            Group(Line("- Where have you been all day?", 0), Line("- At the harbour, as usual.", 1)));

    [Fact]
    public void Columns_do_not_mix() =>
        Assert.Equal(
            ["the left column goes on", "the right column goes on"],
            Group(
                Line("the left column", 0), Line("the right column", 0, x: 600),
                Line("goes on", 1), Line("goes on", 1, x: 600)));

    [Fact]
    public void Bold_heading_does_not_join_the_text_above() =>
        Assert.Equal(
            ["Choose what this program can see.", "Delete all my files"],
            Group(
                Line("Choose what this program can see.", 0) with { IsBold = false },
                Line("Delete all my files", 1) with { IsBold = true }));

    [Fact]
    public void Sentence_with_bold_words_stays_whole() =>
        Assert.Equal(
            ["You will lose all your progress if you leave now."],
            Group(
                Line("You will lose all your progress", 0) with { IsBold = true },
                Line("if you leave now.", 1) with { IsBold = false }));

    [Fact]
    public void Line_of_unknown_weight_can_join() =>
        Assert.Equal(
            ["You should go and speak to Margaret about it."],
            Group(
                Line("You should go and speak to", 0) with { IsBold = true },
                Line("Margaret about it.", 1)));

    [Fact]
    public void Centered_subtitles_are_joined() =>
        Assert.Equal(
            ["I told you not to go there, but you never listen."],
            Group(Line("I told you not to go there,", 0), Line("but you never listen.", 1, x: 30)));

    [Fact]
    public void Distant_paragraphs_stay_separate() =>
        Assert.Equal(2, Group(Line("the first one ends", 0), Line("the second one starts", 3)).Length);

    [Fact]
    public void Word_split_with_a_hyphen_is_repaired() =>
        Assert.Equal(["an old transmission"], Group(Line("an old trans-", 0), Line("mission", 1)));

    [Fact]
    public void Japanese_lines_are_joined_without_a_space() =>
        Assert.Equal(
            ["北の門の衛兵は通してくれません"],
            Group(Line("北の門の衛兵は通", 0), Line("してくれません", 1)));

    [Fact]
    public void Words_found_separately_are_joined()
    {
        TextLine[] words =
        [
            new("game", new PixelRect(83, 118, 60, 21)),
            new("Load", new PixelRect(39, 118, 54, 18)),
            new("Help", new PixelRect(160, 118, 54, 18)),
        ];

        Assert.Equal(["Load game", "Help"], Group(words));
    }

    [Fact]
    public void No_lines_give_no_blocks() => Assert.Empty(Group());
}
