// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

// The buttons that fill with the accent color to show how far something has got.
internal sealed partial class EditorGame
{
    private const double DuckSeconds = 2;

    private StingerKind? _stinger;
    private readonly int[] _nextVersion = new int[Enum.GetValues<StingerKind>().Length];
    private double _stingerStart, _stingerSeconds, _duckStart = double.MinValue;

    // Raised as the sound is heard, so the fill starts with the stinger and not with the click.
    private void OnMusicEvent(MusicEvent music)
    {
        if (music.Kind != MusicEventKind.Stinger || !Enum.TryParse<StingerKind>(music.Name, out var kind)) return;
        _stinger = kind;
        _stingerStart = Gui.GetTime();
        _stingerSeconds = Stingers.Bars(kind, _model.Project.EffectiveStingers, music.Version) * 4 * 60 / _model.PlayingTempo;
    }

    private void StingerButton(StingerKind kind, string label, PlayerStatus status)
    {
        var amount = status.Playing && _stinger == kind ? (Gui.GetTime() - _stingerStart) / _stingerSeconds : 0;
        if (amount >= 1) _stinger = null;
        if (ProgressButton(label, label, default, amount < 1 ? (float)amount : 0))
        {
            // Each click plays the next version of the cue, starting with the first.
            var count = Stingers.VersionsOf(kind, _model.Project.EffectiveStingers);
            var version = _nextVersion[(int)kind] % count;
            _nextVersion[(int)kind] = (version + 1) % count;
            _model.Player.Stinger(kind, version: version);
        }
    }

    // The tooltip of a stinger button, which says that another click plays another version.
    private void StingerTip(StingerKind kind, string text) =>
        Tip(Stingers.VersionsOf(kind, _model.Project.EffectiveStingers) is var count and > 1
            ? $"{text} Click again for the next of its {count} versions; next is version {_nextVersion[(int)kind] % count + 1}."
            : text);

    // A button filled with the accent color over the given part of its width, from the left or from the right.
    // A size of zero fits the label.
    private static bool ProgressButton(
        string label, string id, Vector2 size, float amount, bool fromRight = false, bool bold = false)
    {
        var style = Gui.GetStyle();
        if (bold) Gui.PushFont(Theme.Bold, style.FontSizeBase);
        var text = Gui.CalcTextSize(label);
        if (size.X == 0) size.X = text.X + style.FramePadding.X * 2;
        if (size.Y == 0) size.Y = Gui.GetFrameHeight();

        var pressed = Gui.Button($"###{id}", size);
        var min = Gui.GetItemRectMin();
        var max = Gui.GetItemRectMax();
        var draw = Gui.GetWindowDrawList();
        var at = min + (size - text) / 2;
        var edge = fromRight ? max.X - size.X * Math.Clamp(amount, 0, 1) : min.X + size.X * Math.Clamp(amount, 0, 1);
        var (left, right) = fromRight ? (edge, max.X) : (min.X, edge);

        // The label is drawn in two parts, so that it can be read on and off the fill.
        void Part(float from, float to, bool filled)
        {
            if (to <= from) return;
            draw.PushClipRect(new Vector2(from, min.Y), new Vector2(to, max.Y), true);
            if (filled) draw.AddRectFilled(min, max, Gui.GetColorU32(Theme.Accent), style.FrameRounding);
            draw.AddText(at, Gui.GetColorU32(filled ? Theme.OnAccent : style.Colors[(int)GuiCol.Text]), label);
            draw.PopClipRect();
        }

        Part(min.X, left, filled: false);
        Part(left, right, filled: true);
        Part(right, max.X, filled: false);
        if (style.FrameBorderSize > 0)
            draw.AddRect(min, max, Gui.GetColorU32(GuiCol.Border), style.FrameRounding);

        if (bold) Gui.PopFont();
        return pressed;
    }
}
