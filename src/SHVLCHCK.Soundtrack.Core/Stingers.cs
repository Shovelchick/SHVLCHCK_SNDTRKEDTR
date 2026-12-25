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
}

/// <summary>A pitched cue event expressed relative to a key and optionally a chord.</summary>
public sealed record StingerNote(Role Role, int Step, int Length, int Root, int Degree, int Velocity, bool FollowsChord);

/// <summary>A fixed drum event in a cue.</summary>
public sealed record StingerDrum(int Step, int Pitch);

/// <summary>The saved relative events and duration of a cue.</summary>
public sealed record StingerDefinition(int Bars, IReadOnlyList<StingerNote> Notes, IReadOnlyList<StingerDrum> Drums);

/// <summary>Interprets the saved or original cue definitions in a sounding key and chord.</summary>
public static class Stingers
{
    /// <summary>The original thirteen cue definitions, loaded from embedded data.</summary>
    public static IReadOnlyDictionary<StingerKind, StingerDefinition> Defaults { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<StingerKind, StingerDefinition>(
            Enum.GetValues<StingerKind>().ToDictionary(kind => kind, Read));

    private static StingerDefinition Read(StingerKind kind)
    {
        using var stream = typeof(Stingers).Assembly.GetManifestResourceStream($"Stingers.{kind}")
            ?? throw new InvalidDataException($"The embedded stinger {kind} is missing.");
        using var reader = new StreamReader(stream);
        var definition = Catalog.Read(reader.ReadToEnd(), CoreJson.Default.StingerDefinition);
        return definition with { Notes = Array.AsReadOnly(definition.Notes.ToArray()), Drums = Array.AsReadOnly(definition.Drums.ToArray()) };
    }

    /// <summary>How many bars a stinger lasts.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="definitions">The saved definitions, or the original ones.</param>
    /// <returns>The length in bars.</returns>
    public static int Bars(StingerKind kind, IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null) =>
        (definitions ?? Defaults)[kind].Bars;

    /// <summary>Interprets one stinger.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="tonic">The pitch class of the key, 0 to 11.</param>
    /// <param name="mode">The scale.</param>
    /// <param name="chord">The scale degree of the chord it starts on.</param>
    /// <param name="definitions">The saved definitions, or the original ones.</param>
    /// <returns>The stinger as a one-section song.</returns>
    public static Section Write(StingerKind kind, int tonic, Mode mode, int chord,
        IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null)
    {
        const int Step = Music.TicksPerStep;
        var definition = (definitions ?? Defaults)[kind];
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
