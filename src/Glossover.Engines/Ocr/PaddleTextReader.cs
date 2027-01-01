using Glossover.Core.Imaging;
using Glossover.Core.Text;
using Microsoft.ML.OnnxRuntime;

namespace Glossover.Engines.Ocr;

/// <summary>
/// Reads text with the PP-OCR models on the processor: one model finds the lines,
/// the other reads them, several lines at the same time.
/// </summary>
public sealed class PaddleTextReader : ITextReader
{
    private const int LineHeight = 48;
    private const int SizeStep = 32;
    private const int MaxLineWidth = 3200;
    private const float MinConfidence = 0.5f;

    // Proportions of a column with at least two letters, and of one that cannot be anything else
    private const double MinColumn = 1.5;
    private const double SureColumn = 3;

    private static readonly Letter Space = new(" ", 0, 0, 1);
    private static readonly int Threads = Math.Clamp(Environment.ProcessorCount / 2, 1, 8);

    private readonly InferenceSession _detector;
    private readonly InferenceSession _recognizer;
    private readonly string[] _alphabet;

    static PaddleTextReader() => OnnxTelemetry.TurnOff();

    /// <param name="detectorPath">The model that finds lines.</param>
    /// <param name="recognizerPath">The model that reads them.</param>
    /// <param name="alphabetPath">Letters known to the second model, one in a line, if they are not inside it.</param>
    public PaddleTextReader(string detectorPath, string recognizerPath, string? alphabetPath = null)
    {
        _detector = Load(detectorPath, Threads);
        _recognizer = Load(recognizerPath, threads: 1);

        var characters = alphabetPath is null
            ? _recognizer.ModelMetadata.CustomMetadataMap["character"]
            : File.ReadAllText(alphabetPath);
        _alphabet = ["", .. characters.TrimEnd('\n').Split('\n'), " "];
    }

    /// <summary>
    /// Persian writes two letters with codes of their own. They look like the Arabic ones,
    /// so the model mixes them up.
    /// </summary>
    public bool UsesPersianLetters { get; set; }

    /// <summary>Japanese and Chinese can also be written in columns, from the top to the bottom.</summary>
    public bool ReadsColumns { get; set; }

    public IReadOnlyList<TextLine> Read(
        ImageFrame frame,
        bool isQuick = false,
        Func<IReadOnlyList<PixelRect>, List<PixelRect>>? choose = null,
        CancellationToken cancellationToken = default)
    {
        var areas = isQuick ? FindLinesQuickly(frame) : FindLines(frame);
        if (choose is not null) areas = choose(areas);
        var lines = new TextLine[areas.Count];
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = Threads,
            CancellationToken = cancellationToken,
        };

        // Longest first, so that no thread is left alone with a long line at the end
        areas.Sort((a, b) => Math.Max(b.Width, b.Height).CompareTo(Math.Max(a.Width, a.Height)));
        Parallel.For(0, areas.Count, options, i => lines[i] = ReadLine(frame, areas[i]));

        return [.. lines
            .Where(line => line.Confidence >= MinConfidence && !string.IsNullOrWhiteSpace(line.Text))
            .OrderBy(line => line.Bounds.Y).ThenBy(line => line.Bounds.X)];
    }

    public void Dispose()
    {
        _detector.Dispose();
        _recognizer.Dispose();
    }

    private List<PixelRect> FindLines(ImageFrame frame)
    {
        int width = RoundUp(frame.Width), height = RoundUp(frame.Height);
        using var output = Run(_detector, ImageTensor.Copy(frame, width, height), width, height);
        return TextAreaFinder.Find(output[0].GetTensorDataAsSpan<float>(), width, frame.Bounds);
    }

    // Looks at a picture of half the size. Finding takes most of the time, and it does not
    // need as many details as reading, which still uses the full picture.
    private List<PixelRect> FindLinesQuickly(ImageFrame frame)
    {
        int halfWidth = (frame.Width + 1) / 2, halfHeight = (frame.Height + 1) / 2;
        int width = RoundUp(halfWidth), height = RoundUp(halfHeight);
        using var output = Run(_detector, ImageTensor.CopyHalf(frame, width, height), width, height);
        return TextAreaFinder
            .Find(output[0].GetTensorDataAsSpan<float>(), width, new PixelRect(0, 0, halfWidth, halfHeight))
            .ConvertAll(area => new PixelRect(2 * area.X, 2 * area.Y, 2 * area.Width, 2 * area.Height)
                .Intersect(frame.Bounds));
    }

    private TextLine ReadLine(ImageFrame frame, PixelRect area)
    {
        var column = ReadsColumns && area.Height >= MinColumn * area.Width ? ReadColumn(frame, area) : null;
        if (column is not null && area.Height >= SureColumn * area.Width) return column;

        // A lone digit is tall as well, so the surer reading wins
        var line = ReadRow(frame, area);
        return column?.Confidence > line.Confidence ? column : line;
    }

    private TextLine ReadColumn(ImageFrame frame, PixelRect area)
    {
        var turned = frame.CropTurned(area);
        var letters = ReadLetters(turned, turned.Bounds, out _);
        return new TextLine(Join(letters).Trim(), area, Confidence(letters)) { IsVertical = letters.Count > 1 };
    }

    private TextLine ReadRow(ImageFrame frame, PixelRect area)
    {
        var letters = ReadLetters(frame, area, out var steps);
        var text = Join(letters);
        if (ReadingDirection.IsRightToLeft(text))
            text = ReadingDirection.FromVisual(Join(FillGaps(frame, area, letters, steps)));

        if (UsesPersianLetters) text = text.Replace('\u064a', '\u06cc').Replace('\u0649', '\u06cc').Replace('\u0643', '\u06a9');
        return new TextLine(text.Trim(), area, Confidence(letters));
    }

    private List<Letter> ReadLetters(ImageFrame frame, PixelRect area, out int steps)
    {
        var width = Math.Clamp(
            (int)Math.Ceiling((double)area.Width * LineHeight / area.Height), 16, MaxLineWidth);
        using var output = Run(
            _recognizer, ImageTensor.Resize(frame, area, width, LineHeight), width, LineHeight);
        var scores = output[0].GetTensorDataAsSpan<float>();
        steps = scores.Length / _alphabet.Length;
        return CtcDecoder.Decode(scores, _alphabet);
    }

    private List<Letter> FillGaps(ImageFrame frame, PixelRect area, List<Letter> letters, int steps)
    {
        var result = new List<Letter>();
        var next = 0;
        foreach (var (index, start, end) in LineGaps.Find(letters, steps))
        {
            int left = area.X + (start * area.Width / steps), right = area.X + (end * area.Width / steps);
            var found = ReadLetters(frame, area with { X = left, Width = right - left }, out _);
            if (Confidence(found) < MinConfidence) continue;

            result.AddRange(letters[next..index]);

            // Only a part of a longer foreign word may have been skipped
            if (index > 0 && !IsLatin(letters[index - 1])) result.Add(Space);
            result.AddRange(found);
            if (index < letters.Count && !IsLatin(letters[index])) result.Add(Space);
            next = index;
        }

        result.AddRange(letters[next..]);
        return result;
    }

    private static bool IsLatin(Letter letter) => char.IsAsciiLetterOrDigit(letter.Text[0]);

    private static string Join(List<Letter> letters) => string.Concat(letters.Select(letter => letter.Text));

    private static float Confidence(List<Letter> letters) =>
        letters.Count == 0 ? 0 : letters.Average(letter => letter.Confidence);

    private static IDisposableReadOnlyCollection<OrtValue> Run(
        InferenceSession session, float[] pixels, int width, int height)
    {
        using var input = OrtValue.CreateTensorValueFromMemory(pixels, [1, 3, height, width]);
        using var options = new RunOptions();
        return session.Run(options, session.InputNames, [input], session.OutputNames);
    }

    private static InferenceSession Load(string path, int threads)
    {
        using var options = new SessionOptions
        {
            IntraOpNumThreads = threads,
            InterOpNumThreads = 1,
            // Otherwise it keeps hundreds of megabytes after reading a full screen
            EnableCpuMemArena = false,
        };
        // Idle threads would otherwise keep spinning and take processor time from games
        options.AddSessionConfigEntry("session.intra_op.allow_spinning", "0");
        return new InferenceSession(path, options);
    }

    private static int RoundUp(int size) => (size + SizeStep - 1) / SizeStep * SizeStep;
}
