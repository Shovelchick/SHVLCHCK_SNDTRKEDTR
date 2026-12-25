// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Audio.Dsp;

/// <summary>
/// A second-order low-pass filter, the standard "biquad" with the coefficients from Robert Bristow-Johnson's
/// published audio EQ cookbook. One instance filters one channel.
/// </summary>
public sealed class LowPassFilter
{
    private float _a0, _a1, _a2, _a3, _a4;
    private float _x1, _x2, _y1, _y2;

    /// <summary>Creates a filter and sets its cutoff.</summary>
    /// <param name="sampleRate">Frames per second.</param>
    /// <param name="cutoff">The cutoff in hertz.</param>
    /// <param name="q">The resonance. 0.707 is flat until the cutoff.</param>
    public LowPassFilter(float sampleRate, float cutoff, float q) => Set(sampleRate, cutoff, q);

    /// <summary>Sets a new cutoff. The filter's memory is kept, so changing the cutoff while sound passes does not click; <see cref="Reset"/> clears it.</summary>
    public void Set(float sampleRate, float cutoff, float q)
    {
        var w0 = 2 * Math.PI * cutoff / sampleRate;
        var cos = Math.Cos(w0);
        var alpha = Math.Sin(w0) / (2 * q);
        var b0 = (1 - cos) / 2;
        var b1 = 1 - cos;
        var a0 = 1 + alpha;
        _a0 = (float)(b0 / a0);
        _a1 = (float)(b1 / a0);
        _a2 = (float)(b0 / a0);
        _a3 = (float)(-2 * cos / a0);
        _a4 = (float)((1 - alpha) / a0);
    }

    /// <summary>Clears the filter's memory, as for a new sound.</summary>
    public void Reset() => _x1 = _x2 = _y1 = _y2 = 0;

    /// <summary>Passes one sample through.</summary>
    public float Transform(float input)
    {
        var output = _a0 * input + _a1 * _x1 + _a2 * _x2 - _a3 * _y1 - _a4 * _y2;
        _x2 = _x1;
        _x1 = input;
        _y2 = _y1;
        _y1 = output;
        return output;
    }
}
