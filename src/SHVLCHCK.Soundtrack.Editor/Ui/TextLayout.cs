// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>One line of text after it has been split at line feeds and wrapped.</summary>
/// <param name="Start">The index of its first character.</param>
/// <param name="Length">How many characters it has, not counting the space or line feed it broke at.</param>
/// <param name="Width">How wide it is.</param>
internal readonly record struct TextLine(int Start, int Length, float Width);

/// <summary>Splits text into lines and measures it.</summary>
internal static class TextLayout
{
    /// <summary>
    /// Splits text into lines at its line feeds, and wraps lines that are wider than a limit at the last space or hyphen
    /// that fits, or in the middle of a word that has neither.
    /// </summary>
    /// <param name="font">The font.</param>
    /// <param name="size">The height of a line.</param>
    /// <param name="text">The text.</param>
    /// <param name="wrapWidth">The widest a line may be, or 0 for no limit.</param>
    /// <param name="lines">Receives the lines (it is emptied first).</param>
    public static void Split(GuiFont font, float size, ReadOnlySpan<char> text, float wrapWidth, List<TextLine> lines)
    {
        lines.Clear();
        var start = 0;
        while (true)
        {
            var feed = text[start..].IndexOf('\n');
            var end = feed < 0 ? text.Length : start + feed;
            var at = start;
            while (true)
            {
                if (wrapWidth <= 0)
                {
                    lines.Add(new TextLine(at, end - at, Width(font, size, text[at..end])));
                    break;
                }

                float width = 0, widthAtBreak = 0;
                var breakAt = -1;
                var breakEnd = -1;
                var i = at;
                var wrapped = false;
                for (; i < end; i++)
                {
                    var c = text[i];
                    var advance = font.Advance(c, size);
                    if (c == ' ')
                    {
                        (breakAt, breakEnd, widthAtBreak) = (i + 1, i, width);
                        width += advance;
                        continue;
                    }

                    if (width + advance > wrapWidth && i > at)
                    {
                        wrapped = true;
                        break;
                    }

                    width += advance;
                    if (c == '-') (breakAt, breakEnd, widthAtBreak) = (i + 1, i + 1, width);
                }

                if (!wrapped)
                {
                    lines.Add(new TextLine(at, end - at, Width(font, size, text[at..end])));
                    break;
                }

                if (breakAt > at)
                {
                    lines.Add(new TextLine(at, breakEnd - at, widthAtBreak));
                    at = breakAt;
                }
                else
                {
                    lines.Add(new TextLine(at, i - at, width));
                    at = i;
                }

                // The spaces that a line was wrapped at do not start the next line.
                while (at < end && text[at] == ' ') at++;
                if (at >= end) break;
            }

            if (feed < 0) break;
            start = end + 1;
            // A line feed at the very end does not make another line.
            if (start >= text.Length) break;
        }
    }

    /// <summary>How wide text is, on one line.</summary>
    public static float Width(GuiFont font, float size, ReadOnlySpan<char> text)
    {
        var width = 0f;
        foreach (var c in text) width += font.Advance(c, size);
        return width;
    }

    /// <summary>How big a block of text is, after wrapping.</summary>
    public static Vector2 Measure(GuiFont font, float size, ReadOnlySpan<char> text, float wrapWidth = 0)
    {
        if (text.IsEmpty) return new Vector2(0, size);
        var lines = new List<TextLine>();
        Split(font, size, text, wrapWidth, lines);
        return new Vector2(lines.Count == 0 ? 0 : lines.Max(line => line.Width), Math.Max(1, lines.Count) * size);
    }
}
