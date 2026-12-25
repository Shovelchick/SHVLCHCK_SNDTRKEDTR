// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>The colors the interface is drawn with.</summary>
internal enum GuiCol
{
    Text,
    TextDisabled,
    WindowBg,
    ChildBg,
    PopupBg,
    Border,
    FrameBg,
    FrameBgHovered,
    FrameBgActive,
    TitleBg,
    TitleBgActive,
    ScrollbarBg,
    ScrollbarGrab,
    ScrollbarGrabHovered,
    ScrollbarGrabActive,
    CheckMark,
    SliderGrab,
    SliderGrabActive,
    Button,
    ButtonHovered,
    ButtonActive,
    Header,
    HeaderHovered,
    HeaderActive,
    Separator,
    Tab,
    TabHovered,
    TabSelected,
    TabSelectedOverline,
    TabDimmed,
    TabDimmedSelected,
    PlotHistogram,
    TableHeaderBg,
    TableRowBg,
    TableRowBgAlt,
    TextSelectedBg,
    NavCursor,
    ModalWindowDimBg,
}

/// <summary>Style values that can be changed for a while.</summary>
internal enum GuiStyleVar
{
    WindowPadding,
    WindowMinSize,
    FramePadding,
    ItemSpacing,
    FrameBorderSize,
}

/// <summary>The keys the interface reacts to.</summary>
internal enum GuiKey
{
    None,
    Tab,
    LeftArrow,
    RightArrow,
    UpArrow,
    DownArrow,
    Home,
    End,
    Delete,
    Backspace,
    Space,
    Enter,
    Escape,
    A,
    C,
    S,
    V,
    X,
    Y,
    Z,
    F1,
    F2,
    F3,
    F4,
    F5,
    F6,
    F7,
    F8,
    F9,
    F10,
    F11,
    F12,
    ModCtrl,
    ModShift,
    ModAlt,
    ModSuper,
    Count,
}

/// <summary>What a window looks like and does.</summary>
[Flags]
internal enum GuiWindowFlags
{
    None = 0,
    NoTitleBar = 1,
    NoResize = 2,
    NoMove = 4,
    NoScrollbar = 8,
    NoCollapse = 16,
    AlwaysAutoResize = 32,
    NoBackground = 64,
    HorizontalScrollbar = 128,
    NoFocusOnAppearing = 256,
    NoBringToFrontOnFocus = 512,
    NoDecoration = NoTitleBar | NoResize | NoScrollbar | NoCollapse,
}

/// <summary>What a tab does.</summary>
[Flags]
internal enum GuiTabItemFlags
{
    None = 0,
    SetSelected = 1,
    Leading = 2,
}

/// <summary>How a table is drawn and sized.</summary>
[Flags]
internal enum GuiTableFlags
{
    None = 0,
    RowBg = 1,
    NoSavedSettings = 2,
    SizingFixedFit = 4,
    SizingStretchSame = 8,
}

/// <summary>How wide a table column is.</summary>
[Flags]
internal enum GuiTableColumnFlags
{
    None = 0,
    WidthFixed = 1,
    WidthStretch = 2,
}

/// <summary>What a text box accepts.</summary>
[Flags]
internal enum GuiInputTextFlags
{
    None = 0,
    CharsDecimal = 1,
    AutoSelectAll = 2,
}

/// <summary>When a tooltip may show.</summary>
[Flags]
internal enum GuiHoveredFlags
{
    None = 0,
    AllowWhenDisabled = 1,
    ForTooltip = 2,
}

/// <summary>When "set next window" values apply.</summary>
internal enum GuiCond
{
    Always,
    Appearing,
}

/// <summary>The sizes and colors of the interface.</summary>
internal sealed class GuiStyle
{
    /// <summary>The room round the inside of a window.</summary>
    public Vector2 WindowPadding = new(8, 8);

    /// <summary>The smallest a window can be.</summary>
    public Vector2 WindowMinSize = new(32, 32);

    /// <summary>The room round the text of a button, text box or slider.</summary>
    public Vector2 FramePadding = new(4, 3);

    /// <summary>The space between items, across and down.</summary>
    public Vector2 ItemSpacing = new(8, 4);

    /// <summary>The space between a control and its label.</summary>
    public Vector2 ItemInnerSpacing = new(4, 4);

    /// <summary>The room round the content of a table cell.</summary>
    public Vector2 CellPadding = new(4, 2);

    /// <summary>The width of a scroll bar.</summary>
    public float ScrollbarSize = 14;

    /// <summary>The smallest a slider's handle can be.</summary>
    public float GrabMinSize = 12;

    /// <summary>The rounding of windows.</summary>
    public float WindowRounding;

    /// <summary>The rounding of buttons, text boxes and sliders.</summary>
    public float FrameRounding;

    /// <summary>The rounding of slider handles.</summary>
    public float GrabRounding;

    /// <summary>The rounding of popups.</summary>
    public float PopupRounding;

    /// <summary>The rounding of child windows.</summary>
    public float ChildRounding;

    /// <summary>The rounding of tabs.</summary>
    public float TabRounding = 5;

    /// <summary>The rounding of scroll bars.</summary>
    public float ScrollbarRounding = 9;

    /// <summary>The width of the border of a window.</summary>
    public float WindowBorderSize = 1;

    /// <summary>The width of the border of a child window.</summary>
    public float ChildBorderSize = 1;

    /// <summary>The width of the border of a popup.</summary>
    public float PopupBorderSize = 1;

    /// <summary>The width of the border of buttons, text boxes and sliders.</summary>
    public float FrameBorderSize;

    /// <summary>The width of the border of a tab.</summary>
    public float TabBorderSize;

    /// <summary>How much dimmer a disabled control is.</summary>
    public float DisabledAlpha = 0.6f;

    /// <summary>The size of the text that everything uses unless it asks for another.</summary>
    public float FontSizeBase = 17;

    /// <summary>The colors, by <see cref="GuiCol"/>.</summary>
    public Vector4[] Colors = new Vector4[Enum.GetValues<GuiCol>().Length];

    /// <summary>The color of a part of the interface.</summary>
    public Vector4 this[GuiCol colour]
    {
        get => Colors[(int)colour];
        set => Colors[(int)colour] = value;
    }

    /// <summary>Sets the colors to the dark scheme the interface starts from, which the theme then changes.</summary>
    public void UseDarkColors()
    {
        Vector4 C(float r, float g, float b, float a = 1) => new(r, g, b, a);
        this[GuiCol.Text] = C(1, 1, 1);
        this[GuiCol.TextDisabled] = C(0.5f, 0.5f, 0.5f);
        this[GuiCol.WindowBg] = C(0.06f, 0.06f, 0.06f, 0.94f);
        this[GuiCol.ChildBg] = C(0, 0, 0, 0);
        this[GuiCol.PopupBg] = C(0.08f, 0.08f, 0.08f, 0.94f);
        this[GuiCol.Border] = C(0.43f, 0.43f, 0.5f, 0.5f);
        this[GuiCol.FrameBg] = C(0.16f, 0.29f, 0.48f, 0.54f);
        this[GuiCol.FrameBgHovered] = C(0.26f, 0.59f, 0.98f, 0.4f);
        this[GuiCol.FrameBgActive] = C(0.26f, 0.59f, 0.98f, 0.67f);
        this[GuiCol.TitleBg] = C(0.04f, 0.04f, 0.04f);
        this[GuiCol.TitleBgActive] = C(0.16f, 0.29f, 0.48f);
        this[GuiCol.ScrollbarBg] = C(0.02f, 0.02f, 0.02f, 0.53f);
        this[GuiCol.ScrollbarGrab] = C(0.31f, 0.31f, 0.31f);
        this[GuiCol.ScrollbarGrabHovered] = C(0.41f, 0.41f, 0.41f);
        this[GuiCol.ScrollbarGrabActive] = C(0.51f, 0.51f, 0.51f);
        this[GuiCol.CheckMark] = C(0.26f, 0.59f, 0.98f);
        this[GuiCol.SliderGrab] = C(0.24f, 0.52f, 0.88f);
        this[GuiCol.SliderGrabActive] = C(0.26f, 0.59f, 0.98f);
        this[GuiCol.Button] = C(0.26f, 0.59f, 0.98f, 0.4f);
        this[GuiCol.ButtonHovered] = C(0.26f, 0.59f, 0.98f);
        this[GuiCol.ButtonActive] = C(0.06f, 0.53f, 0.98f);
        this[GuiCol.Header] = C(0.26f, 0.59f, 0.98f, 0.31f);
        this[GuiCol.HeaderHovered] = C(0.26f, 0.59f, 0.98f, 0.8f);
        this[GuiCol.HeaderActive] = C(0.26f, 0.59f, 0.98f);
        this[GuiCol.Separator] = C(0.43f, 0.43f, 0.5f, 0.5f);
        this[GuiCol.Tab] = C(0.18f, 0.35f, 0.58f, 0.86f);
        this[GuiCol.TabHovered] = C(0.26f, 0.59f, 0.98f, 0.8f);
        this[GuiCol.TabSelected] = C(0.2f, 0.41f, 0.68f);
        this[GuiCol.TabSelectedOverline] = C(0.26f, 0.59f, 0.98f);
        this[GuiCol.TabDimmed] = C(0.07f, 0.1f, 0.15f, 0.97f);
        this[GuiCol.TabDimmedSelected] = C(0.14f, 0.26f, 0.42f);
        this[GuiCol.PlotHistogram] = C(0.9f, 0.7f, 0);
        this[GuiCol.TableHeaderBg] = C(0.19f, 0.19f, 0.2f);
        this[GuiCol.TableRowBg] = C(0, 0, 0, 0);
        this[GuiCol.TableRowBgAlt] = C(1, 1, 1, 0.06f);
        this[GuiCol.TextSelectedBg] = C(0.26f, 0.59f, 0.98f, 0.35f);
        this[GuiCol.NavCursor] = C(0.26f, 0.59f, 0.98f);
        this[GuiCol.ModalWindowDimBg] = C(0.8f, 0.8f, 0.8f, 0.35f);
    }
}

/// <summary>What the interface is told about the mouse, the keyboard and the window, before each frame.</summary>
internal sealed class GuiIO
{
    private readonly bool[] _keys = new bool[(int)GuiKey.Count];
    private readonly Queue<char> _characters = new();

    /// <summary>The size of the display in layout units.</summary>
    public Vector2 DisplaySize { get; set; }

    /// <summary>Pixels on the card per layout unit.</summary>
    public float PixelsPerUnit { get; set; } = 1;

    /// <summary>The seconds since the last frame.</summary>
    public float DeltaTime { get; set; } = 1f / 60;

    /// <summary>Where the pointer is, in layout units.</summary>
    public Vector2 MousePos { get; set; }

    /// <summary>Whether the left button is down.</summary>
    public bool MouseDown { get; set; }

    /// <summary>How many notches the wheel moved, positive for up.</summary>
    public float MouseWheel { get; set; }

    /// <summary>Whether a text box is being typed in, so the keys belong to it.</summary>
    public bool WantTextInput { get; internal set; }

    /// <summary>Whether the key that goes with shortcuts is held: Control, or Command on a Mac.</summary>
    public bool KeyCtrl => _keys[(int)(OperatingSystem.IsMacOS() ? GuiKey.ModSuper : GuiKey.ModCtrl)];

    /// <summary>Whether Shift is held.</summary>
    public bool KeyShift => _keys[(int)GuiKey.ModShift];

    /// <summary>Whether the Command key (Windows key on other systems) is held.</summary>
    public bool KeySuper => _keys[(int)GuiKey.ModSuper];

    /// <summary>Reads the text on the system clipboard.</summary>
    public Func<string>? GetClipboardText { get; set; }

    /// <summary>Puts text on the system clipboard.</summary>
    public Action<string>? SetClipboardText { get; set; }

    internal string Clipboard { get; set; } = "";

    /// <summary>Tells the interface that a key is down or up.</summary>
    public void SetKey(GuiKey key, bool down) => _keys[(int)key] = down;

    internal bool IsKeyDown(GuiKey key) => _keys[(int)key];

    /// <summary>Tells the interface that a character was typed.</summary>
    public void AddInputCharacter(char c) => _characters.Enqueue(c);

    internal bool TryTakeCharacter(out char c) => _characters.TryDequeue(out c);

    internal void ClearCharacters() => _characters.Clear();
}
