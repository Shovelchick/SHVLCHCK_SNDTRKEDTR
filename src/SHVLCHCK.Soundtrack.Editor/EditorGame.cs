// SHVLCHCK_SNDTRKEDTR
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
        (ImGuiKey.F5, Keys.F5), (ImGuiKey.F6, Keys.F6), (ImGuiKey.C, Keys.C), (ImGuiKey.V, Keys.V),
        (ImGuiKey.X, Keys.X), (ImGuiKey.Home, Keys.Home), (ImGuiKey.End, Keys.End),
    ];

    // The key held for shortcuts: ImGui takes the Command key for it on a Mac.
    private static readonly string Modifier = OperatingSystem.IsMacOS() ? "Cmd" : "Ctrl";

    private static string DefaultProjectFolder => Path.Combine(AppContext.BaseDirectory, "Projects");

    // Settings and the recovery file used to be kept in the user profile. Copy them over once so nothing is lost.
    private static void CopyOldAppData(string appData)
    {
        var old = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SHVLCHCK", "SoundtrackEngine");
        try
        {
            if (!Directory.Exists(old) || Directory.Exists(appData)) return;
            Directory.CreateDirectory(appData);
            foreach (var file in Directory.EnumerateFiles(old))
                File.Copy(file, Path.Combine(appData, Path.GetFileName(file)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Starting fresh is better than not starting.
        }
    }

    // Projects were kept in Documents under the product's old name. Move that folder here once, when the new one is absent.
    private static void MoveOldProjectFolder()
    {
        var old = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SHVLCHCK Soundtrack Engine");
        try
        {
            if (Directory.Exists(old) && !Directory.Exists(DefaultProjectFolder))
                Directory.Move(old, DefaultProjectFolder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The old projects stay where they are; the editor still starts.
        }
    }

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
    private static bool _tooltips = true;
    private string? _template;
    private Task<DialogResult>? _dialog;
    private Action<DialogResult>? _dialogDone;
    private bool _listProjects, _settingsChanged;
    private float _contentWidth = 1060, _comboLeft;
    private string _folderText = "";

    /// <param name="smokeScreenshot">
    /// When given, the editor plays, clicks Combat by itself, saves a screenshot to this path and exits.
    /// </param>
    /// <param name="look">The saved appearance, or null to read it from the settings file.</param>
    public EditorGame(string? smokeScreenshot = null, EditorSettings? look = null)
    {
        _smokeScreenshot = smokeScreenshot;
        // The unattended check must not touch the user's projects or recovery file.
        var scratch = smokeScreenshot is null ? null : Directory.CreateTempSubdirectory("shvlchck").FullName;
        if (smokeScreenshot is null && look is null) MoveOldProjectFolder();
        // Portable: settings and the recovery file live in a Data folder beside the program, not in the user profile.
        var appData = scratch ?? Path.Combine(AppContext.BaseDirectory, "Data");
        if (scratch is null) CopyOldAppData(appData);
        _settingsPath = Path.Combine(appData, "settings.json");
        _settings = look ?? EditorSettings.Load(_settingsPath);
        _model = new EditorModel(
            scratch ?? _settings.ProjectFolder ?? DefaultProjectFolder,
            appData);
        _ = new Xna.GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1100, PreferredBackBufferHeight = 820 };
        Window.Title = "SHVLCHCK Soundtrack Editor";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        _model.Player.Event += OnMusicEvent;
    }

    protected override unsafe void LoadContent()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.IniFilename = null;
        io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset | ImGuiBackendFlags.RendererHasTextures;
        io.Fonts.AddFontFromFileTTF(Path.Combine(AppContext.BaseDirectory, "Assets", "Roboto-Regular.ttf"), 17);
        Theme.Bold = io.Fonts.AddFontFromFileTTF(Path.Combine(AppContext.BaseDirectory, "Assets", "Roboto-Bold.ttf"), 17);
        Theme.Apply(_settings);
        MacClipboard.Attach();
        _tooltips = _settings.Tooltips;
        Window.TextInput += (_, e) => { if (!char.IsControl(e.Character)) ImGui.GetIO().AddInputCharacter(e.Character); };
        _renderer = new ImGuiRenderer(GraphicsDevice);
        _output = new SoundtrackOutput(_model.Player.Render);
        // Events should arrive when the sound does: queued blocks plus the system mixer.
        _model.Player.OutputLatency = TimeSpan.FromMilliseconds(_output.FallbackReason is null ? 140 : 200);
    }

    protected override void Update(Xna.GameTime gameTime)
    {
        _output?.Update();
        _model.Update(gameTime.ElapsedGameTime);
        FinishDialog();
        base.Update(gameTime);
    }

    protected override void Draw(Xna.GameTime gameTime)
    {
        var density = HighResolution.Prepare(GraphicsDevice, Window.ClientBounds);
        var width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        var height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var io = ImGui.GetIO();
        // Everything is laid out in units that are Scale points wide. Fonts are drawn for the real pixels.
        var scale = _settings.Scale * density;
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
        // The Command key on a Mac, which ImGui uses there for copy, paste, undo and the like.
        io.AddKeyEvent(ImGuiKey.ModSuper,
            IsActive && (keyboard.IsKeyDown(Keys.LeftWindows) || keyboard.IsKeyDown(Keys.RightWindows)));
        io.AddKeyEvent(ImGuiKey.ModShift,
            IsActive && (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift)));
    }

    private void Layout(int width, int height)
    {
        var status = _model.Player.Status;
        Shortcuts();
        // The strip along the bottom is measured first, and the rest of the editor has what is left above it.
        var messages = Messages();
        var strip = StripHeight(messages, width);
        ImGui.SetNextWindowPos(Vector2.Zero);
        ImGui.SetNextWindowSize(new Vector2(width, height - strip));
        // Scroll bars appear when a large text size does not fit the window.
        _contentWidth = Math.Max(width - 40, 1060);
        ImGui.SetNextWindowContentSize(new Vector2(_contentWidth, 0));
        // Controls line up with the Template box, which sits after its label.
        _comboLeft = ImGui.GetStyle().WindowPadding.X + ImGui.CalcTextSize("Template").X + ImGui.GetStyle().ItemSpacing.X;
        ImGui.Begin("editor", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.HorizontalScrollbar);
        TopBar();
        ProjectBar();
        SoundBar();
        // More room than usual above the tabs.
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 6);
        if (ImGui.BeginTabBar("tabs"))
        {
            if (Tab("Song", 0, "Generate a song, play it and switch game states."))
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
            if (Tab("Sound and mixer", 1, "Volume, pan, reverb and echo for each part, and the SoundFont."))
            {
                MixerPanel();
                ImGui.EndTabItem();
            }
            if (Tab("Mood and remix", 2, "Change how the song feels, or play it in another version."))
            {
                ShapePanel();
                ImGui.EndTabItem();
            }
            if (Tab("Notes", 3, "See and edit the notes, and draw the waveform."))
            {
                NotesPanel(status);
                ImGui.EndTabItem();
            }
            if (Tab("Files", 4, "Export audio, game packs and MIDI, or import MIDI."))
            {
                FilesPanel();
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
        }

        ImGui.End();
        BottomStrip(status, messages, new Vector2(0, height - strip), new Vector2(width, strip));
    }

    // The space above and below the text in the bottom strip.
    private const float StripPadding = 12;

    // The bottom strip's text is a quarter larger than the rest.
    private static void PushStripFont() => ImGui.PushFont(ImGui.GetFont(), ImGui.GetStyle().FontSizeBase * 1.25f);

    private List<string> Messages()
    {
        List<string> messages = [];
        if (_model.Message.Length > 0) messages.Add(_model.Message);
        if (_output?.FallbackReason is { } reason) messages.Add($"Using fallback audio output: {reason}");
        if (_output?.Error is { } error) messages.Add($"Audio stopped: {error.Message}");
        return messages;
    }

    private static float StripHeight(List<string> messages, int width)
    {
        var style = ImGui.GetStyle();
        var wrap = width - style.WindowPadding.X * 2;
        PushStripFont();
        var height = StripPadding * 2 + ImGui.GetTextLineHeight()
            + messages.Sum(message => style.ItemSpacing.Y + ImGui.CalcTextSize(message, false, wrap).Y);
        ImGui.PopFont();
        return MathF.Ceiling(height);
    }

    // A strip fixed to the bottom of the window, with the status and any messages in the middle of it.
    private void BottomStrip(PlayerStatus status, List<string> messages, Vector2 position, Vector2 size)
    {
        var padding = new Vector2(ImGui.GetStyle().WindowPadding.X, 0);
        ImGui.SetNextWindowPos(position);
        ImGui.SetNextWindowSize(size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padding);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        ImGui.Begin("status", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoBringToFrontOnFocus);
        ImGui.PopStyleVar(2);
        ImGui.GetWindowDrawList().AddLine(position + new Vector2(padding.X, 0.5f),
            position + new Vector2(size.X - padding.X, 0.5f), ImGui.GetColorU32(ImGuiCol.Separator));

        PushStripFont();
        ImGui.SetCursorPosY(StripPadding);
        StatusLine(status);
        foreach (var message in messages)
        {
            var width = ImGui.CalcTextSize(message).X;
            ImGui.SetCursorPosX(Math.Max(padding.X, (size.X - width) / 2));
            ImGui.TextWrapped(message);
        }
        ImGui.PopFont();
        ImGui.End();
    }

    // The song's seed, then whether the music is playing and where, centered across the window.
    private void StatusLine(PlayerStatus status)
    {
        string[] notes = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];
        var song = _model.Project.Song;
        var playing = !status.Playing ? "Stopped" : $"{status.Section}, bar {status.Bar}, beat {status.Beat}";
        var seed = $"Seed {song.Seed}: {notes[song.Tonic]} {song.Mode}, composed at {song.Bpm} BPM";

        var gap = ImGui.GetStyle().ItemSpacing.X;
        var dots = status.Playing ? 4 * (gap + ImGui.CalcTextSize("o").X) : 0;
        var width = ImGui.CalcTextSize(playing).X + dots + gap + ImGui.CalcTextSize("|").X + gap + ImGui.CalcTextSize(seed).X;
        ImGui.SetCursorPosX(Math.Max(ImGui.GetStyle().WindowPadding.X, (ImGui.GetWindowWidth() - width) / 2));

        ImGui.Text(seed);
        Tip("The seed, key and tempo the song was composed with.");
        ImGui.SameLine();
        ImGui.Text("|");
        ImGui.SameLine();
        ImGui.Text(playing);
        Tip("What the music is doing now.");
        for (var beat = 1; status.Playing && beat <= 4; beat++)
        {
            ImGui.SameLine();
            ImGui.TextColored(beat == status.Beat ? Theme.Legible : new Vector4(0.3f, 0.3f, 0.36f, 1), "o");
        }
    }

    // The title on the left, and the options and help buttons on the right.
    private void TopBar()
    {
        const string Name = "SHVLCHCK", Rest = " Soundtrack Editor";
        var rowTop = ImGui.GetCursorPosY();
        var rowHeight = ImGui.GetFrameHeight();
        // A quarter larger than the rest of the text, with the name in bold, centered as one title.
        var size = ImGui.GetStyle().FontSizeBase * 1.25f;
        ImGui.PushFont(Theme.Bold, size);
        var nameWidth = ImGui.CalcTextSize(Name).X;
        ImGui.PopFont();
        ImGui.PushFont(ImGui.GetFont(), size);
        var titleWidth = nameWidth + ImGui.CalcTextSize(Rest).X;
        ImGui.SetCursorPos(new Vector2(
            ImGui.GetStyle().WindowPadding.X + (_contentWidth - titleWidth) / 2,
            rowTop + (rowHeight - ImGui.GetFontSize()) / 2));
        ImGui.PushFont(Theme.Bold, size);
        ImGui.Text(Name);
        ImGui.PopFont();
        ImGui.SameLine(0, 0);
        ImGui.Text(Rest);
        ImGui.PopFont();

        var side = ImGui.GetFrameHeight() * 1.3f;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var right = ImGui.GetStyle().WindowPadding.X + _contentWidth - side * 3 - gap * 2;
        // The title sits a little lower than the buttons, so each button is put back at the top of the row.
        ImGui.SameLine(right, 0);
        ImGui.SetCursorPosY(rowTop);
        if (NoticeButton("notices", side)) ImGui.OpenPopup("Notices");
        Tip("Notices: who owns this software, and under what license.");
        ImGui.SameLine();
        ImGui.SetCursorPosY(rowTop);
        if (GearButton("options", side)) ImGui.OpenPopup("Options");
        Tip("Options: colors, tooltips and where projects are saved.");
        ImGui.SameLine();
        ImGui.SetCursorPosY(rowTop);
        if (HelpButton("help", side)) ImGui.OpenPopup("Help");
        Tip("Help: the keyboard shortcuts.");

        HelpPanel();
        NoticesPanel();
        OptionsPanel();
    }

    // Panels that open in the middle of the window, with the editor behind them dimmed by a quarter.
    private static bool BeginPanel(string name)
    {
        ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        return ImGui.BeginPopupModal(name, ImGuiWindowFlags.AlwaysAutoResize);
    }

    private static void NoticesPanel()
    {
        if (!BeginPanel("Notices")) return;
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 32);
        ImGui.TextUnformatted(Ownership.Notice);
        ImGui.PopTextWrapPos();
        ImGui.Spacing();
        CloseButton("Close the notices.");
        ImGui.EndPopup();
    }

    private static void HelpPanel()
    {
        if (!BeginPanel("Help")) return;
        ImGui.SeparatorText("Keyboard");
        foreach (var line in (string[])
        [
            "Tab and arrow keys: move between controls. Space or Enter: use one.",
            "F5: play or restart.  F6: stop.",
            "F1: exploration.  F2: combat.  F3: low health.",
            $"{Modifier}+S: save.  {Modifier}+Z: undo.  {Modifier}+Y: redo.",
        ])
            ImGui.Text(line);
        ImGui.SeparatorText("Tips");
        ImGui.Text("Hold the pointer over any control to see what it does.");
        ImGui.Spacing();
        CloseButton("Close this help.");
        ImGui.EndPopup();
    }

    // A Close button in the middle of the panel.
    private static void CloseButton(string tip)
    {
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (ImGui.GetContentRegionAvail().X - 120) / 2);
        if (ImGui.Button("Close", new Vector2(120, 0))) ImGui.CloseCurrentPopup();
        Tip(tip);
    }

    private void OptionsPanel()
    {
        if (!BeginPanel("Options")) return;
        var settings = _settings;

        ImGui.SeparatorText("User Interface");
        var top = ImGui.GetCursorPosY();
        var accent = _settings.Accent;
        int red = (int)MathF.Round(accent.X * 255), green = (int)MathF.Round(accent.Y * 255), blue = (int)MathF.Round(accent.Z * 255);
        ImGui.BeginDisabled(_settings.HighContrast);
        Label("Accent color");
        if (ImGui.ColorEdit3("##accent", ref accent, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoLabel))
            settings = settings with { Accent = accent };
        Tip("Click to pick a color. It is used for highlights, the selected game state and the notes. The default is white.");
        var edited = false;
        foreach (var (name, channel) in (ReadOnlySpan<(string, int)>)[("R", 0), ("G", 1), ("B", 2)])
        {
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.Text(name);
            ImGui.SameLine(0, 4);
            ImGui.SetNextItemWidth(70);
            ref var value = ref (channel == 0 ? ref red : ref (channel == 1 ? ref green : ref blue));
            if (ImGui.InputInt($"##{name}", ref value, 0, 0)) edited = true;
            Tip($"The {(channel == 0 ? "red" : channel == 1 ? "green" : "blue")} part of the accent color, from 0 to 255.");
        }
        if (edited)
            settings = settings with
            {
                Accent = new(Math.Clamp(red, 0, 255) / 255f, Math.Clamp(green, 0, 255) / 255f, Math.Clamp(blue, 0, 255) / 255f),
            };
        ImGui.EndDisabled();

        // The checkbox is a quarter smaller than the others, and level with the middle of the row.
        var full = ImGui.GetFrameHeight();
        ImGui.SameLine(0, 30);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(12, (full * 0.75f - ImGui.GetFontSize()) / 2));
        ImGui.SetCursorPosY(top + full * 0.125f);
        var contrast = _settings.HighContrast;
        if (ImGui.Checkbox("##contrast", ref contrast)) settings = settings with { HighContrast = contrast };
        ImGui.PopStyleVar();
        Tip("Black background, white text and amber highlights, for easier reading.");
        ImGui.SameLine();
        ImGui.Text("High contrast");
        Tip("Black background, white text and amber highlights, for easier reading.");
        ImGui.SetCursorPosY(top + full + ImGui.GetStyle().ItemSpacing.Y);

        ImGui.BeginDisabled(_settings.HighContrast);
        if (ImGui.Button("Black and white")) settings = settings with { Accent = EditorSettings.DefaultAccent };
        Tip("Go back to the default colors.");
        ImGui.EndDisabled();
        var tooltips = _settings.Tooltips;
        if (ImGui.Checkbox("Show tooltips", ref tooltips)) settings = settings with { Tooltips = tooltips };
        Tip("Explain each control when the pointer rests on it.");

        ImGui.SeparatorText("Projects");
        ImGui.Text("Save projects in");
        if (!ImGui.IsPopupOpen("Options") || _folderText.Length == 0) _folderText = _model.ProjectFolder;
        ImGui.SetNextItemWidth(480);
        ImGui.InputText("##projectFolder", ref _folderText, 500);
        Tip("The folder that Save and Load start in.");
        if (ImGui.IsItemDeactivatedAfterEdit() && _folderText.Trim().Trim('"') is { Length: > 0 } typed)
            settings = settings with { ProjectFolder = typed };
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button("Browse...##folder"))
            Ask(() => FileDialogs.PickFolder("Choose where projects are saved", _model.ProjectFolder), result =>
            {
                if (result.Path is { } path)
                {
                    _folderText = path;
                    ChangeSettings(_settings with { ProjectFolder = path });
                }
                else if (result.Error is { } error) _model.Tell(error);
            });
        Tip("Choose a folder on this computer.");
        ImGui.EndDisabled();

        if (settings != _settings) ChangeSettings(settings, save: false);
        // A color drag changes the settings every frame, so the file is written once it is let go.
        if (_settingsChanged && !ImGui.IsMouseDown(0))
        {
            _settings.Save(_settingsPath);
            _settingsChanged = false;
        }

        ImGui.Spacing();
        CloseButton("Close the options.");
        ImGui.EndPopup();
    }

    private void ChangeSettings(EditorSettings settings, bool save = true)
    {
        _settings = settings;
        _tooltips = settings.Tooltips;
        Theme.Apply(settings);
        _model.ProjectFolder = settings.ProjectFolder ?? DefaultProjectFolder;
        _settingsChanged = true;
        if (!save) return;
        settings.Save(_settingsPath);
        _settingsChanged = false;
    }

    private bool Tab(string label, int index, string tip)
    {
        // The flag is only set for the unattended check, which shows the second tab.
        var flags = _wantedTab == index ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        var open = ImGui.BeginTabItem(label, flags);
        Tip(tip);
        if (open) _tab = index;
        return open;
    }

    private void SoundBar()
    {
        var project = _model.Project;
        var song = project.Song;
        var shown = Catalog.Presets.FirstOrDefault(p =>
            p.Name == _template && p.Genre == song.Genre && p.Style == project.Style && p.Seed == song.Seed)?.Name;

        Label("Template");
        ImGui.SetNextItemWidth(200);
        var open = ImGui.BeginCombo("##template", shown ?? "Choose...");
        if (open)
        {
            foreach (var preset in Catalog.Presets)
            {
                if (ImGui.Selectable(preset.Name, preset.Name == shown))
                {
                    _template = preset.Name;
                    _seed = (int)preset.Seed;
                    _model.UsePreset(preset);
                }
                Tip($"{preset.Genre} in the {preset.Style} style, from seed {preset.Seed}.");
            }
            ImGui.EndCombo();
        }
        else Tip("Start from a ready-made combination of genre, style, seed and mood.");

        ImGui.SameLine(0, 30);
        Label("Genre");
        ImGui.SetNextItemWidth(180);
        open = ImGui.BeginCombo("##genre", song.Genre);
        if (open)
        {
            foreach (var genre in Catalog.Genres)
            {
                if (ImGui.Selectable(genre.Name, genre.Name == song.Genre)) _model.SetGenre(genre.Name);
                Tip($"Write the same seed as {genre.Name.ToLowerInvariant()} music.");
            }
            ImGui.EndCombo();
        }
        else Tip("The kind of music: its chords, rhythms and melodies.");

        ImGui.SameLine(0, 30);
        Label("Style");
        ImGui.SetNextItemWidth(180);
        open = ImGui.BeginCombo("##style", project.Style);
        if (open)
        {
            foreach (var style in Catalog.Styles)
            {
                if (ImGui.Selectable(style.Name, style.Name == project.Style)) _model.SetStyle(style.Name);
                Tip(style.Sampled
                    ? "Real instrument sounds, from a SoundFont you supply."
                    : "Instruments made by the built-in synthesizer.");
            }
            ImGui.EndCombo();
        }
        else Tip("The instruments that play the music.");
        if (Catalog.FindStyle(project.Style).Sampled && project.SoundFont is null)
            ImGui.TextWrapped("Realistic needs a SoundFont (.sf2). Load one under Sound and mixer; until then a simple synth plays.");
    }

    // Text that sits to the left of the control after it.
    private static void Label(string text)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.Text(text);
        ImGui.SameLine();
    }

    // The stingers beyond the first three, in the order they are drawn.
    private static readonly (StingerKind Kind, string Label, string Tip)[] MoreStingers =
    [
        (StingerKind.ItemGet, "Item get", "Play a short, bright rising motif, as for treasure found."),
        (StingerKind.QuestComplete, "Quest complete", "Play a fuller, triumphant fanfare for an objective done."),
        (StingerKind.Danger, "Danger", "Play a sharp, tense hit, as for an enemy spotted."),
        (StingerKind.BossAppears, "Boss appears", "Play a heavy, dramatic build before the boss music."),
        (StingerKind.Discovery, "Discovery", "Play a mysterious, sparkling reveal for a secret found."),
        (StingerKind.Checkpoint, "Checkpoint", "Play a calm, reassuring chime for a save."),
        (StingerKind.PlayerDeath, "Life lost", "Play a short falling figure, shorter than game over, so play can go on."),
        (StingerKind.LowTime, "Low time", "Play urgent, quickening pulses for a timer running low."),
        (StingerKind.PuzzleSolved, "Puzzle solved", "Play a satisfying resolving chord."),
        (StingerKind.AreaEntered, "Area entered", "Play a short title phrase for a new region."),
    ];

    // A tooltip for the item just drawn. It also shows on disabled items, so the person can learn why.
    private static void Tip(string text)
    {
        if (!_tooltips || !ImGui.IsItemHovered(ImGuiHoveredFlags.ForTooltip | ImGuiHoveredFlags.AllowWhenDisabled)) return;
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 24);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    // A square button with a - or + drawn in its exact middle, half as large again as the text's own.
    private static bool SymbolButton(string id, bool plus, string tip)
    {
        var side = ImGui.GetFrameHeight();
        var pressed = ImGui.Button($"##{id}", new Vector2(side, side));
        Tip(tip);
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var half = ImGui.GetFontSize() * 0.5f * 1.5f / 2 + 1;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        draw.AddLine(centre - new Vector2(half, 0), centre + new Vector2(half, 0), colour, 2.5f);
        if (plus) draw.AddLine(centre - new Vector2(0, half), centre + new Vector2(0, half), colour, 2.5f);
        return pressed;
    }

    // A button with a gear on it.
    private static bool GearButton(string id, float width)
    {
        var pressed = ImGui.Button($"##{id}", new Vector2(width, ImGui.GetFrameHeight()));
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        var radius = ImGui.GetFrameHeight() * 0.26f;
        for (var tooth = 0; tooth < 8; tooth++)
        {
            var direction = new Vector2(MathF.Cos(tooth * MathF.PI / 4), MathF.Sin(tooth * MathF.PI / 4));
            draw.AddLine(centre + direction * radius * 0.8f, centre + direction * radius * 1.3f, colour, 3.2f);
        }
        draw.AddCircle(centre, radius * 0.9f, colour, 0, 2.4f);
        draw.AddCircle(centre, radius * 0.35f, colour, 0, 2);
        return pressed;
    }

    // A button with a page on it: a folded top corner and three lines of writing.
    private static bool NoticeButton(string id, float width)
    {
        var pressed = ImGui.Button($"##{id}", new Vector2(width, ImGui.GetFrameHeight()));
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        var half = new Vector2(ImGui.GetFrameHeight() * 0.24f, ImGui.GetFrameHeight() * 0.31f);
        var fold = half.X * 0.75f;
        Vector2 At(float x, float y) => centre + new Vector2(x, y);
        draw.PathLineTo(At(half.X - fold, -half.Y));
        draw.PathLineTo(At(-half.X, -half.Y));
        draw.PathLineTo(At(-half.X, half.Y));
        draw.PathLineTo(At(half.X, half.Y));
        draw.PathLineTo(At(half.X, fold - half.Y));
        draw.PathLineTo(At(half.X - fold, -half.Y));
        draw.PathStroke(colour, ImDrawFlags.None, 1.8f);
        draw.AddLine(At(half.X - fold, -half.Y), At(half.X - fold, fold - half.Y), colour, 1.5f);
        draw.AddLine(At(half.X - fold, fold - half.Y), At(half.X, fold - half.Y), colour, 1.5f);
        for (var line = 0; line < 3; line++)
        {
            var y = half.Y * (-0.05f + 0.32f * line);
            draw.AddLine(At(-half.X * 0.55f, y), At(half.X * 0.55f, y), colour, 1.3f);
        }
        return pressed;
    }

    // A button with a question mark in a circle, drawn rather than typed.
    private static bool HelpButton(string id, float width)
    {
        var pressed = ImGui.Button($"##{id}", new Vector2(width, ImGui.GetFrameHeight()));
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        var radius = ImGui.GetFrameHeight() * 0.36f;
        draw.AddCircle(centre, radius, colour, 0, 1.8f);
        // The hook runs from the left, over the top and down to the middle, then a short stem and a dot.
        var hook = centre + new Vector2(0, -radius * 0.22f);
        draw.PathArcTo(hook, radius * 0.32f, -MathF.PI, MathF.PI / 2);
        draw.PathLineTo(centre + new Vector2(0, radius * 0.28f));
        draw.PathStroke(colour, ImDrawFlags.None, 1.8f);
        draw.AddCircleFilled(centre + new Vector2(0, radius * 0.6f), 1.4f, colour);
        return pressed;
    }

    private enum Transport { Play, Stop, End }

    // A square button with a play triangle, a stop square, or a triangle running into a bar for the ending.
    private static bool TransportButton(string id, Transport symbol)
    {
        var side = ImGui.GetFrameHeight();
        var pressed = ImGui.Button($"###{id}", new Vector2(side, side));
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        var half = ImGui.GetFrameHeight() * 0.25f;
        Vector2 At(float x, float y) => centre + new Vector2(x, y) * half;
        switch (symbol)
        {
            case Transport.Play:
                draw.AddTriangleFilled(At(-0.75f, -1), At(1, 0), At(-0.75f, 1), colour);
                break;
            case Transport.Stop:
                draw.AddRectFilled(At(-0.85f, -0.85f), At(0.85f, 0.85f), colour);
                break;
            default:
                draw.AddTriangleFilled(At(-1, -1), At(0.55f, 0), At(-1, 1), colour);
                draw.AddRectFilled(At(0.65f, -1), At(1.1f, 1), colour);
                break;
        }
        return pressed;
    }

    // A button drawn as a curved arrow: back for undo, forward for redo.
    private static bool ArrowButton(string id, bool forward, string tip)
    {
        var side = ImGui.GetFrameHeight();
        var pressed = ImGui.Button($"##{id}", new Vector2(side, side));
        Tip(tip);
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        var radius = side * 0.27f;
        var sign = forward ? -1f : 1f;
        // The arc runs from the arrow's head, round the top and right, and ends low on the right. Forward mirrors it.
        float Angle(float degrees) => (forward ? MathF.PI - degrees * MathF.PI / 180 : degrees * MathF.PI / 180);
        Vector2 At(float degrees) =>
            centre + new Vector2(MathF.Cos(Angle(degrees)), MathF.Sin(Angle(degrees))) * radius + new Vector2(sign * 1, 2);
        draw.PathArcTo(centre + new Vector2(sign * 1, 2), radius, Angle(-135), Angle(95));
        draw.PathStroke(colour, ImDrawFlags.None, 2.2f);

        var start = At(-135);
        var back = Vector2.Normalize(new Vector2(-sign * 0.7071f, 0.7071f));
        var across = new Vector2(-back.Y, back.X);
        draw.AddTriangleFilled(start + back * radius * 0.75f, start + across * radius * 0.6f, start - across * radius * 0.6f, colour);
        return pressed;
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
                Tip($"The {role.ToString().ToLowerInvariant()} part.");

                float volume = channel.Volume, pan = channel.Pan, reverb = channel.Reverb, echo = channel.Echo;
                bool mute = channel.Mute, solo = channel.Solo;
                if (Cell("##volume", ref volume, 0, 1.5f, "How loud this part is.")) next = next with { Volume = volume };
                if (Cell("##pan", ref pan, -1, 1, "Where this part sits: left at -1, centre at 0, right at 1.")) next = next with { Pan = pan };
                if (Cell("##reverb", ref reverb, 0, 1, "How much room sound this part gets.")) next = next with { Reverb = reverb };
                ImGui.BeginDisabled(sampled);
                if (Cell("##echo", ref echo, 0, 1, "How much echo this part gets. Not used with a SoundFont.")) next = next with { Echo = echo };
                ImGui.EndDisabled();
                ImGui.TableNextColumn();
                if (ImGui.Checkbox("##mute", ref mute)) next = next with { Mute = mute };
                Tip("Silence this part.");
                ImGui.TableNextColumn();
                if (ImGui.Checkbox("##solo", ref solo)) next = next with { Solo = solo };
                Tip("Hear only the parts marked solo.");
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
        Tip("How large the room sounds. It is shared by every part.");
        ImGui.BeginDisabled(sampled);
        ImGui.SetNextItemWidth(320);
        if (ImGui.SliderFloat("Echo time", ref beats, 0.25f, 2, "%.2f beats")) _model.SetMix(mix with { EchoBeats = beats });
        Tip("How long before each echo, in beats.");
        ImGui.SetNextItemWidth(320);
        if (ImGui.SliderFloat("Echo repeats", ref feedback, 0, 0.8f, "%.2f")) _model.SetMix(mix with { EchoFeedback = feedback });
        Tip("How many times an echo repeats before it fades.");
        ImGui.EndDisabled();

        ImGui.SeparatorText("SoundFont for the Realistic style");
        ImGui.SetNextItemWidth(640);
        ImGui.InputText("##soundfont", ref _soundFont, 500);
        Tip("The full path of a .sf2 SoundFont file.");
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button("Browse...##soundfont"))
            BrowseInto("Choose a SoundFont", _soundFont, ".sf2", "SoundFont", path => _soundFont = path);
        Tip("Choose a .sf2 file on this computer.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Load")) _model.SetSoundFont(_soundFont.Trim().Trim('"'));
        Tip("Use this SoundFont for the Realistic style.");
        ImGui.TextWrapped(_model.Project.SoundFont is { } path
            ? $"Using {path}"
            : "Paste the full path of a .sf2 file. None is included, and each has its own license.");
    }

    private static bool Cell(string id, ref float value, float min, float max, string tip)
    {
        ImGui.TableNextColumn();
        ImGui.SetNextItemWidth(-1);
        var changed = ImGui.SliderFloat(id, ref value, min, max, "%.2f");
        Tip(tip);
        return changed;
    }

    private void Shortcuts()
    {
        var io = ImGui.GetIO();
        if (ImGui.IsKeyPressed(ImGuiKey.F5, false)) _model.Play();
        if (ImGui.IsKeyPressed(ImGuiKey.F6, false)) _model.Player.Stop();
        for (var i = 0; i < States.Length; i++)
            if (ImGui.IsKeyPressed(ImGuiKey.F1 + i, false)) _model.SetState(States[i]);
        if (!io.KeyCtrl) return;
        if (ImGui.IsKeyPressed(ImGuiKey.S, false) && _model.Dirty) ChooseSaveLocation();
        // While typing, undo belongs to the text box.
        if (io.WantTextInput) return;
        if (ImGui.IsKeyPressed(ImGuiKey.Z, false)) _model.Undo();
        if (ImGui.IsKeyPressed(ImGuiKey.Y, false)) _model.Redo();
    }

    private void ProjectBar()
    {
        RecoveryPopup();

        Label("Project");
        ImGui.SameLine(_comboLeft, 0);
        ImGui.SetNextItemWidth(330);
        ImGui.InputText("##name", ref _name, 80);
        Tip("The name suggested when you save. Each project is a .shvlproj file.");
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null || !_model.Dirty);
        if (ImGui.Button("Save")) ChooseSaveLocation();
        Tip(_model.Dirty ? $"Choose where to save this project. Shortcut: {Modifier}+S." : "Nothing to save yet. Make a change first.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button("Load")) ChooseProjectToLoad();
        Tip("Choose a saved project to open.");
        ImGui.EndDisabled();

        // Only used when the system has no file dialog to show.
        if (_listProjects)
        {
            ImGui.OpenPopup("open");
            _listProjects = false;
        }
        if (ImGui.BeginPopup("open"))
        {
            var names = _model.ProjectNames();
            if (names.Count == 0) ImGui.TextDisabled("No saved projects yet");
            foreach (var name in names)
            {
                if (ImGui.Selectable(name))
                {
                    _name = name;
                    _model.Open(name);
                }
                Tip($"Open {name}.");
            }
            ImGui.EndPopup();
        }

        ImGui.SameLine(0, 30);
        ImGui.BeginDisabled(_model.UndoLabel is null);
        if (ArrowButton("undo", forward: false, _model.UndoLabel is { } undo ? $"Undo {undo}. Shortcut: {Modifier}+Z." : "Undo. Nothing to undo yet."))
            _model.Undo();
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.BeginDisabled(_model.RedoLabel is null);
        if (ArrowButton("redo", forward: true, _model.RedoLabel is { } redo ? $"Redo {redo}. Shortcut: {Modifier}+Y." : "Redo. Nothing to redo."))
            _model.Redo();
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.TextDisabled(_model.Dirty ? "Unsaved changes" : "");
    }

    // Shown on start-up, and again until the person decides, when the last session left unsaved work.
    private void RecoveryPopup()
    {
        if (_model.CanRecover && !ImGui.IsPopupOpen("Unsaved work")) ImGui.OpenPopup("Unsaved work");
        ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (!ImGui.BeginPopupModal("Unsaved work", ImGuiWindowFlags.AlwaysAutoResize)) return;
        if (!_model.CanRecover)
        {
            ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
            return;
        }

        ImGui.Text("There is unsaved work from the previous session.");
        ImGui.Spacing();
        if (ImGui.Button("Listen", new Vector2(-1, 0))) _model.Listen();
        Tip("Play the unsaved work, to help you decide whether to keep it.");
        ImGui.Spacing();
        var half = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2;
        if (ImGui.Button("Recover", new Vector2(half, 0)))
        {
            _model.Recover();
            ImGui.CloseCurrentPopup();
        }
        Tip("Open the unsaved work. Save it to keep it.");
        ImGui.SameLine();
        if (ImGui.Button("Discard", new Vector2(half, 0)))
        {
            _model.DiscardRecovery();
            ImGui.CloseCurrentPopup();
        }
        Tip("Delete the unsaved work for good.");
        ImGui.EndPopup();
    }

    // The dialog is the system's own, so it runs beside the editor and its answer is picked up in Update.
    private void Ask(Func<DialogResult> show, Action<DialogResult> done)
    {
        if (_dialog is not null) return;
        _dialogDone = done;
        _dialog = Task.Run(() =>
        {
            try
            {
                return show();
            }
            catch (Exception e)
            {
                return new DialogResult(null, e.Message);
            }
        });
    }

    private void FinishDialog()
    {
        if (_dialog is not { IsCompleted: true } finished) return;
        var done = _dialogDone;
        (_dialog, _dialogDone) = (null, null);
        done?.Invoke(finished.Result);
    }

    private void ChooseSaveLocation()
    {
        var name = string.Concat(_name.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        var suggested = (name.Length == 0 ? "untitled" : name) + ProjectFile.Extension;
        Ask(() => FileDialogs.Save("Save project", _model.ProjectFolder, suggested, ProjectFile.Extension, "Soundtrack project"),
            result =>
            {
                if (result.Path is { } path)
                {
                    _name = Path.GetFileNameWithoutExtension(path);
                    _model.SaveTo(path);
                }
                else if (result.Error is { } error)
                {
                    // Better a saved project in the usual place than none.
                    _model.Save(_name.Trim());
                    _model.Tell($"{_model.Message} ({error})");
                }
            });
    }

    private void ChooseProjectToLoad() =>
        Ask(() => FileDialogs.Open("Load project", _model.ProjectFolder, ProjectFile.Extension, "Soundtrack project"),
            result =>
            {
                if (result.Path is { } path)
                {
                    _name = Path.GetFileNameWithoutExtension(path);
                    _model.OpenFrom(path);
                }
                else if (result.Error is { } error)
                {
                    _model.Tell($"{error} Pick from the saved projects instead.");
                    _listProjects = true;
                }
            });

    // Fills a path box with a file the user picks, for the boxes that used to need a pasted path.
    private void BrowseInto(string title, string current, string extension, string kind, Action<string> picked)
    {
        var folder = Path.GetDirectoryName(current.Trim().Trim('"')) ?? "";
        Ask(() => FileDialogs.Open(title, folder, extension, kind), result =>
        {
            if (result.Path is { } path) picked(path);
            else if (result.Error is { } error) _model.Tell(error);
        });
    }

    private unsafe void SongPanel(PlayerStatus status)
    {
        ImGui.SeparatorText("Song");
        if (ImGui.Button("Generate seed")) _model.Generate((ulong)_seed);
        Tip("Compose a song from the number in the box.");
        ImGui.SameLine();
        // Wide enough for the largest seed there can be, with a little room at each side.
        ImGui.SetNextItemWidth(ImGui.CalcTextSize($"{int.MaxValue}").X + ImGui.GetStyle().FramePadding.X * 2 + 8);
        // Read as a long, so that a number too large for a seed stops at the largest instead of wrapping.
        long typed = _seed;
        if (ImGui.InputScalar("##seed", ImGuiDataType.S64, &typed, ImGuiInputTextFlags.AutoSelectAll | ImGuiInputTextFlags.CharsDecimal))
            _seed = (int)Math.Clamp(typed, 0, int.MaxValue);
        if (ImGui.IsItemDeactivated() && ImGui.IsKeyPressed(ImGuiKey.Enter)) _model.Generate((ulong)_seed);
        Tip("Type a seed and press Enter. The same seed in the same genre always gives the same song.");
        ImGui.SameLine(0, 6);
        if (SymbolButton("seedDown", plus: false, "Use the seed before this one.")) _seed = Math.Max(0, _seed - 1);
        ImGui.SameLine(0, 6);
        if (SymbolButton("seedUp", plus: true, "Use the next seed.")) _seed = (int)Math.Min(int.MaxValue, _seed + 1L);
        ImGui.SameLine();
        if (ImGui.Button("Random"))
        {
            _seed = Random.Shared.Next(1_000_000);
            _model.Generate((ulong)_seed);
        }
        Tip("Pick a seed at random and compose from it.");

        ImGui.Spacing();
        ImGui.BeginDisabled(status.Playing);
        if (TransportButton("Play", Transport.Play)) _model.Play();
        Tip(status.Playing ? "The song is already playing. F5 plays it again from the start." : "Play the song from the start. Shortcut: F5.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.BeginDisabled(!status.Playing);
        if (TransportButton("Stop", Transport.Stop)) _model.Player.Stop();
        Tip(status.Playing ? "Stop the music at once. Shortcut: F6." : "Nothing is playing.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (TransportButton("End", Transport.End)) _model.Player.End();
        Tip("Finish the phrase, then play the outro and stop.");

        ImGui.Spacing();
        var tempo = _model.Project.Tempo;
        if (ImGui.SliderInt("Tempo", ref tempo, 60, 200, "%d BPM")) _model.SetTempo(tempo);
        Tip("How fast the song plays, in beats per minute.");
        var octave = _model.Project.Octave;
        if (ImGui.SliderInt("Octave", ref octave, -2, 2)) _model.SetOctave(octave);
        Tip("Move the whole song up or down by octaves.");

        ImGui.SeparatorText("Sections");
        foreach (var section in (SectionKind[])[SectionKind.A, SectionKind.B])
        {
            var current = status.Playing && status.Section == section;
            var played = current ? (float)(status.Position / _model.Arranged.Song[section].LengthTicks) : 0;
            if (ProgressButton($"Section {section}", $"{section}", new Vector2(150, 0), played, bold: current))
                _model.Player.GoTo(section);
            Tip($"Move to section {section} at the end of the phrase. Sections loop until you move on.");
            ImGui.SameLine();
        }
        ImGui.NewLine();
        ImGui.Text(status.PendingSection is { } next ? $"{next} starts with the next phrase" : " ");

        ImGui.SeparatorText("Stingers");
        StingerButton(StingerKind.Victory, "Victory", status);
        Tip("Play a short winning fanfare over the music.");
        ImGui.SameLine();
        StingerButton(StingerKind.LevelUp, "Level up", status);
        Tip("Play a short rising jingle over the music.");
        ImGui.SameLine();
        StingerButton(StingerKind.GameOver, "Game over", status);
        Tip("Play a short falling jingle over the music.");
        ImGui.SameLine();
        var ducked = status.Playing ? (ImGui.GetTime() - _duckStart) / DuckSeconds : 1;
        if (ProgressButton("Dialog", "Dialog", default, ducked < 1 ? (float)ducked : 0))
        {
            _model.Player.Duck(seconds: DuckSeconds);
            _duckStart = ImGui.GetTime();
        }
        Tip("Lower the music for two seconds, as for a line of dialogue.");
        for (var i = 0; i < MoreStingers.Length; i++)
        {
            var (kind, label, tip) = MoreStingers[i];
            if (i % 5 != 0) ImGui.SameLine();
            StingerButton(kind, label, status);
            Tip(tip);
        }

        ImGui.Spacing();
        if (ImGui.Button("Export WAV")) _model.Export();
        Tip("Save the current game state's mix as a WAV file, with a version that loops.");
    }

    private void StatePanel(PlayerStatus status)
    {
        ImGui.SeparatorText("Game state");
        // A change of state happens at the next bar line, so the bar now playing is the last one before it.
        var next = status.Playing && status.PendingState != status.State ? status.PendingState : null;
        var barPlayed = (float)(status.Position % Music.TicksPerBar / Music.TicksPerBar);
        foreach (var state in States)
        {
            var current = state.Name == status.State;
            var label = char.ToUpperInvariant(state.Name[0]) + state.Name[1..];
            var coming = state.Name == next;
            var amount = coming ? barPlayed : current ? 1 : 0;
            if (ProgressButton(label, state.Name, new Vector2(150, 40), amount, fromRight: coming, bold: current))
                _model.SetState(state);
            Tip($"Change the music to {state.Name} on the next bar. Shortcut: F{Array.IndexOf(States, state) + 1}.");
            if (state == GameState.Combat)
                _combatButton = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
            ImGui.SameLine();
        }
        ImGui.NewLine();
        ImGui.Text(status.PendingState is { } pending ? $"Changing to {pending} on the next bar" : " ");

        var intensity = status.Intensity;
        if (ImGui.SliderFloat("Intensity", ref intensity, 0, 1, "%.2f")) _model.Player.SetIntensity(intensity);
        Tip("How many layers play. A change of state sets it again.");

        ImGui.SeparatorText("Game simulator");
        var changed = ImGui.SliderFloat("Health", ref _health, 0, 1, "%.2f");
        Tip("The player's health. Below 0.30 the music switches to low health.");
        changed |= ImGui.Checkbox("Enemies nearby", ref _enemies);
        Tip("Switch the music to combat while enemies are near.");
        if (changed)
        {
            var wanted = _health < 0.3f ? GameState.LowHealth : _enemies ? GameState.Combat : GameState.Exploration;
            if (wanted.Name != (status.PendingState ?? status.State)) _model.SetState(wanted);
        }

        ImGui.SeparatorText("Layers");
        foreach (var role in Enum.GetValues<Role>())
        {
            ImGui.ProgressBar(status.LayerGains[(int)role], new Vector2(260, 0), "");
            Tip($"How loud the {role.ToString().ToLowerInvariant()} layer is right now. Layers fade in and out with intensity.");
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
