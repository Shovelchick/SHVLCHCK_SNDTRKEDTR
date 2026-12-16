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
}
