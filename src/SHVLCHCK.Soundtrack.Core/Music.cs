// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>Modes of the major scale that the composer uses.</summary>
public enum Mode
{
    /// <summary>The major scale.</summary>
    Major,

    /// <summary>Major with a flattened seventh.</summary>
    Mixolydian,

    /// <summary>Minor with a raised sixth.</summary>
    Dorian,

    /// <summary>The natural minor scale.</summary>
    Minor,
}

/// <summary>Timing constants and scale arithmetic.</summary>
public static class Music
{
    /// <summary>Ticks in a quarter note.</summary>
    public const int TicksPerBeat = 480;
    /// <summary>Ticks in a bar of 4/4.</summary>
    public const int TicksPerBar = TicksPerBeat * 4;
    /// <summary>Ticks in a sixteenth note, the grid the patterns are written on.</summary>
    public const int TicksPerStep = TicksPerBeat / 4;

    private static readonly int[][] Scales =
    [
        [0, 2, 4, 5, 7, 9, 11],
        [0, 2, 4, 5, 7, 9, 10],
        [0, 2, 3, 5, 7, 9, 10],
        [0, 2, 3, 5, 7, 8, 10],
    ];

    /// <summary>
    /// The MIDI pitch of a scale degree. Degrees outside 0 to 6 move into neighbouring octaves.
    /// </summary>
    public static int Pitch(int rootPitch, Mode mode, int degree)
    {
        var octave = (int)Math.Floor(degree / 7.0);
        return rootPitch + 12 * octave + Scales[(int)mode][degree - 7 * octave];
    }

    /// <summary>The same scale degree in another mode of the same key.</summary>
    public static int Remap(int pitch, int tonic, Mode from, Mode to)
    {
        var step = (((pitch - tonic) % 12) + 12) % 12;
        var degree = Array.IndexOf(Scales[(int)from], step);
        return degree < 0 ? pitch : pitch - step + Scales[(int)to][degree];
    }

    /// <summary>Whether a pitch belongs to a key.</summary>
    /// <param name="pitch">The MIDI pitch.</param>
    /// <param name="tonic">The pitch class of the key's first note, 0 to 11.</param>
    /// <param name="mode">The scale.</param>
    /// <returns>True if the pitch is in the scale.</returns>
    public static bool InScale(int pitch, int tonic, Mode mode) =>
        Scales[(int)mode].Contains((((pitch - tonic) % 12) + 12) % 12);
}
