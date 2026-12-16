using System.Numerics;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework.Graphics;
using Xna = Microsoft.Xna.Framework;

// Usage: UiSpike [font.ttf] [screenshot.png]
// With a screenshot path it scrolls the grid by itself, saves one frame and exits.
using var game = new UiSpikeGame(args.ElementAtOrDefault(0), args.ElementAtOrDefault(1));
game.Run();

internal sealed class UiSpikeGame : Xna.Game
{
    private const int Width = 1280, Height = 720;
    private readonly string? _font, _screenshot;
    private ImGuiRenderer _renderer = null!;
    private RenderTarget2D _target = null!;
    private SpriteBatch _sprites = null!;
    private bool _layoutBuilt;
    private float _energy = 0.6f, _tension = 0.3f, _brightness = 0.7f, _scrollX;
    private int _frame, _wheel;

    public UiSpikeGame(string? font, string? screenshot)
    {
        _font = font;
        _screenshot = screenshot;
        _ = new Xna.GraphicsDeviceManager(this) { PreferredBackBufferWidth = Width, PreferredBackBufferHeight = Height };
        IsMouseVisible = true;
    }

    protected override unsafe void LoadContent()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.IniFilename = null;
        io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset | ImGuiBackendFlags.RendererHasTextures;
        if (_font is not null) io.Fonts.AddFontFromFileTTF(_font, 17);
        Theme();
        _renderer = new ImGuiRenderer(GraphicsDevice);
        _target = new RenderTarget2D(GraphicsDevice, Width, Height);
        _sprites = new SpriteBatch(GraphicsDevice);
    }

    private static void Theme()
    {
        ImGui.StyleColorsDark();
        var style = ImGui.GetStyle();
        style.WindowRounding = style.FrameRounding = style.GrabRounding = style.TabRounding = 6;
        style.WindowPadding = new Vector2(14, 12);
        style.FramePadding = new Vector2(10, 6);
        style.ItemSpacing = new Vector2(10, 8);
        style.WindowBorderSize = 0;
        var accent = new Vector4(0.45f, 0.36f, 0.95f, 1);
        style.Colors[(int)ImGuiCol.WindowBg] = new Vector4(0.08f, 0.08f, 0.10f, 1);
        style.Colors[(int)ImGuiCol.FrameBg] = new Vector4(0.15f, 0.15f, 0.19f, 1);
        style.Colors[(int)ImGuiCol.Button] = accent * new Vector4(1, 1, 1, 0.55f);
        style.Colors[(int)ImGuiCol.ButtonHovered] = accent * new Vector4(1, 1, 1, 0.8f);
        style.Colors[(int)ImGuiCol.ButtonActive] = accent;
        style.Colors[(int)ImGuiCol.SliderGrab] = accent;
        style.Colors[(int)ImGuiCol.TitleBgActive] = new Vector4(0.12f, 0.12f, 0.16f, 1);
        style.Colors[(int)ImGuiCol.TabSelected] = accent * new Vector4(1, 1, 1, 0.5f);
    }

    protected override void Draw(Xna.GameTime gameTime)
    {
        var io = ImGui.GetIO();
        io.DisplaySize = new Vector2(Width, Height);
        io.DeltaTime = Math.Max((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240);
        var mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        io.AddMousePosEvent(mouse.X, mouse.Y);
        io.AddMouseButtonEvent(0, mouse.LeftButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed);
        io.AddMouseWheelEvent(0, (mouse.ScrollWheelValue - _wheel) / 120f);
        _wheel = mouse.ScrollWheelValue;
        // Scripted check: hover the grid and scroll sideways.
        if (_screenshot is not null && _frame is > 5 and < 15)
        {
            io.AddMousePosEvent(700, 300);
            io.AddMouseWheelEvent(-1, 0);
        }

        ImGui.NewFrame();
        Layout();
        ImGui.Render();

        GraphicsDevice.SetRenderTarget(_target);
        GraphicsDevice.Clear(new Xna.Color(12, 12, 16));
        _renderer.Render(ImGui.GetDrawData(), Width, Height);
        GraphicsDevice.SetRenderTarget(null);
        _sprites.Begin(blendState: BlendState.Opaque);
        _sprites.Draw(_target, Xna.Vector2.Zero, Xna.Color.White);
        _sprites.End();

        if (++_frame == 40 && _screenshot is not null)
        {
            using (var file = File.Create(_screenshot)) _target.SaveAsPng(file, Width, Height);
            Console.WriteLine($"ImGui {ImGui.GetVersionS()}, .NET {Environment.Version}, grid scrolled to x={_scrollX}");
            Exit();
        }
        base.Draw(gameTime);
    }

    private unsafe void Layout()
    {
        var dock = ImGui.DockSpaceOverViewport();
        if (!_layoutBuilt)
        {
            _layoutBuilt = true;
            uint left, centre, bottom;
            ImGuiP.DockBuilderRemoveNodeChildNodes(dock);
            ImGuiP.DockBuilderSplitNode(dock, ImGuiDir.Left, 0.22f, &left, &centre);
            ImGuiP.DockBuilderSplitNode(centre, ImGuiDir.Down, 0.28f, &bottom, &centre);
            ImGuiP.DockBuilderDockWindow("Song", left);
            ImGuiP.DockBuilderDockWindow("Piano roll", centre);
            ImGuiP.DockBuilderDockWindow("Mixer", bottom);
            ImGuiP.DockBuilderFinish(dock);
        }

        ImGui.Begin("Song");
        ImGui.Button("Generate");
        ImGui.SameLine();
        ImGui.Button("Play");
        ImGui.SliderFloat("Energy", ref _energy, 0, 1);
        ImGui.SliderFloat("Tension", ref _tension, 0, 1);
        ImGui.SliderFloat("Brightness", ref _brightness, 0, 1);
        ImGui.SeparatorText("Game state");
        ImGui.Button("Explore");
        ImGui.SameLine();
        ImGui.Button("Combat");
        ImGui.SameLine();
        ImGui.Button("Low health");
        ImGui.End();

        ImGui.Begin("Piano roll");
        NoteGrid();
        ImGui.End();

        ImGui.Begin("Mixer");
        foreach (var name in new[] { "Drums", "Bass", "Harmony", "Melody" })
        {
            var level = 0.75f;
            ImGui.SetNextItemWidth(420);
            ImGui.SliderFloat(name, ref level, 0, 1);
        }
        ImGui.End();
    }

    private void NoteGrid()
    {
        const float Step = 24, Row = 16;
        const int Steps = 512, Keys = 48;
        ImGui.BeginChild("grid", Vector2.Zero, ImGuiChildFlags.None, ImGuiWindowFlags.HorizontalScrollbar);
        var origin = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        for (var k = 0; k < Keys; k++)
        {
            var black = (k % 12) is 1 or 3 or 6 or 8 or 10;
            var y = origin.Y + (Keys - 1 - k) * Row;
            draw.AddRectFilled(new(origin.X, y), new(origin.X + Steps * Step, y + Row - 1), black ? 0xFF1D1A1Au : 0xFF282424u);
        }
        for (var s = 0; s <= Steps; s++)
            draw.AddLine(new(origin.X + s * Step, origin.Y), new(origin.X + s * Step, origin.Y + Keys * Row),
                s % 16 == 0 ? 0xFF808080u : 0xFF383434u);
        int[] pattern = [24, 28, 31, 36, 31, 28, 33, 29];
        for (var i = 0; i < Steps / 2; i++)
        {
            var min = new Vector2(origin.X + i * 2 * Step + 1, origin.Y + (Keys - 1 - pattern[i % 8]) * Row);
            draw.AddRectFilled(min, min + new Vector2(2 * Step - 3, Row - 1), 0xFFF25C73u, 3);
        }
        ImGui.Dummy(new Vector2(Steps * Step, Keys * Row));
        _scrollX = ImGui.GetScrollX();
        ImGui.EndChild();
    }
}
