namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// Writes a 4/4 adventure theme from a seed: a two bar intro, two eight bar sections and a two bar outro.
/// Patterns and progressions are authored by hand; the seed chooses and varies them.
/// </summary>
public static class AdventureComposer
{
    /// <summary>Raise this whenever a change would give an old seed different notes.</summary>
    public const int Version = 2;

    private const int Step = Music.TicksPerStep;
    private const int Kick = 36, Snare = 38, Hat = 42, OpenHat = 46, Tom = 45;

    // Four bar chord progressions as scale degrees: a call and the answer to it.
    private static readonly Dictionary<Mode, (int[] Call, int[] Answer)[]> Progressions = new()
    {
        [Mode.Major] = [([0, 4, 5, 3], [0, 4, 3, 4]), ([0, 3, 4, 0], [5, 3, 1, 4]), ([0, 5, 3, 4], [0, 2, 3, 4])],
        [Mode.Mixolydian] = [([0, 6, 3, 0], [0, 6, 3, 6]), ([0, 3, 6, 3], [0, 4, 6, 6])],
        [Mode.Dorian] = [([0, 3, 0, 6], [0, 3, 6, 6]), ([0, 2, 3, 0], [6, 3, 0, 3])],
        [Mode.Minor] = [([0, 5, 2, 6], [0, 5, 3, 4]), ([0, 6, 5, 6], [0, 3, 6, 4])],
    };

    // Rhythms for one bar of melody, as (step, length in steps).
    private static readonly (int At, int Length)[][] Rhythms =
    [
        [(0, 4), (4, 2), (6, 2), (8, 4), (12, 4)],
        [(0, 6), (6, 2), (8, 2), (10, 2), (12, 4)],
        [(0, 2), (2, 2), (4, 4), (8, 6), (14, 2)],
        [(0, 8), (8, 4), (12, 2), (14, 2)],
        [(0, 3), (3, 3), (6, 2), (8, 8)],
    ];

    public static Song Compose(ulong seed)
    {
        var setup = new Rng(seed, "setup");
        var tonic = setup.Next(12);
        var mode = (Mode)setup.Next(4);
        var bpm = 108 + 4 * setup.Next(8);
        var progressions = Progressions[mode];
        var chosen = setup.Next(progressions.Length);
        var (call, answer) = progressions[chosen];
        // B takes a different progression, so it sounds like a new part.
        var (bridge, turn) = progressions[(chosen + 1 + setup.Next(progressions.Length - 1)) % progressions.Length];

        int[] a = [.. call, .. answer];
        int[] b = [.. bridge, .. turn];
        int[] intro = [0, a[^1]];

        return new Song(seed, Version, tonic, mode, bpm,
            Write(seed, "intro", intro, tonic, mode),
            Write(seed, "loop", a, tonic, mode),
            Write(seed, "b", b, tonic, mode),
            Ending(seed, tonic, mode));
    }

    // One more bar leading home, then the home chord held.
    private static Section Ending(ulong seed, int tonic, Mode mode)
    {
        var lead = Write(seed, "outro", [mode == Mode.Major ? 4 : 6], tonic, mode);
        const int Bar = Music.TicksPerBar, Hold = Bar - Music.TicksPerBeat;
        Note Long(int root, int degree, int velocity) => new(Bar, Hold, Music.Pitch(root + tonic, mode, degree), velocity);
        return new Section("outro", 2, [lead.Chords[0], 0], [.. lead.Tracks.Select(track => new Track(track.Role,
        [
            .. track.Notes,
            .. track.Role switch
            {
                Role.Drums => [Hit(1, 0, Kick, 115), Hit(1, 0, OpenHat, 80)],
                Role.Bass => [Long(36, 0, 100)],
                Role.Harmony => [Long(60, 0, 70), Long(60, 2, 70), Long(60, 4, 70)],
                Role.Melody => [Long(72, 0, 100)],
                _ => Array.Empty<Note>(),
            },
        ]))]);
    }

    // Every role in every section has its own random stream, so changing one leaves the others alone.
    private static Section Write(ulong seed, string name, int[] chords, int tonic, Mode mode)
    {
        Rng Stream(Role role) => new(seed, $"{name}/{role}");
        return new Section(name, chords.Length, chords,
        [
            new Track(Role.Drums, Drums(Stream(Role.Drums), chords.Length)),
            new Track(Role.Bass, Bass(Stream(Role.Bass), chords, tonic, mode)),
            new Track(Role.Harmony, Harmony(Stream(Role.Harmony), chords, tonic, mode)),
            new Track(Role.Melody, Melody(Stream(Role.Melody), chords, tonic, mode)),
            new Track(Role.Percussion, Percussion(Stream(Role.Percussion), chords.Length)),
        ]);
    }

    private static Note Hit(int bar, int step, int pitch, int velocity) =>
        new(bar * Music.TicksPerBar + step * Step, Step / 2, pitch, velocity);

    private static List<Note> Drums(Rng rng, int bars)
    {
        int[] kicks = rng.Pick<int[]>([[0, 8], [0, 7, 8], [0, 8, 10], [0, 6, 8]]);
        var hatEvery = rng.Chance(70) ? 2 : 4;
        var notes = new List<Note>();
        for (var bar = 0; bar < bars; bar++)
        {
            foreach (var s in kicks) notes.Add(Hit(bar, s, Kick, 110));
            notes.Add(Hit(bar, 4, Snare, 100));
            notes.Add(Hit(bar, 12, Snare, 100));
            for (var s = 0; s < 16; s += hatEvery) notes.Add(Hit(bar, s, Hat, s % 4 == 0 ? 70 : 50));
            if (bar % 4 == 3)
                for (var s = 13; s < 16; s++) notes.Add(Hit(bar, s, Snare, 60 + (s - 13) * 15));
        }
        return Sorted(notes);
    }

    private static List<Note> Percussion(Rng rng, int bars)
    {
        int[] toms = rng.Pick<int[]>([[3, 6, 11, 14], [2, 7, 10, 15], [3, 7, 11, 15]]);
        var notes = new List<Note>();
        for (var bar = 0; bar < bars; bar++)
        {
            for (var s = 1; s < 16; s += 2) notes.Add(Hit(bar, s, Hat, 55));
            foreach (var s in toms) notes.Add(Hit(bar, s, Tom, 90));
            notes.Add(Hit(bar, 14, OpenHat, 60));
        }
        return Sorted(notes);
    }

    private static List<Note> Bass(Rng rng, int[] chords, int tonic, Mode mode)
    {
        // (step, length, scale degrees above the chord root)
        var pattern = rng.Pick<(int At, int Length, int Above)[]>(
        [
            [(0, 4, 0), (4, 4, 4), (8, 4, 0), (12, 4, 4)],
            [(0, 2, 0), (2, 2, 0), (4, 2, 7), (6, 2, 0), (8, 2, 0), (10, 2, 0), (12, 2, 4), (14, 2, 4)],
            [(0, 6, 0), (6, 2, 4), (8, 6, 0), (14, 2, 4)],
        ]);
        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
            foreach (var (at, length, above) in pattern)
                notes.Add(new Note(bar * Music.TicksPerBar + at * Step, length * Step - Step / 4,
                    Music.Pitch(36 + tonic, mode, chords[bar] + above), 100));
        return notes;
    }

    private static List<Note> Harmony(Rng rng, int[] chords, int tonic, Mode mode)
    {
        int[] shape = rng.Pick<int[]>([[0, 2, 4, 2], [0, 4, 2, 4], [0, 2, 4, 7], [4, 2, 0, 2]]);
        var every = rng.Chance(60) ? 1 : 2;
        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
            for (var i = 0; i * every < 16; i++)
                notes.Add(new Note(bar * Music.TicksPerBar + i * every * Step, every * Step - Step / 4,
                    Music.Pitch(60 + tonic, mode, chords[bar] + shape[i % shape.Length]), i % 4 == 0 ? 80 : 64));
        return notes;
    }

    private static List<Note> Melody(Rng rng, int[] chords, int tonic, Mode mode)
    {
        // A two bar motif that returns, so the tune is recognisable.
        (int At, int Length)[][] motif = [rng.Pick(Rhythms), rng.Pick(Rhythms)];
        var answerRhythm = rng.Pick(Rhythms);
        var notes = new List<Note>();
        var firstPhrase = new List<int>();
        var degree = 4;
        var replay = 0;

        for (var bar = 0; bar < chords.Length; bar++)
        {
            var rhythm = bar % 4 == 3 ? answerRhythm : motif[bar % 2];
            var repeating = bar is 4 or 5;
            foreach (var (at, length) in rhythm)
            {
                if (repeating && replay < firstPhrase.Count)
                    degree = firstPhrase[replay++];
                else
                    degree = Math.Clamp(degree + rng.Pick<int>([-2, -1, -1, 1, 1, 2]), -1, 9);

                // Strong beats land on a chord tone.
                if (at % 8 == 0) degree = NearestChordTone(degree, chords[bar]);
                if (bar < 2) firstPhrase.Add(degree);

                notes.Add(new Note(bar * Music.TicksPerBar + at * Step, length * Step - Step / 4,
                    Music.Pitch(72 + tonic, mode, degree), at == 0 ? 104 : 88));
            }
        }

        // End the section on a chord tone, so it leads cleanly into what follows.
        notes[^1] = notes[^1] with { Pitch = Music.Pitch(72 + tonic, mode, NearestChordTone(degree, chords[^1])) };
        return notes;
    }

    private static int NearestChordTone(int degree, int chord)
    {
        for (var distance = 0; distance < 4; distance++)
            foreach (var candidate in (int[])[degree - distance, degree + distance])
                if ((((candidate - chord) % 7) + 7) % 7 is 0 or 2 or 4)
                    return candidate;
        return chord;
    }

    private static List<Note> Sorted(List<Note> notes) => [.. notes.OrderBy(n => n.Start).ThenBy(n => n.Pitch)];
}
