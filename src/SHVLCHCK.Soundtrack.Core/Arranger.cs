// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>How a theme should feel. Each runs from -1 to 1 and 0 leaves the song as written.</summary>
public readonly record struct Mood(float Energy = 0, float Tension = 0, float Brightness = 0);

/// <summary>
/// Variants of a theme that can be combined. Simple and Complex cancel each other, as do Slower and Faster,
/// and Sadder and Happier.
/// </summary>
[Flags]
public enum Remix
{
    /// <summary>No change.</summary>
    None = 0,

    /// <summary>Fewer notes: only those on the strong beats, held longer.</summary>
    Simple = 1,

    /// <summary>More notes: busier drums and split long notes.</summary>
    Complex = 2,

    /// <summary>A slower tempo.</summary>
    Slower = 4,

    /// <summary>Slower, minor, with a lower melody and a duller tone.</summary>
    Sadder = 8,

    /// <summary>A faster tempo.</summary>
    Faster = 16,

    /// <summary>Faster, major, with a higher melody.</summary>
    Happier = 32,

    /// <summary>The drums play at half speed while the tempo stays the same.</summary>
    HalfTime = 64,

    /// <summary>Off-beat eighth notes are delayed for a shuffled feel.</summary>
    Swing = 128,

    /// <summary>High frequencies are cut.</summary>
    Muffled = 256,
}

/// <summary>A song as it should be played.</summary>
/// <param name="Song">The notes, with the changes made.</param>
/// <param name="TempoScale">Multiply the chosen tempo by this.</param>
/// <param name="Cutoff">Highest frequency to let through, in hertz.</param>
public sealed record Arrangement(Song Song, double TempoScale, float Cutoff);

/// <summary>
/// Turns mood and remix settings into changes to the notes. The song passed in is never altered.
/// <list type="bullet">
/// <item>Energy: tempo by up to 15%, loudness of notes, thinner or busier drums.</item>
/// <item>Tension: tempo by up to 5%, held or driving bass and chords, added sevenths.</item>
/// <item>Brightness: minor or major at the ends, a lower melody and a duller tone when dark.</item>
/// </list>
/// </summary>
public static class Arranger
{
    /// <summary>The version of the mood and remix algorithm.</summary>
    public const int Version = 1;
    private const float Open = 16_000, Muffle = 1200;
    private const int Step = Music.TicksPerStep, Beat = Music.TicksPerBeat, Bar = Music.TicksPerBar;
    private const int Hat = 42, OpenHat = 46;

    /// <summary>Applies a mood and remix to a song and returns how it should be played.</summary>
    /// <param name="song">The song to change. It is not altered.</param>
    /// <param name="mood">How the song should feel.</param>
    /// <param name="remix">Variants to apply.</param>
    /// <returns>The changed song with its tempo scale and filter cutoff.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    public static Arrangement Arrange(Song song, Mood mood = default, Remix remix = Remix.None)
    {
        ArgumentNullException.ThrowIfNull(song);
        float energy = Math.Clamp(mood.Energy, -1, 1), tension = Math.Clamp(mood.Tension, -1, 1),
            brightness = Math.Clamp(mood.Brightness, -1, 1);
        if (remix.HasFlag(Remix.Simple) && remix.HasFlag(Remix.Complex)) remix &= ~(Remix.Simple | Remix.Complex);
        if (remix.HasFlag(Remix.Slower) && remix.HasFlag(Remix.Faster)) remix &= ~(Remix.Slower | Remix.Faster);
        if (remix.HasFlag(Remix.Sadder) && remix.HasFlag(Remix.Happier)) remix &= ~(Remix.Sadder | Remix.Happier);

        var tempo = (1 + 0.15 * energy) * (1 + 0.05 * tension);
        if (remix.HasFlag(Remix.Slower)) tempo *= 0.75;
        if (remix.HasFlag(Remix.Sadder)) tempo *= 0.85;
        if (remix.HasFlag(Remix.Faster)) tempo *= 1.25;
        if (remix.HasFlag(Remix.Happier)) tempo *= 1.1;

        var cutoff = brightness < 0 ? Open * MathF.Pow(2, 3 * brightness) : Open;
        if (remix.HasFlag(Remix.Sadder)) cutoff = Math.Min(cutoff, 3500);
        if (remix.HasFlag(Remix.Muffled)) cutoff = Math.Min(cutoff, Muffle);

        var happier = remix.HasFlag(Remix.Happier);
        var lowMelody = remix.HasFlag(Remix.Sadder) || (brightness <= -0.5f && !happier);
        var mode = lowMelody ? Mode.Minor
            : happier || brightness >= 0.5f ? Mode.Major : song.Mode;

        const Remix Notewise = Remix.Simple | Remix.Complex | Remix.HalfTime | Remix.Swing | Remix.Happier;
        if (energy == 0 && tension == 0 && mode == song.Mode && !lowMelody && (remix & Notewise) == 0)
            return new Arrangement(song, tempo, cutoff);

        Section Change(Section section)
        {
            var tracks = section.Tracks.Select(track =>
            {
                var role = track.Role;
                var drums = role is Role.Drums or Role.Percussion;
                IEnumerable<Note> notes = track.Notes;

                if (remix.HasFlag(Remix.Simple)) notes = Thin(role, notes);
                if (remix.HasFlag(Remix.Complex)) notes = Busy(role, notes, song.Tonic, song.Mode);
                if (drums && energy < -0.33f) notes = Thin(role, notes);
                if (role == Role.Drums && energy > 0.33f) notes = Busy(role, notes, song.Tonic, song.Mode);
                if (role == Role.Percussion && energy < -0.66f) notes = [];

                if (role == Role.Bass && tension > 0.33f) notes = Pulse(notes);
                if (role is Role.Bass or Role.Harmony && tension < -0.33f) notes = Thin(role, notes);
                if (role is Role.Harmony or Role.Pad && tension > 0.33f) notes = Sevenths(notes, song.Tonic, song.Mode);

                if (remix.HasFlag(Remix.HalfTime) && drums) notes = HalfTime(notes);
                if (remix.HasFlag(Remix.Swing) && role != Role.Pad) notes = Swing(notes);

                return new Track(role, [.. notes.Select(note => note with
                {
                    Velocity = Math.Clamp((int)Math.Round(note.Velocity * (1 + 0.2 * energy)), 1, 127),
                    Pitch = drums ? note.Pitch
                        : Music.Remap(note.Pitch, song.Tonic, song.Mode, mode)
                            - (lowMelody && role == Role.Melody ? 12 : 0)
                            + (happier && role == Role.Melody ? 12 : 0),
                }).OrderBy(n => n.Start).ThenBy(n => n.Pitch)]);
            });
            return section with { Tracks = [.. tracks] };
        }

        return new Arrangement(song with
        {
            Mode = mode,
            Intro = Change(song.Intro),
            A = Change(song.A),
            B = Change(song.B),
            C = Change(song.C),
            Break = Change(song.Break),
            Outro = Change(song.Outro),
        }, tempo, cutoff);
    }

    // Plays the first two beats of each bar over the whole bar, so the backbeat moves from beat 2 to beat 3.
    private static IEnumerable<Note> HalfTime(IEnumerable<Note> notes) => notes
        .Where(n => n.Start % Bar < 2 * Beat)
        .Select(n => n with { Start = n.Start / Bar * Bar + n.Start % Bar * 2, Length = n.Length * 2 });

    // Delays each off-beat eighth to two thirds of the way through its beat.
    private static IEnumerable<Note> Swing(IEnumerable<Note> notes) =>
        notes.Select(n => n.Start % Beat == Beat / 2 ? n with { Start = n.Start + Beat / 6 } : n);

    // Keeps what falls on the strong beats and holds it until the next one.
    private static IEnumerable<Note> Thin(Role role, IEnumerable<Note> notes)
    {
        if (role == Role.Percussion) return [];
        if (role == Role.Drums) return notes.Where(n => n.Start % Beat == 0);

        var grid = role is Role.Melody or Role.CounterMelody ? Beat : Beat * 2;
        var kept = notes.Where(n => n.Start % grid == 0).ToList();
        var starts = kept.Select(n => n.Start).Distinct().Order().ToList();
        return kept.Select(note =>
        {
            var next = starts.Find(s => s > note.Start);
            var barEnd = (note.Start / Bar + 1) * Bar;
            var end = next > 0 ? Math.Min(next, barEnd) : barEnd;
            return note with { Length = Math.Max(note.Length, end - note.Start - Step / 4) };
        });
    }

    // Fills the gaps: hats on every step, and longer notes split in two.
    private static IEnumerable<Note> Busy(Role role, IEnumerable<Note> notes, int tonic, Mode mode)
    {
        var all = notes.ToList();
        if (role is Role.Percussion or Role.Pad) return all; // a pad is meant to be held
        if (role == Role.Drums)
        {
            var hats = all.Where(n => n.Pitch is Hat or OpenHat).Select(n => n.Start).ToHashSet();
            var bars = all.Select(n => n.Start / Bar).Distinct().ToList();
            return all.Concat(bars.SelectMany(bar => Enumerable.Range(0, 16)
                .Select(step => bar * Bar + step * Step)
                .Where(at => !hats.Contains(at))
                .Select(at => new Note(at, Step / 2, Hat, 40))));
        }

        var shortest = role == Role.Harmony ? Step : Beat / 2;
        return all.SelectMany(note =>
        {
            // The sounding length is a little short of the written one.
            var half = (note.Length + Step / 4) / 2 / Step * Step;
            if (half < shortest) return [note];
            var second = role switch
            {
                Role.Bass => note.Pitch + 12,
                Role.Melody or Role.CounterMelody => Neighbour(note.Pitch, tonic, mode),
                _ => note.Pitch,
            };
            return new[]
            {
                note with { Length = half - Step / 4 },
                note with { Start = note.Start + half, Length = note.Length - half, Pitch = second, Velocity = note.Velocity - 8 },
            };
        });
    }

    // The next note up in the scale.
    private static int Neighbour(int pitch, int tonic, Mode mode)
    {
        do pitch++;
        while (!Music.InScale(pitch, tonic, mode));
        return pitch;
    }

    // Repeats each bass note in eighths.
    private static IEnumerable<Note> Pulse(IEnumerable<Note> notes) => notes.SelectMany(note =>
    {
        const int Eighth = Beat / 2;
        var count = Math.Max(1, (note.Length + Step / 4) / Eighth);
        return count == 1 ? [note] : Enumerable.Range(0, count)
            .Select(i => note with { Start = note.Start + i * Eighth, Length = Eighth - Step / 4 });
    });

    // A quiet seventh above the lowest note that starts each bar.
    private static IEnumerable<Note> Sevenths(IEnumerable<Note> notes, int tonic, Mode mode)
    {
        var all = notes.ToList();
        var roots = all.Where(n => n.Start % Bar == 0).GroupBy(n => n.Start).Select(g => g.MinBy(n => n.Pitch));
        return all.Concat(roots.Select(root =>
        {
            var pitch = root.Pitch;
            for (var i = 0; i < 6; i++) pitch = Neighbour(pitch, tonic, mode);
            return root with { Pitch = pitch, Velocity = root.Velocity * 2 / 3 };
        }).Where(seventh => !all.Any(n => n.Start == seventh.Start && n.Pitch == seventh.Pitch)).ToList());
    }
}
