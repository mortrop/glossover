using Glossover.Core.Imaging;
using Glossover.Core.Input;
using Glossover.Linux.Gnome;

namespace Glossover.Linux.Tests;

public class GnomeTests
{
    [Fact]
    public void Writes_a_combination()
    {
        Assert.Equal("<Alt>q", GnomeShortcuts.Write(HotkeyModifiers.Alt, HotkeyKey.Q));
        Assert.Equal("<Control><Shift><Super>F9", GnomeShortcuts.Write(
            HotkeyModifiers.Windows | HotkeyModifiers.Shift | HotkeyModifiers.Control, HotkeyKey.F9));
    }

    [Theory]
    [InlineData("['<Alt>q']", true)]
    [InlineData("['<Super>x', '<Mod1>Q']", true)]
    [InlineData("'<Shift><Alt>q'", false)]
    [InlineData("['q']", false)]
    [InlineData("@as []", false)]
    public void Finds_a_combination_in_a_setting(string setting, bool isThere) =>
        Assert.Equal(isThere, GnomeShortcuts.Contains(setting, HotkeyModifiers.Alt, HotkeyKey.Q));

    [Fact]
    public void Knows_both_names_of_page_keys() =>
        Assert.True(GnomeShortcuts.Contains("['<Super>Page_Up']", HotkeyModifiers.Windows, HotkeyKey.PageUp));

    [Fact]
    public void Reads_the_format_of_a_video()
    {
        // As PipeWire sends it: a type, a subtype, a pixel format, a size and a frame rate
        uint[] description =
        [
            136, 15, 0x40003, 4,
            1, 0, 4, 3, 2, 0,
            2, 0, 4, 3, 1, 0,
            0x20001, 0, 4, 3, 7, 0,
            0x20003, 0, 8, 10, 2560, 1440,
            0x20004, 0, 8, 11, 0, 1,
        ];
        var bytes = new byte[description.Length * sizeof(uint)];
        Buffer.BlockCopy(description, 0, bytes, 0, bytes.Length);
        Assert.Equal(new VideoFormat(2560, 1440, IsRedFirst: true), VideoFormat.Read(bytes));
    }

    [Fact]
    public void Reads_the_preferred_values_of_its_own_offer() =>
        Assert.Equal(new VideoFormat(1920, 1080, IsRedFirst: false), VideoFormat.Read(VideoFormat.DescribeWanted()));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Finds_the_picture_of_a_monitor(int scale)
    {
        ImageFrame first = new(new byte[4], 1, 1, 4), second = new(new byte[4], 1, 1, 4);
        SharedMonitor[] pictures =
        [
            new(new PixelRect(0, 0, 1920, 1080), first),
            new(new PixelRect(1920, 100, 1280, 720), second),
        ];
        Assert.Same(first, GnomeDesktop.Find(new PixelRect(0, 0, 1920 * scale, 1080 * scale), pictures));
        Assert.Same(second, GnomeDesktop.Find(new PixelRect(1920 * scale, 100 * scale, 1280 * scale, 720 * scale), pictures));
        Assert.Null(GnomeDesktop.Find(new PixelRect(3200 * scale, 0, 1280 * scale, 720 * scale), pictures));
    }
}
