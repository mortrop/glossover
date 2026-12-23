using System.Text;
using Glossover.Core.Translation;

namespace Glossover.App.Services;

/// <summary>Keeps the user's glossaries, one CSV file for each pair of languages.</summary>
public sealed class GlossaryStore(string? folder = null)
{
    private readonly string _folder = folder ?? Path.Combine(Settings.DefaultFolder, "glossaries");

    /// <summary>Raised after a glossary was saved.</summary>
    public event Action? Changed;

    public Glossary Load(string from, string to)
    {
        try
        {
            return Read(PathOf(from, to));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Glossary.Empty;
        }
    }

    public void Save(string from, string to, Glossary glossary)
    {
        Directory.CreateDirectory(_folder);
        var path = PathOf(from, to);
        Write(path + ".new", glossary, ',');
        File.Move(path + ".new", path, overwrite: true);
        Changed?.Invoke();
    }

    /// <summary>Reads a file from a spreadsheet, which may use an old encoding of Windows.</summary>
    public static Glossary Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        try
        {
            using var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, throwOnInvalidBytes: true));
            return Glossary.Parse(reader.ReadToEnd());
        }
        catch (DecoderFallbackException)
        {
            return Glossary.Parse(CodePagesEncodingProvider.Instance.GetEncoding(0)!.GetString(bytes));
        }
    }

    /// <summary>Writes a file that spreadsheets open with the right letters.</summary>
    public static void Write(string path, Glossary glossary, char separator) =>
        File.WriteAllText(path, glossary.ToCsv(separator), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    private string PathOf(string from, string to) => Path.Combine(_folder, $"{from}-{to}.csv");
}
