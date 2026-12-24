using Glossover.Core.Text;

namespace Glossover.Core.Tests;

public class ReadingDirectionTests
{
    [Theory]
    [InlineData("حفظ الإعدادات؟", true)]
    [InlineData("שמירת ההגדרות", true)]
    [InlineData("NPC حارس البوابة الشمالية", true)]
    [InlineData("Save the settings", false)]
    [InlineData("The word سلام means peace", false)]
    [InlineData("120 / 300", false)]
    [InlineData("", false)]
    public void Follows_most_of_the_letters(string text, bool isRightToLeft) =>
        Assert.Equal(isRightToLeft, ReadingDirection.IsRightToLeft(text));

    // The first text is written as it is seen, from left to right
    [Theory]
    [InlineData("حفظ", "ظ", "ف", "ح")]
    [InlineData("المستوى 25 من 100", "100 ", "نم", " 25 ", "ىوتسملا")]
    [InlineData("الساعة 10:30", "10:30 ", "ةعاسلا")]
    [InlineData("سعر 3.5%", "%3.5 ", "رعس")]
    [InlineData("افتح Google Chrome الآن", "نآلا", " Google Chrome ", "حتفا")]
    [InlineData("اضغط (E) الآن", "نآلا", " (E) ", "طغضا")]
    public void Restores_the_order_of_reading(string text, params string[] seen) =>
        Assert.Equal(text, ReadingDirection.FromVisual(string.Concat(seen)));
}
