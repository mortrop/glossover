using System.Numerics.Tensors;

namespace Glossover.Engines.Ocr;

/// <summary>One recognised character and the steps of the output where it was seen.</summary>
internal readonly record struct Letter(string Text, int Start, int End, float Confidence);

/// <summary>Reads characters from the recogniser's output, a score per character for every step.</summary>
internal static class CtcDecoder
{
    // Class 0 means "nothing here" and separates repeated letters
    private const int Blank = 0;

    public static List<Letter> Decode(ReadOnlySpan<float> scores, string[] alphabet)
    {
        var letters = new List<Letter>();
        var previous = Blank;

        for (var i = 0; scores.Length >= alphabet.Length; i++)
        {
            var step = scores[..alphabet.Length];
            var best = TensorPrimitives.IndexOfMax(step);
            if (best != Blank && best == previous) letters[^1] = letters[^1] with { End = i + 1 };
            else if (best != Blank) letters.Add(new Letter(alphabet[best], i, i + 1, step[best]));

            previous = best;
            scores = scores[alphabet.Length..];
        }

        return letters;
    }
}
