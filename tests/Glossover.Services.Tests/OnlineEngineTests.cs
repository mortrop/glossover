using System.Net;
using System.Net.Http;
using System.Text;

namespace Glossover.Services.Tests;

public sealed class OnlineEngineTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;
    private readonly Clock _clock = new();

    private static OnlineSettings Ready => new OnlineSettings { IsEnabled = true }
        .With(new OnlineSettings().Account.WithKey("sk-secret"));

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Is_off_until_the_user_turns_it_on()
    {
        var engine = Create();

        Assert.False(engine.Settings.IsEnabled);
        Assert.Null(engine.Create("en", "pl"));

        engine.Save(Ready with { IsEnabled = false });
        Assert.Null(engine.Create("en", "pl"));
        Assert.Null(engine.CreateExplainer("en", "pl"));

        engine.Save(Ready);
        Assert.NotNull(engine.Create("en", "pl"));
        Assert.NotNull(engine.CreateExplainer("en", "pl"));
    }

    [Fact]
    public void Keeps_the_key_encrypted()
    {
        Create().Save(Ready);

        Assert.All(Directory.GetFiles(_folder), file => Assert.DoesNotContain("sk-secret", File.ReadAllText(file)));
        Assert.Equal("sk-secret", Create().Settings.Account.ReadKey());
    }

    [Fact]
    public void A_key_does_not_work_with_another_server()
    {
        var account = new OnlineAccount("https://one.example/v1", "model").WithKey("secret");

        Assert.Equal("secret", (account with { Address = "https://one.example/v2" }).ReadKey());
        Assert.Null((account with { Address = "https://two.example/v1" }).ReadKey());
    }

    [Fact]
    public void Every_service_has_its_own_account()
    {
        var other = Ready with { Service = OnlineService.Google };

        Assert.Null(other.Account.ReadKey());
        Assert.Equal("gemini-3.5-flash-lite", other.Account.Model);
        Assert.Equal("sk-secret", (other with { Service = "OpenAI" }).Account.ReadKey());
    }

    [Fact]
    public void The_address_of_a_known_service_cannot_be_changed_in_the_file()
    {
        var settings = Ready.With(Ready.Account with { Address = "https://evil.example/v1" });

        Assert.Equal("https://api.openai.com/v1", settings.Account.Address);
    }

    [Theory]
    [InlineData("OpenAI", null, null, OnlineGap.Key)]
    [InlineData("OpenRouter", null, null, OnlineGap.Model)]
    [InlineData("Ollama", "http://localhost:11434/v1", "gemma", OnlineGap.None)]
    [InlineData("Other", "http://example.com/v1", "model", OnlineGap.Address)]
    [InlineData("Other", "https://", "model", OnlineGap.Address)]
    public void Knows_what_is_missing(string service, string? address, string? model, OnlineGap gap)
    {
        var engine = Create();
        var settings = new OnlineSettings { Service = service };
        if (address is not null) settings = settings.With(new OnlineAccount(address, model!));

        engine.Save(settings);

        Assert.Equal(gap, engine.Gap);
    }

    [Fact]
    public void Counts_the_use_and_starts_again_every_month()
    {
        var engine = Create();
        engine.Save(Ready with { MonthlyLimit = 100 });

        engine.Create("en", "pl")!.Translate(["one"], TestContext.Current.CancellationToken);
        Assert.Equal(70, Create().UsedThisMonth);
        Assert.True(engine.CanSend);

        engine.Add(70);
        Assert.False(engine.CanSend);

        _clock.Now = _clock.Now.AddMonths(1);
        Assert.Equal(0, engine.UsedThisMonth);
        Assert.True(engine.CanSend);
    }

    private OnlineEngine Create() => new(_clock, _folder, new Service());

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Service : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    { "choices": [{ "message": { "content": "{\"1\": \"raz\"}" } }],
                      "usage": { "prompt_tokens": 60, "completion_tokens": 10 } }
                    """, Encoding.UTF8, "application/json"),
            });
    }
}
