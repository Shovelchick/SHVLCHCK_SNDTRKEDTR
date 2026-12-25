// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The editor's state and actions, with no UI code.</summary>
internal sealed class EditorModel
{
    private readonly TimeSpan _autosaveEvery;

    // The recovery copy of unsaved work.
    private string _autosave => Path.Combine(AutosaveFolder, "autosave" + ProjectFile.Extension);
    private readonly History<Project> _history;
    private Project _applied, _saved, _autosaved;
    private GameState _requested = GameState.Exploration;
    private SoundBank? _bank;
    private (Song Song, Mood Mood, Remix Remix, ArrangementSnapshot? Snapshot, Arrangement Result)? _arranged;
    private Arrangement _appliedArrangement;
    private (Project Project, string State, Waveform Result)? _waveform;
    private Task<string>? _job;
    private string _jobName = "";
    private JobKind _jobKind;
    private volatile JobProgress? _progress;
    private TimeSpan _sinceAutosave;
    private readonly EditorConfig _config;

    /// <param name="projectFolder">Where projects and exports go.</param>
    /// <param name="autosaveFolder">Where unsaved work is kept in case of a crash.</param>
    /// <param name="config">The defaults to start from, or null for the built-in ones.</param>
    public EditorModel(string projectFolder, string autosaveFolder, EditorConfig? config = null)
    {
        config ??= new EditorConfig();
        _config = config;
        _autosaveEvery = TimeSpan.FromSeconds(config.Audio.AutosaveSeconds);
        _history = new(Project.FromSeed((ulong)config.NewProject.Seed, config.NewProject.Genre, config.NewProject.Style));
        ProjectFolder = projectFolder;
        AutosaveFolder = autosaveFolder;
        MoveOldAutosave(Path.Combine(autosaveFolder, "autosave" + ProjectFile.LegacyExtension));
        _applied = _saved = _autosaved = _history.Present;
        _appliedArrangement = Arranged;
        CanRecover = File.Exists(_autosave);
    }

    // Unsaved work kept by an earlier version has the old extension. Rename it so that it can still be recovered.
    private void MoveOldAutosave(string old)
    {
        try
        {
            if (File.Exists(old) && !File.Exists(_autosave)) File.Move(old, _autosave);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The old file stays; the work in it is not offered for recovery.
        }
    }

    /// <summary>Where the recovery copy of unsaved work is kept. A change applies to the next autosave.</summary>
    public string AutosaveFolder { get; set; }

    public SoundtrackPlayer Player { get; } = new();

    /// <summary>Where projects and exports go. Changing it affects the next save, load or export.</summary>
    public string ProjectFolder { get; set; }

    private string? _wavFolder, _packFolder, _midiFolder;

    /// <summary>Where exported audio goes. The project folder, unless set.</summary>
    public string WavFolder { get => _wavFolder ?? DataFolder; set => _wavFolder = value; }

    /// <summary>Where game packs go. The project folder, unless set.</summary>
    public string PackFolder { get => _packFolder ?? DataFolder; set => _packFolder = value; }

    /// <summary>Where exported MIDI files go. The project folder, unless set.</summary>
    public string MidiFolder { get => _midiFolder ?? DataFolder; set => _midiFolder = value; }

    /// <summary>
    /// The folder of the project that was last saved or opened, or null before either. It is where audio, game packs,
    /// MIDI and SoundFont choices start unless a folder is set for them.
    /// </summary>
    public string? ProjectDataFolder { get; private set; }

    private string DataFolder => ProjectDataFolder ?? ProjectFolder;

    /// <summary>Sets audio, game packs and MIDI back to following the project's folder.</summary>
    public void ClearExportFolders() => (_wavFolder, _packFolder, _midiFolder) = (null, null, null);

    public Project Project => _history.Present;

    public bool Dirty => Project != _saved;

    /// <summary>True while unsaved work from an earlier run is waiting to be recovered or discarded.</summary>
    public bool CanRecover { get; private set; }

    public string? UndoLabel => _history.UndoLabel;

    public string? RedoLabel => _history.RedoLabel;

    public string Message { get; private set; } = "";

    /// <summary>Shows a note to the person, such as why something did not happen.</summary>
    public void Tell(string message) => Message = message;

    public AudioFormat Format { get; set; } = AudioFormat.Wav;

    /// <summary>The export running in the background, if any.</summary>
    public Task? Job => _job;

    /// <summary>How far the running export has got and what it is doing, or null when none is running.</summary>
    public JobProgress? Progress => _job is null ? null : _progress ?? new JobProgress(_jobKind, 0, $"{_jobName} is starting");

    /// <summary>The song as it plays, with mood and remixes applied.</summary>
    public Arrangement Arranged
    {
        get
        {
            var p = Project;
            if (_arranged is { } cached && cached.Song == p.Song && cached.Mood == p.Mood && cached.Remix == p.Remix && cached.Snapshot == p.Snapshot)
                return cached.Result;
            var result = p.Arrange();
            _arranged = (p.Song, p.Mood, p.Remix, p.Snapshot, result);
            return result;
        }
    }

    public double PlayingTempo => Project.Tempo * Arranged.TempoScale;

    /// <summary>Notes can be edited only while what is shown is what is stored.</summary>
    public bool CanEditNotes => ReferenceEquals(Arranged.Song, Project.Song);

    public void Generate(ulong seed) => Change(Compose(seed, Project.Song.Genre), "generate");

    /// <summary>The same seed written in another genre.</summary>
    public void SetGenre(string genre) => Change(Compose(Project.Song.Seed, genre), "genre");

    /// <summary>Changes the instruments, and the mixer to the settings that go with them.</summary>
    public void SetStyle(string style) =>
        Change(Project with { Style = style, Mix = Catalog.FindStyle(style).Mix, Instruments = InstrumentSettings.From(style, Project.Song.Genre) }, "style");

    /// <summary>Replaces the music with a template's. The project's name, description, author, version, website, notes and notices stay.</summary>
    public void UsePreset(Preset preset) => Change(
        Project.FromSeed(preset.Seed, preset.Genre, preset.Style) with
        {
            Mood = preset.Mood,
            Remix = preset.Remix,
            SoundFont = Project.SoundFont,
            Name = Project.Name,
            Description = Project.Description,
            Author = Project.Author,
            Version = Project.Version,
            Notes = Project.Notes,
            Notices = Project.Notices,
            Website = Project.Website,
        }, "template");

    /// <summary>Sets the project's name, description, author, version, website, notes and notices.</summary>
    public void SetDetails(string name, string description, string author, string version, string notes, string notices, string website) =>
        Change(Project with
        {
            Name = name, Description = description, Author = author, Version = version, Notes = notes, Notices = notices, Website = website,
        }, "details", merge: true);

    public void SetMix(Mix mix) => Change(Project with { Mix = mix }, "mixer", merge: true);

    public void SetSoundFont(string path) => Try("Load SoundFont", () =>
    {
        _bank = SoundBank.Load(path);
        Change(Project with { SoundFont = path }, "SoundFont");
        Message = $"Loaded {Path.GetFileName(path)}. Check its license before shipping music made with it.";
    });

    public void SetMood(Mood mood) => Change(Project with { Mood = mood }, "mood");

    public void ToggleRemix(Remix remix)
    {
        var next = Project.Remix ^ remix;
        // Turning one of the pair on turns the other off.
        if (remix == Remix.Simple) next &= ~Remix.Complex;
        if (remix == Remix.Complex) next &= ~Remix.Simple;
        if (remix == Remix.Slower) next &= ~Remix.Faster;
        if (remix == Remix.Faster) next &= ~Remix.Slower;
        if (remix == Remix.Sadder) next &= ~Remix.Happier;
        if (remix == Remix.Happier) next &= ~Remix.Sadder;
        Change(Project with { Remix = next }, "remix");
    }

    public void ToggleLock(Role role) => Change(Project with { Locks = Project.Locks.Toggle(role) }, "lock");

    public void ToggleLock(SectionKind section, int bar) =>
        Change(Project with { Locks = Project.Locks.Toggle(section, bar) }, "lock");

    /// <summary>New notes for everything that is not locked, over the same chords.</summary>
    public void Vary(ulong seed) =>
        Change(Project with { Song = Composer.Regenerate(Project.Song, seed, Project.Locks) }, "variation");

    /// <summary>Makes the arranged notes the song itself, so they can be edited.</summary>
    public void KeepArrangement() => Change(Project with
    {
        Song = Arranged.Song,
        Tempo = Math.Max(1, (int)Math.Round(PlayingTempo)),
        Mood = default,
        Remix = Remix.None,
    }, "keep version");

    /// <summary>Removes the note at this place, or adds one if there is none.</summary>
    public void ToggleNote(SectionKind kind, Role role, int tick, int pitch)
    {
        if (!CanEditNotes || pitch is < 0 or > 127) return;
        var song = Project.Song;
        var section = song[kind];
        var notes = section[role].Notes;
        var drums = role is Role.Drums or Role.Percussion;
        if (!drums) while (pitch >= 0 && !Music.InScale(pitch, song.Tonic, song.Mode)) pitch--;
        if (pitch < 0 || tick < 0 || tick >= section.LengthTicks) return;

        var hit = notes.Where(n => n.Pitch == pitch && n.Start <= tick && tick < n.Start + Math.Max(n.Length, Music.TicksPerStep))
            .ToList();
        var start = tick / Music.TicksPerStep * Music.TicksPerStep;
        var length = drums ? Music.TicksPerStep / 2 : Music.TicksPerStep * 7 / 4;
        var edited = hit.Count > 0
            ? notes.Except(hit)
            : notes.Append(new Note(start, Math.Min(length, section.LengthTicks - start), pitch, 96));
        Change(Project with { Song = song.With(kind, section.With(role, edited)) }, "note");
    }

    /// <summary>The shape of the intro and one pass of the loop in the chosen state.</summary>
    public Waveform Waveform()
    {
        if (_waveform is { } cached && cached.Project == Project && cached.State == _requested.Name)
            return cached.Result;

        var result = BuildWaveform(Arranged.Song, _requested, PlayingTempo, Project.Octave, CurrentSound());
        _waveform = (Project, _requested.Name, result);
        return result;
    }

    public bool WaveformIsStale =>
        _waveform is not { } cached || cached.Project != Project || cached.State != _requested.Name;

    private static Waveform BuildWaveform(Song song, GameState state, double tempo, int octave, Sound sound)
    {
        var (samples, intro) = WavExporter.Render(song, state, tempo, octave, sound);
        var frames = intro + (samples.Length / 2 - intro) / 2;
        var peaks = new float[1000];
        for (var i = 0; i < frames * 2; i++)
        {
            var at = (int)((long)(i / 2) * peaks.Length / frames);
            peaks[at] = Math.Max(peaks[at], Math.Abs(samples[i]));
        }

        return new Waveform(peaks, (float)intro / frames, frames);
    }

    private Task<(Project Project, string State, Waveform Result)>? _building;
    private (Project Project, string State)? _buildFailed;

    /// <summary>
    /// The whole song's waveform for the live view. While the song plays, a new one is rendered in the background
    /// whenever the song, tempo, octave, sound or state has changed, and the old one stays until it is ready.
    /// </summary>
    /// <param name="playing">True while the song is playing, which is when a new one is built.</param>
    /// <returns>The waveform so far, or null when none has been built.</returns>
    public Waveform? SongWaveform(bool playing)
    {
        if (_building is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully) _waveform = done.Result;
            else _buildFailed = (Project, _requested.Name);
            _building = null;
        }

        if (playing && _building is null && WaveformIsStale && _buildFailed != (Project, _requested.Name))
        {
            var (project, name) = (Project, _requested.Name);
            var (song, state, tempo, octave, sound) = (Arranged.Song, _requested, PlayingTempo, Project.Octave, CurrentSound());
            _building = Task.Run(() => (project, name, BuildWaveform(song, state, tempo, octave, sound)));
        }

        return _waveform?.Result;
    }

    private Project Compose(ulong seed, string genre)
    {
        var song = Composer.Compose(seed, genre);
        return Project with { Song = song, Tempo = song.Bpm, Locks = new Locks(Project.Locks.Parts),
            Instruments = genre == Project.Song.Genre ? Project.EffectiveInstruments : Project.EffectiveInstruments.WithGenre(genre) };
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
        return Sound.From(Project, _bank, Arranged.Cutoff);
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
        Player.SetState(_requested, Quantize.Immediate);
        Player.SetOctave(Project.Octave);
        Player.Play(Arranged.Song, Quantize.Immediate, bpm: PlayingTempo, sound: CurrentSound());
    }

    public IReadOnlyList<GameState> States => [.. Project.EffectiveStates.Select(s => State(s.Name))];

    public GameState State(string name) => GameState.FromProject(Project, name);

    public void SetState(GameState state)
    {
        _requested = State(state.Name);
        Player.SetState(_requested);
    }

    public IReadOnlyList<string> ProjectNames() => Directory.Exists(ProjectFolder)
        ? [.. Directory.EnumerateFiles(ProjectFolder, "*" + ProjectFile.Extension)
            .Concat(Directory.EnumerateFiles(ProjectFolder, "*" + ProjectFile.LegacyExtension))
            .Select(f => Path.GetFileNameWithoutExtension(f)).Distinct().Order()]
        : [];

    /// <summary>
    /// The file of every saved project: those in the projects folder and those in a folder of their own inside it (one level
    /// down). A project is listed once, by its file name, whichever extension it has and however many copies there are; the
    /// copy in the projects folder wins, then the first folder by name. A recovery copy named autosave is never listed.
    /// </summary>
    public IReadOnlyList<string> ProjectFiles()
    {
        if (!Directory.Exists(ProjectFolder)) return [];
        var found = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Scan(string folder)
        {
            try
            {
                foreach (var extension in (string[])[ProjectFile.Extension, ProjectFile.LegacyExtension])
                    foreach (var file in Directory.EnumerateFiles(folder, "*" + extension).Order())
                    {
                        var name = Path.GetFileNameWithoutExtension(file);
                        if (!name.Equals("autosave", StringComparison.OrdinalIgnoreCase)) found.TryAdd(name, file);
                    }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // A folder that cannot be read has no projects to list.
            }
        }
        Scan(ProjectFolder);
        try
        {
            foreach (var folder in Directory.EnumerateDirectories(ProjectFolder).Order()) Scan(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The folders that were found are used.
        }
        return [.. found.Values];
    }

    /// <summary>Saves the project in the projects folder under this name.</summary>
    public void Save(string name) => Try("Save", () => Write(PathOf(name)));

    /// <summary>
    /// Starts a new project from the defaults in the config file, in place of this one. Saved projects are not touched;
    /// unsaved changes to this one are lost, so the caller asks first when <see cref="Dirty"/>.
    /// </summary>
    public void NewProject() => Try("New project", () =>
    {
        var fresh = Project.FromSeed((ulong)_config.NewProject.Seed, _config.NewProject.Genre, _config.NewProject.Style);
        _history.Reset(fresh);
        _saved = fresh;
        ProjectDataFolder = null;
        Apply();
        Message = "Started a new project";
    });

    /// <summary>Saves the project to a file the user chose.</summary>
    public void SaveTo(string path) => Try("Save", () => Write(path));

    /// <summary>Opens a project from the projects folder by name.</summary>
    public void Open(string name) => Try("Open", () => Read(ExistingPathOf(name)));

    /// <summary>Opens a project from a file the user chose.</summary>
    public void OpenFrom(string path) => Try("Open", () => Read(path));

    private void Write(string path)
    {
        ProjectFile.Save(path, Project);
        _saved = Project;
        ProjectDataFolder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!CanRecover && File.Exists(_autosave)) File.Delete(_autosave);
        Message = $"Saved {Path.GetFileName(path)} in {Path.GetDirectoryName(Path.GetFullPath(path))}";
    }

    private void Read(string path)
    {
        var project = ProjectFile.Load(path);
        _history.Reset(project);
        _saved = project;
        ProjectDataFolder = Path.GetDirectoryName(Path.GetFullPath(path));
        Apply();
        Message = $"Opened {Path.GetFileNameWithoutExtension(path)}";
    }

    /// <summary>Plays the unsaved work from the previous session, without opening it.</summary>
    public void Listen() => Try("Listen", () =>
    {
        var project = ProjectFile.Load(_autosave);
        var arranged = project.Arrange();
        var name = project.EffectiveStates.Any(s => s.Name == _requested.Name) ? _requested.Name : "exploration";
        Player.SetState(GameState.FromProject(project, name), Quantize.Immediate);
        Player.SetOctave(project.Octave);
        // A SoundFont is not loaded for a preview, so the Realistic style is heard on the simple synth.
        Player.Play(arranged.Song, Quantize.Immediate, bpm: project.Tempo * arranged.TempoScale,
            sound: Sound.From(project, null, arranged.Cutoff));
    });

    public void Recover() => Try("Recover", () =>
    {
        Player.Stop();
        var project = ProjectFile.Load(_autosave);
        CanRecover = false;
        _history.Apply(project, "recover");
        _autosaved = project;
        Apply();
        Message = "Recovered unsaved work. Save it to keep it.";
    });

    public void DiscardRecovery() => Try("Discard", () =>
    {
        Player.Stop();
        File.Delete(_autosave);
        CanRecover = false;
    });

    /// <summary>Call once per frame. Unsaved changes are written aside every few seconds.</summary>
    public void Update(TimeSpan elapsed)
    {
        Player.Update();
        FinishJob();
        _sinceAutosave += elapsed;
        if (_sinceAutosave >= _autosaveEvery) Autosave();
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
            else if (Project != _autosaved || !File.Exists(_autosave))
            {
                Directory.CreateDirectory(AutosaveFolder);
                ProjectFile.Save(_autosave, Project);
            }
            _autosaved = Project;
        });
    }

    /// <summary>Exports the mix of the last chosen state at the project's tempo and octave.</summary>
    public void Export()
    {
        var name = $"{Project.Song.Genre}-{Project.Song.Seed}-{Project.Style}-{_requested.Name}"
            .ToLowerInvariant().Replace(' ', '-');
        var (song, state, folder, tempo, octave, sound, format) =
            (Arranged.Song, _requested, WavFolder, PlayingTempo, Project.Octave, CurrentSound(), Format);
        Start("Export audio", JobKind.Audio, report =>
        {
            var files = WavExporter.Export(song, state, folder, name, tempo, octave, sound, format, report);
            return $"Saved {Path.GetFileName(files.FullPath)} and {Path.GetFileName(files.LoopPath)} in {folder}";
        });
    }

    // A pack is a file named after the project, or after the fallback when the project has no name.
    private static string PackPath(string folder, string projectName, string fallback)
    {
        var name = string.Concat((projectName.Trim().Length > 0 ? projectName.Trim() : fallback)
            .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        return Path.Combine(folder, name + PackManifest.ArchiveExtension);
    }

    /// <summary>The components the next game pack will hold. Everything, until the person chooses otherwise.</summary>
    public PackContents PackContents { get; set; } = PackContents.All;

    /// <summary>About how big each component of a game pack of this theme would be.</summary>
    public PackSizes EstimatePack() => PackSizes.Estimate(Arranged.Song, Format, PlayingTempo, CurrentSound());

    /// <summary>The chosen components of this theme, compressed into one file named after the project.</summary>
    public void ExportPack()
    {
        var (song, tempo, octave, sound) = (Arranged.Song, PlayingTempo, Project.Octave, CurrentSound());
        var (format, file, states, contents) = (Format, PackPath(PackFolder, Project.Name, ThemeName), States, PackContents);
        Start("Export pack", JobKind.Pack, report =>
        {
            GamePack.ExportArchive(song, file, format, tempo, octave, sound, states, contents, report);
            return $"Saved the game pack {file}";
        });
    }

    /// <summary>A game pack for every saved project.</summary>
    public void ExportAllPacks()
    {
        var (files, format, packs) = (ProjectFiles(), Format, PackFolder);
        Start("Batch export", JobKind.Pack, report =>
        {
            var failed = new List<string>();
            for (var i = 0; i < files.Count; i++)
                try
                {
                    var (path, name) = (files[i], Path.GetFileNameWithoutExtension(files[i]));
                    var (first, share) = ((double)i / files.Count, 1.0 / files.Count);
                    report(first, $"Project {i + 1} of {files.Count}: {name}");
                    var project = ProjectFile.Load(path);
                    var arranged = project.Arrange();
                    var bank = project.SoundFont is { } font ? SoundBank.Load(font) : null;
                    var sound = Sound.From(project, bank, arranged.Cutoff);
                    GamePack.ExportArchive(arranged.Song, PackPath(packs, project.Name, name), format,
                        project.Tempo * arranged.TempoScale, project.Octave, sound,
                        [.. project.EffectiveStates.Select(s => GameState.FromProject(project, s.Name))],
                        progress: (done, what) => report(first + done * share, $"Project {i + 1} of {files.Count}: {name}. {what}"));
                }
                // One bad project should not stop the rest.
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
                {
                    failed.Add($"{Path.GetFileNameWithoutExtension(files[i])} ({e.Message})");
                }
            var done = $"Exported {files.Count - failed.Count} of {files.Count} projects into {packs}";
            return failed.Count == 0 ? done : $"{done}. Failed: {string.Join(", ", failed)}";
        });
    }

    public void ExportMidi()
    {
        var (folder, song, tempo, instruments) = (MidiFolder, Arranged.Song, PlayingTempo, Project.EffectiveInstruments);
        var path = Path.Combine(folder, ThemeName + ".mid");
        Start("Export MIDI", JobKind.Midi, report =>
        {
            report(0, "Writing the MIDI file");
            Directory.CreateDirectory(folder);
            MidiFiles.Write(path, song, tempo, instruments);
            report(1, "Done");
            return $"Saved {path}";
        });
    }

    public void ImportMidi(string path) => Try("Import MIDI", () =>
    {
        var song = MidiFiles.Read(path);
        Change(Project with
        {
            Song = song,
            Instruments = Project.EffectiveInstruments.WithGenre(song.Genre),
            Tempo = song.Bpm,
            Mood = default,
            Remix = Remix.None,
            Locks = default,
        }, "import");
        Message = $"Imported {Path.GetFileName(path)}. The file keeps whatever license it came with.";
    });

    private string ThemeName => $"{Project.Song.Genre}-{Project.Song.Seed}-{Project.Style}".ToLowerInvariant();

    // Exports take seconds, so they run off the UI thread, one at a time.
    private void Start(string name, JobKind kind, Func<Action<double, string>, string> work)
    {
        if (_job is not null) return;
        (_jobName, _jobKind, _progress) = (name, kind, null);
        _job = Task.Run(() => work((fraction, status) => _progress = new JobProgress(kind, Math.Clamp(fraction, 0, 1), status)));
        Message = $"{name} is running...";
    }

    /// <summary>Waits for the running export, if there is one, as the editor closes.</summary>
    /// <param name="timeout">The longest to wait.</param>
    /// <returns>True if no export is running any more.</returns>
    public bool WaitForJob(TimeSpan timeout)
    {
        if (_job is not { } job) return true;
        try { job.Wait(timeout); }
        catch (AggregateException) { /* A failed export has nothing more to wait for. */ }
        return job.IsCompleted;
    }

    private void FinishJob()
    {
        if (_job is not { IsCompleted: true } job) return;
        _job = null;
        Message = job.Exception is { } error
            ? $"{_jobName} failed: {error.GetBaseException().Message}"
            : job.Result;
    }

    private void Change(Project next, string label, bool merge = false)
    {
        _history.Apply(next, label, merge);
        Apply();
    }

    // Brings the player in line with the project.
    private void Apply()
    {
        var (next, arranged) = (Project, Arranged);
        if (next.States != _applied.States || next.Layers != _applied.Layers)
        {
            _requested = State(next.EffectiveStates.Any(s => s.Name == _requested.Name) ? _requested.Name : "exploration");
            Player.SetState(_requested);
        }
        if (Player.Status.Playing)
        {
            Player.SetOctave(next.Octave);
            // Another theme or other instruments cross over. New notes over the same chords keep the place.
            if (next.EffectiveInstruments != _applied.EffectiveInstruments || next.Style != _applied.Style || next.SoundFont != _applied.SoundFont
                || !SameFrame(next.Song, _applied.Song))
                Player.Play(arranged.Song, bpm: PlayingTempo, sound: CurrentSound());
            else
            {
                if (arranged != _appliedArrangement || next.StingerDefinitions != _applied.StingerDefinitions)
                    Player.Revise(arranged.Song, cutoff: arranged.Cutoff, definitions: next.EffectiveStingers);
                Player.SetTempo(PlayingTempo);
                Player.SetMix(next.Mix);
            }
        }
        (_applied, _appliedArrangement) = (next, arranged);
        Message = "";
    }

    private static bool SameFrame(Song a, Song b) =>
        a.Genre == b.Genre && a.Tonic == b.Tonic && a.Mode == b.Mode
        && Song.Order.All(kind => a[kind].Chords.SequenceEqual(b[kind].Chords));

    // The file of a saved project: the new extension, or the old one for a project saved by an earlier version.
    private static string ExistingPath(string folder, string name)
    {
        var path = Path.Combine(folder, name + ProjectFile.Extension);
        var old = Path.Combine(folder, name + ProjectFile.LegacyExtension);
        return !File.Exists(path) && File.Exists(old) ? old : path;
    }

    private string ExistingPathOf(string name)
    {
        PathOf(name);
        return ExistingPath(ProjectFolder, name);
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

/// <summary>Peak levels across the intro and the loop, where the loop starts (0 to 1), and how many frames it covers.</summary>
internal sealed record Waveform(float[] Peaks, float LoopStart, int Frames = 0);

/// <summary>What a background export is making.</summary>
internal enum JobKind
{
    /// <summary>A WAV or Ogg file and its loop.</summary>
    Audio,

    /// <summary>One game pack, or a batch of them.</summary>
    Pack,

    /// <summary>A MIDI file.</summary>
    Midi,
}

/// <summary>How far a background export has got.</summary>
/// <param name="Kind">What it is making.</param>
/// <param name="Fraction">From 0 to 1.</param>
/// <param name="Status">What it is doing now.</param>
internal sealed record JobProgress(JobKind Kind, double Fraction, string Status);
