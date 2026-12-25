// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// What is played: progressions, patterns, tempo range and instruments. Patterns are lists of
/// <c>[step, length, scale degrees above the chord root...]</c>, with sixteen steps to a bar.
/// The pad holds each chord as the notes of one of <c>PadVoicings</c> (scale degrees above the chord root), joining
/// repeats of a chord for up to <c>PadHold</c> bars. The counter-melody plays <c>CounterRhythms</c>
/// (<c>[step, length]</c> pairs) a few steps below the tune. Both fall back to plain triads and the genre's own
/// rhythms when a genre leaves them out.
/// </summary>
public sealed record Genre(
    string Name, int TempoMin, int TempoSteps, Mode[] Modes, Dictionary<Mode, int[][][]> Progressions,
    int[][] Kicks, int[] Snares, int HatChance, int[] HatEvery, bool Fill, int[][] Toms, bool Shaker,
    int[][][] Bass, int[][] Arpeggios, int[][][] Chords, int[][][] Rhythms,
    int BassProgram, int HarmonyProgram, int MelodyProgram,
    int[][]? PadVoicings = null, int PadHold = 2, int PadProgram = 89,
    int[][][]? CounterRhythms = null, int CounterProgram = 73)
{
    /// <summary>Reads a genre from JSON.</summary>
    /// <param name="json">The genre file's text.</param>
    /// <returns>The genre.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
    /// <exception cref="InvalidDataException">The genre is incomplete or cannot be composed from.</exception>
    public static Genre Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var genre = Catalog.Read(json, CoreJson.Default.Genre);
        var usable = genre.Modes.Length > 0 && genre.TempoMin > 0 && genre.TempoSteps > 0
            && genre.Modes.All(m => genre.Progressions.TryGetValue(m, out var p) && p.Length >= 2
                && p.All(pair => pair.Length == 2 && pair.All(half => half.Length == 4)))
            && genre.Kicks.Length > 0 && genre.HatEvery.Length == 2 && genre.Toms.Length > 0
            && genre.Bass.Length > 0 && genre.Rhythms.Length > 0 && (genre.Arpeggios.Length > 0 || genre.Chords.Length > 0)
            && genre.PadHold >= 1 && genre.Voicings.All(v => v.Length > 0)
            && genre.Answers.All(rhythm => rhythm.Length > 0 && rhythm.All(hit => hit.Length == 2 && hit[0] is >= 0 and < 16 && hit[1] > 0));
        return usable ? genre : throw new InvalidDataException($"The genre {genre.Name} is incomplete.");
    }

    /// <summary>The chords the pad plays, as scale degrees above the chord root.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int[][] Voicings => PadVoicings is { Length: > 0 } ? PadVoicings : [[0, 2, 4]];

    /// <summary>The rhythms the counter-melody plays, as <c>[step, length]</c> pairs.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int[][][] Answers => CounterRhythms is { Length: > 0 } ? CounterRhythms : Rhythms;
}

/// <summary>The shape of a synth voice's oscillator.</summary>
public enum Wave
{
    /// <summary>A pulse wave, with its width set by the patch's duty.</summary>
    Pulse,

    /// <summary>A triangle wave.</summary>
    Triangle,

    /// <summary>A sawtooth wave.</summary>
    Saw,
}

/// <summary>The set of drum sounds a style uses.</summary>
public enum DrumKit
{
    /// <summary>Noise and pulse drums in the manner of an old sound chip.</summary>
    Chip,

    /// <summary>Synthesised drum machine sounds.</summary>
    Electronic,
}

/// <summary>A synth voice. Times are in seconds, detune in cents and cutoff in hertz (0 is open).</summary>
public sealed record Patch(
    Wave Wave, float Level, float Duty = 0.5f, float Attack = 0.002f, float Decay = 0.12f, float Sustain = 0.65f,
    float Release = 0.03f, float Detune = 0, float Cutoff = 0, float Drive = 0, float Chorus = 0);

/// <summary>How it sounds: the instruments and the mixer settings they start with.</summary>
/// <param name="Name">The style's name, as presets refer to it.</param>
/// <param name="DrumKit">The drum sounds.</param>
/// <param name="Bass">The bass voice.</param>
/// <param name="Harmony">The chord voice.</param>
/// <param name="Melody">The lead voice.</param>
/// <param name="Pad">The voice of the long chords.</param>
/// <param name="CounterMelody">The quieter second tune.</param>
/// <param name="Mix">The mixer settings a new project starts with.</param>
/// <param name="Sampled">Plays through a SoundFont the user supplies instead of the synth.</param>
public sealed record Style(
    string Name, DrumKit DrumKit, Patch Bass, Patch Harmony, Patch Melody, Patch Pad, Patch CounterMelody, Mix Mix,
    bool Sampled = false);

/// <summary>The saved instrument settings and SoundFont programs of a project.</summary>
public sealed record InstrumentSettings(
    DrumKit DrumKit, Patch Bass, Patch Harmony, Patch Melody, Patch Pad, Patch CounterMelody, bool Sampled,
    int BassProgram, int HarmonyProgram, int MelodyProgram, int PadProgram, int CounterProgram)
{
    /// <summary>Copies the current style and genre settings.</summary>
    /// <param name="style">The style name.</param>
    /// <param name="genre">The genre name.</param>
    /// <returns>The instrument settings.</returns>
    public static InstrumentSettings From(string style, string genre)
    {
        var found = Catalog.FindStyle(style);
        return new InstrumentSettings(found.DrumKit, found.Bass, found.Harmony, found.Melody, found.Pad, found.CounterMelody, found.Sampled, 0, 0, 0, 0, 0)
            .WithGenre(genre);
    }

    /// <summary>Updates only the SoundFont programs for a genre.</summary>
    /// <param name="genre">The genre name.</param>
    /// <returns>The updated settings.</returns>
    public InstrumentSettings WithGenre(string genre)
    {
        var found = Catalog.Genres.FirstOrDefault(g => g.Name == genre) ?? Catalog.Genres[0];
        return this with { BassProgram = found.BassProgram, HarmonyProgram = found.HarmonyProgram, MelodyProgram = found.MelodyProgram,
            PadProgram = found.PadProgram, CounterProgram = found.CounterProgram };
    }
}

/// <summary>A named starting point.</summary>
public sealed record Preset(
    string Name, string Genre, string Style, ulong Seed, Mood Mood = default, Remix Remix = Remix.None);

/// <summary>The genres, styles and presets that ship with the engine.</summary>
public static class Catalog
{
    /// <summary>The genres that ship with the engine.</summary>
    public static IReadOnlyList<Genre> Genres { get; } =
        [.. new[] { "adventure", "classical", "rock", "pop", "ambient", "horror", "synthwave", "orchestral" }.Select(n => Genre.Parse(Embedded($"Genres.{n}")))];

    /// <summary>The styles that ship with the engine.</summary>
    public static IReadOnlyList<Style> Styles { get; } =
        [.. new[] { "chiptune", "electronic", "realistic", "softpads", "retrosynth", "handheld" }.Select(n => Read(Embedded($"Styles.{n}"), CoreJson.Default.Style))];

    /// <summary>The presets that ship with the engine.</summary>
    public static IReadOnlyList<Preset> Presets { get; } =
    [
        new("Overworld", "Adventure", "Chiptune", 1),
        new("Night drive", "Pop", "Electronic", 21),
        new("Boss fight", "Rock", "Electronic", 66, new Mood(Energy: 0.6f, Tension: 0.8f)),
        new("Town", "Adventure", "Chiptune", 34, new Mood(Energy: -0.3f, Brightness: 0.6f)),
        new("Menu", "Pop", "Electronic", 12, new Mood(Energy: -0.6f, Tension: -0.5f), Remix.Simple),
        new("Arcade rush", "Rock", "Chiptune", 8),
        new("Royal court", "Classical", "Chiptune", 5),
        new("Neon dungeon", "Adventure", "Electronic", 13),
        new("Drifting", "Ambient", "Soft pads", 3, new Mood(Energy: -0.4f)),
        new("Crypt", "Horror", "Soft pads", 9, new Mood(Tension: 0.6f)),
        new("Chrome highway", "Synthwave", "Retro synth", 27),
        new("Final battle", "Orchestral", "Electronic", 40, new Mood(Energy: 0.5f, Tension: 0.5f)),
    ];

    /// <exception cref="InvalidDataException">No genre has that name.</exception>
    public static Genre FindGenre(string name) => Genres.FirstOrDefault(g => g.Name == name)
        ?? throw new InvalidDataException($"There is no genre called {name}.");

    /// <exception cref="InvalidDataException">No style has that name.</exception>
    public static Style FindStyle(string name) => Styles.FirstOrDefault(s => s.Name == name)
        ?? throw new InvalidDataException($"There is no style called {name}.");

    internal static T Read<T>(string json, JsonTypeInfo<T> type)
    {
        try
        {
            return JsonSerializer.Deserialize(json, type) ?? throw new InvalidDataException("The file is empty.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The file is not valid.", e);
        }
    }

    private static string Embedded(string name)
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
