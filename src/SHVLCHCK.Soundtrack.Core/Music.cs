namespace SHVLCHCK.Soundtrack.Core;

/// <summary>Modes of the major scale that the composer uses.</summary>
public enum Mode { Major, Mixolydian, Dorian, Minor }

/// <summary>Timing constants and scale arithmetic.</summary>
public static class Music
{
    public const int TicksPerBeat = 480;
    public const int TicksPerBar = TicksPerBeat * 4;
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

    public static bool InScale(int pitch, int tonic, Mode mode) =>
        Scales[(int)mode].Contains((((pitch - tonic) % 12) + 12) % 12);
}
