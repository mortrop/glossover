using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Glossover.Core.Translation;

namespace Glossover.Engines.Translation;

/// <summary>Who answers online.</summary>
/// <param name="Address">Beginning of the address, for example https://api.openai.com/v1.</param>
/// <param name="Model">Name of the model, as the service calls it.</param>
/// <param name="Key">The user's key. Models on this computer do not need any.</param>
public sealed record OnlineModel(Uri Address, string Model, string? Key)
{
    /// <summary>The text and the key may leave this computer only over an encrypted connection.</summary>
    public static bool IsSafe(Uri address) =>
        address.Scheme == Uri.UriSchemeHttps || (address.Scheme == Uri.UriSchemeHttp && address.IsLoopback);

    // Hides the key if the record is ever printed
    public override string ToString() => $"{Model} at {Address}";
}

/// <summary>Counts what the user pays for.</summary>
public interface IUsageMeter
{
    /// <summary>False when the user's own limit was reached.</summary>
    bool CanSend { get; }

    void Add(long tokens);
}

internal sealed record ChatMessage(string Role, string? Content);

/// <summary>Talks to a language model in the chat format of OpenAI, which most services understand.</summary>
internal sealed class ChatClient
{
    // Thinking makes an answer many times slower and more expensive. Not every service
    // can turn it off, so the next setting is tried when one is refused.
    private static readonly string?[] Efforts = ["none", "minimal", null];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly HttpClient _http;
    private readonly OnlineModel _model;
    private readonly IUsageMeter _usage;
    private readonly Uri _address;
    private int _effort;

    /// <param name="http">Sends the requests. Its timeout decides how long to wait for an answer.</param>
    /// <param name="model">The service and the model.</param>
    /// <param name="usage">Counts the tokens.</param>
    public ChatClient(HttpClient http, OnlineModel model, IUsageMeter usage)
    {
        if (!OnlineModel.IsSafe(model.Address)) throw new ArgumentException("The address must start with https.", nameof(model));

        _http = http;
        _model = model;
        _usage = usage;
        _address = new Uri(model.Address.AbsoluteUri.TrimEnd('/') + "/chat/completions");
    }

    /// <summary>Name of a language that the models understand.</summary>
    public static string NameOf(string language) =>
        language == "hbs" ? "Serbo-Croatian" : CultureInfo.GetCultureInfo(language.Replace('_', '-')).EnglishName;

    /// <summary>Writes the content of a message. Letters of every language stay readable, which takes fewer tokens.</summary>
    public static string ToJson<T>(T content) => JsonSerializer.Serialize(content, Json);

    /// <summary>Returns the answer without the thoughts that some models write before it.</summary>
    /// <exception cref="TranslationUnavailableException">There is no answer.</exception>
    public async Task<string> AskAsync(ChatMessage[] messages, CancellationToken cancellationToken)
    {
        if (!_usage.CanSend) throw new TranslationUnavailableException(OnlineProblem.OwnLimitReached);

        try
        {
            while (true)
            {
                var effort = _effort;
                using var request = new HttpRequestMessage(HttpMethod.Post, _address);
                if (_model.Key is { } key) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                request.Content = JsonContent.Create(new Request(_model.Model, messages, Efforts[effort]), options: Json);

                using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity
                    && effort < Efforts.Length - 1)
                {
                    _effort = effort + 1;
                    continue;
                }

                if (!response.IsSuccessStatusCode) throw new TranslationUnavailableException(ProblemOf(response.StatusCode));

                var answer = await response.Content.ReadFromJsonAsync<Answer>(Json, cancellationToken).ConfigureAwait(false);
                if (answer?.Usage is { } used) _usage.Add(used.PromptTokens + used.CompletionTokens);
                return WithoutThoughts(answer?.Choices?.FirstOrDefault()?.Message?.Content ?? "");
            }
        }
        catch (JsonException e)
        {
            throw new TranslationUnavailableException(OnlineProblem.BadAnswer, e);
        }
        catch (Exception e) when (
            e is HttpRequestException or IOException
            || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new TranslationUnavailableException(OnlineProblem.Unreachable, e);
        }
    }

    private static string WithoutThoughts(string answer)
    {
        const string End = "</think>";
        var end = answer.LastIndexOf(End, StringComparison.Ordinal);
        return end < 0 ? answer : answer[(end + End.Length)..];
    }

    private static OnlineProblem ProblemOf(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => OnlineProblem.KeyRejected,
        HttpStatusCode.PaymentRequired or HttpStatusCode.TooManyRequests => OnlineProblem.LimitReached,
        >= HttpStatusCode.InternalServerError => OnlineProblem.Unreachable,
        _ => OnlineProblem.WrongModel,
    };

    private sealed record Request(string Model, ChatMessage[] Messages, string? ReasoningEffort);

    private sealed record Answer(Choice[]? Choices, Usage? Usage);

    private sealed record Choice(ChatMessage? Message);

    private sealed record Usage(long PromptTokens, long CompletionTokens);
}
