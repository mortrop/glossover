using Glossover.Core.Speech;
using Glossover.Core.Translation;

namespace Glossover.Services;

/// <summary>Helps to understand the original of a translation.</summary>
public interface IWordHelp
{
    /// <summary>Finds what a part of a text means. Null when there is nothing to say.</summary>
    Task<WordMeaning?> ExplainAsync(string text, int start, int length, CancellationToken cancellationToken);

    /// <summary>Whether the user translates online, so a language model can be asked about a text.</summary>
    bool CanTellMore { get; }

    /// <summary>Asks the online service to explain a part of a text, or all of it, for example an idiom.</summary>
    /// <exception cref="TranslationUnavailableException">The service did not answer.</exception>
    Task<string> TellMoreAsync(string text, string part, CancellationToken cancellationToken);

    /// <summary>Whether there is a voice for the language of the original.</summary>
    Task<bool> CanSpeakAsync();

    void Speak(string text);

    void Stop();
}

/// <param name="translation">Has the models that the text was translated with.</param>
/// <param name="online">Asked only when the user wants to know more.</param>
/// <param name="speaker">The voices of the system.</param>
/// <param name="languages">The current languages.</param>
public sealed class WordHelp(
    TranslationService translation, OnlineEngine online, Speaker speaker, Func<(string From, string To)> languages) : IWordHelp
{
    private string Language => translation.Resolve(languages().From);

    public Task<WordMeaning?> ExplainAsync(string text, int start, int length, CancellationToken cancellationToken) =>
        translation.ExplainAsync(text, start, length, languages().From, languages().To, cancellationToken);

    public bool CanTellMore => online.IsReady;

    public Task<string> TellMoreAsync(string text, string part, CancellationToken cancellationToken) =>
        online.CreateExplainer(Language, languages().To)?.ExplainAsync(text, part, cancellationToken)
        ?? throw new InvalidOperationException("Online translation is off.");

    public Task<bool> CanSpeakAsync() => speaker.CanSpeakAsync(Language);

    public void Speak(string text) => speaker.Speak(text, Language);

    public void Stop() => speaker.Stop();
}
