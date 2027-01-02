using System.Net;
using Glossover.Core.Translation;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

public class OnlineTranslatorTests
{
    private static readonly OnlineModel Model = new(new Uri("https://example.com/v1/"), "small", "secret");

    private readonly FakeMeter _meter = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void Sends_the_texts_and_reads_the_answer()
    {
        var service = new FakeService(texts => texts.ToDictionary(t => t.Key, t => $"<{t.Value}>"));

        var result = Create(service).Translate(["one", "two"], Token);

        Assert.Equal(["<one>", "<two>"], result);
        Assert.Equal("https://example.com/v1/chat/completions", service.Address);
        Assert.Equal("Bearer secret", service.Authorization);
        Assert.Contains("from English to Polish", service.Instructions);
        Assert.Equal(15, _meter.Tokens);
    }

    [Fact]
    public void Splits_many_texts_and_keeps_their_order()
    {
        var service = new FakeService(texts => texts);
        string[] texts = [.. Enumerable.Range(0, 60).Select(i => $"text {i}")];

        Assert.Equal(texts, Create(service).Translate(texts, Token));
        Assert.Equal(3, service.Requests);
    }

    [Fact]
    public void Asks_again_for_a_text_that_was_skipped()
    {
        var service = new FakeService(texts => new() { [texts.Keys.First()] = texts.Values.First() });

        Assert.Equal(["one", "two"], Create(service).Translate(["one", "two"], Token));
        Assert.Equal(2, service.Requests);
    }

    [Theory]
    [InlineData("<think>{ hmm }</think> {\"1\": \"raz\"}")]
    [InlineData("```json\n{\"1\": \"raz\"}\n```")]
    public void Finds_the_object_among_other_text(string answer) =>
        Assert.Equal(["raz"], Create(new FakeService(answer)).Translate(["one"], Token));

    [Theory]
    [InlineData("Sorry, I cannot do that.")]
    [InlineData("{\"1\": ")]
    [InlineData("{\"1\": 5}")]
    [InlineData("")]
    public void Other_answers_are_a_problem(string answer) =>
        Assert.Equal(OnlineProblem.BadAnswer, FailWith(new FakeService(answer)));

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, OnlineProblem.KeyRejected)]
    [InlineData(HttpStatusCode.TooManyRequests, OnlineProblem.LimitReached)]
    [InlineData(HttpStatusCode.NotFound, OnlineProblem.WrongModel)]
    [InlineData(HttpStatusCode.BadRequest, OnlineProblem.WrongModel)]
    [InlineData(HttpStatusCode.ServiceUnavailable, OnlineProblem.Unreachable)]
    public void Explains_errors_of_the_service(HttpStatusCode status, OnlineProblem problem) =>
        Assert.Equal(problem, FailWith(new FakeService("") { Status = _ => status }));

    [Fact]
    public void Tries_other_settings_when_thinking_cannot_be_turned_off()
    {
        var service = new FakeService(texts => texts)
        {
            Status = effort => effort is null ? HttpStatusCode.OK : HttpStatusCode.BadRequest,
        };
        var translator = Create(service);

        translator.Translate(["one"], Token);
        Assert.Equal(3, service.Requests);

        translator.Translate(["two"], Token);
        Assert.Equal(4, service.Requests);
    }

    [Fact]
    public void Sends_the_last_lines_of_a_dialogue_again()
    {
        var clock = new Clock();
        var service = new FakeService(texts => texts.ToDictionary(t => t.Key, t => $"<{t.Value}>"));
        var translator = new OnlineTranslator(new HttpClient(service), Model, _meter, "en", "pl", clock);

        foreach (var line in new[] { "a", "b", "c", "d", "e", "f" }) translator.Translate([line], Token);
        Assert.Equal(["b", "<b>", "c", "<c>", "d", "<d>", "e", "<e>", "f"], service.Conversation);

        translator.Translate([new string('x', 1000)], Token);
        translator.Translate(["g"], Token);
        Assert.DoesNotContain(service.Conversation, text => text.Contains("xxx"));

        clock.Now += TimeSpan.FromMinutes(2);
        translator.Translate(["h"], Token);
        Assert.Equal(["h"], service.Conversation);
    }

    [Fact]
    public void Texts_outside_of_a_dialogue_are_sent_alone()
    {
        var service = new FakeService(texts => texts);
        var translator = Create(service);

        translator.Translate(["a"], Token);
        translator.Translate(["b"], Token);

        Assert.Equal(["b"], service.Conversation);
    }

    [Fact]
    public void Sends_nothing_over_the_users_limit()
    {
        var service = new FakeService(texts => texts);
        _meter.CanSend = false;

        Assert.Equal(OnlineProblem.OwnLimitReached, FailWith(service));
        Assert.Equal(0, service.Requests);
    }

    [Fact]
    public void A_cancelled_translation_is_not_a_problem_of_the_service()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => Create(new FakeService(texts => texts)).Translate(["one"], source.Token));
    }

    [Theory]
    [InlineData("https://api.openai.com/v1", true)]
    [InlineData("http://localhost:11434/v1", true)]
    [InlineData("http://127.0.0.1:1234/v1", true)]
    [InlineData("http://example.com/v1", false)]
    [InlineData("ftp://example.com", false)]
    public void Only_encrypted_or_local_addresses_are_safe(string address, bool isSafe) =>
        Assert.Equal(isSafe, OnlineModel.IsSafe(new Uri(address)));

    [Fact]
    public void The_key_is_not_printed() => Assert.DoesNotContain("secret", Model.ToString());

    private OnlineTranslator Create(FakeService service) => new(new HttpClient(service), Model, _meter, "en", "pl");

    private OnlineProblem FailWith(FakeService service) =>
        Assert.Throws<TranslationUnavailableException>(() => Create(service).Translate(["one"], Token)).Problem;

    private sealed class Clock : TimeProvider
    {
        public TimeSpan Now { get; set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Now.Ticks;
    }
}
