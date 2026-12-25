// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;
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
    private static readonly (GuiKey Key, Keys Source)[] EditKeys =
    [
        (GuiKey.Backspace, Keys.Back), (GuiKey.Delete, Keys.Delete), (GuiKey.Enter, Keys.Enter),
        (GuiKey.LeftArrow, Keys.Left), (GuiKey.RightArrow, Keys.Right), (GuiKey.Tab, Keys.Tab),
        (GuiKey.Escape, Keys.Escape), (GuiKey.A, Keys.A), (GuiKey.Z, Keys.Z), (GuiKey.Y, Keys.Y),
        (GuiKey.UpArrow, Keys.Up), (GuiKey.DownArrow, Keys.Down), (GuiKey.Space, Keys.Space),
        (GuiKey.S, Keys.S), (GuiKey.F1, Keys.F1), (GuiKey.F2, Keys.F2), (GuiKey.F3, Keys.F3),
        (GuiKey.F5, Keys.F5), (GuiKey.F6, Keys.F6), (GuiKey.C, Keys.C), (GuiKey.V, Keys.V),
        (GuiKey.X, Keys.X), (GuiKey.Home, Keys.Home), (GuiKey.End, Keys.End),
    ];

    // The key held for shortcuts: the interface takes the Command key for it on a Mac.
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

    // Settings, projects and exports live beside the program. Where that folder cannot be written to, such as a Mac
    // app opened straight from Downloads or a program in a protected folder, nothing would be saved, so say so at once.
    internal static string? WriteProblem(string folder)
    {
        try
        {
            var probe = Path.Combine(folder, $".write-test-{Environment.ProcessId}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"The folder {folder} cannot be written to, so settings and projects will not be saved. "
                + "Move the program to a folder you can write to, such as one in your own folder, and open it from there.";
        }
    }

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
    private GuiRenderer _renderer = null!;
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
        var folderProblem = scratch is null && look is null ? WriteProblem(AppContext.BaseDirectory) : null;
        if (configProblem is not null || folderProblem is not null) _model.Tell(string.Join(" ", new[] { configProblem, folderProblem }.OfType<string>()));
        // The unattended check keeps its exports in its scratch folder.
        if (scratch is null) ApplyFolders(_settings);
        _ = new Xna.GraphicsDeviceManager(this) { PreferredBackBufferWidth = Config.Window.Width, PreferredBackBufferHeight = Config.Window.Height };
        var version = typeof(EditorGame).Assembly.GetName().Version;
        Window.Title = version is null ? "SHVLCHCK_SNDTRKEDTR" : $"SHVLCHCK_SNDTRKEDTR v{version.ToString(4)}";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        _model.Player.Event += OnMusicEvent;
    }

    protected override void LoadContent()
    {
        Gui.CreateContext();
        // The fonts are inside the program, so there is no Assets folder to ship beside it.
        AddFont("Roboto-Regular.ttf", Config.Font.Size, 1.015f);
        Theme.Bold = AddFont("Roboto-Bold.ttf", Config.Font.Size, 1.04f);
        Theme.Apply();
        SystemClipboard.Attach();
        // The window cannot be made narrower than the editor.
        SystemClipboard.SetMinimumSize(Window.Handle, MaxWidth, 1);
        _tooltips = _settings.Tooltips;
        Window.TextInput += (_, e) => { if (!char.IsControl(e.Character)) Gui.GetIO().AddInputCharacter(e.Character); };
        _renderer = new GuiRenderer(GraphicsDevice);
        _output = new SoundtrackOutput(_model.Player.Render);
        // Events should arrive when the sound does: queued blocks plus the system mixer.
        _model.Player.OutputLatency = TimeSpan.FromMilliseconds(_output.FallbackReason is null ? Config.Audio.OutputLatencyMs : Config.Audio.FallbackLatencyMs);
    }

    // Adds a font stored in the program. The letters are spaced a little wider than the font says, as they were in
    // the interface this one replaced, so that lines of text break in the same places.
    private static GuiFont AddFont(string name, float size, float advanceScale)
    {
        using var stream = typeof(EditorGame).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"The font {name} is missing from the program.");
        var data = new byte[checked((int)stream.Length)];
        stream.ReadExactly(data);
        return Gui.AddFont(data, size, advanceScale);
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
        var io = Gui.GetIO();
        // Everything is laid out in units that are Scale points wide. Fonts are drawn for the real pixels.
        var scale = _settings.Scale * density;
        io.DisplaySize = new Vector2(width / scale, height / scale);
        io.PixelsPerUnit = scale;
        io.DeltaTime = Math.Max((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240);
        ReadInput(io);

        Gui.NewFrame();
        Layout((int)(width / scale), (int)(height / scale));
        var lists = Gui.Render();

        // The bars beside the editor, when the window is wider than it, are black.
        GraphicsDevice.Clear(Xna.Color.Black);
        _renderer.Render(Gui.Atlas, lists, width, height, scale);

        _frame++;

        if (_smokeScreenshot is not null) Tour(width, height);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _model.Autosave();
        // An export that is still running gets time to finish, so that closing the editor does not leave a half-written file.
        _model.WaitForJob(TimeSpan.FromSeconds(60));
        _output?.Dispose();
        _output = null;
    }

    // On Windows the AltGr key, which types characters such as @ and { on many layouts, reports as Control plus the
    // right Alt. That is not the shortcut key, so it must not stop the text boxes taking the character.
    internal static bool ControlHeld(bool left, bool right, bool rightAlt) =>
        right || left && !(rightAlt && OperatingSystem.IsWindows());

    private void ReadInput(GuiIO io)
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

        io.MousePos = position;
        io.MouseDown = pressed;
        io.MouseWheel += (mouse.ScrollWheelValue - _wheel) / 120f;
        _wheel = mouse.ScrollWheelValue;
        foreach (var (key, source) in EditKeys) io.SetKey(key, IsActive && keyboard.IsKeyDown(source));
        io.SetKey(GuiKey.ModCtrl,
            IsActive && ControlHeld(keyboard.IsKeyDown(Keys.LeftControl), keyboard.IsKeyDown(Keys.RightControl), keyboard.IsKeyDown(Keys.RightAlt)));
        // The Command key on a Mac, which the interface uses there for copy, paste, undo and the like.
        io.SetKey(GuiKey.ModSuper,
            IsActive && (keyboard.IsKeyDown(Keys.LeftWindows) || keyboard.IsKeyDown(Keys.RightWindows)));
        io.SetKey(GuiKey.ModShift,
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
        Gui.SetNextWindowPos(new Vector2(left, 0));
        Gui.SetNextWindowSize(new Vector2(shown, height - strip));
        // Scroll bars appear when a large text size does not fit the window.
        // The room for a vertical scroll bar is kept, so that nothing on the right is hidden behind it.
        _contentWidth = Math.Max(shown - 40, MaxWidth - 40) - Gui.GetStyle().ScrollbarSize;
        Gui.SetNextWindowContentSize(new Vector2(_contentWidth, 0));
        // Controls line up with the Template box, which sits after its label.
        _comboLeft = Gui.GetStyle().WindowPadding.X + Gui.CalcTextSize("Template").X + Gui.GetStyle().ItemSpacing.X;
        Gui.Begin("editor", GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoResize | GuiWindowFlags.NoCollapse
            | GuiWindowFlags.NoMove | GuiWindowFlags.HorizontalScrollbar);
        RecoveryPopup();
        TopBar();
        // The export that is running stays in view on every tab. The FILES tab shows it under its own buttons.
        if (_page != Page.Files) JobBar();
        // More room than usual above the tabs.
        Gui.SetCursorPosY(Gui.GetCursorPosY() + 6);
        if (Gui.BeginTabBar("tabs"))
        {
            // PROJECT is pinned to the left, and the last three tabs are pinned to the right.
            if (Tab(Page.Project, "The project's name, author and notices, and saving and loading.", GuiTabItemFlags.Leading))
            {
                ProjectBar();
                Gui.EndTabItem();
            }
            if (Tab(Page.Song, "The template, genre and style, then generate a song from a seed, set its tempo and watch it play."))
            {
                SongPanel(status);
                Gui.EndTabItem();
            }
            if (Tab(Page.Mixer, "Volume, pan, reverb and echo for each part."))
            {
                MixerPanel();
                Gui.EndTabItem();
            }
            if (Tab(Page.Equalizer, "Raise or lower the bass, middle and treble of each part and of the whole mix."))
            {
                EqualizerPanel();
                Gui.EndTabItem();
            }
            if (Tab(Page.Mood, "Change how the song feels, or play it in another version."))
            {
                ShapePanel();
                Gui.EndTabItem();
            }
            if (Tab(Page.States, "Switch game states, play stingers and try the music against a pretend game."))
            {
                if (Gui.BeginTable("columns", 2, GuiTableFlags.SizingStretchSame))
                {
                    Gui.TableNextColumn();
                    StatePanel(status);
                    Gui.TableNextColumn();
                    SimulatorPanel(status);
                    Gui.EndTable();
                }
                Gui.EndTabItem();
            }
            if (Tab(Page.Edit, "See and edit the notes of each part."))
            {
                NotesPanel(status);
                Gui.EndTabItem();
            }
            if (Tab(Page.Files, "Draw the waveform, export audio, game packs and MIDI, import MIDI, and load a SoundFont."))
            {
                FilesPanel(status);
                Gui.EndTabItem();
            }
            Gui.EndTabBar();
        }

        HelpPanel();
        PackPanel();
        NoticesPanel();
        OptionsPanel();
        Gui.End();
        BottomStrip(status, messages, new Vector2(left, height - strip), new Vector2(shown, strip));
    }

    // The space above and below the text in the bottom strip.
    private const float StripPadding = 12;

    // The bottom strip's text is a quarter larger than the rest.
    private static void PushStripFont() => Gui.PushFont(Gui.GetFont(), Gui.GetStyle().FontSizeBase * 1.25f);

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
        var style = Gui.GetStyle();
        return (width - (row * 3 + style.ItemSpacing.X * 2)) / 2 - style.WindowPadding.X - style.ItemSpacing.X;
    }

    private static float StripHeight(List<string> messages, int width, bool project)
    {
        var style = Gui.GetStyle();
        PushStripFont();
        // The first row holds the buttons. On the PROJECT tab it also holds the messages, to the left of them.
        var row = Gui.GetFrameHeight();
        var height = project
            ? StripPadding * 2 + Math.Max(row, MessagesHeight(messages, ZoneWidth(width, row)))
            : StripPadding * 2 + row + messages.Sum(message =>
                style.ItemSpacing.Y + Gui.CalcTextSize(message, false, width - style.WindowPadding.X * 2).Y);
        Gui.PopFont();
        return MathF.Ceiling(height);
    }

    private static float MessagesHeight(List<string> messages, float wrap) =>
        messages.Sum(message => Gui.CalcTextSize(message, false, wrap).Y)
        + Gui.GetStyle().ItemSpacing.Y * Math.Max(0, messages.Count - 1);

    // A strip fixed to the bottom of the window: the seed or a message on the left, the play, stop and end buttons
    // in the middle, and where the music is on the right. On the PROJECT tab the left says what has just been saved
    // or loaded. Messages about other things go under the row.
    private void BottomStrip(PlayerStatus status, List<string> messages, Vector2 position, Vector2 size)
    {
        var padding = new Vector2(Gui.GetStyle().WindowPadding.X, 0);
        Gui.SetNextWindowPos(position);
        Gui.SetNextWindowSize(size);
        Gui.PushStyleVar(GuiStyleVar.WindowPadding, padding);
        Gui.PushStyleVar(GuiStyleVar.WindowMinSize, Vector2.One);
        Gui.Begin("status", GuiWindowFlags.NoDecoration | GuiWindowFlags.NoMove
            | GuiWindowFlags.NoFocusOnAppearing | GuiWindowFlags.NoBringToFrontOnFocus);
        Gui.PopStyleVar(2);
        Gui.GetWindowDrawList().AddLine(position + new Vector2(padding.X, 0.5f),
            position + new Vector2(size.X - padding.X, 0.5f), Gui.GetColorU32(GuiCol.Separator));

        PushStripFont();
        var row = Gui.GetFrameHeight();
        var line = Gui.GetTextLineHeight();
        var gap = Gui.GetStyle().ItemSpacing;
        var project = _page == Page.Project;
        var textTop = StripPadding + (row - line) / 2;

        // In the middle.
        Gui.SetCursorPos(new Vector2((size.X - (row * 3 + gap.X * 2)) / 2, StripPadding));
        TransportButtons(status);

        if (project)
        {
            // On the left, wrapped to the room beside the buttons.
            var zone = ZoneWidth((int)size.X, row);
            var top = StripPadding + Math.Max(0, (row - MessagesHeight(messages, zone)) / 2);
            Gui.PushTextWrapPos(padding.X + zone);
            Gui.SetCursorPos(new Vector2(padding.X, top));
            foreach (var message in messages)
            {
                Gui.SetCursorPosX(padding.X);
                Gui.TextUnformatted(message);
            }
            Gui.PopTextWrapPos();
        }
        else
        {
            if (_page != Page.Files)
            {
                Gui.SetCursorPos(new Vector2(padding.X, textTop));
                SeedStatus(ZoneWidth((int)size.X, row));
                BeatText(status, size.X - padding.X, textTop, line);
            }
            var below = StripPadding + row + gap.Y;
            foreach (var message in messages)
            {
                Gui.SetCursorPosY(below);
                Gui.SetCursorPosX(Math.Max(padding.X, (size.X - Gui.CalcTextSize(message).X) / 2));
                Gui.TextWrapped(message);
                below = Gui.GetCursorPosY() + gap.Y;
            }
        }
        Gui.PopFont();
        Gui.End();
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
        var text = options.FirstOrDefault(option => Gui.CalcTextSize(option).X <= room) ?? seed;
        Gui.Text(text);
        Tip($"{seed}: {song.Genre} in the {style} style, in {key}. Composed at {song.Bpm} BPM, playing at {tempo}.");
    }

    // Where the music is, at the right: the section, bar and beat, then a light for each beat of the bar.
    private void BeatText(PlayerStatus status, float right, float top, float line)
    {
        var text = status.Playing ? $"{status.Section}, bar {status.Bar}, beat {status.Beat}" : "Stopped";
        var gap = Gui.GetStyle().ItemSpacing.X;
        var radius = line * 0.28f;
        var lights = 4 * radius * 2 + 3 * gap;
        var textWidth = Gui.CalcTextSize(text).X;
        var left = right - lights - gap - textWidth;

        Gui.SetCursorPos(new Vector2(left, top));
        Gui.Text(text);
        Tip("What the music is doing now.");

        Gui.SetCursorPos(new Vector2(right - lights, top));
        var start = Gui.GetCursorScreenPos();
        Gui.Dummy(new Vector2(lights, line));
        var draw = Gui.GetWindowDrawList();
        var white = Gui.GetColorU32(Vector4.One);
        var red = Gui.GetColorU32(new Vector4(0.9f, 0.1f, 0.1f, 1));
        for (var beat = 1; beat <= 4; beat++)
        {
            var centre = start + new Vector2(radius + (beat - 1) * (radius * 2 + gap), line / 2);
            if (status.Playing) draw.AddCircleFilled(centre, radius, beat == status.Beat ? red : white, 24);
            else
            {
                // Not playing: an empty light, a white ring on black.
                draw.AddCircleFilled(centre, radius, Gui.GetColorU32(new Vector4(0, 0, 0, 1)), 24);
                draw.AddCircle(centre, radius - 0.75f, white, 24, 1.5f);
            }
        }
    }

    // Play, stop and finish, which are always in reach.
    private void TransportButtons(PlayerStatus status)
    {
        Gui.BeginDisabled(status.Playing);
        if (TransportButton("Play", Transport.Play)) _model.Play();
        Tip(status.Playing ? "The song is already playing. F5 plays it again from the start." : "Play the song from the start. Shortcut: F5.");
        Gui.EndDisabled();
        Gui.SameLine();
        Gui.BeginDisabled(!status.Playing);
        if (TransportButton("Stop", Transport.Stop)) _model.Player.Stop();
        Tip(status.Playing ? "Stop the music at once. Shortcut: F6." : "Nothing is playing.");
        Gui.EndDisabled();
        Gui.SameLine();
        if (TransportButton("End", Transport.End)) _model.Player.End();
        Tip("Finish the phrase, then play the outro and stop.");
    }

    // The title on the left, and the options and help buttons on the right.
    private void TopBar()
    {
        const string Name = "SHVLCHCK", Rest = "_SNDTRKEDTR";
        var rowTop = Gui.GetCursorPosY();
        var rowHeight = Gui.GetFrameHeight();
        // A quarter larger than the rest of the text, with the name in bold, centered as one title.
        var size = Gui.GetStyle().FontSizeBase * 1.25f;
        Gui.PushFont(Theme.Bold, size);
        var nameWidth = Gui.CalcTextSize(Name).X;
        Gui.PopFont();
        Gui.PushFont(Gui.GetFont(), size);
        var titleWidth = nameWidth + Gui.CalcTextSize(Rest).X;
        Gui.SetCursorPos(new Vector2(
            Gui.GetStyle().WindowPadding.X + (_contentWidth - titleWidth) / 2,
            rowTop + (rowHeight - Gui.GetFontSize()) / 2));
        Gui.PushFont(Theme.Bold, size);
        Gui.Text(Name);
        Gui.PopFont();
        Gui.SameLine(0, 0);
        Gui.Text(Rest);
        Gui.PopFont();

        // Each button is as wide as its icon plus a little to click on, and the buttons are spaced so that exactly
        // 15 pixels show between one icon and the next.
        const float Gap = 15, Margin = 6;
        var frame = Gui.GetFrameHeight();
        float[] widths = [frame * 0.48f + 1.5f + Margin * 2, frame * 0.676f + 3 + Margin * 2, frame * 0.72f + 2 + Margin * 2];
        var between = Gap - Margin * 2;
        var right = Gui.GetStyle().WindowPadding.X + _contentWidth - widths.Sum() - between * 2;
        // The title sits a little lower than the buttons, so each button is put back at the top of the row.
        Gui.SameLine(right, 0);
        Gui.SetCursorPosY(rowTop);
        if (IconTab("notifications", Icon.Notice, widths[0], "Notifications: who owns this software, and under what license."))
            Gui.OpenPopup("Notifications");
        Gui.SameLine(0, between);
        Gui.SetCursorPosY(rowTop);
        if (IconTab("options", Icon.Gear, widths[1], "Options: tooltips and where projects are saved.")) Gui.OpenPopup("Options");
        Gui.SameLine(0, between);
        Gui.SetCursorPosY(rowTop);
        if (IconTab("help", Icon.Help, widths[2], "Help: the keyboard shortcuts.")) Gui.OpenPopup("Help");
    }

    private static string Caps(Page page) => page.ToString().ToUpperInvariant();

    private enum Icon { Notice, Gear, Help }

    // A button with a drawn icon on it instead of a name.
    private static bool IconTab(string id, Icon icon, float width, string tip)
    {
        // No border, and the same background as the window.
        Gui.PushStyleVar(GuiStyleVar.FrameBorderSize, 0);
        Gui.PushStyleColor(GuiCol.Button, Gui.GetStyle().Colors[(int)GuiCol.WindowBg]);
        var pressed = Gui.Button($"##{id}", new Vector2(width, Gui.GetFrameHeight()));
        Gui.PopStyleColor();
        Gui.PopStyleVar();
        Tip(tip);
        var centre = (Gui.GetItemRectMin() + Gui.GetItemRectMax()) / 2;
        var colour = Gui.GetColorU32(GuiCol.Text);
        var draw = Gui.GetWindowDrawList();
        var frame = Gui.GetFrameHeight();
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
                draw.PathStroke(colour, false, 1.8f);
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
                draw.PathStroke(colour, false, 1.8f);
                draw.AddCircleFilled(centre + new Vector2(0, round * 0.6f), 1.4f, colour);
                break;
        }
        return pressed;
    }

    private bool Tab(Page page, string tip, GuiTabItemFlags flags = GuiTabItemFlags.None)
    {
        // The flag is only set for the unattended check, which visits each page.
        if (_wantedPage == page) flags |= GuiTabItemFlags.SetSelected;
        // PROJECT always has room for a dot after its name, so the tabs do not move when there is unsaved work.
        var room = page == Page.Project ? new string(' ', (int)Math.Ceiling(Gui.GetFontSize() * 0.9f / Gui.CalcTextSize(" ").X)) : "";
        var open = Gui.BeginTabItem(Caps(page) + room + "###" + page, flags);
        if (page == Page.Project && _model.Dirty)
        {
            // A white dot at the right end of the tab.
            var radius = Gui.GetFontSize() * 0.2f;
            var (min, max) = (Gui.GetItemRectMin(), Gui.GetItemRectMax());
            Gui.GetWindowDrawList().AddCircleFilled(
                new Vector2(max.X - Gui.GetStyle().FramePadding.X - radius - 1, (min.Y + max.Y) / 2), radius,
                Gui.GetColorU32(Vector4.One), 16);
        }
        Tip(tip);
        if (open) _page = page;
        return open;
    }

    // Panels that open in the middle of the window, with the editor behind them dimmed by a quarter.
    private static bool BeginPanel(string name)
    {
        Gui.SetNextWindowPos(Gui.GetIO().DisplaySize / 2, GuiCond.Appearing, new Vector2(0.5f, 0.5f));
        return Gui.BeginPopupModal(name, GuiWindowFlags.AlwaysAutoResize);
    }

    private static void NoticesPanel()
    {
        if (!BeginPanel("Notifications")) return;
        Gui.PushTextWrapPos(Gui.GetFontSize() * 32);
        Gui.TextUnformatted(Ownership.Notice);
        Gui.PopTextWrapPos();
        Gui.Spacing();
        CloseButton("Close the notifications.");
        Gui.EndPopup();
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
        Gui.SeparatorText($"This tab: {Caps(_page)}");
        Gui.PushTextWrapPos(Gui.GetFontSize() * 32);
        Gui.TextUnformatted(TabHelp(_page));
        Gui.PopTextWrapPos();
        Gui.SeparatorText("Keyboard");
        foreach (var line in (string[])
        [
            "Tab and arrow keys: move between controls. Space or Enter: use one.",
            "F5: play or restart.  F6: stop.",
            "F1: exploration.  F2: combat.  F3: low health.",
            $"{Modifier}+S: save.  {Modifier}+Z: undo.  {Modifier}+Y: redo.",
        ])
            Gui.Text(line);
        Gui.SeparatorText("Tips");
        Gui.Text("Hold the pointer over any control to see what it does.");
        Gui.Spacing();
        CloseButton("Close this help.");
        Gui.EndPopup();
    }

    // A Close button in the middle of the panel.
    private static void CloseButton(string tip)
    {
        Gui.SetCursorPosX(Gui.GetCursorPosX() + (Gui.GetContentRegionAvail().X - 120) / 2);
        if (Gui.Button("Close", new Vector2(120, 0))) Gui.CloseCurrentPopup();
        Tip(tip);
    }

    private void OptionsPanel()
    {
        if (!BeginPanel("Options")) return;
        var settings = _settings;

        Gui.SeparatorText("User Interface");
        var tooltips = _settings.Tooltips;
        if (Gui.Checkbox("Show tooltips", ref tooltips)) settings = settings with { Tooltips = tooltips };
        Tip("Explain each control when the pointer rests on it.");

        Gui.SeparatorText("Folders");
        if (Gui.IsWindowAppearing()) _folderTexts.Clear();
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
        Gui.TextDisabled($"Settings stay in {ConfigFolder}");
        Tip("These need to be found before the settings can be read, so this folder cannot be moved.");

        if (settings != _settings) ChangeSettings(settings, save: false);
        // A color drag changes the settings every frame, so the file is written once it is let go.
        if (_settingsChanged && !Gui.IsMouseDown(0))
        {
            _settings.Save(_settingsPath);
            _settingsChanged = false;
        }

        Gui.Spacing();
        CloseButton("Close the options.");
        Gui.EndPopup();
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
        Gui.Text(label);
        var text = _folderTexts.TryGetValue(id, out var kept) && kept.Length > 0 ? kept : current;
        Gui.SetNextItemWidth(480);
        Gui.InputText($"##{id}Folder", ref text, 500);
        _folderTexts[id] = text;
        Tip(tip);
        if (Gui.IsItemDeactivatedAfterEdit() && text.Trim().Trim('"') is { Length: > 0 } typed)
            settings = change(settings, typed);
        Gui.SameLine();
        Gui.BeginDisabled(_dialog is not null);
        if (Gui.Button($"Browse...##{id}"))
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
        Gui.EndDisabled();
        Gui.SameLine();
        if (Gui.Button($"Default##{id}"))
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
        Gui.SetNextItemWidth(200);
        var open = Gui.BeginCombo("##template", shown ?? "Choose...");
        if (open)
        {
            foreach (var preset in Catalog.Presets)
            {
                if (Gui.Selectable(preset.Name, preset.Name == shown))
                {
                    _template = preset.Name;
                    _seed = (int)preset.Seed;
                    _model.UsePreset(preset);
                }
                Tip($"{preset.Genre} in the {preset.Style} style, from seed {preset.Seed}.");
            }
            Gui.EndCombo();
        }
        else Tip("Start from a ready-made combination of genre, style, seed and mood.");

        Gui.SameLine(0, 30);
        Label("Genre");
        Gui.SetNextItemWidth(180);
        open = Gui.BeginCombo("##genre", song.Genre);
        if (open)
        {
            foreach (var genre in Catalog.Genres)
            {
                if (Gui.Selectable(genre.Name, genre.Name == song.Genre)) _model.SetGenre(genre.Name);
                Tip($"Write the same seed as {genre.Name.ToLowerInvariant()} music.");
            }
            Gui.EndCombo();
        }
        else Tip("The kind of music: its chords, rhythms and melodies.");

        Gui.SameLine(0, 30);
        Label("Style");
        Gui.SetNextItemWidth(180);
        open = Gui.BeginCombo("##style", project.Style);
        if (open)
        {
            foreach (var style in Catalog.Styles)
            {
                if (Gui.Selectable(style.Name, style.Name == project.Style)) _model.SetStyle(style.Name);
                Tip(style.Sampled
                    ? "Real instrument sounds, from a SoundFont you supply."
                    : "Instruments made by the built-in synthesizer.");
            }
            Gui.EndCombo();
        }
        else Tip("The instruments that play the music.");
        if (project.EffectiveInstruments.Sampled && project.SoundFont is null)
            Gui.TextWrapped("Realistic needs a SoundFont (.sf2). Load one on the FILES tab; until then a simple synth plays.");
    }

    // A heading in capitals, centered over the column it is in, like the headings on the PROJECT tab.
    private static void Section(string text)
    {
        text = text.ToUpperInvariant();
        Gui.Spacing();
        Gui.SetCursorPosX(Gui.GetCursorPosX() + Math.Max(0, (Gui.GetContentRegionAvail().X - Gui.CalcTextSize(text).X) / 2));
        Gui.Text(text);
        Gui.Spacing();
    }

    // Text that sits to the left of the control after it.
    private static void Label(string text)
    {
        Gui.AlignTextToFramePadding();
        Gui.Text(text);
        Gui.SameLine();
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
        if (!_tooltips || !Gui.IsItemHovered(GuiHoveredFlags.ForTooltip | GuiHoveredFlags.AllowWhenDisabled)) return;
        Gui.BeginTooltip();
        Gui.PushTextWrapPos(Gui.GetFontSize() * 24);
        Gui.TextUnformatted(text);
        Gui.PopTextWrapPos();
        Gui.EndTooltip();
    }

    // A square button with a - or + drawn in its exact middle, half as large again as the text's own.
    private static bool SymbolButton(string id, bool plus, string tip)
    {
        var side = Gui.GetFrameHeight();
        var pressed = Gui.Button($"##{id}", new Vector2(side, side));
        Tip(tip);
        var centre = (Gui.GetItemRectMin() + Gui.GetItemRectMax()) / 2;
        var half = Gui.GetFontSize() * 0.5f * 1.5f / 2 + 1;
        var colour = Gui.GetColorU32(GuiCol.Text);
        var draw = Gui.GetWindowDrawList();
        draw.AddLine(centre - new Vector2(half, 0), centre + new Vector2(half, 0), colour, 2.5f);
        if (plus) draw.AddLine(centre - new Vector2(0, half), centre + new Vector2(0, half), colour, 2.5f);
        return pressed;
    }

    private enum Transport { Play, Stop, End }

    // A square button with a play triangle, a stop square, or a triangle running into a bar for the ending.
    private static bool TransportButton(string id, Transport symbol)
    {
        var side = Gui.GetFrameHeight();
        var pressed = Gui.Button($"###{id}", new Vector2(side, side));
        var centre = (Gui.GetItemRectMin() + Gui.GetItemRectMax()) / 2;
        var colour = Gui.GetColorU32(GuiCol.Text);
        var draw = Gui.GetWindowDrawList();
        var half = Gui.GetFrameHeight() * 0.25f;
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
        Gui.SetNextItemWidth(420);
        if (Gui.SliderInt("Tempo", ref tempo, 60, 200, "%d BPM")) _model.SetTempo(tempo);
        Tip("How fast the song plays, in beats per minute.");
        var octave = _model.Project.Octave;
        Gui.SetNextItemWidth(420);
        if (Gui.SliderInt("Octave", ref octave, -2, 2)) _model.SetOctave(octave);
        Tip("Move the whole song up or down by octaves.");

        Section("Parts");
        // Fixed widths for the labels and check boxes, and equal shares of the rest for the sliders. Stretch columns
        // sized from their contents kept shrinking, because a slider that fills its column asks for no width of its own.
        if (Gui.BeginTable("mixer", 7, GuiTableFlags.SizingFixedFit | GuiTableFlags.RowBg | GuiTableFlags.NoSavedSettings))
        {
            var scale = Gui.GetFontSize() / 16;
            Gui.TableSetupColumn("Part", GuiTableColumnFlags.WidthFixed, 110 * scale);
            foreach (var heading in (string[])["Volume", "Pan", "Reverb", "Echo"])
                Gui.TableSetupColumn(heading, GuiTableColumnFlags.WidthStretch, 1);
            Gui.TableSetupColumn("Mute", GuiTableColumnFlags.WidthFixed, 60 * scale);
            Gui.TableSetupColumn("Solo", GuiTableColumnFlags.WidthFixed, 60 * scale);
            Gui.TableHeadersRow();
            foreach (var role in Enum.GetValues<Role>())
            {
                var channel = mix[role];
                var next = channel;
                Gui.PushID((int)role);
                Gui.TableNextColumn();
                Gui.TextColored(PartColor(role), role.Label());
                Tip($"The {role.Label().ToLowerInvariant()} part.");
                Gui.PushStyleColor(GuiCol.SliderGrab, PartColor(role));
                Gui.PushStyleColor(GuiCol.SliderGrabActive, PartColor(role));

                float volume = channel.Volume, pan = channel.Pan, reverb = channel.Reverb, echo = channel.Echo;
                bool mute = channel.Mute, solo = channel.Solo;
                if (Cell("##volume", ref volume, 0, 1.5f, "How loud this part is.")) next = next with { Volume = volume };
                if (Cell("##pan", ref pan, -1, 1, "Where this part sits: left at -1, centre at 0, right at 1.")) next = next with { Pan = pan };
                if (Cell("##reverb", ref reverb, 0, 1, "How much room sound this part gets.")) next = next with { Reverb = reverb };
                Gui.BeginDisabled(sampled);
                if (Cell("##echo", ref echo, 0, 1, "How much echo this part gets. Not used with a SoundFont.")) next = next with { Echo = echo };
                Gui.EndDisabled();
                Gui.TableNextColumn();
                if (Gui.Checkbox("##mute", ref mute)) next = next with { Mute = mute };
                Tip("Silence this part.");
                Gui.TableNextColumn();
                if (Gui.Checkbox("##solo", ref solo)) next = next with { Solo = solo };
                Tip("Hear only the parts marked solo.");
                Gui.PopStyleColor(2);
                Gui.PopID();
                if (next != channel) _model.SetMix(_model.Project.Mix.With(role, next));
            }
            Gui.EndTable();
        }

        mix = _model.Project.Mix;
        Section("Shared effects");
        float room = mix.RoomSize, beats = mix.EchoBeats, feedback = mix.EchoFeedback;
        Gui.SetNextItemWidth(320);
        if (Gui.SliderFloat("Reverb room size", ref room, 0, 1, "%.2f")) _model.SetMix(mix with { RoomSize = room });
        Tip("How large the room sounds. It is shared by every part.");
        Gui.BeginDisabled(sampled);
        Gui.SetNextItemWidth(320);
        if (Gui.SliderFloat("Echo time", ref beats, 0.25f, 2, "%.2f beats")) _model.SetMix(mix with { EchoBeats = beats });
        Tip("How long before each echo, in beats.");
        Gui.SetNextItemWidth(320);
        if (Gui.SliderFloat("Echo repeats", ref feedback, 0, 0.8f, "%.2f")) _model.SetMix(mix with { EchoFeedback = feedback });
        Tip("How many times an echo repeats before it fades.");
        Gui.EndDisabled();

        Section("SoundFonts");
        Gui.TextWrapped("The Realistic style plays through a SoundFont. Load one on the FILES tab. With a SoundFont " +
            "the echo and the per-part equalizer are not used, because every part comes out of one sampler; " +
            "the master equalizer still works.");
    }

    private static bool Cell(string id, ref float value, float min, float max, string tip)
    {
        Gui.TableNextColumn();
        Gui.SetNextItemWidth(-1);
        var changed = Gui.SliderFloat(id, ref value, min, max, "%.2f");
        Tip(tip);
        return changed;
    }

    private void Shortcuts()
    {
        var io = Gui.GetIO();
        if (Gui.IsKeyPressed(GuiKey.F5, false)) _model.Play();
        if (Gui.IsKeyPressed(GuiKey.F6, false)) _model.Player.Stop();
        for (var i = 0; i < ShortcutStates.Length; i++)
            if (Gui.IsKeyPressed(GuiKey.F1 + i, false)) _model.SetState(_model.State(ShortcutStates[i]));
        if (!io.KeyCtrl) return;
        if (Gui.IsKeyPressed(GuiKey.S, false) && _model.Dirty) BeginSave();
        // While typing, undo belongs to the text box.
        if (io.WantTextInput) return;
        if (Gui.IsKeyPressed(GuiKey.Z, false)) _model.Undo();
        if (Gui.IsKeyPressed(GuiKey.Y, false)) _model.Redo();
    }

    private void ProjectBar()
    {
        var project = _model.Project;
        // The heading and the row under it are centered across the page.
        var gap = Gui.GetStyle().ItemSpacing.X;
        var button = Gui.GetStyle().FramePadding.X * 2;
        var rowWidth = 330 + gap * 3 + Gui.CalcTextSize("NEW").X + button + Gui.CalcTextSize("SAVE").X + button + Gui.CalcTextSize("LOAD").X + button;
        var middle = Gui.GetStyle().WindowPadding.X + _contentWidth / 2;
        Gui.SetCursorPosX(middle - Gui.CalcTextSize("PROJECT").X / 2);
        Heading("PROJECT");
        Gui.SetCursorPosX(middle - rowWidth / 2);
        if (Gui.Button("NEW"))
        {
            if (_model.Dirty) _openNew = true;
            else StartNewProject();
        }
        Tip("Start a new project from the defaults. Saved projects are not changed.");
        Gui.SameLine();
        Gui.SetNextItemWidth(330);
        Gui.InputText("##file", ref _name, 80);
        Tip("The name suggested when you save. Each project is a .SHVLCHCK_SNDTRK_project file.");
        Gui.SameLine();
        Gui.BeginDisabled(_dialog is not null || !_model.Dirty);
        if (Gui.Button("SAVE")) BeginSave();
        Tip(_model.Dirty ? $"Choose where to save this project. Shortcut: {Modifier}+S." : "Nothing to save yet. Make a change first.");
        Gui.EndDisabled();
        Gui.SameLine();
        Gui.BeginDisabled(_dialog is not null);
        if (Gui.Button("LOAD")) ChooseProjectToLoad();
        Tip("Choose a saved project to open.");
        Gui.EndDisabled();

        CreateFolderPrompt();
        NewProjectPrompt();

        // Only used when the system has no file dialog to show.
        if (_listProjects)
        {
            Gui.OpenPopup("open");
            _listProjects = false;
        }
        if (Gui.BeginPopup("open"))
        {
            var names = _model.ProjectNames();
            if (names.Count == 0) Gui.TextDisabled("No saved projects yet");
            foreach (var name in names)
            {
                if (Gui.Selectable(name))
                {
                    _name = name;
                    _model.Open(name);
                }
                Tip($"Open {name}.");
            }
            Gui.EndPopup();
        }

        Gui.Spacing();
        string title = project.Name, description = project.Description, author = project.Author, version = project.Version,
            website = project.Website, notes = project.Notes, notices = project.Notices;
        var edited = false;
        var style = Gui.GetStyle();
        var line = Gui.GetTextLineHeight();
        // The description is as tall as the fields and the notes beside it.
        var notesLines = 8;
        var box = line + style.FramePadding.Y * 2 + style.ItemSpacing.Y;
        var descriptionHeight = 2 * (line + style.ItemSpacing.Y + box) + line * notesLines + style.FramePadding.Y * 2;
        if (Gui.BeginTable("details", 2, GuiTableFlags.SizingStretchSame))
        {
            Gui.TableNextColumn();
            // A little room is left on the right: a box's right border is drawn on the very edge of the column.
            var column = Gui.GetContentRegionAvail().X - 4;
            var spacing = Gui.GetStyle().ItemSpacing.X;
            // The version box is only as wide as its heading, and the name has the rest of the line.
            var versionWidth = Gui.CalcTextSize("VERSION").X;
            edited |= Pair("NAME", "name", ref title, "What this project is called.", column - versionWidth - spacing,
                "VERSION", "version", ref version, "The version of this project, such as 1.0.0.", versionWidth, 4);
            var half = (column - spacing) / 2;
            edited |= Pair("AUTHOR", "author", ref author, "Who made this project.", half,
                "WEBSITE", "website", ref website, "Where to find this project or its author online.", half);
            edited |= Field("NOTES", "notes", ref notes, notesLines, "Anything you want to remember about this project.");
            Gui.TableNextColumn();
            edited |= Field("DESCRIPTION", "description", ref description, 1, "What this project is.", descriptionHeight);
            Gui.EndTable();
        }
        edited |= Field("NOTICES", "notices", ref notices, 3, "Credits and license notices for the music and any files you imported.");
        if (edited) _model.SetDetails(title, description, author, version, notes, notices, website);

        Gui.Spacing();
        Gui.Separator();
        Gui.Spacing();
        // Two points smaller than the rest, in light grey, as bullets with no space between them.
        Gui.PushFont(Gui.GetFont(), Gui.GetStyle().FontSizeBase - 2);
        Gui.PushStyleColor(GuiCol.Text, new Vector4(0.8f, 0.8f, 0.8f, 1));
        Gui.PushStyleVar(GuiStyleVar.ItemSpacing, new Vector2(Gui.GetStyle().ItemSpacing.X, 0));
        Gui.Text("OWNERSHIP");
        foreach (var paragraph in Ownership.Notice.Split("\n\n"))
        {
            Gui.Bullet();
            Gui.SameLine();
            Gui.TextWrapped(paragraph);
        }
        Gui.PopStyleVar();
        Gui.PopStyleColor();
        Gui.PopFont();
    }

    private static void Heading(string text)
    {
        Gui.Text(text);
    }

    // The multi-line box being typed in, if any, and whether it has just been chosen.
    private string? _editing;
    private bool _chosen;

    // A box for longer text. The multi-line box does not wrap lines, so the text is shown wrapped, and a
    // click turns the box into the editable one (which scrolls sideways) until the pointer goes elsewhere.
    private bool WrapBox(string id, ref string value, Vector2 size)
    {
        if (_editing != id)
        {
            var style = Gui.GetStyle();
            Gui.PushStyleColor(GuiCol.ChildBg, style.Colors[(int)GuiCol.FrameBg]);
            Gui.PushStyleVar(GuiStyleVar.WindowPadding, style.FramePadding);
            Gui.BeginChild($"##{id}view", size, bordered: true);
            if (value.Length > 0) Gui.TextWrapped(value);
            Gui.EndChild();
            Gui.PopStyleVar();
            Gui.PopStyleColor();
            if (Gui.IsItemHovered() && Gui.IsMouseClicked(0))
                (_editing, _chosen) = (id, true);
            return false;
        }

        if (_chosen) Gui.SetKeyboardFocusHere();
        var changed = Gui.InputTextMultiline($"##{id}", ref value, 4000, size);
        if (_chosen) _chosen = false;
        else if (!Gui.IsItemActive()) _editing = null;
        return changed;
    }

    // Two single-line fields side by side: both headings on one line, then both boxes on the next. Each is put at an
    // exact place on the line, so that the second cannot end up wider or lower than the first.
    private bool Pair(
        string heading1, string id1, ref string value1, string tip1, float width1,
        string heading2, string id2, ref string value2, string tip2, float width2, float padding2 = -1)
    {
        var gap = Gui.GetStyle().ItemSpacing.X;
        var left = Gui.GetCursorPosX();
        Heading(heading1);
        Gui.SameLine(left + width1 + gap, 0);
        Heading(heading2);
        var changed = Box(id1, ref value1, tip1, width1);
        Gui.SameLine(0, gap);
        changed |= Box(id2, ref value2, tip2, width2, padding2);
        return changed;
    }

    // A one-line text box of the given width. A box as narrow as its heading needs less room round its text.
    private static bool Box(string id, ref string value, string tip, float width, float padding = -1)
    {
        Gui.SetNextItemWidth(width);
        if (padding >= 0) Gui.PushStyleVar(GuiStyleVar.FramePadding, new Vector2(padding, Gui.GetStyle().FramePadding.Y));
        var changed = Gui.InputText($"##{id}", ref value, 200);
        if (padding >= 0) Gui.PopStyleVar();
        Tip(tip);
        return changed;
    }

    // A heading with a text box under it, as wide as the page. Several lines make the box taller.
    private bool Field(string heading, string id, ref string value, int lines, string tip, float height = 0, float width = -1)
    {
        Heading(heading);
        if (lines == 1 && height == 0) return Box(id, ref value, tip, width);
        var changed = WrapBox(id, ref value,
            new Vector2(-1, height > 0 ? height : Gui.GetTextLineHeight() * lines + Gui.GetStyle().FramePadding.Y * 2));
        Tip(tip);
        return changed;
    }

    // Shown on start-up, and again until the person decides, when the last session left unsaved work.
    private void RecoveryPopup()
    {
        if (_model.CanRecover && !Gui.IsPopupOpen("Unsaved work")) Gui.OpenPopup("Unsaved work");
        Gui.SetNextWindowPos(Gui.GetIO().DisplaySize / 2, GuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (!Gui.BeginPopupModal("Unsaved work", GuiWindowFlags.AlwaysAutoResize)) return;
        if (!_model.CanRecover)
        {
            Gui.CloseCurrentPopup();
            Gui.EndPopup();
            return;
        }

        Gui.Text("There is unsaved work from the previous session.");
        Gui.Spacing();
        if (Gui.Button("Listen", new Vector2(-1, 0))) _model.Listen();
        Tip("Play the unsaved work, to help you decide whether to keep it.");
        Gui.Spacing();
        var half = (Gui.GetContentRegionAvail().X - Gui.GetStyle().ItemSpacing.X) / 2;
        if (Gui.Button("Recover", new Vector2(half, 0)))
        {
            _model.Recover();
            Gui.CloseCurrentPopup();
        }
        Tip("Open the unsaved work. Save it to keep it.");
        Gui.SameLine();
        if (Gui.Button("Discard", new Vector2(half, 0)))
        {
            _model.DiscardRecovery();
            Gui.CloseCurrentPopup();
        }
        Tip("Delete the unsaved work for good.");
        Gui.EndPopup();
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

    private bool _openNew, _newAfterSave;

    // Clears the project, and the name and seed typed beside it, as when the editor starts.
    private void StartNewProject()
    {
        _model.NewProject();
        _name = "my-theme";
        _seed = Config.NewProject.Seed;
    }

    // Asked only when there is unsaved work, so that a stray click does not lose it.
    private void NewProjectPrompt()
    {
        if (_openNew)
        {
            Gui.OpenPopup("New project");
            _openNew = false;
        }
        Gui.SetNextWindowPos(Gui.GetIO().DisplaySize / 2, GuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (!Gui.BeginPopupModal("New project", GuiWindowFlags.AlwaysAutoResize)) return;
        Gui.PushTextWrapPos(Gui.GetFontSize() * 28);
        Gui.TextUnformatted("This project has unsaved changes. Starting a new project discards them.");
        Gui.PopTextWrapPos();
        Gui.Spacing();
        var wide = Gui.GetFontSize() * 11;
        Gui.BeginDisabled(_dialog is not null);
        if (Gui.Button("Save and start new", new Vector2(wide, 0)))
        {
            Gui.CloseCurrentPopup();
            // The new project starts once the save has gone through. If it is cancelled or fails, this one stays open.
            _newAfterSave = true;
            BeginSave();
        }
        Tip("Save this project first, then start a new one. If the save is cancelled or fails, this project stays open.");
        Gui.EndDisabled();
        Gui.SameLine();
        if (Gui.Button("Start new", new Vector2(120, 0)))
        {
            Gui.CloseCurrentPopup();
            StartNewProject();
        }
        Tip("Throw away the unsaved changes and start a new project.");
        Gui.SameLine();
        if (Gui.Button("Keep working", new Vector2(120, 0))) Gui.CloseCurrentPopup();
        Tip("Close this and go back to the project.");
        Gui.EndPopup();
    }

    private void CreateFolderPrompt()
    {
        if (_askCreate is not { } folder) return;
        if (_openCreate)
        {
            Gui.OpenPopup("Create project folder");
            _openCreate = false;
        }
        Gui.SetNextWindowPos(Gui.GetIO().DisplaySize / 2, GuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (!Gui.BeginPopupModal("Create project folder", GuiWindowFlags.AlwaysAutoResize)) return;
        Gui.PushTextWrapPos(Gui.GetFontSize() * 28);
        Gui.TextUnformatted($"There is no folder for this project yet. Create {folder}? Its audio, game packs, MIDI and SoundFonts start there.");
        Gui.PopTextWrapPos();
        Gui.Spacing();
        if (Gui.Button("Create it", new Vector2(120, 0)))
        {
            _askCreate = null;
            Gui.CloseCurrentPopup();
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
        Gui.SameLine();
        if (Gui.Button("Not now", new Vector2(120, 0)))
        {
            _askCreate = null;
            Gui.CloseCurrentPopup();
            ChooseSaveLocation(_model.ProjectFolder);
        }
        Tip($"Save in {_model.ProjectFolder} instead.");
        Gui.EndPopup();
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
                var startNew = _newAfterSave;
                _newAfterSave = false;
                if (startNew && !_model.Dirty)
                {
                    // The new project replaces the message, so say both: what the save did and that a new project began.
                    var saved = _model.Message.TrimEnd('.');
                    StartNewProject();
                    _model.Tell(saved.Length == 0 ? _model.Message : $"{saved}. Started a new project.");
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

    private void SongPanel(PlayerStatus status)
    {
        Section("Starting point");
        SoundBar();
        Section("Song");
        if (Gui.Button("Generate seed")) _model.Generate((ulong)_seed);
        Tip("Compose a song from the number in the box.");
        Gui.SameLine();
        // Wide enough for the largest seed there can be, with a little room at each side.
        Gui.SetNextItemWidth(Gui.CalcTextSize($"{int.MaxValue}").X + Gui.GetStyle().FramePadding.X * 2 + 8);
        // Read as a long, so that a number too large for a seed stops at the largest instead of wrapping.
        long typed = _seed;
        if (Gui.InputScalar("##seed", ref typed, GuiInputTextFlags.AutoSelectAll | GuiInputTextFlags.CharsDecimal))
            _seed = (int)Math.Clamp(typed, 0, int.MaxValue);
        if (Gui.IsItemDeactivated() && Gui.IsKeyPressed(GuiKey.Enter)) _model.Generate((ulong)_seed);
        Tip("Type a seed and press Enter. The same seed in the same genre always gives the same song.");
        Gui.SameLine(0, 6);
        if (SymbolButton("seedDown", plus: false, "Use the seed before this one.")) _seed = Math.Max(0, _seed - 1);
        Gui.SameLine(0, 6);
        if (SymbolButton("seedUp", plus: true, "Use the next seed.")) _seed = (int)Math.Min(int.MaxValue, _seed + 1L);
        Gui.SameLine();
        if (Gui.Button("Random"))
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
            Gui.SameLine();
        }
        Gui.NewLine();
        Gui.Text(status.PendingSection is { } next ? $"{next} starts with the next phrase" : " ");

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
            if (shown++ % 3 != 0) Gui.SameLine(); // three to a row so the buttons stay inside the left column
            var current = state.Name == status.State;
            var label = char.ToUpperInvariant(state.Name[0]) + state.Name[1..];
            var coming = state.Name == next;
            var amount = coming ? barPlayed : current ? 1 : 0;
            if (ProgressButton(label, state.Name, new Vector2(150, 40), amount, fromRight: coming, bold: current))
                _model.SetState(state);
            var shortcut = Array.IndexOf(ShortcutStates, state.Name);
            Tip($"Change the music to {state.Name} on the next bar." + (shortcut >= 0 ? $" Shortcut: F{shortcut + 1}." : ""));
            if (state.Name == "combat")
                _combatButton = (Gui.GetItemRectMin() + Gui.GetItemRectMax()) / 2;
        }
        Gui.Text(status.PendingState is { } pending ? $"Changing to {pending} on the next bar" : " ");

        var intensity = status.Intensity;
        Gui.SetNextItemWidth(300);
        if (Gui.SliderFloat("Intensity", ref intensity, 0, 1, "%.2f")) _model.Player.SetIntensity(intensity);
        Tip("How many layers play. A change of state sets it again.");

        Section("Stingers");
        StingerButton(StingerKind.Victory, "Victory", status);
        StingerTip(StingerKind.Victory, "Play a short winning fanfare over the music.");
        Gui.SameLine();
        StingerButton(StingerKind.LevelUp, "Level up", status);
        StingerTip(StingerKind.LevelUp, "Play a short rising jingle over the music.");
        Gui.SameLine();
        StingerButton(StingerKind.GameOver, "Game over", status);
        StingerTip(StingerKind.GameOver, "Play a short falling jingle over the music.");
        Gui.SameLine();
        var ducked = status.Playing ? (Gui.GetTime() - _duckStart) / DuckSeconds : 1;
        if (ProgressButton("Dialog", "Dialog", default, ducked < 1 ? (float)ducked : 0))
        {
            _model.Player.Duck(seconds: DuckSeconds);
            _duckStart = Gui.GetTime();
        }
        Tip("Lower the music for two seconds, as for a line of dialogue.");
        for (var i = 0; i < MoreStingers.Length; i++)
        {
            var (kind, label, tip) = MoreStingers[i];
            // Four to a row at most, and fewer when the next would not fit before the simulator column.
            if (i % 4 != 0)
            {
                Gui.SameLine();
                if (Gui.GetContentRegionAvail().X < Gui.CalcTextSize(label).X + Gui.GetStyle().FramePadding.X * 2) Gui.NewLine();
            }
            StingerButton(kind, label, status);
            StingerTip(kind, tip);
        }
    }

    private void SimulatorPanel(PlayerStatus status)
    {
        Section("Game simulator");
        Gui.SetNextItemWidth(300);
        var changed = Gui.SliderFloat("Health", ref _health, 0, 1, "%.2f");
        Tip("The player's health. Below 0.30 the music switches to low health.");
        changed |= Gui.Checkbox("Enemies nearby", ref _enemies);
        Tip("Switch the music to combat while enemies are near.");
        changed |= Gui.Checkbox("Boss fight", ref _boss);
        Tip("A boss is fighting the player. Every part plays, counter-melody included.");
        changed |= Gui.Checkbox("Being chased", ref _chased);
        Tip("Something is chasing the player: a driving mix with no melody.");
        changed |= Gui.Checkbox("Sneaking", ref _sneaking);
        Tip("The player is sneaking: bass and light percussion only.");
        changed |= Gui.Checkbox("In a safe place", ref _inSafePlace);
        Tip("A town, shop or save room: harmony and melody only.");
        changed |= Gui.Checkbox("Game paused", ref _paused);
        Tip("The game is paused: a quiet, muffled mix.");
        var (state, reason) = StateSimulator.Choose(new GameSituation(_health, _enemies, _boss, _chased, _sneaking, _inSafePlace, _paused));
        Gui.TextWrapped($"State: {state}, because {reason}.");
        Tip($"The first rule that matches wins, in this order: {StateSimulator.Order}.");
        if (changed)
        {
            var wanted = _model.State(state);
            if (wanted.Name != (status.PendingState ?? status.State)) _model.SetState(wanted);
        }

        // Two columns of meters, so that all seven fit under the simulator without scrolling.
        Section("Layers");
        var spacing = Gui.GetStyle().ItemSpacing.X;
        var labelWidth = 0f;
        foreach (var role in Enum.GetValues<Role>())
        {
            // The second meter of a row starts at the same place in every row.
            if ((int)role % 2 == 1) Gui.SameLine(0, Math.Max(spacing, 250 - 110 - spacing - labelWidth));
            Gui.PushStyleColor(GuiCol.PlotHistogram, PartColor(role));
            Gui.ProgressBar(status.LayerGains[(int)role], new Vector2(110, 0), "");
            Gui.PopStyleColor();
            Tip($"How loud the {role.Label().ToLowerInvariant()} layer is right now. Layers fade in and out with intensity.");
            Gui.SameLine();
            Gui.TextColored(PartColor(role), role.Label());
            labelWidth = Gui.CalcTextSize(role.Label()).X;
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
