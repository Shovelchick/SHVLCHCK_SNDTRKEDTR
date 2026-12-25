// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>One corner of a triangle: where it is, where it samples the atlas, and its color.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct DrawVertex : IVertexType
{
    private static readonly VertexDeclaration Declaration = new(
        20,
        new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
        new VertexElement(8, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(16, VertexElementFormat.Color, VertexElementUsage.Color, 0));

    public Vector2 Position;
    public Vector2 Uv;
    public uint Color;

    readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

/// <summary>A run of triangles drawn with the same clip rectangle.</summary>
/// <param name="Clip">Left, top, right and bottom of the area that may be drawn on, in layout units.</param>
/// <param name="FirstIndex">Where its first index is in the list's indices.</param>
/// <param name="IndexCount">How many indices it has.</param>
internal record struct DrawCommand(Vector4 Clip, int FirstIndex, int IndexCount);

/// <summary>Which corners of a rectangle are rounded.</summary>
[Flags]
internal enum Corners
{
    None = 0,
    TopLeft = 1,
    TopRight = 2,
    BottomRight = 4,
    BottomLeft = 8,
    Top = TopLeft | TopRight,
    Bottom = BottomRight | BottomLeft,
    All = TopLeft | TopRight | BottomRight | BottomLeft,
}

/// <summary>
/// The shapes and text of one window, as triangles. Edges are softened with a one pixel fringe, like Dear ImGui's, and
/// each shape is made from the textbook: a path of points, stroked as a strip of quads or filled as a fan.
/// </summary>
internal sealed class DrawList
{
    private readonly FontAtlas _atlas;
    private readonly List<Vector2> _path = [];
    private readonly List<Vector4> _clips = [];
    private readonly List<TextLine> _lines = [];
    private readonly Func<Vector4> _display;

    /// <summary>The triangles' corners.</summary>
    public DrawVertex[] Vertices = new DrawVertex[1024];

    /// <summary>How many of <see cref="Vertices"/> are used.</summary>
    public int VertexCount;

    /// <summary>The triangles, three indices each.</summary>
    public int[] Indices = new int[4096];

    /// <summary>How many of <see cref="Indices"/> are used.</summary>
    public int IndexCount;

    /// <summary>The runs of triangles.</summary>
    public readonly List<DrawCommand> Commands = [];

    /// <param name="atlas">The glyphs and the white square.</param>
    /// <param name="display">The whole display, used as the clip rectangle when none has been pushed.</param>
    public DrawList(FontAtlas atlas, Func<Vector4> display)
    {
        _atlas = atlas;
        _display = display;
    }

    /// <summary>Layout units per pixel on the card, which is the width of the soft edges.</summary>
    public float Fringe { get; set; } = 1;

    /// <summary>Pixels on the card per layout unit.</summary>
    public float PixelsPerUnit { get; set; } = 1;

    /// <summary>Empties the list for a new frame.</summary>
    public void Reset()
    {
        VertexCount = IndexCount = 0;
        Commands.Clear();
        _clips.Clear();
        _path.Clear();
    }

    /// <summary>The area that may be drawn on now.</summary>
    public Vector4 ClipRect => _clips.Count > 0 ? _clips[^1] : _display();

    /// <summary>Limits drawing to a rectangle, inside the one already set when <paramref name="intersect"/> is true.</summary>
    public void PushClipRect(Vector2 min, Vector2 max, bool intersect = false)
    {
        var rect = new Vector4(min.X, min.Y, max.X, max.Y);
        if (intersect) rect = Intersect(rect, ClipRect);
        _clips.Add(rect);
    }

    /// <summary>Goes back to the clip rectangle before the last push.</summary>
    public void PopClipRect() => _clips.RemoveAt(_clips.Count - 1);

    /// <summary>The overlap of two rectangles, which is empty (but never negative) when they do not touch.</summary>
    public static Vector4 Intersect(Vector4 a, Vector4 b)
    {
        var left = Math.Max(a.X, b.X);
        var top = Math.Max(a.Y, b.Y);
        return new Vector4(left, top, Math.Max(left, Math.Min(a.Z, b.Z)), Math.Max(top, Math.Min(a.W, b.W)));
    }

    // Makes room for more triangles, and starts a new command when the clip rectangle has changed.
    private void Reserve(int vertices, int indices)
    {
        if (VertexCount + vertices > Vertices.Length) Array.Resize(ref Vertices, Math.Max(Vertices.Length * 2, VertexCount + vertices));
        if (IndexCount + indices > Indices.Length) Array.Resize(ref Indices, Math.Max(Indices.Length * 2, IndexCount + indices));
        var clip = ClipRect;
        if (Commands.Count == 0 || Commands[^1].Clip != clip) Commands.Add(new DrawCommand(clip, IndexCount, 0));
        Commands[^1] = Commands[^1] with { IndexCount = Commands[^1].IndexCount + indices };
    }

    private int Vertex(Vector2 position, Vector2 uv, uint colour)
    {
        Vertices[VertexCount] = new DrawVertex { Position = position, Uv = uv, Color = colour };
        return VertexCount++;
    }

    private void Triangle(int a, int b, int c)
    {
        Indices[IndexCount++] = a;
        Indices[IndexCount++] = b;
        Indices[IndexCount++] = c;
    }

    private static uint Transparent(uint colour) => colour & 0x00FFFFFF;

    // ---- Plain shapes ----

    /// <summary>A rectangle with sharp corners and sharp edges, filled.</summary>
    public void AddRectFilled(Vector2 min, Vector2 max, uint colour, float rounding = 0, Corners corners = Corners.All)
    {
        if ((colour >> 24) == 0 || max.X <= min.X || max.Y <= min.Y) return;
        if (rounding <= 0 || corners == Corners.None)
        {
            Reserve(4, 6);
            var uv = _atlas.White;
            var a = Vertex(min, uv, colour);
            Vertex(new Vector2(max.X, min.Y), uv, colour);
            Vertex(max, uv, colour);
            Vertex(new Vector2(min.X, max.Y), uv, colour);
            Triangle(a, a + 1, a + 2);
            Triangle(a, a + 2, a + 3);
            return;
        }

        PathRect(min, max, rounding, corners);
        PathFill(colour);
    }

    /// <summary>The outline of a rectangle, drawn just inside its edge.</summary>
    public void AddRect(Vector2 min, Vector2 max, uint colour, float rounding = 0, float thickness = 1, Corners corners = Corners.All)
    {
        if ((colour >> 24) == 0) return;
        var half = new Vector2(0.5f);
        PathRect(min + half, max - half, rounding, corners);
        PathStroke(colour, closed: true, thickness);
    }

    /// <summary>A straight line. The ends are moved half a unit, so that a line one unit thick covers whole pixels.</summary>
    public void AddLine(Vector2 from, Vector2 to, uint colour, float thickness = 1)
    {
        if ((colour >> 24) == 0) return;
        var half = new Vector2(0.5f);
        _path.Add(from + half);
        _path.Add(to + half);
        PathStroke(colour, closed: false, thickness);
    }

    /// <summary>A filled triangle.</summary>
    public void AddTriangleFilled(Vector2 a, Vector2 b, Vector2 c, uint colour)
    {
        if ((colour >> 24) == 0) return;
        _path.Add(a);
        _path.Add(b);
        _path.Add(c);
        PathFill(colour);
    }

    /// <summary>A filled circle.</summary>
    public void AddCircleFilled(Vector2 centre, float radius, uint colour, int segments = 0)
    {
        if ((colour >> 24) == 0 || radius <= 0) return;
        var count = Segments(radius, segments);
        PathArc(centre, radius, 0, MathF.Tau * (count - 1) / count, count - 1);
        PathFill(colour);
    }

    /// <summary>The outline of a circle, drawn just inside its radius.</summary>
    public void AddCircle(Vector2 centre, float radius, uint colour, int segments = 0, float thickness = 1)
    {
        if ((colour >> 24) == 0 || radius <= 0.5f) return;
        var count = Segments(radius, segments);
        PathArc(centre, radius - 0.5f, 0, MathF.Tau * (count - 1) / count, count - 1);
        PathStroke(colour, closed: true, thickness);
    }

    private int Segments(float radius, int wanted)
    {
        if (wanted > 0) return Math.Max(3, wanted);
        // Enough that the polygon is never more than a quarter of a pixel inside the circle.
        var pixels = Math.Max(radius * PixelsPerUnit, 0.5f);
        return Math.Clamp((int)MathF.Ceiling(MathF.Tau / MathF.Acos(Math.Max(0, 1 - 0.25f / pixels))), 12, 128);
    }

    // ---- Paths ----

    /// <summary>Adds a point to the path being built.</summary>
    public void PathLineTo(Vector2 point) => _path.Add(point);

    /// <summary>Adds an arc to the path, from one angle to the other, in the given number of steps.</summary>
    public void PathArc(Vector2 centre, float radius, float from, float to, int steps)
    {
        steps = Math.Max(steps, 1);
        for (var i = 0; i <= steps; i++)
        {
            var angle = from + (to - from) * i / steps;
            _path.Add(centre + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
        }
    }

    /// <summary>Adds an arc to the path, with as many steps as it needs to look round.</summary>
    public void PathArcTo(Vector2 centre, float radius, float from, float to) =>
        PathArc(centre, radius, from, to, Math.Max(2, (int)(Segments(radius, 0) * Math.Abs(to - from) / MathF.Tau)));

    /// <summary>Adds a rectangle, with some corners rounded, to the path.</summary>
    public void PathRect(Vector2 min, Vector2 max, float rounding, Corners corners = Corners.All)
    {
        rounding = Math.Min(rounding, Math.Min(max.X - min.X, max.Y - min.Y) / 2);
        if (rounding <= 0 || corners == Corners.None)
        {
            _path.Add(min);
            _path.Add(new Vector2(max.X, min.Y));
            _path.Add(max);
            _path.Add(new Vector2(min.X, max.Y));
            return;
        }

        var steps = Math.Max(1, (int)(Segments(rounding, 0) / 4));
        void Corner(bool round, Vector2 centre, Vector2 corner, float from)
        {
            if (round) PathArc(centre, rounding, from, from + MathF.PI / 2, steps);
            else _path.Add(corner);
        }

        Corner((corners & Corners.TopLeft) != 0, min + new Vector2(rounding), min, MathF.PI);
        Corner((corners & Corners.TopRight) != 0, new Vector2(max.X - rounding, min.Y + rounding), new Vector2(max.X, min.Y), MathF.PI * 1.5f);
        Corner((corners & Corners.BottomRight) != 0, max - new Vector2(rounding), max, 0);
        Corner((corners & Corners.BottomLeft) != 0, new Vector2(min.X + rounding, max.Y - rounding), new Vector2(min.X, max.Y), MathF.PI / 2);
    }

    /// <summary>Draws the path as a line and clears it.</summary>
    public void PathStroke(uint colour, bool closed = false, float thickness = 1)
    {
        Stroke(CollectionsMarshal.AsSpan(_path), closed, colour, thickness);
        _path.Clear();
    }

    /// <summary>Draws the path as a filled shape (it must be convex) and clears it.</summary>
    public void PathFill(uint colour)
    {
        FillConvex(CollectionsMarshal.AsSpan(_path), colour);
        _path.Clear();
    }

    // The direction at right angles to each edge of a path, with length one.
    private static Vector2[] Normals(ReadOnlySpan<Vector2> points, bool closed)
    {
        var edges = closed ? points.Length : points.Length - 1;
        var normals = new Vector2[points.Length];
        for (var i = 0; i < edges; i++)
        {
            var d = points[(i + 1) % points.Length] - points[i];
            var length = d.Length();
            normals[i] = length > 1e-6f ? new Vector2(d.Y, -d.X) / length : Vector2.Zero;
        }

        return normals;
    }

    // The direction to move a corner point to make its edges move sideways by one: the average of the two edges' normals,
    // lengthened to keep the edges the same distance apart, but not by more than ten times.
    private static Vector2 Miter(Vector2 before, Vector2 after)
    {
        var middle = (before + after) * 0.5f;
        var lengthSquared = middle.LengthSquared();
        if (lengthSquared > 1e-6f) middle *= Math.Min(1 / lengthSquared, 100f);
        return middle;
    }

    private void Stroke(ReadOnlySpan<Vector2> points, bool closed, uint colour, float thickness)
    {
        if (points.Length < 2 || (colour >> 24) == 0) return;
        var fringe = Fringe;
        var normals = Normals(points, closed);
        var count = points.Length;
        // A line thinner than the fringe is as wide as the fringe, and fainter.
        if (thickness < fringe)
        {
            var alpha = (uint)(((colour >> 24) & 0xFF) * (thickness / fringe));
            colour = (colour & 0x00FFFFFF) | (alpha << 24);
            thickness = fringe;
        }

        var inner = (thickness - fringe) * 0.5f;
        var outer = inner + fringe;
        var clear = Transparent(colour);
        var uv = _atlas.White;
        var edges = closed ? count : count - 1;
        Reserve(count * 4, edges * 18);
        var first = VertexCount;
        for (var i = 0; i < count; i++)
        {
            Vector2 miter;
            if (closed) miter = Miter(normals[(i + count - 1) % count], normals[i]);
            else if (i == 0) miter = normals[0];
            else if (i == count - 1) miter = normals[count - 2];
            else miter = Miter(normals[i - 1], normals[i]);
            var p = points[i];
            Vertex(p + miter * outer, uv, clear);
            Vertex(p + miter * inner, uv, colour);
            Vertex(p - miter * inner, uv, colour);
            Vertex(p - miter * outer, uv, clear);
        }

        for (var i = 0; i < edges; i++)
        {
            var a = first + i * 4;
            var b = first + (i + 1) % count * 4;
            for (var strip = 0; strip < 3; strip++)
            {
                Triangle(a + strip, b + strip, b + strip + 1);
                Triangle(a + strip, b + strip + 1, a + strip + 1);
            }
        }
    }

    private void FillConvex(ReadOnlySpan<Vector2> points, uint colour)
    {
        if (points.Length < 3 || (colour >> 24) == 0) return;
        var count = points.Length;
        var normals = Normals(points, closed: true);
        var half = Fringe * 0.5f;
        var clear = Transparent(colour);
        var uv = _atlas.White;
        Reserve(count * 2, (count - 2) * 3 + count * 6);
        var first = VertexCount;
        for (var i = 0; i < count; i++)
        {
            var miter = Miter(normals[(i + count - 1) % count], normals[i]);
            Vertex(points[i] - miter * half, uv, colour);
            Vertex(points[i] + miter * half, uv, clear);
        }

        for (var i = 2; i < count; i++) Triangle(first, first + (i - 1) * 2, first + i * 2);
        for (var i = 0; i < count; i++)
        {
            var a = first + i * 2;
            var b = first + (i + 1) % count * 2;
            Triangle(a, b, b + 1);
            Triangle(a, b + 1, a + 1);
        }
    }

    // ---- Text ----

    /// <summary>Writes text in the font and size in use.</summary>
    public void AddText(Vector2 position, uint colour, ReadOnlySpan<char> text) =>
        AddText(Gui.GetFont(), Gui.GetFontSize(), position, colour, text);

    /// <summary>Draws text with its top left corner at a point. Lines end at a line feed, or wrap at the given width if it is above zero.</summary>
    /// <param name="font">The font.</param>
    /// <param name="size">The height of a line, in layout units.</param>
    /// <param name="position">Where the top of the first line starts.</param>
    /// <param name="colour">The color.</param>
    /// <param name="text">What to write.</param>
    /// <param name="wrapWidth">The most width a line may have, or 0 for no limit.</param>
    public void AddText(GuiFont font, float size, Vector2 position, uint colour, ReadOnlySpan<char> text, float wrapWidth = 0)
    {
        if ((colour >> 24) == 0 || text.IsEmpty) return;
        var clip = ClipRect;
        var scale = PixelsPerUnit;
        var pixelSize = size * scale;
        var ascent = font.Ascent(size);
        var y = position.Y;
        TextLayout.Split(font, size, text, wrapWidth, _lines);
        foreach (var line in _lines)
        {
            if (y + size >= clip.Y && y <= clip.W)
            {
                var pen = position.X;
                // The baseline is on a whole pixel, and so is the left edge of each glyph.
                var baseline = MathF.Round((y + ascent) * scale);
                foreach (var c in text.Slice(line.Start, line.Length))
                {
                    if (c >= ' ' && _atlas.Glyph(font, pixelSize, c) is { } glyph)
                    {
                        var left = MathF.Round(pen * scale) + glyph.Left;
                        var top = baseline - glyph.Top;
                        var min = new Vector2(left, top) / scale;
                        var max = new Vector2(left + glyph.Width, top + glyph.Height) / scale;
                        if (max.X >= clip.X && min.X <= clip.Z)
                        {
                            Reserve(4, 6);
                            var a = Vertex(min, new Vector2(glyph.U0, glyph.V0), colour);
                            Vertex(new Vector2(max.X, min.Y), new Vector2(glyph.U1, glyph.V0), colour);
                            Vertex(max, new Vector2(glyph.U1, glyph.V1), colour);
                            Vertex(new Vector2(min.X, max.Y), new Vector2(glyph.U0, glyph.V1), colour);
                            Triangle(a, a + 1, a + 2);
                            Triangle(a, a + 2, a + 3);
                        }
                    }

                    pen += font.Advance(c, size);
                }
            }

            y += size;
            if (y > clip.W) break;
        }
    }
}
