// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.Midi;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// Sections turned into time-ordered MIDI events, built ahead of time so sequencing does not allocate.
/// Give each renderer its own instance.
/// </summary>
public sealed class CompiledSong
{
    internal readonly record struct Event(int Tick, Role Role, bool On, int Pitch, NoteEvent Midi);

    internal sealed record Part(Section Section, Event[] Events);

    private readonly Part?[] _parts = new Part?[Enum.GetValues<SectionKind>().Length];

    /// <summary>Compiles all four sections of a song.</summary>
    /// <param name="song">The song.</param>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    public CompiledSong(Song song)
    {
        ArgumentNullException.ThrowIfNull(song);
        Bpm = song.Bpm;
        Genre = Catalog.Genres.FirstOrDefault(g => g.Name == song.Genre) ?? Catalog.Genres[0];
        foreach (var kind in Enum.GetValues<SectionKind>()) _parts[(int)kind] = Compile(song[kind]);
    }

    private CompiledSong(Section section, int bpm, Genre genre)
    {
        Bpm = bpm;
        Genre = genre;
        OneShot = true;
        _parts[(int)SectionKind.Intro] = Compile(section);
    }

    /// <summary>A single section that plays once and stops, such as a stinger.</summary>
    /// <param name="section">The section.</param>
    /// <param name="bpm">The tempo.</param>
    /// <param name="genre">Chooses the sampled instruments, or null for the first genre.</param>
    /// <returns>The compiled section.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="section"/> is null.</exception>
    public static CompiledSong Once(Section section, int bpm, Genre? genre = null)
    {
        ArgumentNullException.ThrowIfNull(section);
        return new(section, bpm, genre ?? Catalog.Genres[0]);
    }

    /// <summary>The tempo the song was written at.</summary>
    public int Bpm { get; }

    /// <summary>True for a single section that plays once, made by <see cref="Once"/>.</summary>
    public bool OneShot { get; }

    /// <summary>Chooses the sampled instruments.</summary>
    public Genre Genre { get; }

    internal Part this[SectionKind kind] => _parts[(int)kind]
        ?? throw new InvalidOperationException($"This song has no {kind} section.");

    /// <summary>What follows a section when nothing else is asked for. Null means the music ends.</summary>
    internal SectionKind? After(SectionKind kind) => After(kind, StepOf(kind), out _);

    /// <summary>
    /// What follows a section, given the step of the loop (A, B, A, C) it is on. The intro and the break lead to A,
    /// and the outro ends the music.
    /// </summary>
    internal SectionKind? After(SectionKind kind, int step, out int next)
    {
        next = 0;
        if (OneShot) return null;
        switch (kind)
        {
            case SectionKind.Intro or SectionKind.Break:
                return SectionKind.A;
            case SectionKind.A or SectionKind.B or SectionKind.C:
                next = (step + 1) % Song.Loop.Count;
                return Song.Loop[next];
            default:
                return null;
        }
    }

    /// <summary>The step of the loop a section starts at when it is jumped to. The second A is reached only by playing on.</summary>
    internal static int StepOf(SectionKind kind) => kind switch
    {
        SectionKind.B => 1,
        SectionKind.C => 3,
        _ => 0,
    };

    private static Part Compile(Section section)
    {
        var events = new List<Event>();
        foreach (var track in section.Tracks)
        {
            var channel = track.Role is Role.Drums or Role.Percussion ? 10 : (int)track.Role + 1; // bands may move it
            foreach (var note in track.Notes)
            {
                var end = Math.Min(note.Start + note.Length, section.LengthTicks);
                events.Add(new Event(note.Start, track.Role, true, note.Pitch,
                    new NoteEvent(note.Start, channel, MidiCommandCode.NoteOn, note.Pitch, note.Velocity)));
                events.Add(new Event(end, track.Role, false, note.Pitch,
                    new NoteEvent(end, channel, MidiCommandCode.NoteOff, note.Pitch, 0)));
            }
        }
        // Offs sort before ons on the same tick, so a repeated pitch is released before it restarts.
        return new Part(section, [.. events.OrderBy(e => e.Tick).ThenBy(e => e.On)]);
    }
}
