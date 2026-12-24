using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class CachedTranslatorTests
{
    private readonly FakeEngine _engine = new();
    private readonly PhraseBook _phrases = new([new("Back", "Wstecz")]);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void Asks_the_engine_only_once_for_a_text()
    {
        var translator = new CachedTranslator(_engine, _phrases);

        translator.Translate(["one", "two", "one"], Token);
        var result = translator.Translate(["two", "three"], Token);

        Assert.Equal(["<two>", "<three>"], result);
        Assert.Equal(["one", "two", "three"], _engine.Received);
    }

    [Fact]
    public void Prefers_the_phrase_book()
    {
        var translator = new CachedTranslator(_engine, _phrases);

        Assert.Equal(["Wstecz", "WSTECZ", "Wstecz..."], translator.Translate(["Back", "BACK", "back..."], Token));
        Assert.Empty(_engine.Received);
    }

    [Fact]
    public void Hides_capitals_from_the_engine()
    {
        var translator = new CachedTranslator(_engine, _phrases);

        Assert.Equal(["<THE OLD MILL>", "<NASA>"], translator.Translate(["THE OLD MILL", "NASA"], Token));
        Assert.Equal(["The old mill", "NASA"], _engine.Received);
    }

    [Fact]
    public void Forgets_the_oldest_text_when_full()
    {
        var translator = new CachedTranslator(_engine, _phrases, capacity: 2);

        translator.Translate(["one", "two"], Token);
        translator.Translate(["one"], Token);
        translator.Translate(["three"], Token);
        translator.Translate(["one", "two"], Token);

        Assert.Equal(["one", "two", "three", "two"], _engine.Received);
    }

    [Fact]
    public void Built_in_phrases_can_be_loaded()
    {
        Assert.Equal("Nowa gra", PhraseBook.Load("en", "pl").Find("New Game"));
        Assert.Null(PhraseBook.Load("en", "xx").Find("New Game"));
    }

    private sealed class FakeEngine : ITranslator
    {
        public List<string> Received { get; } = [];

        public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Received.AddRange(texts);
            return [.. texts.Select(text => $"<{text}>")];
        }

        public void Dispose()
        {
        }
    }
}
