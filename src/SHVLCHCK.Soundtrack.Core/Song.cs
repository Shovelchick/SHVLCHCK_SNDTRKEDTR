namespace SHVLCHCK.Soundtrack.Core;

/// <summary>The part a track plays. Roles are the engine's layers and, later, its stems.</summary>
public enum Role { Drums, Bass, Harmony, Melody, Percussion }

/// <summary>A note. Times are in ticks from the start of its section.</summary>
public readonly record struct Note(int Start, int Length, int Pitch, int Velocity);

/// <summary>The notes of one role within one section.</summary>
public sealed record Track(Role Role, IReadOnlyList<Note> Notes);

/// <summary>A stretch of music in 4/4. <c>Chords</c> holds one scale degree (0 to 6) per bar.</summary>
public sealed record Section(string Name, int Bars, IReadOnlyList<int> Chords, IReadOnlyList<Track> Tracks)
{
    public int LengthTicks => Bars * Music.TicksPerBar;

    public Track this[Role role] => Tracks.First(t => t.Role == role);

    /// <summary>A copy with other notes for one role.</summary>
    public Section With(Role role, IEnumerable<Note> notes) => this with
    {
        Tracks = [.. Tracks.Select(t => t.Role == role
            ? new Track(role, [.. notes.OrderBy(n => n.Start).ThenBy(n => n.Pitch)])
            : t)],
    };
}

/// <summary>The parts of a song.</summary>
public enum SectionKind { Intro, A, B, Outro }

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
    public Section this[SectionKind kind] => kind switch
    {
        SectionKind.Intro => Intro,
        SectionKind.A => A,
        SectionKind.B => B,
        _ => Outro,
    };

    /// <summary>A copy with another section in place of one.</summary>
    public Song With(SectionKind kind, Section section) => kind switch
    {
        SectionKind.Intro => this with { Intro = section },
        SectionKind.A => this with { A = section },
        SectionKind.B => this with { B = section },
        _ => this with { Outro = section },
    };
}
