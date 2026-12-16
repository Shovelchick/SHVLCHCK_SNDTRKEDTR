using System.Numerics;
using Hexa.NET.ImGui;

namespace SHVLCHCK.Soundtrack.Editor;

internal static class Theme
{
    public static readonly Vector4 Accent = new(0.45f, 0.36f, 0.95f, 1);

    public static void Apply()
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

        var soft = Accent with { W = 0.45f };
        var strong = Accent with { W = 0.8f };
        style.Colors[(int)ImGuiCol.WindowBg] = new Vector4(0.08f, 0.08f, 0.10f, 1);
        style.Colors[(int)ImGuiCol.FrameBg] = new Vector4(0.15f, 0.15f, 0.19f, 1);
        style.Colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.20f, 0.20f, 0.26f, 1);
        style.Colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.24f, 0.22f, 0.34f, 1);
        style.Colors[(int)ImGuiCol.Button] = soft;
        style.Colors[(int)ImGuiCol.ButtonHovered] = strong;
        style.Colors[(int)ImGuiCol.ButtonActive] = Accent;
        style.Colors[(int)ImGuiCol.SliderGrab] = strong;
        style.Colors[(int)ImGuiCol.SliderGrabActive] = Accent;
        style.Colors[(int)ImGuiCol.PlotHistogram] = Accent;
    }
}
