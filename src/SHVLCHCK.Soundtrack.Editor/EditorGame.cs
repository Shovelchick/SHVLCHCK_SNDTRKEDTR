// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework.Input;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.MonoGame;
using SHVLCHCK.Soundtrack.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The editor window: generate a theme, play it, switch game states and export.</summary>
internal sealed partial class EditorGame : Xna.Game
{
    private static readonly GameState[] States = [GameState.Exploration, GameState.Combat, GameState.LowHealth];
    private static readonly (ImGuiKey Key, Keys Source)[] EditKeys =
    [
        (ImGuiKey.Backspace, Keys.Back), (ImGuiKey.Delete, Keys.Delete), (ImGuiKey.Enter, Keys.Enter),
        (ImGuiKey.LeftArrow, Keys.Left), (ImGuiKey.RightArrow, Keys.Right), (ImGuiKey.Tab, Keys.Tab),
        (ImGuiKey.Escape, Keys.Escape), (ImGuiKey.A, Keys.A), (ImGuiKey.Z, Keys.Z), (ImGuiKey.Y, Keys.Y),
        (ImGuiKey.UpArrow, Keys.Up), (ImGuiKey.DownArrow, Keys.Down), (ImGuiKey.Space, Keys.Space),
        (ImGuiKey.S, Keys.S), (ImGuiKey.F1, Keys.F1), (ImGuiKey.F2, Keys.F2), (ImGuiKey.F3, Keys.F3),
        (ImGuiKey.F5, Keys.F5), (ImGuiKey.F6, Keys.F6),
    ];

    private readonly EditorModel _model;
    private string _name = "my-theme";
    private string _soundFont = "";
    private int _tab, _wantedTab = -1;
    private Waveform? _waveform;
    private readonly List<Xna.Color[]> _captures = [];
    private float _health = 1;
    private bool _enemies;
    private readonly string? _smokeScreenshot;
    private readonly string _settingsPath;
    private EditorSettings _settings;
    private ImGuiRenderer _renderer = null!;
    private SoundtrackOutput? _output;
    private Vector2 _combatButton;
    private int _seed = 1, _wheel, _frame;

    /// <param name="smokeScreenshot">
    /// When given, the editor plays, clicks Combat by itself, saves a screenshot to this path and exits.
    /// </param>
    /// <param name="look">The saved appearance, or null to read it from the settings file.</param>
    public EditorGame(string? smokeScreenshot = null, EditorSettings? look = null)
    {
        _smokeScreenshot = smokeScreenshot;
        // The unattended check must not touch the user's projects or recovery file.
        var scratch = smokeScreenshot is null ? null : Directory.CreateTempSubdirectory("shvlchck").FullName;
        var appData = scratch ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SHVLCHCK", "SoundtrackEngine");
        _settingsPath = Path.Combine(appData, "settings.json");
        _settings = look ?? EditorSettings.Load(_settingsPath);
        _model = new EditorModel(
            scratch ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SHVLCHCK Soundtrack Engine"),
            appData);
        _ = new Xna.GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1100, PreferredBackBufferHeight = 820 };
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
        Theme.Apply(_settings.HighContrast);
        Window.TextInput += (_, e) => { if (!char.IsControl(e.Character)) ImGui.GetIO().AddInputCharacter(e.Character); };
        _renderer = new ImGuiRenderer(GraphicsDevice);
        _output = new SoundtrackOutput(_model.Player.Render);
        // Events should arrive when the sound does: queued blocks plus the system mixer.
        _model.Player.OutputLatency = TimeSpan.FromMilliseconds(_output.FallbackReason is null ? 110 : 200);
    }

    protected override void Update(Xna.GameTime gameTime)
    {
        _output?.Update();
        _model.Update(gameTime.ElapsedGameTime);
        base.Update(gameTime);
    }

    protected override void Draw(Xna.GameTime gameTime)
    {
        var width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        var height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var io = ImGui.GetIO();
        // Everything is laid out in units that are Scale pixels wide, and fonts are drawn to match.
        var scale = _settings.Scale;
        io.DisplaySize = new Vector2(width / scale, height / scale);
        io.DisplayFramebufferScale = new Vector2(scale, scale);
        io.DeltaTime = Math.Max((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240);
        ReadInput(io);

        ImGui.NewFrame();
        Layout((int)(width / scale), (int)(height / scale));
        ImGui.Render();

        GraphicsDevice.Clear(new Xna.Color(12, 12, 16));
        _renderer.Render(ImGui.GetDrawData(), width, height, scale);

        _frame++;

        if (_smokeScreenshot is not null) Tour(width, height);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _model.Autosave();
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

        else position /= _settings.Scale;

        io.AddMousePosEvent(position.X, position.Y);
        io.AddMouseButtonEvent(0, pressed);
        io.AddMouseWheelEvent(0, (mouse.ScrollWheelValue - _wheel) / 120f);
        _wheel = mouse.ScrollWheelValue;
        foreach (var (key, source) in EditKeys) io.AddKeyEvent(key, IsActive && keyboard.IsKeyDown(source));
        io.AddKeyEvent(ImGuiKey.ModCtrl,
            IsActive && (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)));
        io.AddKeyEvent(ImGuiKey.ModShift,
            IsActive && (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift)));
    }

    private void Layout(int width, int height)
    {
        var status = _model.Player.Status;
        Shortcuts();
        ImGui.SetNextWindowPos(Vector2.Zero);
        ImGui.SetNextWindowSize(new Vector2(width, height));
        // Scroll bars appear when a large text size does not fit the window.
        ImGui.SetNextWindowContentSize(new Vector2(Math.Max(width - 40, 1060), 0));
        ImGui.Begin("editor", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.HorizontalScrollbar);
        ProjectBar();
        SoundBar();
        if (ImGui.BeginTabBar("tabs"))
        {
            if (Tab("Play", 0))
            {
                if (ImGui.BeginTable("columns", 2, ImGuiTableFlags.SizingStretchSame))
                {
                    ImGui.TableNextColumn();
                    SongPanel(status);
                    ImGui.TableNextColumn();
                    StatePanel(status);
                    ImGui.EndTable();
                }
                ImGui.EndTabItem();
            }
            if (Tab("Sound and mixer", 1))
            {
                MixerPanel();
                ImGui.EndTabItem();
            }
            if (Tab("Mood and remix", 2))
            {
                ShapePanel();
                ImGui.EndTabItem();
            }
            if (Tab("Notes", 3))
            {
                NotesPanel(status);
                ImGui.EndTabItem();
            }
            if (Tab("Files", 4))
            {
                FilesPanel();
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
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

    private void ViewMenu()
    {
        if (ImGui.Button("View and help")) ImGui.OpenPopup("view");
        if (!ImGui.BeginPopup("view")) return;
        var settings = _settings;
        ImGui.Text("Text size");
        foreach (var scale in EditorSettings.Scales)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{scale * 100:0}%%", _settings.Scale == scale)) settings = settings with { Scale = scale };
        }
        var contrast = _settings.HighContrast;
        if (ImGui.Checkbox("High contrast", ref contrast)) settings = settings with { HighContrast = contrast };
        if (settings != _settings)
        {
            _settings = settings;
            Theme.Apply(settings.HighContrast);
            settings.Save(_settingsPath);
        }

        ImGui.SeparatorText("Keyboard");
        foreach (var line in (string[])
        [
            "Tab and arrow keys: move between controls. Space or Enter: use one.",
            "F5: play or restart.  F6: stop.",
            "F1: exploration.  F2: combat.  F3: low health.",
            "Ctrl+S: save.  Ctrl+Z: undo.  Ctrl+Y: redo.",
        ])
            ImGui.Text(line);
        ImGui.EndPopup();
    }

    private bool Tab(string label, int index)
    {
        // The flag is only set for the unattended check, which shows the second tab.
        var flags = _wantedTab == index ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        var open = ImGui.BeginTabItem(label, flags);
        if (open) _tab = index;
        return open;
    }

    private void SoundBar()
    {
        var project = _model.Project;
        ImGui.SetNextItemWidth(220);
        if (ImGui.BeginCombo("Template", "Choose..."))
        {
            foreach (var preset in Catalog.Presets)
                if (ImGui.Selectable(preset.Name))
                {
                    _seed = (int)preset.Seed;
                    _model.UsePreset(preset);
                }
            ImGui.EndCombo();
        }

        ImGui.SameLine(0, 30);
        ImGui.SetNextItemWidth(220);
        if (ImGui.BeginCombo("Genre", project.Song.Genre))
        {
            foreach (var genre in Catalog.Genres)
                if (ImGui.Selectable(genre.Name, genre.Name == project.Song.Genre)) _model.SetGenre(genre.Name);
            ImGui.EndCombo();
        }

        ImGui.SameLine(0, 30);
        ImGui.SetNextItemWidth(220);
        if (ImGui.BeginCombo("Style", project.Style))
        {
            foreach (var style in Catalog.Styles)
                if (ImGui.Selectable(style.Name, style.Name == project.Style)) _model.SetStyle(style.Name);
            ImGui.EndCombo();
        }
        if (Catalog.FindStyle(project.Style).Sampled && project.SoundFont is null)
            ImGui.TextWrapped("Realistic needs a SoundFont (.sf2). Load one under Sound and mixer; until then a simple synth plays.");
    }

    private void MixerPanel()
    {
        var mix = _model.Project.Mix;
        var sampled = Catalog.FindStyle(_model.Project.Style).Sampled && _model.Project.SoundFont is not null;
        if (ImGui.BeginTable("mixer", 7, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg))
        {
            foreach (var heading in (string[])["Part", "Volume", "Pan", "Reverb", "Echo"])
                ImGui.TableSetupColumn(heading, ImGuiTableColumnFlags.WidthStretch, 3);
            ImGui.TableSetupColumn("Mute", ImGuiTableColumnFlags.WidthStretch, 1);
            ImGui.TableSetupColumn("Solo", ImGuiTableColumnFlags.WidthStretch, 1);
            ImGui.TableHeadersRow();
            foreach (var role in Enum.GetValues<Role>())
            {
                var channel = mix[role];
                var next = channel;
                ImGui.PushID((int)role);
                ImGui.TableNextColumn();
                ImGui.Text(role.ToString());

                float volume = channel.Volume, pan = channel.Pan, reverb = channel.Reverb, echo = channel.Echo;
                bool mute = channel.Mute, solo = channel.Solo;
                if (Cell("##volume", ref volume, 0, 1.5f)) next = next with { Volume = volume };
                if (Cell("##pan", ref pan, -1, 1)) next = next with { Pan = pan };
                if (Cell("##reverb", ref reverb, 0, 1)) next = next with { Reverb = reverb };
                ImGui.BeginDisabled(sampled);
                if (Cell("##echo", ref echo, 0, 1)) next = next with { Echo = echo };
                ImGui.EndDisabled();
                ImGui.TableNextColumn();
                if (ImGui.Checkbox("##mute", ref mute)) next = next with { Mute = mute };
                ImGui.TableNextColumn();
                if (ImGui.Checkbox("##solo", ref solo)) next = next with { Solo = solo };
                ImGui.PopID();
                if (next != channel) _model.SetMix(_model.Project.Mix.With(role, next));
            }
            ImGui.EndTable();
        }

        mix = _model.Project.Mix;
        ImGui.SeparatorText("Shared effects");
        float room = mix.RoomSize, beats = mix.EchoBeats, feedback = mix.EchoFeedback;
        ImGui.SetNextItemWidth(320);
        if (ImGui.SliderFloat("Reverb room size", ref room, 0, 1, "%.2f")) _model.SetMix(mix with { RoomSize = room });
        ImGui.BeginDisabled(sampled);
        ImGui.SetNextItemWidth(320);
        if (ImGui.SliderFloat("Echo time", ref beats, 0.25f, 2, "%.2f beats")) _model.SetMix(mix with { EchoBeats = beats });
        ImGui.SetNextItemWidth(320);
        if (ImGui.SliderFloat("Echo repeats", ref feedback, 0, 0.8f, "%.2f")) _model.SetMix(mix with { EchoFeedback = feedback });
        ImGui.EndDisabled();

        ImGui.SeparatorText("SoundFont for the Realistic style");
        ImGui.SetNextItemWidth(640);
        ImGui.InputText("##soundfont", ref _soundFont, 500);
        ImGui.SameLine();
        if (ImGui.Button("Load")) _model.SetSoundFont(_soundFont.Trim().Trim('"'));
        ImGui.TextWrapped(_model.Project.SoundFont is { } path
            ? $"Using {path}"
            : "Paste the full path of a .sf2 file. None is included, and each has its own license.");
    }

    private static bool Cell(string id, ref float value, float min, float max)
    {
        ImGui.TableNextColumn();
        ImGui.SetNextItemWidth(-1);
        return ImGui.SliderFloat(id, ref value, min, max, "%.2f");
    }

    private void Shortcuts()
    {
        var io = ImGui.GetIO();
        if (ImGui.IsKeyPressed(ImGuiKey.F5, false)) _model.Play();
        if (ImGui.IsKeyPressed(ImGuiKey.F6, false)) _model.Player.Stop();
        for (var i = 0; i < States.Length; i++)
            if (ImGui.IsKeyPressed(ImGuiKey.F1 + i, false)) _model.SetState(States[i]);
        if (!io.KeyCtrl) return;
        if (ImGui.IsKeyPressed(ImGuiKey.S, false)) _model.Save(_name.Trim());
        // While typing, undo belongs to the text box.
        if (io.WantTextInput) return;
        if (ImGui.IsKeyPressed(ImGuiKey.Z, false)) _model.Undo();
        if (ImGui.IsKeyPressed(ImGuiKey.Y, false)) _model.Redo();
    }

    private void ProjectBar()
    {
        if (_model.CanRecover)
        {
            ImGui.Text("There is unsaved work from last time.");
            ImGui.SameLine();
            if (ImGui.Button("Recover")) _model.Recover();
            ImGui.SameLine();
            if (ImGui.Button("Discard")) _model.DiscardRecovery();
        }

        ImGui.SetNextItemWidth(220);
        ImGui.InputText("##name", ref _name, 80);
        ImGui.SameLine();
        if (ImGui.Button("Save")) _model.Save(_name.Trim());
        ImGui.SameLine();
        if (ImGui.Button("Open...")) ImGui.OpenPopup("open");
        if (ImGui.BeginPopup("open"))
        {
            var names = _model.ProjectNames();
            if (names.Count == 0) ImGui.TextDisabled("No saved projects yet");
            foreach (var name in names)
                if (ImGui.Selectable(name))
                {
                    _name = name;
                    _model.Open(name);
                }
            ImGui.EndPopup();
        }

        ImGui.SameLine(0, 30);
        ImGui.BeginDisabled(_model.UndoLabel is null);
        if (ImGui.Button("Undo")) _model.Undo();
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.BeginDisabled(_model.RedoLabel is null);
        if (ImGui.Button("Redo")) _model.Redo();
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.TextDisabled(_model.Dirty ? "Unsaved changes" : "");

        ImGui.SameLine(0, 30);
        ViewMenu();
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

        var song = _model.Project.Song;
        string[] notes = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];
        ImGui.Text($"Seed {song.Seed}: {notes[song.Tonic]} {song.Mode}, composed at {song.Bpm} BPM");

        ImGui.Spacing();
        if (ImGui.Button(status.Playing ? "Restart" : "Play", new Vector2(120, 0))) _model.Play();
        ImGui.SameLine();
        if (ImGui.Button("Stop", new Vector2(120, 0))) _model.Player.Stop();
        ImGui.SameLine();
        if (ImGui.Button("End", new Vector2(120, 0))) _model.Player.End();
        ImGui.Text(!status.Playing ? "Stopped" : $"{status.Section}, bar {status.Bar}, beat {status.Beat}");
        for (var beat = 1; status.Playing && beat <= 4; beat++)
        {
            ImGui.SameLine();
            ImGui.TextColored(beat == status.Beat ? Theme.Accent : new Vector4(0.3f, 0.3f, 0.36f, 1), "o");
        }

        ImGui.Spacing();
        var tempo = _model.Project.Tempo;
        if (ImGui.SliderInt("Tempo", ref tempo, 60, 200, "%d BPM")) _model.SetTempo(tempo);
        var octave = _model.Project.Octave;
        if (ImGui.SliderInt("Octave", ref octave, -2, 2)) _model.SetOctave(octave);

        ImGui.SeparatorText("Sections");
        foreach (var section in (SectionKind[])[SectionKind.A, SectionKind.B])
        {
            var current = status.Playing && status.Section == section;
            if (current) ImGui.PushStyleColor(ImGuiCol.Button, Theme.Accent);
            if (ImGui.Button($"Section {section}{(current ? " (on)" : "")}###{section}", new Vector2(150, 0)))
                _model.Player.GoTo(section);
            if (current) ImGui.PopStyleColor();
            ImGui.SameLine();
        }
        ImGui.NewLine();
        ImGui.Text(status.PendingSection is { } next ? $"{next} starts with the next phrase" : " ");

        ImGui.SeparatorText("Stingers");
        if (ImGui.Button("Victory")) _model.Player.Stinger(StingerKind.Victory);
        ImGui.SameLine();
        if (ImGui.Button("Level up")) _model.Player.Stinger(StingerKind.LevelUp);
        ImGui.SameLine();
        if (ImGui.Button("Game over")) _model.Player.Stinger(StingerKind.GameOver);
        ImGui.SameLine();
        if (ImGui.Button("Duck")) _model.Player.Duck();
        ImGui.SetItemTooltip("Lower the music for two seconds, as for a line of dialogue.");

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
            var label = char.ToUpperInvariant(state.Name[0]) + state.Name[1..] + (current ? " (on)" : "");
            if (ImGui.Button($"{label}###{state.Name}", new Vector2(150, 40)))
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
        ImGui.SetItemTooltip("How many layers play. A change of state sets it again.");

        ImGui.SeparatorText("Game simulator");
        var changed = ImGui.SliderFloat("Health", ref _health, 0, 1, "%.2f");
        changed |= ImGui.Checkbox("Enemies nearby", ref _enemies);
        if (changed)
        {
            var wanted = _health < 0.3f ? GameState.LowHealth : _enemies ? GameState.Combat : GameState.Exploration;
            if (wanted.Name != (status.PendingState ?? status.State)) _model.SetState(wanted);
        }

        ImGui.SeparatorText("Layers");
        foreach (var role in Enum.GetValues<Role>())
        {
            ImGui.ProgressBar(status.LayerGains[(int)role], new Vector2(260, 0), "");
            ImGui.SameLine();
            ImGui.Text(role.ToString());
        }
    }

    // Captures each tab, then writes the pictures at the end, because creating textures mid-run
    // upsets later frames.
    private void Tour(int width, int height)
    {
        const int First = 280, Each = 30;
        if (_frame < First) return;
        var (tab, frame) = Math.DivRem(_frame - First, Each);
        _wantedTab = frame is > 0 and < 4 ? tab : -1;
        if (tab == 3 && frame == 5) _waveform = _model.Waveform();
        if (frame != Each - 1) return;
        _captures.Add(Capture(width, height));
        if (tab == 4) FinishSmokeRun(width, height);
    }

    private Xna.Color[] Capture(int width, int height)
    {
        var pixels = new Xna.Color[width * height];
        GraphicsDevice.GetBackBufferData(pixels);
        return pixels;
    }

    private void Save(Xna.Color[] pixels, string path, int width, int height)
    {
        using var image = new Microsoft.Xna.Framework.Graphics.Texture2D(GraphicsDevice, width, height);
        image.SetData(pixels);
        using var file = File.Create(path);
        image.SaveAsPng(file, width, height);
    }

    private void FinishSmokeRun(int width, int height)
    {
        string[] names = [".png", ".mixer.png", ".shape.png", ".notes.png", ".files.png"];
        for (var i = 0; i < names.Length; i++)
            Save(_captures[i], Path.ChangeExtension(_smokeScreenshot!, names[i]), width, height);
        var status = _model.Player.Status;
        Console.WriteLine($"state={status.State} playing={status.Playing} section={status.Section} bar={status.Bar} tab={_tab} " +
            $"fallback={_output?.FallbackReason ?? "none"} error={_output?.Error?.Message ?? "none"}");
        Exit();
    }
}
