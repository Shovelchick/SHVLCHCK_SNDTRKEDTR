// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;

namespace SHVLCHCK.Soundtrack.Editor;

internal static class Theme
{
    public static Vector4 Accent { get; private set; } = Vector4.One;

    /// <summary>The accent color, lightened if it is too dark to read as text or notes on the dark background.</summary>
    public static Vector4 Legible { get; private set; } = Vector4.One;

    /// <summary>Text that can be read on top of the accent color: black or white, whichever stands out more.</summary>
    public static Vector4 OnAccent { get; private set; } = new(0, 0, 0, 1);

    /// <summary>The font for the text of a button that shows something is on.</summary>
    public static GuiFont Bold { get; set; } = null!;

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

    /// <summary>The one color scheme: black and white, with every control outlined in white.</summary>
    public static void Apply()
    {
        Gui.GetStyle().UseDarkColors();
        var style = Gui.GetStyle();
        style.WindowRounding = 0;
        // Everything with a border has the same slightly rounded corners.
        style.FrameRounding = style.GrabRounding = style.PopupRounding = style.ChildRounding = style.TabRounding = 4;
        style.WindowPadding = new Vector2(20, 16);
        style.CellPadding = new Vector2(14, 0);
        style.FramePadding = new Vector2(12, 7);
        style.ItemSpacing = new Vector2(10, 10);
        style.WindowBorderSize = 0;
        // Every control, tab and panel has a thin white outline.
        style.FrameBorderSize = style.PopupBorderSize = style.TabBorderSize = 1;

        Accent = Vector4.One;
        // White has the better contrast on anything darker than a middle grey (luminance 0.18), and black on the rest.
        OnAccent = Luminance(Accent) < 0.18f ? new Vector4(1, 1, 1, 1) : new Vector4(0, 0, 0, 1);
        Legible = Raise(Accent, 0.25f);
        // The fills under white text stay dark enough for it to stand out, whatever the accent.
        var fill = Limit(Accent, 0.10f);
        var hover = Limit(Accent, 0.22f);
        var pressed = Limit(Accent, 0.26f);
        void Set(GuiCol colour, Vector4 value) => Gui.GetStyle().Colors[(int)colour] = value;
        Vector4 Grey(float level) => new(level, level, level, 1);

        // The panels in the middle of the window dim what is behind them by three quarters.
        Set(GuiCol.ModalWindowDimBg, new Vector4(0, 0, 0, 0.75f));
        Set(GuiCol.WindowBg, Grey(0.03f));
        Set(GuiCol.PopupBg, Grey(0.07f));
        Set(GuiCol.FrameBg, Grey(0.13f));
        Set(GuiCol.FrameBgHovered, Grey(0.20f));
        Set(GuiCol.FrameBgActive, Grey(0.26f));
        Set(GuiCol.Button, fill);
        Set(GuiCol.ButtonHovered, hover);
        Set(GuiCol.ButtonActive, pressed);
        Set(GuiCol.SliderGrab, hover);
        Set(GuiCol.SliderGrabActive, pressed);
        Set(GuiCol.PlotHistogram, Accent);
        Set(GuiCol.CheckMark, Legible);
        Set(GuiCol.Header, fill);
        Set(GuiCol.HeaderHovered, hover);
        Set(GuiCol.HeaderActive, pressed);
        Set(GuiCol.TextSelectedBg, Accent with { W = 0.35f });
        // The tabs follow the same colors as the buttons, with a line over the open one.
        Set(GuiCol.Tab, Limit(Accent, 0.05f));
        Set(GuiCol.TabHovered, hover);
        Set(GuiCol.TabSelected, Limit(Accent, 0.16f));
        Set(GuiCol.TabSelectedOverline, Accent);
        Set(GuiCol.TabDimmed, Limit(Accent, 0.05f));
        Set(GuiCol.TabDimmedSelected, Limit(Accent, 0.16f));
        Set(GuiCol.Border, new Vector4(1, 1, 1, 1));
    }
}
