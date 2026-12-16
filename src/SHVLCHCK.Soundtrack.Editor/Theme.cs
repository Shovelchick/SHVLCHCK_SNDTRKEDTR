// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using Hexa.NET.ImGui;

namespace SHVLCHCK.Soundtrack.Editor;

internal static class Theme
{
    private static readonly Vector4 Violet = new(0.45f, 0.36f, 0.95f, 1);
    private static readonly Vector4 Amber = new(1f, 0.78f, 0.1f, 1);

    public static Vector4 Accent { get; private set; } = Violet;

    /// <summary>High contrast is black with white text, amber highlights and outlined controls.</summary>
    public static void Apply(bool highContrast)
    {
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

        Accent = highContrast ? Amber : Violet;
        // In high contrast the fills stay dark enough for white text to stand out on them.
        var fill = highContrast ? new Vector4(0.32f, 0.22f, 0, 1) : Accent with { W = 0.45f };
        var hover = highContrast ? new Vector4(0.50f, 0.36f, 0, 1) : Accent with { W = 0.8f };
        void Set(ImGuiCol colour, Vector4 value) => ImGui.GetStyle().Colors[(int)colour] = value;
        Vector4 Grey(float level) => new(level, level, level * 1.2f, 1);

        Set(ImGuiCol.WindowBg, highContrast ? new Vector4(0, 0, 0, 1) : Grey(0.08f));
        Set(ImGuiCol.FrameBg, highContrast ? new Vector4(0, 0, 0, 1) : Grey(0.15f));
        Set(ImGuiCol.FrameBgHovered, highContrast ? hover : Grey(0.20f));
        Set(ImGuiCol.FrameBgActive, highContrast ? hover : new Vector4(0.24f, 0.22f, 0.34f, 1));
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
