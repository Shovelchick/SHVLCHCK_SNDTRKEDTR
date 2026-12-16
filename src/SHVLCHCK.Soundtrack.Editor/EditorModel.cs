using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The editor's state and actions, with no UI code.</summary>
internal sealed class EditorModel
{
    private static readonly TimeSpan AutosaveEvery = TimeSpan.FromSeconds(5);

    private readonly string _autosave;
    private readonly History<Project> _history = new(Project.FromSeed(1));
    private Project _applied, _saved, _autosaved;
    private GameState _requested = GameState.Exploration;
    private SoundBank? _bank;
    private TimeSpan _sinceAutosave;

    /// <param name="projectFolder">Where projects and exports go.</param>
    /// <param name="autosaveFolder">Where unsaved work is kept in case of a crash.</param>
    public EditorModel(string projectFolder, string autosaveFolder)
    {
        ProjectFolder = projectFolder;
        _autosave = Path.Combine(autosaveFolder, "autosave" + ProjectFile.Extension);
        _applied = _saved = _autosaved = _history.Present;
        CanRecover = File.Exists(_autosave);
    }

    public SoundtrackPlayer Player { get; } = new();

    public string ProjectFolder { get; }

    public Project Project => _history.Present;

    public bool Dirty => Project != _saved;

    /// <summary>True while unsaved work from an earlier run is waiting to be recovered or discarded.</summary>
    public bool CanRecover { get; private set; }

    public string? UndoLabel => _history.UndoLabel;

    public string? RedoLabel => _history.RedoLabel;

    public string Message { get; private set; } = "";

    public void Generate(ulong seed) => Change(Compose(seed, Project.Song.Genre), "generate");

    /// <summary>The same seed written in another genre.</summary>
    public void SetGenre(string genre) => Change(Compose(Project.Song.Seed, genre), "genre");

    /// <summary>Changes the instruments, and the mixer to the settings that go with them.</summary>
    public void SetStyle(string style) =>
        Change(Project with { Style = style, Mix = Catalog.FindStyle(style).Mix }, "style");

    public void UsePreset(Preset preset) => Change(
        Project.FromSeed(preset.Seed, preset.Genre, preset.Style) with { SoundFont = Project.SoundFont }, "preset");

    public void SetMix(Mix mix) => Change(Project with { Mix = mix }, "mixer", merge: true);

    public void SetSoundFont(string path) => Try("Load SoundFont", () =>
    {
        _bank = SoundBank.Load(path);
        Change(Project with { SoundFont = path }, "SoundFont");
        Message = $"Loaded {Path.GetFileName(path)}. Check its license before shipping music made with it.";
    });

    private Project Compose(ulong seed, string genre)
    {
        var song = Composer.Compose(seed, genre);
        return Project with { Song = song, Tempo = song.Bpm };
    }

    // The SoundFont is read once and kept while projects keep naming it.
    private Sound CurrentSound()
    {
        if (Project.SoundFont is not { } path) _bank = null;
        else if (_bank?.Path != path)
        {
            _bank = null;
            Try("Load SoundFont", () => _bank = SoundBank.Load(path));
        }
        return new Sound(Catalog.FindStyle(Project.Style), Project.Mix, _bank);
    }

    public void SetTempo(int bpm) => Change(Project with { Tempo = bpm }, "tempo", merge: true);

    public void SetOctave(int octaves) => Change(Project with { Octave = octaves }, "octave", merge: true);

    public void Undo()
    {
        if (_history.Undo()) Apply();
    }

    public void Redo()
    {
        if (_history.Redo()) Apply();
    }

    public void Play()
    {
        Player.SetOctave(Project.Octave);
        Player.Play(Project.Song, Quantize.Immediate, bpm: Project.Tempo, sound: CurrentSound());
    }

    public void SetState(GameState state)
    {
        _requested = state;
        Player.SetState(state);
    }

    public IReadOnlyList<string> ProjectNames() => Directory.Exists(ProjectFolder)
        ? [.. Directory.EnumerateFiles(ProjectFolder, "*" + ProjectFile.Extension)
            .Select(f => Path.GetFileNameWithoutExtension(f)).Order()]
        : [];

    public void Save(string name) => Try("Save", () =>
    {
        ProjectFile.Save(PathOf(name), Project);
        _saved = Project;
        if (!CanRecover) File.Delete(_autosave);
        Message = $"Saved {name}{ProjectFile.Extension} in {ProjectFolder}";
    });

    public void Open(string name) => Try("Open", () =>
    {
        var project = ProjectFile.Load(PathOf(name));
        _history.Reset(project);
        _saved = project;
        Apply();
        Message = $"Opened {name}";
    });

    public void Recover() => Try("Recover", () =>
    {
        var project = ProjectFile.Load(_autosave);
        CanRecover = false;
        _history.Apply(project, "recover");
        _autosaved = project;
        Apply();
        Message = "Recovered unsaved work. Save it to keep it.";
    });

    public void DiscardRecovery() => Try("Discard", () =>
    {
        File.Delete(_autosave);
        CanRecover = false;
    });

    /// <summary>Call once per frame. Unsaved changes are written aside every few seconds.</summary>
    public void Update(TimeSpan elapsed)
    {
        Player.Update();
        _sinceAutosave += elapsed;
        if (_sinceAutosave >= AutosaveEvery) Autosave();
    }

    /// <summary>Writes unsaved work aside now, and removes the copy when there is nothing to lose.</summary>
    public void Autosave()
    {
        _sinceAutosave = TimeSpan.Zero;
        // Work waiting to be recovered must not be overwritten before the user has decided.
        if (CanRecover) return;
        Try("Autosave", () =>
        {
            if (!Dirty)
            {
                if (File.Exists(_autosave)) File.Delete(_autosave);
            }
            else if (Project != _autosaved || !File.Exists(_autosave)) ProjectFile.Save(_autosave, Project);
            _autosaved = Project;
        });
    }

    /// <summary>Exports the mix of the last chosen state at the project's tempo and octave.</summary>
    public void Export() => Try("Export", () =>
    {
        var name = $"{Project.Song.Genre}-{Project.Song.Seed}-{Project.Style}-{_requested.Name}"
            .ToLowerInvariant().Replace(' ', '-');
        var files = WavExporter.Export(
            Project.Song, _requested, ProjectFolder, name, Project.Tempo, Project.Octave, CurrentSound());
        Message = $"Saved {Path.GetFileName(files.FullPath)} and {Path.GetFileName(files.LoopPath)} in {ProjectFolder}";
    });

    private void Change(Project next, string label, bool merge = false)
    {
        _history.Apply(next, label, merge);
        Apply();
    }

    // Brings the player in line with the project.
    private void Apply()
    {
        var next = Project;
        if (Player.Status.Playing)
        {
            Player.SetOctave(next.Octave);
            // A new song or new instruments cross over; everything else changes in place.
            if (next.Song != _applied.Song || next.Style != _applied.Style || next.SoundFont != _applied.SoundFont)
                Player.Play(next.Song, bpm: next.Tempo, sound: CurrentSound());
            else
            {
                Player.SetTempo(next.Tempo);
                Player.SetMix(next.Mix);
            }
        }
        _applied = next;
        Message = "";
    }

    private string PathOf(string name)
    {
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException("That is not a usable file name.");
        return Path.Combine(ProjectFolder, name + ProjectFile.Extension);
    }

    private void Try(string action, Action work)
    {
        try { work(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Message = $"{action} failed: {e.Message}";
        }
    }
}
