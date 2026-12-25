// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Audio.Dsp;

/// <summary>
/// A stereo reverb of the classic Schroeder-Moorer kind that Jezar at Dreampoint released into the public
/// domain as "Freeverb": eight damped feedback comb filters in parallel, then four all-pass filters in series,
/// per channel. The right channel's delays are a little longer than the left's. It outputs only the reverb,
/// not the signal that goes in.
/// </summary>
internal sealed class ReverbEffect
{
    private const float FixedGain = 0.015f;
    private const float ScaleRoom = 0.28f, OffsetRoom = 0.7f, ScaleDamp = 0.4f;
    private const int StereoSpread = 23;
    private const float AllpassFeedback = 0.5f;

    // Delay lengths in samples at 44.1 kHz.
    private static readonly int[] CombTuning = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
    private static readonly int[] AllpassTuning = [556, 441, 341, 225];

    private readonly float[][][] _combs = new float[2][][];
    private readonly int[][] _combAt = new int[2][];
    private readonly float[][] _combStore = new float[2][];
    private readonly float[][][] _allpasses = new float[2][][];
    private readonly int[][] _allpassAt = new int[2][];
    private readonly float _poleScale;
    private float _feedback, _damp1, _damp2;
    private float _room = 0.5f, _damping;

    /// <summary>Creates a reverb.</summary>
    /// <param name="sampleRate">Frames per second.</param>
    public ReverbEffect(int sampleRate)
    {
        // The damping filter was tuned at 44.1 kHz, so its pole is rescaled to keep the same sound at other rates.
        _poleScale = 44_100f / sampleRate;
        for (var channel = 0; channel < 2; channel++)
        {
            var spread = channel * StereoSpread;
            _combs[channel] = [.. CombTuning.Select(t => new float[Length(t + spread, sampleRate)])];
            _combAt[channel] = new int[CombTuning.Length];
            _combStore[channel] = new float[CombTuning.Length];
            _allpasses[channel] = [.. AllpassTuning.Select(t => new float[Length(t + spread, sampleRate)])];
            _allpassAt[channel] = new int[AllpassTuning.Length];
        }
        Damping = 0.5f;
        RoomSize = 0.5f;
    }

    private static int Length(int tuning, int sampleRate) => (int)(tuning * (sampleRate / 44_100.0));

    /// <summary>The size of the room, from 0 to 1. A bigger room rings for longer.</summary>
    public float RoomSize
    {
        get => _room;
        set
        {
            _room = value;
            _feedback = value * ScaleRoom + OffsetRoom;
        }
    }

    /// <summary>How quickly the high frequencies die away, from 0 to 1.</summary>
    public float Damping
    {
        get => _damping;
        set
        {
            _damping = value;
            _damp1 = MathF.Pow(value * ScaleDamp, _poleScale);
            _damp2 = 1 - _damp1;
        }
    }

    /// <summary>Replaces interleaved stereo samples with the reverb they make.</summary>
    public void Process(Span<float> buffer)
    {
        for (var i = 0; i + 1 < buffer.Length; i += 2)
        {
            var input = (buffer[i] + buffer[i + 1]) * FixedGain;
            buffer[i] = Channel(0, input);
            buffer[i + 1] = Channel(1, input);
        }
    }

    private float Channel(int channel, float input)
    {
        var sum = 0f;
        var combs = _combs[channel];
        var at = _combAt[channel];
        var store = _combStore[channel];
        for (var c = 0; c < combs.Length; c++)
        {
            var buffer = combs[c];
            var output = buffer[at[c]];
            store[c] = output * _damp2 + store[c] * _damp1;
            buffer[at[c]] = input + store[c] * _feedback;
            if (++at[c] == buffer.Length) at[c] = 0;
            sum += output;
        }

        var allpasses = _allpasses[channel];
        var allAt = _allpassAt[channel];
        for (var a = 0; a < allpasses.Length; a++)
        {
            var buffer = allpasses[a];
            var held = buffer[allAt[a]];
            var output = held - sum;
            buffer[allAt[a]] = sum + held * AllpassFeedback;
            if (++allAt[a] == buffer.Length) allAt[a] = 0;
            sum = output;
        }
        return sum;
    }
}
