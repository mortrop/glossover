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
    private readonly FakeTranslator _translator = new();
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
    public void Other_ways_to_read_the_same_letters_do_not_take_turns()
    {
        _reader.Show(Top, "Return to the village");
        Step(Screen(top: 1, noise: 1));
        Step(Screen(top: 1, noise: 2));
        var shown = _live.Visible;
        Assert.Single(shown);

        for (var noise = 3; noise < 20; noise++)
        {
            _reader.Show(Top, noise % 2 == 0 ? "Return to the village" : $"{noise} Retum lo thc viIlage");
            Step(Screen(top: 1, noise: noise));
            Assert.Same(shown, _live.Visible);
        }
    }

    [Fact]
    public void Another_reading_wins_when_it_repeats()
    {
        _reader.Show(Top, "Retum lo thc viIlage");
        Step(Screen(top: 1, noise: 1));
        Step(Screen(top: 1, noise: 2));

        _reader.Show(Top, "Return to the village");
        for (var noise = 3; noise < 6; noise++)
        {
            Step(Screen(top: 1, noise: noise));
            Assert.Single(_live.Visible);
        }

        Assert.Equal(["<Return to the village>"], Shown());
    }

    [Fact]
    public void Changes_that_nobody_can_see_are_not_read()
    {
        ImageFrame before = Screen(top: 1), after = Screen(top: 1);
        for (var i = 0; i < after.Pixels.Length; i += 4) after.Pixels[i] = (byte)Math.Min(255, after.Pixels[i] + 10);
        Assert.Empty(FrameDiff.ChangedAreas(before, after));

        after.Pixels[(100 * after.Stride) + 400] += 10;
        Assert.Equal([new PixelRect(96, 96, 32, 32)], FrameDiff.ChangedAreas(before, after));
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
    public void One_changed_letter_in_a_long_text_is_noticed()
    {
        _reader.Show(Top, "Gold: 1500");
        Settle(Screen(top: 1));
        _reader.Show(Top, "Gold: 1501");
        Settle(Screen(top: 1, isLastLetterOther: true));

        Assert.Equal(["<Gold: 1501>"], Shown());
    }

    [Fact]
    public void Letters_that_stay_are_enough_to_show_a_translation()
    {
        _reader.Show(Top, "Hello there");
        Step(Screen(top: 1, noise: 1));

        for (var noise = 2; noise < 5; noise++)
        {
            _clock.Advance(40);
            _live.Glance(Screen(top: 1, noise: noise));
        }

        // The picture never stops, but there is nothing more to read
        Assert.True(_live.Glance(Screen(top: 1, noise: 6)));
        _live.Process(Screen(top: 1, noise: 6), _reader, _translator, TestContext.Current.CancellationToken);
        Assert.Equal(["<Hello there>"], Shown());
    }

    [Fact]
    public void Translations_follow_moving_texts()
    {
        _reader.Show(Top, "Old fisherman");
        Settle(Screen(top: 1));

        for (var x = 7; x < 70; x += 7)
        {
            _live.Glance(Screen(top: 1, moveX: x, moveY: x / 7));
            var shown = Assert.Single(_live.Visible);
            Assert.True(_live.IsMoving);
            Assert.Equal((Top.X + x, Top.Y + x / 7), (shown.Source.Bounds.X, shown.Source.Bounds.Y));
            Assert.Equal(shown.Source.Bounds, shown.Area.Intersect(shown.Source.Bounds));
        }

        _live.Glance(Screen(top: 1, moveX: 63, moveY: 9));
        Assert.False(_live.IsMoving);
        Assert.Equal(1, _reader.Readings);
        Assert.Equal(1, _translator.Calls);
    }

    [Fact]
    public void A_text_found_far_away_is_not_translated_again()
    {
        _reader.Show(Top, "Old fisherman");
        Settle(Screen(top: 1));

        _reader.Clear();
        _reader.Show(Top with { Y = 270 }, "Old fisherman");
        Step(Screen(top: 1, moveY: 250));

        Assert.Equal(270, Assert.Single(_live.Visible).Source.Bounds.Y);
        Assert.Equal(1, _translator.Calls);
    }

    [Fact]
    public void A_text_that_comes_back_does_not_have_to_wait()
    {
        _reader.Show(Top, "Old fisherman");
        Settle(Screen(top: 1));
        _reader.Clear();
        Settle(Screen());
        Assert.Empty(_live.Visible);

        _reader.Show(Bottom, "Old fisherman");
        Step(Screen(bottom: 1));

        Assert.Equal(["<Old fisherman>"], Shown());
    }

    [Fact]
    public void Many_texts_appear_a_few_at_a_time()
    {
        _reader.Show(Top, "Hello there");
        _reader.Show(Bottom, "Second text");
        _translator.BatchSize = 1;
        var seen = new List<int>();
        _translator.Translating += () => seen.Add(_live.Visible.Count);

        Settle(Screen(top: 1, bottom: 1));

        Assert.Equal([0, 1], seen);
        Assert.Equal(2, _live.Visible.Count);
    }

    [Fact]
    public void Texts_move_while_they_are_translated()
    {
        _reader.Show(Top, "Old fisherman");
        _translator.Translating += () => Assert.False(_live.Glance(Screen(top: 1, moveX: 12)));

        Settle(Screen(top: 1));

        Assert.Equal(Top.X + 12, Assert.Single(_live.Visible).Source.Bounds.X);
    }

    [Fact]
    public void Nothing_is_shown_when_reset_during_the_work()
    {
        _reader.Show(Top, "Old fisherman");
        _translator.Translating += () => _live.Reset();

        Settle(Screen(top: 1));

        Assert.Empty(_live.Visible);
    }

    [Fact]
    public void Words_joined_by_a_quick_reading_are_corrected()
    {
        // Large enough to be read quickly at first
        var frame = Screen(top: 1, size: 1100);
        _reader.Show(Top, "Magicring");
        Settle(frame);
        Assert.Equal(["<Magicring>"], Shown());

        _reader.Clear();
        _reader.Show(Top with { Width = 204 }, "Magic ring");
        Settle(frame);
        Assert.Equal(["<Magic ring>"], Shown());

        _clock.Advance(10_000);
        Assert.False(_live.Glance(frame));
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
        if (_live.Glance(frame)) _live.Process(frame, _reader, _translator);
    }

    // Light bars stand for letters. The number decides how they look, 0 means none.
    private static ImageFrame Screen(
        int top = 0,
        int bottom = 0,
        int noise = 0,
        bool nearby = false,
        int moveX = 0,
        int moveY = 0,
        bool isLastLetterOther = false,
        int size = 320)
    {
        int width = size, height = size;
        var frame = new ImageFrame(new byte[width * height * 4], width, height, width * 4);
        Array.Fill(frame.Pixels, (byte)30);
        if (noise > 0)
        {
            var random = new Random(noise);
            for (var i = 0; i < frame.Pixels.Length; i++) frame.Pixels[i] = (byte)random.Next(120);
        }

        void Draw(PixelRect area, int text)
        {
            var random = new Random(text);
            for (var i = 0; i < 12 && text > 0; i++)
            {
                var (left, top, end) = (area.X + 5 + i * 16 + random.Next(8), random.Next(5, 12), random.Next(5, 12));
                if (i == 11 && isLastLetterOther) end -= 4;
                for (var y = area.Y + top; y < area.Bottom - end; y++)
                    Array.Fill(frame.Pixels, (byte)250, y * frame.Stride + left * 4, 3 * 4);
            }
        }

        Draw(Top.Offset(moveX, moveY), top);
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

        public IReadOnlyList<TextLine> Read(
            ImageFrame frame,
            bool isQuick,
            Func<IReadOnlyList<PixelRect>, List<PixelRect>>? choose,
            CancellationToken cancellationToken)
        {
            clock.Advance(Cost);
            Readings++;
            LastArea = new PixelRect(frame.Pixels[3] * 2, frame.Pixels[7] * 2, frame.Width, frame.Height);
            var lines = _texts
                .Where(text => !text.Key.Intersect(LastArea).IsEmpty)
                .Select(text => new TextLine(text.Value, text.Key.Offset(-LastArea.X, -LastArea.Y)))
                .ToList();
            var chosen = choose?.Invoke(lines.ConvertAll(line => line.Bounds));
            return chosen is null ? lines : lines.FindAll(line => chosen.Contains(line.Bounds));
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeTranslator : ITranslator
    {
        public event Action? Translating;

        public int BatchSize { get; set; } = int.MaxValue;

        public int Calls { get; private set; }

        public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Calls++;
            Translating?.Invoke();
            return [.. texts.Select(text => $"<{text}>")];
        }

        public void Dispose()
        {
        }
    }
}
