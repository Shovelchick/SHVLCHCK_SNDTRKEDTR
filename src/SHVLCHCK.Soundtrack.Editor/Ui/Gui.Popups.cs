// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

internal static partial class Gui
{
    private sealed class PopupData
    {
        public uint Id;
        public GuiWindow? Window;
        public Vector2 OpenPos;
        public Vector4? Opener;
        public bool Modal;
        public int OpenFrame;
    }

    // The popups that are open, the one that opened first at the bottom.
    private static readonly List<PopupData> _popups = [];
    private static readonly HashSet<uint> _closedThisFrame = [];
    private static int _popupDepth;
    private static int _tooltipCount;

    /// <summary>Opens a popup, to be filled by <see cref="BeginPopup"/> or <see cref="BeginPopupModal"/> with the same name.</summary>
    public static void OpenPopup(string name) => OpenPopupId(GetID(name), null);

    private static void OpenPopupId(uint id, Vector4? opener)
    {
        var level = _popupDepth;
        if (_popups.Count > level && _popups[level].Id == id) return;
        if (_popups.Count > level) ClosePopupToLevel(level);
        _popups.Add(new PopupData { Id = id, OpenPos = _io.MousePos, Opener = opener, OpenFrame = _frame });
    }

    private static void ClosePopupToLevel(int level)
    {
        for (var i = _popups.Count - 1; i >= level && i >= 0; i--)
        {
            _closedThisFrame.Add(_popups[i].Id);
            _popups.RemoveAt(i);
        }
    }

    /// <summary>Closes the popup being filled, and any opened from it.</summary>
    public static void CloseCurrentPopup()
    {
        if (_popupDepth > 0) ClosePopupToLevel(_popupDepth - 1);
    }

    /// <summary>Whether the popup of this name is open at the level being filled.</summary>
    public static bool IsPopupOpen(string name) => IsPopupOpenId(GetID(name));

    private static bool IsPopupOpenId(uint id) => _popups.Count > _popupDepth && _popups[_popupDepth].Id == id;

    // Clicking anywhere that is not in a popup closes the popups, except for a modal one and the item that opened a popup.
    // Escape closes the newest popup that is not modal.
    private static void CloseOnOutsideClick()
    {
        if (_popups.Count == 0) return;
        var modal = _popups.FindLastIndex(p => p.Modal);
        if (_mouseClicked)
        {
            var root = _hoveredWindow;
            while (root is { Kind: GuiWindowKind.Child, Parent: not null }) root = root.Parent;
            var keep = 0;
            for (var i = 0; i < _popups.Count; i++)
                if (root is not null && _popups[i].Window == root) keep = i + 1;
            keep = Math.Max(keep, modal + 1);
            // The item that opened the popup toggles it itself.
            if (keep < _popups.Count && _popups[keep].Opener is { } opener && Contains(opener, _io.MousePos)) keep++;
            if (keep < _popups.Count) ClosePopupToLevel(keep);
        }
        else if (_keyPressed[(int)GuiKey.Escape] && _popups.Count > 0 && !_popups[^1].Modal)
        {
            ClosePopupToLevel(_popups.Count - 1);
        }
    }

    /// <summary>Starts a popup that closes when the pointer is clicked elsewhere. It is placed where the pointer was when it opened.</summary>
    /// <returns>Whether it is open, in which case fill it and call <see cref="EndPopup"/>.</returns>
    public static bool BeginPopup(string name)
    {
        var id = GetID(name);
        if (!IsPopupOpenId(id))
        {
            _nextWindowPos = _nextWindowSize = _nextContentSize = null;
            return false;
        }

        var data = _popups[_popupDepth];
        SetNextWindowPos(data.OpenPos);
        var window = BeginCore("##Popup_" + id.ToString("x8"), Hash("popup", id), GuiWindowFlags.NoTitleBar | GuiWindowFlags.AlwaysAutoResize, GuiWindowKind.Popup);
        data.Window = window;
        _popupDepth++;
        return true;
    }

    /// <summary>Starts a popup in the middle of the window that blocks everything else until it is closed. It has a title.</summary>
    /// <returns>Whether it is open, in which case fill it and call <see cref="EndPopup"/>.</returns>
    public static bool BeginPopupModal(string name, GuiWindowFlags flags = GuiWindowFlags.None)
    {
        var id = GetID(name);
        if (!IsPopupOpenId(id))
        {
            _nextWindowPos = _nextWindowSize = _nextContentSize = null;
            return false;
        }

        var data = _popups[_popupDepth];
        data.Modal = true;
        var window = BeginCore(name, Hash("modal", id), flags, GuiWindowKind.Modal);
        data.Window = window;
        _popupDepth++;
        return true;
    }

    /// <summary>Ends a popup that is open.</summary>
    public static void EndPopup()
    {
        EndCore(Current);
        _popupDepth--;
    }

    // ---- Tooltips ----

    /// <summary>Starts a small window beside the pointer, which does not take the mouse. Fill it and call <see cref="EndTooltip"/>.</summary>
    public static bool BeginTooltip()
    {
        SetNextWindowPos(_io.MousePos + new Vector2(16, 10));
        BeginCore("##Tooltip_" + _tooltipCount++, Hash("tooltip" + (_tooltipCount - 1), 0),
            GuiWindowFlags.NoTitleBar | GuiWindowFlags.AlwaysAutoResize, GuiWindowKind.Tooltip);
        return true;
    }

    /// <summary>Ends a tooltip.</summary>
    public static void EndTooltip() => EndCore(Current);

    // ---- Combo boxes ----

    /// <summary>A box showing a choice, with an arrow that opens a list of choices.</summary>
    /// <param name="label">What it is called. Text after "##" is only for telling controls apart.</param>
    /// <param name="preview">The choice shown in the box.</param>
    /// <returns>Whether the list is open, in which case fill it with <see cref="Selectable(string, bool)"/> and call <see cref="EndCombo"/>.</returns>
    public static bool BeginCombo(string label, string preview)
    {
        var window = Current;
        var id = GetID(label);
        var width = CalcItemWidth(window);
        var labelSize = CalcTextSize(label, hideTextAfterDoubleHash: true);
        var min = window.CursorPos;
        var frame = Rect(min, min + new Vector2(width, labelSize.Y + _style.FramePadding.Y * 2));
        var total = frame with { Z = frame.Z + (labelSize.X > 0 ? _style.ItemInnerSpacing.X + labelSize.X : 0) };
        ItemSize(window, new Vector2(total.Z - total.X, total.W - total.Y), _style.FramePadding.Y);
        if (!ItemAdd(window, total, id)) return false;

        var popupId = Hash("##ComboPopup", id);
        var pressed = ButtonBehavior(window, frame, id, out var hovered, out _, PressFlags.OnClick);
        var open = IsPopupOpenId(popupId);
        if (pressed)
        {
            if (open) ClosePopupToLevel(_popupDepth);
            else OpenPopupId(popupId, frame);
            open = IsPopupOpenId(popupId);
        }

        // A combo whose header was clicked closes: the click does not reopen what it has just closed.
        var draw = window.Draw;
        var arrow = GetFrameHeight();
        var valueX2 = Math.Max(frame.X, frame.Z - arrow);
        var fill = GetColorU32(hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg);
        draw.AddRectFilled(new Vector2(frame.X, frame.Y), new Vector2(valueX2, frame.W), fill, _style.FrameRounding, Corners.TopLeft | Corners.BottomLeft);
        draw.AddRectFilled(new Vector2(valueX2, frame.Y), new Vector2(frame.Z, frame.W),
            GetColorU32(open || hovered ? GuiCol.ButtonHovered : GuiCol.Button), _style.FrameRounding,
            width <= arrow ? Corners.All : Corners.TopRight | Corners.BottomRight);
        if (valueX2 + arrow - _style.FramePadding.X <= frame.Z)
            RenderArrow(draw, new Vector2(valueX2 + _style.FramePadding.Y, frame.Y + _style.FramePadding.Y), GetColorU32(GuiCol.Text));
        if (_style.FrameBorderSize > 0)
            draw.AddRect(new Vector2(frame.X, frame.Y), new Vector2(frame.Z, frame.W), GetColorU32(GuiCol.Border), _style.FrameRounding, _style.FrameBorderSize);
        RenderTextClipped(draw, new Vector2(frame.X, frame.Y) + _style.FramePadding, new Vector2(valueX2, frame.W), preview, Vector2.Zero);
        if (labelSize.X > 0)
            RenderText(draw, new Vector2(frame.Z + _style.ItemInnerSpacing.X, frame.Y + _style.FramePadding.Y), label);
        if (!open) return false;

        // The list is below the box, as wide as it, and no taller than eight lines. It goes above when there is no room below.
        var maxHeight = GetTextLineHeightWithSpacing() * 8 - _style.ItemSpacing.Y + _style.WindowPadding.Y * 2;
        _nextSizeConstraint = (new Vector2(frame.Z - frame.X, 0), new Vector2(float.MaxValue, maxHeight));
        var known = _windows.GetValueOrDefault(Hash("popup", popupId));
        var height = known is { Size.Y: > 0 } ? known.Size.Y : 0;
        var top = frame.W;
        if (top + height > _io.DisplaySize.Y && frame.Y - height >= 0) top = frame.Y - height;
        SetNextWindowPos(new Vector2(frame.X, top));
        PushStyleVar(GuiStyleVar.WindowPadding, new Vector2(_style.FramePadding.X, _style.WindowPadding.Y));
        var popup = BeginCore("##Combo_" + popupId.ToString("x8"), Hash("popup", popupId),
            GuiWindowFlags.NoTitleBar | GuiWindowFlags.AlwaysAutoResize, GuiWindowKind.Popup);
        PopStyleVar();
        _popups[_popupDepth].Window = popup;
        _popups[_popupDepth].Opener = frame;
        _popupDepth++;
        return true;
    }

    /// <summary>Ends a combo box whose list is open.</summary>
    public static void EndCombo() => EndPopup();

    // A small triangle pointing down.
    private static void RenderArrow(DrawList draw, Vector2 pos, uint colour)
    {
        var h = _fontSize;
        var r = h * 0.4f;
        var centre = pos + new Vector2(h * 0.5f, h * 0.5f);
        draw.AddTriangleFilled(centre + new Vector2(0, 0.75f) * r, centre + new Vector2(-0.866f, -0.75f) * r,
            centre + new Vector2(0.866f, -0.75f) * r, colour);
    }
}
