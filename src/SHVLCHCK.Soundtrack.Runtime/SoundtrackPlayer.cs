// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Collections.Concurrent;
using System.Diagnostics;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>
/// When a change takes effect: at once, or on the next beat, bar or four bar phrase.
/// </summary>
public enum Quantize
{
    /// <summary>At once.</summary>
    Immediate,

    /// <summary>On the next beat.</summary>
    Beat,

    /// <summary>On the next bar.</summary>
    Bar,

    /// <summary>On the next four bar phrase.</summary>
    Phrase,
}

/// <summary>A snapshot of playback for display. It runs ahead of what is heard by the output latency.</summary>
public sealed record PlayerStatus(
    string State, string? PendingState, bool Playing, SectionKind Section, SectionKind? PendingSection,
    int Bar, int Beat, double Position, float Intensity, IReadOnlyList<float> LayerGains, int LoopStep = 0);

/// <summary>
/// The adaptive music player a game talks to. Call its methods from the game thread and have the
/// audio output call <see cref="Render"/>; commands cross between them through a queue.
/// </summary>
public sealed class SoundtrackPlayer
{
    private const int BlockFrames = 256;
    private const int ScopeFrames = 8192;
    private const float DuckAttack = 0.05f, DuckRelease = 0.4f;

    // A song made ready on the game thread, so the audio thread has nothing to build.
    private sealed class Cue(SongRenderer music, SongRenderer stinger, CompiledSong[][] stingers, IReadOnlyDictionary<StingerKind, StingerDefinition> definitions)
    {
        public SongRenderer Music { get; } = music;
        public SongRenderer Stinger { get; } = stinger;
        public CompiledSong[][] Stingers { get; set; } = stingers;
        public IReadOnlyDictionary<StingerKind, StingerDefinition> Definitions { get; set; } = definitions;
    }

    private abstract record Command;
    private sealed record PlayCommand(Cue Cue, Quantize When, float FadeSeconds) : Command;
    private sealed record StopCommand : Command;
    private sealed record EndCommand(Quantize When) : Command;
    private sealed record SectionCommand(SectionKind Section, Quantize When) : Command;
    private sealed record StateCommand(GameState State, Quantize When) : Command;
    private sealed record StingerCommand(StingerKind Kind, Quantize When, int? Version) : Command;
    private sealed record DuckCommand(float Level, float Seconds) : Command;
    private sealed record IntensityCommand(float Value) : Command;
    private sealed record TempoCommand(double Bpm) : Command;
    private sealed record OctaveCommand(int Octaves) : Command;
    private sealed record MixCommand(Mix Mix) : Command;
    private sealed record ReviseCommand(CompiledSong Song, CompiledSong[][] Stingers, float Cutoff, Quantize When,
        IReadOnlyDictionary<StingerKind, StingerDefinition> Definitions)
        : Command;

    private readonly ConcurrentQueue<Command> _commands = new();
    private readonly ConcurrentQueue<(long Due, MusicEvent Event)> _events = new();
    private readonly bool[] _on = new bool[Enum.GetValues<Role>().Length];
    private readonly float[] _music = new float[BlockFrames * 2];
    private readonly float[] _extra = new float[BlockFrames * 2];

    // Only the game thread updates the latest requested definitions; each queued cue retains its own copy.
    private IReadOnlyDictionary<StingerKind, StingerDefinition> _requestedStingers = Stingers.Defaults;
    private volatile Cue? _cue;
    private Cue? _outgoing;
    private float _fade, _fadeStep;
    private PlayCommand? _nextCue;
    private SectionCommand? _nextSection;
    private StateCommand? _nextState;
    private StingerCommand? _nextStinger;
    private readonly StingerPicker _picker = new();
    private ReviseCommand? _nextRevision;
    private bool _stinging;
    private volatile GameState _state;
    private float _intensity;
    private int _octave;

    private float _duck = 1, _duckLevel = 1;
    private int _duckFrames;
    private long _blockStart;
    private int _offset;
    private bool _endedSent;

    /// <summary>Creates a player that is not yet playing.</summary>
    /// <param name="initialState">The state to start in, or null for <see cref="GameState.Exploration"/>.</param>
    public SoundtrackPlayer(GameState? initialState = null)
    {
        _state = initialState ?? GameState.Exploration;
        _intensity = _state.Intensity;
    }

    /// <summary>
    /// How long after rendering a sound is heard. Events are held back by this much.
    /// </summary>
    public TimeSpan OutputLatency { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Raised by <see cref="Update"/> on the game thread, as the sound it describes is heard.</summary>
    public event Action<MusicEvent>? Event;

    /// <summary>Read from any thread. Values may be from neighbouring audio blocks.</summary>
    public PlayerStatus Status
    {
        get
        {
            var music = _cue?.Music;
            var tick = music?.Tick ?? 0;
            return new PlayerStatus(
                _state.Name, _nextState?.State.Name, music is { Finished: false },
                music?.Kind ?? SectionKind.Intro, _nextSection?.Section,
                (int)(tick / Music.TicksPerBar) + 1, (int)(tick % Music.TicksPerBar / Music.TicksPerBeat) + 1,
                tick, _intensity,
                [.. Enum.GetValues<Role>().Select(role => music?.Gain(role) ?? 0)], music?.LoopStep ?? 0);
        }
    }

    /// <summary>
    /// Starts a song from its intro. If one is playing, the new one comes in at the next
    /// <paramref name="when"/> boundary and the two cross over.
    /// </summary>
    public void Play(Song song, Quantize when = Quantize.Bar, double fadeSeconds = 2, double? bpm = null,
        Sound? sound = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        sound ??= Sound.Default;
        var compiled = new CompiledSong(song);
        var music = new SongRenderer(compiled, sound);
        if (bpm is { } tempo) music.Bpm = tempo;

        _requestedStingers = sound.StingerDefinitions ?? Stingers.Defaults;
        var stingers = WriteStingers(song, compiled.Genre, _requestedStingers);

        var cue = new Cue(music, new SongRenderer(stingers[0][0], sound), stingers, _requestedStingers);
        _commands.Enqueue(new PlayCommand(cue, when, (float)Math.Max(0.01, fadeSeconds)));
    }

    /// <summary>
    /// Swaps in a changed version of the playing song, keeping the place in it. Use <see cref="Play"/>
    /// for a different theme or other instruments.
    /// </summary>
    /// <param name="song">The updated song.</param>
    /// <param name="when">When to apply the revision.</param>
    /// <param name="cutoff">The revised arrangement's filter cutoff in hertz.</param>
    /// <param name="definitions">Replacement cues, or null to retain the current definitions.</param>
    public void Revise(Song song, Quantize when = Quantize.Bar, float cutoff = SongRenderer.OpenCutoff,
        IReadOnlyDictionary<StingerKind, StingerDefinition>? definitions = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        var compiled = new CompiledSong(song);
        _requestedStingers = definitions ?? _requestedStingers;
        _commands.Enqueue(new ReviseCommand(compiled, WriteStingers(song, compiled.Genre, _requestedStingers), cutoff, when, _requestedStingers));
    }

    // Every version of every stinger on every chord, so whichever chord is sounding is ready.
    // Row (kind * Versions + version) holds one chord per entry.
    private static CompiledSong[][] WriteStingers(Song song, Genre genre, IReadOnlyDictionary<StingerKind, StingerDefinition> definitions) =>
    [.. Enum.GetValues<StingerKind>().SelectMany(kind => Enumerable.Range(0, Stingers.Versions).Select(version =>
        Enumerable.Range(0, 7).Select(chord =>
            CompiledSong.Once(Stingers.Write(kind, song.Tonic, song.Mode, chord, definitions, version), song.Bpm, genre)).ToArray()))];

    /// <summary>Stops at once.</summary>
    public void Stop() => _commands.Enqueue(new StopCommand());

    /// <summary>Plays the outro, then stops.</summary>
    public void End(Quantize when = Quantize.Bar) => _commands.Enqueue(new EndCommand(when));

    /// <summary>Jumps to a section.</summary>
    public void GoTo(SectionKind section, Quantize when = Quantize.Phrase) =>
        _commands.Enqueue(new SectionCommand(section, when));

    /// <summary>Changes the game state, by default on the next bar.</summary>
    public void SetState(GameState state, Quantize when = Quantize.Bar)
    {
        ArgumentNullException.ThrowIfNull(state);
        _commands.Enqueue(new StateCommand(state, when));
    }

    /// <summary>
    /// Plays a short cue over the music, in its key and tempo, and dips the music under it. Every cue has
    /// <see cref="Stingers.Versions"/> versions; unless one is asked for, one is chosen that is not the one played last.
    /// </summary>
    /// <param name="kind">Which cue.</param>
    /// <param name="when">When to start it.</param>
    /// <param name="version">The version, from 0 to <see cref="Stingers.Versions"/> - 1, or null to choose one.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="version"/> is not a version.</exception>
    public void Stinger(StingerKind kind, Quantize when = Quantize.Beat, int? version = null)
    {
        if (version is { } v)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v, nameof(version));
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(v, Stingers.Versions, nameof(version));
        }
        _commands.Enqueue(new StingerCommand(kind, when, version));
    }

    /// <summary>Lowers the music for a while, for dialogue or an important sound.</summary>
    public void Duck(float level = 0.3f, double seconds = 2) =>
        _commands.Enqueue(new DuckCommand(Math.Clamp(level, 0, 1), (float)Math.Max(0, seconds)));

    /// <summary>Overrides the state's intensity (0 to 1) until the next state change.</summary>
    public void SetIntensity(float value) => _commands.Enqueue(new IntensityCommand(Math.Clamp(value, 0, 1)));

    /// <summary>Changes the tempo of the playing song.</summary>
    public void SetTempo(double bpm) => _commands.Enqueue(new TempoCommand(Math.Clamp(bpm, 40, 240)));

    /// <summary>Shifts the playing song up or down by octaves.</summary>
    /// <param name="octaves">From -2 to 2.</param>
    public void SetOctave(int octaves) => _commands.Enqueue(new OctaveCommand(Math.Clamp(octaves, -2, 2)));

    /// <summary>Changes the mixer of the playing song. A new <see cref="Play"/> brings its own.</summary>
    public void SetMix(Mix mix)
    {
        ArgumentNullException.ThrowIfNull(mix);
        _commands.Enqueue(new MixCommand(mix));
    }

    /// <summary>Call once per game frame to receive events.</summary>
    public void Update()
    {
        var now = Stopwatch.GetTimestamp();
        while (_events.TryPeek(out var next) && next.Due <= now && _events.TryDequeue(out var due))
            Event?.Invoke(due.Event);
    }

    // The latest output, kept for a display to draw. The audio thread writes it and the game thread reads it.
    private readonly float[] _scope = new float[ScopeFrames];
    private int _scopeAt;

    /// <summary>
    /// Copies the latest sound that was rendered, as one value per frame (left and right averaged), oldest first.
    /// It may be a few milliseconds ahead of what is heard. Any thread.
    /// </summary>
    /// <param name="destination">Where to put the samples; at most 8,192 are kept.</param>
    public void CopyRecent(Span<float> destination)
    {
        var count = Math.Min(destination.Length, ScopeFrames);
        var start = (Volatile.Read(ref _scopeAt) - count) & (ScopeFrames - 1);
        destination[..(destination.Length - count)].Clear();
        for (var i = 0; i < count; i++) destination[destination.Length - count + i] = _scope[(start + i) & (ScopeFrames - 1)];
    }

    private void Record(ReadOnlySpan<float> buffer)
    {
        var at = _scopeAt;
        for (var i = 0; i + 1 < buffer.Length; i += 2)
        {
            _scope[at] = (buffer[i] + buffer[i + 1]) * 0.5f;
            at = (at + 1) & (ScopeFrames - 1);
        }
        Volatile.Write(ref _scopeAt, at);
    }

    /// <summary>Overwrites <paramref name="buffer"/> with 48 kHz interleaved stereo. Audio thread only.</summary>
    public void Render(Span<float> buffer)
    {
        _blockStart = Stopwatch.GetTimestamp();
        while (_commands.TryDequeue(out var command)) Apply(command);

        var frames = buffer.Length / 2;
        for (_offset = 0; _offset < frames;)
        {
            var count = RenderSlice(buffer[(_offset * 2)..], frames - _offset);
            _offset += count;
        }
        Record(buffer);
    }

    // Renders up to the next beat at most, so that changes land on exact samples.
    private int RenderSlice(Span<float> output, int frames)
    {
        var count = Math.Min(frames, BlockFrames);
        if (_cue is not { } cue)
        {
            output[..(count * 2)].Clear();
            return count;
        }

        cue.Music.Prepare(); // may raise a beat, which applies whatever was waiting for it
        if (_cue != cue)
        {
            cue = _cue!;
            cue.Music.Prepare();
        }

        if (cue.Music.Finished)
        {
            // There are no more beats to wait for.
            ApplyWaiting(cue, 0, 0, anyTime: true);
            if (!_endedSent) { Raise(MusicEventKind.Ended, "", 0, 0); _endedSent = true; }
            cue = _cue!;
        }

        count = Math.Min(count, cue.Music.FramesToNextBeat);
        var music = _music.AsSpan(0, count * 2);
        cue.Music.Render(music);
        CrossFade(music);
        ApplyDuck(music);
        if (_stinging) AddStinger(cue, music);
        music.CopyTo(output);
        return count;
    }

    private void CrossFade(Span<float> music)
    {
        if (_outgoing is null) return;
        var old = _extra.AsSpan(0, music.Length);
        _outgoing.Music.Render(old);
        for (var i = 0; i < music.Length; i += 2)
        {
            _fade = Math.Min(1, _fade + _fadeStep);
            // Equal power, so the loudness holds steady through the change.
            var (fadeIn, fadeOut) = MathF.SinCos(_fade * MathF.PI / 2);
            music[i] = music[i] * fadeIn + old[i] * fadeOut;
            music[i + 1] = music[i + 1] * fadeIn + old[i + 1] * fadeOut;
        }
        if (_fade >= 1) _outgoing = null;
    }

    private void ApplyDuck(Span<float> music)
    {
        for (var i = 0; i < music.Length; i += 2)
        {
            var target = _duckFrames > 0 ? _duckLevel : 1;
            if (_duckFrames > 0) _duckFrames--;
            var seconds = target < _duck ? DuckAttack : DuckRelease;
            var step = 1f / (seconds * SongRenderer.SampleRate);
            _duck += Math.Clamp(target - _duck, -step, step);
            music[i] *= _duck;
            music[i + 1] *= _duck;
        }
    }

    private void AddStinger(Cue cue, Span<float> music)
    {
        var extra = _extra.AsSpan(0, music.Length);
        cue.Stinger.Render(extra);
        var peak = 0f;
        for (var i = 0; i < music.Length; i++)
        {
            peak = Math.Max(peak, Math.Abs(extra[i]));
            music[i] = Math.Clamp(music[i] + extra[i], -1, 1);
        }
        if (cue.Stinger.Finished && peak < 1e-4f) _stinging = false;
    }

    private void Apply(Command command)
    {
        var idle = _cue is null || _cue.Music.Finished;
        switch (command)
        {
            case PlayCommand play when idle || play.When == Quantize.Immediate:
                Start(play);
                break;
            case PlayCommand play:
                _nextCue = play;
                break;
            case StopCommand:
                _cue = _outgoing = null;
                _nextCue = null;
                _nextRevision = null;
                _nextSection = null;
                _nextStinger = null;
                _stinging = false;
                break;
            case ReviseCommand revision when _nextCue is { } pending:
                // Not started yet, so there is no place to keep.
                pending.Cue.Music.Play(revision.Song);
                pending.Cue.Music.Limit = revision.Cutoff;
                pending.Cue.Stingers = revision.Stingers;
                pending.Cue.Definitions = revision.Definitions;
                break;
            case ReviseCommand revision when _cue is not null:
                if (idle || revision.When == Quantize.Immediate) Revised(_cue, revision);
                else _nextRevision = revision;
                break;
            case EndCommand end:
                Apply(new SectionCommand(SectionKind.Outro, end.When));
                break;
            case SectionCommand section when !idle:
                if (section.When == Quantize.Immediate) Jump(section.Section);
                else _nextSection = section;
                break;
            case StateCommand change when idle || change.When == Quantize.Immediate:
                Enter(change.State, immediate: _cue is null);
                break;
            case StateCommand change:
                _nextState = change;
                break;
            case StingerCommand stinger when _cue is not null:
                if (idle || stinger.When == Quantize.Immediate) Sting(_cue, stinger.Kind, stinger.Version);
                else _nextStinger = stinger;
                break;
            case DuckCommand duck:
                _duckLevel = duck.Level;
                _duckFrames = (int)(duck.Seconds * SongRenderer.SampleRate);
                break;
            case IntensityCommand intensity:
                _intensity = intensity.Value;
                UpdateLayers(immediate: false);
                break;
            case TempoCommand tempo when _cue is not null:
                if (_nextCue is { } waiting) waiting.Cue.Music.Bpm = tempo.Bpm;
                else _cue.Music.Bpm = tempo.Bpm;
                break;
            case MixCommand change when _cue is not null:
                var target = _nextCue?.Cue ?? _cue;
                target.Music.SetMix(change.Mix);
                target.Stinger.SetMix(change.Mix);
                break;
            case OctaveCommand octave:
                _octave = octave.Octaves;
                if (_cue is not null) _cue.Music.Octave = _octave;
                break;
        }
    }

    private void Start(PlayCommand play)
    {
        var previous = _cue;
        var cue = play.Cue;
        _cue = cue;
        _nextCue = null;
        _nextRevision = null;
        _nextSection = null;
        _stinging = false;
        _endedSent = false;

        cue.Music.Octave = _octave;
        cue.Music.BeatStarted = (bar, beat) => OnBeat(cue, bar, beat);
        if (_nextState is { } state) Enter(state.State, immediate: false);
        UpdateLayers(immediate: true);
        cue.Music.SetCutoff(_state.Cutoff, immediate: true);

        if (previous is { Music.Finished: false })
        {
            previous.Music.BeatStarted = null;
            _outgoing = previous;
            _fade = 0;
            _fadeStep = 1f / (play.FadeSeconds * SongRenderer.SampleRate);
        }
        else _outgoing = null;
    }

    private static bool Due(Quantize when, int bar, int beat) => when switch
    {
        Quantize.Bar => beat == 0,
        Quantize.Phrase => beat == 0 && bar % 4 == 0,
        _ => true,
    };

    private void OnBeat(Cue cue, int bar, int beat)
    {
        var kind = cue.Music.Kind;
        ApplyWaiting(cue, bar, beat, anyTime: false);
        if (_cue != cue) return; // a new song has taken over

        // A jump restarts the count.
        if (cue.Music.Tick == 0) (bar, beat) = (0, 0);
        if (bar == 0 && beat == 0 || cue.Music.Kind != kind)
            Raise(MusicEventKind.Section, cue.Music.Kind.ToString(), 1, 1);
        Raise(MusicEventKind.Beat, "", bar + 1, beat + 1);
    }

    private void ApplyWaiting(Cue cue, int bar, int beat, bool anyTime)
    {
        if (_nextCue is { } play && (anyTime || Due(play.When, bar, beat)))
        {
            Start(play);
            return;
        }
        // The end of a section is also the start of the next phrase, so sections of any length work.
        if (_nextSection is { } section && (anyTime || Due(section.When, bar, beat))) Jump(section.Section);
        if (_nextRevision is { } revision && (anyTime || Due(revision.When, bar, beat))) Revised(cue, revision);
        if (_nextState is { } state && (anyTime || Due(state.When, bar, beat))) Enter(state.State, immediate: false);
        if (_nextStinger is { } stinger && (anyTime || Due(stinger.When, bar, beat))) Sting(cue, stinger.Kind, stinger.Version);
    }

    private void Jump(SectionKind section)
    {
        _nextSection = null;
        _cue?.Music.Jump(section);
    }

    private void Revised(Cue cue, ReviseCommand revision)
    {
        _nextRevision = null;
        cue.Music.Replace(revision.Song);
        cue.Music.Limit = revision.Cutoff;
        cue.Stingers = revision.Stingers;
        cue.Definitions = revision.Definitions;
    }

    private void Sting(Cue cue, StingerKind kind, int? requested)
    {
        _nextStinger = null;
        var count = Stingers.VersionsOf(kind, cue.Definitions);
        var version = requested is { } asked ? asked % count : _picker.Next(kind.ToString(), count);
        _picker.Played(kind.ToString(), version);
        cue.Stinger.Play(cue.Stingers[(int)kind * Stingers.Versions + version][cue.Music.Chord]);
        cue.Stinger.Bpm = cue.Music.Bpm;
        _stinging = true;

        var bars = Stingers.Bars(kind, cue.Definitions, version);
        _duckLevel = 0.35f;
        _duckFrames = (int)(bars * 4 * 60 / cue.Music.Bpm * SongRenderer.SampleRate);
        Raise(MusicEventKind.Stinger, kind.ToString(), 0, 0, version);
    }

    private void Enter(GameState state, bool immediate)
    {
        _state = state;
        _nextState = null;
        _intensity = state.Intensity;
        UpdateLayers(immediate);
        _cue?.Music.SetCutoff(state.Cutoff, immediate);
        Raise(MusicEventKind.State, state.Name, 0, 0);
    }

    private void UpdateLayers(bool immediate)
    {
        for (var i = 0; i < _on.Length; i++)
        {
            var role = (Role)i;
            _on[i] = _state.Plays(role, _intensity, _on[i] && !immediate);
            _cue?.Music.SetLayer(role, _on[i] ? 1 : 0, immediate);
        }
    }

    private void Raise(MusicEventKind kind, string name, int bar, int beat, int version = 0)
    {
        var delay = OutputLatency.TotalSeconds + (double)_offset / SongRenderer.SampleRate;
        // Nobody may be calling Update, so the queue is kept short.
        if (_events.Count > 256) _events.TryDequeue(out _);
        _events.Enqueue((_blockStart + (long)(delay * Stopwatch.Frequency), new MusicEvent(kind, name, bar, beat, version)));
    }
}
