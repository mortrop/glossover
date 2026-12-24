using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class FallbackTranslatorTests
{
    private readonly Clock _clock = new();
    private readonly Engine _online = new("online");
    private readonly Engine _offline = new("offline");

    [Fact]
    public void Translates_online_when_it_works()
    {
        var translator = new FallbackTranslator(_online, _offline, _clock);

        Assert.Equal(["online text"], translator.Translate(["text"], TestContext.Current.CancellationToken));
        Assert.Null(translator.Problem);
    }

    [Fact]
    public void Translates_offline_after_a_failure_and_tries_again_later()
    {
        var translator = new FallbackTranslator(_online, _offline, _clock);
        _online.Problem = OnlineProblem.KeyRejected;

        Assert.Equal(["offline text"], translator.Translate(["text"], TestContext.Current.CancellationToken));
        Assert.Equal(OnlineProblem.KeyRejected, translator.Problem);

        _online.Problem = null;
        Assert.Equal(["offline text"], translator.Translate(["text"], TestContext.Current.CancellationToken));
        Assert.Equal(1, _online.Calls);

        _clock.Now += TimeSpan.FromMinutes(1);
        Assert.Equal(["online text"], translator.Translate(["text"], TestContext.Current.CancellationToken));
        Assert.Null(translator.Problem);
    }

    private sealed class Clock : TimeProvider
    {
        public TimeSpan Now { get; set; } = TimeSpan.FromHours(1);

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Now.Ticks;
    }

    private sealed class Engine(string name) : ITranslator
    {
        public OnlineProblem? Problem { get; set; }

        public int Calls { get; private set; }

        public IReadOnlyList<string> Translate(
            IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Problem is { } problem) throw new TranslationUnavailableException(problem);
            return [.. texts.Select(text => $"{name} {text}")];
        }

        public void Dispose()
        {
        }
    }
}
