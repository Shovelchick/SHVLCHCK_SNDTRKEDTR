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

    /// <summary>The accent color, lightened if it is too dark to read as text or notes on the dark background.</summary>
    public static Vector4 Legible { get; private set; } = Vector4.One;

    /// <summary>Text that can be read on top of the accent color: black or white, whichever stands out more.</summary>
    public static Vector4 OnAccent { get; private set; } = new(0, 0, 0, 1);

    /// <summary>The font for the text of a button that shows something is on.</summary>
    public static ImFontPtr Bold { get; set; }

    /// <summary>Starts a button that shows something is on, with bold text. Pair it with <see cref="PopOn"/>.</summary>
    public static void PushOn()
    {
        ImGui.PushStyleColor(ImGuiCol.Button, Accent);
        ImGui.PushStyleColor(ImGuiCol.Text, OnAccent);
        ImGui.PushFont(Bold, ImGui.GetStyle().FontSizeBase);
    }

    /// <summary>Ends <see cref="PushOn"/>.</summary>
    public static void PopOn()
    {
        ImGui.PopFont();
        ImGui.PopStyleColor(2);
    }

    /// <summary>Gives the sliders drawn next a 1px outline. Pair it with <see cref="PopOutline"/>.</summary>
    public static void PushOutline()
    {
        // High contrast already has its own, brighter, border color.
        var border = ImGui.GetStyle().FrameBorderSize > 0
            ? ImGui.GetStyle().Colors[(int)ImGuiCol.Border]
            : new Vector4(0.55f, 0.55f, 0.55f, 1);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
        ImGui.PushStyleColor(ImGuiCol.Border, border);
    }

    /// <summary>Ends <see cref="PushOutline"/>.</summary>
    public static void PopOutline()
    {
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }

    // How bright a color looks to the eye, from 0 (black) to 1 (white).
    private static float Luminance(Vector4 colour)
    {
        static float Linear(float v) => MathF.Pow(Math.Clamp(v, 0, 1), 2.2f);
        return 0.2126f * Linear(colour.X) + 0.7152f * Linear(colour.Y) + 0.0722f * Linear(colour.Z);
    }

    // The same hue, made no brighter than the given luminance.
    private static Vector4 Limit(Vector4 colour, float most)
    {
        var now = Luminance(colour);
        if (now <= most) return colour with { W = 1 };
        var factor = MathF.Pow(most / now, 1 / 2.2f);
        return new Vector4(colour.X * factor, colour.Y * factor, colour.Z * factor, 1);
    }

    // The same hue, made at least as bright as the given luminance by mixing in white.
    private static Vector4 Raise(Vector4 colour, float least)
    {
        var result = colour with { W = 1 };
        for (var mix = 0.1f; Luminance(result) < least && mix <= 1; mix += 0.1f)
            result = Vector4.Lerp(colour with { W = 1 }, Vector4.One, mix);
        return result;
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
        // White has the better contrast on anything darker than a middle grey (luminance 0.18), and black on the rest.
        OnAccent = Luminance(Accent) < 0.18f ? new Vector4(1, 1, 1, 1) : new Vector4(0, 0, 0, 1);
        Legible = Raise(Accent, 0.25f);
        // The fills under white text stay dark enough for it to stand out, whatever the accent.
        var fill = highContrast ? new Vector4(0.32f, 0.22f, 0, 1) : Limit(Accent, 0.10f);
        var hover = highContrast ? new Vector4(0.50f, 0.36f, 0, 1) : Limit(Accent, 0.22f);
        var pressed = highContrast ? hover : Limit(Accent, 0.26f);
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
        Set(ImGuiCol.ButtonActive, pressed);
        Set(ImGuiCol.SliderGrab, hover);
        Set(ImGuiCol.SliderGrabActive, pressed);
        Set(ImGuiCol.PlotHistogram, Accent);
        Set(ImGuiCol.CheckMark, Legible);
        Set(ImGuiCol.Header, fill);
        Set(ImGuiCol.HeaderHovered, hover);
        Set(ImGuiCol.HeaderActive, pressed);
        Set(ImGuiCol.TextSelectedBg, Accent with { W = 0.35f });
        // The tabs follow the same colors as the buttons, with a line of the accent over the open one.
        Set(ImGuiCol.Tab, highContrast ? fill : Limit(Accent, 0.05f));
        Set(ImGuiCol.TabHovered, hover);
        Set(ImGuiCol.TabSelected, highContrast ? hover : Limit(Accent, 0.16f));
        Set(ImGuiCol.TabSelectedOverline, Accent);
        Set(ImGuiCol.TabDimmed, highContrast ? fill : Limit(Accent, 0.05f));
        Set(ImGuiCol.TabDimmedSelected, highContrast ? hover : Limit(Accent, 0.16f));
        if (!highContrast) return;

        Set(ImGuiCol.Text, new Vector4(1, 1, 1, 1));
        Set(ImGuiCol.TextDisabled, new Vector4(0.8f, 0.8f, 0.8f, 1));
        Set(ImGuiCol.Border, new Vector4(0.75f, 0.75f, 0.75f, 1));
        Set(ImGuiCol.NavCursor, new Vector4(1, 1, 1, 1));
    }
}
