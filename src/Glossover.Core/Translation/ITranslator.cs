namespace Glossover.Core.Translation;

/// <summary>Translates texts from one language to another. Calls block.</summary>
public interface ITranslator : IDisposable
{
    /// <summary>How many texts are worth translating at once. A service on the internet prefers all.</summary>
    int BatchSize => int.MaxValue;

    /// <summary>Returns one translation for every text, in the same order.</summary>
    /// <remarks>Give no more than <see cref="BatchSize"/> texts to get the first of them soon.</remarks>
    IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}
