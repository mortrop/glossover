namespace Glossover.Core.Translation;

/// <summary>Translates texts from one language to another. Calls block.</summary>
public interface ITranslator : IDisposable
{
    /// <summary>Returns one translation for every text, in the same order.</summary>
    IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}
