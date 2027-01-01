using Glossover.Core.Imaging;
using Glossover.Core.Text;

namespace Glossover.Core.Tests;

public class ColumnGrouperTests
{
    // 20 px per letter
    private static TextLine Column(string text, int x, int y = 0, int width = 24) =>
        new(text, new PixelRect(x, y, width, text.Length * 20)) { IsVertical = true };

    private static string[] Group(params TextLine[] lines) =>
        [.. LineGrouper.Group(lines).Select(block => block.Text)];

    [Fact]
    public void Speech_bubble_is_read_from_the_right()
    {
        var block = Assert.Single(LineGrouper.Group(
            [Column("ものだ。", 0), Column("伝説の勇者の", 30), Column("この剣は", 60)]));

        Assert.Equal("この剣は伝説の勇者のものだ。", block.Text);
        Assert.Equal(new PixelRect(0, 0, 84, 120), block.Bounds);
        Assert.True(block.IsVertical);
        Assert.True(block.IsCentered);
        Assert.False(block.IsLabel);
        Assert.Equal(24, block.LineHeight);
    }

    [Fact]
    public void Separate_bubbles_do_not_mix() =>
        Assert.Equal(
            ["もう遅いから帰ろう。", "絶対に許さないぞ！", "手紙が来た"],
            Group(
                Column("もう遅いから", 230), Column("帰ろう。", 200),
                Column("絶対に", 130), Column("許さないぞ！", 100),
                Column("手紙が来た", 215, y: 200)));

    [Fact]
    public void Pronunciation_is_covered_but_not_translated()
    {
        var block = Assert.Single(LineGrouper.Group(
            [Column("絶対に", 40), Column("ぜったい", 65, y: 2, width: 11), Column("許さないぞ！", 10)]));

        Assert.Equal("絶対に許さないぞ！", block.Text);
        Assert.Equal(new PixelRect(10, 0, 66, 120), block.Bounds);
        Assert.Equal(2, block.Lines.Count);
    }

    [Fact]
    public void Parts_of_a_column_are_joined() =>
        Assert.Equal(["でも……もう一生ない"], Group(Column("でも……", 30), Column("もう一生", 30, y: 84), Column("ない", 0)));

    [Fact]
    public void Texts_under_one_another_stay_separate() =>
        Assert.Equal(
            ["だいたいなんで", "好きなのかな"],
            Group(
                Column("だいたい", 30), Column("なんで", 0),
                Column("好きな", 30, y: 84), Column("のかな", 0, y: 84)));

    [Fact]
    public void Lone_letter_belongs_to_its_bubble() =>
        Assert.Equal(["やったね"], Group(Column("やった", 30), new TextLine("ね", new PixelRect(0, 0, 24, 24))));

    [Fact]
    public void Rows_beside_columns_stay_rows()
    {
        var blocks = LineGrouper.Group([Column("この剣は", 300), new TextLine("第1話", new PixelRect(0, 0, 60, 24))]);

        Assert.Equal([true, false], blocks.Select(block => block.IsVertical));
    }
}
