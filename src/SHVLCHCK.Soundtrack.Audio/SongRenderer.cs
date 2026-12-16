using NAudio.Dsp;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// The section sequencer and mixer: plays the intro once, then the loop, on the exact sample,
/// with one layer per <see cref="Role"/>. Live playback and export both use it.
/// It is not thread-safe; only the thread that renders may change it.
/// </summary>
public sealed class SongRenderer
{
    public const int SampleRate = 48_000;
    public const float OpenCutoff = 16_000;

    private static readonly int RoleCount = Enum.GetValues<Role>().Length;
    private const int ChunkFrames = 64;
    private const double Slack = 1e-6;

    private readonly ChipInstrument[] _instruments;
    private readonly float[] _gains, _targets;
    private readonly int[][] _sounding;
    private readonly float[] _scratch = new float[ChunkFrames * 2];
    private readonly BiQuadFilter _leftFilter = BiQuadFilter.LowPassFilter(SampleRate, OpenCutoff, 0.707f);
    private readonly BiQuadFilter _rightFilter = BiQuadFilter.LowPassFilter(SampleRate, OpenCutoff, 0.707f);

    private CompiledSong _song;
    private CompiledSong.Event[] _events;
    private int _next;
    private int _nextBar;
    private double _tick;
    private float _cutoff = OpenCutoff, _cutoffTarget = OpenCutoff;

    public SongRenderer(CompiledSong song)
    {
        _instruments = [.. Enum.GetValues<Role>().Select(r => new ChipInstrument(r, SampleRate))];
        _gains = new float[RoleCount];
        _targets = new float[RoleCount];
        _sounding = [.. Enumerable.Range(0, RoleCount).Select(_ => new int[128])];
        Array.Fill(_gains, 1f);
        Array.Fill(_targets, 1f);
        _song = song;
        _events = song.Intro;
        Bpm = song.Song.Bpm;
        InIntro = true;
    }

    public double Bpm { get; set; }

    /// <summary>Added to pitched parts, in octaves. Applies to notes that start afterwards.</summary>
    public int Octave { get; set; }

    public bool InIntro { get; private set; }

    /// <summary>Position within the current section, in ticks.</summary>
    public double Tick => _tick;

    /// <summary>
    /// Called on the rendering thread on the first sample of every bar, before that bar's notes.
    /// </summary>
    public Action? BarStarted { get; set; }

    public float Gain(Role role) => _gains[(int)role];

    // For tests: a note whose release was lost would show up here.
    internal int HeldVoices => _instruments.Sum(i => i.HeldVoices);

    /// <summary>Fades a layer towards <paramref name="gain"/> over about a quarter of a second.</summary>
    public void SetLayer(Role role, float gain, bool immediate = false)
    {
        _targets[(int)role] = gain;
        if (immediate) _gains[(int)role] = gain;
    }

    /// <summary>Moves the master low-pass filter.</summary>
    public void SetCutoff(float hertz, bool immediate = false)
    {
        _cutoffTarget = hertz;
        if (immediate) ApplyCutoff(hertz);
    }

    /// <summary>Starts another song from its intro. Sounding notes are released, not cut.</summary>
    public void Play(CompiledSong song)
    {
        foreach (var instrument in _instruments) instrument.AllSoundOff();
        _song = song;
        _events = song.Intro;
        Bpm = song.Song.Bpm;
        InIntro = true;
        _tick = 0;
        _next = _nextBar = 0;
    }

    /// <summary>Skips the intro. Call it before the first render.</summary>
    public void StartAtLoop()
    {
        _events = _song.Loop;
        InIntro = false;
    }

    /// <summary>Overwrites <paramref name="buffer"/> with interleaved stereo samples.</summary>
    public void Render(Span<float> buffer)
    {
        var done = 0;
        var frames = buffer.Length / 2;
        while (done < frames)
        {
            Advance();

            var ticksPerFrame = Bpm * Music.TicksPerBeat / 60 / SampleRate;
            double boundary = Math.Min(_nextBar * Music.TicksPerBar, Current.LengthTicks);
            if (_next < _events.Length) boundary = Math.Min(boundary, _events[_next].Tick);

            var until = (int)Math.Max(1, Math.Ceiling((boundary - _tick) / ticksPerFrame - Slack));
            var count = Math.Min(Math.Min(until, frames - done), ChunkFrames);
            Mix(buffer.Slice(done * 2, count * 2));
            _tick += count * ticksPerFrame;
            done += count;
        }
    }

    private Section Current => InIntro ? _song.Song.Intro : _song.Song.Loop;

    // Handles everything due at the current position: section ends, bar starts, then notes.
    private void Advance()
    {
        while (true)
        {
            var length = Current.LengthTicks;
            if (_tick >= length - Slack)
            {
                while (_next < _events.Length) Dispatch(_events[_next++]);
                _tick = Math.Max(0, _tick - length);
                _events = _song.Loop;
                InIntro = false;
                _next = _nextBar = 0;
                continue;
            }

            if (_tick >= _nextBar * Music.TicksPerBar - Slack)
            {
                // Notes ending on the bar line are released before anything reacts to the new bar.
                while (_next < _events.Length && !_events[_next].On && _events[_next].Tick <= _tick + Slack)
                    Dispatch(_events[_next++]);
                _nextBar++;
                BarStarted?.Invoke();
                continue;
            }

            if (_next < _events.Length && _events[_next].Tick <= _tick + Slack)
            {
                Dispatch(_events[_next++]);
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
        _instruments[role].ProcessMidiEvent(midi);
    }

    private void Mix(Span<float> output)
    {
        output.Clear();
        var frames = output.Length / 2;
        var scratch = _scratch.AsSpan(0, output.Length);
        const float FadePerFrame = 1f / (0.25f * SampleRate);

        for (var role = 0; role < _instruments.Length; role++)
        {
            _instruments[role].Read(scratch);
            var gain = _gains[role];
            var target = _targets[role];
            for (var i = 0; i < frames; i++)
            {
                gain += Math.Clamp(target - gain, -FadePerFrame, FadePerFrame);
                output[2 * i] += scratch[2 * i] * gain;
                output[2 * i + 1] += scratch[2 * i + 1] * gain;
            }
            _gains[role] = gain;
        }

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
