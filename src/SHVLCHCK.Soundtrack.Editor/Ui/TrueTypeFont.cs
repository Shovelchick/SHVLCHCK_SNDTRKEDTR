// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>
/// A TrueType font read from its bytes, written from the TrueType and OpenType specifications (the head, hhea, maxp, hmtx,
/// cmap, loca and glyf tables). It reads outlines and draws them as grey-scale bitmaps. It does no hinting and no kerning.
/// </summary>
internal sealed class TrueTypeFont
{
    /// <summary>One glyph drawn as a bitmap, positioned from the pen on the baseline, in pixels.</summary>
    /// <param name="Width">The bitmap's width in pixels.</param>
    /// <param name="Height">The bitmap's height in pixels.</param>
    /// <param name="Left">Pixels from the pen to the bitmap's left edge.</param>
    /// <param name="Top">Pixels from the baseline up to the bitmap's top edge.</param>
    /// <param name="Coverage">One byte per pixel, row by row from the top, 0 for empty and 255 for covered.</param>
    public readonly record struct Bitmap(int Width, int Height, int Left, int Top, byte[] Coverage);

    private readonly byte[] _data;
    private readonly int _glyf, _loca, _hmtx, _cmap4, _cmap12;
    private readonly bool _longLoca;
    private readonly int _glyphCount, _metricCount;

    /// <summary>Font units in one em.</summary>
    public int UnitsPerEm { get; }

    /// <summary>The distance from the baseline to the top of the tallest letters, in font units.</summary>
    public int Ascent { get; }

    /// <summary>The distance from the baseline to the bottom of the lowest letters, in font units (negative).</summary>
    public int Descent { get; }

    /// <param name="data">The contents of a .ttf file.</param>
    public TrueTypeFont(byte[] data)
    {
        _data = data;
        // A font collection or a font with PostScript outlines is not supported.
        var version = U32(0);
        if (version != 0x00010000 && version != 0x74727565) throw new InvalidDataException("Not a TrueType font.");
        var tables = new Dictionary<string, (int Offset, int Length)>();
        var count = U16(4);
        for (var i = 0; i < count; i++)
        {
            var record = 12 + i * 16;
            tables[System.Text.Encoding.ASCII.GetString(data, record, 4)] = (checked((int)U32(record + 8)), checked((int)U32(record + 12)));
        }

        int Need(string name) => tables.TryGetValue(name, out var table) ? table.Offset
            : throw new InvalidDataException($"The font has no {name} table.");
        var head = Need("head");
        var hhea = Need("hhea");
        var maxp = Need("maxp");
        _glyf = Need("glyf");
        _loca = Need("loca");
        _hmtx = Need("hmtx");
        var cmap = Need("cmap");
        UnitsPerEm = U16(head + 18);
        _longLoca = S16(head + 50) != 0;
        Ascent = S16(hhea + 4);
        Descent = S16(hhea + 6);
        _metricCount = U16(hhea + 34);
        _glyphCount = U16(maxp + 4);

        // The character map: the Unicode subtables, either format 4 (the basic plane) or format 12 (everything).
        var subtables = U16(cmap + 2);
        for (var i = 0; i < subtables; i++)
        {
            var platform = U16(cmap + 4 + i * 8);
            var encoding = U16(cmap + 6 + i * 8);
            var at = cmap + checked((int)U32(cmap + 8 + i * 8));
            var unicode = platform == 0 || (platform == 3 && encoding is 1 or 10);
            if (!unicode) continue;
            var format = U16(at);
            if (format == 4 && _cmap4 == 0) _cmap4 = at;
            else if (format == 12 && _cmap12 == 0) _cmap12 = at;
        }

        if (_cmap4 == 0 && _cmap12 == 0) throw new InvalidDataException("The font has no Unicode character map.");
    }

    private ushort U16(int at) => (ushort)((_data[at] << 8) | _data[at + 1]);

    private short S16(int at) => (short)U16(at);

    private uint U32(int at) => ((uint)_data[at] << 24) | ((uint)_data[at + 1] << 16) | ((uint)_data[at + 2] << 8) | _data[at + 3];

    /// <summary>The glyph for a character, or 0 (the font's "missing" glyph) when it has none.</summary>
    public int GlyphOf(int codePoint)
    {
        if (_cmap12 != 0)
        {
            var groups = (int)U32(_cmap12 + 12);
            int low = 0, high = groups - 1;
            while (low <= high)
            {
                var middle = (low + high) / 2;
                var at = _cmap12 + 16 + middle * 12;
                if (codePoint < U32(at)) high = middle - 1;
                else if (codePoint > U32(at + 4)) low = middle + 1;
                else return (int)(U32(at + 8) + (uint)codePoint - U32(at));
            }

            return 0;
        }

        if (codePoint > 0xFFFF) return 0;
        var segments = U16(_cmap4 + 6) / 2;
        var ends = _cmap4 + 14;
        var starts = ends + segments * 2 + 2;
        var deltas = starts + segments * 2;
        var offsets = deltas + segments * 2;
        for (var i = 0; i < segments; i++)
        {
            if (codePoint > U16(ends + i * 2)) continue;
            var start = U16(starts + i * 2);
            if (codePoint < start) return 0;
            var range = U16(offsets + i * 2);
            if (range == 0) return (codePoint + S16(deltas + i * 2)) & 0xFFFF;
            var glyph = U16(offsets + i * 2 + range + (codePoint - start) * 2);
            return glyph == 0 ? 0 : (glyph + S16(deltas + i * 2)) & 0xFFFF;
        }

        return 0;
    }

    /// <summary>How far the pen moves after a glyph, in font units.</summary>
    public int Advance(int glyph)
    {
        var index = Math.Min(glyph, _metricCount - 1);
        return U16(_hmtx + index * 4);
    }

    private (int Start, int End) Range(int glyph)
    {
        if (glyph < 0 || glyph >= _glyphCount) return (0, 0);
        return _longLoca
            ? (checked((int)U32(_loca + glyph * 4)), checked((int)U32(_loca + glyph * 4 + 4)))
            : (U16(_loca + glyph * 2) * 2, U16(_loca + glyph * 2 + 2) * 2);
    }

    // One closed outline as points that are on the curve or are control points of a quadratic curve.
    private readonly record struct Point(float X, float Y, bool OnCurve);

    private List<List<Point>> Outline(int glyph, int depth = 0)
    {
        List<List<Point>> contours = [];
        var (start, end) = Range(glyph);
        if (end <= start || depth > 8) return contours;
        var at = _glyf + start;
        var count = S16(at);
        if (count >= 0)
        {
            ReadSimple(at, count, contours);
            return contours;
        }

        // A composite glyph: other glyphs, each moved, and perhaps scaled.
        at += 10;
        while (true)
        {
            var flags = U16(at);
            var part = U16(at + 2);
            at += 4;
            float dx, dy;
            if ((flags & 0x1) != 0)
            {
                (dx, dy) = ((flags & 0x2) != 0 ? S16(at) : 0, (flags & 0x2) != 0 ? S16(at + 2) : 0);
                at += 4;
            }
            else
            {
                (dx, dy) = ((flags & 0x2) != 0 ? (sbyte)_data[at] : 0, (flags & 0x2) != 0 ? (sbyte)_data[at + 1] : 0);
                at += 2;
            }

            float a = 1, b = 0, c = 0, d = 1;
            float Fixed(int offset) => S16(offset) / 16384f;
            if ((flags & 0x8) != 0)
            {
                a = d = Fixed(at);
                at += 2;
            }
            else if ((flags & 0x40) != 0)
            {
                (a, d) = (Fixed(at), Fixed(at + 2));
                at += 4;
            }
            else if ((flags & 0x80) != 0)
            {
                (a, b, c, d) = (Fixed(at), Fixed(at + 2), Fixed(at + 4), Fixed(at + 6));
                at += 8;
            }

            foreach (var contour in Outline(part, depth + 1))
                contours.Add([.. contour.Select(p => new Point(a * p.X + c * p.Y + dx, b * p.X + d * p.Y + dy, p.OnCurve))]);
            if ((flags & 0x20) == 0) break;
        }

        return contours;
    }

    private void ReadSimple(int at, int count, List<List<Point>> contours)
    {
        if (count == 0) return;
        var ends = at + 10;
        var points = U16(ends + (count - 1) * 2) + 1;
        var instructions = U16(ends + count * 2);
        var cursor = ends + count * 2 + 2 + instructions;
        var flags = new byte[points];
        for (var i = 0; i < points;)
        {
            var flag = _data[cursor++];
            flags[i++] = flag;
            if ((flag & 8) == 0) continue;
            for (var repeat = _data[cursor++]; repeat > 0 && i < points; repeat--) flags[i++] = flag;
        }

        var xs = new int[points];
        var ys = new int[points];
        var value = 0;
        for (var i = 0; i < points; i++)
        {
            if ((flags[i] & 2) != 0)
            {
                var delta = _data[cursor++];
                value += (flags[i] & 16) != 0 ? delta : -delta;
            }
            else if ((flags[i] & 16) == 0)
            {
                value += S16(cursor);
                cursor += 2;
            }

            xs[i] = value;
        }

        value = 0;
        for (var i = 0; i < points; i++)
        {
            if ((flags[i] & 4) != 0)
            {
                var delta = _data[cursor++];
                value += (flags[i] & 32) != 0 ? delta : -delta;
            }
            else if ((flags[i] & 32) == 0)
            {
                value += S16(cursor);
                cursor += 2;
            }

            ys[i] = value;
        }

        var first = 0;
        for (var contour = 0; contour < count; contour++)
        {
            var last = U16(ends + contour * 2);
            var list = new List<Point>(last - first + 1);
            for (var i = first; i <= last; i++) list.Add(new Point(xs[i], ys[i], (flags[i] & 1) != 0));
            contours.Add(list);
            first = last + 1;
        }
    }

    /// <summary>Draws a glyph at the given size, with its origin on a whole pixel.</summary>
    /// <param name="glyph">The glyph from <see cref="GlyphOf"/>.</param>
    /// <param name="pixelsPerUnit">How many pixels one font unit is.</param>
    /// <returns>The bitmap, or null for a glyph with nothing to draw, such as a space.</returns>
    public Bitmap? Draw(int glyph, float pixelsPerUnit)
    {
        var contours = Outline(glyph);
        if (contours.Count == 0) return null;

        // Flatten each outline to straight lines, in pixels with y going down from the baseline.
        List<List<Vector2>> shapes = [];
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var contour in contours)
        {
            var shape = Flatten(contour, pixelsPerUnit);
            if (shape.Count < 3) continue;
            shapes.Add(shape);
            foreach (var p in shape)
            {
                minX = Math.Min(minX, p.X);
                maxX = Math.Max(maxX, p.X);
                minY = Math.Min(minY, p.Y);
                maxY = Math.Max(maxY, p.Y);
            }
        }

        if (shapes.Count == 0) return null;
        var left = (int)MathF.Floor(minX) - 1;
        var top = (int)MathF.Floor(minY) - 1;
        var width = (int)MathF.Ceiling(maxX) + 1 - left;
        var height = (int)MathF.Ceiling(maxY) + 1 - top;
        if (width <= 0 || height <= 0 || width > 1024 || height > 1024) return null;

        // Each edge adds the area it covers to the pixels it crosses, and a running total along each row gives the coverage.
        var stride = width + 2;
        var area = new float[stride * height + 2];
        foreach (var shape in shapes)
            for (var i = 0; i < shape.Count; i++)
                Edge(area, stride, height, shape[i] - new Vector2(left, top), shape[(i + 1) % shape.Count] - new Vector2(left, top));

        var coverage = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            var sum = 0f;
            for (var x = 0; x < width; x++)
            {
                sum += area[y * stride + x];
                coverage[y * width + x] = (byte)Math.Min(255, (int)(MathF.Abs(sum) * 255 + 0.5f));
            }
        }

        // y was measured downwards from the baseline, so the top is that many pixels above it.
        return new Bitmap(width, height, left, -top, coverage);
    }

    private static List<Vector2> Flatten(List<Point> contour, float scale)
    {
        // The points start at an on-curve point: the first one, or the middle of two control points.
        var points = new List<Point>(contour.Count + 2);
        var begin = contour.FindIndex(p => p.OnCurve);
        if (begin < 0)
        {
            var a = contour[0];
            var b = contour[^1];
            points.Add(new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2, true));
            points.AddRange(contour);
        }
        else
        {
            for (var i = 0; i < contour.Count; i++) points.Add(contour[(begin + i) % contour.Count]);
        }

        var result = new List<Vector2>();
        Vector2 Pixel(Point p) => new(p.X * scale, -p.Y * scale);
        var current = Pixel(points[0]);
        result.Add(current);
        var count = points.Count;
        var index = 1;
        while (index <= count)
        {
            var point = points[index % count];
            if (point.OnCurve)
            {
                current = Pixel(point);
                if (index < count) result.Add(current);
                index++;
                continue;
            }

            // A control point: the curve ends at the next on-curve point, or halfway to the next control point.
            var next = points[(index + 1) % count];
            var control = Pixel(point);
            Vector2 target;
            if (next.OnCurve)
            {
                target = Pixel(next);
                index += 2;
            }
            else
            {
                target = (control + Pixel(next)) / 2;
                index++;
            }

            var deviation = (current - 2 * control + target).Length();
            var steps = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(deviation) * 1.5f), 2, 24);
            for (var step = 1; step <= steps; step++)
            {
                var t = step / (float)steps;
                var s = 1 - t;
                result.Add(s * s * current + 2 * s * t * control + t * t * target);
            }

            current = target;
        }

        // The loop closes by itself, so the last point is not the first again.
        if (result.Count > 1 && Vector2.DistanceSquared(result[0], result[^1]) < 1e-6f) result.RemoveAt(result.Count - 1);
        return result;
    }

    private static void Edge(float[] area, int stride, int height, Vector2 from, Vector2 to)
    {
        if (from.Y == to.Y) return;
        float direction;
        if (from.Y < to.Y)
        {
            direction = 1;
        }
        else
        {
            direction = -1;
            (from, to) = (to, from);
        }

        var slope = (to.X - from.X) / (to.Y - from.Y);
        var x = from.X;
        var first = Math.Max(0, (int)from.Y);
        if (from.Y < 0) x -= from.Y * slope;
        var last = Math.Min(height, (int)MathF.Ceiling(to.Y));
        for (var y = first; y < last; y++)
        {
            var row = y * stride;
            var dy = Math.Min(y + 1, to.Y) - Math.Max(y, from.Y);
            var nextX = x + slope * dy;
            var d = dy * direction;
            var (x0, x1) = x < nextX ? (x, nextX) : (nextX, x);
            var x0Floor = MathF.Floor(x0);
            var x0i = (int)x0Floor;
            var x1Ceil = MathF.Ceiling(x1);
            var x1i = (int)x1Ceil;
            if (x1i <= x0i + 1)
            {
                var middle = 0.5f * (x + nextX) - x0Floor;
                area[row + x0i] += d - d * middle;
                area[row + x0i + 1] += d * middle;
            }
            else
            {
                var s = 1 / (x1 - x0);
                var x0f = x0 - x0Floor;
                var a0 = 0.5f * s * (1 - x0f) * (1 - x0f);
                var x1f = x1 - x1Ceil + 1;
                var am = 0.5f * s * x1f * x1f;
                area[row + x0i] += d * a0;
                if (x1i == x0i + 2)
                {
                    area[row + x0i + 1] += d * (1 - a0 - am);
                }
                else
                {
                    var a1 = s * (1.5f - x0f);
                    area[row + x0i + 1] += d * (a1 - a0);
                    for (var xi = x0i + 2; xi < x1i - 1; xi++) area[row + xi] += d * s;
                    var a2 = a1 + (x1i - x0i - 3) * s;
                    area[row + x1i - 1] += d * (1 - a2 - am);
                }

                area[row + x1i] += d * am;
            }

            x = nextX;
        }
    }
}
