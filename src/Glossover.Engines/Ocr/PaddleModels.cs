using Glossover.Engines.Models;

namespace Glossover.Engines.Ocr;

/// <summary>PP-OCRv6 models by PaddlePaddle (Apache 2.0), in the ONNX format from RapidOCR.</summary>
public static class PaddleModels
{
    private const string Host =
        "https://www.modelscope.cn/models/RapidAI/RapidOCR/resolve/v3.10.0/onnx/PP-OCRv6/";

    public static readonly ModelFile Detector = Model(
        "det/PP-OCRv6_det_tiny.onnx",
        1_829_618,
        "f42c0fbd294d95eac1a550e131b277dac97462c8025fa4b6c3cec1b7894bd3d5");

    /// <summary>Fast, good for clear text in Latin script.</summary>
    public static readonly ModelFile FastRecognizer = Model(
        "rec/PP-OCRv6_rec_tiny.onnx",
        4_489_813,
        "e16e242de5937ad92609223f19bc2aff3727ee40b095f996907c24749bad251b");

    /// <summary>About three times slower, better with Japanese and decorative fonts.</summary>
    public static readonly ModelFile AccurateRecognizer = Model(
        "rec/PP-OCRv6_rec_small.onnx",
        21_234_383,
        "6f327246b50388f3c176ae304bd95767ea6dc0c9ae92153ef8cbe210b3c14884");

    private static ModelFile Model(string path, long size, string sha256) =>
        new($"ocr/{Path.GetFileName(path)}", new Uri(Host + path), size, sha256);
}
