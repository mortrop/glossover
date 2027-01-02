namespace Glossover.Core.Translation;

/// <summary>A translator that knows which words of the translation come from which words of the text.</summary>
public interface IPartTranslator : ITranslator
{
    /// <summary>Translates the whole text and returns what a part of it has become there.</summary>
    /// <returns>Pieces of the translation with their places in it. None when the part has left no trace.</returns>
    IReadOnlyList<(int Start, string Text)> TranslatePart(string text, int start, int length);
}
