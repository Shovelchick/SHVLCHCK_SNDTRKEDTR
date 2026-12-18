// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>What the equalizer's five bands are, and what a setting does to each frequency.</summary>
/// <remarks>
/// A <see cref="Tone"/> says how much the equalizer raises or lowers the sound at each band's pitch, as on a graphic
/// equalizer, and the curve passes through those values. The filters that do it are five wide bells. Neighbouring
/// bells overlap, so each one is turned further up or down than the value it is asked for, by an amount that is
/// worked out by <see cref="Gains"/>.
/// </remarks>
public static class Equalizer
{
    /// <summary>The center of each band, in hertz.</summary>
    public static IReadOnlyList<float> Frequencies { get; } = [80, 300, 1000, 3500, 10_000];

    /// <summary>The name of each band, as shown on a control.</summary>
    public static IReadOnlyList<string> Names { get; } = ["80 Hz", "300 Hz", "1 kHz", "3.5 kHz", "10 kHz"];

    // Wide enough that neighbouring bands, which are under two octaves apart, blend into one smooth shape.
    private const double BellQ = 0.7;

    // The most a single bell is turned. Asking for alternating extremes needs more than the +-12 dB on the controls.
    private const double MaxBandGain = 24;

    // How much each bell changes the response at each band's pitch, per decibel. Decibels of separate filters add.
    private static readonly double[,] Inverse = Invert(Overlap());

    [ThreadStatic]
    private static (Tone Tone, double[] Gains)? _last;

    /// <summary>How much a setting raises or lowers one frequency.</summary>
    /// <param name="tone">The setting.</param>
    /// <param name="hertz">The frequency.</param>
    /// <returns>The change in decibels.</returns>
    public static float ResponseDb(Tone tone, float hertz) => (float)Total(Gains(tone), hertz);

    /// <summary>The gain of each bell that makes the response at each band's pitch what the setting says.</summary>
    /// <param name="tone">The setting.</param>
    /// <returns>The gain of each bell, in decibels.</returns>
    internal static double[] Gains(Tone tone)
    {
        if (_last is { } last && last.Tone == tone) return last.Gains;
        var gains = new double[Tone.Bands];
        var residual = new double[Tone.Bands];
        for (var pass = 0; pass < 12 && !tone.IsFlat; pass++)
        {
            var worst = 0.0;
            for (var band = 0; band < Tone.Bands; band++)
            {
                residual[band] = tone[band] - Total(gains, Frequencies[band]);
                worst = Math.Max(worst, Math.Abs(residual[band]));
            }
            if (worst < 0.005) break;
            for (var band = 0; band < Tone.Bands; band++)
            {
                var step = 0.0;
                for (var at = 0; at < Tone.Bands; at++) step += Inverse[band, at] * residual[at];
                gains[band] = Math.Clamp(gains[band] + step, -MaxBandGain, MaxBandGain);
            }
        }
        _last = (tone, gains);
        return gains;
    }

    private static double Total(double[] gains, double hertz)
    {
        var total = 0.0;
        for (var band = 0; band < Tone.Bands; band++) total += BandDb(band, gains[band], hertz);
        return total;
    }

    private static double BandDb(int band, double decibels, double hertz)
    {
        if (decibels == 0) return 0;
        var w = 2 * Math.PI * hertz / SongRenderer.SampleRate;
        var z1 = Complex.FromPolarCoordinates(1, -w);
        var z2 = z1 * z1;
        var (b0, b1, b2, a1, a2) = Coefficients(band, decibels, SongRenderer.SampleRate);
        var gain = (b0 + b1 * z1 + b2 * z2) / (1 + a1 * z1 + a2 * z2);
        return 20 * Math.Log10(Math.Max(gain.Magnitude, 1e-9));
    }

    private static double[,] Overlap()
    {
        var overlap = new double[Tone.Bands, Tone.Bands];
        for (var at = 0; at < Tone.Bands; at++)
            for (var band = 0; band < Tone.Bands; band++)
                overlap[at, band] = BandDb(band, 1, Frequencies[at]);
        return overlap;
    }

    // Gauss-Jordan, with the largest value in each column as the pivot.
    private static double[,] Invert(double[,] matrix)
    {
        const int n = Tone.Bands;
        var a = new double[n, 2 * n];
        for (var row = 0; row < n; row++)
        {
            for (var column = 0; column < n; column++) a[row, column] = matrix[row, column];
            a[row, n + row] = 1;
        }
        for (var column = 0; column < n; column++)
        {
            var pivot = column;
            for (var row = column + 1; row < n; row++)
                if (Math.Abs(a[row, column]) > Math.Abs(a[pivot, column])) pivot = row;
            if (pivot != column)
                for (var k = 0; k < 2 * n; k++) (a[column, k], a[pivot, k]) = (a[pivot, k], a[column, k]);
            var divisor = a[column, column];
            for (var k = 0; k < 2 * n; k++) a[column, k] /= divisor;
            for (var row = 0; row < n; row++)
            {
                if (row == column) continue;
                var factor = a[row, column];
                for (var k = 0; k < 2 * n; k++) a[row, k] -= factor * a[column, k];
            }
        }
        var inverse = new double[n, n];
        for (var row = 0; row < n; row++)
            for (var column = 0; column < n; column++) inverse[row, column] = a[row, n + column];
        return inverse;
    }

    // A peaking filter, from the audio EQ cookbook.
    internal static (double B0, double B1, double B2, double A1, double A2) Coefficients(int band, double decibels, int rate)
    {
        var a = Math.Pow(10, Math.Clamp(decibels, -MaxBandGain, MaxBandGain) / 40);
        var w = 2 * Math.PI * Frequencies[band] / rate;
        var (sin, cos) = Math.SinCos(w);
        var alpha = sin / (2 * BellQ);
        var a0 = 1 + alpha / a;
        return ((1 + alpha * a) / a0, -2 * cos / a0, (1 - alpha * a) / a0, -2 * cos / a0, (1 - alpha / a) / a0);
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
        var gains = Equalizer.Gains(tone);
        for (var band = 0; band < Tone.Bands; band++)
        {
            var on = Math.Abs(gains[band]) > 0.01;
            if (on)
            {
                var coefficients = Equalizer.Coefficients(band, gains[band], SongRenderer.SampleRate);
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
