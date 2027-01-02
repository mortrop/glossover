using Glossover.Core.Speech;
using Glossover.Core.Translation;

namespace Glossover.Services;

/// <summary>Helps to understand the original of a translation.</summary>
public interface IWordHelp
{
    /// <summary>Finds what a part of a text means. Null when there is nothing to say.</summary>
    Task<WordMeaning?> ExplainAsync(string text, int start, int length, CancellationToken cancellationToken);

    /// <summary>Whether there is a voice for the language of the original.</summary>
    Task<bool> CanSpeakAsync();

    void Speak(string text);

    void Stop();
}

/// <param name="translation">Has the models that the text was translated with.</param>
/// <param name="speaker">The voices of the system.</param>
/// <param name="languages">The current languages.</param>
public sealed class WordHelp(
    TranslationService translation, Speaker speaker, Func<(string From, string To)> languages) : IWordHelp
{
    private string Language => translation.Resolve(languages().From);

    public Task<WordMeaning?> ExplainAsync(string text, int start, int length, CancellationToken cancellationToken) =>
        translation.ExplainAsync(text, start, length, languages().From, languages().To, cancellationToken);

    public Task<bool> CanSpeakAsync() => speaker.CanSpeakAsync(Language);

    public void Speak(string text) => speaker.Speak(text, Language);

    public void Stop() => speaker.Stop();
}
