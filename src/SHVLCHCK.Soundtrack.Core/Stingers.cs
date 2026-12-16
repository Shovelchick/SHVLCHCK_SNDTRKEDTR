// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>Short one-shot cues.</summary>
public enum StingerKind
{
    /// <summary>A bright rising figure for winning.</summary>
    Victory,

    /// <summary>A short upward run for gaining a level.</summary>
    LevelUp,

    /// <summary>A falling figure for losing.</summary>
    GameOver,
}

/// <summary>
/// Writes stingers in a given key. Each starts on the chord that is sounding and ends on the home chord.
/// </summary>
public static class Stingers
{
    /// <summary>Writes one stinger.</summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="tonic">The pitch class of the key, 0 to 11.</param>
    /// <param name="mode">The scale.</param>
    /// <param name="chord">The scale degree of the chord it starts on.</param>
    /// <returns>The stinger as a one-section song.</returns>
    public static Section Write(StingerKind kind, int tonic, Mode mode, int chord)
    {
        const int Step = Music.TicksPerStep;
        var melody = new List<Note>();
        var harmony = new List<Note>();
        var bass = new List<Note>();
        var drums = new List<Note>();

        void Add(List<Note> notes, int root, int step, int length, int degree, int velocity = 100) =>
            notes.Add(new Note(step * Step, length * Step - Step / 4, Music.Pitch(root + tonic, mode, degree), velocity));
        void Drum(int step, int pitch) => drums.Add(new Note(step * Step, Step / 2, pitch, 110));
        void Final(int step, int length)
        {
            foreach (var degree in (int[])[0, 2, 4]) Add(harmony, 60, step, length, degree, 80);
            Add(bass, 36, step, length, 0);
            Add(melody, 72, step, length, 7);
            Drum(step, 36);
            Drum(step, 46);
        }

        switch (kind)
        {
            case StingerKind.Victory:
                for (var i = 0; i < 4; i++) Add(melody, 72, i * 2, 2, chord + i * 2);
                Add(bass, 36, 0, 8, chord);
                Final(8, 8);
                break;
            case StingerKind.LevelUp:
                for (var i = 0; i < 8; i++) Add(melody, 72, i, 1, chord + i);
                Add(bass, 36, 0, 8, chord);
                Final(8, 8);
                break;
            default:
                for (var i = 0; i < 4; i++)
                {
                    Add(melody, 72, i * 4, 4, chord + 4 - i * 2, 90);
                    Add(bass, 36, i * 4, 4, chord - i, 90);
                }
                Final(16, 14);
                break;
        }

        var bars = kind == StingerKind.GameOver ? 2 : 1;
        return new Section(kind.ToString(), bars, [.. Enumerable.Repeat(chord, bars)],
        [
            new Track(Role.Drums, drums),
            new Track(Role.Bass, bass),
            new Track(Role.Harmony, harmony),
            new Track(Role.Melody, melody),
        ]);
    }
}
