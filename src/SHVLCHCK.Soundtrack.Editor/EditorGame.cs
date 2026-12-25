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
    private static readonly string[] ShortcutStates = ["exploration", "combat", "low health"];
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

    // Beside the program: settings and the recovery file go in config, and projects go in projects by default.
    private static string ConfigFolder => Path.Combine(AppContext.BaseDirectory, "config");

    // The defaults that can be edited, from config/editor.json. The built-in ones stand in until it is read.
    private static EditorConfig Config { get; set; } = new();

    private static string DefaultProjectFolder => Path.Combine(AppContext.BaseDirectory, Config.Folders.Projects);

    // Version 0.2.1 and 0.2.2 used the folders Data and Projects. Rename them once, when the new ones are absent.
    private static void MoveOldFolders()
    {
        foreach (var (old, current) in (ReadOnlySpan<(string, string)>)
            [("Data", ConfigFolder), ("Projects", DefaultProjectFolder), ("SHVLCHCKSNDTRK", PackFolder)])
        {
            try
            {
                var from = Path.Combine(AppContext.BaseDirectory, old);
                if (Directory.Exists(from) && !Directory.Exists(current)) Directory.Move(from, current);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // The old folder stays where it is; the editor still starts.
            }
        }
    }

    // Where each kind of export goes by default, beside the program.
    private static string DefaultAutosaveFolder => Path.Combine(AppContext.BaseDirectory, Config.Folders.Autosave);

    private static string WavFolder => Path.Combine(AppContext.BaseDirectory, Config.Folders.Soundtracks);

    private static string PackFolder => Path.Combine(AppContext.BaseDirectory, Config.Folders.Packs);

    private static string MidiFolder => Path.Combine(AppContext.BaseDirectory, Config.Folders.Midi);

    // The folders exist from the first start.
    private static void CreateFolders()
    {
        try
        {
            Directory.CreateDirectory(ConfigFolder);
            Directory.CreateDirectory(DefaultProjectFolder);
            Directory.CreateDirectory(WavFolder);
            Directory.CreateDirectory(PackFolder);
            Directory.CreateDirectory(MidiFolder);
            Directory.CreateDirectory(DefaultAutosaveFolder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A folder that cannot be made is reported when something is saved there.
        }
    }

    // Versions up to 0.3.2 kept the recovery copy of unsaved work in the config folder. Move it, once, to where it
    // is kept now, so that it is still offered for recovery.
    private static void MoveAutosaveFromConfig(string folder)
    {
        foreach (var extension in (string[])[ProjectFile.Extension, ProjectFile.LegacyExtension])
        {
            try
            {
                var from = Path.Combine(ConfigFolder, "autosave" + extension);
                var to = Path.Combine(folder, "autosave" + extension);
                if (!File.Exists(from) || File.Exists(to)) continue;
                Directory.CreateDirectory(folder);
                File.Move(from, to);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // It stays where it is; the editor starts without offering it.
            }
        }
    }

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
    private Page _page = Page.Song;
    private Page? _wantedPage;

    // The tabs along the top.
    private enum Page { Project, Song, Mixer, Equalizer, Mood, States, Edit, Files }

    private static readonly Page[] TourPages = [Page.Song, Page.Mixer, Page.Equalizer, Page.Mood, Page.States, Page.Edit, Page.Files];
    private Waveform? _waveform;
    private readonly List<Xna.Color[]> _captures = [];
    private float _health = 1;
    private bool _enemies, _boss, _chased, _sneaking, _inSafePlace, _paused;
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
    private readonly Dictionary<string, string> _folderTexts = [];

    /// <param name="smokeScreenshot">
    /// When given, the editor plays, clicks Combat by itself, saves a screenshot to this path and exits.
    /// </param>
    /// <param name="look">The saved appearance, or null to read it from the settings file.</param>
    public EditorGame(string? smokeScreenshot = null, EditorSettings? look = null)
    {
        _smokeScreenshot = smokeScreenshot;
        // The unattended check must not touch the user's projects or recovery file.
        var scratch = smokeScreenshot is null ? null : Directory.CreateTempSubdirectory("shvlchck").FullName;
        Config = EditorConfig.Load(Path.Combine(ConfigFolder, EditorConfig.FileName), out var configProblem);
        _seed = Config.NewProject.Seed;
        if (smokeScreenshot is null && look is null)
        {
            MoveOldFolders();
            MoveOldProjectFolder();
        }
        // Portable: settings and the recovery file live in a config folder beside the program, not in the user profile.
        var appData = scratch ?? ConfigFolder;
        if (scratch is null) CopyOldAppData(appData);
        if (scratch is null && look is null)
        {
            CreateFolders();
            EditorConfig.EnsureFile(Path.Combine(ConfigFolder, EditorConfig.FileName));
        }
        _settingsPath = Path.Combine(appData, "settings.json");
        _settings = look ?? EditorSettings.Load(_settingsPath);
        var autosaveFolder = scratch ?? _settings.AutosaveFolder ?? DefaultAutosaveFolder;
        if (scratch is null && look is null) MoveAutosaveFromConfig(autosaveFolder);
        _model = new EditorModel(
            scratch ?? _settings.ProjectFolder ?? DefaultProjectFolder,
            autosaveFolder, Config);
        if (configProblem is not null) _model.Tell(configProblem);
        // The unattended check keeps its exports in its scratch folder.
        if (scratch is null) ApplyFolders(_settings);
        _ = new Xna.GraphicsDeviceManager(this) { PreferredBackBufferWidth = Config.Window.Width, PreferredBackBufferHeight = Config.Window.Height };
        var version = typeof(EditorGame).Assembly.GetName().Version;
        Window.Title = version is null ? "SHVLCHCK_SNDTRKEDTR" : $"SHVLCHCK_SNDTRKEDTR v{version.ToString(4)}";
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
        // The fonts are inside the program, so there is no Assets folder to ship beside it.
        AddFont(io, "Roboto-Regular.ttf", Config.Font.Size);
        Theme.Bold = AddFont(io, "Roboto-Bold.ttf", Config.Font.Size);
        Theme.Apply();
        MacClipboard.Attach();
        // The window cannot be made narrower than the editor.
        MacClipboard.SetMinimumSize(Window.Handle, MaxWidth, 1);
        _tooltips = _settings.Tooltips;
        Window.TextInput += (_, e) => { if (!char.IsControl(e.Character)) ImGui.GetIO().AddInputCharacter(e.Character); };
        _renderer = new ImGuiRenderer(GraphicsDevice);
        _output = new SoundtrackOutput(_model.Player.Render);
        // Events should arrive when the sound does: queued blocks plus the system mixer.
        _model.Player.OutputLatency = TimeSpan.FromMilliseconds(_output.FallbackReason is null ? Config.Audio.OutputLatencyMs : Config.Audio.FallbackLatencyMs);
    }

    // Adds a font stored in the program. Dear ImGui takes the memory and frees it itself, so it comes from its allocator.
    private static unsafe ImFontPtr AddFont(ImGuiIOPtr io, string name, float size)
    {
        using var stream = typeof(EditorGame).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"The font {name} is missing from the program.");
        var length = checked((int)stream.Length);
        var memory = ImGui.MemAlloc((nuint)length);
        stream.ReadExactly(new Span<byte>(memory, length));
        return io.Fonts.AddFontFromMemoryTTF(memory, length, size);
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

        // The bars beside the editor, when the window is wider than it, are black.
        GraphicsDevice.Clear(Xna.Color.Black);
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

    // The widest the editor gets, in the same units as the layout.
    private static int MaxWidth => Config.Window.ContentWidth;

    private void Layout(int width, int height)
    {
        var status = _model.Player.Status;
        Shortcuts();
        // The strip along the bottom is measured first, and the rest of the editor has what is left above it.
        var messages = Messages();
        // The editor is never wider than MaxWidth. A wider window shows black bars on either side of it.
        var shown = Math.Min(width, MaxWidth);
        var left = (width - shown) / 2;
        var strip = StripHeight(messages, shown, _page == Page.Project);
        ImGui.SetNextWindowPos(new Vector2(left, 0));
        ImGui.SetNextWindowSize(new Vector2(shown, height - strip));
        // Scroll bars appear when a large text size does not fit the window.
        // The room for a vertical scroll bar is kept, so that nothing on the right is hidden behind it.
        _contentWidth = Math.Max(shown - 40, MaxWidth - 40) - ImGui.GetStyle().ScrollbarSize;
        ImGui.SetNextWindowContentSize(new Vector2(_contentWidth, 0));
        // Controls line up with the Template box, which sits after its label.
        _comboLeft = ImGui.GetStyle().WindowPadding.X + ImGui.CalcTextSize("Template").X + ImGui.GetStyle().ItemSpacing.X;
        ImGui.Begin("editor", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.HorizontalScrollbar);
        RecoveryPopup();
        TopBar();
        // More room than usual above the tabs.
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 6);
        if (ImGui.BeginTabBar("tabs"))
        {
            // PROJECT is pinned to the left, and the last three tabs are pinned to the right.
            if (Tab(Page.Project, "The project's name, author and notices, and saving and loading.", ImGuiTabItemFlags.Leading))
            {
                ProjectBar();
                ImGui.EndTabItem();
            }
            if (Tab(Page.Song, "The template, genre and style, then generate a song from a seed, set its tempo and watch it play."))
            {
                SongPanel(status);
                ImGui.EndTabItem();
            }
            if (Tab(Page.Mixer, "Volume, pan, reverb and echo for each part."))
            {
                MixerPanel();
                ImGui.EndTabItem();
            }
            if (Tab(Page.Equalizer, "Raise or lower the bass, middle and treble of each part and of the whole mix."))
            {
                EqualizerPanel();
                ImGui.EndTabItem();
            }
            if (Tab(Page.Mood, "Change how the song feels, or play it in another version."))
            {
                ShapePanel();
                ImGui.EndTabItem();
            }
            if (Tab(Page.States, "Switch game states, play stingers and try the music against a pretend game."))
            {
                if (ImGui.BeginTable("columns", 2, ImGuiTableFlags.SizingStretchSame))
                {
                    ImGui.TableNextColumn();
                    StatePanel(status);
                    ImGui.TableNextColumn();
                    SimulatorPanel(status);
                    ImGui.EndTable();
                }
                ImGui.EndTabItem();
            }
            if (Tab(Page.Edit, "See and edit the notes of each part."))
            {
                NotesPanel(status);
                ImGui.EndTabItem();
            }
            if (Tab(Page.Files, "Draw the waveform, export audio, game packs and MIDI, import MIDI, and load a SoundFont."))
            {
                FilesPanel(status);
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
        }

        HelpPanel();
        NoticesPanel();
        OptionsPanel();
        ImGui.End();
        BottomStrip(status, messages, new Vector2(left, height - strip), new Vector2(shown, strip));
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

    // The room for the text on either side of the buttons, which are in the middle.
    private static float ZoneWidth(int width, float row)
    {
        var style = ImGui.GetStyle();
        return (width - (row * 3 + style.ItemSpacing.X * 2)) / 2 - style.WindowPadding.X - style.ItemSpacing.X;
    }

    private static float StripHeight(List<string> messages, int width, bool project)
    {
        var style = ImGui.GetStyle();
        PushStripFont();
        // The first row holds the buttons. On the PROJECT tab it also holds the messages, to the left of them.
        var row = ImGui.GetFrameHeight();
        var height = project
            ? StripPadding * 2 + Math.Max(row, MessagesHeight(messages, ZoneWidth(width, row)))
            : StripPadding * 2 + row + messages.Sum(message =>
                style.ItemSpacing.Y + ImGui.CalcTextSize(message, false, width - style.WindowPadding.X * 2).Y);
        ImGui.PopFont();
        return MathF.Ceiling(height);
    }

    private static float MessagesHeight(List<string> messages, float wrap) =>
        messages.Sum(message => ImGui.CalcTextSize(message, false, wrap).Y)
        + ImGui.GetStyle().ItemSpacing.Y * Math.Max(0, messages.Count - 1);

    // A strip fixed to the bottom of the window: the seed or a message on the left, the play, stop and end buttons
    // in the middle, and where the music is on the right. On the PROJECT tab the left says what has just been saved
    // or loaded. Messages about other things go under the row.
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
        var row = ImGui.GetFrameHeight();
        var line = ImGui.GetTextLineHeight();
        var gap = ImGui.GetStyle().ItemSpacing;
        var project = _page == Page.Project;
        var textTop = StripPadding + (row - line) / 2;

        // In the middle.
        ImGui.SetCursorPos(new Vector2((size.X - (row * 3 + gap.X * 2)) / 2, StripPadding));
        TransportButtons(status);

        if (project)
        {
            // On the left, wrapped to the room beside the buttons.
            var zone = ZoneWidth((int)size.X, row);
            var top = StripPadding + Math.Max(0, (row - MessagesHeight(messages, zone)) / 2);
            ImGui.PushTextWrapPos(padding.X + zone);
            ImGui.SetCursorPos(new Vector2(padding.X, top));
            foreach (var message in messages)
            {
                ImGui.SetCursorPosX(padding.X);
                ImGui.TextUnformatted(message);
            }
            ImGui.PopTextWrapPos();
        }
        else
        {
            if (_page != Page.Files)
            {
                ImGui.SetCursorPos(new Vector2(padding.X, textTop));
                SeedStatus(ZoneWidth((int)size.X, row));
                BeatText(status, size.X - padding.X, textTop, line);
            }
            var below = StripPadding + row + gap.Y;
            foreach (var message in messages)
            {
                ImGui.SetCursorPosY(below);
                ImGui.SetCursorPosX(Math.Max(padding.X, (size.X - ImGui.CalcTextSize(message).X) / 2));
                ImGui.TextWrapped(message);
                below = ImGui.GetCursorPosY() + gap.Y;
            }
        }
        ImGui.PopFont();
        ImGui.End();
    }

    // The seed, with as much of the song's genre, style, key and tempo as fits beside the buttons.
    private void SeedStatus(float room)
    {
        var song = _model.Project.Song;
        var style = _model.Project.Style;
        var key = $"{PitchNames[song.Tonic]} {song.Mode}";
        var tempo = $"{_model.PlayingTempo:0} BPM";
        var seed = $"Seed {song.Seed}";
        string[] options =
        [
            $"{seed}  |  {song.Genre}, {style}  |  {key}  |  {tempo}",
            $"{seed}  |  {key}  |  {tempo}",
            $"{seed}  |  {key}",
            seed,
        ];
        var text = options.FirstOrDefault(option => ImGui.CalcTextSize(option).X <= room) ?? seed;
        ImGui.Text(text);
        Tip($"{seed}: {song.Genre} in the {style} style, in {key}. Composed at {song.Bpm} BPM, playing at {tempo}.");
    }

    // Where the music is, at the right: the section, bar and beat, then a light for each beat of the bar.
    private void BeatText(PlayerStatus status, float right, float top, float line)
    {
        var text = status.Playing ? $"{status.Section}, bar {status.Bar}, beat {status.Beat}" : "Stopped";
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var radius = line * 0.28f;
        var lights = 4 * radius * 2 + 3 * gap;
        var textWidth = ImGui.CalcTextSize(text).X;
        var left = right - lights - gap - textWidth;

        ImGui.SetCursorPos(new Vector2(left, top));
        ImGui.Text(text);
        Tip("What the music is doing now.");

        ImGui.SetCursorPos(new Vector2(right - lights, top));
        var start = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(lights, line));
        var draw = ImGui.GetWindowDrawList();
        var white = ImGui.GetColorU32(Vector4.One);
        var red = ImGui.GetColorU32(new Vector4(0.9f, 0.1f, 0.1f, 1));
        for (var beat = 1; beat <= 4; beat++)
        {
            var centre = start + new Vector2(radius + (beat - 1) * (radius * 2 + gap), line / 2);
            if (status.Playing) draw.AddCircleFilled(centre, radius, beat == status.Beat ? red : white, 24);
            else
            {
                // Not playing: an empty light, a white ring on black.
                draw.AddCircleFilled(centre, radius, ImGui.GetColorU32(new Vector4(0, 0, 0, 1)), 24);
                draw.AddCircle(centre, radius - 0.75f, white, 24, 1.5f);
            }
        }
    }

    // Play, stop and finish, which are always in reach.
    private void TransportButtons(PlayerStatus status)
    {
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
    }

    // The title on the left, and the options and help buttons on the right.
    private void TopBar()
    {
        const string Name = "SHVLCHCK", Rest = "_SNDTRKEDTR";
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

        // Each button is as wide as its icon plus a little to click on, and the buttons are spaced so that exactly
        // 15 pixels show between one icon and the next.
        const float Gap = 15, Margin = 6;
        var frame = ImGui.GetFrameHeight();
        float[] widths = [frame * 0.48f + 1.5f + Margin * 2, frame * 0.676f + 3 + Margin * 2, frame * 0.72f + 2 + Margin * 2];
        var between = Gap - Margin * 2;
        var right = ImGui.GetStyle().WindowPadding.X + _contentWidth - widths.Sum() - between * 2;
        // The title sits a little lower than the buttons, so each button is put back at the top of the row.
        ImGui.SameLine(right, 0);
        ImGui.SetCursorPosY(rowTop);
        if (IconTab("notifications", Icon.Notice, widths[0], "Notifications: who owns this software, and under what license."))
            ImGui.OpenPopup("Notifications");
        ImGui.SameLine(0, between);
        ImGui.SetCursorPosY(rowTop);
        if (IconTab("options", Icon.Gear, widths[1], "Options: tooltips and where projects are saved.")) ImGui.OpenPopup("Options");
        ImGui.SameLine(0, between);
        ImGui.SetCursorPosY(rowTop);
        if (IconTab("help", Icon.Help, widths[2], "Help: the keyboard shortcuts.")) ImGui.OpenPopup("Help");
    }

    private static string Caps(Page page) => page.ToString().ToUpperInvariant();

    private enum Icon { Notice, Gear, Help }

    // A button with a drawn icon on it instead of a name.
    private static bool IconTab(string id, Icon icon, float width, string tip)
    {
        // No border, and the same background as the window.
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
        ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg]);
        var pressed = ImGui.Button($"##{id}", new Vector2(width, ImGui.GetFrameHeight()));
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
        Tip(tip);
        var centre = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var colour = ImGui.GetColorU32(ImGuiCol.Text);
        var draw = ImGui.GetWindowDrawList();
        var frame = ImGui.GetFrameHeight();
        switch (icon)
        {
            case Icon.Gear:
                var radius = frame * 0.26f;
                for (var tooth = 0; tooth < 8; tooth++)
                {
                    var direction = new Vector2(MathF.Cos(tooth * MathF.PI / 4), MathF.Sin(tooth * MathF.PI / 4));
                    draw.AddLine(centre + direction * radius * 0.8f, centre + direction * radius * 1.3f, colour, 3.2f);
                }
                draw.AddCircle(centre, radius * 0.9f, colour, 0, 2.4f);
                draw.AddCircle(centre, radius * 0.35f, colour, 0, 2);
                break;
            case Icon.Notice:
                // A page with a folded top corner and three lines of writing.
                var half = new Vector2(frame * 0.24f, frame * 0.31f);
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
                break;
            default:
                // A question mark in a circle, drawn rather than typed.
                var round = frame * 0.36f;
                draw.AddCircle(centre, round, colour, 0, 1.8f);
                draw.PathArcTo(centre + new Vector2(0, -round * 0.22f), round * 0.32f, -MathF.PI, MathF.PI / 2);
                draw.PathLineTo(centre + new Vector2(0, round * 0.28f));
                draw.PathStroke(colour, ImDrawFlags.None, 1.8f);
                draw.AddCircleFilled(centre + new Vector2(0, round * 0.6f), 1.4f, colour);
                break;
        }
        return pressed;
    }

    private bool Tab(Page page, string tip, ImGuiTabItemFlags flags = ImGuiTabItemFlags.None)
    {
        // The flag is only set for the unattended check, which visits each page.
        if (_wantedPage == page) flags |= ImGuiTabItemFlags.SetSelected;
        // PROJECT always has room for a dot after its name, so the tabs do not move when there is unsaved work.
        var room = page == Page.Project ? new string(' ', (int)Math.Ceiling(ImGui.GetFontSize() * 0.9f / ImGui.CalcTextSize(" ").X)) : "";
        var open = ImGui.BeginTabItem(Caps(page) + room + "###" + page, flags);
        if (page == Page.Project && _model.Dirty)
        {
            // A white dot at the right end of the tab.
            var radius = ImGui.GetFontSize() * 0.2f;
            var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.GetWindowDrawList().AddCircleFilled(
                new Vector2(max.X - ImGui.GetStyle().FramePadding.X - radius - 1, (min.Y + max.Y) / 2), radius,
                ImGui.GetColorU32(Vector4.One), 16);
        }
        Tip(tip);
        if (open) _page = page;
        return open;
    }

    // Panels that open in the middle of the window, with the editor behind them dimmed by a quarter.
    private static bool BeginPanel(string name)
    {
        ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        return ImGui.BeginPopupModal(name, ImGuiWindowFlags.AlwaysAutoResize);
    }

    private static void NoticesPanel()
    {
        if (!BeginPanel("Notifications")) return;
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 32);
        ImGui.TextUnformatted(Ownership.Notice);
        ImGui.PopTextWrapPos();
        ImGui.Spacing();
        CloseButton("Close the notifications.");
        ImGui.EndPopup();
    }

    // What each tab is for, shown at the top of the help.
    private static string TabHelp(Page page) => page switch
    {
        Page.Project => "Name the project and say who made it, then save it or open another. The notices say what you may do with the music.",
        Page.Song => "Pick a template, genre and style to start from, then compose a song from a seed number. The same seed in the same genre always gives the same song. Set the tempo and octave, move between the sections and watch the sound as it plays.",
        Page.Mixer => "Balance each part with volume and pan, add reverb and echo, and mute or solo parts.",
        Page.Equalizer => "Shape the sound of each part, and of the whole mix, with five bands from bass to treble.",
        Page.Mood => "Move the mood sliders, turn on a remix, or keep some parts and write new versions of the rest.",
        Page.States => "Try what a game would do: change the game state, play stingers, and watch the layers fade in and out.",
        Page.Edit => "Click in the piano roll to add or remove notes, and click a bar number to keep that bar when you make new variations.",
        _ => "Draw the waveform, then export audio, a game pack for your game, or MIDI. Each export goes in its own folder. Load a SoundFont for the Realistic style here too.",
    };

    private void HelpPanel()
    {
        if (!BeginPanel("Help")) return;
        ImGui.SeparatorText($"This tab: {Caps(_page)}");
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 32);
        ImGui.TextUnformatted(TabHelp(_page));
        ImGui.PopTextWrapPos();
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
        var tooltips = _settings.Tooltips;
        if (ImGui.Checkbox("Show tooltips", ref tooltips)) settings = settings with { Tooltips = tooltips };
        Tip("Explain each control when the pointer rests on it.");

        ImGui.SeparatorText("Folders");
        if (ImGui.IsWindowAppearing()) _folderTexts.Clear();
        settings = FolderRow(settings, "Save projects in", "projects", _model.ProjectFolder,
            "The folder that Save and Load start in. Each project can have its own folder inside it.", "projects", (o, f) => o with { ProjectFolder = f });
        settings = FolderRow(settings, "Save exported audio in", "soundtracks", _model.WavFolder,
            "The folder that exported .wav files go in.", "soundtracks", (o, f) => o with { SoundtrackFolder = f });
        settings = FolderRow(settings, "Save game packs in", "packs", _model.PackFolder,
            "The folder that exported game packs (.sndtrk files) go in.", "game packs", (o, f) => o with { PackFolder = f });
        settings = FolderRow(settings, "Save MIDI files in", "midi", _model.MidiFolder,
            "The folder that exported MIDI files go in.", "MIDI files", (o, f) => o with { MidiFolder = f });
        settings = FolderRow(settings, "Keep unsaved work in", "autosave", _model.AutosaveFolder,
            "The folder that the recovery copy of unsaved work is kept in.", "recovery copies", (o, f) => o with { AutosaveFolder = f });
        ImGui.TextDisabled($"Settings stay in {ConfigFolder}");
        Tip("These need to be found before the settings can be read, so this folder cannot be moved.");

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

    // Each kind of file goes where the settings say, or in its usual folder beside the program.
    private void ApplyFolders(EditorSettings settings)
    {
        _model.ProjectFolder = settings.ProjectFolder ?? DefaultProjectFolder;
        // A folder chosen in Options wins. Otherwise exports follow the project's own folder.
        _model.ClearExportFolders();
        if (settings.SoundtrackFolder is { } wav) _model.WavFolder = wav;
        if (settings.PackFolder is { } pack) _model.PackFolder = pack;
        if (settings.MidiFolder is { } midi) _model.MidiFolder = midi;
        _model.AutosaveFolder = settings.AutosaveFolder ?? DefaultAutosaveFolder;
    }

    // A heading, a box showing a folder, and buttons to browse for another or go back to the usual one.
    private EditorSettings FolderRow(EditorSettings settings, string label, string id, string current, string tip,
        string what, Func<EditorSettings, string?, EditorSettings> change)
    {
        ImGui.Text(label);
        var text = _folderTexts.TryGetValue(id, out var kept) && kept.Length > 0 ? kept : current;
        ImGui.SetNextItemWidth(480);
        ImGui.InputText($"##{id}Folder", ref text, 500);
        _folderTexts[id] = text;
        Tip(tip);
        if (ImGui.IsItemDeactivatedAfterEdit() && text.Trim().Trim('"') is { Length: > 0 } typed)
            settings = change(settings, typed);
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button($"Browse...##{id}"))
            Ask(() => FileDialogs.PickFolder($"Choose where {what} are saved", current), result =>
            {
                if (result.Path is { } path)
                {
                    _folderTexts[id] = path;
                    ChangeSettings(change(_settings, path));
                }
                else if (result.Error is { } error) _model.Tell(error);
            });
        Tip("Choose a folder on this computer.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button($"Default##{id}"))
        {
            _folderTexts.Remove(id);
            settings = change(settings, null);
        }
        Tip("Go back to the usual folder: the folder of the project you saved or opened.");
        return settings;
    }

    private void ChangeSettings(EditorSettings settings, bool save = true)
    {
        _settings = settings;
        _tooltips = settings.Tooltips;
        ApplyFolders(settings);
        _settingsChanged = true;
        if (!save) return;
        settings.Save(_settingsPath);
        _settingsChanged = false;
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
        if (project.EffectiveInstruments.Sampled && project.SoundFont is null)
            ImGui.TextWrapped("Realistic needs a SoundFont (.sf2). Load one on the FILES tab; until then a simple synth plays.");
    }

    // A heading in capitals, centered over the column it is in, like the headings on the PROJECT tab.
    private static void Section(string text)
    {
        text = text.ToUpperInvariant();
        ImGui.Spacing();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(text).X) / 2));
        ImGui.Text(text);
        ImGui.Spacing();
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
        (StingerKind.Failure, "Failure", "Play a low, falling figure for a wrong answer, a locked door or a failed quest."),
        (StingerKind.Reinforcements, "Reinforcements", "Play a rising call and drum roll for allies or a power-up arriving mid-fight."),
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

    private void MixerPanel()
    {
        var mix = _model.Project.Mix;
        var sampled = _model.Project.EffectiveInstruments.Sampled && _model.Project.SoundFont is not null;
        Section("Tempo and octave");
        var tempo = _model.Project.Tempo;
        ImGui.SetNextItemWidth(420);
        if (ImGui.SliderInt("Tempo", ref tempo, 60, 200, "%d BPM")) _model.SetTempo(tempo);
        Tip("How fast the song plays, in beats per minute.");
        var octave = _model.Project.Octave;
        ImGui.SetNextItemWidth(420);
        if (ImGui.SliderInt("Octave", ref octave, -2, 2)) _model.SetOctave(octave);
        Tip("Move the whole song up or down by octaves.");

        Section("Parts");
        // Fixed widths for the labels and check boxes, and equal shares of the rest for the sliders. Stretch columns
        // sized from their contents kept shrinking, because a slider that fills its column asks for no width of its own.
        if (ImGui.BeginTable("mixer", 7, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg | ImGuiTableFlags.NoSavedSettings))
        {
            var scale = ImGui.GetFontSize() / 16;
            ImGui.TableSetupColumn("Part", ImGuiTableColumnFlags.WidthFixed, 110 * scale);
            foreach (var heading in (string[])["Volume", "Pan", "Reverb", "Echo"])
                ImGui.TableSetupColumn(heading, ImGuiTableColumnFlags.WidthStretch, 1);
            ImGui.TableSetupColumn("Mute", ImGuiTableColumnFlags.WidthFixed, 60 * scale);
            ImGui.TableSetupColumn("Solo", ImGuiTableColumnFlags.WidthFixed, 60 * scale);
            ImGui.TableHeadersRow();
            foreach (var role in Enum.GetValues<Role>())
            {
                var channel = mix[role];
                var next = channel;
                ImGui.PushID((int)role);
                ImGui.TableNextColumn();
                ImGui.TextColored(PartColor(role), role.Label());
                Tip($"The {role.Label().ToLowerInvariant()} part.");
                ImGui.PushStyleColor(ImGuiCol.SliderGrab, PartColor(role));
                ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, PartColor(role));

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
                ImGui.PopStyleColor(2);
                ImGui.PopID();
                if (next != channel) _model.SetMix(_model.Project.Mix.With(role, next));
            }
            ImGui.EndTable();
        }

        mix = _model.Project.Mix;
        Section("Shared effects");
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

        Section("SoundFonts");
        ImGui.TextWrapped("The Realistic style plays through a SoundFont. Load one on the FILES tab. With a SoundFont " +
            "the echo and the per-part equalizer are not used, because every part comes out of one sampler; " +
            "the master equalizer still works.");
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
        for (var i = 0; i < ShortcutStates.Length; i++)
            if (ImGui.IsKeyPressed(ImGuiKey.F1 + i, false)) _model.SetState(_model.State(ShortcutStates[i]));
        if (!io.KeyCtrl) return;
        if (ImGui.IsKeyPressed(ImGuiKey.S, false) && _model.Dirty) BeginSave();
        // While typing, undo belongs to the text box.
        if (io.WantTextInput) return;
        if (ImGui.IsKeyPressed(ImGuiKey.Z, false)) _model.Undo();
        if (ImGui.IsKeyPressed(ImGuiKey.Y, false)) _model.Redo();
    }

    private void ProjectBar()
    {
        var project = _model.Project;
        // The heading and the row under it are centered across the page.
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var button = ImGui.GetStyle().FramePadding.X * 2;
        var rowWidth = 330 + gap * 2 + ImGui.CalcTextSize("SAVE").X + button + ImGui.CalcTextSize("LOAD").X + button;
        var middle = ImGui.GetStyle().WindowPadding.X + _contentWidth / 2;
        ImGui.SetCursorPosX(middle - ImGui.CalcTextSize("PROJECT").X / 2);
        Heading("PROJECT");
        ImGui.SetCursorPosX(middle - rowWidth / 2);
        ImGui.SetNextItemWidth(330);
        ImGui.InputText("##file", ref _name, 80);
        Tip("The name suggested when you save. Each project is a .SHVLCHCK_SNDTRK_project file.");
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null || !_model.Dirty);
        if (ImGui.Button("SAVE")) BeginSave();
        Tip(_model.Dirty ? $"Choose where to save this project. Shortcut: {Modifier}+S." : "Nothing to save yet. Make a change first.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button("LOAD")) ChooseProjectToLoad();
        Tip("Choose a saved project to open.");
        ImGui.EndDisabled();

        CreateFolderPrompt();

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

        ImGui.Spacing();
        string title = project.Name, description = project.Description, author = project.Author, version = project.Version,
            website = project.Website, notes = project.Notes, notices = project.Notices;
        var edited = false;
        var style = ImGui.GetStyle();
        var line = ImGui.GetTextLineHeight();
        // The description is as tall as the fields and the notes beside it.
        var notesLines = 8;
        var box = line + style.FramePadding.Y * 2 + style.ItemSpacing.Y;
        var descriptionHeight = 2 * (line + style.ItemSpacing.Y + box) + line * notesLines + style.FramePadding.Y * 2;
        if (ImGui.BeginTable("details", 2, ImGuiTableFlags.SizingStretchSame))
        {
            ImGui.TableNextColumn();
            // A little room is left on the right: a box's right border is drawn on the very edge of the column.
            var column = ImGui.GetContentRegionAvail().X - 4;
            var spacing = ImGui.GetStyle().ItemSpacing.X;
            // The version box is only as wide as its heading, and the name has the rest of the line.
            var versionWidth = ImGui.CalcTextSize("VERSION").X;
            edited |= Pair("NAME", "name", ref title, "What this project is called.", column - versionWidth - spacing,
                "VERSION", "version", ref version, "The version of this project, such as 1.0.0.", versionWidth, 4);
            var half = (column - spacing) / 2;
            edited |= Pair("AUTHOR", "author", ref author, "Who made this project.", half,
                "WEBSITE", "website", ref website, "Where to find this project or its author online.", half);
            edited |= Field("NOTES", "notes", ref notes, notesLines, "Anything you want to remember about this project.");
            ImGui.TableNextColumn();
            edited |= Field("DESCRIPTION", "description", ref description, 1, "What this project is.", descriptionHeight);
            ImGui.EndTable();
        }
        edited |= Field("NOTICES", "notices", ref notices, 3, "Credits and license notices for the music and any files you imported.");
        if (edited) _model.SetDetails(title, description, author, version, notes, notices, website);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        // Two points smaller than the rest, in light grey, as bullets with no space between them.
        ImGui.PushFont(ImGui.GetFont(), ImGui.GetStyle().FontSizeBase - 2);
        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.8f, 1));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 0));
        ImGui.Text("OWNERSHIP");
        foreach (var paragraph in Ownership.Notice.Split("\n\n"))
        {
            ImGui.Bullet();
            ImGui.SameLine();
            ImGui.TextWrapped(paragraph);
        }
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        ImGui.PopFont();
    }

    private static void Heading(string text)
    {
        ImGui.Text(text);
    }

    // The multi-line box being typed in, if any, and whether it has just been chosen.
    private string? _editing;
    private bool _chosen;

    // A box for longer text. Dear ImGui's own multi-line box cannot wrap lines, so the text is shown wrapped, and a
    // click turns the box into the editable one (which scrolls sideways) until the pointer goes elsewhere.
    private bool WrapBox(string id, ref string value, Vector2 size)
    {
        if (_editing != id)
        {
            var style = ImGui.GetStyle();
            ImGui.PushStyleColor(ImGuiCol.ChildBg, style.Colors[(int)ImGuiCol.FrameBg]);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, style.FramePadding);
            ImGui.BeginChild($"##{id}view", size, ImGuiChildFlags.Borders, ImGuiWindowFlags.None);
            if (value.Length > 0) ImGui.TextWrapped(value);
            ImGui.EndChild();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered() && ImGui.IsMouseClicked(0))
                (_editing, _chosen) = (id, true);
            return false;
        }

        if (_chosen) ImGui.SetKeyboardFocusHere();
        var changed = ImGui.InputTextMultiline($"##{id}", ref value, 4000, size);
        if (_chosen) _chosen = false;
        else if (!ImGui.IsItemActive()) _editing = null;
        return changed;
    }

    // Two single-line fields side by side: both headings on one line, then both boxes on the next. Each is put at an
    // exact place on the line, so that the second cannot end up wider or lower than the first.
    private bool Pair(
        string heading1, string id1, ref string value1, string tip1, float width1,
        string heading2, string id2, ref string value2, string tip2, float width2, float padding2 = -1)
    {
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var left = ImGui.GetCursorPosX();
        Heading(heading1);
        ImGui.SameLine(left + width1 + gap, 0);
        Heading(heading2);
        var changed = Box(id1, ref value1, tip1, width1);
        ImGui.SameLine(0, gap);
        changed |= Box(id2, ref value2, tip2, width2, padding2);
        return changed;
    }

    // A one-line text box of the given width. A box as narrow as its heading needs less room round its text.
    private static bool Box(string id, ref string value, string tip, float width, float padding = -1)
    {
        ImGui.SetNextItemWidth(width);
        if (padding >= 0) ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(padding, ImGui.GetStyle().FramePadding.Y));
        var changed = ImGui.InputText($"##{id}", ref value, 200);
        if (padding >= 0) ImGui.PopStyleVar();
        Tip(tip);
        return changed;
    }

    // A heading with a text box under it, as wide as the page. Several lines make the box taller.
    private bool Field(string heading, string id, ref string value, int lines, string tip, float height = 0, float width = -1)
    {
        Heading(heading);
        if (lines == 1 && height == 0) return Box(id, ref value, tip, width);
        var changed = WrapBox(id, ref value,
            new Vector2(-1, height > 0 ? height : ImGui.GetTextLineHeight() * lines + ImGui.GetStyle().FramePadding.Y * 2));
        Tip(tip);
        return changed;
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

    // The folder for this project's files: the project folder with the project's name.
    private string NamedFolder() => Path.Combine(_model.ProjectFolder, string.Concat(_name.Trim()
        .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)));

    private string? _askCreate;
    private bool _openCreate;

    // Saving starts in the project's own folder when there is one. When there is not, ask before making it.
    private void BeginSave()
    {
        if (_name.Trim().Length == 0) ChooseSaveLocation(_model.ProjectFolder);
        else if (Directory.Exists(NamedFolder())) ChooseSaveLocation(NamedFolder());
        else (_askCreate, _openCreate) = (NamedFolder(), true);
    }

    private void CreateFolderPrompt()
    {
        if (_askCreate is not { } folder) return;
        if (_openCreate)
        {
            ImGui.OpenPopup("Create project folder");
            _openCreate = false;
        }
        ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (!ImGui.BeginPopupModal("Create project folder", ImGuiWindowFlags.AlwaysAutoResize)) return;
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 28);
        ImGui.TextUnformatted($"There is no folder for this project yet. Create {folder}? Its audio, game packs, MIDI and SoundFonts start there.");
        ImGui.PopTextWrapPos();
        ImGui.Spacing();
        if (ImGui.Button("Create it", new Vector2(120, 0)))
        {
            _askCreate = null;
            ImGui.CloseCurrentPopup();
            var start = folder;
            try
            {
                Directory.CreateDirectory(folder);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _model.Tell($"Could not create {folder}: {e.Message}");
                start = _model.ProjectFolder;
            }
            ChooseSaveLocation(start);
        }
        Tip("Make the folder and save into it.");
        ImGui.SameLine();
        if (ImGui.Button("Not now", new Vector2(120, 0)))
        {
            _askCreate = null;
            ImGui.CloseCurrentPopup();
            ChooseSaveLocation(_model.ProjectFolder);
        }
        Tip($"Save in {_model.ProjectFolder} instead.");
        ImGui.EndPopup();
    }

    private void ChooseSaveLocation(string startFolder)
    {
        var name = string.Concat(_name.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        var suggested = (name.Length == 0 ? "untitled" : name) + ProjectFile.Extension;
        Ask(() => FileDialogs.Save("Save project", startFolder, suggested, ProjectFile.Extension, "Soundtrack project"),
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
        Ask(() => FileDialogs.Open("Load project", _model.ProjectFolder, ProjectFile.Extension, "Soundtrack project", ProjectFile.LegacyExtension),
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
        var folder = Path.GetDirectoryName(current.Trim().Trim('"')) is { Length: > 0 } known
            ? known
            : _model.ProjectDataFolder ?? _model.ProjectFolder;
        Ask(() => FileDialogs.Open(title, folder, extension, kind), result =>
        {
            if (result.Path is { } path) picked(path);
            else if (result.Error is { } error) _model.Tell(error);
        });
    }

    private unsafe void SongPanel(PlayerStatus status)
    {
        Section("Starting point");
        SoundBar();
        Section("Song");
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

        Section("Sections");
        foreach (var section in (SectionKind[])[SectionKind.A, SectionKind.B, SectionKind.C, SectionKind.Break])
        {
            var current = status.Playing && status.Section == section;
            var played = current ? (float)(status.Position / _model.Arranged.Song[section].LengthTicks) : 0;
            if (ProgressButton($"Section {section}", $"{section}", new Vector2(150, 0), played, bold: current))
                _model.Player.GoTo(section);
            Tip(section == SectionKind.Break
                ? "Play the four bar break at the end of the phrase, then go back to A. It is not part of the usual loop."
                : $"Move to section {section} at the end of the phrase. The song plays A, B, A, C and repeats.");
            ImGui.SameLine();
        }
        ImGui.NewLine();
        ImGui.Text(status.PendingSection is { } next ? $"{next} starts with the next phrase" : " ");

        Section("Live waveform");
        LiveWaveform(status);

        Section("Whole song");
        SongWaveform(status);
    }

    private void StatePanel(PlayerStatus status)
    {
        Section("Game state");
        // A change of state happens at the next bar line, so the bar now playing is the last one before it.
        var next = status.Playing && status.PendingState != status.State ? status.PendingState : null;
        var barPlayed = (float)(status.Position % Music.TicksPerBar / Music.TicksPerBar);
        var shown = 0;
        foreach (var state in _model.States)
        {
            if (shown++ % 3 != 0) ImGui.SameLine(); // three to a row so the buttons stay inside the left column
            var current = state.Name == status.State;
            var label = char.ToUpperInvariant(state.Name[0]) + state.Name[1..];
            var coming = state.Name == next;
            var amount = coming ? barPlayed : current ? 1 : 0;
            if (ProgressButton(label, state.Name, new Vector2(150, 40), amount, fromRight: coming, bold: current))
                _model.SetState(state);
            var shortcut = Array.IndexOf(ShortcutStates, state.Name);
            Tip($"Change the music to {state.Name} on the next bar." + (shortcut >= 0 ? $" Shortcut: F{shortcut + 1}." : ""));
            if (state.Name == "combat")
                _combatButton = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        }
        ImGui.Text(status.PendingState is { } pending ? $"Changing to {pending} on the next bar" : " ");

        var intensity = status.Intensity;
        ImGui.SetNextItemWidth(300);
        if (ImGui.SliderFloat("Intensity", ref intensity, 0, 1, "%.2f")) _model.Player.SetIntensity(intensity);
        Tip("How many layers play. A change of state sets it again.");

        Section("Stingers");
        StingerButton(StingerKind.Victory, "Victory", status);
        StingerTip(StingerKind.Victory, "Play a short winning fanfare over the music.");
        ImGui.SameLine();
        StingerButton(StingerKind.LevelUp, "Level up", status);
        StingerTip(StingerKind.LevelUp, "Play a short rising jingle over the music.");
        ImGui.SameLine();
        StingerButton(StingerKind.GameOver, "Game over", status);
        StingerTip(StingerKind.GameOver, "Play a short falling jingle over the music.");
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
            // Four to a row at most, and fewer when the next would not fit before the simulator column.
            if (i % 4 != 0)
            {
                ImGui.SameLine();
                if (ImGui.GetContentRegionAvail().X < ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2) ImGui.NewLine();
            }
            StingerButton(kind, label, status);
            StingerTip(kind, tip);
        }
    }

    private void SimulatorPanel(PlayerStatus status)
    {
        Section("Game simulator");
        ImGui.SetNextItemWidth(300);
        var changed = ImGui.SliderFloat("Health", ref _health, 0, 1, "%.2f");
        Tip("The player's health. Below 0.30 the music switches to low health.");
        changed |= ImGui.Checkbox("Enemies nearby", ref _enemies);
        Tip("Switch the music to combat while enemies are near.");
        changed |= ImGui.Checkbox("Boss fight", ref _boss);
        Tip("A boss is fighting the player. Every part plays, counter-melody included.");
        changed |= ImGui.Checkbox("Being chased", ref _chased);
        Tip("Something is chasing the player: a driving mix with no melody.");
        changed |= ImGui.Checkbox("Sneaking", ref _sneaking);
        Tip("The player is sneaking: bass and light percussion only.");
        changed |= ImGui.Checkbox("In a safe place", ref _inSafePlace);
        Tip("A town, shop or save room: harmony and melody only.");
        changed |= ImGui.Checkbox("Game paused", ref _paused);
        Tip("The game is paused: a quiet, muffled mix.");
        var (state, reason) = StateSimulator.Choose(new GameSituation(_health, _enemies, _boss, _chased, _sneaking, _inSafePlace, _paused));
        ImGui.TextWrapped($"State: {state}, because {reason}.");
        Tip($"The first rule that matches wins, in this order: {StateSimulator.Order}.");
        if (changed)
        {
            var wanted = _model.State(state);
            if (wanted.Name != (status.PendingState ?? status.State)) _model.SetState(wanted);
        }

        Section("Layers");
        foreach (var role in Enum.GetValues<Role>())
        {
            ImGui.PushStyleColor(ImGuiCol.PlotHistogram, PartColor(role));
            ImGui.ProgressBar(status.LayerGains[(int)role], new Vector2(260, 0), "");
            ImGui.PopStyleColor();
            Tip($"How loud the {role.Label().ToLowerInvariant()} layer is right now. Layers fade in and out with intensity.");
            ImGui.SameLine();
            ImGui.TextColored(PartColor(role), role.Label());
        }
    }

    // Captures each tab, then writes the pictures at the end, because creating textures mid-run
    // upsets later frames.
    private void Tour(int width, int height)
    {
        const int First = 280, Each = 30;
        // The Combat button the run presses is on the STATES tab, so that is where it starts.
        if (_frame < First)
        {
            _wantedPage = _frame is > 0 and < 5 ? Page.States : null;
            return;
        }
        var (tab, frame) = Math.DivRem(_frame - First, Each);
        _wantedPage = frame is > 0 and < 4 ? TourPages[tab] : null;
        if (tab == TourPages.Length - 1 && frame == 5) _waveform = _model.Waveform();
        if (frame != Each - 1) return;
        _captures.Add(Capture(width, height));
        if (tab == TourPages.Length - 1) FinishSmokeRun(width, height);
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
        string[] names = [".png", ".mixer.png", ".equalizer.png", ".shape.png", ".states.png", ".notes.png", ".files.png"];
        for (var i = 0; i < names.Length; i++)
            Save(_captures[i], Path.ChangeExtension(_smokeScreenshot!, names[i]), width, height);
        var status = _model.Player.Status;
        Console.WriteLine($"state={status.State} playing={status.Playing} section={status.Section} bar={status.Bar} tab={_page} " +
            $"fallback={_output?.FallbackReason ?? "none"} error={_output?.Error?.Message ?? "none"}");
        Exit();
    }
}
