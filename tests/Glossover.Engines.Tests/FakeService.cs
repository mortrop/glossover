using System.Net;
using System.Text;
using System.Text.Json;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

/// <summary>Answers like a real service, without the internet.</summary>
internal sealed class FakeService(Func<Dictionary<string, string>, string> answer) : HttpMessageHandler
{
    private int _requests;

    public FakeService(string answer)
        : this(_ => answer)
    {
    }

    public FakeService(Func<Dictionary<string, string>, Dictionary<string, string>> translate)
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

internal sealed class FakeMeter : IUsageMeter
{
    private long _tokens;

    public long Tokens => _tokens;

    public bool CanSend { get; set; } = true;

    public void Add(long tokens) => Interlocked.Add(ref _tokens, tokens);
}
