// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;
using NAudio.Dsp;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>
/// Plays the pre-rendered stems of a game pack, for machines that cannot spare the time to synthesise.
/// States and intensity fade layers as <see cref="SoundtrackPlayer"/> does; tempo, key and notes are
/// fixed. Needs WAV stems.
/// </summary>
public sealed class StemPlayer
{
    private sealed record Change(GameState State, bool OnBar);

    private readonly short[]?[] _stems = new short[Enum.GetValues<Role>().Length][];
    private readonly float[] _gains, _targets;
    private readonly BiQuadFilter _left = BiQuadFilter.LowPassFilter(SongRenderer.SampleRate, SongRenderer.OpenCutoff, 0.707f);
    private readonly BiQuadFilter _right = BiQuadFilter.LowPassFilter(SongRenderer.SampleRate, SongRenderer.OpenCutoff, 0.707f);
    private readonly int _frames, _loopStart, _loopEnd;
    private readonly double _barFrames;
    private readonly PackManifest _manifest;

    private readonly short[]? _break;
    private readonly int _breakFrames;

    private volatile Change? _pending;
    private volatile BreakRequest? _breakPending;
    private int _position;
    private int _breakAt = -1;
    private float _stemLevel = 1;

    private sealed record BreakRequest(bool OnBar);

    private StemPlayer(PackManifest manifest, string pack, GameState state)
    {
        _manifest = manifest;
        state = Resolve(state);
        foreach (var (name, file) in manifest.Stems)
            if (Enum.TryParse<Role>(name, out var role))
                _stems[(int)role] = ReadWav(PackManifest.ReadFile(pack, file), file);

        var lengths = _stems.OfType<short[]>().Select(s => s.Length / 2).ToList();
        if (lengths.Count == 0) throw new InvalidDataException("The pack has no stems.");
        _frames = lengths.Min();
        (_loopStart, _loopEnd) = (manifest.LoopStart, Math.Min(manifest.LoopEnd, _frames));
        if (_loopStart >= _loopEnd) throw new InvalidDataException("The stems are shorter than the loop.");
        _barFrames = 4 * 60.0 / manifest.Bpm * manifest.SampleRate;
        if (manifest.Break is { } breakFile && manifest.BreakFrames > 0)
        {
            _break = ReadWav(PackManifest.ReadFile(pack, breakFile), breakFile);
            _breakFrames = Math.Min(manifest.BreakFrames, _break.Length / 2);
        }

        _gains = new float[_stems.Length];
        _targets = new float[_stems.Length];
        State = state;
        Aim(state);
        _targets.CopyTo(_gains, 0);
        ApplyFilter(state.Cutoff);
    }

    /// <summary>Reads a pack into memory.</summary>
    /// <param name="pack">The pack folder, or a <c>.sndtrk</c> file.</param>
    /// <param name="initialState">The state to start in, or null for exploration.</param>
    /// <exception cref="InvalidDataException">The pack cannot be played from stems.</exception>
    public static StemPlayer Load(string pack, GameState? initialState = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pack);
        var manifest = PackManifest.Load(pack);
        if (manifest.SampleRate != SongRenderer.SampleRate)
            throw new InvalidDataException($"Stems must be {SongRenderer.SampleRate} Hz.");
        return new StemPlayer(manifest, pack, initialState ?? GameState.Exploration);
    }

    /// <summary>The state in effect, which a requested change replaces once it takes hold.</summary>
    public GameState State { get; private set; }

    /// <summary>Changes state, at once or on the next bar.</summary>
    public void SetState(GameState state, bool onBar = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        _pending = new Change(Resolve(state), onBar);
    }

    /// <summary>Changes to a state by name, using the settings saved in the pack.</summary>
    /// <param name="name">The state name.</param>
    /// <param name="onBar">Whether to wait for the next bar.</param>
    public void SetStateByName(string name, bool onBar = true)
    {
        var settings = (_manifest.StateSettings ?? StateSettings.Defaults).FirstOrDefault(s => s.Name == name)
            ?? throw new InvalidDataException($"No state named {name}.");
        SetState(new GameState(settings.Name, settings.Intensity, settings.Cutoff, settings.Muted), onBar);
    }

    /// <summary>True if the pack has a break. Packs exported before the break existed do not.</summary>
    public bool HasBreak => _break is not null;

    /// <summary>
    /// Plays the four bar break: the loop stops, the break plays, and the music returns to the start of A.
    /// The break has its own layers, so the game state does not change what it sounds like.
    /// </summary>
    /// <param name="onBar">Whether to wait for the next bar.</param>
    /// <returns>False if the pack has no break, in which case nothing happens.</returns>
    public bool PlayBreak(bool onBar = true)
    {
        if (_break is null) return false;
        _breakPending = new BreakRequest(onBar);
        return true;
    }

    private GameState Resolve(GameState state)
    {
        var saved = _manifest.StateSettings?.FirstOrDefault(s => s.Name == state.Name);
        return saved is null
            ? (_manifest.LayerSettings is null ? state : state with { Thresholds = _manifest.LayerSettings })
            : new GameState(saved.Name, saved.Intensity, saved.Cutoff, saved.Muted, _manifest.LayerSettings);
    }

    /// <summary>Overwrites <paramref name="buffer"/> with 48 kHz interleaved stereo. Audio thread only.</summary>
    public void Render(Span<float> buffer)
    {
        const float FadePerFrame = 1f / (0.25f * SongRenderer.SampleRate);
        const float BreakFade = 1f / (0.01f * SongRenderer.SampleRate);
        for (var i = 0; i < buffer.Length; i += 2)
        {
            if (_pending is { } change && (!change.OnBar || _position % _barFrames < 1))
            {
                _pending = null;
                State = change.State;
                Aim(change.State);
                ApplyFilter(change.State.Cutoff);
            }

            if (_breakPending is { } request && _break is not null && _breakAt < 0
                && (!request.OnBar || _position % _barFrames < 1))
            {
                _breakPending = null;
                _breakAt = 0;
            }

            // The loop is paused for the break, after a few milliseconds of fade so the cut does not click.
            var inBreak = _breakAt >= 0 && _breakAt < _breakFrames;
            if (_breakAt == _breakFrames) _position = _loopStart;
            _stemLevel += Math.Clamp((inBreak ? 0 : 1) - _stemLevel, -BreakFade, BreakFade);

            float left = 0, right = 0;
            if (!inBreak || _stemLevel > 0)
            {
                for (var role = 0; role < _stems.Length; role++)
                {
                    if (_stems[role] is not { } stem) continue;
                    var gain = _gains[role] += Math.Clamp(_targets[role] - _gains[role], -FadePerFrame, FadePerFrame);
                    left += stem[_position * 2] / 32768f * gain * _stemLevel;
                    right += stem[_position * 2 + 1] / 32768f * gain * _stemLevel;
                }
                if (++_position >= _loopEnd) _position = _loopStart;
            }

            if (_break is not null && _breakAt >= 0)
            {
                // The break's tail rings on over A once the break itself is over.
                left += _break[_breakAt * 2] / 32768f;
                right += _break[_breakAt * 2 + 1] / 32768f;
                if (++_breakAt >= _break.Length / 2) _breakAt = -1;
            }
            buffer[i] = Math.Clamp(_left.Transform(left), -1, 1);
            buffer[i + 1] = Math.Clamp(_right.Transform(right), -1, 1);
        }
    }

    private void Aim(GameState state)
    {
        for (var role = 0; role < _targets.Length; role++)
            _targets[role] = state.Plays((Role)role, state.Intensity, _manifest.LayerSettings is not null && _targets[role] > 0) ? 1 : 0;
    }

    private void ApplyFilter(float cutoff)
    {
        _left.SetLowPassFilter(SongRenderer.SampleRate, cutoff, 0.707f);
        _right.SetLowPassFilter(SongRenderer.SampleRate, cutoff, 0.707f);
    }

    // Reads the 16 bit stereo WAV files the exporter writes.
    private static short[] ReadWav(byte[] bytes, string name)
    {
        ReadOnlySpan<byte> file = bytes;
        if (file.Length >= 12 && file[..4].SequenceEqual("RIFF"u8) && file[8..12].SequenceEqual("WAVE"u8))
        {
            var stereo16 = false;
            for (var at = 12; at + 8 <= file.Length;)
            {
                var id = file.Slice(at, 4);
                var size = BinaryPrimitives.ReadInt32LittleEndian(file[(at + 4)..]);
                if (size < 0 || size > file.Length - at - 8) break;
                var body = file.Slice(at + 8, size);
                if (id.SequenceEqual("fmt "u8) && size >= 16)
                    stereo16 = BinaryPrimitives.ReadInt16LittleEndian(body) == 1
                        && BinaryPrimitives.ReadInt16LittleEndian(body[2..]) == 2
                        && BinaryPrimitives.ReadInt16LittleEndian(body[14..]) == 16;
                else if (id.SequenceEqual("data"u8) && stereo16)
                {
                    var samples = new short[size / 2];
                    for (var i = 0; i < samples.Length; i++)
                        samples[i] = BinaryPrimitives.ReadInt16LittleEndian(body[(i * 2)..]);
                    return samples;
                }
                at += 8 + size + (size & 1);
            }
        }
        throw new InvalidDataException($"{Path.GetFileName(name)} is not a 16 bit stereo WAV file.");
    }
}
