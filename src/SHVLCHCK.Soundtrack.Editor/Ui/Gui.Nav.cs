// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

// Using the interface from the keyboard: Tab and the arrow keys move between controls, Space or Enter uses one.
internal static partial class Gui
{
    private readonly record struct NavItem(uint Id, Vector4 Rect, GuiWindow Window);

    private static List<NavItem> _navItems = [];
    private static List<NavItem> _navPrevious = [];
    private static uint _navId;
    private static uint _navActivateId;
    private static int _navActivateFrame = -1;
    private static bool _navActivateByEnter;
    private static bool _navVisible;
    private static bool _navMoved;
    private static HashSet<uint> _navSliders = [];
    private static HashSet<uint> _navSlidersPrevious = [];

    private static void NavNewFrame()
    {
        (_navItems, _navPrevious) = (_navPrevious, _navItems);
        _navItems.Clear();
        (_navSliders, _navSlidersPrevious) = (_navSlidersPrevious, _navSliders);
        _navSliders.Clear();

        // A click anywhere but in the text box being typed in ends the typing, before the other controls see the click.
        if (_text is not null && _activeId == _text.Id && _mouseClicked && !Contains(_text.Rect, _io.MousePos))
            ClearActiveId();
        if (_text is not null && _activeId != _text.Id) _text = null;

        if (_mouseClicked || _mouseDelta.Length() >= 1) _navVisible = false;
        if (_text is not null || _activeId != 0) return;

        var tab = IsKeyPressed(GuiKey.Tab);
        var direction = IsKeyPressed(GuiKey.LeftArrow) && !NavOwnsHorizontal() ? 1
            : IsKeyPressed(GuiKey.RightArrow) && !NavOwnsHorizontal() ? 2
            : IsKeyPressed(GuiKey.UpArrow) ? 3
            : IsKeyPressed(GuiKey.DownArrow) ? 4 : 0;
        if (tab || direction != 0)
        {
            _navVisible = true;
            var move = tab ? NavStep(_io.KeyShift ? -1 : 1) : NavDirectional(direction);
            if (move != 0)
            {
                _navId = move;
                _navMoved = true;
            }
        }

        if (_navId != 0 && (IsKeyPressed(GuiKey.Space, false) || IsKeyPressed(GuiKey.Enter, false)))
        {
            _navVisible = true;
            (_navActivateId, _navActivateFrame) = (_navId, _frame);
            _navActivateByEnter = IsKeyPressed(GuiKey.Enter, false);
        }
    }

    private static bool NavOwnsHorizontal() => _navVisible && _navSlidersPrevious.Contains(_navId);

    private static int NavIndex() => _navPrevious.FindIndex(item => item.Id == _navId);

    // The next or previous control in the order they were drawn, going round at the ends.
    private static uint NavStep(int step)
    {
        if (_navPrevious.Count == 0) return 0;
        var at = NavIndex();
        if (at < 0) return _navPrevious[step > 0 ? 0 : ^1].Id;
        return _navPrevious[(at + step + _navPrevious.Count) % _navPrevious.Count].Id;
    }

    // The nearest control in a direction (1 left, 2 right, 3 up, 4 down).
    private static uint NavDirectional(int direction)
    {
        var at = NavIndex();
        if (at < 0) return _navPrevious.Count > 0 ? _navPrevious[0].Id : 0;
        var from = _navPrevious[at].Rect;
        var best = 0u;
        var bestScore = float.MaxValue;
        foreach (var item in _navPrevious)
        {
            if (item.Id == _navId) continue;
            var r = item.Rect;
            float along, across;
            switch (direction)
            {
                case 1:
                    along = (from.X + from.Z) / 2 - (r.X + r.Z) / 2;
                    across = Gap(from.Y, from.W, r.Y, r.W);
                    break;
                case 2:
                    along = (r.X + r.Z) / 2 - (from.X + from.Z) / 2;
                    across = Gap(from.Y, from.W, r.Y, r.W);
                    break;
                case 3:
                    along = (from.Y + from.W) / 2 - (r.Y + r.W) / 2;
                    across = Gap(from.X, from.Z, r.X, r.Z);
                    break;
                default:
                    along = (r.Y + r.W) / 2 - (from.Y + from.W) / 2;
                    across = Gap(from.X, from.Z, r.X, r.Z);
                    break;
            }

            if (along <= 1) continue;
            var score = along * along + across * across * 16;
            if (score < bestScore) (best, bestScore) = (item.Id, score);
        }

        return best;
    }

    private static float Gap(float a0, float a1, float b0, float b1) => Math.Max(0, Math.Max(a0, b0) - Math.Min(a1, b1));

    // Which part of the interface the keyboard works on: the topmost popup if one is open, and otherwise the main windows.
    private static void NavRegister(GuiWindow window, uint id, Vector4 bb)
    {
        if (_disabled > 0) return;
        var root = window;
        while (root.Parent is not null) root = root.Parent;
        if (root.Kind == GuiWindowKind.Tooltip) return;
        var popup = root.Kind is GuiWindowKind.Popup or GuiWindowKind.Modal;
        if (popup != _popups.Count > 0) return;
        _navItems.Add(new NavItem(id, bb, window));

        // After the keyboard moves to a control, its window scrolls to show it.
        if (_navMoved && id == _navId)
        {
            _navMoved = false;
            var inner = window.Inner;
            if (bb.Y < inner.Y) window.Scroll.Y -= inner.Y - bb.Y + window.Padding.Y;
            else if (bb.W > inner.W) window.Scroll.Y += bb.W - inner.W + window.Padding.Y;
        }
    }

    private static void NavSet(uint id)
    {
        _navId = id;
        _navVisible = false;
    }

    private static bool NavActivated(uint id, bool enterOnly = false) =>
        _navActivateFrame == _frame && _navActivateId == id && (!enterOnly || _navActivateByEnter);

    // Draws a ring round the control the keyboard is on.
    private static void RenderNavCursor(DrawList draw, Vector4 bb, uint id, float rounding)
    {
        if (!_navVisible || _navId != id || id == 0) return;
        draw.AddRect(new Vector2(bb.X - 2, bb.Y - 2), new Vector2(bb.Z + 2, bb.W + 2), GetColorU32(GuiCol.NavCursor), rounding + 2, 2);
    }

    // Left and right change a slider that the keyboard is on.
    private static bool NavSliderStep(uint id, ref double value, double min, double max, bool integer)
    {
        if (!_navVisible || _navId != id || _text is not null) return false;
        _navSliders.Add(id);
        var step = integer ? 1 : (max - min) / 100;
        var next = value;
        if (IsKeyPressed(GuiKey.LeftArrow)) next -= step;
        else if (IsKeyPressed(GuiKey.RightArrow)) next += step;
        else return false;
        next = Math.Clamp(next, Math.Min(min, max), Math.Max(min, max));
        if (next == value) return false;
        value = next;
        return true;
    }
}
