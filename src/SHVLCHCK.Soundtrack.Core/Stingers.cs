// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>Short one-shot cues.</summary>
public enum StingerKind
{
    /// <summary>A bright rising figure for winning.</summary>
    Victory,

    /// <summary>A short upward run for gaining a level.</summary>
    LevelUp,

    /// <summary>A falling figure for losing.</summary>
    GameOver,

    /// <summary>A short, bright rising motif for picking up an item or finding treasure.</summary>
    ItemGet,

    /// <summary>A fuller, more triumphant figure for finishing a quest or objective.</summary>
    QuestComplete,

    /// <summary>A sharp, tense hit for an enemy spotted or combat beginning.</summary>
    Danger,

    /// <summary>A heavy, dramatic build for a boss appearing, before the boss music.</summary>
    BossAppears,

    /// <summary>A mysterious, sparkling reveal for a discovery or secret.</summary>
    Discovery,

    /// <summary>A calm, reassuring chime for a checkpoint or save.</summary>
    Checkpoint,

    /// <summary>A short falling figure for losing a life, so play can continue.</summary>
    PlayerDeath,

    /// <summary>Urgent, quickening pulses for a timer running low.</summary>
    LowTime,

    /// <summary>A satisfying resolving chord for a puzzle solved.</summary>
    PuzzleSolved,

    /// <summary>A short title phrase for entering a new area.</summary>
    AreaEntered,

    /// <summary>A low, falling figure for a wrong answer, a locked door or a failed quest.</summary>
    Failure,

    /// <summary>A rising call with a drum roll for allies or a power-up arriving in the middle of a fight.</summary>
    Reinforcements,
}

/// <summary>A pitched cue event expressed relative to a key and optionally a chord.</summary>
public sealed record StingerNote(Role Role, int Step, int Length, int Root, int Degree, int Velocity, bool FollowsChord);

/// <summary>A fixed drum event in a cue.</summary>
public sealed record StingerDrum(int Step, int Pitch);

/// <summary>The saved relative events and duration of a cue.</summary>
/// <param name="Bars">How many bars the cue lasts.</param>
/// <param name="Notes">The pitched events.</param>
/// <param name="Drums">The drum events.</param>
/// <param name="Alternates">
/// The second and third version of the cue, saved with it so that later changes to the built-in tunes cannot alter
/// an old song. Empty when the cue has one version. Null in an alternate itself, which has no versions of its own,
/// and in a cue read from a project saved before schema 5, until it is loaded.
/// </param>
public sealed record StingerDefinition(int Bars, IReadOnlyList<StingerNote> Notes, IReadOnlyList<StingerDrum> Drums,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<StingerDefinition>? Alternates = null);

/// <summary>Interprets the saved or original cue definitions in a sounding key and chord.</summary>
public static class Stingers
{
    /// <summary>How many versions every cue has. The first is the cue in a project; the others are built in.</summary>
    public const int Versions = 3;

    /// <summary>
    /// The original cue definitions, loaded from embedded data, each holding its other versions in
    /// <see cref="StingerDefinition.Alternates"/>. A new project starts from these and saves all of them.
    /// </summary>
    public static IReadOnlyDictionary<StingerKind, StingerDefinition> Defaults { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<StingerKind, StingerDefinition>(
            Enum.GetValues<StingerKind>().ToDictionary(kind => kind, kind => Read(kind) with
            {
                Alternates = Array.AsReadOnly(Enumerable.Range(2, Versions - 1).Select(version => Read(kind, version)).ToArray()),
            }));

    /// <summary>
    /// Whether a saved cue has the original tune, whatever versions it holds. A project saved before schema 5
    /// did not hold the versions, so one with the original tune gets the built-in versions when it is loaded.
    /// </summary>
    internal static bool IsOriginal(StingerKind kind, StingerDefinition saved)
    {
        var original = Defaults[kind];
        return saved.Bars == original.Bars && saved.Notes.SequenceEqual(original.Notes) && saved.Drums.SequenceEqual(original.Drums);
    }

    private static StingerDefinition Read(StingerKind kind, int version = 1)
    {
        var name = version == 1 ? $"Stingers.{kind}" : $"Stingers.{kind}.{version}";
        using var stream = typeof(Stingers).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException($"The embedded stinger {kind} (version {version}) is missing.");
        using var reader = new StreamReader(stream);
        var definition = Catalog.Read(reader.ReadToEnd(), CoreJson.Default.StingerDefinition);
        return definition with { Notes = Array.AsReadOnly(definition.Notes.ToArray()), Drums = Array.AsReadOnly(definition.Drums.ToArray()) };
    }

    /// <summary>How many bars a stinger lasts.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="definitions">The saved definitions, or the original ones.</param>
    /// <param name="version">Which version of the cue, from 0 to <see cref="Versions"/> - 1.</param>
    /// <returns>The length in bars.</returns>
    public static int Bars(StingerKind kind, IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null, int version = 0) =>
        Definition(kind, definitions, version).Bars;

    /// <summary>How many versions a cue has in a project.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="definitions">The saved definitions, or the original ones.</param>
    /// <returns>One for the saved cue and one for each of its saved alternates: <see cref="Versions"/>, unless the cue has no alternates.</returns>
    public static int VersionsOf(StingerKind kind, IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null) =>
        1 + (Saved(kind, definitions).Alternates?.Count ?? 0);

    private static StingerDefinition Saved(StingerKind kind, IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions) =>
        definitions is not null && definitions.TryGetValue(kind, out var saved) ? saved : Defaults[kind];

    /// <summary>The definition of one version of a cue.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="definitions">The saved definitions, or the original ones.</param>
    /// <param name="version">Which version, from 0 to <see cref="Versions"/> - 1. The first is the saved cue, the others its saved alternates. A cue without alternates has only the first, which every number returns.</param>
    /// <returns>The definition.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="version"/> is not a version.</exception>
    public static StingerDefinition Definition(StingerKind kind, IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null, int version = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(version);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(version, Versions);
        var saved = Saved(kind, definitions);
        return version == 0 || saved.Alternates is not { Count: > 0 } alternates ? saved : alternates[Math.Min(version, alternates.Count) - 1];
    }

    /// <summary>Interprets one stinger.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="tonic">The pitch class of the key, 0 to 11.</param>
    /// <param name="mode">The scale.</param>
    /// <param name="chord">The scale degree of the chord it starts on.</param>
    /// <param name="definitions">The saved definitions, or the original ones.</param>
    /// <param name="version">Which version of the cue, from 0 to <see cref="Versions"/> - 1.</param>
    /// <returns>The stinger as a one-section song.</returns>
    public static Section Write(StingerKind kind, int tonic, Mode mode, int chord,
        IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null, int version = 0)
    {
        const int Step = Music.TicksPerStep;
        var definition = Definition(kind, definitions, version);
        Track Pitched(Role role) => new(role, [.. definition.Notes.Where(n => n.Role == role).Select(n =>
            new Note(n.Step * Step, n.Length * Step - Step / 4,
                Music.Pitch(n.Root + tonic, mode, n.Degree + (n.FollowsChord ? chord : 0)), n.Velocity))]);

        return new Section(kind.ToString(), definition.Bars, [.. Enumerable.Repeat(chord, definition.Bars)],
        [
            new Track(Role.Drums, [.. definition.Drums.Select(d => new Note(d.Step * Step, Step / 2, d.Pitch, 110))]),
            Pitched(Role.Bass), Pitched(Role.Harmony), Pitched(Role.Melody),
        ]);
    }
}
