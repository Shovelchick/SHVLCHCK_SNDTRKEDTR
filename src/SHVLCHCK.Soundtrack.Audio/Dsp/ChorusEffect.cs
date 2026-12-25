// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Audio.Dsp;

/// <summary>
/// A chorus: a short delay whose time is swept slowly by a sine wave, mixed with the dry signal, which
/// thickens a sound.
/// </summary>
internal sealed class ChorusEffect
{
    private readonly DelayLine[] _lines;
    private readonly int _sampleRate;
    private float _phase;

    /// <summary>Creates a chorus.</summary>
    /// <param name="sampleRate">Frames per second.</param>
    /// <param name="mix">How much of the swept signal replaces the dry one, from 0 to 1.</param>
    public ChorusEffect(int sampleRate, float mix)
    {
        _sampleRate = sampleRate;
        Mix = mix;
        _lines = [new DelayLine(sampleRate / 20), new DelayLine(sampleRate / 20)];
    }

    /// <summary>How much of the swept signal is heard, from 0, dry only, to 1.</summary>
    public float Mix { get; set; }

    /// <summary>The middle of the sweep, in milliseconds.</summary>
    public float BaseDelayMs { get; set; } = 15;

    /// <summary>How far the delay moves, in milliseconds.</summary>
    public float DepthMs { get; set; } = 8;

    /// <summary>How fast the delay moves, in hertz.</summary>
    public float RateHz { get; set; } = 0.8f;

    /// <summary>Applies the chorus to interleaved stereo samples in place.</summary>
    public void Process(Span<float> buffer)
    {
        var step = RateHz / _sampleRate;
        var samplesPerMs = _sampleRate / 1000f;
        for (var i = 0; i + 1 < buffer.Length; i += 2)
        {
            var sweep = (float)Math.Sin(Math.Tau * (double)_phase);
            var delay = (BaseDelayMs + DepthMs * 0.5f * (1 + sweep)) * samplesPerMs;
            for (var channel = 0; channel < 2; channel++)
            {
                var dry = buffer[i + channel];
                var wet = _lines[channel].Read(delay);
                _lines[channel].Write(dry);
                buffer[i + channel] = dry * (1 - Mix) + wet * Mix;
            }
            _phase += step;
            if (_phase >= 1) _phase -= 1;
        }
    }
}
