// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using NAudio.Dsp;
using NAudio.Effects;
using NAudio.Wave;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// The section sequencer and mixer: moves from section to section on the exact sample,
/// with one layer per <see cref="Role"/>. Live playback and export both use it.
/// It is not thread-safe; only the thread that renders may change it.
/// </summary>
public sealed class SongRenderer
{
    /// <summary>Frames per second of everything rendered.</summary>
    public const int SampleRate = 48_000;
    /// <summary>The filter cutoff, in hertz, that leaves the sound unfiltered.</summary>
    public const float OpenCutoff = 16_000;

    private static readonly int RoleCount = Enum.GetValues<Role>().Length;
    internal const int ChunkFrames = 64;
    private const double Slack = 1e-6;

    private readonly IBand _band;
    private readonly InstrumentSettings? _instruments;
    private readonly ReverbEffect _reverb = new() { Mix = 1 };
    private readonly DelayEffect _echo = new() { Mix = 1 };
    private readonly float[] _gains, _targets;
    private readonly int[][] _sounding;
    private readonly float[] _reverbSend = new float[ChunkFrames * 2];
    private readonly float[] _echoSend = new float[ChunkFrames * 2];
    private readonly ToneFilter _master = new();
    private Mix _mix;
    private readonly BiQuadFilter _leftFilter = BiQuadFilter.LowPassFilter(SampleRate, OpenCutoff, 0.707f);
    private readonly BiQuadFilter _rightFilter = BiQuadFilter.LowPassFilter(SampleRate, OpenCutoff, 0.707f);

    private CompiledSong _song;
    private CompiledSong.Part _part;
    private int _next;
    private int _nextBeat;
    private double _tick;
    private float _cutoff = OpenCutoff, _cutoffTarget = OpenCutoff;
    private float _requested = OpenCutoff, _limit = OpenCutoff;

    /// <summary>Creates a renderer positioned at the start of the intro.</summary>
    /// <param name="song">The song to play. Do not share it with another renderer.</param>
    /// <param name="sound">The instruments, or null for <see cref="Sound.Default"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    public SongRenderer(CompiledSong song, Sound? sound = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        sound ??= Sound.Default;
        _mix = sound.Mix;
        _instruments = sound.Instruments;
        _band = sound.Sampled ? new SoundFontBand(sound.Bank!, _mix) : new SynthBand(sound.Style, _mix);
        _band.SetPrograms(song.Genre, _instruments);
        var format = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 2);
        _reverb.Configure(format);
        _echo.Configure(format);
        SetMix(_mix, immediate: true);
        _limit = sound.Cutoff;
        SetCutoff(OpenCutoff, immediate: true);
        _gains = new float[RoleCount];
        _targets = new float[RoleCount];
        _sounding = [.. Enumerable.Range(0, RoleCount).Select(_ => new int[128])];
        Array.Fill(_gains, 1f);
        Array.Fill(_targets, 1f);
        _song = song;
        _part = song[SectionKind.Intro];
        Bpm = song.Bpm;
    }

    /// <summary>The tempo, in beats per minute.</summary>
    public double Bpm { get; set; }

    /// <summary>Added to pitched parts, in octaves. Applies to notes that start afterwards.</summary>
    public int Octave { get; set; }

    /// <summary>The section being played.</summary>
    public SectionKind Kind { get; private set; }

    /// <summary>
    /// Where the loop of A, B, A and C has got to, from 0 (the first A) to 3 (C). It tells the two A sections apart.
    /// </summary>
    public int LoopStep { get; private set; }

    /// <summary>True once the last section has played out. Release tails may still be sounding.</summary>
    public bool Finished { get; private set; }

    /// <summary>Position within the current section, in ticks.</summary>
    public double Tick => _tick;

    /// <summary>The scale degree of the chord under the current bar.</summary>
    public int Chord => _part.Section.Chords[Math.Min((int)(_tick / Music.TicksPerBar), _part.Section.Bars - 1)];

    /// <summary>
    /// Called on the rendering thread on the first sample of every beat, before the notes on it, with
    /// the bar and beat counted from zero within the section. It may call <see cref="Jump"/>.
    /// </summary>
    public Action<int, int>? BeatStarted { get; set; }

    /// <summary>The current volume of a layer.</summary>
    /// <param name="role">The layer.</param>
    /// <returns>From 0, silent, to 1, fully in.</returns>
    public float Gain(Role role) => _gains[(int)role];

    // For tests: a note whose release was lost would show up here.
    internal int HeldVoices => _band.HeldVoices;

    /// <summary>Changes the mixer while playing.</summary>
    public void SetMix(Mix mix, bool immediate = false)
    {
        _mix = mix;
        _band.SetMix(mix, immediate);
        _master.Set(mix.Master);
        _reverb.RoomSize = Math.Clamp(mix.RoomSize, 0, 1);
        _echo.Feedback = Math.Clamp(mix.EchoFeedback, 0, 0.9f);
    }

    /// <summary>Fades a layer towards <paramref name="gain"/> over about a quarter of a second.</summary>
    public void SetLayer(Role role, float gain, bool immediate = false)
    {
        _targets[(int)role] = gain;
        if (immediate) _gains[(int)role] = gain;
    }

    /// <summary>Moves the master low-pass filter.</summary>
    public void SetCutoff(float hertz, bool immediate = false)
    {
        _requested = hertz;
        _cutoffTarget = Math.Min(hertz, _limit);
        if (immediate) ApplyCutoff(_cutoffTarget);
    }

    /// <summary>The highest cutoff the song itself allows, for a dark or muffled mood.</summary>
    public float Limit
    {
        set
        {
            _limit = value;
            _cutoffTarget = Math.Min(_requested, value);
        }
    }

    /// <summary>Starts another song from its intro. Sounding notes are released, not cut.</summary>
    public void Play(CompiledSong song)
    {
        _song = song;
        Bpm = song.Bpm;
        _band.SetPrograms(song.Genre, _instruments);
        Finished = false;
        Enter(SectionKind.Intro);
        _nextBeat = 0;
    }

    /// <summary>
    /// Swaps in a new version of the song without losing the place. Call it from <see cref="BeatStarted"/>
    /// on the first beat of a bar.
    /// </summary>
    public void Replace(CompiledSong song)
    {
        _band.AllSoundOff();
        _band.SetPrograms(song.Genre, _instruments);
        _song = song;
        _part = song[Kind];
        _next = 0;
        while (_next < _part.Events.Length && _part.Events[_next].Tick < _tick - Slack) _next++;
    }

    /// <summary>Moves to the start of a section now. Call it from <see cref="BeatStarted"/> to stay in time.</summary>
    public void Jump(SectionKind kind)
    {
        Finished = false;
        Enter(kind);
    }

    private void Enter(SectionKind kind)
    {
        _band.AllSoundOff();
        Kind = kind;
        LoopStep = CompiledSong.StepOf(kind);
        _part = _song[kind];
        _tick = 0;
        _next = 0;
        // The beat being announced is the first of the new section.
        _nextBeat = 1;
    }

    /// <summary>Handles everything due at the current position. <see cref="Render"/> does this itself.</summary>
    public void Prepare() => Advance();

    /// <summary>How many frames can be rendered before the next beat begins.</summary>
    public int FramesToNextBeat =>
        Finished ? int.MaxValue : FramesUntil(_nextBeat * Music.TicksPerBeat);

    private double TicksPerFrame => Bpm * Music.TicksPerBeat / 60 / SampleRate;

    private int FramesUntil(double tick) => (int)Math.Max(1, Math.Ceiling((tick - _tick) / TicksPerFrame - Slack));

    /// <summary>Overwrites <paramref name="buffer"/> with interleaved stereo samples.</summary>
    public void Render(Span<float> buffer)
    {
        var done = 0;
        var frames = buffer.Length / 2;
        while (done < frames)
        {
            Advance();

            var count = Math.Min(frames - done, ChunkFrames);
            if (!Finished)
            {
                double boundary = Math.Min(_nextBeat * Music.TicksPerBeat, _part.Section.LengthTicks);
                if (_next < _part.Events.Length) boundary = Math.Min(boundary, _part.Events[_next].Tick);
                count = Math.Min(count, FramesUntil(boundary));
            }

            MixDown(buffer.Slice(done * 2, count * 2));
            if (!Finished) _tick += count * TicksPerFrame;
            done += count;
        }
    }

    // Handles everything due at the current position: section ends, beat starts, then notes.
    private void Advance()
    {
        while (!Finished)
        {
            var events = _part.Events;
            var length = _part.Section.LengthTicks;
            if (_tick >= length - Slack)
            {
                while (_next < events.Length) Dispatch(events[_next++]);
                var over = Math.Max(0, _tick - length);
                if (_song.After(Kind, LoopStep, out var nextStep) is not { } following) { Finished = true; return; }
                Kind = following;
                LoopStep = nextStep;
                _part = _song[following];
                _tick = over;
                _next = _nextBeat = 0;
                continue;
            }

            if (_tick >= _nextBeat * Music.TicksPerBeat - Slack)
            {
                // Notes ending on the beat are released before anything reacts to it.
                while (_next < events.Length && !events[_next].On && events[_next].Tick <= _tick + Slack)
                    Dispatch(events[_next++]);
                var beat = _nextBeat++;
                BeatStarted?.Invoke(beat / 4, beat % 4);
                continue;
            }

            if (_next < events.Length && events[_next].Tick <= _tick + Slack)
            {
                Dispatch(events[_next++]);
                continue;
            }
            return;
        }
    }

    private void Dispatch(in CompiledSong.Event e)
    {
        var role = (int)e.Role;
        var midi = e.Midi;
        if (e.On)
        {
            // Remember what actually sounded, so an octave change cannot strand a note.
            var pitched = e.Role is not (Role.Drums or Role.Percussion);
            _sounding[role][e.Pitch] = pitched ? Math.Clamp(e.Pitch + 12 * Octave, 0, 127) : e.Pitch;
        }
        midi.NoteNumber = _sounding[role][e.Pitch];
        _band.Send(e.Role, midi);
    }

    private void MixDown(Span<float> output)
    {
        output.Clear();
        var frames = output.Length / 2;
        var reverb = _reverbSend.AsSpan(0, output.Length);
        var echo = _echoSend.AsSpan(0, output.Length);
        reverb.Clear();
        echo.Clear();
        _band.Render(output, reverb, echo, _gains, _targets);

        _echo.DelayMs = (float)(Math.Clamp(_mix.EchoBeats, 0.125f, 2) * 60_000 / Bpm);
        _echo.Process(echo);
        _reverb.Process(reverb);
        for (var i = 0; i < output.Length; i++) output[i] += reverb[i] + echo[i];
        _master.Process(output);

        if (_cutoff != _cutoffTarget)
        {
            // Glide by ratio so the sweep sounds even.
            var next = _cutoff * MathF.Pow(_cutoffTarget / _cutoff, Math.Min(1f, frames / (0.08f * SampleRate)));
            ApplyCutoff(MathF.Abs(next - _cutoffTarget) < 5 ? _cutoffTarget : next);
        }

        for (var i = 0; i < frames; i++)
        {
            output[2 * i] = SoftClip(_leftFilter.Transform(output[2 * i]));
            output[2 * i + 1] = SoftClip(_rightFilter.Transform(output[2 * i + 1]));
        }
    }

    private void ApplyCutoff(float hertz)
    {
        _cutoff = hertz;
        _leftFilter.SetLowPassFilter(SampleRate, hertz, 0.707f);
        _rightFilter.SetLowPassFilter(SampleRate, hertz, 0.707f);
    }

    // Leaves quiet signal untouched and rounds off peaks instead of clipping them.
    private static float SoftClip(float x)
    {
        const float Knee = 0.8f;
        var size = MathF.Abs(x);
        return size <= Knee ? x : MathF.CopySign(Knee + (1 - Knee) * MathF.Tanh((size - Knee) / (1 - Knee)), x);
    }
}
