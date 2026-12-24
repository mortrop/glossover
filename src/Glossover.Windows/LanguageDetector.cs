using System.Runtime.InteropServices;

namespace Glossover.Windows;

/// <summary>Recognises the language of a text with the service built into Windows.</summary>
public static unsafe partial class LanguageDetector
{
    private static readonly Guid LanguageDetection = new("CF7E00B1-909B-4D95-A8F4-611F7C377702");
    private static readonly Lazy<nint> Service = new(FindService);

    /// <summary>
    /// Returns codes such as "en", the most likely first. Empty when Windows does not know,
    /// which is common for single words.
    /// </summary>
    public static IReadOnlyList<string> Detect(string text)
    {
        if (Service.Value == 0 || text.Length == 0) return [];

        var result = new PropertyBag { Size = sizeof(PropertyBag) };
        if (MappingRecognizeText(Service.Value, text, (uint)text.Length, 0, 0, ref result) != 0) return [];
        try
        {
            var languages = new List<string>();
            if (result.RangeCount == 0) return languages;

            // Names one after another, each ends with a zero and the list with one more
            for (var name = result.Ranges[0].Data; *name != 0;)
            {
                var language = new string(name);
                name += language.Length + 1;

                languages.Add(ToCode(language));
            }

            return languages;
        }
        finally
        {
            _ = MappingFreePropertyBag(ref result);
        }
    }

    private static string ToCode(string language) => language.Split('-')[0] switch
    {
        "zh" when language == "zh-Hant" => "zh_hant",

        // One model translates all three
        "bs" or "hr" or "sr" => "hbs",
        var code => code,
    };

    private static nint FindService()
    {
        try
        {
            // Asking for the service by its id returns nothing, so it is looked for among all of them
            if (MappingGetServices(0, out var services, out var count) != 0) return 0;
            for (var i = 0; i < count; i++)
            {
                if (services[i].Id == LanguageDetection) return (nint)(services + i);
            }
        }
        catch (DllNotFoundException)
        {
            // Some editions of Windows may not have it
        }

        return 0;
    }

    [LibraryImport("elscore.dll")]
    private static partial int MappingGetServices(nint options, out ServiceInfo* services, out uint count);

    [LibraryImport("elscore.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MappingRecognizeText(
        nint service, string text, uint length, uint index, nint options, ref PropertyBag result);

    [LibraryImport("elscore.dll")]
    private static partial int MappingFreePropertyBag(ref PropertyBag bag);

    // Only the id is needed. The rest describes what the service can do.
    [StructLayout(LayoutKind.Explicit, Size = 184)]
    private struct ServiceInfo
    {
        [FieldOffset(120)]
        public Guid Id;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyBag
    {
        public nint Size;
        public TextRange* Ranges;
        public uint RangeCount;
        public nint Data;
        public uint DataSize;
        public nint CallerData;
        public uint CallerDataSize;
        public nint Context;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TextRange
    {
        public uint Start, End;
        public nint Description;
        public uint DescriptionLength;
        public char* Data;
        public uint DataSize;
        public nint ContentType, ActionIds;
        public uint ActionCount;
        public nint ActionNames;
    }
}
