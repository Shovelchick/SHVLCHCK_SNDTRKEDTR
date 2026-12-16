// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// Writes a 4/4 theme from a genre and a seed: a two bar intro, two eight bar sections and a two bar outro.
/// The genre holds hand authored patterns and progressions; the seed chooses and varies them.
/// </summary>
public static class Composer
{
    /// <summary>Raise this whenever a change would give an old seed different notes.</summary>
    public const int Version = 2;

    private const int Step = Music.TicksPerStep;
    private const int Kick = 36, Snare = 38, Hat = 42, OpenHat = 46, Tom = 45;

    /// <summary>Writes a theme from a seed, in a genre that ships with the engine.</summary>
    /// <param name="seed">The same seed always gives the same song for one <see cref="Version"/>.</param>
    /// <param name="genre">The name of a genre in the <see cref="Catalog"/>.</param>
    /// <returns>The song.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="genre"/> is null.</exception>
    /// <exception cref="InvalidDataException">No genre has that name.</exception>
    public static Song Compose(ulong seed, string genre = "Adventure")
    {
        ArgumentNullException.ThrowIfNull(genre);
        return Compose(seed, Catalog.FindGenre(genre));
    }

    /// <summary>Writes a theme from a seed and a genre.</summary>
    /// <param name="seed">The same seed always gives the same song for one <see cref="Version"/>.</param>
    /// <param name="genre">What to compose from.</param>
    /// <returns>The song.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="genre"/> is null.</exception>
    public static Song Compose(ulong seed, Genre genre)
    {
        ArgumentNullException.ThrowIfNull(genre);
        var setup = new Rng(seed, "setup");
        var tonic = setup.Next(12);
        var mode = genre.Modes[setup.Next(genre.Modes.Length)];
        var bpm = genre.TempoMin + 4 * setup.Next(genre.TempoSteps);
        var progressions = genre.Progressions[mode];
        var chosen = setup.Next(progressions.Length);
        var (call, answer) = (progressions[chosen][0], progressions[chosen][1]);
        // B takes a different progression, so it sounds like a new part.
        var other = progressions[(chosen + 1 + setup.Next(progressions.Length - 1)) % progressions.Length];
        var (bridge, turn) = (other[0], other[1]);

        int[] a = [.. call, .. answer];
        int[] b = [.. bridge, .. turn];
        int[] intro = [0, a[^1]];

        return new Song(seed, Version, tonic, mode, bpm,
            Write(seed, genre, "intro", intro, tonic, mode),
            Write(seed, genre, "loop", a, tonic, mode),
            Write(seed, genre, "b", b, tonic, mode),
            Ending(seed, genre, tonic, mode), genre.Name);
    }

    /// <summary>
    /// Writes the unlocked parts again from another seed. Key, tempo and chords stay, so what is kept
    /// still fits.
    /// </summary>
    /// <param name="song">The song to vary. It is not altered.</param>
    /// <param name="seed">Chooses the new notes.</param>
    /// <param name="locks">Parts and bars to keep as they are.</param>
    /// <returns>The varied song.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    public static Song Regenerate(Song song, ulong seed, Locks locks = default)
    {
        ArgumentNullException.ThrowIfNull(song);
        var genre = Catalog.FindGenre(song.Genre);
        Section Again(SectionKind kind)
        {
            var old = song[kind];
            var fresh = kind == SectionKind.Outro
                ? Ending(seed, genre, song.Tonic, song.Mode)
                : Write(seed, genre, old.Name, [.. old.Chords], song.Tonic, song.Mode);
            return old with
            {
                Tracks = [.. old.Tracks.Select(track => locks.Part(track.Role) ? track : new Track(track.Role,
                [
                    .. track.Notes.Where(n => locks.Bar(kind, n.Start / Music.TicksPerBar)),
                    .. fresh[track.Role].Notes.Where(n =>
                        n.Start < old.LengthTicks && !locks.Bar(kind, n.Start / Music.TicksPerBar)),
                ]))],
            };
        }

        return song with
        {
            Seed = seed,
            Intro = Again(SectionKind.Intro),
            A = Again(SectionKind.A),
            B = Again(SectionKind.B),
            Outro = Again(SectionKind.Outro),
        };
    }

    // One more bar leading home, then the home chord held.
    private static Section Ending(ulong seed, Genre genre, int tonic, Mode mode)
    {
        var lead = Write(seed, genre, "outro", [mode == Mode.Major ? 4 : 6], tonic, mode);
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
    private static Section Write(ulong seed, Genre genre, string name, int[] chords, int tonic, Mode mode)
    {
        Rng Stream(Role role) => new(seed, $"{name}/{role}");
        return new Section(name, chords.Length, chords,
        [
            new Track(Role.Drums, Drums(Stream(Role.Drums), genre, chords.Length)),
            new Track(Role.Bass, Bass(Stream(Role.Bass), genre, chords, tonic, mode)),
            new Track(Role.Harmony, Harmony(Stream(Role.Harmony), genre, chords, tonic, mode)),
            new Track(Role.Melody, Melody(Stream(Role.Melody), genre, chords, tonic, mode)),
            new Track(Role.Percussion, Percussion(Stream(Role.Percussion), genre, chords.Length)),
        ]);
    }

    private static Note Hit(int bar, int step, int pitch, int velocity) =>
        new(bar * Music.TicksPerBar + step * Step, Step / 2, pitch, velocity);

    private static List<Note> Drums(Rng rng, Genre genre, int bars)
    {
        var kicks = rng.Pick<int[]>(genre.Kicks);
        var hatEvery = genre.HatEvery[rng.Chance(genre.HatChance) ? 0 : 1];
        var notes = new List<Note>();
        for (var bar = 0; bar < bars; bar++)
        {
            foreach (var s in kicks) notes.Add(Hit(bar, s, Kick, 110));
            foreach (var s in genre.Snares) notes.Add(Hit(bar, s, Snare, 100));
            for (var s = 0; hatEvery > 0 && s < 16; s += hatEvery) notes.Add(Hit(bar, s, Hat, s % 4 == 0 ? 70 : 50));
            if (genre.Fill && bar % 4 == 3)
                for (var s = 13; s < 16; s++) notes.Add(Hit(bar, s, Snare, 60 + (s - 13) * 15));
        }
        return Sorted(notes);
    }

    private static List<Note> Percussion(Rng rng, Genre genre, int bars)
    {
        var toms = rng.Pick<int[]>(genre.Toms);
        var notes = new List<Note>();
        for (var bar = 0; bar < bars; bar++)
        {
            for (var s = 1; genre.Shaker && s < 16; s += 2) notes.Add(Hit(bar, s, Hat, 55));
            foreach (var s in toms) notes.Add(Hit(bar, s, Tom, 90));
            if (genre.Shaker) notes.Add(Hit(bar, 14, OpenHat, 60));
        }
        return Sorted(notes);
    }

    private static List<Note> Bass(Rng rng, Genre genre, int[] chords, int tonic, Mode mode)
    {
        var pattern = rng.Pick<int[][]>(genre.Bass);
        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
            foreach (var hit in pattern)
                notes.Add(new Note(bar * Music.TicksPerBar + hit[0] * Step, hit[1] * Step - Step / 4,
                    Music.Pitch(36 + tonic, mode, chords[bar] + hit[2]), 100));
        return notes;
    }

    // Either single notes running up and down the chord, or whole chords in a rhythm.
    private static List<Note> Harmony(Rng rng, Genre genre, int[] chords, int tonic, Mode mode)
    {
        var notes = new List<Note>();
        if (genre.Arpeggios.Length > 0)
        {
            var shape = rng.Pick<int[]>(genre.Arpeggios);
            var every = rng.Chance(60) ? 1 : 2;
            for (var bar = 0; bar < chords.Length; bar++)
                for (var i = 0; i * every < 16; i++)
                    notes.Add(new Note(bar * Music.TicksPerBar + i * every * Step, every * Step - Step / 4,
                        Music.Pitch(60 + tonic, mode, chords[bar] + shape[i % shape.Length]), i % 4 == 0 ? 80 : 64));
            return notes;
        }

        var pattern = rng.Pick<int[][]>(genre.Chords);
        for (var bar = 0; bar < chords.Length; bar++)
            foreach (var hit in pattern)
                foreach (var above in hit.Skip(2))
                    notes.Add(new Note(bar * Music.TicksPerBar + hit[0] * Step, hit[1] * Step - Step / 4,
                        Music.Pitch(60 + tonic, mode, chords[bar] + above), hit[0] == 0 ? 76 : 62));
        return notes;
    }

    private static List<Note> Melody(Rng rng, Genre genre, int[] chords, int tonic, Mode mode)
    {
        // A two bar motif that returns, so the tune is recognisable.
        int[][][] motif = [rng.Pick<int[][]>(genre.Rhythms), rng.Pick<int[][]>(genre.Rhythms)];
        var answerRhythm = rng.Pick<int[][]>(genre.Rhythms);
        var notes = new List<Note>();
        var firstPhrase = new List<int>();
        var degree = 4;
        var replay = 0;

        for (var bar = 0; bar < chords.Length; bar++)
        {
            var rhythm = bar % 4 == 3 ? answerRhythm : motif[bar % 2];
            var repeating = bar is 4 or 5;
            foreach (var (at, length) in rhythm.Select(hit => (hit[0], hit[1])))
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
