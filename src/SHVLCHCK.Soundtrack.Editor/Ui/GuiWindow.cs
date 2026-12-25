// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>What kind of window it is, which decides where it is drawn and how it closes.</summary>
internal enum GuiWindowKind
{
    Normal,
    Child,
    Popup,
    Modal,
    Tooltip,
}

/// <summary>A window, a child window, a popup or a tooltip, and the place where its next item goes.</summary>
internal sealed class GuiWindow
{
    public GuiWindow(uint id, string name, DrawList draw)
    {
        Id = id;
        Name = name;
        _draw = draw;
    }

    public uint Id { get; }

    public string Name { get; }

    public GuiWindowKind Kind;
    public GuiWindowFlags Flags;
    public GuiWindow? Parent;

    // The frame it was last used in, and whether it is being drawn this frame.
    public int LastFrame = -1;
    public bool Appearing;
    public int AppearFrames;
    public bool Hidden;
    public bool Begun;
    private readonly DrawList _draw;

    /// <summary>Where it draws: its own list, or for a child window the list of its parent.</summary>
    public DrawList Draw => Kind == GuiWindowKind.Child && Parent is not null ? Parent.Draw : _draw;
    public readonly List<GuiWindow> Children = [];

    // Where it is.
    public Vector2 Pos, Size;
    public Vector2 SizeUsed;
    public Vector2 AutoFit;
    public float TitleBarHeight;
    public Vector2 ContentSizeExplicit;
    public Vector2 ContentSize;
    public Vector2 Scroll, ScrollMax;
    public bool ScrollbarX, ScrollbarY;
    public Vector4 Inner;
    public Vector4 Clip;
    public Vector2 SizeMin, SizeMax = new(float.MaxValue, float.MaxValue);
    public bool ApplyAnchor;
    public Vector2 Anchor, Pivot;
    public Vector2 Padding;
    public float Rounding;
    public float BorderSize;

    // Where items go.
    public Vector2 CursorPos, CursorPosPrevLine, CursorStartPos, CursorMaxPos, PrevLineSize, CurrLineSize;
    public float PrevLineTextBaseOffset, CurrLineTextBaseOffset;
    public float IndentX, ColumnsOffsetX;
    public bool IsSameLine, IsSetPos;
    public float WorkMinX, WorkMaxX;
    public float ItemWidth;
    public GuiTable? Table;
    public readonly List<uint> Ids = [];
    public readonly List<float> WrapPositions = [];

    public Vector4 Rect => new(Pos.X, Pos.Y, Pos.X + Size.X, Pos.Y + Size.Y);

    public uint IdTop => Ids.Count > 0 ? Ids[^1] : Id;
}
