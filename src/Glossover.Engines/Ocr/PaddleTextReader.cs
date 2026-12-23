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

    private static readonly int Threads = Math.Clamp(Environment.ProcessorCount / 2, 1, 8);

    private readonly InferenceSession _detector;
    private readonly InferenceSession _recognizer;
    private readonly string[] _alphabet;

    public PaddleTextReader(string detectorPath, string recognizerPath)
    {
        _detector = Load(detectorPath, Threads);
        _recognizer = Load(recognizerPath, threads: 1);

        var characters = _recognizer.ModelMetadata.CustomMetadataMap["character"];
        _alphabet = ["", .. characters.TrimEnd('\n').Split('\n'), " "];
    }

    public IReadOnlyList<TextLine> Read(
        ImageFrame frame, bool isQuick = false, CancellationToken cancellationToken = default)
    {
        var areas = isQuick ? FindLinesQuickly(frame) : FindLines(frame);
        var lines = new TextLine[areas.Count];
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = Threads,
            CancellationToken = cancellationToken,
        };

        // Longest first, so that no thread is left alone with a long line at the end
        areas.Sort((a, b) => b.Width.CompareTo(a.Width));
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
        var width = Math.Clamp(
            (int)Math.Ceiling((double)area.Width * LineHeight / area.Height), 16, MaxLineWidth);
        using var output = Run(
            _recognizer, ImageTensor.Resize(frame, area, width, LineHeight), width, LineHeight);
        var (text, confidence) = CtcDecoder.Decode(output[0].GetTensorDataAsSpan<float>(), _alphabet);
        return new TextLine(text.Trim(), area, confidence);
    }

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
