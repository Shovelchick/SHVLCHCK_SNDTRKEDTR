// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>The part a track plays. Roles are the engine's layers and, later, its stems.</summary>
public enum Role
{
    /// <summary>Kick, snare and hats.</summary>
    Drums,

    /// <summary>The bass line.</summary>
    Bass,

    /// <summary>Chords or arpeggios.</summary>
    Harmony,

    /// <summary>The tune.</summary>
    Melody,

    /// <summary>Toms and shakers.</summary>
    Percussion,

    /// <summary>Long chords held under everything.</summary>
    Pad,

    /// <summary>A second, quieter tune that answers the melody.</summary>
    CounterMelody,
}

/// <summary>Names of roles for people to read.</summary>
public static class RoleNames
{
    /// <summary>The name of a role as the editor shows it, such as <c>Counter-melody</c>.</summary>
    /// <param name="role">The role.</param>
    /// <returns>The name to show.</returns>
    public static string Label(this Role role) => role == Role.CounterMelody ? "Counter-melody" : role.ToString();
}

/// <summary>A note. Times are in ticks from the start of its section.</summary>
public readonly record struct Note(int Start, int Length, int Pitch, int Velocity);

/// <summary>The notes of one role within one section.</summary>
public sealed record Track(Role Role, IReadOnlyList<Note> Notes);

/// <summary>A stretch of music in 4/4. <c>Chords</c> holds one scale degree (0 to 6) per bar.</summary>
public sealed record Section(string Name, int Bars, IReadOnlyList<int> Chords, IReadOnlyList<Track> Tracks)
{
    /// <summary>The length of the section in ticks.</summary>
    public int LengthTicks => Bars * Music.TicksPerBar;

    /// <summary>The track of one role.</summary>
    /// <param name="role">The role.</param>
    public Track this[Role role] => Tracks.First(t => t.Role == role);

    /// <summary>A copy with other notes for one role.</summary>
    /// <param name="role">The role to change.</param>
    /// <param name="notes">Its new notes, in any order.</param>
    /// <returns>The changed section.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="notes"/> is null.</exception>
    public Section With(Role role, IEnumerable<Note> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        return this with
        {
            Tracks = [.. Tracks.Select(t => t.Role == role
                ? new Track(role, [.. notes.OrderBy(n => n.Start).ThenBy(n => n.Pitch)])
                : t)],
        };
    }
}

/// <summary>The parts of a song.</summary>
public enum SectionKind
{
    /// <summary>Plays once at the start.</summary>
    Intro,

    /// <summary>The first part of the loop.</summary>
    A,

    /// <summary>The second part of the loop.</summary>
    B,

    /// <summary>Plays once to end the song.</summary>
    Outro,

    /// <summary>A contrasting eight bars with its own chords and tune. Plays in the loop, after A and B.</summary>
    C,

    /// <summary>Four quiet bars for calm moments, or to build back up. Plays only when asked for.</summary>
    Break,
}

/// <summary>
/// A generated song. The intro plays once, then A, B, A and C repeat. The break plays only when asked for,
/// and the outro ends the song on request.
/// </summary>
public sealed record Song(
    ulong Seed,
    int GeneratorVersion,
    int Tonic,
    Mode Mode,
    int Bpm,
    Section Intro,
    Section A,
    Section B,
    Section C,
    Section Break,
    Section Outro,
    string Genre = "Adventure")
{
    /// <summary>The sections in the order a song is laid out: intro, loop sections, break and outro.</summary>
    public static IReadOnlyList<SectionKind> Order { get; } =
        [SectionKind.Intro, SectionKind.A, SectionKind.B, SectionKind.C, SectionKind.Break, SectionKind.Outro];

    /// <summary>The sections the loop plays, in turn, once the intro is over: A, B, A, C.</summary>
    public static IReadOnlyList<SectionKind> Loop { get; } =
        [SectionKind.A, SectionKind.B, SectionKind.A, SectionKind.C];

    /// <summary>The length of one pass of the loop, in ticks.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int LoopLengthTicks => Loop.Sum(kind => this[kind].LengthTicks);

    /// <summary>Where a step of the loop starts, in ticks from the start of the loop.</summary>
    /// <param name="step">The step, from 0 (the first A) to 3 (C).</param>
    /// <returns>The offset in ticks.</returns>
    public int LoopOffset(int step) => Loop.Take(Math.Clamp(step, 0, Loop.Count - 1)).Sum(kind => this[kind].LengthTicks);

    /// <summary>One section of the song.</summary>
    /// <param name="kind">Which section.</param>
    public Section this[SectionKind kind] => kind switch
    {
        SectionKind.Intro => Intro,
        SectionKind.A => A,
        SectionKind.B => B,
        SectionKind.C => C,
        SectionKind.Break => Break,
        _ => Outro,
    };

    /// <summary>A copy with another section in place of one.</summary>
    /// <param name="kind">Which section to replace.</param>
    /// <param name="section">The new section.</param>
    /// <returns>The changed song.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="section"/> is null.</exception>
    public Song With(SectionKind kind, Section section)
    {
        ArgumentNullException.ThrowIfNull(section);
        return kind switch
        {
            SectionKind.Intro => this with { Intro = section },
            SectionKind.A => this with { A = section },
            SectionKind.B => this with { B = section },
            SectionKind.C => this with { C = section },
            SectionKind.Break => this with { Break = section },
            _ => this with { Outro = section },
        };
    }
}
