using NAudio.Midi;
using NAudio.Wave;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// A small chiptune voice bank for one role: pulse and triangle waves for pitched parts,
/// synthesised kick, snare, hats and toms for drum parts. Output is stereo and deterministic.
/// Reading does not allocate.
/// </summary>
public sealed class ChipInstrument : IMidiInstrument
{
    private struct Voice
    {
        public bool Active, Releasing;
        public int Note, Age;
        public double Phase, Step, Level, Gain;
        public uint Noise;
        public float Held;
    }

    private readonly Voice[] _voices = new Voice[12];
    private readonly Role _role;
    private readonly int _rate;
    private readonly float _left, _right;

    public ChipInstrument(Role role, int sampleRate)
    {
        _role = role;
        _rate = sampleRate;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);
        var pan = role switch { Role.Harmony => -0.35f, Role.Melody => 0.15f, Role.Percussion => 0.35f, _ => 0f };
        _left = 1 - Math.Max(0, pan);
        _right = 1 + Math.Min(0, pan);
    }

    public WaveFormat WaveFormat { get; }

    private bool IsDrum => _role is Role.Drums or Role.Percussion;

    internal int HeldVoices => _voices.Count(v => v is { Active: true, Releasing: false } && !IsDrum);

    public void ProcessMidiEvent(MidiEvent midiEvent)
    {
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
                var sample = IsDrum ? DrumSample(ref voice) : ToneSample(ref voice);
                buffer[2 * i] += sample * _left;
                buffer[2 * i + 1] += sample * _right;
                voice.Age++;
            }
        }
        return buffer.Length;
    }

    private float ToneSample(ref Voice v)
    {
        // 2 ms attack, gentle decay to a sustain level, 30 ms release.
        var attack = 0.002 * _rate;
        if (v.Releasing)
        {
            v.Level -= 1.0 / (0.03 * _rate);
            if (v.Level <= 0) { v.Active = false; return 0; }
        }
        else if (v.Age < attack) v.Level = v.Age / attack;
        else v.Level += (0.65 - v.Level) / (0.12 * _rate);

        v.Phase += v.Step;
        if (v.Phase >= 1) v.Phase -= 1;

        double wave;
        var level = 0.16;
        if (_role == Role.Bass)
        {
            wave = Triangle(v.Phase);
            level = 0.34;
        }
        else
        {
            var duty = _role == Role.Melody ? 0.5 : 0.25;
            wave = v.Phase < duty ? 1 : -1;
            wave += Blep(v.Phase, v.Step) - Blep((v.Phase - duty + 1) % 1, v.Step);
            wave -= 2 * duty - 1; // remove the offset of an uneven pulse
            if (_role == Role.Harmony) level = 0.09;
        }
        return (float)(wave * v.Level * v.Gain * level);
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
        // The noise value is held for a few samples, which sounds more like old hardware.
        if (v.Age % 3 == 0)
        {
            var bit = (v.Noise ^ (v.Noise >> 1)) & 1;
            v.Noise = (v.Noise >> 1) | (bit << 14);
            v.Held = (v.Noise & 1) == 0 ? 1f : -1f;
        }

        double wave, decay, level;
        switch (v.Note)
        {
            case 36: // kick: a triangle that drops in pitch
                v.Phase += (50 + 110 * Math.Exp(-t * 30)) / _rate;
                (wave, decay, level) = (Triangle(v.Phase), 0.09, 0.6);
                break;
            case 38: // snare
                v.Phase += 190.0 / _rate;
                (wave, decay, level) = (v.Held * 0.7 + Triangle(v.Phase) * 0.3, 0.07, 0.28);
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
