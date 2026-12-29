using System.Buffers.Binary;

namespace Glossover.Linux.Gnome;

/// <summary>
/// The format of a video, in the binary form of PipeWire. Every value there has its size and type
/// in front of it and fills whole groups of 8 bytes.
/// </summary>
internal readonly record struct VideoFormat(int Width, int Height, bool IsRedFirst)
{
    private const uint Id = 3, Rectangle = 10, Fraction = 11, Object = 15, Choice = 19;
    private const uint MediaType = 1, MediaSubtype = 2, PixelFormat = 0x20001, Size = 0x20003, FrameRate = 0x20004;
    private const uint FormatObject = 0x40003;

    // With an unused fourth byte or with transparency
    private const uint RedFirst = 7, BlueFirst = 8, RedFirstTransparent = 11, BlueFirstTransparent = 12;
    private const int HeaderSize = 8;

    /// <summary>Every format that the app can read. Without a kind of memory, so the picture comes in an ordinary one.</summary>
    public static byte[] DescribeWanted()
    {
        const uint offeredFormats = 3, video = 2, raw = 1, oneOf = 3, between = 1;
        const uint largest = 32768, fastest = 1000;
        uint[] properties =
        [
            .. Property(MediaType, Id, video),
            .. Property(MediaSubtype, Id, raw),

            // The first value is the preferred one
            .. ChoiceProperty(PixelFormat, oneOf, Id, 1, [BlueFirst, BlueFirst, BlueFirstTransparent, RedFirst, RedFirstTransparent]),
            .. ChoiceProperty(Size, between, Rectangle, 2, [1920, 1080, 1, 1, largest, largest]),
            .. ChoiceProperty(FrameRate, between, Fraction, 2, [60, 1, 0, 1, fastest, 1]),
        ];
        uint[] whole = [(uint)(properties.Length + 2) * sizeof(uint), Object, FormatObject, offeredFormats, .. properties];
        var result = new byte[whole.Length * sizeof(uint)];
        Buffer.BlockCopy(whole, 0, result, 0, result.Length);
        return result;
    }

    /// <summary>Returns null when the app cannot read this format.</summary>
    public static VideoFormat? Read(ReadOnlySpan<byte> description)
    {
        const int objectStart = 16;
        uint format = 0;
        int width = 0, height = 0;
        for (var rest = description[objectStart..]; rest.Length >= 2 * HeaderSize;)
        {
            var key = ReadNumber(rest, 0);
            var value = rest[HeaderSize..];
            var length = HeaderSize + (int)ReadNumber(value, 0);

            // The first of the values of a choice comes after its kind, flags, size and type
            var content = value[(ReadNumber(value, 1) == Choice ? 3 * HeaderSize : HeaderSize)..];
            if (key == PixelFormat) format = ReadNumber(content, 0);
            if (key == Size) (width, height) = ((int)ReadNumber(content, 0), (int)ReadNumber(content, 1));
            rest = rest[Math.Min(rest.Length, HeaderSize + (length + 7) / 8 * 8)..];
        }

        var isRedFirst = format is RedFirst or RedFirstTransparent;
        return width > 0 && height > 0 && (isRedFirst || format is BlueFirst or BlueFirstTransparent)
            ? new VideoFormat(width, height, isRedFirst)
            : null;
    }

    private static uint ReadNumber(ReadOnlySpan<byte> data, int index) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data[(index * sizeof(uint))..]);

    private static uint[] Property(uint key, uint type, uint value) => [key, 0, sizeof(uint), type, value, 0];

    private static uint[] ChoiceProperty(uint key, uint choice, uint type, uint numbers, uint[] values) =>
    [
        key, 0,
        (uint)(4 + values.Length) * sizeof(uint), Choice,
        choice, 0, numbers * sizeof(uint), type,
        .. values, .. values.Length % 2 == 0 ? Array.Empty<uint>() : [0],
    ];
}
