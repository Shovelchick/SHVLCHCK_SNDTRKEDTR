// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using NAudio.Effects;
using NAudio.Midi;
using NAudio.Sampler;
using NAudio.Wave;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>The instruments of one renderer, one part per <see cref="Role"/>.</summary>
internal interface IBand
{
    int HeldVoices { get; }

    void Send(Role role, NoteEvent note);

    void AllSoundOff();

    void SetMix(Mix mix, bool immediate);

    void SetPrograms(Genre genre, InstrumentSettings? instruments = null);

    /// <summary>
    /// Adds the parts into <paramref name="dry"/> and the two effect sends. <paramref name="layers"/>
    /// holds each role's gain and is moved towards <paramref name="targets"/>.
    /// </summary>
    void Render(Span<float> dry, Span<float> reverb, Span<float> echo, float[] layers, float[] targets);
}

internal sealed class SynthBand : IBand
{
    // Gains per role: left, right, reverb send, echo send.
    private const int Lanes = 4;
    private const float LayerStep = 1f / (0.25f * SongRenderer.SampleRate);
    private const float MixStep = 1f / (0.02f * SongRenderer.SampleRate);

    private readonly SynthInstrument[] _instruments;
    private readonly ChorusEffect?[] _chorus;
    private readonly ToneFilter[] _tone = [.. Enumerable.Range(0, Enum.GetValues<Role>().Length).Select(_ => new ToneFilter())];
    private readonly float[] _current, _wanted;
    private readonly float[] _scratch = new float[SongRenderer.ChunkFrames * 2];

    public SynthBand(Style style, Mix mix)
    {
        Role[] roles = Enum.GetValues<Role>();
        _instruments = [.. roles.Select(r => new SynthInstrument(r, style, SongRenderer.SampleRate))];
        _chorus = [.. roles.Select(r => Chorus(r switch
        {
            Role.Bass => style.Bass.Chorus,
            Role.Harmony => style.Harmony.Chorus,
            Role.Melody => style.Melody.Chorus,
            Role.Pad => style.Pad.Chorus,
            Role.CounterMelody => style.CounterMelody.Chorus,
            _ => 0,
        }))];
        _current = new float[roles.Length * Lanes];
        _wanted = new float[roles.Length * Lanes];
        SetMix(mix, immediate: true);
    }

    private static ChorusEffect? Chorus(float amount)
    {
        if (amount <= 0) return null;
        var effect = new ChorusEffect { Mix = amount };
        effect.Configure(WaveFormat.CreateIeeeFloatWaveFormat(SongRenderer.SampleRate, 2));
        return effect;
    }

    public int HeldVoices => _instruments.Sum(i => i.HeldVoices);

    public void Send(Role role, NoteEvent note) => _instruments[(int)role].ProcessMidiEvent(note);

    public void AllSoundOff()
    {
        foreach (var instrument in _instruments) instrument.AllSoundOff();
    }

    public void SetPrograms(Genre genre, InstrumentSettings? instruments = null) { }

    public void SetMix(Mix mix, bool immediate)
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            var channel = mix[role];
            var level = mix.Level(role);
            var at = (int)role * Lanes;
            _wanted[at] = level * (1 - Math.Clamp(channel.Pan, 0, 1));
            _wanted[at + 1] = level * (1 + Math.Clamp(channel.Pan, -1, 0));
            _wanted[at + 2] = Math.Clamp(channel.Reverb, 0, 1);
            _wanted[at + 3] = Math.Clamp(channel.Echo, 0, 1);
            _tone[(int)role].Set(channel.Eq);
        }
        if (immediate) _wanted.CopyTo(_current, 0);
    }

    public void Render(Span<float> dry, Span<float> reverb, Span<float> echo, float[] layers, float[] targets)
    {
        var scratch = _scratch.AsSpan(0, dry.Length);
        for (var role = 0; role < _instruments.Length; role++)
        {
            _instruments[role].Read(scratch);
            _chorus[role]?.Process(scratch);
            _tone[role].Process(scratch);

            var layer = layers[role];
            var at = role * Lanes;
            for (var i = 0; i < dry.Length; i += 2)
            {
                layer += Math.Clamp(targets[role] - layer, -LayerStep, LayerStep);
                for (var lane = at; lane < at + Lanes; lane++)
                    _current[lane] += Math.Clamp(_wanted[lane] - _current[lane], -MixStep, MixStep);

                var left = scratch[i] * layer * _current[at];
                var right = scratch[i + 1] * layer * _current[at + 1];
                dry[i] += left;
                dry[i + 1] += right;
                reverb[i] += left * _current[at + 2];
                reverb[i + 1] += right * _current[at + 2];
                echo[i] += left * _current[at + 3];
                echo[i + 1] += right * _current[at + 3];
            }
            layers[role] = layer;
        }
    }
}

/// <summary>
/// One multi-timbral SoundFont sampler for all roles, so the samples are held in memory once per
/// renderer. Volume, pan, layer fades and reverb are sent as MIDI controllers; there is no echo send.
/// </summary>
internal sealed class SoundFontBand : IBand
{
    // MIDI channels from 1. Ten is percussion by convention; eleven is made percussion by bank select.
    private static readonly int[] Channels = [10, 2, 3, 4, 11, 5, 6];
    private const int DrumBankSelect = 120;

    private readonly SoundFontSampler _sampler;
    private readonly ControlChangeEvent[] _volume, _expression, _pan, _reverb;
    private readonly float[] _scratch = new float[SongRenderer.ChunkFrames * 2];

    public SoundFontBand(SoundBank bank, Mix mix)
    {
        _sampler = new SoundFontSampler(bank.Font, SongRenderer.SampleRate, maxVoices: 96);
        _volume = Controllers(MidiController.MainVolume);
        _expression = Controllers(MidiController.Expression);
        _pan = Controllers(MidiController.Pan);
        _reverb = Controllers((MidiController)91);
        _sampler.ProcessMidiEvent(new ControlChangeEvent(0, Channels[(int)Role.Percussion],
            MidiController.BankSelect, DrumBankSelect));
        SetMix(mix, immediate: true);
    }

    private static ControlChangeEvent[] Controllers(MidiController controller) =>
        [.. Channels.Select(channel => new ControlChangeEvent(0, channel, controller, 0))];

    // Held notes are not tracked here.
    public int HeldVoices => 0;

    public void Send(Role role, NoteEvent note)
    {
        // The sampler only takes note-on messages of another type, so call it directly. Channels count from 0.
        var channel = Channels[(int)role] - 1;
        if (note.CommandCode == MidiCommandCode.NoteOn) _sampler.NoteOn(channel, note.NoteNumber, note.Velocity);
        else _sampler.NoteOff(channel, note.NoteNumber);
    }

    public void AllSoundOff() => _sampler.AllNotesOff();

    public void SetPrograms(Genre genre, InstrumentSettings? instruments = null)
    {
        Program(Role.Drums, 0);
        Program(Role.Bass, instruments?.BassProgram ?? genre.BassProgram);
        Program(Role.Harmony, instruments?.HarmonyProgram ?? genre.HarmonyProgram);
        Program(Role.Melody, instruments?.MelodyProgram ?? genre.MelodyProgram);
        Program(Role.Percussion, 0);
        Program(Role.Pad, instruments?.PadProgram ?? genre.PadProgram);
        Program(Role.CounterMelody, instruments?.CounterProgram ?? genre.CounterProgram);
    }

    private void Program(Role role, int program) =>
        _sampler.ProcessMidiEvent(new PatchChangeEvent(0, Channels[(int)role], program));

    public void SetMix(Mix mix, bool immediate)
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            var i = (int)role;
            // 100 is the General MIDI default volume, leaving headroom to turn a part up.
            Set(_volume[i], (int)(mix.Level(role) * 100));
            Set(_pan[i], (int)(64 + mix[role].Pan * 63));
            Set(_reverb[i], (int)(mix[role].Reverb * 127));
        }
    }

    private void Set(ControlChangeEvent controller, int value)
    {
        controller.ControllerValue = Math.Clamp(value, 0, 127);
        _sampler.ProcessMidiEvent(controller);
    }

    public void Render(Span<float> dry, Span<float> reverb, Span<float> echo, float[] layers, float[] targets)
    {
        var fade = dry.Length / 2 / (0.25f * SongRenderer.SampleRate);
        for (var role = 0; role < layers.Length; role++)
        {
            layers[role] += Math.Clamp(targets[role] - layers[role], -fade, fade);
            var value = (int)(layers[role] * 127);
            if (value != _expression[role].ControllerValue) Set(_expression[role], value);
        }

        var scratch = _scratch.AsSpan(0, dry.Length);
        scratch.Clear();
        _sampler.Read(scratch);
        for (var i = 0; i < dry.Length; i++) dry[i] += scratch[i];
    }
}
