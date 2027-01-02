using Glossover.Windows;

namespace Glossover.App.Tests;

public class WindowsVoicesTests
{
    [Fact]
    public async Task Reads_with_a_voice_of_Windows()
    {
        var voices = new WindowsVoices();
        Assert.SkipUnless(await voices.CanSpeakAsync("en"), "This Windows has no English voice.");
        var path = Path.GetTempFileName();

        voices.Save(path, "The guard at the gate", "en");

        // A second of speech, and not only the header of the file
        Assert.True(new FileInfo(path).Length > 20_000);
        Assert.False(await voices.CanSpeakAsync("xx"));
        File.Delete(path);
    }
}
