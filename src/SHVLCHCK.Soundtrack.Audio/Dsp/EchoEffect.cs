// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Audio.Dsp;

/// <summary>
/// A stereo echo: a delay line per channel with the output fed back into it. It outputs only the echoes,
/// not the signal that goes in.
/// </summary>
internal sealed class EchoEffect
{
    private readonly DelayLine[] _lines;
    private readonly float _samplesPerMs;

    /// <summary>Creates an echo that can delay by up to five seconds.</summary>
    /// <param name="sampleRate">Frames per second.</param>
    public EchoEffect(int sampleRate)
    {
        _samplesPerMs = sampleRate / 1000f;
        _lines = [new DelayLine(5 * sampleRate), new DelayLine(5 * sampleRate)];
    }

    /// <summary>The time between echoes, in milliseconds.</summary>
    public float DelayMs { get; set; } = 350;

    /// <summary>How much of each echo returns to the line, from 0 to 1.</summary>
    public float Feedback { get; set; } = 0.4f;

    /// <summary>Replaces interleaved stereo samples with their echoes.</summary>
    public void Process(Span<float> buffer)
    {
        var delay = DelayMs * _samplesPerMs;
        for (var i = 0; i < buffer.Length; i++)
        {
            var line = _lines[i & 1];
            var echo = line.Read(delay);
            line.Write(buffer[i] + echo * Feedback);
            buffer[i] = echo;
        }
    }
}
