using System.Net;
using System.Text;
using System.Text.Json;
using Glossover.Core.Translation;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

public class OnlineTranslatorTests
{
    private static readonly OnlineModel Model = new(new Uri("https://example.com/v1/"), "small", "secret");

    private readonly Meter _meter = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void Sends_the_texts_and_reads_the_answer()
    {
        var service = new Service(texts => texts.ToDictionary(t => t.Key, t => $"<{t.Value}>"));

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
        var service = new Service(texts => texts);
        string[] texts = [.. Enumerable.Range(0, 60).Select(i => $"text {i}")];

        Assert.Equal(texts, Create(service).Translate(texts, Token));
        Assert.Equal(3, service.Requests);
    }

    [Fact]
    public void Asks_again_for_a_text_that_was_skipped()
    {
        var service = new Service(texts => new() { [texts.Keys.First()] = texts.Values.First() });

        Assert.Equal(["one", "two"], Create(service).Translate(["one", "two"], Token));
        Assert.Equal(2, service.Requests);
    }

    [Theory]
    [InlineData("<think>{ hmm }</think> {\"1\": \"raz\"}")]
    [InlineData("```json\n{\"1\": \"raz\"}\n```")]
    public void Finds_the_object_among_other_text(string answer) =>
        Assert.Equal(["raz"], Create(new Service(answer)).Translate(["one"], Token));

    [Theory]
    [InlineData("Sorry, I cannot do that.")]
    [InlineData("{\"1\": ")]
    [InlineData("{\"1\": 5}")]
    [InlineData("")]
    public void Other_answers_are_a_problem(string answer) =>
        Assert.Equal(OnlineProblem.BadAnswer, FailWith(new Service(answer)));

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, OnlineProblem.KeyRejected)]
    [InlineData(HttpStatusCode.TooManyRequests, OnlineProblem.LimitReached)]
    [InlineData(HttpStatusCode.NotFound, OnlineProblem.WrongModel)]
    [InlineData(HttpStatusCode.BadRequest, OnlineProblem.WrongModel)]
    [InlineData(HttpStatusCode.ServiceUnavailable, OnlineProblem.Unreachable)]
    public void Explains_errors_of_the_service(HttpStatusCode status, OnlineProblem problem) =>
        Assert.Equal(problem, FailWith(new Service("") { Status = _ => status }));

    [Fact]
    public void Tries_other_settings_when_thinking_cannot_be_turned_off()
    {
        var service = new Service(texts => texts)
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
        var service = new Service(texts => texts.ToDictionary(t => t.Key, t => $"<{t.Value}>"));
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
        var service = new Service(texts => texts);
        var translator = Create(service);

        translator.Translate(["a"], Token);
        translator.Translate(["b"], Token);

        Assert.Equal(["b"], service.Conversation);
    }

    [Fact]
    public void Sends_nothing_over_the_users_limit()
    {
        var service = new Service(texts => texts);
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
            () => Create(new Service(texts => texts)).Translate(["one"], source.Token));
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

    private OnlineTranslator Create(Service service) => new(new HttpClient(service), Model, _meter, "en", "pl");

    private OnlineProblem FailWith(Service service) =>
        Assert.Throws<TranslationUnavailableException>(() => Create(service).Translate(["one"], Token)).Problem;

    private sealed class Meter : IUsageMeter
    {
        private long _tokens;

        public long Tokens => _tokens;

        public bool CanSend { get; set; } = true;

        public void Add(long tokens) => Interlocked.Add(ref _tokens, tokens);
    }

    private sealed class Clock : TimeProvider
    {
        public TimeSpan Now { get; set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Now.Ticks;
    }

    // Answers like a real service, without the internet
    private sealed class Service(Func<Dictionary<string, string>, string> answer) : HttpMessageHandler
    {
        private int _requests;

        public Service(string answer)
            : this(_ => answer)
        {
        }

        public Service(Func<Dictionary<string, string>, Dictionary<string, string>> translate)
            : this(texts => JsonSerializer.Serialize(translate(texts)))
        {
        }

        public int Requests => _requests;

        public string? Address { get; private set; }

        public string? Authorization { get; private set; }

        public string? Instructions { get; private set; }

        /// <summary>First texts of all messages of the last request.</summary>
        public List<string> Conversation { get; private set; } = [];

        /// <summary>Chooses the status by the requested amount of thinking.</summary>
        public Func<string?, HttpStatusCode> Status { get; init; } = _ => HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requests);
            Address = request.RequestUri!.AbsoluteUri;
            Authorization = request.Headers.Authorization?.ToString();

            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            var messages = body.RootElement.GetProperty("messages");
            Instructions = messages[0].GetProperty("content").GetString();
            var objects = messages.EnumerateArray().Skip(1)
                .Select(message => JsonSerializer.Deserialize<Dictionary<string, string>>(message.GetProperty("content").GetString()!)!)
                .ToList();
            var texts = objects[^1];
            Conversation = [.. objects.Select(item => item.Values.First())];
            var effort = body.RootElement.TryGetProperty("reasoning_effort", out var value) ? value.GetString() : null;

            var content = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { role = "assistant", content = answer(texts) } } },
                usage = new { prompt_tokens = 10, completion_tokens = 5 },
            });
            return new HttpResponseMessage(Status(effort))
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json"),
            };
        }
    }
}
