using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace Glossover.Linux.Wayland;

/// <summary>Reads the values that come with an event, one after another.</summary>
internal ref struct WaylandArguments(ReadOnlySpan<byte> data)
{
    private ReadOnlySpan<byte> _data = data;

    public uint ReadUInt()
    {
        var value = BinaryPrimitives.ReadUInt32LittleEndian(_data);
        _data = _data[4..];
        return value;
    }

    public int ReadInt() => (int)ReadUInt();

    public string ReadText()
    {
        // Ends with a zero
        var bytes = ReadBytes();
        return bytes.IsEmpty ? "" : Encoding.UTF8.GetString(bytes[..^1]);
    }

    public ReadOnlySpan<uint> ReadArray() => MemoryMarshal.Cast<byte, uint>(ReadBytes());

    private ReadOnlySpan<byte> ReadBytes()
    {
        var length = ReadInt();
        var bytes = _data[..length];
        _data = _data[((length + 3) & ~3)..];
        return bytes;
    }
}
