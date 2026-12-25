// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>
/// The editor's own immediate-mode interface: every frame the program says what controls there are, and each call
/// draws a control and says what the person did with it. It is written from the way such interfaces are described
/// (an identifier for each control, a cursor that moves down the window, and one set of state for the control being used),
/// and draws with <see cref="DrawList"/> and <see cref="FontAtlas"/>.
/// </summary>
internal static partial class Gui
{
    private static GuiIO _io = new();
    private static GuiStyle _style = new();
    private static FontAtlas _atlas = new();
    private static GuiFont? _defaultFont;
    private static GuiFont? _font;
    private static float _fontSize = 17;
    private static readonly List<(GuiFont Font, float Size)> _fontStack = [];

    private static readonly Dictionary<uint, GuiWindow> _windows = [];
    private static readonly List<GuiWindow> _stack = [];
    private static readonly List<GuiWindow> _order = [];
    private static List<GuiWindow> _lastOrder = [];
    private static GuiWindow? _hoveredWindow;
    private static GuiWindow? _wheelWindow;
    private static DrawList? _dim;
    private static int _frame;
    private static double _time;

    // The mouse.
    private static bool _mouseDown, _mouseClicked, _mouseReleased, _mouseDoubleClicked;
    private static Vector2 _mouseDelta, _lastMouse, _lastClickPos;
    private static double _lastClickTime = -10;
    private static float _stationary;
    private static float _wheel;

    // The keys.
    private static readonly bool[] _keyDown = new bool[(int)GuiKey.Count];
    private static readonly bool[] _keyPressed = new bool[(int)GuiKey.Count];
    private static readonly bool[] _keyPressedRepeat = new bool[(int)GuiKey.Count];
    private static readonly float[] _keyDuration = new float[(int)GuiKey.Count];

    // The control being used.
    private static uint _activeId, _activeIdPrevious;
    private static bool _activeIdJustActivated, _activeIdAlive, _activeEdited, _activeEditedPrevious, _activeFromMouse;
    private static GuiWindow? _activeWindow;
    private static uint _hoveredId;
    private static uint _hoverDelayId;
    private static float _hoverDelayTimer, _hoverDelayClear;

    // Changes for the next window or item.
    private static Vector2? _nextWindowPos, _nextWindowSize, _nextContentSize;
    private static Vector2 _nextWindowPivot;
    private static GuiCond _nextWindowCond;
    private static float? _nextItemWidth;
    private static (Vector2 Min, Vector2 Max)? _nextSizeConstraint;
    private static int _disabled;
    private static float _alpha = 1;

    private readonly record struct ColourChange(GuiCol Colour, Vector4 Previous);

    private readonly record struct VarChange(GuiStyleVar Var, Vector2 Previous);

    private static readonly List<ColourChange> _colourStack = [];
    private static readonly List<VarChange> _varStack = [];

    private struct LastItem
    {
        public uint Id;
        public Vector4 Rect;
        public Vector4 Clip;
        public GuiWindow? Window;
        public bool Disabled;
        public bool IsChild;
    }

    private static LastItem _last;
    private static readonly List<LastItem> _lastStack = [];

    /// <summary>The glyphs, which the renderer copies to the graphics card.</summary>
    public static FontAtlas Atlas => _atlas;

    /// <summary>What the program tells the interface before each frame.</summary>
    public static GuiIO GetIO() => _io;

    /// <summary>The sizes and colors.</summary>
    public static GuiStyle GetStyle() => _style;

    /// <summary>Starts a fresh interface, forgetting every window and font.</summary>
    public static void CreateContext()
    {
        _io = new GuiIO();
        _style = new GuiStyle();
        _style.UseDarkColors();
        _atlas = new FontAtlas();
        _defaultFont = _font = null;
        _fontStack.Clear();
        _windows.Clear();
        _stack.Clear();
        _lastStack.Clear();
        _order.Clear();
        _lastOrder.Clear();
        _hoveredWindow = _wheelWindow = null;
        _dim = null;
        (_frame, _time) = (0, 0);
        _activeId = _activeIdPrevious = _hoveredId = _hoverDelayId = 0;
        _colourStack.Clear();
        _varStack.Clear();
        _disabled = 0;
        _alpha = 1;
        _popups.Clear();
        _tabBars.Clear();
        _texts.Clear();
        Array.Clear(_keyDown);
        Array.Clear(_keyDuration);
        _lastMouse = default;
        _mouseDown = false;
    }

    /// <summary>Reads a font and makes it the one used until another is pushed.</summary>
    /// <param name="data">The contents of a .ttf file.</param>
    /// <param name="size">The height of a line of text.</param>
    /// <param name="advanceScale">How much wider than the font says to space the letters.</param>
    public static GuiFont AddFont(byte[] data, float size, float advanceScale = 1)
    {
        var font = new GuiFont(data, advanceScale);
        if (_defaultFont is null)
        {
            _defaultFont = _font = font;
            _fontSize = _style.FontSizeBase = size;
        }

        return font;
    }

    /// <summary>The font in use.</summary>
    public static GuiFont GetFont() => _font ?? throw new InvalidOperationException("No font has been added.");

    /// <summary>Uses a font at a size until <see cref="PopFont"/>.</summary>
    public static void PushFont(GuiFont font, float size)
    {
        _fontStack.Add((GetFont(), _fontSize));
        (_font, _fontSize) = (font, size);
    }

    /// <summary>Goes back to the font before the last push.</summary>
    public static void PopFont()
    {
        (_font, _fontSize) = _fontStack[^1];
        _fontStack.RemoveAt(_fontStack.Count - 1);
    }

    /// <summary>The height of a line of text in the font in use.</summary>
    public static float GetFontSize() => _fontSize;

    /// <summary>The height of a line of text.</summary>
    public static float GetTextLineHeight() => _fontSize;

    /// <summary>The height of a line of text and the space under it.</summary>
    public static float GetTextLineHeightWithSpacing() => _fontSize + _style.ItemSpacing.Y;

    /// <summary>The height of a button, text box or slider.</summary>
    public static float GetFrameHeight() => _fontSize + _style.FramePadding.Y * 2;

    /// <summary>Seconds since the interface started, counted a frame at a time.</summary>
    public static double GetTime() => _time;

    // ---- The frame ----

    /// <summary>Starts a frame. Tell <see cref="GetIO"/> about the mouse, keys and display first.</summary>
    public static void NewFrame()
    {
        if (_defaultFont is null) throw new InvalidOperationException("No font has been added.");
        _frame++;
        var dt = Math.Max(_io.DeltaTime, 1e-4f);
        _time += dt;
        _atlasCheck();
        GuiFont.Density = _io.PixelsPerUnit;

        // The mouse: a click is the frame it went down, and a double click is a second click soon and near.
        var down = _io.MouseDown;
        _mouseClicked = down && !_mouseDown;
        _mouseReleased = !down && _mouseDown;
        _mouseDown = down;
        _mouseDoubleClicked = false;
        if (_mouseClicked)
        {
            if (_time - _lastClickTime < 0.30 && Vector2.Distance(_io.MousePos, _lastClickPos) < 6)
            {
                _mouseDoubleClicked = true;
                _lastClickTime = -10;
            }
            else
            {
                _lastClickTime = _time;
                _lastClickPos = _io.MousePos;
            }
        }

        _mouseDelta = _io.MousePos - _lastMouse;
        _lastMouse = _io.MousePos;
        _stationary = _mouseDelta.Length() >= 1 ? 0 : _stationary + dt;
        _wheel = _io.MouseWheel;
        _io.MouseWheel = 0;

        // The keys. A held key repeats after a quarter of a second, a few times a second.
        for (var k = 1; k < _keyDown.Length; k++)
        {
            var now = _io.IsKeyDown((GuiKey)k);
            var was = _keyDown[k];
            _keyDown[k] = now;
            _keyPressed[k] = now && !was;
            _keyDuration[k] = now ? (was ? _keyDuration[k] + dt : 0) : -1;
            const float Delay = 0.275f, Rate = 0.05f;
            var held = _keyDuration[k];
            _keyPressedRepeat[k] = _keyPressed[k]
                || (now && held > Delay && MathF.Floor((held - dt - Delay) / Rate) != MathF.Floor((held - Delay) / Rate));
        }

        _activeIdPrevious = _activeId;
        _activeEditedPrevious = _activeEdited;
        _activeIdJustActivated = false;
        _activeIdAlive = false;
        _hoveredId = 0;
        _hoverDelayTimer += dt;
        _hoverDelayClear += dt;
        if (_hoverDelayClear >= Math.Max(0.2f, dt * 2))
        {
            _hoverDelayId = 0;
            _hoverDelayTimer = 0;
        }

        _io.WantTextInput = _text is not null && _activeId == _text.Id;
        _io.DisplaySize = _io.DisplaySize;
        FindHoveredWindow();
        CloseOnOutsideClick();

        _order.Clear();
        _tooltipCount = 0;
        _popupDepth = 0;
        _closedThisFrame.Clear();
        _nextWindowPos = _nextWindowSize = _nextContentSize = null;
        _nextItemWidth = null;
        _nextSizeConstraint = null;
        foreach (var window in _windows.Values) window.Children.Clear();
        NavNewFrame();
    }

    private static void _atlasCheck()
    {
        // A picture that is nearly full is emptied between frames, so that nothing drawn is cut off.
        if (_atlas.Used > 0.8f) _atlas.Clear();
    }

    /// <summary>Ends the frame and returns the lists to draw, back to front.</summary>
    public static IReadOnlyList<DrawList> Render()
    {
        if (_stack.Count > 0) throw new InvalidOperationException($"Begin was called without End for {_stack[^1].Name}.");
        if (_activeId != 0 && !_activeIdAlive) ClearActiveId();
        _io.ClearCharacters();
        _lastOrder = [.. _order.Where(w => !w.Hidden).OrderBy(w => w.Kind switch
        {
            GuiWindowKind.Popup or GuiWindowKind.Modal => 1,
            GuiWindowKind.Tooltip => 2,
            _ => 0,
        })];
        List<DrawList> lists = [];
        foreach (var window in _lastOrder)
        {
            if (window.Kind == GuiWindowKind.Modal && window == _lastOrder.Last(w => w.Kind == GuiWindowKind.Modal))
                lists.Add(DimList());
            lists.Add(window.Draw);
        }

        return lists;
    }

    private static DrawList DimList()
    {
        _dim ??= NewDrawList();
        _dim.Reset();
        _dim.Fringe = 1 / _io.PixelsPerUnit;
        _dim.PixelsPerUnit = _io.PixelsPerUnit;
        _dim.AddRectFilled(Vector2.Zero, _io.DisplaySize, GetColorU32(GuiCol.ModalWindowDimBg));
        return _dim;
    }

    private static DrawList NewDrawList() => new(_atlas, () => new Vector4(0, 0, _io.DisplaySize.X, _io.DisplaySize.Y));

    private static void FindHoveredWindow()
    {
        _hoveredWindow = null;
        var mouse = _io.MousePos;
        // A modal window blocks everything under it.
        var modal = _lastOrder.FindLastIndex(w => w.Kind == GuiWindowKind.Modal);
        for (var i = _lastOrder.Count - 1; i >= Math.Max(modal, 0); i--)
        {
            var window = _lastOrder[i];
            if (window.Kind == GuiWindowKind.Tooltip || !Contains(window.Rect, mouse)) continue;
            _hoveredWindow = DeepestChildAt(window, mouse);
            break;
        }

        // The wheel scrolls the window under the pointer, or the first of its parents that has room to scroll.
        _wheelWindow = null;
        for (var w = _hoveredWindow; w is not null; w = w.Kind == GuiWindowKind.Child ? w.Parent : null)
        {
            if (w.ScrollMax.Y > 0 || w.ScrollMax.X > 0 && (w.Flags & GuiWindowFlags.HorizontalScrollbar) != 0)
            {
                _wheelWindow = w;
                break;
            }
        }
    }

    private static GuiWindow DeepestChildAt(GuiWindow window, Vector2 mouse)
    {
        foreach (var child in window.Children)
            if (Contains(child.Rect, mouse) && Contains(window.Inner, mouse)) return DeepestChildAt(child, mouse);
        return window;
    }

    private static bool Contains(Vector4 rect, Vector2 point) =>
        point.X >= rect.X && point.Y >= rect.Y && point.X < rect.Z && point.Y < rect.W;

    // ---- Colors and styles ----

    /// <summary>The packed color for part of the interface, dimmer when a control is disabled.</summary>
    public static uint GetColorU32(GuiCol colour, float alpha = 1) => GetColorU32(_style.Colors[(int)colour], alpha);

    /// <summary>The packed color for a color, dimmer when a control is disabled.</summary>
    public static uint GetColorU32(Vector4 colour, float alpha = 1)
    {
        static uint Byte(float v) => (uint)Math.Clamp((int)(v * 255 + 0.5f), 0, 255);
        return Byte(colour.X) | (Byte(colour.Y) << 8) | (Byte(colour.Z) << 16) | (Byte(colour.W * _alpha * alpha) << 24);
    }

    /// <summary>A packed color, dimmer when a control is disabled.</summary>
    public static uint GetColorU32(uint colour)
    {
        var alpha = (uint)Math.Clamp((int)((colour >> 24) * _alpha + 0.5f), 0, 255);
        return (colour & 0x00FFFFFF) | (alpha << 24);
    }

    /// <summary>Uses a color until <see cref="PopStyleColor"/>.</summary>
    public static void PushStyleColor(GuiCol colour, Vector4 value)
    {
        _colourStack.Add(new ColourChange(colour, _style[colour]));
        _style[colour] = value;
    }

    /// <summary>Goes back to the colors before the last pushes.</summary>
    public static void PopStyleColor(int count = 1)
    {
        for (; count > 0; count--)
        {
            var change = _colourStack[^1];
            _style[change.Colour] = change.Previous;
            _colourStack.RemoveAt(_colourStack.Count - 1);
        }
    }

    private static Vector2 GetVar(GuiStyleVar var) => var switch
    {
        GuiStyleVar.WindowPadding => _style.WindowPadding,
        GuiStyleVar.WindowMinSize => _style.WindowMinSize,
        GuiStyleVar.FramePadding => _style.FramePadding,
        GuiStyleVar.ItemSpacing => _style.ItemSpacing,
        _ => new Vector2(_style.FrameBorderSize, 0),
    };

    private static void SetVar(GuiStyleVar var, Vector2 value)
    {
        switch (var)
        {
            case GuiStyleVar.WindowPadding: _style.WindowPadding = value; break;
            case GuiStyleVar.WindowMinSize: _style.WindowMinSize = value; break;
            case GuiStyleVar.FramePadding: _style.FramePadding = value; break;
            case GuiStyleVar.ItemSpacing: _style.ItemSpacing = value; break;
            default: _style.FrameBorderSize = value.X; break;
        }
    }

    /// <summary>Uses a style size until <see cref="PopStyleVar"/>.</summary>
    public static void PushStyleVar(GuiStyleVar var, Vector2 value)
    {
        _varStack.Add(new VarChange(var, GetVar(var)));
        SetVar(var, value);
    }

    /// <summary>Uses a style number until <see cref="PopStyleVar"/>.</summary>
    public static void PushStyleVar(GuiStyleVar var, float value) => PushStyleVar(var, new Vector2(value, 0));

    /// <summary>Goes back to the style sizes before the last pushes.</summary>
    public static void PopStyleVar(int count = 1)
    {
        for (; count > 0; count--)
        {
            var change = _varStack[^1];
            SetVar(change.Var, change.Previous);
            _varStack.RemoveAt(_varStack.Count - 1);
        }
    }

    /// <summary>Makes controls dim and unusable until <see cref="EndDisabled"/>.</summary>
    public static void BeginDisabled(bool disabled = true)
    {
        _disabledStack.Add(disabled);
        if (!disabled) return;
        if (_disabled++ == 0) _alpha *= _style.DisabledAlpha;
    }

    /// <summary>Ends the last <see cref="BeginDisabled"/>.</summary>
    public static void EndDisabled()
    {
        var disabled = _disabledStack[^1];
        _disabledStack.RemoveAt(_disabledStack.Count - 1);
        if (disabled && --_disabled == 0) _alpha /= _style.DisabledAlpha;
    }

    private static readonly List<bool> _disabledStack = [];

    // ---- Identifiers ----

    private static uint Hash(ReadOnlySpan<char> text, uint seed)
    {
        var hash = seed ^ 2166136261u;
        foreach (var c in text) hash = (hash ^ c) * 16777619u;
        hash ^= hash >> 15;
        hash *= 0x2c1b3c6du;
        hash ^= hash >> 12;
        return hash == 0 ? 1 : hash;
    }

    // The part of a label that is hashed: everything, or everything from "###" on.
    private static ReadOnlySpan<char> IdPart(string label)
    {
        var at = label.IndexOf("###", StringComparison.Ordinal);
        return at >= 0 ? label.AsSpan(at) : label;
    }

    // The part of a label that is shown: up to "##" (which also covers "###").
    private static ReadOnlySpan<char> ShownPart(string label)
    {
        var at = label.IndexOf("##", StringComparison.Ordinal);
        return at >= 0 ? label.AsSpan(0, at) : label;
    }

    /// <summary>The identifier of a label in the window being filled.</summary>
    public static uint GetID(string label) => Hash(IdPart(label), Current.IdTop);

    /// <summary>Adds a number to the identifiers until <see cref="PopID"/>, so that repeated labels differ.</summary>
    public static void PushID(int id) => Current.Ids.Add(Hash(id.ToString(), Current.IdTop));

    /// <summary>Adds a name to the identifiers until <see cref="PopID"/>.</summary>
    public static void PushID(string id) => Current.Ids.Add(Hash(id, Current.IdTop));

    /// <summary>Ends the last <see cref="PushID(int)"/>.</summary>
    public static void PopID() => Current.Ids.RemoveAt(Current.Ids.Count - 1);

    private static GuiWindow Current => _stack.Count > 0
        ? _stack[^1]
        : throw new InvalidOperationException("There is no window. Call Begin first.");

    // ---- Text measures ----

    /// <summary>How big text is, in one line or wrapped to a width.</summary>
    /// <param name="text">The text.</param>
    /// <param name="hideTextAfterDoubleHash">Whether text after "##" is left out.</param>
    /// <param name="wrapWidth">The widest a line may be, or below 0 for no wrapping.</param>
    public static Vector2 CalcTextSize(string text, bool hideTextAfterDoubleHash = false, float wrapWidth = -1)
    {
        var shown = hideTextAfterDoubleHash ? ShownPart(text) : text;
        var size = TextLayout.Measure(GetFont(), _fontSize, shown, wrapWidth);
        return new Vector2(MathF.Truncate(size.X + 0.99999f), size.Y);
    }

    // ---- The mouse and keys ----

    /// <summary>Where the pointer is.</summary>
    public static Vector2 GetMousePos() => _io.MousePos;

    /// <summary>Whether a mouse button is down. Only the left button (0) exists.</summary>
    public static bool IsMouseDown(int button) => button == 0 && _mouseDown;

    /// <summary>Whether the left button went down this frame.</summary>
    public static bool IsMouseClicked(int button) => button == 0 && _mouseClicked;

    /// <summary>Whether the left button went down a second time this frame, soon after the first.</summary>
    public static bool IsMouseDoubleClicked(int button) => button == 0 && _mouseDoubleClicked;

    /// <summary>Whether a key went down this frame, or repeats because it is held.</summary>
    public static bool IsKeyPressed(GuiKey key, bool repeat = true) =>
        key > GuiKey.None && key < GuiKey.Count && (repeat ? _keyPressedRepeat[(int)key] : _keyPressed[(int)key]);

    /// <summary>Whether a key is down.</summary>
    public static bool IsKeyDown(GuiKey key) => key > GuiKey.None && key < GuiKey.Count && _keyDown[(int)key];

    // ---- Windows ----

    /// <summary>The next window goes at a place. With a pivot, the place is where that part of the window is.</summary>
    public static void SetNextWindowPos(Vector2 pos, GuiCond cond = GuiCond.Always, Vector2 pivot = default)
    {
        _nextWindowPos = pos;
        _nextWindowCond = cond;
        _nextWindowPivot = pivot;
    }

    /// <summary>The next window has a size.</summary>
    public static void SetNextWindowSize(Vector2 size) => _nextWindowSize = size;

    /// <summary>The next window scrolls over an area of this size, if it is not zero.</summary>
    public static void SetNextWindowContentSize(Vector2 size) => _nextContentSize = size;

    /// <summary>Starts a window. Every call that returns true must be matched by <see cref="End"/>.</summary>
    /// <param name="name">The window's name, which is also its identity.</param>
    /// <param name="flags">What it looks like and does.</param>
    public static bool Begin(string name, GuiWindowFlags flags = GuiWindowFlags.None)
    {
        BeginCore(name, Hash(name, 0), flags, GuiWindowKind.Normal);
        return true;
    }

    private static GuiWindow BeginCore(string name, uint id, GuiWindowFlags flags, GuiWindowKind kind)
    {
        if (!_windows.TryGetValue(id, out var window)) _windows[id] = window = new GuiWindow(id, name, NewDrawList());
        var parent = _stack.Count > 0 ? _stack[^1] : null;
        window.Appearing = window.LastFrame < _frame - 1;
        if (window.Appearing)
        {
            window.AppearFrames = 0;
            window.Scroll = Vector2.Zero;
            window.ContentSize = window.ScrollMax = Vector2.Zero;
            window.SizeUsed = window.AutoFit = Vector2.Zero;
            window.Size = (flags & GuiWindowFlags.AlwaysAutoResize) != 0 ? Vector2.Zero : window.Size;
        }

        window.LastFrame = _frame;
        window.Kind = kind;
        window.Flags = flags;
        window.Parent = kind == GuiWindowKind.Child ? parent : null;
        window.Begun = true;
        window.Hidden = false;
        window.Table = null;
        window.Ids.Clear();
        window.Ids.Add(window.Id);
        window.WrapPositions.Clear();
        var autoFit = (flags & GuiWindowFlags.AlwaysAutoResize) != 0;
        var hasTitle = (flags & GuiWindowFlags.NoTitleBar) == 0 && kind is GuiWindowKind.Normal or GuiWindowKind.Modal;
        window.TitleBarHeight = hasTitle ? GetFrameHeight() : 0;
        window.Padding = _style.WindowPadding;
        (window.Rounding, window.BorderSize) = kind switch
        {
            GuiWindowKind.Child => (_style.ChildRounding, 0f),
            GuiWindowKind.Popup or GuiWindowKind.Tooltip => (_style.PopupRounding, _style.PopupBorderSize),
            _ => (_style.WindowRounding, _style.WindowBorderSize),
        };

        // What the program asked for the next window.
        if (_nextWindowPos is { } wanted && (_nextWindowCond == GuiCond.Always || window.Appearing))
        {
            if (_nextWindowPivot != Vector2.Zero)
            {
                window.ApplyAnchor = true;
                (window.Anchor, window.Pivot, window.AppearFrames) = (wanted, _nextWindowPivot, 0);
            }
            else
            {
                window.ApplyAnchor = false;
                window.Pos = wanted;
            }
        }

        if (_nextWindowSize is { } size) window.Size = size;
        window.ContentSizeExplicit = _nextContentSize ?? Vector2.Zero;
        (window.SizeMin, window.SizeMax) = _nextSizeConstraint is { } constraint
            ? constraint
            : (Vector2.Zero, new Vector2(float.MaxValue));
        (_nextWindowPos, _nextWindowSize, _nextContentSize, _nextSizeConstraint) = (null, null, null, null);

        if (autoFit)
        {
            // Sized from what it held last frame. It is not drawn until that is known.
            window.Size = Vector2.Clamp(window.AutoFit, window.SizeMin, window.SizeMax);
            window.Hidden = window.AutoFit == Vector2.Zero;
        }

        if (window.ApplyAnchor && window.AppearFrames <= 1)
            window.Pos = window.Anchor - window.Size * window.Pivot;
        if (kind is GuiWindowKind.Popup or GuiWindowKind.Modal or GuiWindowKind.Tooltip)
        {
            window.Pos = new Vector2(
                Math.Clamp(window.Pos.X, 0, Math.Max(0, _io.DisplaySize.X - window.Size.X)),
                Math.Clamp(window.Pos.Y, 0, Math.Max(0, _io.DisplaySize.Y - window.Size.Y)));
        }

        window.AppearFrames++;
        window.SizeUsed = window.Size;
        if (kind == GuiWindowKind.Child) window.Parent?.Children.Add(window);
        else _order.Add(window);

        SetupContent(window);
        BeginDraw(window);
        _lastStack.Add(_last);
        _stack.Add(window);
        return window;
    }

    // Decides which scroll bars there are and where the content goes, from how big the content was last frame.
    private static void SetupContent(GuiWindow window)
    {
        var title = window.TitleBarHeight;
        var bar = _style.ScrollbarSize;
        var noBars = (window.Flags & GuiWindowFlags.NoScrollbar) != 0;
        var contentX = window.ContentSizeExplicit.X != 0 ? window.ContentSizeExplicit.X : window.ContentSize.X;
        var contentY = window.ContentSizeExplicit.Y != 0 ? window.ContentSizeExplicit.Y : window.ContentSize.Y;
        var pad = window.Padding;
        var width = window.Size.X;
        var height = window.Size.Y - title;
        var horizontal = !noBars && (window.Flags & GuiWindowFlags.HorizontalScrollbar) != 0;
        var vertical = !noBars && contentY + pad.Y * 2 > height;
        var across = horizontal && contentX + pad.X * 2 > width - (vertical ? bar : 0);
        if (across && !vertical) vertical = !noBars && contentY + pad.Y * 2 > height - bar;
        window.ScrollbarY = vertical;
        window.ScrollbarX = across;
        var innerW = width - (vertical ? bar : 0);
        var innerH = height - (across ? bar : 0);
        window.Inner = new Vector4(window.Pos.X, window.Pos.Y + title, window.Pos.X + innerW, window.Pos.Y + title + innerH);
        window.ScrollMax = new Vector2(
            Math.Max(0, contentX + pad.X * 2 - innerW), Math.Max(0, contentY + pad.Y * 2 - innerH));

        // The wheel moves the window it is over by a couple of lines.
        if (_wheel != 0 && _wheelWindow == window)
        {
            var step = MathF.Truncate(Math.Min(2 * _fontSize, innerH * 0.67f));
            window.Scroll.Y -= _wheel * step;
            _wheel = 0;
        }

        window.Scroll = Vector2.Clamp(window.Scroll, Vector2.Zero, window.ScrollMax);
        window.Scroll = new Vector2(MathF.Round(window.Scroll.X), MathF.Round(window.Scroll.Y));
        window.IndentX = pad.X - window.Scroll.X;
        window.ColumnsOffsetX = 0;
        window.CursorStartPos = new Vector2(window.Pos.X + pad.X - window.Scroll.X, window.Pos.Y + title + pad.Y - window.Scroll.Y);
        window.CursorPos = window.CursorStartPos;
        window.CursorMaxPos = window.CursorStartPos;
        window.PrevLineSize = window.CurrLineSize = Vector2.Zero;
        window.PrevLineTextBaseOffset = window.CurrLineTextBaseOffset = 0;
        window.IsSameLine = window.IsSetPos = false;
        window.WorkMinX = window.CursorStartPos.X;
        window.WorkMaxX = window.ContentSizeExplicit.X != 0
            ? window.WorkMinX + window.ContentSizeExplicit.X
            : window.Inner.Z - pad.X;
        window.ItemWidth = MathF.Truncate(window.Size.X * 0.65f);
    }

    // Draws what is behind everything in the window, and limits drawing to inside it.
    private static void BeginDraw(GuiWindow window)
    {
        var draw = window.Draw;
        if (window.Kind != GuiWindowKind.Child)
        {
            draw.Reset();
            draw.PixelsPerUnit = _io.PixelsPerUnit;
            draw.Fringe = 1 / _io.PixelsPerUnit;
        }
        else
        {
            // A child is drawn into the list of its parent.
        }

        var target = window.Kind == GuiWindowKind.Child ? window.Parent!.Draw : draw;
        var rect = window.Rect;
        var min = new Vector2(rect.X, rect.Y);
        var max = new Vector2(rect.Z, rect.W);
        var corners = window.TitleBarHeight > 0 ? Corners.Bottom : Corners.All;
        var background = window.Kind switch
        {
            GuiWindowKind.Child => GuiCol.ChildBg,
            GuiWindowKind.Popup or GuiWindowKind.Modal or GuiWindowKind.Tooltip => GuiCol.PopupBg,
            _ => GuiCol.WindowBg,
        };
        if (window.Kind == GuiWindowKind.Child) target.PushClipRect(min, max, intersect: true);
        else target.PushClipRect(min, max);
        if ((window.Flags & GuiWindowFlags.NoBackground) == 0)
            target.AddRectFilled(min + new Vector2(0, window.TitleBarHeight), max, GetColorU32(background), window.Rounding, corners);
        if (window.TitleBarHeight > 0)
        {
            var active = window.Kind == GuiWindowKind.Modal;
            var bar = max with { Y = min.Y + window.TitleBarHeight };
            target.AddRectFilled(min, bar, GetColorU32(active ? GuiCol.TitleBgActive : GuiCol.TitleBg), window.Rounding, Corners.Top);
            target.AddText(GetFont(), _fontSize, min + new Vector2(_style.FramePadding.X, _style.FramePadding.Y),
                GetColorU32(GuiCol.Text), window.Name);
            if (_style.FrameBorderSize > 0)
                target.AddLine(new Vector2(min.X + window.BorderSize, bar.Y - 1), new Vector2(max.X - window.BorderSize, bar.Y - 1),
                    GetColorU32(GuiCol.Border), _style.FrameBorderSize);
        }

        target.PopClipRect();
        target.PushClipRect(new Vector2(window.Inner.X, window.Inner.Y), new Vector2(window.Inner.Z, window.Inner.W), window.Kind == GuiWindowKind.Child);
        window.Clip = target.ClipRect;
    }

    /// <summary>Ends a window started by <see cref="Begin"/>.</summary>
    public static void End()
    {
        var window = Current;
        EndCore(window);
    }

    private static void EndCore(GuiWindow window)
    {
        if (window.Table is not null) throw new InvalidOperationException("A table was not ended.");
        var target = window.Kind == GuiWindowKind.Child ? window.Parent!.Draw : window.Draw;
        var pad = window.Padding;
        var explicitSize = window.ContentSizeExplicit;
        window.ContentSize = new Vector2(
            explicitSize.X != 0 ? explicitSize.X : window.CursorMaxPos.X - window.CursorStartPos.X,
            explicitSize.Y != 0 ? explicitSize.Y : window.CursorMaxPos.Y - window.CursorStartPos.Y);
        target.PopClipRect();

        // Sized to its content: the size takes effect next frame, and the window stays hidden until it is the right size.
        if ((window.Flags & GuiWindowFlags.AlwaysAutoResize) != 0)
        {
            var fit = window.ContentSize + pad * 2 + new Vector2(0, window.TitleBarHeight);
            if (window.ScrollbarY) fit.X += _style.ScrollbarSize;
            fit = Vector2.Max(fit, _style.WindowMinSize);
            fit = Vector2.Clamp(fit, window.SizeMin, window.SizeMax);
            fit = Vector2.Min(fit, _io.DisplaySize);
            if (Vector2.DistanceSquared(fit, window.SizeUsed) > 0.25f || window.AutoFit == Vector2.Zero)
            {
                window.AutoFit = fit;
                window.Hidden = true;
            }
        }

        if (!window.Hidden) DrawScrollbars(window, target);
        if (!window.Hidden && window.Kind != GuiWindowKind.Child && window.BorderSize > 0)
        {
            var r = window.Rect;
            target.AddRect(new Vector2(r.X, r.Y), new Vector2(r.Z, r.W), GetColorU32(GuiCol.Border), window.Rounding, window.BorderSize);
        }

        if (window.Kind == GuiWindowKind.Tooltip && window.AppearFrames <= 1) window.Hidden = true;
        _stack.RemoveAt(_stack.Count - 1);
        _last = _lastStack[^1];
        _lastStack.RemoveAt(_lastStack.Count - 1);
    }

    // ---- Child windows ----

    /// <summary>Starts a window inside the window being filled, which scrolls by itself.</summary>
    /// <param name="id">The child's name, which is also its identity.</param>
    /// <param name="size">The size, where a size below zero is that much less than the room there is.</param>
    /// <param name="bordered">Whether it has a border.</param>
    public static bool BeginChild(string id, Vector2 size, bool bordered)
    {
        var parent = Current;
        var childId = Hash("child/" + id, parent.IdTop);
        var avail = ContentRegionAvail(parent);
        if (size.X <= 0) size.X += avail.X;
        if (size.Y <= 0) size.Y += avail.Y;
        var pos = parent.CursorPos;
        _nextWindowPos = pos;
        _nextWindowSize = size;
        _nextWindowCond = GuiCond.Always;
        _nextWindowPivot = Vector2.Zero;
        var flags = GuiWindowFlags.NoTitleBar;
        // A border is drawn on top of the background by this class, after the content.
        var child = BeginCore(id, childId, flags, GuiWindowKind.Child);
        child.BorderSize = bordered ? _style.ChildBorderSize : 0;
        if (!bordered) child.Padding = Vector2.Zero;
        return true;
    }

    /// <summary>Ends a window started by <see cref="BeginChild"/>.</summary>
    public static void EndChild()
    {
        var child = Current;
        var parent = child.Parent!;
        var rect = child.Rect;
        EndCore(child);
        var target = parent.Draw;
        if (child.BorderSize > 0)
            target.AddRect(new Vector2(rect.X, rect.Y), new Vector2(rect.Z, rect.W), GetColorU32(GuiCol.Border), child.Rounding, child.BorderSize);
        // After it, the next item of the parent goes below it.
        ItemSize(parent, new Vector2(rect.Z - rect.X, rect.W - rect.Y));
        _last = new LastItem
        {
            Id = child.Id,
            Rect = rect,
            Clip = parent.Draw.ClipRect,
            Window = parent,
            IsChild = true,
        };
    }

    // ---- Scroll bars ----

    private static void DrawScrollbars(GuiWindow window, DrawList draw)
    {
        var bar = _style.ScrollbarSize;
        if (window.ScrollbarY)
        {
            var track = new Vector4(window.Pos.X + window.Size.X - bar, window.Inner.Y, window.Pos.X + window.Size.X, window.Inner.W);
            window.Scroll.Y = ScrollbarEx(window, draw, track, vertical: true, window.Scroll.Y, window.Inner.W - window.Inner.Y,
                window.ContentSize.Y + window.Padding.Y * 2, Hash("#scrolly", window.Id));
        }

        if (window.ScrollbarX)
        {
            var track = new Vector4(window.Inner.X, window.Inner.W, window.Inner.Z, window.Inner.W + bar);
            window.Scroll.X = ScrollbarEx(window, draw, track, vertical: false, window.Scroll.X, window.Inner.Z - window.Inner.X,
                (window.ContentSizeExplicit.X != 0 ? window.ContentSizeExplicit.X : window.ContentSize.X) + window.Padding.X * 2,
                Hash("#scrollx", window.Id));
        }
    }

    private static float ScrollbarEx(GuiWindow window, DrawList draw, Vector4 track, bool vertical, float scroll, float view, float content, uint id)
    {
        var min = new Vector2(track.X, track.Y);
        var max = new Vector2(track.Z, track.W);
        var length = vertical ? track.W - track.Y : track.Z - track.X;
        var padding = 2f;
        var usable = length - padding * 2;
        var grabLength = Math.Clamp(usable * Math.Min(1, view / Math.Max(content, 1)), _style.GrabMinSize, usable);
        var scrollMax = Math.Max(1, content - view);
        var travel = usable - grabLength;

        // Dragging the grab moves the content by the same share of its length.
        var hovered = ItemHoverableRect(window, track, id);
        if (hovered && _mouseClicked && _activeId == 0)
        {
            SetActiveId(id, window);
            _activeFromMouse = true;
            var mouse = vertical ? _io.MousePos.Y : _io.MousePos.X;
            var start = (vertical ? track.Y : track.X) + padding + travel * (scroll / scrollMax);
            // Pressing on the grab keeps the point under the pointer. Pressing on the track centres the grab there.
            _scrollGrabOffset = mouse >= start && mouse <= start + grabLength ? mouse - start : grabLength / 2;
        }

        if (_activeId == id)
        {
            _activeIdAlive = true;
            if (!_mouseDown) ClearActiveId();
            else if (travel > 0)
            {
                var mouse = vertical ? _io.MousePos.Y : _io.MousePos.X;
                var from = (vertical ? track.Y : track.X) + padding + _scrollGrabOffset;
                scroll = Math.Clamp((mouse - from) / travel, 0, 1) * scrollMax;
            }
        }

        var grabStart = (vertical ? track.Y : track.X) + padding + (travel > 0 ? travel * (scroll / scrollMax) : 0);
        draw.PushClipRect(min, max);
        draw.AddRectFilled(min, max, GetColorU32(GuiCol.ScrollbarBg), window.Rounding, vertical ? Corners.TopRight | Corners.BottomRight : Corners.BottomLeft | Corners.BottomRight);
        var colour = _activeId == id ? GuiCol.ScrollbarGrabActive : hovered ? GuiCol.ScrollbarGrabHovered : GuiCol.ScrollbarGrab;
        var (grabMin, grabMax) = vertical
            ? (new Vector2(track.X + padding, grabStart), new Vector2(track.Z - padding, grabStart + grabLength))
            : (new Vector2(grabStart, track.Y + padding), new Vector2(grabStart + grabLength, track.W - padding));
        draw.AddRectFilled(grabMin, grabMax, GetColorU32(colour), _style.ScrollbarRounding);
        draw.PopClipRect();
        return scroll;
    }

    private static float _scrollGrabOffset;

    private static bool ItemHoverableRect(GuiWindow window, Vector4 rect, uint id)
    {
        if (_hoveredWindow != window || !Contains(rect, _io.MousePos)) return false;
        if (_activeId != 0 && _activeId != id) return false;
        return _disabled == 0;
    }

    // ---- Item layout ----

    private static Vector2 ContentRegionAvail(GuiWindow window) =>
        new(window.WorkMaxX - window.CursorPos.X, window.Inner.W - window.CursorPos.Y);

    /// <summary>The room left to the right of the cursor and below it.</summary>
    public static Vector2 GetContentRegionAvail() => ContentRegionAvail(Current);

    /// <summary>The cursor's place, from the top left of the window's content.</summary>
    public static Vector2 GetCursorPos()
    {
        var window = Current;
        return window.CursorPos - window.Pos + window.Scroll;
    }

    /// <summary>The cursor's distance from the left of the window.</summary>
    public static float GetCursorPosX() => GetCursorPos().X;

    /// <summary>The cursor's distance from the top of the window.</summary>
    public static float GetCursorPosY() => GetCursorPos().Y;

    /// <summary>Moves the cursor to a place counted from the top left of the window.</summary>
    public static void SetCursorPos(Vector2 pos)
    {
        var window = Current;
        window.CursorPos = window.Pos - window.Scroll + pos;
        window.CursorMaxPos = Vector2.Max(window.CursorMaxPos, window.CursorPos);
        window.IsSetPos = true;
    }

    /// <summary>Moves the cursor across.</summary>
    public static void SetCursorPosX(float x) => SetCursorPos(new Vector2(x, GetCursorPosY()));

    /// <summary>Moves the cursor down.</summary>
    public static void SetCursorPosY(float y) => SetCursorPos(new Vector2(GetCursorPosX(), y));

    /// <summary>The cursor's place on the screen.</summary>
    public static Vector2 GetCursorScreenPos() => Current.CursorPos;

    /// <summary>Makes the next item as wide as this. Below zero is that much short of the right edge.</summary>
    public static void SetNextItemWidth(float width) => _nextItemWidth = width;

    private static float CalcItemWidth(GuiWindow window)
    {
        var width = _nextItemWidth ?? window.ItemWidth;
        if (width < 0) width = Math.Max(1, window.WorkMaxX - window.CursorPos.X + width);
        return MathF.Truncate(width);
    }

    /// <summary>Puts the next item on the same line as the last, to its right.</summary>
    /// <param name="offsetFromStartX">Where it goes, from the left of the window, or 0 for just after the last item.</param>
    /// <param name="spacing">The gap, or below zero for the usual one.</param>
    public static void SameLine(float offsetFromStartX = 0, float spacing = -1)
    {
        var window = Current;
        if (offsetFromStartX != 0)
        {
            if (spacing < 0) spacing = 0;
            window.CursorPos = new Vector2(
                window.Pos.X - window.Scroll.X + offsetFromStartX + spacing + window.ColumnsOffsetX, window.CursorPosPrevLine.Y);
        }
        else
        {
            if (spacing < 0) spacing = _style.ItemSpacing.X;
            window.CursorPos = new Vector2(window.CursorPosPrevLine.X + spacing, window.CursorPosPrevLine.Y);
        }

        window.CurrLineSize = window.PrevLineSize;
        window.CurrLineTextBaseOffset = window.PrevLineTextBaseOffset;
        window.IsSameLine = true;
    }

    /// <summary>Starts a new line, even when nothing is on this one.</summary>
    public static void NewLine()
    {
        var window = Current;
        if (window.CurrLineSize.Y > 0)
        {
            ItemSize(window, Vector2.Zero);
            return;
        }

        var backup = window.CurrLineSize.Y;
        window.CurrLineSize.Y = GetTextLineHeight();
        ItemSize(window, Vector2.Zero);
        window.CurrLineSize.Y = backup;
    }

    /// <summary>Leaves a gap the height of the space between items.</summary>
    public static void Spacing() => ItemSize(Current, Vector2.Zero);

    /// <summary>An item of a size that draws nothing.</summary>
    public static void Dummy(Vector2 size)
    {
        var window = Current;
        var bb = new Vector4(window.CursorPos.X, window.CursorPos.Y, window.CursorPos.X + size.X, window.CursorPos.Y + size.Y);
        ItemSize(window, size);
        ItemAdd(window, bb, 0);
    }

    /// <summary>Lowers the next text on the line so that it lines up with the text of a button on the same line.</summary>
    public static void AlignTextToFramePadding()
    {
        var window = Current;
        window.CurrLineSize.Y = Math.Max(window.CurrLineSize.Y, _fontSize + _style.FramePadding.Y * 2);
        window.CurrLineTextBaseOffset = Math.Max(window.CurrLineTextBaseOffset, _style.FramePadding.Y);
    }

    // Moves the cursor past an item of this size. The line is as tall as the tallest item on it.
    private static void ItemSize(GuiWindow window, Vector2 size, float textBaselineY = -1)
    {
        var offsetToMatchBaseline = textBaselineY >= 0 ? Math.Max(0, window.CurrLineTextBaseOffset - textBaselineY) : 0;
        var lineY1 = window.IsSameLine ? window.CursorPosPrevLine.Y : window.CursorPos.Y;
        var lineHeight = Math.Max(window.CurrLineSize.Y, window.CursorPos.Y - lineY1 + size.Y + offsetToMatchBaseline);
        window.CursorPosPrevLine = new Vector2(window.CursorPos.X + size.X, lineY1);
        window.CursorPos = new Vector2(
            MathF.Truncate(window.Pos.X + window.IndentX + window.ColumnsOffsetX),
            MathF.Truncate(lineY1 + lineHeight + _style.ItemSpacing.Y));
        window.CursorMaxPos = new Vector2(
            Math.Max(window.CursorMaxPos.X, window.CursorPosPrevLine.X),
            Math.Max(window.CursorMaxPos.Y, window.CursorPos.Y - _style.ItemSpacing.Y));
        window.PrevLineSize = new Vector2(window.PrevLineSize.X, lineHeight);
        window.CurrLineSize.Y = 0;
        window.PrevLineTextBaseOffset = Math.Max(window.CurrLineTextBaseOffset, textBaselineY);
        window.CurrLineTextBaseOffset = 0;
        window.IsSameLine = window.IsSetPos = false;
    }

    // Records an item that has been laid out. Returns false when it cannot be seen, so that nothing needs drawing.
    private static bool ItemAdd(GuiWindow window, Vector4 bb, uint id)
    {
        _nextItemWidth = null;
        var clip = window.Draw.ClipRect;
        _last = new LastItem { Id = id, Rect = bb, Clip = clip, Window = window, Disabled = _disabled > 0 };
        if (id != 0 && id == _activeId) _activeIdAlive = true;
        if (id != 0) NavRegister(window, id, bb);
        return bb.Z > clip.X && bb.X < clip.Z && bb.W > clip.Y && bb.Y < clip.W;
    }

    private static Vector4 Rect(Vector2 min, Vector2 max) => new(min.X, min.Y, max.X, max.Y);

    // ---- Item state ----

    private static void SetActiveId(uint id, GuiWindow? window)
    {
        if (_activeId != id)
        {
            _activeIdJustActivated = true;
            _activeEdited = false;
            _activeFromMouse = false;
        }

        _activeId = id;
        _activeWindow = window;
        if (id != 0) _activeIdAlive = true;
    }

    private static void ClearActiveId() => SetActiveId(0, null);

    private static void MarkItemEdited(uint id)
    {
        if (_activeId == id) _activeEdited = true;
    }

    // Whether the pointer is over an item that nothing else has taken, for the item with this identifier.
    private static bool ItemHoverable(GuiWindow window, Vector4 bb, uint id, bool allowWhenDisabled = false)
    {
        if (!Contains(bb, _io.MousePos) || !Contains(window.Draw.ClipRect, _io.MousePos)) return false;
        if (_hoveredWindow != window) return false;
        if (_activeId != 0 && _activeId != id) return false;
        if (_disabled > 0 && !allowWhenDisabled) return false;
        if (id != 0) _hoveredId = id;
        return true;
    }

    [Flags]
    private enum PressFlags
    {
        None = 0,
        OnClick = 1,
    }

    // The mouse behavior of a button: pressed when let go over it, or when clicked if asked.
    private static bool ButtonBehavior(GuiWindow window, Vector4 bb, uint id, out bool hovered, out bool held, PressFlags flags = PressFlags.None)
    {
        hovered = ItemHoverable(window, bb, id);
        held = false;
        var pressed = false;
        if (_disabled > 0) return false;
        if (hovered && _mouseClicked && _activeId == 0)
        {
            SetActiveId(id, window);
            _activeFromMouse = true;
            NavSet(id);
            if ((flags & PressFlags.OnClick) != 0) pressed = true;
        }

        if (_activeId == id && _activeFromMouse)
        {
            _activeIdAlive = true;
            if (_mouseDown) held = true;
            else
            {
                if (hovered && (flags & PressFlags.OnClick) == 0) pressed = true;
                ClearActiveId();
            }
        }

        if (NavActivated(id)) pressed = true;
        return pressed;
    }

    /// <summary>Whether the pointer is over the item just drawn and nothing else has taken it.</summary>
    public static bool IsItemHovered(GuiHoveredFlags flags = GuiHoveredFlags.None)
    {
        var item = _last;
        if (item.Window is null) return false;
        var window = item.Window;
        var hoveredWindow = _hoveredWindow;
        if (hoveredWindow != window && !(item.IsChild && hoveredWindow is not null && hoveredWindow.Id == item.Id)) return false;
        if (!Contains(item.Rect, _io.MousePos) || !Contains(item.Clip, _io.MousePos)) return false;
        if (_activeId != 0 && _activeId != item.Id) return false;
        if (item.Disabled && (flags & GuiHoveredFlags.AllowWhenDisabled) == 0) return false;
        if ((flags & GuiHoveredFlags.ForTooltip) == 0) return true;

        // A tooltip waits until the pointer has rested on the same item for a moment.
        var id = item.Id != 0 ? item.Id : Hash(BitConverter.SingleToInt32Bits(item.Rect.X).ToString() + BitConverter.SingleToInt32Bits(item.Rect.Y), window.Id);
        if (_hoverDelayId != id)
        {
            _hoverDelayId = id;
            _hoverDelayTimer = 0;
        }

        _hoverDelayClear = 0;
        return _hoverDelayTimer >= 0.15f && _stationary >= 0.15f;
    }

    /// <summary>Whether the item just drawn is being held with the mouse.</summary>
    public static bool IsItemActive() => _last.Id != 0 && _activeId == _last.Id;

    /// <summary>Whether the item just drawn started to be held this frame.</summary>
    public static bool IsItemActivated() => _last.Id != 0 && _activeId == _last.Id && _activeIdJustActivated;

    /// <summary>Whether the item just drawn stopped being held this frame.</summary>
    public static bool IsItemDeactivated() => _last.Id != 0 && _activeIdPrevious == _last.Id && _activeId != _last.Id;

    /// <summary>Whether the item just drawn stopped being held this frame, after it was changed.</summary>
    public static bool IsItemDeactivatedAfterEdit() => IsItemDeactivated() && _activeEditedPrevious;

    /// <summary>Whether the left button went down on the item just drawn this frame.</summary>
    public static bool IsItemClicked() => _mouseClicked && IsItemHovered();

    /// <summary>The top left corner of the item just drawn.</summary>
    public static Vector2 GetItemRectMin() => new(_last.Rect.X, _last.Rect.Y);

    /// <summary>The bottom right corner of the item just drawn.</summary>
    public static Vector2 GetItemRectMax() => new(_last.Rect.Z, _last.Rect.W);

    /// <summary>Whether the first frame of the window being filled.</summary>
    public static bool IsWindowAppearing() => Current.Appearing;

    /// <summary>The draw list of the window being filled.</summary>
    public static DrawList GetWindowDrawList() => Current.Draw;

    // ---- Text wrap ----

    /// <summary>Wraps text at this distance from the left of the window until <see cref="PopTextWrapPos"/>. Zero wraps at the right edge.</summary>
    public static void PushTextWrapPos(float x = 0) => Current.WrapPositions.Add(x);

    /// <summary>Ends the last <see cref="PushTextWrapPos"/>.</summary>
    public static void PopTextWrapPos() => Current.WrapPositions.RemoveAt(Current.WrapPositions.Count - 1);

    private static float WrapWidthFor(GuiWindow window, Vector2 pos)
    {
        var wrap = window.WrapPositions.Count > 0 ? window.WrapPositions[^1] : -1;
        if (wrap < 0) return -1;
        var x = wrap == 0 ? window.WorkMaxX : window.Pos.X + wrap - window.Scroll.X;
        return Math.Max(x - pos.X, 0.00001f);
    }
}

