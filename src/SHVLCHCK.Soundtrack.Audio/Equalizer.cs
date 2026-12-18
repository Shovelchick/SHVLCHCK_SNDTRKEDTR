// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>What the equalizer's five bands are, and what a setting does to each frequency.</summary>
public static class Equalizer
{
    /// <summary>The center of each band, in hertz.</summary>
    public static IReadOnlyList<float> Frequencies { get; } = [80, 300, 1000, 3500, 10_000];

    /// <summary>The name of each band, as shown on a control.</summary>
    public static IReadOnlyList<string> Names { get; } = ["80 Hz", "300 Hz", "1 kHz", "3.5 kHz", "10 kHz"];

    /// <summary>How much a setting raises or lowers one frequency.</summary>
    /// <param name="tone">The setting.</param>
    /// <param name="hertz">The frequency.</param>
    /// <returns>The change in decibels.</returns>
    public static float ResponseDb(Tone tone, float hertz)
    {
        var w = 2 * Math.PI * hertz / SongRenderer.SampleRate;
        var z1 = Complex.FromPolarCoordinates(1, -w);
        var z2 = z1 * z1;
        var total = 0.0;
        for (var band = 0; band < Tone.Bands; band++)
        {
            var (b0, b1, b2, a1, a2) = Coefficients(band, tone[band], SongRenderer.SampleRate);
            var gain = (b0 + b1 * z1 + b2 * z2) / (1 + a1 * z1 + a2 * z2);
            total += 20 * Math.Log10(Math.Max(gain.Magnitude, 1e-9));
        }
        return (float)total;
    }

    // The usual peaking and shelving filters, from the audio EQ cookbook. The outer two bands are shelves.
    internal static (double B0, double B1, double B2, double A1, double A2) Coefficients(int band, float decibels, int rate)
    {
        var gain = Math.Clamp(decibels, -15, 15);
        var a = Math.Pow(10, gain / 40);
        var w = 2 * Math.PI * Frequencies[band] / rate;
        var (sin, cos) = Math.SinCos(w);
        double b0, b1, b2, a0, a1, a2;
        if (band is > 0 and < Tone.Bands - 1)
        {
            var alpha = sin / 2; // a Q of 1
            b0 = 1 + alpha * a;
            b1 = -2 * cos;
            b2 = 1 - alpha * a;
            a0 = 1 + alpha / a;
            a1 = -2 * cos;
            a2 = 1 - alpha / a;
        }
        else
        {
            var beta = 2 * Math.Sqrt(a) * sin / Math.Sqrt(2); // a shelf slope of 1
            if (band == 0)
            {
                b0 = a * (a + 1 - (a - 1) * cos + beta);
                b1 = 2 * a * (a - 1 - (a + 1) * cos);
                b2 = a * (a + 1 - (a - 1) * cos - beta);
                a0 = a + 1 + (a - 1) * cos + beta;
                a1 = -2 * (a - 1 + (a + 1) * cos);
                a2 = a + 1 + (a - 1) * cos - beta;
            }
            else
            {
                b0 = a * (a + 1 + (a - 1) * cos + beta);
                b1 = -2 * a * (a - 1 + (a + 1) * cos);
                b2 = a * (a + 1 + (a - 1) * cos - beta);
                a0 = a + 1 - (a - 1) * cos + beta;
                a1 = 2 * (a - 1 - (a + 1) * cos);
                a2 = a + 1 - (a - 1) * cos - beta;
            }
        }
        return (b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0);
    }
}

/// <summary>One equalizer on a stereo signal. Bands turned to zero cost nothing.</summary>
internal sealed class ToneFilter
{
    private sealed class Biquad
    {
        private double _b0 = 1, _b1, _b2, _a1, _a2, _z1, _z2;

        public void Set((double B0, double B1, double B2, double A1, double A2) c) =>
            (_b0, _b1, _b2, _a1, _a2) = (c.B0, c.B1, c.B2, c.A1, c.A2);

        public void Reset() => (_z1, _z2) = (0, 0);

        public float Process(float input)
        {
            var output = _b0 * input + _z1;
            _z1 = _b1 * input - _a1 * output + _z2;
            _z2 = _b2 * input - _a2 * output;
            return (float)output;
        }
    }

    private readonly Biquad[] _left = [.. Enumerable.Range(0, Tone.Bands).Select(_ => new Biquad())];
    private readonly Biquad[] _right = [.. Enumerable.Range(0, Tone.Bands).Select(_ => new Biquad())];
    private readonly bool[] _active = new bool[Tone.Bands];
    private Tone _tone;

    /// <summary>Changes the setting. The signal carries on through the change.</summary>
    public void Set(Tone tone)
    {
        if (tone == _tone) return;
        _tone = tone;
        for (var band = 0; band < Tone.Bands; band++)
        {
            var on = Math.Abs(tone[band]) > 0.01f;
            if (on)
            {
                var coefficients = Equalizer.Coefficients(band, tone[band], SongRenderer.SampleRate);
                _left[band].Set(coefficients);
                _right[band].Set(coefficients);
            }
            else if (_active[band])
            {
                _left[band].Reset();
                _right[band].Reset();
            }
            _active[band] = on;
        }
    }

    /// <summary>Equalizes interleaved stereo samples in place.</summary>
    public void Process(Span<float> stereo)
    {
        for (var band = 0; band < Tone.Bands; band++)
        {
            if (!_active[band]) continue;
            var (left, right) = (_left[band], _right[band]);
            for (var i = 0; i + 1 < stereo.Length; i += 2)
            {
                stereo[i] = left.Process(stereo[i]);
                stereo[i + 1] = right.Process(stereo[i + 1]);
            }
        }
    }
}
