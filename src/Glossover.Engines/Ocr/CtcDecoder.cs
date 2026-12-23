using System.Numerics.Tensors;
using System.Text;

namespace Glossover.Engines.Ocr;

/// <summary>Reads characters from the recogniser's output, a score per character for every step.</summary>
internal static class CtcDecoder
{
    // Class 0 means "nothing here" and separates repeated letters
    private const int Blank = 0;

    public static (string Text, float Confidence) Decode(ReadOnlySpan<float> scores, string[] alphabet)
    {
        var text = new StringBuilder();
        float sum = 0;
        int previous = Blank, count = 0;

        for (; scores.Length >= alphabet.Length; scores = scores[alphabet.Length..])
        {
            var step = scores[..alphabet.Length];
            var best = TensorPrimitives.IndexOfMax(step);
            if (best != Blank && best != previous)
            {
                text.Append(alphabet[best]);
                sum += step[best];
                count++;
            }

            previous = best;
        }

        return (text.ToString(), count == 0 ? 0 : sum / count);
    }
}
