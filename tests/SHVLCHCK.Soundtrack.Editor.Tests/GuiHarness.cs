// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

/// <summary>The interface keeps its state in one place, so the tests that use it run one at a time.</summary>
[CollectionDefinition("Gui", DisableParallelization = true)]
public sealed class GuiCollection;

/// <summary>Runs frames of the interface without a screen: the tests say where the pointer is and what is typed.</summary>
internal sealed class GuiHarness
{
    public const float Width = 800, Height = 600;

    public GuiHarness(float scale = 1)
    {
        Gui.CreateContext();
        GuiFont.Density = scale;
        Gui.GetStyle().WindowPadding = new Vector2(20, 16);
        Gui.GetStyle().FramePadding = new Vector2(12, 7);
        Gui.GetStyle().ItemSpacing = new Vector2(10, 10);
        Gui.GetStyle().FrameRounding = 4;
        Gui.AddFont(Resource("Roboto-Regular.ttf"), 17);
        Gui.GetIO().PixelsPerUnit = scale;
    }

    public static byte[] Resource(string name)
    {
        using var stream = typeof(EditorGame).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException(name);
        var data = new byte[stream.Length];
        stream.ReadExactly(data);
        return data;
    }

    public Vector2 Mouse { get; set; } = new(-100, -100);

    public bool Down { get; set; }

    public float Wheel { get; set; }

    public IReadOnlyList<DrawList> Lists { get; private set; } = [];

    /// <summary>Runs one frame: the layout is drawn inside one window that fills the display.</summary>
    public void Frame(Action layout, float seconds = 1f / 60, GuiWindowFlags flags = GuiWindowFlags.None)
    {
        var io = Gui.GetIO();
        io.DisplaySize = new Vector2(Width, Height);
        io.MousePos = Mouse;
        io.MouseDown = Down;
        io.MouseWheel += Wheel;
        Wheel = 0;
        io.DeltaTime = seconds;
        Gui.NewFrame();
        Gui.SetNextWindowPos(Vector2.Zero);
        Gui.SetNextWindowSize(new Vector2(Width, Height));
        Gui.Begin("test", GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoResize | GuiWindowFlags.NoMove | flags);
        layout();
        Gui.End();
        Lists = Gui.Render();
    }

    /// <summary>Runs several frames of the same layout.</summary>
    public void Frames(Action layout, int count, float seconds = 1f / 60)
    {
        for (var i = 0; i < count; i++) Frame(layout, seconds);
    }

    /// <summary>Moves to a point and presses and releases the left button, a frame for each.</summary>
    public void Click(Action layout, Vector2 at)
    {
        Mouse = at;
        Down = false;
        Frame(layout);
        Down = true;
        Frame(layout);
        Down = false;
        Frame(layout);
    }

    /// <summary>Holds a key down for one frame, then lets go.</summary>
    public void Press(Action layout, GuiKey key, params GuiKey[] with)
    {
        var io = Gui.GetIO();
        foreach (var held in with) io.SetKey(held, true);
        io.SetKey(key, true);
        Frame(layout);
        io.SetKey(key, false);
        foreach (var held in with) io.SetKey(held, false);
        Frame(layout);
    }

    public void Type(Action layout, string text)
    {
        foreach (var c in text) Gui.GetIO().AddInputCharacter(c);
        Frame(layout);
    }

    public static Vector2 Centre(Vector2 min, Vector2 max) => (min + max) / 2;
}
