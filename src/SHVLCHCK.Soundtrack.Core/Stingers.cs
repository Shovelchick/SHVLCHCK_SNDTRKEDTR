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

    /// <summary>A short, bright rising motif for picking up an item or finding treasure.</summary>
    ItemGet,

    /// <summary>A fuller, more triumphant figure for finishing a quest or objective.</summary>
    QuestComplete,

    /// <summary>A sharp, tense hit for an enemy spotted or combat beginning.</summary>
    Danger,

    /// <summary>A heavy, dramatic build for a boss appearing, before the boss music.</summary>
    BossAppears,

    /// <summary>A mysterious, sparkling reveal for a discovery or secret.</summary>
    Discovery,

    /// <summary>A calm, reassuring chime for a checkpoint or save.</summary>
    Checkpoint,

    /// <summary>A short falling figure for losing a life, so play can continue.</summary>
    PlayerDeath,

    /// <summary>Urgent, quickening pulses for a timer running low.</summary>
    LowTime,

    /// <summary>A satisfying resolving chord for a puzzle solved.</summary>
    PuzzleSolved,

    /// <summary>A short title phrase for entering a new area.</summary>
    AreaEntered,
}

/// <summary>
/// Writes stingers in a given key. Each starts on the chord that is sounding and, except for the
/// unresolved low-time warning, ends on the home chord.
/// </summary>
public static class Stingers
{
    /// <summary>How many bars a stinger lasts.</summary>
    /// <param name="kind">Which cue.</param>
    /// <returns>The length in bars.</returns>
    public static int Bars(StingerKind kind) => kind switch
    {
        StingerKind.GameOver or StingerKind.QuestComplete or StingerKind.BossAppears or StingerKind.AreaEntered => 2,
        _ => 1,
    };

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
            case StingerKind.GameOver:
                for (var i = 0; i < 4; i++)
                {
                    Add(melody, 72, i * 4, 4, chord + 4 - i * 2, 90);
                    Add(bass, 36, i * 4, 4, chord - i, 90);
                }
                Final(16, 14);
                break;
            case StingerKind.ItemGet:
                for (var i = 0; i < 3; i++) Add(melody, 72, i, 1, chord + i * 2);
                Add(bass, 36, 0, 3, chord);
                Final(3, 9);
                break;
            case StingerKind.QuestComplete:
                foreach (var (i, degree) in ((int, int)[])[(0, 0), (1, 2), (2, 4), (3, 2), (4, 4), (5, 7), (6, 4), (7, 9)])
                    Add(melody, 72, i * 2, 2, chord + degree);
                Add(bass, 36, 0, 8, chord);
                Add(bass, 36, 8, 8, chord + 3);
                Final(16, 16);
                break;
            case StingerKind.Danger:
                Add(melody, 60, 0, 2, chord + 6, 110);
                Add(melody, 60, 2, 2, chord + 3, 110);
                Add(melody, 60, 4, 2, chord + 6, 110);
                Add(bass, 24, 0, 6, chord, 110);
                foreach (var step in (int[])[0, 2, 4]) Drum(step, 38);
                Drum(0, 36);
                Final(6, 10);
                break;
            case StingerKind.BossAppears:
                Add(bass, 24, 0, 16, chord, 110);
                Add(bass, 24, 16, 8, chord - 1, 110);
                Add(melody, 60, 0, 8, chord, 100);
                Add(melody, 60, 8, 8, chord - 1, 100);
                Add(melody, 60, 16, 4, chord + 2, 110);
                Add(melody, 60, 20, 4, chord + 1, 110);
                for (var step = 0; step < 16; step += 4) Drum(step, 36);
                for (var step = 16; step < 24; step += 2) Drum(step, 36);
                foreach (var step in (int[])[24, 26, 28, 30]) Drum(step, 38);
                Final(24, 8);
                break;
            case StingerKind.Discovery:
                foreach (var (i, degree) in ((int, int)[])[(0, 0), (1, 2), (2, 4), (3, 6), (4, 4), (5, 7)])
                    Add(melody, 84, i, 1, chord + degree, 90 - i * 6);
                Add(harmony, 60, 0, 8, chord + 4, 60);
                Final(8, 8);
                break;
            case StingerKind.Checkpoint:
                Add(melody, 72, 0, 2, chord + 4, 70);
                Add(melody, 72, 2, 2, chord + 2, 70);
                Add(bass, 36, 0, 4, chord, 70);
                Final(4, 12);
                break;
            case StingerKind.PlayerDeath:
                for (var i = 0; i < 3; i++)
                {
                    Add(melody, 72, i * 3, 3, chord + 4 - i * 2, 90);
                    Add(bass, 36, i * 3, 3, chord - i, 90);
                }
                Final(9, 7);
                break;
            case StingerKind.LowTime:
                var pulses = (int[])[0, 4, 8, 10, 12, 14];
                for (var i = 0; i < pulses.Length; i++)
                {
                    Add(melody, 72, pulses[i], 1, chord, 70 + i * 10);
                    Drum(pulses[i], 46);
                }
                Add(bass, 36, 0, 16, chord, 90);
                break;
            case StingerKind.PuzzleSolved:
                Add(melody, 72, 0, 4, 6, 90);
                foreach (var degree in (int[])[0, 2, 4]) Add(harmony, 60, 0, 4, chord + degree, 70);
                Add(bass, 36, 0, 4, chord, 90);
                Final(4, 12);
                break;
            default:
                foreach (var (step, length, degree) in ((int, int, int)[])[(0, 2, 0), (2, 2, 2), (4, 4, 4), (8, 2, 2), (10, 2, 4), (12, 4, 5)])
                    Add(melody, 72, step, length, chord + degree, 95);
                Add(bass, 36, 0, 16, chord);
                Final(16, 16);
                break;
        }

        var bars = Bars(kind);
        return new Section(kind.ToString(), bars, [.. Enumerable.Repeat(chord, bars)],
        [
            new Track(Role.Drums, drums),
            new Track(Role.Bass, bass),
            new Track(Role.Harmony, harmony),
            new Track(Role.Melody, melody),
        ]);
    }
}
