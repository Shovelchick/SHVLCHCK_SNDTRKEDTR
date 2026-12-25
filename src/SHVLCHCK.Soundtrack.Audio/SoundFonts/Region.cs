// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.Dsp;

namespace SHVLCHCK.Soundtrack.Audio.SoundFonts;

/// <summary>
/// Everything needed to play one sample for one key and velocity: the SoundFont's zones for the preset, the
/// instrument and the sample, added up as the specification describes.
/// </summary>
internal sealed class Region
{
    private const int Defaults = 0;

    public required SampleHeader Sample { get; init; }
    public int Start, End, LoopStart, LoopEnd;
    public bool Loops, LoopsUntilRelease;
    public double CentsOffset;      // everything that tunes the note except its key
    public double ScaleTuning;      // cents per key
    public int RootKey;
    public float Attenuation;       // linear
    public float Pan;               // -1 to 1
    public float Cutoff;            // hertz, or 0 for none
    public float Resonance;         // linear Q
    public float Delay, Attack, Hold, Decay, Sustain, Release; // seconds, and a linear sustain level
    public int ExclusiveClass;
    public float VibratoDepth;      // cents
    public float VibratoDelay, VibratoRate;

    private static readonly int[] Default = Build();

    private static int[] Build()
    {
        var d = new int[SoundFontFile.GeneratorCount];
        d[8] = 13_500;                       // filter cutoff: wide open
        foreach (var timecents in new[] { 21, 23, 25, 26, 27, 28, 30, 33, 34, 35, 36, 38 }) d[timecents] = -12_000;
        d[56] = 100;                         // scale tuning
        d[58] = -1;                          // overriding root key: use the sample's
        d[46] = d[47] = -1;
        return d;
    }

    /// <summary>
    /// Combines a preset zone and an instrument zone, each with its global zone's values underneath. Instrument values
    /// replace the defaults and preset values are added, except for the settings that only the instrument may make.
    /// </summary>
    public static Region? Build(SoundFontFile font, Zone? presetGlobal, Zone presetZone, Zone? instrumentGlobal, Zone instrumentZone)
    {
        if (instrumentZone.Link >= font.Headers.Length) return null;
        var sample = font.Headers[instrumentZone.Link];

        int Instrument(int g) => instrumentZone.Generators[g] != Zone.Unset ? instrumentZone.Generators[g]
            : instrumentGlobal is { } ig && ig.Generators[g] != Zone.Unset ? ig.Generators[g] : Default[g];
        int PresetPart(int g) => presetZone.Generators[g] != Zone.Unset ? presetZone.Generators[g]
            : presetGlobal is { } pg && pg.Generators[g] != Zone.Unset ? pg.Generators[g] : 0;
        int Sum(int g) => Instrument(g) + PresetPart(g);

        var region = new Region { Sample = sample };
        var total = font.Samples.Length;
        int Address(int fine, int coarse) => fine + coarse * 32_768;
        region.Start = Math.Clamp(sample.Start + Address(Instrument(0), Instrument(4)), 0, total);
        region.End = Math.Clamp(sample.End + Address(Instrument(1), Instrument(12)), region.Start, total);
        region.LoopStart = Math.Clamp(sample.StartLoop + Address(Instrument(2), Instrument(45)), region.Start, region.End);
        region.LoopEnd = Math.Clamp(sample.EndLoop + Address(Instrument(3), Instrument(50)), region.LoopStart, region.End);
        var mode = Instrument(54) & 3;
        region.Loops = (mode is 1 or 3) && region.LoopEnd - region.LoopStart >= 2;
        region.LoopsUntilRelease = mode == 3;

        var root = Instrument(58);
        region.RootKey = root >= 0 ? root : sample.OriginalPitch is >= 0 and <= 127 ? sample.OriginalPitch : 60;
        region.ScaleTuning = Sum(56);
        region.CentsOffset = Sum(51) * 100 + Sum(52) + sample.PitchCorrection
            + 1200 * Math.Log2(sample.SampleRate / (double)SongRenderer.SampleRate);

        // Attenuation is in centibels: 0.1 decibel each.
        region.Attenuation = MathF.Pow(10, -Math.Clamp(Sum(48), 0, 1440) / 200f);
        region.Pan = Math.Clamp(Sum(17) / 500f, -1, 1);
        var cutoffCents = Math.Clamp(Sum(8), 1500, 13_500);
        region.Cutoff = cutoffCents >= 13_500 ? 0 : 8.176f * MathF.Pow(2, cutoffCents / 1200f);
        // 0 centibels is no peak at all, which is the flat 0.707; every 200 centibels doubles the height of the peak.
        region.Resonance = 0.707f * MathF.Pow(10, Math.Clamp(Sum(9), 0, 960) / 200f);
        region.Delay = Seconds(Sum(33));
        region.Attack = Seconds(Sum(34));
        region.Hold = Seconds(Sum(35));
        region.Decay = Seconds(Sum(36));
        region.Sustain = MathF.Pow(10, -Math.Clamp(Sum(37), 0, 1440) / 200f);
        region.Release = Seconds(Sum(38));
        region.ExclusiveClass = Instrument(57);
        region.VibratoDepth = Sum(6) + Sum(5); // the modulation LFO is treated as a second vibrato
        region.VibratoDelay = Seconds(Sum(23));
        region.VibratoRate = 8.176f * MathF.Pow(2, Sum(24) / 1200f);
        return region;
    }

    private static float Seconds(int timecents) => timecents <= -12_000 ? 0.001f : MathF.Pow(2, Math.Min(timecents, 8000) / 1200f);
}
