// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.Dsp;

namespace SHVLCHCK.Soundtrack.Audio.SoundFonts;

/// <summary>
/// A multi-timbral SoundFont player: sixteen MIDI channels, each with a program, volume, expression, pan and
/// reverb send, playing samples with the SoundFont's envelope, loop, tuning, pan and filter settings. Reading
/// does not allocate once the notes in use have been heard once.
/// </summary>
internal sealed class SoundFontSynth
{
    private const int Channels = 16;
    private const int PercussionBank = 128, PercussionBankSelect = 120;

    private sealed class Channel
    {
        public int Program, Bank;
        public float Volume = 100 / 127f, Expression = 1, Pan = 0.5f, Reverb;
        // The gains at the start and the end of the block being read, so a change is ramped rather than stepped.
        public float StartLeft, StartRight, TargetLeft, TargetRight;
        public bool Started;
        public bool Percussion;
    }

    private enum Stage { Delay, Attack, Hold, Decay, Sustain, Release }

    private sealed class Voice
    {
        public bool Active;
        public Region Region = null!;
        public int Channel, Key;
        public double Position, Step, Age;
        public float Velocity;
        public Stage Stage;
        public int Samples;
        public float Level, Fade, ReleaseFactor;
        public bool Released;
        public LowPassFilter? Filter;
        public double Vibrato;
        public long Started;
    }

    private readonly SoundFontFile _font;
    private readonly int _rate;
    private readonly Channel[] _channels = [.. Enumerable.Range(0, Channels).Select(_ => new Channel())];
    private readonly Voice[] _voices;
    private readonly Dictionary<int, Region[]>[] _regions;
    private long _clock;

    /// <summary>Creates a player.</summary>
    /// <param name="font">The SoundFont.</param>
    /// <param name="sampleRate">Frames per second of the output.</param>
    /// <param name="maxVoices">How many notes can sound at once.</param>
    public SoundFontSynth(SoundFontFile font, int sampleRate, int maxVoices)
    {
        _font = font;
        _rate = sampleRate;
        _voices = [.. Enumerable.Range(0, maxVoices).Select(_ => new Voice())];
        _regions = [.. Enumerable.Range(0, font.Presets.Length).Select(_ => new Dictionary<int, Region[]>())];
        _channels[9].Percussion = true;
    }

    /// <summary>Selects the instrument a channel plays.</summary>
    /// <param name="channel">The channel, from 0.</param>
    /// <param name="program">The General MIDI program, 0 to 127.</param>
    public void SetProgram(int channel, int program) => _channels[channel].Program = program;

    /// <summary>
    /// Selects a bank. Bank 120 makes the channel play percussion, as General MIDI 2 does; channel 10 always does.
    /// </summary>
    public void SetBank(int channel, int bank)
    {
        _channels[channel].Bank = bank;
        _channels[channel].Percussion = channel == 9 || bank == PercussionBankSelect;
    }

    /// <summary>Sets the main volume of a channel, from 0 to 127.</summary>
    public void SetVolume(int channel, int value) => _channels[channel].Volume = Math.Clamp(value, 0, 127) / 127f;

    /// <summary>Sets the expression of a channel, from 0, silent, to 1.</summary>
    public void SetExpression(int channel, float value) => _channels[channel].Expression = Math.Clamp(value, 0, 1);

    /// <summary>Sets the stereo position of a channel, from 0, left, to 127, right.</summary>
    public void SetPan(int channel, int value) => _channels[channel].Pan = Math.Clamp(value, 0, 127) / 127f;

    /// <summary>Sets how much of a channel goes to the reverb send, from 0 to 127.</summary>
    public void SetReverb(int channel, int value) => _channels[channel].Reverb = Math.Clamp(value, 0, 127) / 127f;

    /// <summary>Starts a note.</summary>
    public void NoteOn(int channel, int key, int velocity)
    {
        if (velocity <= 0) { NoteOff(channel, key); return; }
        var state = _channels[channel];
        var presetIndex = FindPreset(state);
        if (presetIndex < 0) return;
        foreach (var region in RegionsFor(presetIndex, key, velocity))
        {
            if (region.ExclusiveClass != 0)
                foreach (var other in _voices)
                    if (other.Active && other.Channel == channel && other.Region.ExclusiveClass == region.ExclusiveClass)
                        Release(other, fast: true);
            Start(Allocate(), region, channel, key, velocity);
        }
    }

    /// <summary>Releases a note.</summary>
    public void NoteOff(int channel, int key)
    {
        foreach (var voice in _voices)
            if (voice.Active && !voice.Released && voice.Channel == channel && voice.Key == key) Release(voice, fast: false);
    }

    /// <summary>Releases every note.</summary>
    public void AllNotesOff()
    {
        foreach (var voice in _voices)
            if (voice.Active && !voice.Released) Release(voice, fast: false);
    }

    // The preset a channel plays, or -1 if the SoundFont has none for it, in which case the channel is silent.
    // A bank that is missing falls back to bank 0, and a kit that is missing to the first kit.
    private int FindPreset(Channel channel)
    {
        int Find(int b, int p) => Array.FindIndex(_font.Presets, x => x.Bank == b && x.Number == p);
        if (channel.Percussion)
        {
            var kit = Find(PercussionBank, channel.Program);
            if (kit < 0) kit = Find(PercussionBank, 0);
            return kit >= 0 ? kit : Array.FindIndex(_font.Presets, x => x.Bank == PercussionBank);
        }
        var found = Find(channel.Bank, channel.Program);
        return found >= 0 ? found : Find(0, channel.Program);
    }

    private Region[] RegionsFor(int presetIndex, int key, int velocity)
    {
        var cache = _regions[presetIndex];
        var id = key << 7 | velocity;
        if (cache.TryGetValue(id, out var cached)) return cached;

        var preset = _font.Presets[presetIndex];
        var regions = new List<Region>();
        foreach (var presetZone in preset.Zones.Where(z => z.Covers(key, velocity)))
        {
            var instrument = _font.Instruments[presetZone.Link];
            foreach (var instrumentZone in instrument.Zones.Where(z => z.Covers(key, velocity)))
                if (Region.Build(_font, preset.Global, presetZone, instrument.Global, instrumentZone) is { } region)
                    regions.Add(region);
        }
        return cache[id] = [.. regions];
    }

    private Voice Allocate()
    {
        Voice? best = null;
        foreach (var voice in _voices)
        {
            if (!voice.Active) return voice;
            // Prefer to take a note that is already dying away, then the oldest.
            if (best is null || (voice.Released, -voice.Started).CompareTo((best.Released, -best.Started)) > 0) best = voice;
        }
        return best!;
    }

    private void Start(Voice voice, Region region, int channel, int key, int velocity)
    {
        voice.Active = true;
        voice.Region = region;
        voice.Channel = channel;
        voice.Key = key;
        voice.Started = ++_clock;
        voice.Position = region.Start;
        var cents = (key - region.RootKey) * region.ScaleTuning + region.CentsOffset;
        voice.Step = Math.Pow(2, cents / 1200);
        voice.Velocity = (velocity / 127f) * (velocity / 127f); // the General MIDI curve: gain follows the square of velocity, volume and expression
        voice.Stage = Stage.Delay;
        voice.Samples = (int)(region.Delay * _rate);
        voice.Level = 0;
        voice.Released = false;
        voice.Age = 0;
        voice.Vibrato = 0;
        if (region.Cutoff > 0)
        {
            voice.Filter ??= new LowPassFilter(_rate, 1000, 0.707f);
            voice.Filter.Set(_rate, Math.Min(region.Cutoff, _rate * 0.45f), Math.Max(0.5f, region.Resonance));
            voice.Filter.Reset();
        }
        else voice.Filter = null;
        if (voice.Samples == 0) EnterAttack(voice);
    }

    private void EnterAttack(Voice voice)
    {
        voice.Stage = Stage.Attack;
        voice.Samples = Math.Max(1, (int)(voice.Region.Attack * _rate));
        voice.Fade = 1f / voice.Samples;
    }

    private void Release(Voice voice, bool fast)
    {
        voice.Released = true;
        voice.Stage = Stage.Release;
        // A release lasts as long as it takes the level to fall by 100 decibels.
        var seconds = fast ? 0.01f : voice.Region.Release;
        voice.ReleaseFactor = MathF.Pow(10, -5f / Math.Max(1, seconds * _rate));
    }

    /// <summary>
    /// Adds the sound of all notes to <paramref name="dry"/>, and to <paramref name="reverb"/> as much of it as
    /// each channel sends. Both hold interleaved stereo samples.
    /// </summary>
    public void Read(Span<float> dry, Span<float> reverb)
    {
        var frames = dry.Length / 2;
        foreach (var channel in _channels)
        {
            var gain = channel.Volume * channel.Volume * channel.Expression * channel.Expression;
            var (left, right) = PanGains(channel.Pan);
            (channel.StartLeft, channel.StartRight) = channel.Started ? (channel.TargetLeft, channel.TargetRight) : (gain * left, gain * right);
            (channel.TargetLeft, channel.TargetRight) = (gain * left, gain * right);
            channel.Started = true;
        }

        foreach (var voice in _voices)
            if (voice.Active) Render(voice, dry, reverb, frames);
    }

    // Constant-power panning, with the centre at full level.
    private static (float Left, float Right) PanGains(float pan) =>
        (MathF.Cos(pan * MathF.PI / 2) * MathF.Sqrt(2), MathF.Sin(pan * MathF.PI / 2) * MathF.Sqrt(2));

    private void Render(Voice voice, Span<float> dry, Span<float> reverb, int frames)
    {
        var region = voice.Region;
        var channel = _channels[voice.Channel];
        var data = _font.Samples;
        // A region's pan sits on top of its channel's.
        var (rl, rr) = PanGains(Math.Clamp(0.5f + region.Pan / 2, 0, 1));
        var targetLeft = channel.TargetLeft * rl;
        var targetRight = channel.TargetRight * rr;
        var startLeft = channel.StartLeft * rl;
        var startRight = channel.StartRight * rr;
        var send = channel.Reverb;
        var voiceGain = voice.Velocity * region.Attenuation * SampleGain;
        var vibrate = region.VibratoDepth != 0;

        for (var i = 0; i < frames; i++)
        {
            Envelope(voice);
            if (!voice.Active) return;
            if (voice.Level <= 0)
            {
                // The sample starts when the delay is over, not before.
                if (voice.Stage != Stage.Delay) Advance(voice, region, data, vibrate);
                if (!voice.Active) return;
                continue;
            }

            var at = (int)voice.Position;
            var fraction = (float)(voice.Position - at);
            var current = data[at];
            var next = at + 1;
            if (region.Loops && (!voice.Released || !region.LoopsUntilRelease) && next >= region.LoopEnd)
                next = region.LoopStart + (next - region.LoopEnd);
            var following = next < region.End ? data[next] : 0;
            var sample = (current + (following - current) * fraction) * (1f / 32768f);
            if (voice.Filter is { } filter) sample = filter.Transform(sample);
            sample *= voice.Level * voiceGain;

            var blend = (i + 1f) / frames;
            var left = sample * (startLeft + (targetLeft - startLeft) * blend);
            var right = sample * (startRight + (targetRight - startRight) * blend);
            dry[2 * i] += left;
            dry[2 * i + 1] += right;
            if (send > 0)
            {
                reverb[2 * i] += left * send;
                reverb[2 * i + 1] += right * send;
            }
            Advance(voice, region, data, vibrate);
            if (!voice.Active) return;
        }
    }

    // Leaves headroom for many notes at once; it sets the level of a SoundFont song to about what it was with the library
    // this player replaced, measured on a one-sample font.
    private const float SampleGain = 0.69f;

    private void Advance(Voice voice, Region region, short[] data, bool vibrate)
    {
        var step = voice.Step;
        if (vibrate)
        {
            var seconds = voice.Age / _rate;
            if (seconds >= region.VibratoDelay)
                step *= Math.Pow(2, region.VibratoDepth * Math.Sin(Math.Tau * region.VibratoRate * (seconds - region.VibratoDelay)) / 1200);
            voice.Age++;
        }
        voice.Position += step;

        if (region.Loops && (!voice.Released || !region.LoopsUntilRelease))
        {
            var length = region.LoopEnd - region.LoopStart;
            while (voice.Position >= region.LoopEnd) voice.Position -= length;
        }
        else if (voice.Position >= region.End) voice.Active = false;
    }

    private void Envelope(Voice voice)
    {
        var region = voice.Region;
        switch (voice.Stage)
        {
            case Stage.Delay:
                if (--voice.Samples <= 0) EnterAttack(voice);
                break;
            case Stage.Attack:
                voice.Level += voice.Fade;
                if (--voice.Samples <= 0)
                {
                    voice.Level = 1;
                    voice.Stage = Stage.Hold;
                    voice.Samples = (int)(region.Hold * _rate);
                }
                break;
            case Stage.Hold:
                if (--voice.Samples <= 0)
                {
                    voice.Stage = Stage.Decay;
                    // The decay time is how long a fall of 100 decibels takes.
                    voice.ReleaseFactor = MathF.Pow(10, -5f / Math.Max(1, region.Decay * _rate));
                }
                break;
            case Stage.Decay:
                voice.Level *= voice.ReleaseFactor;
                if (voice.Level <= region.Sustain)
                {
                    voice.Level = region.Sustain;
                    voice.Stage = Stage.Sustain;
                }
                break;
            case Stage.Sustain:
                break;
            case Stage.Release:
                voice.Level *= voice.ReleaseFactor;
                if (voice.Level < 1e-5f) voice.Active = false;
                break;
        }
    }
}
