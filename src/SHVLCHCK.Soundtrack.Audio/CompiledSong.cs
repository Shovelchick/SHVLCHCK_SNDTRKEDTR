using NAudio.Midi;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// A song turned into time-ordered MIDI events, built ahead of time so the audio thread does not
/// allocate. Give each renderer its own instance.
/// </summary>
public sealed class CompiledSong
{
    internal readonly record struct Event(int Tick, Role Role, bool On, int Pitch, NoteEvent Midi);

    public CompiledSong(Song song)
    {
        Song = song;
        Intro = Compile(song.Intro);
        Loop = Compile(song.Loop);
    }

    public Song Song { get; }

    internal Event[] Intro { get; }

    internal Event[] Loop { get; }

    private static Event[] Compile(Section section)
    {
        var events = new List<Event>();
        foreach (var track in section.Tracks)
        {
            var channel = track.Role is Role.Drums or Role.Percussion ? 10 : (int)track.Role + 1;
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
        return [.. events.OrderBy(e => e.Tick).ThenBy(e => e.On)];
    }
}
