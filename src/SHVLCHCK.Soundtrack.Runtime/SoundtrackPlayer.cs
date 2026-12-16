using System.Collections.Concurrent;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>When a state change takes effect.</summary>
public enum Quantize { Immediate, Bar }

/// <summary>A snapshot of playback for display. It runs ahead of what is heard by the output latency.</summary>
public sealed record PlayerStatus(
    string State, string? PendingState, bool Playing, bool InIntro, int Bar, int Beat, float Intensity,
    IReadOnlyList<float> LayerGains);

/// <summary>
/// The adaptive music player a game talks to. Call its methods from the game thread and have the
/// audio output call <see cref="Render"/>; commands cross between them through a queue.
/// </summary>
public sealed class SoundtrackPlayer
{
    private abstract record Command;
    private sealed record PlayCommand(CompiledSong Song) : Command;
    private sealed record StopCommand : Command;
    private sealed record StateCommand(GameState State, Quantize When) : Command;
    private sealed record IntensityCommand(float Value) : Command;
    private sealed record TempoCommand(double Bpm) : Command;
    private sealed record OctaveCommand(int Octaves) : Command;

    private readonly ConcurrentQueue<Command> _commands = new();
    private readonly bool[] _on = new bool[Enum.GetValues<Role>().Length];
    private volatile SongRenderer? _renderer;
    private volatile GameState _state;
    private volatile GameState? _pending;
    private float _intensity;
    private int _octave;

    public SoundtrackPlayer(GameState? initialState = null)
    {
        _state = initialState ?? GameState.Exploration;
        _intensity = _state.Intensity;
    }

    /// <summary>Read from any thread. Values may be from neighbouring audio blocks.</summary>
    public PlayerStatus Status
    {
        get
        {
            var r = _renderer;
            var tick = r?.Tick ?? 0;
            return new PlayerStatus(
                _state.Name, _pending?.Name, r is not null, r?.InIntro ?? false,
                (int)(tick / Music.TicksPerBar) + 1, (int)(tick % Music.TicksPerBar / Music.TicksPerBeat) + 1,
                _intensity,
                [.. Enum.GetValues<Role>().Select(role => r?.Gain(role) ?? 0)]);
        }
    }

    /// <summary>Starts a song from its intro.</summary>
    public void Play(Song song) => _commands.Enqueue(new PlayCommand(new CompiledSong(song)));

    public void Stop() => _commands.Enqueue(new StopCommand());

    /// <summary>Changes the game state, by default on the next bar.</summary>
    public void SetState(GameState state, Quantize when = Quantize.Bar) =>
        _commands.Enqueue(new StateCommand(state, when));

    /// <summary>Overrides the state's intensity (0 to 1) until the next state change.</summary>
    public void SetIntensity(float value) => _commands.Enqueue(new IntensityCommand(Math.Clamp(value, 0, 1)));

    /// <summary>Changes the tempo of the playing song.</summary>
    public void SetTempo(double bpm) => _commands.Enqueue(new TempoCommand(Math.Clamp(bpm, 40, 240)));

    public void SetOctave(int octaves) => _commands.Enqueue(new OctaveCommand(Math.Clamp(octaves, -2, 2)));

    /// <summary>Overwrites <paramref name="buffer"/> with 48 kHz interleaved stereo. Audio thread only.</summary>
    public void Render(Span<float> buffer)
    {
        while (_commands.TryDequeue(out var command)) Apply(command);
        if (_renderer is { } renderer) renderer.Render(buffer);
        else buffer.Clear();
    }

    private void Apply(Command command)
    {
        switch (command)
        {
            case PlayCommand play when _renderer is null:
                _renderer = new SongRenderer(play.Song) { BarStarted = OnBar, Octave = _octave };
                Enter(_pending ?? _state, immediate: true);
                break;
            case PlayCommand play:
                _renderer.Play(play.Song);
                break;
            case StopCommand:
                _renderer = null;
                break;
            case StateCommand change when change.When == Quantize.Immediate || _renderer is null:
                Enter(change.State, immediate: _renderer is null);
                break;
            case StateCommand change:
                _pending = change.State;
                break;
            case IntensityCommand intensity:
                _intensity = intensity.Value;
                UpdateLayers(immediate: false);
                break;
            case TempoCommand tempo when _renderer is not null:
                _renderer.Bpm = tempo.Bpm;
                break;
            case OctaveCommand octave:
                _octave = octave.Octaves;
                if (_renderer is not null) _renderer.Octave = _octave;
                break;
        }
    }

    private void OnBar()
    {
        if (_pending is { } pending) Enter(pending, immediate: false);
    }

    private void Enter(GameState state, bool immediate)
    {
        _state = state;
        _pending = null;
        _intensity = state.Intensity;
        UpdateLayers(immediate);
        _renderer?.SetCutoff(state.Cutoff, immediate);
    }

    private void UpdateLayers(bool immediate)
    {
        for (var i = 0; i < _on.Length; i++)
        {
            var role = (Role)i;
            _on[i] = _state.Plays(role, _intensity, _on[i] && !immediate);
            _renderer?.SetLayer(role, _on[i] ? 1 : 0, immediate);
        }
    }
}
