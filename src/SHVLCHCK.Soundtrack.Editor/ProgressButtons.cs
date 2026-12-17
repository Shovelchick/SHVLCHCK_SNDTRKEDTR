// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using Hexa.NET.ImGui;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

// The buttons that fill with the accent color to show how far something has got.
internal sealed partial class EditorGame
{
    private const double TransitionSeconds = 2, DuckSeconds = 2;

    private string? _pendingState, _transition;
    private StingerKind? _stinger;
    private double _transitionStart, _stingerStart, _stingerSeconds, _duckStart = double.MinValue;

    // Raised as the sound is heard, so the fill starts with the stinger and not with the click.
    private void OnMusicEvent(MusicEvent music)
    {
        if (music.Kind != MusicEventKind.Stinger || !Enum.TryParse<StingerKind>(music.Name, out var kind)) return;
        _stinger = kind;
        _stingerStart = ImGui.GetTime();
        _stingerSeconds = Stingers.Bars(kind) * 4 * 60 / _model.PlayingTempo;
    }

    // Follows a change of game state that has been asked for, to animate the button it is going to.
    private void TrackTransition(PlayerStatus status)
    {
        if (status.PendingState != _pendingState)
        {
            _pendingState = status.PendingState;
            if (_pendingState is not null)
            {
                _transition = _pendingState == status.State ? null : _pendingState;
                _transitionStart = ImGui.GetTime();
            }
        }

        // The fill runs its full time even when the music changes sooner, on the next bar.
        var over = status.PendingState is null
            && (status.State != _transition || ImGui.GetTime() - _transitionStart >= TransitionSeconds);
        if (!status.Playing || over) _transition = null;
    }

    private void StingerButton(StingerKind kind, string label, PlayerStatus status)
    {
        var amount = status.Playing && _stinger == kind ? (ImGui.GetTime() - _stingerStart) / _stingerSeconds : 0;
        if (amount >= 1) _stinger = null;
        if (ProgressButton(label, label, default, amount < 1 ? (float)amount : 0)) _model.Player.Stinger(kind);
    }

    // A button filled with the accent color over the given part of its width, from the left or from the right.
    // A size of zero fits the label.
    private static bool ProgressButton(
        string label, string id, Vector2 size, float amount, bool fromRight = false, bool bold = false)
    {
        var style = ImGui.GetStyle();
        if (bold) ImGui.PushFont(Theme.Bold, style.FontSizeBase);
        var text = ImGui.CalcTextSize(label);
        if (size.X == 0) size.X = text.X + style.FramePadding.X * 2;
        if (size.Y == 0) size.Y = ImGui.GetFrameHeight();

        var pressed = ImGui.Button($"###{id}", size);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();
        var at = min + (size - text) / 2;
        var edge = fromRight ? max.X - size.X * Math.Clamp(amount, 0, 1) : min.X + size.X * Math.Clamp(amount, 0, 1);
        var (left, right) = fromRight ? (edge, max.X) : (min.X, edge);

        // The label is drawn in two parts, so that it can be read on and off the fill.
        void Part(float from, float to, bool filled)
        {
            if (to <= from) return;
            draw.PushClipRect(new Vector2(from, min.Y), new Vector2(to, max.Y), true);
            if (filled) draw.AddRectFilled(min, max, ImGui.GetColorU32(Theme.Accent), style.FrameRounding);
            draw.AddText(at, ImGui.GetColorU32(filled ? Theme.OnAccent : style.Colors[(int)ImGuiCol.Text]), label);
            draw.PopClipRect();
        }

        Part(min.X, left, filled: false);
        Part(left, right, filled: true);
        Part(right, max.X, filled: false);
        if (style.FrameBorderSize > 0)
            draw.AddRect(min, max, ImGui.GetColorU32(ImGuiCol.Border), style.FrameRounding);

        if (bold) ImGui.PopFont();
        return pressed;
    }
}
