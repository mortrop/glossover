using Glossover.Core.Live;
using Glossover.Core.Overlay;
using Glossover.Core.Text;

namespace Glossover.Core.Tests;

public class TranscriptTests
{
    private readonly Clock _clock = new();
    private readonly Transcript _transcript;

    public TranscriptTests() => _transcript = new Transcript(_clock, capacity: 4);

    private IEnumerable<string> All => _transcript.Lines.Select(line => line.Source);

    private IEnumerable<string> Current => _transcript.Lines.Where(line => line.IsCurrent).Select(line => line.Source);

    [Fact]
    public void New_texts_are_added_at_the_end_and_old_ones_stay()
    {
        Show("Who are you?");
        Show("A traveller.", "Let me in.");

        Assert.Equal(["Who are you?", "A traveller.", "Let me in."], All);
        Assert.Equal(["A traveller.", "Let me in."], Current);
        Assert.Equal("<A traveller.>", _transcript.Lines[1].Translation);
    }

    [Fact]
    public void A_dialogue_that_grows_stays_one_text()
    {
        Show("Menu", "Bring me");
        Show("Menu", "Bring me three herbs");
        Show("Menu", "Bring me three herbs from the forest.");

        Assert.Equal(["Menu", "Bring me three herbs from the forest."], All);
    }

    [Fact]
    public void A_letter_read_differently_does_not_make_a_new_text()
    {
        Show("The guard at the gate will not let you pass.");
        Show("The guard at the gale will not let you pass.");

        Assert.Single(All);
    }

    [Fact]
    public void A_text_that_is_lost_for_a_moment_keeps_its_place()
    {
        Show("Health", "Who are you?");
        Show("Who are you?");
        _clock.Advance(500);
        Show("Who are you?", "Health");

        Assert.Equal(["Health", "Who are you?"], All);
        Assert.Equal(All, Current);
    }

    [Fact]
    public void A_text_that_comes_back_later_is_the_newest()
    {
        Show("Yes.");
        Show("Are you sure?");
        _clock.Advance(5000);
        Show("Yes.");

        Assert.Equal(["Are you sure?", "Yes."], All);
        Assert.Equal(["Yes."], Current);
    }

    [Fact]
    public void The_oldest_texts_are_forgotten()
    {
        foreach (var text in new[] { "one", "two", "three", "four", "five" }) Show(text);

        Assert.Equal(["two", "three", "four", "five"], All);
    }

    private void Show(params string[] texts) => _transcript.Update(texts.Select(text => new TranslatedBlock(
        new TextBlock(text, default, []), $"<{text}>", default, 16, default, IsPlain: true)));

    private sealed class Clock : TimeProvider
    {
        private long _now;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => _now;

        public void Advance(int milliseconds) => _now += milliseconds;
    }
}
