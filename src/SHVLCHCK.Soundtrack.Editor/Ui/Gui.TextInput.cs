// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

internal static partial class Gui
{
    // What is remembered about a text box between frames.
    private sealed class TextState
    {
        public uint Id;
        public Vector4 Rect;
        public int Caret, Anchor;
        public float ScrollX, ScrollY;
        public string Initial = "";
        public string Scalar = "";
        public bool Dragging;
        public double BlinkStart;
        public int LastEdit;
        public readonly List<(string Text, int Caret)> Undo = [];
        public readonly List<(string Text, int Caret)> Redo = [];
    }

    private static TextState? _text;
    private static readonly Dictionary<uint, TextState> _texts = [];
    private static bool _focusNext;

    /// <summary>The next text box starts being typed in, as if it had been clicked.</summary>
    public static void SetKeyboardFocusHere() => _focusNext = true;

    private static TextState StateFor(uint id)
    {
        if (!_texts.TryGetValue(id, out var state)) _texts[id] = state = new TextState { Id = id };
        return state;
    }

    /// <summary>A box to type one line of text in.</summary>
    /// <param name="label">The label, whose part after "##" only tells boxes apart.</param>
    /// <param name="value">The text, which is changed as it is typed.</param>
    /// <param name="maxLength">The most characters it can hold.</param>
    /// <param name="flags">What the box accepts.</param>
    /// <returns>Whether the text changed.</returns>
    public static bool InputText(string label, ref string value, int maxLength, GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        TextCore(label, ref value, maxLength, Vector2.Zero, flags, multiline: false);

    /// <summary>A box to type several lines of text in.</summary>
    public static bool InputTextMultiline(string label, ref string value, int maxLength, Vector2 size, GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        TextCore(label, ref value, maxLength, size, flags, multiline: true);

    /// <summary>A box to type a whole number in. The number changes as the text does, if the text is a number.</summary>
    public static bool InputScalar(string label, ref long value, GuiInputTextFlags flags = GuiInputTextFlags.None)
    {
        var id = GetID(label);
        var state = StateFor(id);
        if (_activeId != id) state.Scalar = value.ToString();
        var text = state.Scalar;
        var changed = TextCore(label, ref text, 24, Vector2.Zero, flags, multiline: false);
        state.Scalar = text;
        if (!changed || !long.TryParse(text, out var parsed)) return false;
        value = parsed;
        return true;
    }

    private static float TextWidth(string text, int from, int length) =>
        TextLayout.Width(GetFont(), _fontSize, text.AsSpan(from, length));

    private static int LineStart(string text, int index) => index == 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;

    private static int LineEnd(string text, int index)
    {
        var at = text.IndexOf('\n', index);
        return at < 0 ? text.Length : at;
    }

    // The place in the text nearest to a point, where the text starts at an origin.
    private static int HitTest(string text, Vector2 origin, Vector2 point, bool multiline)
    {
        var start = 0;
        if (multiline)
        {
            var line = Math.Max(0, (int)MathF.Floor((point.Y - origin.Y) / _fontSize));
            for (var i = 0; i < line; i++)
            {
                var next = text.IndexOf('\n', start);
                if (next < 0) break;
                start = next + 1;
            }
        }

        var end = LineEnd(text, start);
        var x = origin.X;
        for (var i = start; i < end; i++)
        {
            var advance = GetFont().Advance(text[i], _fontSize);
            if (point.X < x + advance / 2) return i;
            x += advance;
        }

        return end;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    // One step of the caret is one visible character, which can be several UTF-16 units (an emoji, a letter with an accent).
    internal static int CharRight(string text, int at)
    {
        if (at >= text.Length) return text.Length;
        return Math.Min(text.Length, at + Math.Max(1, System.Globalization.StringInfo.GetNextTextElementLength(text.AsSpan(at))));
    }

    internal static int CharLeft(string text, int at)
    {
        if (at <= 0) return 0;
        var start = 0;
        while (start < text.Length)
        {
            var next = CharRight(text, start);
            if (next >= at) return start;
            start = next;
        }
        return Math.Max(0, at - 1);
    }

    private static int WordLeft(string text, int at)
    {
        while (at > 0 && !IsWordChar(text[at - 1])) at--;
        while (at > 0 && IsWordChar(text[at - 1])) at--;
        return at;
    }

    private static int WordRight(string text, int at)
    {
        while (at < text.Length && !IsWordChar(text[at])) at++;
        while (at < text.Length && IsWordChar(text[at])) at++;
        return at;
    }

    private static bool Accepts(char c, GuiInputTextFlags flags, bool multiline)
    {
        if (c == '\n') return multiline;
        if (c < 32 || c == 127) return false;
        if ((flags & GuiInputTextFlags.CharsDecimal) != 0) return c is >= '0' and <= '9' or '.' or '+' or '-' or '*' or '/';
        return true;
    }

    private static bool TextCore(string label, ref string value, int maxLength, Vector2 size, GuiInputTextFlags flags, bool multiline)
    {
        var window = Current;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var pos = window.CursorPos;
        var frameSize = multiline
            ? CalcItemSize(window, size, CalcItemWidth(window), GetFrameHeight())
            : new Vector2(CalcItemWidth(window), GetFrameHeight());
        var frame = Rect(pos, pos + frameSize);
        var total = frame with { Z = frame.Z + (labelSize.X > 0 ? _style.ItemInnerSpacing.X + labelSize.X : 0) };
        ItemSize(window, new Vector2(total.Z - total.X, total.W - total.Y), _style.FramePadding.Y);
        var visible = ItemAdd(window, total, id);
        var state = StateFor(id);
        var changed = false;
        value ??= "";

        var hovered = visible && ItemHoverable(window, frame, id);
        var padX = _style.FramePadding.X;
        var padY = _style.FramePadding.Y;
        var origin = new Vector2(frame.X + padX - state.ScrollX, frame.Y + padY - state.ScrollY);

        if (visible)
        {
            var click = hovered && _mouseClicked && _activeId == 0;
            var focus = _focusNext;
            var nav = NavActivated(id, enterOnly: true);
            if (_activeId != id && (click || focus || nav))
            {
                _focusNext = false;
                SetActiveId(id, window);
                _text = state;
                state.Initial = value;
                state.Undo.Clear();
                state.Redo.Clear();
                state.LastEdit = 0;
                state.BlinkStart = _time;
                state.Caret = state.Anchor = value.Length;
                state.Dragging = false;
                if (click)
                {
                    NavSet(id);
                    if ((flags & GuiInputTextFlags.AutoSelectAll) == 0)
                    {
                        state.Caret = state.Anchor = HitTest(value, origin, _io.MousePos, multiline);
                        state.Dragging = true;
                    }
                }

                if ((flags & GuiInputTextFlags.AutoSelectAll) != 0 || nav) (state.Anchor, state.Caret) = (0, value.Length);
            }
        }

        var active = _activeId == id && _text == state;
        if (active)
        {
            _activeIdAlive = true;
            state.Rect = frame;
            changed = EditText(state, ref value, maxLength, flags, multiline, frame, origin, hovered);
        }
        else
        {
            state.ScrollX = state.ScrollY = 0;
        }

        // The wheel moves several lines.
        if (multiline && hovered && _wheel != 0)
        {
            state.ScrollY = Math.Max(0, state.ScrollY - _wheel * _fontSize * 2);
            _wheel = 0;
        }

        if (!visible) return changed;

        var draw = window.Draw;
        active = _activeId == id && _text == state;
        RenderNavCursor(draw, total, id, _style.FrameRounding);
        RenderFrame(draw, new Vector2(frame.X, frame.Y), new Vector2(frame.Z, frame.W),
            GetColorU32(active ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), true, _style.FrameRounding);

        draw.PushClipRect(new Vector2(frame.X, frame.Y), new Vector2(frame.Z, frame.W), intersect: true);
        origin = new Vector2(frame.X + padX - state.ScrollX, frame.Y + padY - state.ScrollY);
        var from = Math.Min(state.Caret, state.Anchor);
        var to = Math.Max(state.Caret, state.Anchor);
        var textColour = GetColorU32(GuiCol.Text);
        var lineStart = 0;
        for (var line = 0; lineStart <= value.Length; line++)
        {
            var end = LineEnd(value, lineStart);
            var y = origin.Y + line * _fontSize;
            if (y + _fontSize >= frame.Y && y <= frame.W)
            {
                if (active && to > from && to > lineStart && from <= end)
                {
                    var a = Math.Max(from, lineStart);
                    var b = Math.Min(to, end);
                    var left = origin.X + TextWidth(value, lineStart, a - lineStart);
                    var right = origin.X + TextWidth(value, lineStart, b - lineStart) + (to > end ? _fontSize * 0.5f : 0);
                    draw.AddRectFilled(new Vector2(left, y), new Vector2(right, y + _fontSize), GetColorU32(GuiCol.TextSelectedBg));
                }

                if (end > lineStart) draw.AddText(GetFont(), _fontSize, new Vector2(origin.X, y), textColour, value.AsSpan(lineStart, end - lineStart));
                if (active && state.Caret >= lineStart && state.Caret <= end && (_time - state.BlinkStart) % 1.2 <= 0.8)
                {
                    var x = MathF.Round(origin.X + TextWidth(value, lineStart, state.Caret - lineStart));
                    draw.AddLine(new Vector2(x, y), new Vector2(x, y + _fontSize), textColour);
                }
            }

            if (end >= value.Length) break;
            lineStart = end + 1;
        }

        draw.PopClipRect();
        if (labelSize.X > 0) RenderText(draw, new Vector2(frame.Z + _style.ItemInnerSpacing.X, frame.Y + padY), label);
        return changed;
    }

    // Typing, moving and selecting in the text box being used. Returns whether the text changed.
    private static bool EditText(TextState state, ref string valueRef, int maxLength, GuiInputTextFlags flags, bool multiline, Vector4 frame, Vector2 origin, bool hovered)
    {
        var value = valueRef;
        var changed = false;
        var ctrl = _io.KeyCtrl;
        var shift = _io.KeyShift;
        state.Caret = Math.Clamp(state.Caret, 0, value.Length);
        state.Anchor = Math.Clamp(state.Anchor, 0, value.Length);
        var moved = false;

        // The mouse: a click puts the caret there, dragging selects, and a double click selects a word.
        if (hovered && _mouseClicked && !state.Dragging && !_activeIdJustActivated)
        {
            var at = HitTest(value, origin, _io.MousePos, multiline);
            state.Caret = at;
            if (!shift) state.Anchor = at;
            state.Dragging = true;
            moved = true;
            if (_mouseDoubleClicked)
            {
                state.Anchor = WordLeft(value, Math.Min(value.Length, at + 1));
                state.Caret = WordRight(value, state.Anchor);
            }
        }
        else if (state.Dragging)
        {
            if (_mouseDown)
            {
                var at = HitTest(value, origin, _io.MousePos, multiline);
                if (at != state.Caret)
                {
                    state.Caret = at;
                    moved = true;
                }
            }
            else
            {
                state.Dragging = false;
            }
        }

        string Selected() => value.Substring(Math.Min(state.Caret, state.Anchor), Math.Abs(state.Caret - state.Anchor));

        void Remember(int kind)
        {
            if (kind != 0 && kind == state.LastEdit) return;
            state.Undo.Add((value, state.Caret));
            if (state.Undo.Count > 100) state.Undo.RemoveAt(0);
            state.Redo.Clear();
            state.LastEdit = kind;
        }

        void Replace(int from, int to, string text, int kind)
        {
            Remember(kind);
            if (value.Length - (to - from) + text.Length > maxLength) text = text[..Math.Max(0, maxLength - (value.Length - (to - from)))];
            value = string.Concat(value.AsSpan(0, from), text, value.AsSpan(to));
            state.Caret = state.Anchor = from + text.Length;
            changed = true;
            moved = true;
            MarkItemEdited(state.Id);
        }

        void DeleteSelection(int kind) => Replace(Math.Min(state.Caret, state.Anchor), Math.Max(state.Caret, state.Anchor), "", kind);

        void Move(int to)
        {
            state.Caret = Math.Clamp(to, 0, value.Length);
            if (!shift) state.Anchor = state.Caret;
            state.LastEdit = 0;
            moved = true;
        }

        var hasSelection = state.Caret != state.Anchor;
        var lo = Math.Min(state.Caret, state.Anchor);
        var hi = Math.Max(state.Caret, state.Anchor);

        // Typed characters.
        if (!ctrl)
        {
            var typed = new System.Text.StringBuilder();
            while (_io.TryTakeCharacter(out var c))
                if (Accepts(c, flags, multiline)) typed.Append(c);
            if (typed.Length > 0) Replace(lo, hi, typed.ToString(), 1);
        }

        hasSelection = state.Caret != state.Anchor;
        lo = Math.Min(state.Caret, state.Anchor);
        hi = Math.Max(state.Caret, state.Anchor);

        if (IsKeyPressed(GuiKey.LeftArrow))
        {
            if (hasSelection && !shift) { state.Caret = state.Anchor = lo; state.LastEdit = 0; moved = true; }
            else Move(ctrl ? WordLeft(value, state.Caret) : CharLeft(value, state.Caret));
        }
        else if (IsKeyPressed(GuiKey.RightArrow))
        {
            if (hasSelection && !shift) { state.Caret = state.Anchor = hi; state.LastEdit = 0; moved = true; }
            else Move(ctrl ? WordRight(value, state.Caret) : CharRight(value, state.Caret));
        }
        else if (multiline && IsKeyPressed(GuiKey.UpArrow))
        {
            var start = LineStart(value, state.Caret);
            if (start > 0)
            {
                var column = TextWidth(value, start, state.Caret - start);
                var previous = LineStart(value, start - 1);
                Move(HitTest(value, new Vector2(0, 0), new Vector2(column, 0), false, previous));
            }
            else Move(0);
        }
        else if (multiline && IsKeyPressed(GuiKey.DownArrow))
        {
            var end = LineEnd(value, state.Caret);
            if (end < value.Length)
            {
                var start = LineStart(value, state.Caret);
                var column = TextWidth(value, start, state.Caret - start);
                Move(HitTest(value, new Vector2(0, 0), new Vector2(column, 0), false, end + 1));
            }
            else Move(value.Length);
        }
        else if (IsKeyPressed(GuiKey.Home)) Move(ctrl || !multiline ? 0 : LineStart(value, state.Caret));
        else if (IsKeyPressed(GuiKey.End)) Move(ctrl || !multiline ? value.Length : LineEnd(value, state.Caret));

        if (IsKeyPressed(GuiKey.Backspace))
        {
            if (hasSelection) DeleteSelection(0);
            else if (state.Caret > 0) Replace(ctrl ? WordLeft(value, state.Caret) : CharLeft(value, state.Caret), state.Caret, "", 2);
        }
        else if (IsKeyPressed(GuiKey.Delete))
        {
            if (hasSelection) DeleteSelection(0);
            else if (state.Caret < value.Length) Replace(state.Caret, ctrl ? WordRight(value, state.Caret) : CharRight(value, state.Caret), "", 0);
        }

        if (ctrl)
        {
            if (IsKeyPressed(GuiKey.A, false)) { state.Anchor = 0; state.Caret = value.Length; moved = true; }
            else if (IsKeyPressed(GuiKey.C, false) && hasSelection) SetClipboard(Selected());
            else if (IsKeyPressed(GuiKey.X, false) && hasSelection)
            {
                SetClipboard(Selected());
                DeleteSelection(0);
            }
            else if (IsKeyPressed(GuiKey.V, false))
            {
                var text = GetClipboard().Replace("\r\n", "\n").Replace('\r', '\n');
                if (!multiline) text = text.Replace('\n', ' ');
                var kept = new System.Text.StringBuilder();
                foreach (var c in text)
                    if (Accepts(c, flags, multiline)) kept.Append(c);
                if (kept.Length > 0) Replace(Math.Min(state.Caret, state.Anchor), Math.Max(state.Caret, state.Anchor), kept.ToString(), 0);
            }
            else if (IsKeyPressed(GuiKey.Z) && !shift && state.Undo.Count > 0)
            {
                state.Redo.Add((value, state.Caret));
                (value, state.Caret) = state.Undo[^1];
                state.Undo.RemoveAt(state.Undo.Count - 1);
                state.Anchor = state.Caret = Math.Min(state.Caret, value.Length);
                state.LastEdit = 0;
                changed = moved = true;
                MarkItemEdited(state.Id);
            }
            else if ((IsKeyPressed(GuiKey.Y) || IsKeyPressed(GuiKey.Z) && shift) && state.Redo.Count > 0)
            {
                state.Undo.Add((value, state.Caret));
                (value, state.Caret) = state.Redo[^1];
                state.Redo.RemoveAt(state.Redo.Count - 1);
                state.Anchor = state.Caret = Math.Min(state.Caret, value.Length);
                state.LastEdit = 0;
                changed = moved = true;
                MarkItemEdited(state.Id);
            }
        }

        if (IsKeyPressed(GuiKey.Enter, multiline))
        {
            if (multiline) Replace(Math.Min(state.Caret, state.Anchor), Math.Max(state.Caret, state.Anchor), "\n", 0);
            else
            {
                ClearActiveId();
                valueRef = value;
                return changed;
            }
        }

        if (IsKeyPressed(GuiKey.Escape, false))
        {
            if (value != state.Initial)
            {
                value = state.Initial;
                changed = true;
            }

            ClearActiveId();
            valueRef = value;
            return changed;
        }

        if (moved) state.BlinkStart = _time;

        // Keeps the caret in sight.
        var inner = new Vector2(frame.Z - frame.X - _style.FramePadding.X * 2, frame.W - frame.Y - _style.FramePadding.Y * 2);
        var start2 = LineStart(value, state.Caret);
        var caretX = TextWidth(value, start2, state.Caret - start2);
        if (caretX - state.ScrollX > inner.X) state.ScrollX = caretX - inner.X;
        if (caretX < state.ScrollX) state.ScrollX = caretX;
        if (multiline)
        {
            var line = 0;
            for (var i = 0; i < state.Caret; i++)
                if (value[i] == '\n') line++;
            var caretY = line * _fontSize;
            if (caretY + _fontSize - state.ScrollY > inner.Y) state.ScrollY = caretY + _fontSize - inner.Y;
            if (caretY < state.ScrollY) state.ScrollY = caretY;
        }

        state.ScrollX = Math.Max(0, state.ScrollX);
        valueRef = value;
        return changed;
    }

    // The place in the text, on the line that starts at a position, nearest to a distance along it.
    private static int HitTest(string text, Vector2 origin, Vector2 point, bool multiline, int lineStart)
    {
        var end = LineEnd(text, lineStart);
        var x = origin.X;
        for (var i = lineStart; i < end; i++)
        {
            var advance = GetFont().Advance(text[i], _fontSize);
            if (point.X < x + advance / 2) return i;
            x += advance;
        }

        return end;
    }

    private static string GetClipboard() => _io.GetClipboardText?.Invoke() ?? _io.Clipboard;

    private static void SetClipboard(string text)
    {
        _io.Clipboard = text;
        _io.SetClipboardText?.Invoke(text);
    }
}
