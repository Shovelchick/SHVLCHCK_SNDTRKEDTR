using NAudio.Midi;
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

    public CompiledSong(Song song)
    {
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
    public static CompiledSong Once(Section section, int bpm, Genre? genre = null) =>
        new(section, bpm, genre ?? Catalog.Genres[0]);

    public int Bpm { get; }

    public bool OneShot { get; }

    /// <summary>Chooses the sampled instruments.</summary>
    public Genre Genre { get; }

    internal Part this[SectionKind kind] => _parts[(int)kind]
        ?? throw new InvalidOperationException($"This song has no {kind} section.");

    /// <summary>What follows a section when nothing else is asked for. Null means the music ends.</summary>
    internal SectionKind? After(SectionKind kind) => kind switch
    {
        _ when OneShot => null,
        SectionKind.Intro or SectionKind.B => SectionKind.A,
        SectionKind.A => SectionKind.B,
        _ => null,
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
