// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// What a project holds. The notes are stored, so a newer composer never changes an old project.
/// </summary>
public sealed record Project(
    Song Song, int Tempo, int Octave, string Style, Mix Mix, string? SoundFont = null,
    Mood Mood = default, Remix Remix = Remix.None, Locks Locks = default,
    string Name = "", string Description = "", string Author = "", string Version = "",
    string Notes = "", string Notices = "", string Website = "", InstrumentSettings? Instruments = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ArrangementSnapshot? Snapshot = null,
    IReadOnlyList<StateSettings>? States = null, LayerThresholds? Layers = null,
    IReadOnlyDictionary<StingerKind, StingerDefinition>? StingerDefinitions = null)
{
    /// <summary>The saved cues, or the original definitions for older projects.</summary>
    public IReadOnlyDictionary<StingerKind, StingerDefinition> EffectiveStingers => StingerDefinitions ?? Stingers.Defaults;

    /// <summary>Game states, falling back to the original presets.</summary>
    public IReadOnlyList<StateSettings> EffectiveStates => States is null ? StateSettings.Defaults
        : [.. States, .. StateSettings.Defaults.Where(d => States.All(s => s.Name != d.Name) && !StateSettings.Required.Contains(d.Name))];

    /// <summary>Layer thresholds, falling back to the original settings.</summary>
    public LayerThresholds EffectiveLayers => Layers ?? LayerThresholds.Default;

    /// <summary>The project's instruments, or the style and genre defaults for an older project.</summary>
    // Freeze the legacy style values here if a built-in style is ever retuned.
    public InstrumentSettings EffectiveInstruments => Instruments ?? InstrumentSettings.From(Style, Song.Genre);

    /// <summary>Uses a matching saved arrangement, otherwise arranges the current inputs.</summary>
    /// <returns>The song, tempo scale and cutoff to play.</returns>
    public Arrangement Arrange() => Snapshot is { } saved && saved.Fingerprint == Fingerprint()
        ? new Arrangement(saved.Song ?? Song, saved.TempoScale, saved.Cutoff)
        : Arranger.Arrange(Song, Mood, Remix);

    internal string Fingerprint() => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new ArrangementInput(Song, Mood, Remix), CoreJson.Default.ArrangementInput)));

    internal ArrangementSnapshot? CaptureArrangement()
    {
        var result = Arrange();
        if (ReferenceEquals(result.Song, Song) && result.TempoScale == 1 && result.Cutoff == 16_000) return null;
        var fingerprint = Fingerprint();
        return Snapshot is { } existing && existing.Fingerprint == fingerprint
            ? existing
            : new ArrangementSnapshot(Arranger.Version, fingerprint, result.TempoScale, result.Cutoff,
                ReferenceEquals(result.Song, Song) ? null : result.Song);
    }

    /// <summary>Starts a project from a seed.</summary>
    /// <param name="seed">Chooses the song.</param>
    /// <param name="genre">The name of a genre.</param>
    /// <param name="style">The name of a style.</param>
    /// <returns>The project, with the style's mixer.</returns>
    public static Project FromSeed(ulong seed, string genre = "Adventure", string style = "Chiptune")
    {
        var song = Composer.Compose(seed, genre);
        return new Project(song, song.Bpm, 0, style, Catalog.FindStyle(style).Mix, Instruments: InstrumentSettings.From(style, genre), States: StateSettings.Defaults, Layers: LayerThresholds.Default, StingerDefinitions: Stingers.Defaults);
    }
}

/// <summary>A persisted mood and remix result linked to its original song and settings.</summary>
public sealed record ArrangementSnapshot(int ArrangerVersion, string Fingerprint, double TempoScale, float Cutoff, Song? Song);

internal sealed record ArrangementInput(Song Song, Mood Mood, Remix Remix);

/// <summary>
/// Reads and writes <c>.SHVLCHCK_SNDTRK_project</c> files: indented JSON that can be read and edited by hand.
/// Files from earlier versions, a zip holding <c>project.json</c>, are still read.
/// </summary>
public static class ProjectFile
{
    /// <summary>The file layout this version writes.</summary>
    public const int SchemaVersion = 5;
    /// <summary>The file extension, with its dot.</summary>
    public const string Extension = ".SHVLCHCK_SNDTRK_project";
    /// <summary>The extension projects had before version 0.2.2. They are still read, and are saved with the new one.</summary>
    public const string LegacyExtension = ".shvlproj";
    private const string EntryName = "project.json";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    private static readonly CoreJson Strict = new(new JsonSerializerOptions(CoreJson.Default.Options)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    });

    /// <summary>Writes to a temporary file first, so a crash cannot leave half a project behind.</summary>
    /// <param name="path">Where to write.</param>
    /// <param name="project">What to write.</param>
    /// <exception cref="ArgumentNullException"><paramref name="project"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    public static void Save(string path, Project project)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(project);
        project = project with { Instruments = project.EffectiveInstruments, Snapshot = project.CaptureArrangement(),
            States = project.EffectiveStates, Layers = project.EffectiveLayers,
            StingerDefinitions = project.EffectiveStingers.ToDictionary(c => c.Key, c => c.Value with { Alternates = c.Value.Alternates ?? [] }) };
        var root = new JsonObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["project"] = JsonSerializer.SerializeToNode(project, CoreJson.Default.Project),
        };
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, root.ToJsonString(Indented), new UTF8Encoding(false));
        File.Move(temporary, path, overwrite: true);
    }

    /// <param name="path">The file to read.</param>
    /// <returns>The project.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The file is not a project this version can read.</exception>
    public static Project Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            var root = JsonNode.Parse(ReadJson(path));
            var version = root?["schemaVersion"]?.GetValue<int>() ?? 0;
            if (version > SchemaVersion)
                throw new InvalidDataException("The project was saved by a newer version of the engine.");
            // Version 1 had one genre, one style and no mixer.
            if (version == 1 && root!["project"] is JsonObject old)
            {
                old["style"] = "Chiptune";
                old["mix"] = JsonSerializer.SerializeToNode(Catalog.FindStyle("Chiptune").Mix, CoreJson.Default.Mix);
            }
            if (version < 1) throw new InvalidDataException("The file is not a soundtrack project.");
            // Projects saved before sections C and Break existed get them from B and A.
            if (root!["project"] is JsonObject saved)
            {
                AddMissingSections(saved["song"]);
                AddMissingSections(saved["snapshot"]?["song"]);
                AddMissingParts(saved);
            }
            if (version == SchemaVersion)
                foreach (var (field, _) in root!.AsObject())
                    Require(field is "schemaVersion" or "project", field, "unknown field");
            var project = root!["project"].Deserialize(version == SchemaVersion ? Strict.Project : CoreJson.Default.Project)
                ?? throw new InvalidDataException("The project is empty.");
            project = project with { Instruments = project.EffectiveInstruments, States = project.EffectiveStates, Layers = project.EffectiveLayers, StingerDefinitions = WithNewCues(project.EffectiveStingers, version < SchemaVersion) };
            if (version == SchemaVersion) Validate(project);
            return project;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or NullReferenceException or KeyNotFoundException or InvalidCastException)
        {
            throw new InvalidDataException($"The project file is damaged: {e.Message}", e);
        }
    }

    // Projects saved before a cue existed get its original definition. Before schema 5 the second and third version
    // of a cue were not saved: a cue that still has the original tune gets the built-in versions, and an edited
    // one keeps only its own, as it always played.
    private static IReadOnlyDictionary<StingerKind, StingerDefinition> WithNewCues(IReadOnlyDictionary<StingerKind, StingerDefinition> saved, bool migrate)
    {
        StingerDefinition Cue(StingerKind kind) => !saved.TryGetValue(kind, out var definition) ? Stingers.Defaults[kind]
            : !migrate || definition.Alternates is not null ? definition
            : Stingers.IsOriginal(kind, definition) ? Stingers.Defaults[kind] : definition with { Alternates = [] };
        return Enum.GetValues<StingerKind>().ToDictionary(kind => kind, Cue);
    }

    // C repeats B, and the break is the first bars of A without drums or tune. Both are meant to be varied afterwards.
    private static void AddMissingSections(JsonNode? song)
    {
        if (song is not JsonObject s || s["a"] is not JsonObject a || s["b"] is not JsonObject b) return;
        if (s["c"] is null)
        {
            var c = (JsonObject)b.DeepClone();
            c["name"] = "c";
            s["c"] = c;
        }
        if (s["break"] is not null) return;

        var bars = Math.Min(4, a["bars"]?.GetValue<int>() ?? 4);
        var limit = bars * Music.TicksPerBar;
        var rest = (JsonObject)a.DeepClone();
        rest["name"] = "break";
        rest["bars"] = bars;
        rest["chords"] = new JsonArray([.. (a["chords"] as JsonArray ?? []).Take(bars).Select(c => JsonValue.Create(c!.GetValue<int>()))]);
        foreach (var track in (rest["tracks"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var quiet = track["role"]?.ToString() is "Drums" or "Melody";
            var notes = (track["notes"] as JsonArray ?? []).OfType<JsonObject>()
                .Where(n => !quiet && n["start"]!.GetValue<int>() < limit).Select(n => (JsonNode)n.DeepClone()).ToArray();
            foreach (var note in notes.OfType<JsonObject>())
                note["length"] = Math.Min(note["length"]!.GetValue<int>(), limit - note["start"]!.GetValue<int>());
            track["notes"] = new JsonArray(notes);
        }
        s["break"] = rest;
    }

    // Projects saved before the pad and the counter-melody existed get both as empty parts, with the sounds and
    // mixer strips of their style, so they can be written with Vary.
    private static void AddMissingParts(JsonObject project)
    {
        foreach (var song in new[] { project["song"], project["snapshot"]?["song"] }.OfType<JsonObject>())
            foreach (var kind in new[] { "intro", "a", "b", "c", "break", "outro" })
                if (song[kind]?["tracks"] is JsonArray tracks)
                    foreach (var role in new[] { nameof(Role.Pad), nameof(Role.CounterMelody) })
                        if (!tracks.OfType<JsonObject>().Any(t => t["role"]?.ToString() == role))
                            tracks.Add((JsonNode)new JsonObject { ["role"] = role, ["notes"] = new JsonArray() });

        var style = Catalog.Styles.FirstOrDefault(s => s.Name == project["style"]?.ToString());
        if (style is null) return;
        if (project["mix"] is JsonObject mix && JsonSerializer.SerializeToNode(style.Mix, CoreJson.Default.Mix) is JsonObject fresh)
            foreach (var name in new[] { "pad", "counterMelody" })
                mix[name] ??= fresh[name]?.DeepClone();

        if (project["instruments"] is not JsonObject instruments) return;
        var patches = JsonSerializer.SerializeToNode(style, CoreJson.Default.Style)!;
        foreach (var name in new[] { "pad", "counterMelody" })
            instruments[name] ??= patches[name]?.DeepClone();
        var genre = Catalog.Genres.FirstOrDefault(g => g.Name == project["song"]?["genre"]?.ToString()) ?? Catalog.Genres[0];
        instruments["padProgram"] ??= genre.PadProgram;
        instruments["counterProgram"] ??= genre.CounterProgram;
    }

    private static void Require([DoesNotReturnIf(false)] bool condition, string field, string problem)
    {
        if (!condition) throw new InvalidDataException($"{field}: {problem}.");
    }

    private static void Validate(Project project)
    {
        Require(project.Tempo > 0, "project.tempo", "must be positive");
        Require(project.Octave is >= -2 and <= 2, "project.octave", "must be between -2 and 2");
        Require(project.Mood.Energy is >= -1 and <= 1, "project.mood.energy", "must be between -1 and 1");
        Require(project.Mood.Tension is >= -1 and <= 1, "project.mood.tension", "must be between -1 and 1");
        Require(project.Mood.Brightness is >= -1 and <= 1, "project.mood.brightness", "must be between -1 and 1");
        Require((project.Remix & ~(Remix.Simple | Remix.Complex | Remix.Slower | Remix.Sadder
            | Remix.Faster | Remix.Happier | Remix.HalfTime | Remix.Swing | Remix.Muffled)) == 0,
            "project.remix", "contains unknown flags");
        var instruments = project.EffectiveInstruments;
        Require(Enum.IsDefined(instruments.DrumKit), "project.instruments.drumKit", "unknown drum kit");
        foreach (var (name, patch) in new[] { ("bass", instruments.Bass), ("harmony", instruments.Harmony), ("melody", instruments.Melody),
            ("pad", instruments.Pad), ("counterMelody", instruments.CounterMelody) })
            Require(Enum.IsDefined(patch.Wave), $"project.instruments.{name}.wave", "unknown wave");
        Require(instruments.BassProgram is >= 0 and <= 127, "project.instruments.bassProgram", "must be between 0 and 127");
        Require(instruments.HarmonyProgram is >= 0 and <= 127, "project.instruments.harmonyProgram", "must be between 0 and 127");
        Require(instruments.MelodyProgram is >= 0 and <= 127, "project.instruments.melodyProgram", "must be between 0 and 127");
        Require(instruments.PadProgram is >= 0 and <= 127, "project.instruments.padProgram", "must be between 0 and 127");
        Require(instruments.CounterProgram is >= 0 and <= 127, "project.instruments.counterProgram", "must be between 0 and 127");
        var states = project.EffectiveStates;
        Require(states.All(s => s is not null && !string.IsNullOrWhiteSpace(s.Name)), "project.states", "state names cannot be empty");
        Require(states.Select(s => s.Name).Distinct(StringComparer.Ordinal).Count() == states.Count,
            "project.states", "state names must be unique");
        foreach (var name in StateSettings.Required)
            Require(states.Any(s => s.Name == name), "project.states", $"missing required state '{name}'");
        foreach (var state in states)
        {
            Require(state.Intensity is >= 0 and <= 1, $"project.states.{state.Name}.intensity", "must be between 0 and 1");
            Require(state.Cutoff is > 0 and <= 16_000, $"project.states.{state.Name}.cutoff", "must be between 0 and 16000");
            Require(state.Muted.All(r => Enum.IsDefined(r)) && state.Muted.Distinct().Count() == state.Muted.Count,
                $"project.states.{state.Name}.muted", "requires distinct defined roles");
        }
        foreach (var role in Enum.GetValues<Role>())
            Require(project.EffectiveLayers.Threshold(role) is >= 0 and <= 1, $"project.layers.{role}", "must be between 0 and 1");
        Require(project.EffectiveLayers.Hysteresis is >= 0 and <= 1, "project.layers.hysteresis", "must be between 0 and 1");
        ValidateStingers(project.EffectiveStingers);
        ValidateSong(project.Song, "project.song");
        if (project.Snapshot is { } snapshot && snapshot.Fingerprint == project.Fingerprint())
        {
            Require(snapshot.ArrangerVersion > 0, "project.snapshot.arrangerVersion", "must be positive");
            Require(snapshot.TempoScale > 0 && double.IsFinite(snapshot.TempoScale), "project.snapshot.tempoScale", "must be positive and finite");
            Require(snapshot.Cutoff > 0 && float.IsFinite(snapshot.Cutoff), "project.snapshot.cutoff", "must be positive and finite");
            if (snapshot.Song is { } arranged) ValidateSong(arranged, "project.snapshot.song");
        }
    }

    private static void ValidateStingers(IReadOnlyDictionary<StingerKind, StingerDefinition> definitions)
    {
        Require(definitions.Count == Enum.GetValues<StingerKind>().Length &&
            Enum.GetValues<StingerKind>().All(definitions.ContainsKey), "project.stingerDefinitions", "requires every named cue");
        foreach (var (kind, definition) in definitions)
        {
            var path = $"project.stingerDefinitions.{kind}";
            Require(definition is not null, path, "definition cannot be null");
            Require(definition.Alternates is { } alternates && (alternates.Count == 0 || alternates.Count == Stingers.Versions - 1),
                $"{path}.alternates", $"requires none or {Stingers.Versions - 1} versions");
            ValidateCue(definition, path);
            for (var i = 0; i < definition.Alternates!.Count; i++)
            {
                var alternate = definition.Alternates[i];
                Require(alternate is not null && alternate.Alternates is null, $"{path}.alternates", "a version cannot hold versions");
                ValidateCue(alternate, $"{path}.alternates[{i}]");
            }
        }
    }

    private static void ValidateCue(StingerDefinition definition, string path)
    {
        {
            Require(definition.Bars is > 0 and <= int.MaxValue / Music.TicksPerBar, $"{path}.bars", "invalid bar count");
            var steps = definition.Bars * (Music.TicksPerBar / Music.TicksPerStep);
            foreach (var note in definition.Notes)
            {
                Require(note is not null, $"{path}.notes", "note cannot be null");
                Require(note.Role is Role.Bass or Role.Harmony or Role.Melody, $"{path}.notes.role", "requires a pitched role");
                Require(note.Step >= 0 && note.Step < steps && note.Length > 0 && note.Length <= steps - note.Step,
                    $"{path}.notes.step/length", "must fit inside the cue");
                Require(note.Root is >= 0 and <= 127 && note.Degree is >= -127 and <= 127,
                    $"{path}.notes.root/degree", "invalid pitch parameters");
                Require(note.Velocity is >= 1 and <= 127, $"{path}.notes.velocity", "must be between 1 and 127");
                foreach (var mode in Enum.GetValues<Mode>())
                {
                    Require(Music.Pitch(note.Root, mode, note.Degree) >= 0 &&
                        Music.Pitch(note.Root + 11, mode, note.Degree + (note.FollowsChord ? 6 : 0)) <= 127,
                        $"{path}.notes.root/degree", "pitch must fit MIDI range in every key and chord");
                }
            }
            foreach (var drum in definition.Drums)
                Require(drum is not null && drum.Step >= 0 && drum.Step < steps && drum.Pitch is >= 0 and <= 127,
                    $"{path}.drums", "requires a valid step and MIDI pitch");
        }
    }

    private static void ValidateSong(Song song, string path)
    {
        Require(song.Tonic is >= 0 and <= 11, $"{path}.tonic", "must be between 0 and 11");
        Require(Enum.IsDefined(song.Mode), $"{path}.mode", "unknown mode");
        Require(song.Bpm > 0, $"{path}.bpm", "must be positive");
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            var section = song[kind];
            var field = $"{path}.{kind.ToString().ToLowerInvariant()}";
            Require(section.Bars is > 0 and <= int.MaxValue / Music.TicksPerBar, $"{field}.bars", "invalid bar count");
            Require(section.Chords.Count == section.Bars && section.Chords.All(c => c is >= 0 and <= 6),
                $"{field}.chords", "requires one degree from 0 to 6 per bar");
            Require(section.Tracks.Count == Enum.GetValues<Role>().Length
                && section.Tracks.All(t => t is not null && Enum.IsDefined(t.Role))
                && section.Tracks.Select(t => t.Role).Distinct().Count() == section.Tracks.Count,
                $"{field}.tracks", "requires each role exactly once");
            foreach (var track in section.Tracks)
                foreach (var note in track.Notes)
                {
                    var at = $"{field}.tracks.{track.Role}.notes";
                    Require(note.Pitch is >= 0 and <= 127, $"{at}.pitch", "must be between 0 and 127");
                    Require(note.Velocity is >= 1 and <= 127, $"{at}.velocity", "must be between 1 and 127");
                    Require(note.Start >= 0 && note.Start < section.LengthTicks, $"{at}.start", "must be inside the section");
                    Require(note.Length > 0, $"{at}.length", "must be positive");
                }
        }
    }

    // A zip begins with the letters PK. Anything else is taken to be the JSON itself.
    private static byte[] ReadJson(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 2 || bytes[0] != (byte)'P' || bytes[1] != (byte)'K') return bytes;
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var entry = zip.GetEntry(EntryName) ?? throw new InvalidDataException("The file holds no project.");
        using var stream = entry.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
