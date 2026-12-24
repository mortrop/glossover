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
}
