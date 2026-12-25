// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

[Collection("Gui")]
public sealed class GuiFontTests
{
    private static TrueTypeFont Regular() => new(GuiHarness.Resource("Roboto-Regular.ttf"));

    [Fact]
    public void TheFontHeaderIsRead()
    {
        var font = Regular();
        Assert.Equal(2048, font.UnitsPerEm);
        Assert.Equal(1900, font.Ascent);
        Assert.Equal(-500, font.Descent);
    }

    [Fact]
    public void CharactersFindTheirGlyphsAndMissingOnesFindTheMissingGlyph()
    {
        var font = Regular();
        Assert.NotEqual(0, font.GlyphOf('A'));
        Assert.NotEqual(font.GlyphOf('A'), font.GlyphOf('B'));
        // A character in the plane beyond the first (formats 4 and 12 of the character table).
        Assert.Equal(0, font.GlyphOf(0x10FFFE));
    }

    [Fact]
    public void AdvancesAreInFontUnitsAndASpaceHasNothingToDraw()
    {
        var font = Regular();
        Assert.InRange(font.Advance(font.GlyphOf('A')), 1000, 1700);
        Assert.InRange(font.Advance(font.GlyphOf(' ')), 300, 700);
        Assert.Null(font.Draw(font.GlyphOf(' '), 0.01f));
    }

    [Fact]
    public void ALetterIsDrawnWithCoverageThatIsFullInsideAndEmptyOutside()
    {
        var font = Regular();
        var bitmap = font.Draw(font.GlyphOf('I'), 40f / 2400);
        Assert.NotNull(bitmap);
        var image = bitmap.Value;
        // The letter I is a plain vertical bar: some pixels are completely covered, and the corners are empty.
        Assert.Equal(255, image.Coverage.Max());
        Assert.True(image.Height > image.Width * 2);
        var covered = image.Coverage.Count(c => c > 0);
        Assert.InRange(covered, image.Width * image.Height / 4, image.Width * image.Height);
    }

    [Fact]
    public void ALetterWithAnAccentIsDrawnFromItsParts()
    {
        // The accented letters are made of a letter and a mark, which is what a composite glyph is.
        var font = Regular();
        var plain = font.Draw(font.GlyphOf('e'), 40f / 2400);
        var accented = font.Draw(font.GlyphOf('\u00E9'), 40f / 2400);
        Assert.NotNull(plain);
        Assert.NotNull(accented);
        Assert.True(accented.Value.Height > plain.Value.Height);
    }

    [Fact]
    public void ABiggerSizeDrawsABiggerGlyph()
    {
        var font = Regular();
        var small = font.Draw(font.GlyphOf('O'), 20f / 2400)!.Value;
        var large = font.Draw(font.GlyphOf('O'), 40f / 2400)!.Value;
        Assert.InRange(large.Width, small.Width * 1.6, small.Width * 2.4);
        Assert.InRange(large.Height, small.Height * 1.6, small.Height * 2.4);
    }

    [Fact]
    public void TheCoverageOfACircleIsRoundedNotJagged()
    {
        // The O has curved sides, so its edge has partly covered pixels, not only full or empty ones.
        var font = Regular();
        var image = font.Draw(font.GlyphOf('O'), 40f / 2400)!.Value;
        Assert.Contains(image.Coverage, c => c is > 20 and < 235);
    }

    [Fact]
    public void ARoundedAdvanceIsAWholeNumberOfPixelsAndFollowsTheScreenDensity()
    {
        _ = new GuiHarness();
        var font = new GuiFont(GuiHarness.Resource("Roboto-Regular.ttf"));
        GuiFont.Density = 1;
        var one = font.Advance('m', 17);
        Assert.Equal(MathF.Round(one), one);
        GuiFont.Density = 2;
        var two = font.Advance('m', 17);
        Assert.Equal(MathF.Round(two * 2), two * 2);
        GuiFont.Density = 1;
    }

    [Fact]
    public void WiderSpacingMakesTextWider()
    {
        _ = new GuiHarness();
        var normal = new GuiFont(GuiHarness.Resource("Roboto-Regular.ttf"));
        var wide = new GuiFont(GuiHarness.Resource("Roboto-Regular.ttf"), 1.2f);
        Assert.True(TextLayout.Width(wide, 17, "Hello there") > TextLayout.Width(normal, 17, "Hello there"));
    }
}

[Collection("Gui")]
public sealed class GuiTextLayoutTests
{
    private static GuiFont Font()
    {
        _ = new GuiHarness();
        return new GuiFont(GuiHarness.Resource("Roboto-Regular.ttf"));
    }

    private static List<string> Lines(GuiFont font, string text, float wrap)
    {
        List<TextLine> lines = [];
        TextLayout.Split(font, 17, text, wrap, lines);
        return [.. lines.Select(l => text.Substring(l.Start, l.Length))];
    }

    [Fact]
    public void TextWithoutALimitIsOneLinePerLineFeed()
    {
        var font = Font();
        Assert.Equal(["one two", "three"], Lines(font, "one two\nthree", 0));
        Assert.Equal(["one", "", "two"], Lines(font, "one\n\ntwo", 0));
    }

    [Fact]
    public void ALineFeedAtTheEndDoesNotMakeAnotherLine()
    {
        Assert.Equal(["one"], Lines(Font(), "one\n", 0));
    }

    [Fact]
    public void LongTextWrapsAtSpaces()
    {
        var font = Font();
        var width = TextLayout.Width(font, 17, "alpha beta");
        var lines = Lines(font, "alpha beta gamma delta", Math.Max(width, TextLayout.Width(font, 17, "gamma delta")) + 1);
        Assert.Equal(["alpha beta", "gamma delta"], lines);
    }

    [Fact]
    public void ASpaceWhereALineWrapsStartsNeitherLine()
    {
        var font = Font();
        var lines = Lines(font, "alpha beta", TextLayout.Width(font, 17, "alpha") + 2);
        Assert.Equal(["alpha", "beta"], lines);
    }

    [Fact]
    public void AHyphenOffersAPlaceToBreak()
    {
        var font = Font();
        var lines = Lines(font, "ready-made", TextLayout.Width(font, 17, "ready-") + 2);
        Assert.Equal(["ready-", "made"], lines);
    }

    [Fact]
    public void AWordTooLongForALineIsBrokenInTheMiddle()
    {
        var font = Font();
        var lines = Lines(font, "supercalifragilistic", TextLayout.Width(font, 17, "supercal") + 1);
        Assert.True(lines.Count >= 2);
        Assert.Equal("supercalifragilistic", string.Concat(lines));
    }

    [Fact]
    public void MeasuringGivesTheWidestLineAndAHeightPerLine()
    {
        var font = Font();
        var size = TextLayout.Measure(font, 17, "short\na longer line");
        Assert.Equal(34, size.Y);
        Assert.Equal(TextLayout.Width(font, 17, "a longer line"), size.X, 0.01);
        Assert.Equal(new Vector2(0, 17), TextLayout.Measure(font, 17, ""));
    }
}

[Collection("Gui")]
public sealed class GuiAtlasTests
{
    [Fact]
    public void AGlyphIsDrawnOnceAndThenFoundAgain()
    {
        _ = new GuiHarness();
        var font = new GuiFont(GuiHarness.Resource("Roboto-Regular.ttf"));
        var atlas = new FontAtlas();
        var first = atlas.Glyph(font, 17, 'A');
        var second = atlas.Glyph(font, 17, 'A');
        Assert.NotNull(first);
        Assert.Equal(first, second);
        Assert.NotEqual(first, atlas.Glyph(font, 17, 'B'));
        Assert.NotEqual(first, atlas.Glyph(font, 34, 'A'));
        Assert.Null(atlas.Glyph(font, 17, ' '));
    }

    [Fact]
    public void TheWhiteSquareIsThereForPlainShapes()
    {
        var atlas = new FontAtlas();
        var x = (int)(atlas.White.X * FontAtlas.Size);
        var y = (int)(atlas.White.Y * FontAtlas.Size);
        Assert.All(new[] { 0, 1, 2, 3 }, i => Assert.Equal(255, atlas.Pixels[(y * FontAtlas.Size + x) * 4 + i]));
    }

    [Fact]
    public void EmptyingThePictureForgetsEveryGlyph()
    {
        _ = new GuiHarness();
        var font = new GuiFont(GuiHarness.Resource("Roboto-Regular.ttf"));
        var atlas = new FontAtlas();
        atlas.Glyph(font, 17, 'A');
        var generation = atlas.Generation;
        atlas.Clear();
        Assert.Equal(generation + 1, atlas.Generation);
        Assert.Equal(0, atlas.Pixels[(500 * FontAtlas.Size + 500) * 4 + 3]);
    }
}

[Collection("Gui")]
public sealed class GuiDrawListTests
{
    private static DrawList New() => new(new FontAtlas(), () => new Vector4(0, 0, 400, 300));

    [Fact]
    public void ASharpRectangleIsTwoTriangles()
    {
        var list = New();
        list.AddRectFilled(new Vector2(10, 10), new Vector2(50, 30), 0xFFFFFFFF);
        Assert.Equal(4, list.VertexCount);
        Assert.Equal(6, list.IndexCount);
        Assert.Equal(new Vector2(10, 10), list.Vertices[0].Position);
        Assert.Equal(new Vector2(50, 30), list.Vertices[2].Position);
    }

    [Fact]
    public void ARectangleThatCannotBeSeenAddsNothing()
    {
        var list = New();
        list.AddRectFilled(new Vector2(10, 10), new Vector2(50, 30), 0x00FFFFFF);
        list.AddRectFilled(new Vector2(10, 10), new Vector2(10, 30), 0xFFFFFFFF);
        Assert.Equal(0, list.VertexCount);
    }

    [Fact]
    public void RoundedCornersAddMoreCornersThanASharpOne()
    {
        var list = New();
        list.AddRectFilled(new Vector2(10, 10), new Vector2(110, 60), 0xFFFFFFFF, 8);
        Assert.True(list.VertexCount > 12);
        foreach (var index in list.Indices.Take(list.IndexCount)) Assert.InRange(index, 0, list.VertexCount - 1);
    }

    [Fact]
    public void EveryTriangleStaysInsideItsRectangleOrItsEdge()
    {
        var list = New();
        list.AddRectFilled(new Vector2(10, 10), new Vector2(110, 60), 0xFFFFFFFF, 8);
        // The soft edge reaches at most a pixel outside.
        foreach (var vertex in list.Vertices.Take(list.VertexCount))
        {
            Assert.InRange(vertex.Position.X, 8.9f, 111.1f);
            Assert.InRange(vertex.Position.Y, 8.9f, 61.1f);
        }
    }

    [Fact]
    public void AChangeOfClipRectangleStartsANewCommand()
    {
        var list = New();
        list.AddRectFilled(new Vector2(0, 0), new Vector2(10, 10), 0xFFFFFFFF);
        list.PushClipRect(new Vector2(5, 5), new Vector2(50, 50));
        list.AddRectFilled(new Vector2(0, 0), new Vector2(10, 10), 0xFFFFFFFF);
        list.PopClipRect();
        list.AddRectFilled(new Vector2(0, 0), new Vector2(10, 10), 0xFFFFFFFF);
        Assert.Equal(3, list.Commands.Count);
        Assert.Equal(new Vector4(5, 5, 50, 50), list.Commands[1].Clip);
        Assert.Equal(18, list.Commands.Sum(c => c.IndexCount));
    }

    [Fact]
    public void AClipRectangleInsideAnotherIsCutDownToTheOverlap()
    {
        var list = New();
        list.PushClipRect(new Vector2(10, 10), new Vector2(100, 100));
        list.PushClipRect(new Vector2(50, 0), new Vector2(200, 60), intersect: true);
        Assert.Equal(new Vector4(50, 10, 100, 60), list.ClipRect);
        Assert.Equal(new Vector4(0, 0, 0, 0), DrawList.Intersect(new Vector4(0, 0, 10, 10), new Vector4(0, 0, 0, 0)));
    }

    [Fact]
    public void ALineOnePixelThickCoversWholePixels()
    {
        var list = New();
        list.AddLine(new Vector2(10, 20), new Vector2(60, 20), 0xFFFFFFFF);
        var top = list.Vertices.Take(list.VertexCount).Min(v => v.Position.Y);
        var bottom = list.Vertices.Take(list.VertexCount).Max(v => v.Position.Y);
        // The line is centred on 20.5, so it fills row 20.
        Assert.InRange((top + bottom) / 2, 20.4f, 20.6f);
    }

    [Fact]
    public void TextAddsAQuadForEachLetterButNotForSpaces()
    {
        var harness = new GuiHarness();
        _ = harness;
        var font = Gui.GetFont();
        var list = New();
        list.AddText(font, 17, new Vector2(10, 10), 0xFFFFFFFF, "a b");
        Assert.Equal(8, list.VertexCount);
    }

    [Fact]
    public void ResettingEmptiesTheList()
    {
        var list = New();
        list.AddRectFilled(new Vector2(0, 0), new Vector2(10, 10), 0xFFFFFFFF);
        list.Reset();
        Assert.Equal((0, 0, 0), (list.VertexCount, list.IndexCount, list.Commands.Count));
    }
}
