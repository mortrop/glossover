using Glossover.Core.Speech;

namespace Glossover.Core.Tests;

public class SpeakerTests
{
    [Theory]
    [InlineData("en", true)]
    [InlineData("zh_hant", true)]
    [InlineData("no", true)]
    [InlineData("ja", false)]
    public async Task Knows_the_languages_by_all_their_codes(string language, bool canSpeak) =>
        Assert.Equal(canSpeak, await new FakeSpeaker().CanSpeakAsync(language));

    [Fact]
    public async Task Has_no_voices_when_the_system_cannot_speak() =>
        Assert.False(await new FakeSpeaker { IsBroken = true }.CanSpeakAsync("en"));

    [Fact]
    public async Task Stops_the_earlier_text_before_the_next_one()
    {
        var speaker = new FakeSpeaker();

        speaker.Stop();
        speaker.Speak("One", "en");
        speaker.Speak("Two", "zh_hant");
        speaker.Stop();
        speaker.Stop();
        await speaker.Ended.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(["silence", "One en", "silence", "Two zh", "silence"], speaker.Done);
    }

    private sealed class FakeSpeaker : Speaker
    {
        public bool IsBroken { get; init; }

        public List<string> Done { get; } = [];

        public TaskCompletionSource Ended { get; } = new();

        protected override IEnumerable<string> FindLanguages() =>
            IsBroken ? throw new DllNotFoundException() : ["en-GB", "cmn", "nb"];

        protected override void Say(string text, string language) => Done.Add($"{text} {language}");

        protected override void Silence()
        {
            Done.Add("silence");
            if (Done.Count == 5) Ended.SetResult();
        }
    }
}
