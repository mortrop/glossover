using Glossover.Engines.Models;

namespace Glossover.Engines.Ocr;

/// <summary>PP-OCR models by PaddlePaddle (Apache 2.0), in the ONNX format from RapidOCR.</summary>
public static class PaddleModels
{
    private const string Host = "https://www.modelscope.cn/models/RapidAI/RapidOCR/resolve/v3.10.0/onnx/";
    private const string MangaHost =
        "https://huggingface.co/Kellenok/PP-OCRv6_manga/resolve/d65838996a00ef6b1c73ca3a700d7a8c5fbbef8a/";

    public static readonly ModelFile Detector = Model(
        "PP-OCRv6/det/PP-OCRv6_det_tiny.onnx",
        1_829_618,
        "f42c0fbd294d95eac1a550e131b277dac97462c8025fa4b6c3cec1b7894bd3d5");

    /// <summary>Good for clear text in Latin script and simplified Chinese.</summary>
    public static readonly ModelFile FastRecognizer = Model(
        "PP-OCRv6/rec/PP-OCRv6_rec_tiny.onnx",
        4_489_813,
        "e16e242de5937ad92609223f19bc2aff3727ee40b095f996907c24749bad251b");

    /// <summary>About three times slower. Also reads traditional Chinese, and Japanese in rows.</summary>
    public static readonly ModelFile AccurateRecognizer = Model(
        "PP-OCRv6/rec/PP-OCRv6_rec_small.onnx",
        21_234_383,
        "6f327246b50388f3c176ae304bd95767ea6dc0c9ae92153ef8cbe210b3c14884");

    /// <summary>
    /// The accurate model trained further on manga by Kellenok (Apache 2.0). Reads rows equally well,
    /// but makes far fewer mistakes in columns.
    /// </summary>
    private static readonly ModelFile Japanese = new(
        "ocr/PP-OCRv6_rec_manga.onnx",
        new Uri(MangaHost + "rec/manga_rec.onnx"),
        21_334_702,
        "5288bd221a9a047c6b7d1ff56bb98de8c875fb613df98ebe8754946448bda540");

    private static readonly ModelFile JapaneseAlphabet = new(
        "ocr/PP-OCRv6_rec_manga.txt",
        new Uri(MangaHost + "ppocrv6_dict.txt"),
        76_327,
        "4f0f8971ecb95e3a4d278985d6eaac154413e81fda0b4c941db17389580e9e9b");

    private static readonly ModelFile Cyrillic = Model(
        "PP-OCRv5/rec/cyrillic_PP-OCRv5_rec_mobile.onnx",
        8_074_092,
        "90f761b4bfcce0c8c561c0cb5c887b0971d3ec01c32164bdf7374a35b0982711");

    private static readonly ModelFile Devanagari = Model(
        "PP-OCRv5/rec/devanagari_PP-OCRv5_rec_mobile.onnx",
        7_940_361,
        "d6f0a906580e3fa6b324a318718f1f31f268b6ea8ef985f91c2012a37f52c91e");

    private static readonly ModelFile Arabic = Model(
        "PP-OCRv5/rec/arabic_PP-OCRv5_rec_mobile.onnx",
        8_023_828,
        "c1192e632d0baa9146ae5b756a0e635e3dc63c1733737ebfd1629e87144e9295");

    // Languages that the fast model cannot read, or reads with many mistakes
    private static readonly Dictionary<string, ModelFile> Special = new()
    {
        ["ja"] = Japanese,
        ["zh_hant"] = AccurateRecognizer,
        ["ro"] = AccurateRecognizer,
        ["ar"] = Arabic,
        ["fa"] = Arabic,
        ["be"] = Cyrillic,
        ["bg"] = Cyrillic,
        ["ru"] = Cyrillic,
        ["uk"] = Cyrillic,
        ["hi"] = Devanagari,
        ["mr"] = Devanagari,
        ["el"] = Model(
            "PP-OCRv5/rec/el_PP-OCRv5_rec_mobile.onnx",
            7_832_350,
            "b4368bccd557123c702b7549fee6cd1e94b581337d1c9b65310f109131542b7f"),
        ["ko"] = Model(
            "PP-OCRv5/rec/korean_PP-OCRv5_rec_mobile.onnx",
            13_488_748,
            "cd6e2ea50f6943ca7271eb8c56a877a5a90720b7047fe9c41a2e541a25773c9b"),
        ["ta"] = Model(
            "PP-OCRv5/rec/ta_PP-OCRv5_rec_mobile.onnx",
            7_909_926,
            "a42448808b7dea87597336f12438935f40353f1949e8360acd9e06b4da21bfe1"),
        ["te"] = Model(
            "PP-OCRv5/rec/te_PP-OCRv5_rec_mobile.onnx",
            7_923_102,
            "a3690451b50028a09a3316a1274f7c05728151ea3f8fd392696397a7fefcbd92"),
        ["th"] = Model(
            "PP-OCRv5/rec/th_PP-OCRv5_rec_mobile.onnx",
            7_915_294,
            "de541dd83161c241ff426f7ecfd602a0ba77d686cf3ab9a6c255ea82fd08006e"),
    };

    // Scripts without a good model. The Arabic one misses too many letters of Urdu and Uyghur.
    private static readonly HashSet<string> Unreadable =
        ["bn", "gu", "he", "kn", "ml", "ug", "ur", "vi"];

    public static bool CanRead(string language) => !Unreadable.Contains(language);

    /// <summary>The model that reads this language.</summary>
    /// <param name="language">Code of the language.</param>
    /// <param name="isAccurate">Prefer the slower model when there is a choice.</param>
    /// <exception cref="NotSupportedException">No model can read this language.</exception>
    public static ModelFile RecognizerFor(string language, bool isAccurate)
    {
        if (!CanRead(language)) throw new NotSupportedException($"Cannot read {language}.");
        return Special.GetValueOrDefault(language, isAccurate ? AccurateRecognizer : FastRecognizer);
    }

    /// <summary>The letters that a model knows, unless they are inside it.</summary>
    public static ModelFile? AlphabetOf(ModelFile recognizer) => recognizer == Japanese ? JapaneseAlphabet : null;

    /// <summary>Whether this language can be written in columns.</summary>
    public static bool HasColumns(string language) => language is "ja" or "zh" or "zh_hant";

    /// <summary>
    /// Whether this language can be found by detection. The model has to be chosen before
    /// anything is read, so it must be one of the two that read many languages.
    /// </summary>
    public static bool CanDetect(string language, bool isAccurate) =>
        (isAccurate && language == "ja")
        || (CanRead(language) && RecognizerFor(language, isAccurate) == (isAccurate ? AccurateRecognizer : FastRecognizer));

    private static ModelFile Model(string path, long size, string sha256) =>
        new($"ocr/{Path.GetFileName(path)}", new Uri(Host + path), size, sha256);
}
