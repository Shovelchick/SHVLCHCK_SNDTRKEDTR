// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>A font and its measures. Sizes are the height of a line of text, as in the rest of the editor.</summary>
internal sealed class GuiFont
{
    private readonly Dictionary<int, int> _glyphs = [];
    private readonly Dictionary<int, int> _advances = [];

    /// <param name="data">The contents of a .ttf file.</param>
    /// <param name="advanceScale">A little more or less than 1 to space the letters wider or closer than the font itself does.</param>
    public GuiFont(byte[] data, float advanceScale = 1)
    {
        Font = new TrueTypeFont(data);
        AdvanceScale = advanceScale;
    }

    /// <summary>How much wider than the font says the letters are spaced.</summary>
    public float AdvanceScale { get; }

    /// <summary>The font file.</summary>
    public TrueTypeFont Font { get; }

    /// <summary>How many pixels one font unit is, when a line of text is the given number of pixels high.</summary>
    public float PixelsPerUnit(float size) => size / (Font.Ascent - Font.Descent);

    /// <summary>The distance from the top of a line to its baseline.</summary>
    public float Ascent(float size) => MathF.Ceiling(Font.Ascent * PixelsPerUnit(size) * Density) / Density;

    /// <summary>The glyph for a character.</summary>
    public int GlyphOf(char c)
    {
        if (_glyphs.TryGetValue(c, out var glyph)) return glyph;
        return _glyphs[c] = Font.GlyphOf(c);
    }

    /// <summary>Pixels on the card per layout unit, which the interface sets each frame.</summary>
    public static float Density { get; set; } = 1;

    /// <summary>How far the pen moves after a character. It is a whole number of pixels on the card, so that letters keep their spacing.</summary>
    public float Advance(char c, float size)
    {
        var glyph = GlyphOf(c);
        if (!_advances.TryGetValue(glyph, out var units)) _advances[glyph] = units = Font.Advance(glyph);
        return MathF.Round(units * PixelsPerUnit(size) * AdvanceScale * Density) / Density;
    }
}

/// <summary>Where a glyph is in the atlas, and how it sits against the pen.</summary>
/// <param name="U0">Left edge in the atlas, 0 to 1.</param>
/// <param name="V0">Top edge in the atlas, 0 to 1.</param>
/// <param name="U1">Right edge in the atlas, 0 to 1.</param>
/// <param name="V1">Bottom edge in the atlas, 0 to 1.</param>
/// <param name="Left">Pixels from the pen to the glyph's left edge.</param>
/// <param name="Top">Pixels from the baseline up to the glyph's top edge.</param>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
internal readonly record struct AtlasGlyph(float U0, float V0, float U1, float V1, int Left, int Top, int Width, int Height);

/// <summary>
/// One picture holding every glyph that has been drawn, at each size they were drawn at, and a white pixel that the shapes use.
/// It is made of bytes in memory, so it works without a graphics device; <see cref="GuiRenderer"/> copies it to the card.
/// </summary>
internal sealed class FontAtlas
{
    /// <summary>The picture is this many pixels wide and high.</summary>
    public const int Size = 2048;

    private readonly Dictionary<(GuiFont Font, int Size, char Character), AtlasGlyph?> _glyphs = [];
    private int _x = 2, _y = 2, _rowHeight;

    /// <summary>The pixels, four bytes each: white, with the glyph's coverage as the alpha.</summary>
    public byte[] Pixels { get; } = new byte[Size * Size * 4];

    /// <summary>The first row of the picture changed since <see cref="TakeChanges"/>, or <see cref="int.MaxValue"/> for none.</summary>
    public int FirstDirtyRow { get; private set; } = 0;

    /// <summary>One past the last row that changed.</summary>
    public int LastDirtyRow { get; private set; } = Size;

    /// <summary>Counts the times the atlas has been emptied, which make every earlier glyph position wrong.</summary>
    public int Generation { get; private set; }

    /// <summary>A point in the middle of a white square, for drawing plain colors with the same picture.</summary>
    public Vector2 White { get; } = new(1f / Size, 1f / Size);

    /// <summary>Starts a fresh picture with only the white square.</summary>
    public FontAtlas() => Clear();

    /// <summary>How full the picture is, from 0 to 1.</summary>
    public float Used => (_y + _rowHeight) / (float)Size;

    /// <summary>Forgets every glyph.</summary>
    public void Clear()
    {
        Array.Clear(Pixels);
        _glyphs.Clear();
        (_x, _y, _rowHeight) = (2, 2, 0);
        for (var y = 0; y < 2; y++)
            for (var x = 0; x < 2; x++)
                Array.Fill(Pixels, (byte)255, (y * Size + x) * 4, 4);
        FirstDirtyRow = 0;
        LastDirtyRow = Size;
        Generation++;
    }

    /// <summary>The rows that changed since the last call, for copying to the card.</summary>
    public (int First, int Last) TakeChanges()
    {
        var changes = (FirstDirtyRow, LastDirtyRow);
        (FirstDirtyRow, LastDirtyRow) = (int.MaxValue, 0);
        return changes;
    }

    /// <summary>A glyph drawn at the given pixel height, drawn now if it has not been drawn at that height before.</summary>
    /// <returns>Its place in the picture, or null for a glyph with nothing to draw, such as a space.</returns>
    public AtlasGlyph? Glyph(GuiFont font, float pixelSize, char character)
    {
        var key = (font, (int)MathF.Round(pixelSize * 8), character);
        if (_glyphs.TryGetValue(key, out var known)) return known;
        var bitmap = font.Font.Draw(font.GlyphOf(character), font.PixelsPerUnit(key.Item2 / 8f));
        if (bitmap is not { } image)
        {
            _glyphs[key] = null;
            return null;
        }

        if (_x + image.Width + 1 > Size)
        {
            _y += _rowHeight + 1;
            (_x, _rowHeight) = (2, 0);
        }

        if (_y + image.Height + 1 > Size)
        {
            // Full: start again. What was drawn earlier this frame still points at the old picture, for one frame.
            Clear();
        }

        for (var row = 0; row < image.Height; row++)
            for (var column = 0; column < image.Width; column++)
            {
                var at = ((_y + row) * Size + _x + column) * 4;
                Pixels[at] = Pixels[at + 1] = Pixels[at + 2] = 255;
                Pixels[at + 3] = image.Coverage[row * image.Width + column];
            }

        FirstDirtyRow = Math.Min(FirstDirtyRow, _y);
        LastDirtyRow = Math.Max(LastDirtyRow, _y + image.Height);
        var glyph = new AtlasGlyph(
            _x / (float)Size, _y / (float)Size, (_x + image.Width) / (float)Size, (_y + image.Height) / (float)Size,
            image.Left, image.Top, image.Width, image.Height);
        _x += image.Width + 1;
        _rowHeight = Math.Max(_rowHeight, image.Height);
        _glyphs[key] = glyph;
        return glyph;
    }
}
