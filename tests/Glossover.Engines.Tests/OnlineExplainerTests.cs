using System.Net;
using Glossover.Core.Translation;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

public class OnlineExplainerTests
{
    private const string Text = "He kicked the bucket last winter.";

    private static readonly OnlineModel Model = new(new Uri("https://example.com/v1/"), "small", "secret");

    private readonly FakeMeter _meter = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sends_the_part_with_its_text()
    {
        var service = new FakeService(question => $"{question["part"]} / {question["text"]}");

        var answer = await Create(service).ExplainAsync(Text, "kicked the bucket", Token);

        Assert.Equal($"kicked the bucket / {Text}", answer);
        Assert.Contains("text in English", service.Instructions);
        Assert.Contains("Write in Polish", service.Instructions);
        Assert.Equal(15, _meter.Tokens);
    }

    [Theory]
    [InlineData("<think>An idiom.</think>\n\nUmarł.")]
    [InlineData("**Umarł**.\n")]
    public async Task Returns_the_explanation_alone(string answer) =>
        Assert.Equal("Umarł.", await Create(new FakeService(answer)).ExplainAsync(Text, Text, Token));

    [Theory]
    [InlineData("", HttpStatusCode.OK, OnlineProblem.BadAnswer)]
    [InlineData("Umarł.", HttpStatusCode.Unauthorized, OnlineProblem.KeyRejected)]
    public async Task Says_what_is_wrong(string answer, HttpStatusCode status, OnlineProblem problem)
    {
        var explainer = Create(new FakeService(answer) { Status = _ => status });

        var error = await Assert.ThrowsAsync<TranslationUnavailableException>(() => explainer.ExplainAsync(Text, Text, Token));

        Assert.Equal(problem, error.Problem);
    }

    private OnlineExplainer Create(FakeService service) => new(new HttpClient(service), Model, _meter, "en", "pl");
}
