// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Globalization;
using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

internal static partial class Gui
{
    // ---- Drawing helpers ----

    private static void RenderText(DrawList draw, Vector2 pos, string label) =>
        draw.AddText(GetFont(), _fontSize, pos, GetColorU32(GuiCol.Text), ShownPart(label));

    // Writes text inside a rectangle, moved towards the middle by the alignment, and cut off at the rectangle's edges.
    private static void RenderTextClipped(DrawList draw, Vector2 min, Vector2 max, string label, Vector2 align)
    {
        var text = ShownPart(label);
        if (text.IsEmpty) return;
        var size = TextLayout.Measure(GetFont(), _fontSize, text);
        size.X = MathF.Truncate(size.X + 0.99999f);
        var pos = min;
        if (align.X > 0) pos.X = Math.Max(pos.X, pos.X + (max.X - pos.X - size.X) * align.X);
        if (align.Y > 0) pos.Y = Math.Max(pos.Y, pos.Y + (max.Y - pos.Y - size.Y) * align.Y);
        var clip = pos.X + size.X >= max.X || pos.Y + size.Y >= max.Y || pos.X < min.X || pos.Y < min.Y;
        if (clip) draw.PushClipRect(min, max, intersect: true);
        draw.AddText(GetFont(), _fontSize, pos, GetColorU32(GuiCol.Text), text);
        if (clip) draw.PopClipRect();
    }

    private static void RenderFrame(DrawList draw, Vector2 min, Vector2 max, uint fill, bool border, float rounding)
    {
        draw.AddRectFilled(min, max, fill, rounding);
        if (border && _style.FrameBorderSize > 0)
            draw.AddRect(min, max, GetColorU32(GuiCol.Border), rounding, _style.FrameBorderSize);
    }

    private static void RenderCheckMark(DrawList draw, Vector2 pos, uint colour, float size)
    {
        var thickness = Math.Max(size / 5, 1);
        size -= thickness * 0.5f;
        pos += new Vector2(thickness * 0.25f);
        var third = size / 3;
        var bx = pos.X + third;
        var by = pos.Y + size - third * 0.5f;
        draw.PathLineTo(new Vector2(bx - third, by - third));
        draw.PathLineTo(new Vector2(bx, by));
        draw.PathLineTo(new Vector2(bx + third * 2, by - third * 2));
        draw.PathStroke(colour, closed: false, thickness);
    }

    private static Vector2 CalcItemSize(GuiWindow window, Vector2 size, float defaultWidth, float defaultHeight)
    {
        if (size.X == 0) size.X = defaultWidth;
        else if (size.X < 0) size.X = Math.Max(4, window.WorkMaxX - window.CursorPos.X + size.X);
        if (size.Y == 0) size.Y = defaultHeight;
        else if (size.Y < 0) size.Y = Math.Max(4, window.Inner.W - window.CursorPos.Y + size.Y);
        return size;
    }

    // ---- Text ----

    private static void TextCore(string text, uint colour)
    {
        var window = Current;
        var pos = new Vector2(window.CursorPos.X, window.CursorPos.Y + window.CurrLineTextBaseOffset);
        var wrap = WrapWidthFor(window, pos);
        var size = CalcTextSize(text, false, wrap);
        var bb = Rect(pos, pos + size);
        ItemSize(window, size, 0);
        if (!ItemAdd(window, bb, 0)) return;
        window.Draw.AddText(GetFont(), _fontSize, pos, colour, text, wrap);
    }

    /// <summary>Writes text.</summary>
    public static void Text(string text) => TextCore(text, GetColorU32(GuiCol.Text));

    /// <summary>Writes text.</summary>
    public static void TextUnformatted(string text) => TextCore(text, GetColorU32(GuiCol.Text));

    /// <summary>Writes text in a color.</summary>
    public static void TextColored(Vector4 colour, string text) => TextCore(text, GetColorU32(colour));

    /// <summary>Writes text in the color of unavailable things.</summary>
    public static void TextDisabled(string text) => TextCore(text, GetColorU32(GuiCol.TextDisabled));

    /// <summary>Writes text that wraps at the right edge, unless another wrap has been set.</summary>
    public static void TextWrapped(string text)
    {
        var window = Current;
        var push = window.WrapPositions.Count == 0 || window.WrapPositions[^1] < 0;
        if (push) PushTextWrapPos(0);
        Text(text);
        if (push) PopTextWrapPos();
    }

    /// <summary>A small filled circle, as for a list.</summary>
    public static void Bullet()
    {
        var window = Current;
        var lineHeight = Math.Max(Math.Min(window.CurrLineSize.Y, _fontSize + _style.FramePadding.Y * 2), _fontSize);
        var pos = window.CursorPos;
        var bb = Rect(pos, pos + new Vector2(_fontSize, lineHeight));
        ItemSize(window, new Vector2(_fontSize, lineHeight));
        if (!ItemAdd(window, bb, 0)) return;
        window.Draw.AddCircleFilled(pos + new Vector2(_fontSize * 0.5f, lineHeight * 0.5f), _fontSize * 0.2f, GetColorU32(GuiCol.Text), 8);
    }

    /// <summary>A line across the window.</summary>
    public static void Separator()
    {
        var window = Current;
        var x1 = window.CursorPos.X;
        var x2 = window.WorkMaxX;
        ItemSize(window, Vector2.Zero);
        var bb = new Vector4(x1, window.CursorPos.Y - _style.ItemSpacing.Y, x2, window.CursorPos.Y - _style.ItemSpacing.Y + 1);
        if (!ItemAdd(window, bb, 0)) return;
        window.Draw.AddLine(new Vector2(bb.X, bb.Y), new Vector2(bb.Z, bb.Y), GetColorU32(GuiCol.Separator));
    }

    /// <summary>A line across the window with a heading in it.</summary>
    public static void SeparatorText(string label)
    {
        var window = Current;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var pos = window.CursorPos;
        var padding = new Vector2(20, 3);
        const float Thickness = 3;
        var minSize = new Vector2(labelSize.X + padding.X * 2, Math.Max(labelSize.Y + padding.Y * 2, Thickness));
        var bb = Rect(pos, new Vector2(window.WorkMaxX, pos.Y + minSize.Y));
        var baseline = MathF.Truncate((bb.W - bb.Y - labelSize.Y) * 0.5f + 0.99999f);
        ItemSize(window, minSize, baseline);
        if (!ItemAdd(window, bb, id)) return;

        var x1 = pos.X;
        var x2 = bb.Z;
        var y = MathF.Truncate((bb.Y + bb.W) * 0.5f + 0.99999f);
        var labelAvail = Math.Max(0, x2 - x1 - padding.X * 2);
        var labelPos = new Vector2(pos.X + padding.X, pos.Y + baseline);
        window.CursorPosPrevLine.X = labelPos.X + labelSize.X;
        var colour = GetColorU32(GuiCol.Separator);
        if (labelSize.X <= 0) return;
        var end1 = labelPos.X - _style.ItemSpacing.X;
        var start2 = labelPos.X + labelSize.X + _style.ItemSpacing.X;
        if (end1 > x1) window.Draw.AddLine(new Vector2(x1, y), new Vector2(end1, y), colour, Thickness);
        if (x2 > start2) window.Draw.AddLine(new Vector2(start2, y), new Vector2(x2, y), colour, Thickness);
        _ = labelAvail;
        RenderText(window.Draw, labelPos, label);
    }

    // ---- Buttons ----

    /// <summary>A button.</summary>
    /// <param name="label">The text on it. Text after "##" only tells buttons apart.</param>
    /// <param name="size">The size, or 0 for as much as the text needs. Below zero is that much short of the right edge.</param>
    /// <returns>Whether it was pressed.</returns>
    public static bool Button(string label, Vector2 size = default)
    {
        var window = Current;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var pos = window.CursorPos;
        size = CalcItemSize(window, size, labelSize.X + _style.FramePadding.X * 2, labelSize.Y + _style.FramePadding.Y * 2);
        var bb = Rect(pos, pos + size);
        ItemSize(window, size, _style.FramePadding.Y);
        if (!ItemAdd(window, bb, id)) return false;

        var pressed = ButtonBehavior(window, bb, id, out var hovered, out var held);
        var colour = GetColorU32(held && hovered ? GuiCol.ButtonActive : hovered ? GuiCol.ButtonHovered : GuiCol.Button);
        RenderNavCursor(window.Draw, bb, id, _style.FrameRounding);
        RenderFrame(window.Draw, pos, pos + size, colour, border: true, _style.FrameRounding);
        RenderTextClipped(window.Draw, pos + _style.FramePadding, pos + size - _style.FramePadding, label, new Vector2(0.5f));
        return pressed;
    }

    /// <summary>A button with nothing drawn on it.</summary>
    public static bool InvisibleButton(string id, Vector2 size)
    {
        var window = Current;
        var itemId = GetID(id);
        size = CalcItemSize(window, size, 0, 0);
        var bb = Rect(window.CursorPos, window.CursorPos + size);
        ItemSize(window, size);
        if (!ItemAdd(window, bb, itemId)) return false;
        return ButtonBehavior(window, bb, itemId, out _, out _);
    }

    /// <summary>A box that can be ticked.</summary>
    /// <returns>Whether it was clicked, in which case <paramref name="value"/> has changed.</returns>
    public static bool Checkbox(string label, ref bool value)
    {
        var window = Current;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var square = GetFrameHeight();
        var pos = window.CursorPos;
        var total = Rect(pos, pos + new Vector2(square + (labelSize.X > 0 ? _style.ItemInnerSpacing.X + labelSize.X : 0), labelSize.Y + _style.FramePadding.Y * 2));
        ItemSize(window, new Vector2(total.Z - total.X, total.W - total.Y), _style.FramePadding.Y);
        if (!ItemAdd(window, total, id)) return false;

        var pressed = ButtonBehavior(window, total, id, out var hovered, out var held);
        if (pressed)
        {
            value = !value;
            _last.Id = id;
        }

        var draw = window.Draw;
        RenderNavCursor(draw, total, id, _style.FrameRounding);
        RenderFrame(draw, pos, pos + new Vector2(square),
            GetColorU32(held && hovered ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), true, _style.FrameRounding);
        if (value)
        {
            var pad = Math.Max(1, MathF.Truncate(square / 6));
            RenderCheckMark(draw, pos + new Vector2(pad), GetColorU32(GuiCol.CheckMark), square - pad * 2);
        }

        if (labelSize.X > 0) RenderText(draw, new Vector2(pos.X + square + _style.ItemInnerSpacing.X, pos.Y + _style.FramePadding.Y), label);
        return pressed;
    }

    /// <summary>A round button that is on or off, for choosing one of several.</summary>
    /// <returns>Whether it was clicked.</returns>
    public static bool RadioButton(string label, bool active)
    {
        var window = Current;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var square = GetFrameHeight();
        var pos = window.CursorPos;
        var total = Rect(pos, pos + new Vector2(square + (labelSize.X > 0 ? _style.ItemInnerSpacing.X + labelSize.X : 0), labelSize.Y + _style.FramePadding.Y * 2));
        ItemSize(window, new Vector2(total.Z - total.X, total.W - total.Y), _style.FramePadding.Y);
        if (!ItemAdd(window, total, id)) return false;

        var pressed = ButtonBehavior(window, total, id, out var hovered, out var held);
        var draw = window.Draw;
        var centre = new Vector2(MathF.Round(pos.X + square / 2), MathF.Round(pos.Y + square / 2));
        var radius = (square - 1) * 0.5f;
        RenderNavCursor(draw, total, id, radius);
        draw.AddCircleFilled(centre, radius, GetColorU32(held && hovered ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), 16);
        if (active)
        {
            var pad = Math.Max(1, MathF.Truncate(square / 6));
            draw.AddCircleFilled(centre, radius - pad, GetColorU32(GuiCol.CheckMark), 16);
        }

        if (_style.FrameBorderSize > 0) draw.AddCircle(centre, radius, GetColorU32(GuiCol.Border), 16, _style.FrameBorderSize);
        if (labelSize.X > 0) RenderText(draw, new Vector2(pos.X + square + _style.ItemInnerSpacing.X, pos.Y + _style.FramePadding.Y), label);
        return pressed;
    }

    /// <summary>A text line that can be chosen, as in a list. It is as wide as the room there is.</summary>
    /// <returns>Whether it was clicked. In a popup, clicking also closes the popup.</returns>
    public static bool Selectable(string label, bool selected = false)
    {
        var window = Current;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var pos = new Vector2(window.CursorPos.X, window.CursorPos.Y + window.CurrLineTextBaseOffset);
        var width = Math.Max(labelSize.X, window.WorkMaxX - pos.X);
        var size = new Vector2(width, labelSize.Y);
        var min = pos;
        var max = pos + size;
        ItemSize(window, size, 0);

        // The area that shows and takes the pointer reaches halfway into the gaps between items.
        var spacingX = _style.ItemSpacing.X;
        var spacingY = _style.ItemSpacing.Y;
        var left = MathF.Truncate(spacingX * 0.5f);
        var up = MathF.Truncate(spacingY * 0.5f);
        var bb = new Vector4(min.X - left, min.Y - up, max.X + (spacingX - left), max.Y + (spacingY - up));
        if (!ItemAdd(window, bb, id)) return false;

        var pressed = ButtonBehavior(window, bb, id, out var hovered, out var held);
        if (selected || hovered || held)
        {
            var colour = GetColorU32(held && hovered ? GuiCol.HeaderActive : hovered ? GuiCol.HeaderHovered : GuiCol.Header);
            window.Draw.AddRectFilled(new Vector2(bb.X, bb.Y), new Vector2(bb.Z, bb.W), colour);
        }

        RenderNavCursor(window.Draw, bb, id, 0);
        RenderTextClipped(window.Draw, min, max, label, Vector2.Zero);
        if (pressed && window.Kind is GuiWindowKind.Popup or GuiWindowKind.Modal) CloseCurrentPopup();
        return pressed;
    }

    /// <summary>A bar that is filled from the left by a share of its width.</summary>
    public static void ProgressBar(float fraction, Vector2 size = default, string? overlay = null)
    {
        var window = Current;
        var pos = window.CursorPos;
        size = CalcItemSize(window, size, CalcItemWidth(window), _fontSize + _style.FramePadding.Y * 2);
        var bb = Rect(pos, pos + size);
        ItemSize(window, size, _style.FramePadding.Y);
        if (!ItemAdd(window, bb, 0)) return;

        fraction = Math.Clamp(fraction, 0, 1);
        var draw = window.Draw;
        RenderFrame(draw, pos, pos + size, GetColorU32(GuiCol.FrameBg), true, _style.FrameRounding);
        var inset = new Vector2(_style.FrameBorderSize);
        var min = pos + inset;
        var max = pos + size - inset;
        var edge = min.X + (max.X - min.X) * fraction;
        if (edge > min.X)
        {
            draw.PushClipRect(min, new Vector2(edge, max.Y), intersect: true);
            draw.AddRectFilled(min, max, GetColorU32(GuiCol.PlotHistogram), _style.FrameRounding);
            draw.PopClipRect();
        }

        if (!string.IsNullOrEmpty(overlay))
            RenderTextClipped(draw, min, max, overlay, new Vector2(0.5f));
    }

    // ---- Sliders ----

    // A format such as "%.2f beats" or "%d BPM": the text before the number, how many decimals, and the text after.
    private static (string Before, int Decimals, string After) ParseFormat(string format)
    {
        var at = format.IndexOf('%');
        if (at < 0) return (format, 0, "");
        var end = at + 1;
        var decimals = -1;
        if (end < format.Length && format[end] == '.')
        {
            end++;
            var start = end;
            while (end < format.Length && char.IsDigit(format[end])) end++;
            decimals = int.Parse(format.AsSpan(start, end - start), CultureInfo.InvariantCulture);
        }

        if (end < format.Length && format[end] is 'f' or 'd') end++;
        return (format[..at], decimals, format[end..]);
    }

    private static string FormatNumber(string format, double value)
    {
        var (before, decimals, after) = ParseFormat(format);
        var text = decimals >= 0 ? value.ToString("F" + decimals, CultureInfo.InvariantCulture) : ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
        return before + text + after;
    }

    private static bool SliderCore(string label, ref double value, double min, double max, string format, bool integer)
    {
        var window = Current;
        var id = GetID(label);
        var width = CalcItemWidth(window);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var pos = window.CursorPos;
        var frame = Rect(pos, pos + new Vector2(width, labelSize.Y + _style.FramePadding.Y * 2));
        var total = frame with { Z = frame.Z + (labelSize.X > 0 ? _style.ItemInnerSpacing.X + labelSize.X : 0) };
        ItemSize(window, new Vector2(total.Z - total.X, total.W - total.Y), _style.FramePadding.Y);
        if (!ItemAdd(window, total, id)) return false;

        var hovered = ItemHoverable(window, frame, id);
        if (hovered && _mouseClicked && _activeId == 0 && _disabled == 0)
        {
            SetActiveId(id, window);
            _activeFromMouse = true;
            NavSet(id);
            _sliderClick = true;
        }

        // The handle is as wide as a step of an integer slider, and never narrower than a minimum.
        const float GrabPadding = 2;
        var sliderSize = frame.Z - frame.X - GrabPadding * 2;
        var grabSize = _style.GrabMinSize;
        var range = max - min;
        if (integer && range >= 0) grabSize = Math.Max((float)(sliderSize / (range + 1)), grabSize);
        grabSize = Math.Min(grabSize, sliderSize);
        var usable = sliderSize - grabSize;
        var usableMin = frame.X + GrabPadding + grabSize * 0.5f;
        var changed = false;
        double Ratio(double v) => range == 0 ? 0 : Math.Clamp((v - min) / range, 0, 1);

        if (_activeId == id && _activeFromMouse)
        {
            _activeIdAlive = true;
            if (_mouseDown)
            {
                if (_sliderClick)
                {
                    // Pressing on the handle keeps the point of the handle that was under the pointer.
                    var handle = usableMin + (float)Ratio(value) * usable;
                    _sliderGrabOffset = _io.MousePos.X >= handle - grabSize * 0.5f && _io.MousePos.X <= handle + grabSize * 0.5f
                        ? _io.MousePos.X - handle : 0;
                    _sliderClick = false;
                }

                var t = usable > 0 ? Math.Clamp((_io.MousePos.X - _sliderGrabOffset - usableMin) / usable, 0, 1) : 0;
                var next = integer ? Math.Round(min + t * range) : min + t * range;
                if (!integer)
                {
                    var (_, decimals, _) = ParseFormat(format);
                    if (decimals >= 0) next = Math.Round(next, Math.Min(decimals, 15));
                }

                next = Math.Clamp(next, Math.Min(min, max), Math.Max(min, max));
                if (next != value)
                {
                    value = next;
                    changed = true;
                    MarkItemEdited(id);
                }
            }
            else
            {
                ClearActiveId();
            }
        }

        if (NavSliderStep(id, ref value, min, max, integer)) changed = true;

        var draw = window.Draw;
        var active = _activeId == id;
        RenderNavCursor(draw, total, id, _style.FrameRounding);
        RenderFrame(draw, new Vector2(frame.X, frame.Y), new Vector2(frame.Z, frame.W),
            GetColorU32(active ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), true, _style.FrameRounding);
        var grabPos = usableMin + (float)Ratio(value) * usable;
        if (grabSize > 0)
            draw.AddRectFilled(new Vector2(grabPos - grabSize * 0.5f, frame.Y + GrabPadding), new Vector2(grabPos + grabSize * 0.5f, frame.W - GrabPadding),
                GetColorU32(active ? GuiCol.SliderGrabActive : GuiCol.SliderGrab), _style.GrabRounding);
        RenderTextClipped(draw, new Vector2(frame.X, frame.Y), new Vector2(frame.Z, frame.W), FormatNumber(format, value), new Vector2(0.5f));
        if (labelSize.X > 0)
            RenderText(draw, new Vector2(frame.Z + _style.ItemInnerSpacing.X, frame.Y + _style.FramePadding.Y), label);
        return changed;
    }

    private static bool _sliderClick;
    private static float _sliderGrabOffset;

    /// <summary>A bar with a handle that is dragged to choose a number between two limits.</summary>
    /// <returns>Whether the number changed.</returns>
    public static bool SliderFloat(string label, ref float value, float min, float max, string format = "%.3f")
    {
        double v = value;
        var changed = SliderCore(label, ref v, min, max, format, integer: false);
        value = (float)v;
        return changed;
    }

    /// <summary>A bar with a handle that is dragged to choose a whole number between two limits.</summary>
    /// <returns>Whether the number changed.</returns>
    public static bool SliderInt(string label, ref int value, int min, int max, string format = "%d")
    {
        double v = value;
        var changed = SliderCore(label, ref v, min, max, format, integer: true);
        value = (int)v;
        return changed;
    }

    // ---- Tabs ----

    private sealed class TabBar
    {
        public uint Id;
        public uint Selected, NextSelected;
        public Vector4 Bar;
        public float NextX;
        public int Frame;
        public readonly List<uint> Seen = [];
    }

    private static readonly Dictionary<uint, TabBar> _tabBars = [];
    private static TabBar? _tabBar;

    /// <summary>Starts a row of tabs. Add tabs with <see cref="BeginTabItem"/> and end it with <see cref="EndTabBar"/>.</summary>
    public static bool BeginTabBar(string id)
    {
        var window = Current;
        var barId = GetID(id);
        if (!_tabBars.TryGetValue(barId, out var bar)) _tabBars[barId] = bar = new TabBar { Id = barId };
        var height = GetFrameHeight();
        var min = window.CursorPos;
        bar.Bar = new Vector4(min.X, min.Y, window.WorkMaxX, min.Y + height);
        ItemSize(window, new Vector2(window.WorkMaxX - min.X, height));
        if (bar.NextSelected != 0)
        {
            bar.Selected = bar.NextSelected;
            bar.NextSelected = 0;
        }

        bar.NextX = min.X;
        bar.Seen.Clear();
        bar.Frame = _frame;
        _tabBar = bar;

        // The line along the bottom, a little wider than the tabs.
        var pad = MathF.Truncate(window.Padding.X * 0.5f);
        window.Draw.AddLine(new Vector2(bar.Bar.X - pad, bar.Bar.W - 1), new Vector2(bar.Bar.Z + pad, bar.Bar.W - 1),
            GetColorU32(GuiCol.TabDimmedSelected));
        return true;
    }

    /// <summary>Ends a row of tabs.</summary>
    public static void EndTabBar()
    {
        var bar = _tabBar!;
        // If the chosen tab is not there any more, the first one is chosen.
        if (bar.Seen.Count > 0 && !bar.Seen.Contains(bar.Selected)) bar.NextSelected = bar.Seen[0];
        _tabBar = null;
    }

    /// <summary>A tab in the row. When it returns true, add what is on the tab and call <see cref="EndTabItem"/>.</summary>
    /// <param name="label">The name on the tab. Text after "###" is its identity.</param>
    /// <param name="flags">What it does.</param>
    public static bool BeginTabItem(string label, GuiTabItemFlags flags = GuiTabItemFlags.None)
    {
        var window = Current;
        var bar = _tabBar!;
        var id = GetID(label);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var width = labelSize.X + _style.FramePadding.X * 2;
        var height = GetFrameHeight();
        var min = new Vector2(bar.NextX, bar.Bar.Y);
        var bb = Rect(min, min + new Vector2(width, height));
        bar.NextX += width + _style.ItemInnerSpacing.X;
        bar.Seen.Add(id);
        if (bar.Selected == 0 && bar.NextSelected == 0) bar.Selected = id;
        if ((flags & GuiTabItemFlags.SetSelected) != 0 && bar.Selected != id) bar.NextSelected = id;

        var visible = ItemAdd(window, bb, id);
        var pressed = ButtonBehavior(window, bb, id, out var hovered, out var held, PressFlags.OnClick);
        if (pressed) bar.NextSelected = id;
        var selected = bar.Selected == id;

        if (visible)
        {
            var draw = window.Draw;
            var colour = GetColorU32(held || hovered ? GuiCol.TabHovered : selected ? GuiCol.TabSelected : GuiCol.Tab);
            DrawTab(draw, bb, colour, selected);
            RenderNavCursor(draw, bb, id, _style.TabRounding);
            RenderTextClipped(draw, new Vector2(bb.X + _style.FramePadding.X, bb.Y + _style.FramePadding.Y), new Vector2(bb.Z - _style.FramePadding.X, bb.W), label, Vector2.Zero);
        }

        if (selected) window.Ids.Add(id);
        return selected;
    }

    private static void DrawTab(DrawList draw, Vector4 bb, uint colour, bool selected)
    {
        var width = bb.Z - bb.X;
        var rounding = Math.Max(0, Math.Min(_style.TabRounding, width * 0.5f - 1));
        var y1 = bb.Y + 1;
        var y2 = bb.W - 1;
        draw.PathLineTo(new Vector2(bb.X, y2));
        draw.PathArc(new Vector2(bb.X + rounding, y1 + rounding), rounding, MathF.PI, MathF.PI * 1.5f, 4);
        draw.PathArc(new Vector2(bb.Z - rounding, y1 + rounding), rounding, MathF.PI * 1.5f, MathF.PI * 2, 4);
        draw.PathLineTo(new Vector2(bb.Z, y2));
        draw.PathFill(colour);
        if (_style.TabBorderSize > 0)
        {
            draw.PathLineTo(new Vector2(bb.X + 0.5f, y2));
            draw.PathArc(new Vector2(bb.X + rounding + 0.5f, y1 + rounding + 0.5f), rounding, MathF.PI, MathF.PI * 1.5f, 4);
            draw.PathArc(new Vector2(bb.Z - rounding - 0.5f, y1 + rounding + 0.5f), rounding, MathF.PI * 1.5f, MathF.PI * 2, 4);
            draw.PathLineTo(new Vector2(bb.Z - 0.5f, y2));
            draw.PathStroke(GetColorU32(GuiCol.Border), closed: false, _style.TabBorderSize);
        }

        if (selected)
            draw.AddRectFilled(new Vector2(bb.X + rounding, bb.Y), new Vector2(bb.Z - rounding, bb.Y + 2), GetColorU32(GuiCol.TabSelectedOverline));
    }

    /// <summary>Ends a tab that returned true.</summary>
    public static void EndTabItem() => PopID();
}
