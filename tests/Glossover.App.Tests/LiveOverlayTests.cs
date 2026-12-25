using System.Windows;
using System.Windows.Controls;
using Glossover.App.Live;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Glossover.App.Tests;

public class LiveOverlayTests
{
    private static readonly PixelRect Limit = new(0, 0, 800, 600);

    private readonly LiveOverlay _overlay = new();

    [Fact]
    public void A_translation_stays_the_same_when_its_neighbours_go() => RunWithWindows(() =>
    {
        TranslatedBlock first = Block("Return the sword", 100, 100), second = Block("Speak to the guard", 100, 118);
        var before = _overlay.Arrange([first, second], Limit, 1);
        var size = SizeOf(before[0]);

        var after = _overlay.Arrange([first], Limit, 1);

        Assert.Same(before[0], Assert.Single(after));
        Assert.Equal(size, SizeOf(after[0]));
    });

    [Fact]
    public void A_translation_gives_way_to_a_new_text() => RunWithWindows(() =>
    {
        var first = Block("A translation much longer than its original", 100, 100);
        var before = _overlay.Arrange([first], Limit, 1);

        var after = _overlay.Arrange([first, Block("Ready", 210, 100)], Limit, 1);

        Assert.NotSame(before[0], after[0]);
        Assert.True(Canvas.GetLeft(after[0]) + after[0].DesiredSize.Width <= Canvas.GetLeft(after[1]) + 1);
    });

    [Fact]
    public void A_moved_translation_keeps_its_element() => RunWithWindows(() =>
    {
        var block = Block("Old fisherman", 100, 100);
        var before = Assert.Single(_overlay.Arrange([block], Limit, 1));
        var left = Canvas.GetLeft(before);

        Assert.True(_overlay.TryMove([block.Offset(30, 0)], 1));
        var after = Assert.Single(_overlay.Arrange([block.Offset(50, 0)], Limit, 1));

        Assert.Same(before, after);
        Assert.Equal(left + 50, Canvas.GetLeft(after));
    });

    private static double SizeOf(FrameworkElement element) => ((TextBlock)((Border)element).Child).FontSize;

    private static TranslatedBlock Block(string translation, int x, int y)
    {
        var place = new PixelRect(x, y, 100, 16);
        return new TranslatedBlock(
            LineGrouper.Group([new TextLine("Original", place)]).Single(), translation, place, 14, default, IsPlain: false);
    }

    // Elements can be created only on such a thread
    private static void RunWithWindows(Action test)
    {
        Exception? problem = null;
        var thread = new Thread(() => problem = Record.Exception(test));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(problem);
    }
}
