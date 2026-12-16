using System.Numerics;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework.Input;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.MonoGame;
using SHVLCHCK.Soundtrack.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The editor window: generate a theme, play it, switch game states and export.</summary>
internal sealed class EditorGame : Xna.Game
{
    private static readonly GameState[] States = [GameState.Exploration, GameState.Combat, GameState.LowHealth];
    private static readonly (ImGuiKey Key, Keys Source)[] EditKeys =
    [
        (ImGuiKey.Backspace, Keys.Back), (ImGuiKey.Delete, Keys.Delete), (ImGuiKey.Enter, Keys.Enter),
        (ImGuiKey.LeftArrow, Keys.Left), (ImGuiKey.RightArrow, Keys.Right), (ImGuiKey.Tab, Keys.Tab),
        (ImGuiKey.Escape, Keys.Escape), (ImGuiKey.A, Keys.A), (ImGuiKey.ModCtrl, Keys.LeftControl),
    ];

    private readonly EditorModel _model = new();
    private readonly string? _smokeScreenshot;
    private ImGuiRenderer _renderer = null!;
    private SoundtrackOutput? _output;
    private Vector2 _combatButton;
    private int _seed = 1, _wheel, _frame;

    /// <param name="smokeScreenshot">
    /// When given, the editor plays, clicks Combat by itself, saves a screenshot to this path and exits.
    /// </param>
    public EditorGame(string? smokeScreenshot = null)
    {
        _smokeScreenshot = smokeScreenshot;
        _ = new Xna.GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1100, PreferredBackBufferHeight = 640 };
        Window.Title = "SHVLCHCK Soundtrack Engine";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
    }

    protected override unsafe void LoadContent()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.IniFilename = null;
        io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset | ImGuiBackendFlags.RendererHasTextures;
        io.Fonts.AddFontFromFileTTF(Path.Combine(AppContext.BaseDirectory, "Assets", "Inter.ttf"), 17);
        Theme.Apply();
        Window.TextInput += (_, e) => { if (!char.IsControl(e.Character)) ImGui.GetIO().AddInputCharacter(e.Character); };
        _renderer = new ImGuiRenderer(GraphicsDevice);
        _output = new SoundtrackOutput(_model.Player.Render);
    }

    protected override void Update(Xna.GameTime gameTime)
    {
        _output?.Update();
        base.Update(gameTime);
    }

    protected override void Draw(Xna.GameTime gameTime)
    {
        var width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        var height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var io = ImGui.GetIO();
        io.DisplaySize = new Vector2(width, height);
        io.DeltaTime = Math.Max((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240);
        ReadInput(io);

        ImGui.NewFrame();
        Layout(width, height);
        ImGui.Render();

        GraphicsDevice.Clear(new Xna.Color(12, 12, 16));
        _renderer.Render(ImGui.GetDrawData(), width, height);

        _frame++;
        if (_smokeScreenshot is not null && _frame == 240) FinishSmokeRun(width, height);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _output?.Dispose();
        _output = null;
    }

    private void ReadInput(ImGuiIOPtr io)
    {
        var mouse = Mouse.GetState();
        var keyboard = Keyboard.GetState();
        var position = new Vector2(mouse.X, mouse.Y);
        var pressed = IsActive && mouse.LeftButton == ButtonState.Pressed;

        if (_smokeScreenshot is not null)
        {
            if (_frame == 10) _model.Play();
            position = _combatButton;
            pressed = _frame is >= 30 and < 34;
        }

        io.AddMousePosEvent(position.X, position.Y);
        io.AddMouseButtonEvent(0, pressed);
        io.AddMouseWheelEvent(0, (mouse.ScrollWheelValue - _wheel) / 120f);
        _wheel = mouse.ScrollWheelValue;
        foreach (var (key, source) in EditKeys) io.AddKeyEvent(key, IsActive && keyboard.IsKeyDown(source));
    }

    private void Layout(int width, int height)
    {
        var status = _model.Player.Status;
        ImGui.SetNextWindowPos(Vector2.Zero);
        ImGui.SetNextWindowSize(new Vector2(width, height));
        ImGui.Begin("editor", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove);
        if (ImGui.BeginTable("columns", 2, ImGuiTableFlags.SizingStretchSame))
        {
            ImGui.TableNextColumn();
            SongPanel(status);
            ImGui.TableNextColumn();
            StatePanel(status);
            ImGui.EndTable();
        }

        ImGui.Spacing();
        ImGui.Separator();
        if (_model.Message.Length > 0) ImGui.TextWrapped(_model.Message);
        if (_output?.FallbackReason is { } reason) ImGui.TextWrapped($"Using fallback audio output: {reason}");
        if (_output?.Error is { } error) ImGui.TextWrapped($"Audio stopped: {error.Message}");
        ImGui.TextDisabled("Ownership");
        ImGui.TextWrapped(Ownership.Notice);
        ImGui.End();
    }

    private void SongPanel(PlayerStatus status)
    {
        ImGui.SeparatorText("Song");
        ImGui.SetNextItemWidth(220);
        if (ImGui.InputInt("Seed", ref _seed)) _seed = Math.Max(0, _seed);
        if (ImGui.Button("Generate")) _model.Generate((ulong)_seed);
        ImGui.SameLine();
        if (ImGui.Button("Random seed"))
        {
            _seed = Random.Shared.Next(1_000_000);
            _model.Generate((ulong)_seed);
        }

        var song = _model.Song;
        string[] notes = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];
        ImGui.Text($"Seed {song.Seed}: {notes[song.Tonic]} {song.Mode}, composed at {song.Bpm} BPM");

        ImGui.Spacing();
        if (ImGui.Button(status.Playing ? "Restart" : "Play", new Vector2(120, 0))) _model.Play();
        ImGui.SameLine();
        if (ImGui.Button("Stop", new Vector2(120, 0))) _model.Stop();
        ImGui.Text(!status.Playing ? "Stopped"
            : $"{(status.InIntro ? "Intro" : "Loop")}, bar {status.Bar}, beat {status.Beat}");

        ImGui.Spacing();
        var tempo = _model.Tempo;
        if (ImGui.SliderInt("Tempo", ref tempo, 60, 200, "%d BPM")) _model.SetTempo(tempo);
        var octave = _model.Octave;
        if (ImGui.SliderInt("Octave", ref octave, -2, 2)) _model.SetOctave(octave);

        ImGui.Spacing();
        if (ImGui.Button("Export WAV")) _model.Export();
    }

    private void StatePanel(PlayerStatus status)
    {
        ImGui.SeparatorText("Game state");
        foreach (var state in States)
        {
            var current = state.Name == status.State;
            if (current) ImGui.PushStyleColor(ImGuiCol.Button, Theme.Accent);
            if (ImGui.Button(char.ToUpperInvariant(state.Name[0]) + state.Name[1..], new Vector2(130, 40)))
                _model.SetState(state);
            if (current) ImGui.PopStyleColor();
            if (state == GameState.Combat)
                _combatButton = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
            ImGui.SameLine();
        }
        ImGui.NewLine();
        ImGui.Text(status.PendingState is { } pending ? $"Changing to {pending} on the next bar" : " ");

        var intensity = status.Intensity;
        if (ImGui.SliderFloat("Intensity", ref intensity, 0, 1, "%.2f")) _model.Player.SetIntensity(intensity);

        ImGui.SeparatorText("Layers");
        foreach (var role in Enum.GetValues<Role>())
        {
            ImGui.ProgressBar(status.LayerGains[(int)role], new Vector2(260, 0), "");
            ImGui.SameLine();
            ImGui.Text(role.ToString());
        }
    }

    private void FinishSmokeRun(int width, int height)
    {
        var pixels = new Xna.Color[width * height];
        GraphicsDevice.GetBackBufferData(pixels);
        using (var image = new Microsoft.Xna.Framework.Graphics.Texture2D(GraphicsDevice, width, height))
        {
            image.SetData(pixels);
            using var file = File.Create(_smokeScreenshot!);
            image.SaveAsPng(file, width, height);
        }

        var status = _model.Player.Status;
        Console.WriteLine($"state={status.State} playing={status.Playing} intro={status.InIntro} bar={status.Bar} " +
            $"fallback={_output?.FallbackReason ?? "none"} error={_output?.Error?.Message ?? "none"}");
        Exit();
    }
}
