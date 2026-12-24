using Glossover.Core.Imaging;
using Glossover.Core.Live;
using Glossover.Core.Text;
using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class LiveTests
{
    private static readonly PixelRect Top = new(20, 20, 200, 30);
    private static readonly PixelRect Bottom = new(20, 220, 200, 30);

    private readonly ManualClock _clock = new();
    private readonly FakeReader _reader;
    private readonly LiveTranslator _live;

    public LiveTests()
    {
        _reader = new FakeReader(_clock);
        _live = new LiveTranslator(_clock);
    }

    [Fact]
    public void A_still_text_is_read_only_once()
    {
        _reader.Show(Top, "Hello there");

        Step(Screen(top: 1));
        Assert.Empty(_live.Visible);
        Step(Screen(top: 1));

        Assert.Equal(["<Hello there>"], Shown());
        _clock.Advance(10_000);
        Assert.False(_live.Glance(Screen(top: 1)));
        Assert.Equal(1, _reader.Readings);
    }

    [Fact]
    public void A_growing_text_is_translated_when_it_is_complete()
    {
        _reader.Show(Top, "Where are");
        Step(Screen(top: 1));
        _reader.Show(Top, "Where are you going now?");
        Step(Screen(top: 2));
        Assert.Empty(_live.Visible);
        Step(Screen(top: 2));

        Assert.Equal(["<Where are you going now?>"], Shown());
    }

    [Fact]
    public void Only_the_changed_part_is_read()
    {
        _reader.Show(Top, "Hello there");
        _reader.Show(Bottom, "Second text");
        Settle(Screen(top: 1, bottom: 1));

        _reader.Show(Bottom, "Another text");
        Settle(Screen(top: 1, bottom: 2));

        Assert.Equal(["<Hello there>", "<Another text>"], Shown());
        Assert.True(_reader.LastArea.Height < 150);
    }

    [Fact]
    public void Translation_disappears_as_soon_as_its_text_does()
    {
        _reader.Show(Top, "Hello there");
        Settle(Screen(top: 1));

        _live.Glance(Screen(top: 0));

        Assert.Empty(_live.Visible);
    }

    [Fact]
    public void Subtitles_stay_while_the_picture_behind_them_moves()
    {
        _reader.Show(Top, "I told you not to go there.");
        Step(Screen(top: 1, noise: 1));
        Step(Screen(top: 1, noise: 2));
        Assert.Single(_live.Visible);

        // One letter misread
        _reader.Show(Top, "l told you not to go there.");
        for (var noise = 3; noise < 20; noise++)
        {
            Step(Screen(top: 1, noise: noise));
            Assert.Equal(["<I told you not to go there.>"], Shown());
        }

        _reader.Clear();
        Step(Screen(top: 0, noise: 21));
        Step(Screen(top: 0, noise: 22));
        Assert.Empty(_live.Visible);
    }

    [Fact]
    public void Unchanged_letters_are_not_judged_again()
    {
        _reader.Show(Top, "Load game");
        Settle(Screen(top: 1));
        var shown = _live.Visible;

        // Something moves nearby and the words are found separately
        _reader.Clear();
        _reader.Show(Top with { Width = 90 }, "Load");
        _reader.Show(Top with { X = 120, Width = 100 }, "game");
        Settle(Screen(top: 1, nearby: true));

        Assert.Same(shown, _live.Visible);
    }

    [Fact]
    public void Rests_longer_after_expensive_readings()
    {
        _reader.Show(Top, "Hello there");
        Settle(Screen(top: 1));
        _reader.Cost = 100;
        Step(Screen(top: 1, noise: 1));

        _clock.Advance(500);
        Assert.False(_live.Glance(Screen(top: 1, noise: 2)));
        _clock.Advance(500);
        Assert.True(_live.Glance(Screen(top: 1, noise: 2)));
    }

    [Theory]
    [InlineData("Yes", "Yet")]
    [InlineData("The door opens in 15 minutes", "The door opens in 16 minutes")]
    public void Small_differences_that_matter_are_noticed(string before, string after)
    {
        _reader.Show(Top, before);
        Settle(Screen(top: 1));
        _reader.Show(Top, after);
        Settle(Screen(top: 2));

        Assert.Equal([$"<{after}>"], Shown());
    }

    [Fact]
    public void Starts_over_when_the_size_changes()
    {
        _reader.Show(Top, "Hello there");
        Settle(Screen(top: 1));

        Assert.True(_live.Glance(new ImageFrame(new byte[100 * 100 * 4], 100, 100, 400)));
        Assert.Empty(_live.Visible);
    }

    private IEnumerable<string> Shown() => _live.Visible.Select(block => block.Translation);

    private void Settle(ImageFrame frame)
    {
        Step(frame);
        Step(frame);
    }

    // Enough time passes between steps for the translator to be ready
    private void Step(ImageFrame frame)
    {
        _clock.Advance(3000);
        if (_live.Glance(frame)) _live.Process(frame, _reader, new FakeTranslator());
    }

    // Light bars stand for letters. The number decides where they are, 0 means none.
    private static ImageFrame Screen(int top = 0, int bottom = 0, int noise = 0, bool nearby = false)
    {
        const int width = 320, height = 320;
        var frame = new ImageFrame(new byte[width * height * 4], width, height, width * 4);
        Array.Fill(frame.Pixels, (byte)30);
        if (noise > 0)
        {
            var random = new Random(noise);
            for (var i = 0; i < frame.Pixels.Length; i++) frame.Pixels[i] = (byte)random.Next(120);
        }

        void Draw(PixelRect area, int text)
        {
            for (var i = 0; i < 10 && text > 0; i++)
            {
                for (var y = area.Y + 5; y < area.Bottom - 5; y++)
                    Array.Fill(frame.Pixels, (byte)250, y * frame.Stride + (area.X + 5 + i * 15 + text * 5) * 4, 5 * 4);
            }
        }

        Draw(Top, top);
        Draw(Bottom, bottom);

        if (nearby) Array.Fill(frame.Pixels, (byte)200, 80 * frame.Stride + 100, 400);

        // The unused fourth byte holds the position, so that the reader knows which part it was given
        for (var i = 0; i < width * height; i++)
            frame.Pixels[i * 4 + 3] = (byte)(i % 2 == 0 ? i % width / 2 : i / width / 2);
        return frame;
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _now;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => _now;

        public void Advance(int milliseconds) => _now += milliseconds;
    }

    private sealed class FakeReader(ManualClock clock) : ITextReader
    {
        private readonly Dictionary<PixelRect, string> _texts = [];

        public int Cost { get; set; } = 30;

        public int Readings { get; private set; }

        public PixelRect LastArea { get; private set; }

        public void Show(PixelRect place, string text) => _texts[place] = text;

        public void Clear() => _texts.Clear();

        public IReadOnlyList<TextLine> Read(ImageFrame frame, bool isQuick, CancellationToken cancellationToken)
        {
            clock.Advance(Cost);
            Readings++;
            LastArea = new PixelRect(frame.Pixels[3] * 2, frame.Pixels[7] * 2, frame.Width, frame.Height);
            return [.. _texts
                .Where(text => !text.Key.Intersect(LastArea).IsEmpty)
                .Select(text => new TextLine(text.Value, text.Key.Offset(-LastArea.X, -LastArea.Y)))];
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeTranslator : ITranslator
    {
        public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default) =>
            [.. texts.Select(text => $"<{text}>")];

        public void Dispose()
        {
        }
    }
}
