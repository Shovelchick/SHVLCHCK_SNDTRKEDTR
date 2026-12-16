// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using Hexa.NET.ImGui;

namespace SHVLCHCK.Soundtrack.Editor;

internal static class Theme
{
    private static readonly Vector4 Amber = new(1f, 0.78f, 0.1f, 1);

    public static Vector4 Accent { get; private set; } = Vector4.One;

    /// <summary>Text that can be read on top of the accent color: black on a light one, white on a dark one.</summary>
    public static Vector4 OnAccent { get; private set; } = new(0, 0, 0, 1);

    /// <summary>Starts a button that shows something is on. Pair it with <c>ImGui.PopStyleColor(2)</c>.</summary>
    public static void PushOn()
    {
        ImGui.PushStyleColor(ImGuiCol.Button, Accent);
        ImGui.PushStyleColor(ImGuiCol.Text, OnAccent);
    }

    /// <summary>High contrast is black with white text, amber highlights and outlined controls.</summary>
    public static void Apply(EditorSettings settings)
    {
        var highContrast = settings.HighContrast;
        ImGui.StyleColorsDark();
        var style = ImGui.GetStyle();
        style.WindowRounding = 0;
        style.FrameRounding = style.GrabRounding = 6;
        style.WindowPadding = new Vector2(20, 16);
        style.CellPadding = new Vector2(14, 0);
        style.FramePadding = new Vector2(12, 7);
        style.ItemSpacing = new Vector2(10, 10);
        style.WindowBorderSize = 0;
        style.FrameBorderSize = highContrast ? 1 : 0;

        Accent = highContrast ? Amber : new Vector4(settings.Accent, 1);
        var light = 0.2126f * Accent.X + 0.7152f * Accent.Y + 0.0722f * Accent.Z > 0.5f;
        OnAccent = light ? new Vector4(0, 0, 0, 1) : new Vector4(1, 1, 1, 1);
        // In high contrast the fills stay dark enough for white text to stand out on them.
        var fill = highContrast ? new Vector4(0.32f, 0.22f, 0, 1) : Accent with { W = 0.45f };
        var hover = highContrast ? new Vector4(0.50f, 0.36f, 0, 1) : Accent with { W = 0.8f };
        void Set(ImGuiCol colour, Vector4 value) => ImGui.GetStyle().Colors[(int)colour] = value;
        Vector4 Grey(float level) => new(level, level, level, 1);

        // The panels in the middle of the window dim what is behind them by three quarters.
        Set(ImGuiCol.ModalWindowDimBg, new Vector4(0, 0, 0, 0.75f));
        Set(ImGuiCol.WindowBg, highContrast ? new Vector4(0, 0, 0, 1) : Grey(0.03f));
        Set(ImGuiCol.PopupBg, highContrast ? new Vector4(0, 0, 0, 1) : Grey(0.07f));
        Set(ImGuiCol.FrameBg, highContrast ? new Vector4(0, 0, 0, 1) : Grey(0.13f));
        Set(ImGuiCol.FrameBgHovered, highContrast ? hover : Grey(0.20f));
        Set(ImGuiCol.FrameBgActive, highContrast ? hover : Grey(0.26f));
        Set(ImGuiCol.Button, fill);
        Set(ImGuiCol.ButtonHovered, hover);
        Set(ImGuiCol.ButtonActive, highContrast ? hover : Accent);
        Set(ImGuiCol.SliderGrab, hover);
        Set(ImGuiCol.SliderGrabActive, Accent);
        Set(ImGuiCol.PlotHistogram, Accent);
        if (!highContrast) return;

        Set(ImGuiCol.Text, new Vector4(1, 1, 1, 1));
        Set(ImGuiCol.TextDisabled, new Vector4(0.8f, 0.8f, 0.8f, 1));
        Set(ImGuiCol.Border, new Vector4(0.75f, 0.75f, 0.75f, 1));
        Set(ImGuiCol.CheckMark, Accent);
        Set(ImGuiCol.Tab, fill);
        Set(ImGuiCol.TabSelected, hover);
        Set(ImGuiCol.TabHovered, hover);
        Set(ImGuiCol.NavCursor, new Vector4(1, 1, 1, 1));
    }
}
