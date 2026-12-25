using Glossover.Core.Imaging;

namespace Glossover.Core.Live;

/// <summary>
/// Remembers where the letters of a text are, so that the same text can be recognised in
/// another frame without reading it, also when it has moved.
/// </summary>
internal sealed class LetterMap
{
    private enum Kind : byte
    {
        Outside,
        Edge,
        Letter,
    }

    private const int LetterTolerance = 48;

    // Edges of letters have colours between the letter and what is behind it. They are not
    // compared, because the smallest change of the background would count as another letter.
    private const int OutsideTolerance = 72;
    private const int MaxPoints = 240;
    private const int MinPointsToFollow = 60;
    private const int AroundDistance = 2;

    // Letters in place, compared with a frame that can differ only by what is behind them
    private const double SameShare = 0.88;

    // Edges of letters change a little when a game draws them between two pixels
    private const double MovedShare = 0.75;

    // One other digit changes only a few pixels, so every place is compared separately
    private const double ChangedShare = 0.08;

    // Page scrolls and quick turns of a camera, between two frames
    private const int FarthestMove = 160;
    private static readonly (short X, short Y)[] Moves = OrderMoves();

    private readonly Rgb _color;
    private readonly int _cell;
    private readonly Kind[,] _kinds;

    // Enough points to recognise the text quickly
    private readonly (int X, int Y)[] _letters;
    private readonly (int X, int Y)[] _around;

    /// <param name="frame">Where the text is.</param>
    /// <param name="area">The place of the text.</param>
    /// <param name="color">The colour of its letters.</param>
    /// <param name="lineHeight">Tells how large the letters are.</param>
    public LetterMap(ImageFrame frame, PixelRect area, Rgb color, double lineHeight)
    {
        _color = color;
        _cell = Math.Max(4, (int)(lineHeight / 2));
        area = area.Intersect(frame.Bounds);
        _kinds = new Kind[area.Height, area.Width];
        var letters = new List<(int, int)>();
        var around = new List<(int, int)>();
        for (var y = area.Y; y < area.Bottom; y++)
        {
            for (var x = area.X; x < area.Right; x++)
            {
                var kind = _kinds[y - area.Y, x - area.X] = KindOf(frame, x, y);
                if (kind == Kind.Letter) letters.Add((x - area.X, y - area.Y));
                else if (kind == Kind.Outside && IsNextToLetter(frame, area, x, y)) around.Add((x - area.X, y - area.Y));
            }
        }

        _letters = Pick(letters);
        _around = Pick(around);
    }

    private bool CanFollow => _letters.Length >= MinPointsToFollow && _around.Length >= MinPointsToFollow;

    /// <summary>Tells whether the text is at this place.</summary>
    /// <param name="frame">Where to look.</param>
    /// <param name="x">Left edge of the text.</param>
    /// <param name="y">Top edge of the text.</param>
    /// <param name="hasMoved">Letters that have moved are compared less strictly.</param>
    public bool IsAt(ImageFrame frame, int x, int y, bool hasMoved = false)
    {
        var share = hasMoved ? MovedShare : SameShare;
        return Matches(frame, _letters, x, y, hasMoved ? Kind.Letter : Kind.Edge, Kind.Letter, share)
            && Matches(frame, _around, x, y, Kind.Outside, Kind.Edge, share);
    }

    /// <summary>
    /// Tells whether at least most of the text can be at this place. When it cannot, there is
    /// something else now.
    /// </summary>
    public bool CanBeAt(ImageFrame frame, int x, int y) =>
        Matches(frame, _letters, x, y, Kind.Edge, Kind.Letter, MovedShare)
        && Matches(frame, _around, x, y, Kind.Outside, Kind.Edge, MovedShare);

    /// <summary>Tells whether every letter is the same. Much stricter than <see cref="IsAt"/>.</summary>
    public bool IsUnchanged(ImageFrame frame, int x, int y)
    {
        int width = _kinds.GetLength(1), height = _kinds.GetLength(0);
        if (_letters.Length == 0 || new PixelRect(x, y, width, height).Intersect(frame.Bounds) != new PixelRect(x, y, width, height))
            return false;

        for (var top = 0; top < height; top += _cell)
        {
            for (var left = 0; left < width; left += _cell)
            {
                int letters = 0, wrong = 0;
                for (var cellY = top; cellY < Math.Min(height, top + _cell); cellY++)
                {
                    for (var cellX = left; cellX < Math.Min(width, left + _cell); cellX++)
                    {
                        var kind = _kinds[cellY, cellX];
                        if (kind == Kind.Letter) letters++;
                        if (IsOpposite(kind, KindOf(frame, x + cellX, y + cellY))) wrong++;
                    }
                }

                if (wrong > 1 + letters * ChangedShare) return false;
            }
        }

        return true;
    }

    /// <summary>Looks for the text near its last place, from the closest positions.</summary>
    public (int X, int Y)? FindMove(ImageFrame frame, int x, int y)
    {
        if (!CanFollow) return null;
        foreach (var (moveX, moveY) in Moves)
        {
            if (IsAt(frame, x + moveX, y + moveY, hasMoved: true)) return Improve(frame, x, y, moveX, moveY);
        }

        return null;
    }

    /// <summary>Checks a move made by another text, because pages and cameras move everything at once.</summary>
    public (int X, int Y)? TryMove(ImageFrame frame, int x, int y, (int X, int Y) move) =>
        CanFollow && IsAt(frame, x + move.X, y + move.Y, hasMoved: true) ? Improve(frame, x, y, move.X, move.Y) : null;

    // The first match can be one pixel from the best one
    private (int X, int Y) Improve(ImageFrame frame, int x, int y, int moveX, int moveY)
    {
        var best = (X: moveX, Y: moveY);
        var most = -1;
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                int left = x + moveX + dx, top = y + moveY + dy;
                var count = Count(frame, _letters, left, top, true) + Count(frame, _around, left, top, false);
                if (count < most || (count == most && (dx, dy) != (0, 0))) continue;
                most = count;
                best = (moveX + dx, moveY + dy);
            }
        }

        return best;
    }

    private int Count(ImageFrame frame, (int X, int Y)[] points, int x, int y, bool mustBeLetter) =>
        points.Count(point => IsInside(frame, x + point.X, y + point.Y)
            && IsLetter(frame, x + point.X, y + point.Y) == mustBeLetter);

    // Points are in random order, so a wrong place is rejected after a few of them
    private bool Matches(ImageFrame frame, (int X, int Y)[] points, int x, int y, Kind from, Kind to, double share)
    {
        var allowed = (int)(points.Length * (1 - share));
        foreach (var (pointX, pointY) in points)
        {
            int atX = x + pointX, atY = y + pointY;
            var isRight = IsInside(frame, atX, atY) && KindOf(frame, atX, atY) is var kind && kind >= from && kind <= to;
            if (!isRight && --allowed < 0) return false;
        }

        return true;
    }

    private static bool IsInside(ImageFrame frame, int x, int y) =>
        (uint)x < (uint)frame.Width && (uint)y < (uint)frame.Height;

    private static bool IsOpposite(Kind a, Kind b) =>
        (a, b) is (Kind.Letter, Kind.Outside) or (Kind.Outside, Kind.Letter);

    private Kind KindOf(ImageFrame frame, int x, int y) => frame[x, y].DistanceTo(_color) switch
    {
        < LetterTolerance => Kind.Letter,
        < OutsideTolerance => Kind.Edge,
        _ => Kind.Outside,
    };

    private bool IsLetter(ImageFrame frame, int x, int y) => frame[x, y].DistanceTo(_color) < LetterTolerance;

    private bool IsNextToLetter(ImageFrame frame, PixelRect area, int x, int y) =>
        (x - AroundDistance >= area.X && IsLetter(frame, x - AroundDistance, y))
        || (x + AroundDistance < area.Right && IsLetter(frame, x + AroundDistance, y))
        || (y - AroundDistance >= area.Y && IsLetter(frame, x, y - AroundDistance))
        || (y + AroundDistance < area.Bottom && IsLetter(frame, x, y + AroundDistance));

    private static (int X, int Y)[] Pick(List<(int X, int Y)> points)
    {
        var picked = points.ToArray();
        new Random(1).Shuffle(picked);
        return picked.Length > MaxPoints ? picked[..MaxPoints] : picked;
    }

    private static (short X, short Y)[] OrderMoves()
    {
        const int size = 2 * FarthestMove + 1;
        return [.. Enumerable.Range(0, size * size)
            .Select(i => (X: (short)(i % size - FarthestMove), Y: (short)(i / size - FarthestMove)))
            .Where(move => move != (0, 0))
            .OrderBy(move => move.X * move.X + move.Y * move.Y)];
    }
}
