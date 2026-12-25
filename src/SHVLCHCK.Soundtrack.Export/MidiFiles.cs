// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.Midi;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>
/// Writes a song as a standard MIDI file, and reads MIDI files as songs. The six sections are marked
/// with marker events and the roles are named tracks, so a file written here reads back as it was.
/// </summary>
public static class MidiFiles
{
    private const int Bar = Music.TicksPerBar, MostBars = 256, DrumChannel = 10;

    /// <summary>Writes a song as a MIDI file.</summary>
    /// <param name="path">Where to write.</param>
    /// <param name="song">The song.</param>
    /// <param name="bpm">The tempo, or null for the song's own.</param>
    /// <param name="instruments">Saved SoundFont programs, or null for the genre defaults.</param>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    public static void Write(string path, Song song, double? bpm = null, InstrumentSettings? instruments = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(song);
        var events = new MidiEventCollection(1, Music.TicksPerBeat);
        events.AddTrack();
        events[0].Add(new TempoEvent((int)Math.Round(60_000_000 / (bpm ?? song.Bpm)), 0));
        events[0].Add(new TimeSignatureEvent(0, 4, 2, 24, 8));

        var genre = Catalog.Genres.FirstOrDefault(g => g.Name == song.Genre) ?? Catalog.Genres[0];
        var tracks = Enum.GetValues<Role>().Select(role =>
        {
            var track = events.AddTrack();
            var drums = role is Role.Drums or Role.Percussion;
            var channel = drums ? DrumChannel : (int)role + 1;
            track.Add(new TextEvent(role.ToString(), MetaEventType.SequenceTrackName, 0));
            if (!drums)
                track.Add(new PatchChangeEvent(0, channel, role switch
                {
                    Role.Bass => instruments?.BassProgram ?? genre.BassProgram,
                    Role.Harmony => instruments?.HarmonyProgram ?? genre.HarmonyProgram,
                    Role.Pad => instruments?.PadProgram ?? genre.PadProgram,
                    Role.CounterMelody => instruments?.CounterProgram ?? genre.CounterProgram,
                    _ => instruments?.MelodyProgram ?? genre.MelodyProgram,
                }));
            return (Role: role, Channel: channel, Events: track);
        }).ToList();

        long offset = 0;
        foreach (var kind in Song.Order)
        {
            var section = song[kind];
            events[0].Add(new TextEvent(kind.ToString(), MetaEventType.Marker, offset));
            foreach (var (role, channel, track) in tracks)
                foreach (var note in section[role].Notes)
                {
                    var on = new NoteOnEvent(offset + note.Start, channel, note.Pitch, note.Velocity, note.Length);
                    track.Add(on);
                    track.Add(on.OffEvent!); // set by the constructor when a length is given
                }
            offset += section.LengthTicks;
        }
        events[0].Add(new TextEvent("End", MetaEventType.Marker, offset));

        events.PrepareForExport();
        MidiFile.Export(path, events);
    }

    private sealed record Source(Role Role, Note Note);

    /// <summary>
    /// Reads a MIDI file as a song in 4/4. Without this engine's markers the whole file becomes the loop,
    /// its first bar the intro and its last bar the outro. Key and chords are estimated from the notes.
    /// </summary>
    /// <param name="path">The file to read.</param>
    /// <returns>The song.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The file cannot be used.</exception>
    public static Song Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        MidiFile file;
        try
        {
            file = new MidiFile(path, strictChecking: false);
        }
        catch (Exception e) when (e is EndOfStreamException || e is not (IOException or UnauthorizedAccessException or OutOfMemoryException))
        {
            // The parser reports damaged files with many different exception types.
            throw new InvalidDataException("The file is not a readable MIDI file.", e);
        }

        var resolution = file.DeltaTicksPerQuarterNote;
        if (resolution <= 0) throw new InvalidDataException("MIDI files timed in frames are not supported.");
        int Ticks(long time) => (int)Math.Min(int.MaxValue / 2, time * Music.TicksPerBeat / resolution);

        var all = Enumerable.Range(0, file.Events.Tracks).SelectMany(t => file.Events[t].Select(e => (Track: t, Event: e)))
            .ToList();
        var markers = all.Select(e => e.Event).OfType<TextEvent>()
            .Where(t => t.MetaEventType == MetaEventType.Marker)
            .GroupBy(t => t.Text).ToDictionary(g => g.Key, g => Ticks(g.First().AbsoluteTime));
        var names = all.Where(e => e.Event is TextEvent { MetaEventType: MetaEventType.SequenceTrackName })
            .GroupBy(e => e.Track).ToDictionary(g => g.Key, g => ((TextEvent)g.First().Event).Text);
        var bpm = all.Select(e => e.Event).OfType<TempoEvent>().OrderBy(t => t.AbsoluteTime)
            .Select(t => t.Tempo).FirstOrDefault(120);

        var groups = all
            .Where(e => e.Event is NoteOnEvent { Velocity: > 0, OffEvent: not null })
            .Select(e => (e.Track, On: (NoteOnEvent)e.Event))
            .GroupBy(e => (e.Track, e.On.Channel))
            .Select(g => (g.Key.Track, g.Key.Channel, Notes: g.Select(e => new Note(
                Ticks(e.On.AbsoluteTime),
                Math.Max(1, Ticks(e.On.OffEvent!.AbsoluteTime) - Ticks(e.On.AbsoluteTime)),
                e.On.NoteNumber, Math.Clamp(e.On.Velocity, 1, 127))).ToList()))
            .ToList();
        if (groups.Count == 0) throw new InvalidDataException("The file holds no notes.");

        var sources = Assign(groups, names);
        var end = sources.Max(s => s.Note.Start + s.Note.Length);
        var (tonic, mode) = Key(sources);

        Section Cut(string name, int from, int to)
        {
            var bars = Math.Max(1, (to - from + Bar - 1) / Bar);
            if (bars > MostBars) throw new InvalidDataException($"A section is longer than {MostBars} bars.");
            var inside = sources
                .Where(s => s.Note.Start >= from && s.Note.Start < from + bars * Bar)
                .Select(s => s with { Note = s.Note with { Start = s.Note.Start - from } })
                .ToList();
            return new Section(name, bars, Chords(inside, bars, tonic, mode), [.. Enum.GetValues<Role>().Select(role =>
                new Track(role, Tidy(inside.Where(s => s.Role == role).Select(s => s.Note), bars * Bar)))]);
        }

        // Intro, A, B and Outro are needed; C and Break are used when the file has them, which every file written
        // here does.
        (string Marker, string Name)[] layout =
            [("Intro", "intro"), ("A", "loop"), ("B", "b"), ("C", "c"), ("Break", "break"), ("Outro", "outro")];
        var found = layout.Where(l => markers.ContainsKey(l.Marker)).Select(l => (l.Marker, l.Name, At: markers[l.Marker])).ToList();
        var marked = new[] { "Intro", "A", "B", "Outro" }.All(markers.ContainsKey)
            && found.Zip(found.Skip(1), (x, y) => x.At < y.At).All(ordered => ordered);

        var sections = new Dictionary<string, Section>();
        if (marked)
        {
            var close = markers.TryGetValue("End", out var endAt) && endAt > markers["Outro"] ? endAt : Math.Max(end, markers["Outro"] + Bar);
            for (var i = 0; i < found.Count; i++)
                sections[found[i].Marker] = Cut(found[i].Name, found[i].At, i + 1 < found.Count ? found[i + 1].At : close);
        }
        else
        {
            var bars = Math.Max(1, (end + Bar - 1) / Bar);
            sections["A"] = Cut("loop", 0, bars * Bar);
            sections["Intro"] = Cut("intro", 0, Bar);
            sections["B"] = sections["A"] with { Name = "b" };
            sections["Outro"] = Cut("outro", (bars - 1) * Bar, bars * Bar);
        }
        sections.TryAdd("C", sections["B"] with { Name = "c" });
        if (!sections.ContainsKey("Break")) sections["Break"] = Rest(sections["A"]);

        return new Song(0, 0, tonic, mode, (int)Math.Clamp(Math.Round(bpm), 40, 240),
            sections["Intro"], sections["A"], sections["B"], sections["C"], sections["Break"], sections["Outro"]);
    }

    // A break for a file that has none: up to four bars of A with only its quiet parts.
    private static Section Rest(Section a)
    {
        var bars = Math.Min(4, a.Bars);
        var limit = bars * Bar;
        return new Section("break", bars, [.. a.Chords.Take(bars)], [.. a.Tracks.Select(track => new Track(track.Role,
            track.Role is Role.Drums or Role.Melody or Role.CounterMelody
                ? []
                : [.. track.Notes.Where(n => n.Start < limit).Select(n => n with { Length = Math.Min(n.Length, limit - n.Start) })]))]);
    }

    private static List<Source> Assign(
        List<(int Track, int Channel, List<Note> Notes)> groups, Dictionary<int, string> names)
    {
        var sources = new List<Source>();
        var unnamed = new List<List<Note>>();
        foreach (var (track, channel, notes) in groups)
        {
            var named = Enum.TryParse<Role>(names.GetValueOrDefault(track), ignoreCase: true, out var role)
                && Enum.IsDefined(role);
            if (channel == DrumChannel)
            {
                var part = named && role == Role.Percussion ? Role.Percussion : Role.Drums;
                sources.AddRange(notes.Select(n => new Source(part, n with { Pitch = Drum(n.Pitch) })));
            }
            else if (named && role is Role.Bass or Role.Harmony or Role.Melody or Role.Pad or Role.CounterMelody)
                sources.AddRange(notes.Select(n => new Source(role, n)));
            else unnamed.Add(notes);
        }

        // The lowest of what is left is the bass, the highest the tune and the rest harmony.
        unnamed.Sort((x, y) => x.Average(n => n.Pitch).CompareTo(y.Average(n => n.Pitch)));
        for (var i = 0; i < unnamed.Count; i++)
        {
            var role = i == unnamed.Count - 1 ? Role.Melody : i == 0 ? Role.Bass : Role.Harmony;
            sources.AddRange(unnamed[i].Select(n => new Source(role, n)));
        }
        return sources;
    }

    // General MIDI drum notes, folded onto the five the engine plays.
    private static int Drum(int pitch) => pitch switch
    {
        35 or 36 => 36,
        37 or 38 or 39 or 40 => 38,
        41 or 43 or 45 or 47 or 48 or 50 => 45,
        46 or 49 or 51 or 52 or 55 or 57 or 59 => 46,
        _ => 42,
    };

    // The key whose scale covers the most sounding time, leaning towards a much used home note.
    private static (int Tonic, Mode Mode) Key(List<Source> sources)
    {
        var weight = new double[12];
        foreach (var source in sources.Where(s => s.Role is not (Role.Drums or Role.Percussion)))
            weight[source.Note.Pitch % 12] += source.Note.Length * (source.Role == Role.Bass ? 2 : 1);

        return (from tonic in Enumerable.Range(0, 12)
                from mode in Enum.GetValues<Mode>()
                let inside = Enumerable.Range(0, 12).Where(p => Music.InScale(p, tonic, mode)).Sum(p => weight[p])
                orderby inside + 0.5 * weight[tonic] + 0.2 * weight[(tonic + 7) % 12] descending
                select (tonic, mode)).First();
    }

    // Each bar's chord is taken from its first, lowest pitched note.
    private static int[] Chords(List<Source> notes, int bars, int tonic, Mode mode) =>
    [.. Enumerable.Range(0, bars).Select(bar =>
    {
        var first = notes
            .Where(s => s.Role is Role.Bass or Role.Harmony && s.Note.Start / Bar == bar)
            .OrderBy(s => s.Note.Start).ThenBy(s => s.Note.Pitch)
            .Select(s => (int?)s.Note.Pitch).FirstOrDefault();
        if (first is not { } pitch) return 0;
        return Enumerable.Range(0, 7).MinBy(d => Math.Abs(((pitch - Music.Pitch(tonic, mode, d)) % 12 + 18) % 12 - 6));
    })];

    // Keeps notes inside the section and stops a repeated pitch overlapping itself.
    private static List<Note> Tidy(IEnumerable<Note> notes, int length)
    {
        var result = new List<Note>();
        var last = new Dictionary<int, int>();
        foreach (var note in notes.OrderBy(n => n.Start).ThenBy(n => n.Pitch))
        {
            var clipped = note with { Length = Math.Min(note.Length, length - note.Start) };
            if (last.TryGetValue(note.Pitch, out var at))
            {
                var earlier = result[at];
                if (earlier.Start == note.Start) continue;
                if (earlier.Start + earlier.Length > note.Start)
                    result[at] = earlier with { Length = note.Start - earlier.Start };
            }
            last[note.Pitch] = result.Count;
            result.Add(clipped);
        }
        return result;
    }
}
