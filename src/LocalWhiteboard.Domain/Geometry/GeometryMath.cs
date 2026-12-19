namespace LocalWhiteboard.Domain.Geometry;

/// <summary>Distances, rotations and boxes on the board, where y points down.</summary>
public static class GeometryMath
{
    private const float SameCut = 1e-5f;

    /// <summary>The length of the diagonal of a (dx, dy) step.</summary>
    /// <param name="dx">The step along x.</param>
    /// <param name="dy">The step along y.</param>
    /// <returns>The length.</returns>
    public static float Hypot(float dx, float dy) => MathF.Sqrt((dx * dx) + (dy * dy));

    /// <summary>How far a point is from the nearest point of a segment.</summary>
    /// <param name="point">The point.</param>
    /// <param name="start">One end of the segment.</param>
    /// <param name="end">The other end of the segment.</param>
    /// <returns>The distance.</returns>
    public static float DistanceToSegment((float X, float Y) point, (float X, float Y) start, (float X, float Y) end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var squaredLength = (dx * dx) + (dy * dy);
        var along = squaredLength > 0 ? (((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / squaredLength : 0f;
        along = Math.Clamp(along, 0f, 1f);
        return Hypot(point.X - (start.X + (along * dx)), point.Y - (start.Y + (along * dy)));
    }

    /// <summary>Whether any part of a segment is in a box, its edges included.</summary>
    /// <param name="start">One end of the segment.</param>
    /// <param name="end">The other end of the segment.</param>
    /// <param name="box">The box.</param>
    /// <returns>True when the segment reaches the box.</returns>
    public static bool SegmentTouches((float X, float Y) start, (float X, float Y) end, Bounds box)
    {
        float from = 0f, to = 1f;
        return Narrow((start.X, end.X - start.X), (box.X, box.Right), ref from, ref to)
            && Narrow((start.Y, end.Y - start.Y), (box.Y, box.Bottom), ref from, ref to);
    }

    /// <summary>
    /// Whether any part of a segment is inside a polygon, by the even-odd rule: the segment is cut where it meets the edges, and
    /// each piece is judged by its middle.
    /// </summary>
    /// <param name="start">One end of the segment.</param>
    /// <param name="end">The other end of the segment.</param>
    /// <param name="corners">The polygon's corners, in order around it.</param>
    /// <returns>True when some of the segment is inside.</returns>
    public static bool SegmentEnters((float X, float Y) start, (float X, float Y) end, IReadOnlyList<(float X, float Y)> corners)
    {
        ArgumentNullException.ThrowIfNull(corners);
        var cuts = new List<float> { 0f, 1f };
        for (int index = 0, previous = corners.Count - 1; index < corners.Count; previous = index++)
        {
            if (Meeting((start, end), (corners[previous], corners[index])) is { } along)
            {
                cuts.Add(along);
            }
        }

        cuts.Sort();
        return Enumerable.Range(1, cuts.Count - 1)
            .Where(index => cuts[index] - cuts[index - 1] > SameCut)
            .Select(index => (cuts[index - 1] + cuts[index]) / 2)
            .Any(middle => PointInPolygon((start.X + (middle * (end.X - start.X)), start.Y + (middle * (end.Y - start.Y))), corners));
    }

    /// <summary>Whether a point is inside a polygon, which may be concave, by the even-odd rule.</summary>
    /// <param name="point">The point.</param>
    /// <param name="corners">The polygon's corners, in order around it.</param>
    /// <returns>True when the point is inside.</returns>
    public static bool PointInPolygon((float X, float Y) point, IReadOnlyList<(float X, float Y)> corners)
    {
        ArgumentNullException.ThrowIfNull(corners);
        var inside = false;
        for (int index = 0, previous = corners.Count - 1; index < corners.Count; previous = index++)
        {
            var corner = corners[index];
            var before = corners[previous];
            if ((corner.Y > point.Y) != (before.Y > point.Y) &&
                point.X < ((before.X - corner.X) * (point.Y - corner.Y) / (before.Y - corner.Y)) + corner.X)
            {
                inside ^= true;
            }
        }

        return inside;
    }

    /// <summary>A point rotated clockwise, as seen on screen where y points down, about a pivot.</summary>
    /// <param name="point">The point.</param>
    /// <param name="pivot">The point it rotates about.</param>
    /// <param name="radians">How far to rotate.</param>
    /// <returns>Where the point ends up; exactly the same point when <paramref name="radians"/> is 0.</returns>
    public static (float X, float Y) Rotate((float X, float Y) point, (float X, float Y) pivot, float radians)
    {
        if (radians == 0f)
        {
            return point;
        }

        var cosine = MathF.Cos(radians);
        var sine = MathF.Sin(radians);
        var dx = point.X - pivot.X;
        var dy = point.Y - pivot.Y;
        return (pivot.X + (dx * cosine) - (dy * sine), pivot.Y + (dx * sine) + (dy * cosine));
    }

    /// <summary>
    /// An angle kept in (-pi, pi]. An angle that isn't a finite number becomes 0, and so does one too small to see, so a
    /// full rotation comes back to exactly 0.
    /// </summary>
    /// <param name="radians">The angle.</param>
    /// <returns>The same angle, in range.</returns>
    public static float NormalizeAngle(float radians)
    {
        if (float.IsNaN(radians) || float.IsInfinity(radians))
        {
            return 0f;
        }

        const float FullRotation = MathF.PI * 2;
        radians %= FullRotation;
        if (radians > MathF.PI)
        {
            radians -= FullRotation;
        }
        else if (radians <= -MathF.PI)
        {
            radians += FullRotation;
        }

        return MathF.Abs(radians) < 1e-5f ? 0f : radians;
    }

    /// <summary>The corners of a frame rotated about its own middle.</summary>
    /// <param name="frame">The upright frame.</param>
    /// <param name="angle">How far it is rotated, clockwise.</param>
    /// <returns>The top-left, top-right, bottom-right and bottom-left corners, in that order.</returns>
    public static IReadOnlyList<(float X, float Y)> FrameCorners(Bounds frame, float angle)
    {
        var pivot = frame.Middle;
        return
        [
            Rotate((frame.X, frame.Y), pivot, angle),
            Rotate((frame.Right, frame.Y), pivot, angle),
            Rotate((frame.Right, frame.Bottom), pivot, angle),
            Rotate((frame.X, frame.Bottom), pivot, angle),
        ];
    }

    /// <summary>The upright box around a frame rotated about its own middle, worked out without making its corners.</summary>
    /// <param name="frame">The upright frame.</param>
    /// <param name="angle">How far it is rotated, clockwise.</param>
    /// <returns>The box around the rotated frame; exactly <paramref name="frame"/> when <paramref name="angle"/> is 0.</returns>
    public static Bounds RotatedFrameBounds(Bounds frame, float angle)
    {
        if (angle == 0f)
        {
            return frame;
        }

        var cosine = MathF.Abs(MathF.Cos(angle));
        var sine = MathF.Abs(MathF.Sin(angle));
        var width = (cosine * frame.Width) + (sine * frame.Height);
        var height = (sine * frame.Width) + (cosine * frame.Height);
        var (middleX, middleY) = frame.Middle;
        return new Bounds(middleX - (width / 2), middleY - (height / 2), width, height);
    }

    /// <summary>The smallest upright box that holds every one of the points.</summary>
    /// <param name="points">The points.</param>
    /// <returns>The box around them.</returns>
    public static Bounds BoundsOfPoints(IEnumerable<(float X, float Y)> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
        foreach (var (pointX, pointY) in points)
        {
            left = MathF.Min(left, pointX);
            top = MathF.Min(top, pointY);
            right = MathF.Max(right, pointX);
            bottom = MathF.Max(bottom, pointY);
        }

        return new Bounds(left, top, right - left, bottom - top);
    }

    /// <summary>How far along a segment an edge meets it, as a fraction of the segment, or null when they do not meet or are parallel.</summary>
    private static float? Meeting(((float X, float Y) Start, (float X, float Y) End) segment, ((float X, float Y) Start, (float X, float Y) End) edge)
    {
        float runX = segment.End.X - segment.Start.X, runY = segment.End.Y - segment.Start.Y;
        float edgeX = edge.End.X - edge.Start.X, edgeY = edge.End.Y - edge.Start.Y;
        var spread = (runX * edgeY) - (runY * edgeX);
        if (spread == 0f)
        {
            return null;
        }

        float toX = edge.Start.X - segment.Start.X, toY = edge.Start.Y - segment.Start.Y;
        var along = ((toX * edgeY) - (toY * edgeX)) / spread;
        var alongEdge = ((toX * runY) - (toY * runX)) / spread;
        return along is >= 0f and <= 1f && alongEdge is >= -SameCut and <= 1f + SameCut ? along : null;
    }

    /// <summary>Narrows the stretch of a segment, as fractions of it, to what lies between two edges along one axis.</summary>
    private static bool Narrow((float Start, float Step) axis, (float Low, float High) edges, ref float from, ref float to)
    {
        var (start, step) = axis;
        if (step == 0f)
        {
            return start >= edges.Low && start <= edges.High;
        }

        float first = (edges.Low - start) / step, second = (edges.High - start) / step;
        from = MathF.Max(from, MathF.Min(first, second));
        to = MathF.Min(to, MathF.Max(first, second));
        return from <= to;
    }
}
