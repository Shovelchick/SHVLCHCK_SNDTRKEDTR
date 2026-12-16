// SHVLCHCK Soundtrack Engine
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
}

/// <summary>
/// A generated song. The intro plays once, A and B then alternate, and the outro ends it on request.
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
    Section Outro,
    string Genre = "Adventure")
{
    /// <summary>One section of the song.</summary>
    /// <param name="kind">Which section.</param>
    public Section this[SectionKind kind] => kind switch
    {
        SectionKind.Intro => Intro,
        SectionKind.A => A,
        SectionKind.B => B,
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
            _ => this with { Outro = section },
        };
    }
}
