// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using NAudio.Midi;
using NAudio.Wave;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// A small synth voice bank for one role: pulse, triangle and saw waves for pitched parts,
/// synthesised kick, snare, hats and toms for drum parts. Both channels carry the same signal.
/// Output is deterministic and reading does not allocate.
/// </summary>
public sealed class SynthInstrument : IMidiInstrument
{
    private struct Voice
    {
        public bool Active, Releasing;
        public int Note, Age;
        public double Phase, Second, Step, Level, Gain;
        public uint Noise;
        public float Held;
    }

    private readonly Voice[] _voices = new Voice[12];
    private readonly bool _drums;
    private readonly DrumKit _kit;
    private readonly Patch _patch;
    private readonly int _rate;
    private readonly float _smoothing;
    private float _filtered;

    /// <summary>Creates a voice bank for one role.</summary>
    /// <param name="role">The role it plays.</param>
    /// <param name="style">Supplies the patches and drum kit.</param>
    /// <param name="sampleRate">Frames per second.</param>
    /// <exception cref="ArgumentNullException"><paramref name="style"/> is null.</exception>
    public SynthInstrument(Role role, Style style, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(style);
        _drums = role is Role.Drums or Role.Percussion;
        _kit = style.DrumKit;
        _patch = role switch
        {
            Role.Bass => style.Bass,
            Role.Harmony => style.Harmony,
            Role.Pad => style.Pad,
            Role.CounterMelody => style.CounterMelody,
            _ => style.Melody,
        };
        _rate = sampleRate;
        _smoothing = _drums || _patch.Cutoff <= 0 ? 1 : 1 - MathF.Exp(-MathF.Tau * _patch.Cutoff / sampleRate);
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);
    }

    /// <summary>The format of what <see cref="Read"/> produces: 32-bit float stereo.</summary>
    public WaveFormat WaveFormat { get; }

    internal int HeldVoices => _voices.Count(v => v is { Active: true, Releasing: false } && !_drums);

    /// <summary>Starts or releases a note. Other events are ignored.</summary>
    /// <param name="midiEvent">The event.</param>
    /// <exception cref="ArgumentNullException"><paramref name="midiEvent"/> is null.</exception>
    public void ProcessMidiEvent(MidiEvent midiEvent)
    {
        ArgumentNullException.ThrowIfNull(midiEvent);
        if (midiEvent is not NoteEvent note) return;
        if (note.CommandCode == MidiCommandCode.NoteOn && note.Velocity > 0) Start(note.NoteNumber, note.Velocity);
        else Release(note.NoteNumber);
    }

    private void Start(int note, int velocity)
    {
        var slot = 0;
        for (var i = 0; i < _voices.Length; i++)
        {
            if (!_voices[i].Active) { slot = i; break; }
            if (_voices[i].Age > _voices[slot].Age) slot = i;
        }

        _voices[slot] = new Voice
        {
            Active = true,
            Note = note,
            Step = 440 * Math.Pow(2, (note - 69) / 12.0) / _rate,
            Gain = velocity / 127.0,
            Noise = 0x7FF1u + (uint)note,
        };
    }

    private void Release(int note)
    {
        for (var i = 0; i < _voices.Length; i++)
            if (_voices[i].Active && !_voices[i].Releasing && _voices[i].Note == note)
                _voices[i].Releasing = true;
    }

    /// <summary>Releases every sounding note.</summary>
    public void AllSoundOff()
    {
        for (var i = 0; i < _voices.Length; i++) _voices[i].Releasing = _voices[i].Active;
    }

    /// <summary>Overwrites <paramref name="buffer"/> with interleaved stereo samples.</summary>
    public int Read(Span<float> buffer)
    {
        buffer.Clear();
        var frames = buffer.Length / 2;
        for (var v = 0; v < _voices.Length; v++)
        {
            ref var voice = ref _voices[v];
            if (!voice.Active) continue;
            for (var i = 0; i < frames && voice.Active; i++)
            {
                buffer[2 * i] += _drums ? DrumSample(ref voice) : ToneSample(ref voice);
                voice.Age++;
            }
        }

        for (var i = 0; i < frames; i++)
        {
            var sample = buffer[2 * i];
            if (_smoothing < 1) sample = _filtered += _smoothing * (sample - _filtered);
            if (_patch.Drive > 0 && !_drums)
            {
                var push = 1 + 8 * _patch.Drive;
                sample = MathF.Tanh(sample * push) / MathF.Sqrt(push);
            }
            buffer[2 * i] = buffer[2 * i + 1] = sample;
        }
        return buffer.Length;
    }

    private float ToneSample(ref Voice v)
    {
        var attack = _patch.Attack * _rate;
        if (v.Releasing)
        {
            v.Level -= 1.0 / (_patch.Release * _rate);
            if (v.Level <= 0) { v.Active = false; return 0; }
        }
        else if (v.Age < attack) v.Level = v.Age / attack;
        else v.Level += (_patch.Sustain - v.Level) / (_patch.Decay * _rate);

        var wave = Oscillate(ref v.Phase, v.Step);
        // A second, slightly sharp oscillator thickens the sound.
        if (_patch.Detune > 0)
            wave = (wave + Oscillate(ref v.Second, v.Step * Math.Pow(2, _patch.Detune / 1200.0))) * 0.7;
        return (float)(wave * v.Level * v.Gain * _patch.Level);
    }

    private double Oscillate(ref double phase, double step)
    {
        phase += step;
        if (phase >= 1) phase -= 1;
        switch (_patch.Wave)
        {
            case Wave.Triangle:
                return Triangle(phase);
            case Wave.Saw:
                return 2 * phase - 1 - Blep(phase, step);
            default:
                double duty = _patch.Duty;
                var wave = phase < duty ? 1.0 : -1.0;
                wave += Blep(phase, step) - Blep((phase - duty + 1) % 1, step);
                return wave - (2 * duty - 1); // remove the offset of an uneven pulse
        }
    }

    // Smooths a step in the waveform so high notes do not alias badly.
    private static double Blep(double phase, double step)
    {
        if (phase < step) { var t = phase / step; return t + t - t * t - 1; }
        if (phase > 1 - step) { var t = (phase - 1) / step; return t * t + t + t + 1; }
        return 0;
    }

    private float DrumSample(ref Voice v)
    {
        var t = (double)v.Age / _rate;
        var electronic = _kit == DrumKit.Electronic;
        // Holding the noise for a few samples sounds more like old hardware.
        if (electronic || v.Age % 3 == 0)
        {
            var bit = (v.Noise ^ (v.Noise >> 1)) & 1;
            v.Noise = (v.Noise >> 1) | (bit << 14);
            v.Held = (v.Noise & 1) == 0 ? 1f : -1f;
        }

        double wave, decay, level;
        switch (v.Note)
        {
            case 36: // kick: a tone that drops in pitch, deeper and longer on the electronic kit
                v.Phase += (electronic ? 45 + 140 * Math.Exp(-t * 45) : 50 + 110 * Math.Exp(-t * 30)) / _rate;
                (wave, decay, level) = electronic
                    ? (Math.Sin(Math.Tau * v.Phase), 0.16, 0.7)
                    : (Triangle(v.Phase), 0.09, 0.6);
                break;
            case 38: // snare
                v.Phase += 190.0 / _rate;
                (wave, decay, level) = electronic
                    ? (v.Held * 0.85 + Triangle(v.Phase) * 0.15, 0.11, 0.24)
                    : (v.Held * 0.7 + Triangle(v.Phase) * 0.3, 0.07, 0.28);
                break;
            case 45: // tom
                v.Phase += (90 + 60 * Math.Exp(-t * 18)) / _rate;
                (wave, decay, level) = (Triangle(v.Phase), 0.11, 0.36);
                break;
            case 46: // open hat
                (wave, decay, level) = (v.Held, 0.12, 0.10);
                break;
            default: // closed hat
                (wave, decay, level) = (v.Held, 0.02, 0.13);
                break;
        }

        var envelope = Math.Exp(-t / decay) * Math.Min(1, v.Age / 24.0);
        if (envelope < 0.001 && t > 0.005) v.Active = false;
        return (float)(wave * envelope * v.Gain * level);
    }

    private static double Triangle(double phase) => 4 * Math.Abs(phase - Math.Floor(phase) - 0.5) - 1;
}
