// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Audio.Dsp;

/// <summary>A ring buffer that returns what was written some samples ago.</summary>
internal sealed class DelayLine
{
    private readonly float[] _buffer;
    private int _write;

    /// <summary>Creates a line that can delay by up to <paramref name="maxDelay"/> samples.</summary>
    public DelayLine(int maxDelay) => _buffer = new float[maxDelay + 1];

    /// <summary>The longest delay that can be read, in samples.</summary>
    public int MaxDelay => _buffer.Length - 1;

    /// <summary>Stores the next sample.</summary>
    public void Write(float sample)
    {
        _buffer[_write] = sample;
        if (++_write == _buffer.Length) _write = 0;
    }

    /// <summary>
    /// Reads the sample written <paramref name="delay"/> writes ago, where 1 is the latest. A fractional delay
    /// blends the two samples either side of it.
    /// </summary>
    public float Read(float delay)
    {
        delay = Math.Clamp(delay, 1, MaxDelay - 1);
        var whole = (int)delay;
        var fraction = delay - whole;
        var near = At(whole);
        return fraction == 0 ? near : near + (At(whole + 1) - near) * fraction;
    }

    private float At(int delay)
    {
        var index = _write - delay;
        if (index < 0) index += _buffer.Length;
        return _buffer[index];
    }
}
