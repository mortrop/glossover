using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class TranslationHistoryTests
{
    private readonly TranslationHistory _history = new(TimeProvider.System, capacity: 3);

    private IEnumerable<string> Sources => _history.Entries.Select(entry => entry.Source);

    [Fact]
    public void Starts_with_the_newest_and_forgets_the_oldest()
    {
        foreach (var text in new[] { "one", "two", "three", "four" }) _history.Add(text, "");

        Assert.Equal(["four", "three", "two"], Sources);
    }

    [Fact]
    public void A_repeated_text_moves_to_the_top()
    {
        _history.Add("one", "raz");
        _history.Add("two", "dwa");
        _history.Add("one", "jeden");

        Assert.Equal(["one", "two"], Sources);
        Assert.Equal("jeden", _history.Entries[0].Translation);
    }

    [Fact]
    public void A_growing_dialogue_is_kept_once()
    {
        _history.Add("Wait.", "Czekaj.");
        _history.Add("Wait. I know you.", "Czekaj. Znam cię.");

        Assert.Equal(["Wait. I know you."], Sources);
    }
}
