// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.Dsp;
using SHVLCHCK.Soundtrack.Audio.Midi;
using SHVLCHCK.Soundtrack.Audio.SoundFonts;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

/// <summary>The filter and effects the engine uses in place of a third-party audio library.</summary>
public class DspTests
{
    private const int Rate = 48_000;

    private static float[] Impulse(int frames)
    {
        var buffer = new float[frames * 2];
        buffer[0] = buffer[1] = 1;
        return buffer;
    }

    [Fact]
    public void ChangingTheCutoffWhileSoundPassesDoesNotClick()
    {
        double Largest(bool setEveryChunk)
        {
            var filter = new LowPassFilter(Rate, 2000, 0.707f);
            float previous = 0, largest = 0;
            for (var i = 0; i < Rate; i++)
            {
                if (setEveryChunk && i % 64 == 0) filter.Set(Rate, 2000, 0.707f);
                var y = filter.Transform(0.5f * MathF.Sin(MathF.Tau * 440 * i / Rate));
                if (i > 1000) largest = Math.Max(largest, MathF.Abs(y - previous));
                previous = y;
            }
            return largest;
        }

        Assert.Equal(Largest(false), Largest(true), 6);
    }

    [Fact]
    public void ResetClearsTheFiltersMemory()
    {
        var filter = new LowPassFilter(Rate, 1000, 0.707f);
        var first = filter.Transform(1);
        for (var i = 0; i < 100; i++) filter.Transform(1);
        filter.Reset();
        Assert.Equal(first, filter.Transform(1));
    }

    [Fact]
    public void ALowPassFilterPassesLowToneAndStopsHighTone()
    {
        float Gain(double hertz)
        {
            var filter = new LowPassFilter(Rate, 1000, 0.707f);
            float peak = 0;
            for (var i = 0; i < Rate; i++)
            {
                var y = filter.Transform((float)Math.Sin(Math.Tau * hertz * i / Rate));
                if (i > Rate / 2) peak = Math.Max(peak, Math.Abs(y));
            }
            return peak;
        }

        Assert.InRange(Gain(50), 0.99f, 1.01f);
        Assert.InRange(Gain(1000), 0.69f, 0.72f); // -3 dB at the cutoff
        Assert.True(Gain(10_000) < 0.02f);
    }

    [Fact]
    public void AResetFilterStartsFromSilence()
    {
        var filter = new LowPassFilter(Rate, 500, 0.707f);
        for (var i = 0; i < 100; i++) filter.Transform(1);
        filter.Reset();
        Assert.Equal(new LowPassFilter(Rate, 500, 0.707f).Transform(1), filter.Transform(1));
    }

    [Fact]
    public void ADelayLineBlendsBetweenSamplesForAFractionalDelay()
    {
        var line = new DelayLine(100);
        line.Write(1);
        for (var i = 0; i < 9; i++) line.Write(0);
        Assert.Equal(1, line.Read(10));
        Assert.Equal(0.25f, line.Read(10.75f), 5); // a quarter of the sample written 10 ago, none of the next
        Assert.Equal(0.75f, line.Read(9.25f) + 0.5f, 5);
    }

    [Fact]
    public void AnEchoRepeatsAtTheDelayAndFadesByTheFeedback()
    {
        var echo = new EchoEffect(Rate) { DelayMs = 500, Feedback = 0.5f };
        var buffer = Impulse(3 * Rate);
        echo.Process(buffer);
        var heard = Enumerable.Range(0, 3 * Rate).Where(i => buffer[2 * i] != 0).Select(i => (i, buffer[2 * i])).ToArray();
        Assert.Equal([(24_000, 1f), (48_000, 0.5f), (72_000, 0.25f), (96_000, 0.125f), (120_000, 0.0625f)], heard);
    }

    [Fact]
    public void AReverbRingsAfterTheFirstDelayAndDiesAway()
    {
        var reverb = new ReverbEffect(Rate) { RoomSize = 0.5f };
        var buffer = Impulse(4 * Rate);
        reverb.Process(buffer);
        var first = Array.FindIndex(buffer, v => v != 0) / 2;
        Assert.Equal(1214, first); // the shortest comb filter, scaled to 48 kHz
        Assert.True(buffer.Skip(2 * Rate).Take(Rate).Max(Math.Abs) < buffer.Skip(2 * 2000).Take(Rate).Max(Math.Abs) / 4);
        Assert.True(buffer.TakeLast(Rate).Max(Math.Abs) < 0.001f);
    }

    [Fact]
    public void ABiggerRoomRingsLonger()
    {
        float Tail(float room)
        {
            var reverb = new ReverbEffect(Rate) { RoomSize = room };
            var buffer = Impulse(3 * Rate);
            reverb.Process(buffer);
            return buffer.Skip(2 * Rate).Max(Math.Abs);
        }

        Assert.True(Tail(0.9f) > Tail(0.3f) * 5);
    }

    [Fact]
    public void AChorusWithNoMixLeavesTheSignalAlone()
    {
        var chorus = new ChorusEffect(Rate, 0);
        var buffer = Enumerable.Range(0, 2000).Select(i => MathF.Sin(i * 0.05f)).ToArray();
        var copy = (float[])buffer.Clone();
        chorus.Process(buffer);
        Assert.Equal(copy, buffer);
    }

    [Fact]
    public void AChorusDelaysTheSignalByFifteenToTwentyThreeMilliseconds()
    {
        var chorus = new ChorusEffect(Rate, 1);
        var buffer = Impulse(Rate / 20);
        chorus.Process(buffer);
        var at = Enumerable.Range(0, Rate / 20).Where(i => buffer[2 * i] > 0.01f).ToArray();
        Assert.InRange(at[0] / (double)Rate * 1000, 15, 23.5);
        Assert.InRange(buffer.Where((_, i) => i % 2 == 0).Sum(), 0.9f, 1.1f); // the delay is moving, so the weights do not quite add to one
    }
}

public class MidiTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    [Fact]
    public void AFileHasTheLayoutOfTheStandard()
    {
        var events = new MidiEventCollection(1, 480);
        var track = events.AddTrack();
        track.Add(new TempoEvent(500_000, 0));
        var note = new NoteOnEvent(0, 1, 60, 100, 480);
        track.Add(note);
        track.Add(note.OffEvent!);
        events.PrepareForExport();
        MidiFile.Export(At("a.mid"), events);

        Assert.Equal(
            ("4D546864 00000006 0001 0001 01E0 " +
             "4D54726B 00000014 00FF510307A120 00903C64 8360803C00 00FF2F00").Replace(" ", ""),
            Convert.ToHexString(File.ReadAllBytes(At("a.mid"))));
    }

    [Fact]
    public void TimesAreWrittenAsVariableLengthNumbers()
    {
        var events = new MidiEventCollection(0, 480);
        var track = events.AddTrack();
        track.Add(new NoteEvent(0x80, 1, MidiCommandCode.NoteOn, 60, 1));
        track.Add(new NoteEvent(0x4000, 1, MidiCommandCode.NoteOff, 60, 0));
        events.PrepareForExport();
        MidiFile.Export(At("v.mid"), events);
        var hex = Convert.ToHexString(File.ReadAllBytes(At("v.mid")));
        Assert.Contains("8100903C01", hex); // 0x80 as 81 00
        Assert.Contains("FF00803C00", hex); // 0x3F80 more ticks as FF 00
    }

    [Fact]
    public void AFileReadsBackAsItWasWritten()
    {
        var events = new MidiEventCollection(1, 96);
        var meta = events.AddTrack();
        meta.Add(new TempoEvent(400_000, 0));
        meta.Add(new TimeSignatureEvent(0, 3, 2, 24, 8));
        meta.Add(new TextEvent("Verse", MetaEventType.Marker, 96));
        var notes = events.AddTrack();
        notes.Add(new TextEvent("Lead", MetaEventType.SequenceTrackName, 0));
        notes.Add(new PatchChangeEvent(0, 3, 40));
        notes.Add(new ControlChangeEvent(0, 3, MidiController.Pan, 20));
        var a = new NoteOnEvent(0, 3, 64, 90, 48);
        var b = new NoteOnEvent(48, 3, 67, 80, 48);
        foreach (var e in new MidiEvent[] { a, a.OffEvent!, b, b.OffEvent! }) notes.Add(e);
        events.PrepareForExport();
        MidiFile.Export(At("r.mid"), events);

        var file = new MidiFile(At("r.mid"), strictChecking: false);
        Assert.Equal((96, 2), (file.DeltaTicksPerQuarterNote, file.Events.Tracks));
        Assert.Equal(150, ((TempoEvent)file.Events[0][0]).Tempo);
        Assert.Equal("Verse", file.Events[0].OfType<TextEvent>().Single(t => t.MetaEventType == MetaEventType.Marker).Text);
        Assert.Equal(96, file.Events[0].OfType<TextEvent>().Single().AbsoluteTime);
        Assert.Equal("Lead", file.Events[1].OfType<TextEvent>().Single().Text);
        Assert.Equal(40, file.Events[1].OfType<PatchChangeEvent>().Single().Patch);
        Assert.Equal(20, file.Events[1].OfType<ControlChangeEvent>().Single().ControllerValue);
        var on = file.Events[1].OfType<NoteOnEvent>().ToArray();
        Assert.Equal([(0L, 64, 48L), (48L, 67, 96L)], on.Select(n => (n.AbsoluteTime, n.NoteNumber, n.OffEvent!.AbsoluteTime)));
        Assert.All(on, n => Assert.Equal(3, n.Channel));
    }

    [Fact]
    public void RunningStatusAndNoteOnWithNoVelocityAreRead()
    {
        // 0x90 note on, then two more notes without repeating the status, the last released by velocity zero.
        byte[] track = [0x00, 0x90, 0x3C, 0x50, 0x10, 0x3E, 0x50, 0x10, 0x3C, 0x00, 0x10, 0x3E, 0x00, 0x00, 0xFF, 0x2F, 0x00];
        var path = At("run.mid");
        File.WriteAllBytes(path, [.. "MThd"u8, 0, 0, 0, 6, 0, 0, 0, 1, 0, 96, .. "MTrk"u8, 0, 0, 0, (byte)track.Length, .. track]);
        var ons = new MidiFile(path, false).Events[0].OfType<NoteOnEvent>().Where(n => n.Velocity > 0).ToArray();
        Assert.Equal([(0L, 60, 32L), (16L, 62, 48L)], ons.Select(n => (n.AbsoluteTime, n.NoteNumber, n.OffEvent!.AbsoluteTime)));
    }

    [Fact]
    public void ASecondNoteOnTheSamePitchEndsTheFirstNoteOnly()
    {
        byte[] track = [0x00, 0x90, 0x3C, 0x50, 0x10, 0x90, 0x3C, 0x50, 0x10, 0x80, 0x3C, 0x00, 0x10, 0x80, 0x3C, 0x00];
        var path = At("same.mid");
        File.WriteAllBytes(path, [.. "MThd"u8, 0, 0, 0, 6, 0, 0, 0, 1, 0, 96, .. "MTrk"u8, 0, 0, 0, (byte)track.Length, .. track]);
        var ons = new MidiFile(path, false).Events[0].OfType<NoteOnEvent>().ToArray();
        Assert.Equal([32L, 48L], ons.Select(n => n.OffEvent!.AbsoluteTime));
    }

    [Theory]
    [InlineData("")]
    [InlineData("MThd")]
    [InlineData("not a midi file at all")]
    public void ADamagedFileIsInvalidData(string text)
    {
        File.WriteAllText(At("bad.mid"), text);
        Assert.Throws<InvalidDataException>(() => new MidiFile(At("bad.mid"), false));
    }

    [Fact]
    public void AFileCutShortIsInvalidData()
    {
        var events = new MidiEventCollection(1, 96);
        var track = events.AddTrack();
        var note = new NoteOnEvent(0, 1, 60, 90, 96);
        track.Add(note);
        track.Add(note.OffEvent!);
        events.PrepareForExport();
        MidiFile.Export(At("whole.mid"), events);
        var bytes = File.ReadAllBytes(At("whole.mid"));
        File.WriteAllBytes(At("cut.mid"), bytes[..^6]);
        Assert.Throws<InvalidDataException>(() => new MidiFile(At("cut.mid"), false));
    }

    [Fact]
    public void ValuesOutOfRangeAreRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NoteEvent(0, 0, MidiCommandCode.NoteOn, 60, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NoteEvent(0, 1, MidiCommandCode.NoteOn, 128, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NoteEvent(0, 1, MidiCommandCode.NoteOn, 60, 200));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TempoEvent(0, 0));
    }

    [Fact]
    public void EndOfTrackEventsAreAddedOnceAtTheLastEvent()
    {
        var events = new MidiEventCollection(1, 96);
        events.AddTrack().Add(new NoteEvent(480, 1, MidiCommandCode.NoteOff, 60, 0));
        events.AddTrack();
        events.PrepareForExport();
        events.PrepareForExport();
        Assert.Equal([MetaEventType.EndTrack], events[0].OfType<MetaEvent>().Select(m => m.MetaEventType));
        Assert.Equal(480, events[0][^1].AbsoluteTime);
        Assert.Single(events[1]);
    }
}

/// <summary>The SoundFont player, tried on the one-sample font the other tests use.</summary>
public sealed class SoundFontSynthTests : IDisposable
{
    private const int Rate = 48_000;
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private SoundFontSynth Synth() => new(SoundBank.Load(TinySoundFont.Write(_folder)).Font, Rate, 8);

    private static float[] Read(SoundFontSynth synth, int frames, float[]? send = null)
    {
        var dry = new float[frames * 2];
        var reverb = send ?? new float[frames * 2];
        for (var at = 0; at < dry.Length; at += 128)
        {
            var count = Math.Min(128, dry.Length - at);
            synth.Read(dry.AsSpan(at, count), reverb.AsSpan(at, count));
        }
        return dry;
    }

    private static double Hertz(float[] samples, int channel = 0)
    {
        var crossings = 0;
        var first = -1;
        var last = 0;
        for (var i = 2 + channel; i < samples.Length; i += 2)
            if (samples[i - 2] < 0 && samples[i] >= 0)
            {
                if (first < 0) first = i / 2;
                last = i / 2;
                crossings++;
            }
        return (crossings - 1) * (double)Rate / (last - first);
    }

    [Theory]
    [InlineData(69, 440)]
    [InlineData(81, 880)]
    [InlineData(57, 220)]
    public void ANotePlaysAtItsPitchWhateverTheSampleRateOfTheSample(int key, double expected)
    {
        var synth = Synth();
        synth.SetPan(0, 0); // hard left, so channel 0 carries it
        synth.NoteOn(0, key, 127);
        Assert.InRange(Hertz(Read(synth, Rate / 2).AsSpan(Rate / 4).ToArray()), expected * 0.995, expected * 1.005);
    }

    [Fact]
    public void ANoteIsSilentOnceItsReleaseHasRun()
    {
        var synth = Synth();
        synth.NoteOn(0, 69, 100);
        Assert.True(Read(synth, 2000).Max(Math.Abs) > 0.01f);
        synth.NoteOff(0, 69);
        Read(synth, Rate / 10);
        Assert.Equal(0, Read(synth, 2000).Max(Math.Abs));
    }

    [Fact]
    public void ALoopedNoteSoundsAsLongAsItIsHeld()
    {
        var synth = Synth();
        synth.NoteOn(0, 69, 100);
        Read(synth, Rate * 5);
        Assert.True(Read(synth, 2000).Max(Math.Abs) > 0.01f);
    }

    [Fact]
    public void VolumeExpressionAndVelocityScaleTheLevel()
    {
        float Level(Action<SoundFontSynth> setup, int velocity = 127)
        {
            var synth = Synth();
            setup(synth);
            synth.NoteOn(0, 69, velocity);
            Read(synth, 4000);
            return Read(synth, 4000).Max(Math.Abs);
        }

        var full = Level(_ => { });
        Assert.Equal(0, Level(s => s.SetVolume(0, 0)));
        Assert.Equal(0, Level(s => s.SetExpression(0, 0)));
        Assert.True(Level(s => s.SetVolume(0, 64)) < full * 0.5f);
        Assert.True(Level(_ => { }, velocity: 40) < full * 0.2f);
    }

    [Fact]
    public void PanMovesASoundBetweenTheSpeakers()
    {
        float[] Heard(int pan)
        {
            var synth = Synth();
            synth.SetPan(0, pan);
            synth.NoteOn(0, 69, 127);
            Read(synth, 2000);
            return Read(synth, 2000);
        }

        var left = Heard(0);
        var right = Heard(127);
        Assert.True(left.Where((_, i) => i % 2 == 0).Max(Math.Abs) > 0.01f);
        Assert.True(left.Where((_, i) => i % 2 == 1).Max(Math.Abs) < 1e-4f);
        Assert.True(right.Where((_, i) => i % 2 == 1).Max(Math.Abs) > 0.01f);
        Assert.True(right.Where((_, i) => i % 2 == 0).Max(Math.Abs) < 1e-4f);
    }

    [Fact]
    public void TheReverbSendCarriesTheSoundOnlyWhenAsked()
    {
        var synth = Synth();
        synth.NoteOn(0, 69, 127);
        var none = new float[4000];
        Read(synth, 2000, none);
        Assert.Equal(0, none.Max(Math.Abs));

        synth.SetReverb(0, 127);
        var send = new float[4000];
        var dry = Read(synth, 2000, send);
        Assert.Equal(dry, send, 1e-6f.ToComparer());
    }

    [Fact]
    public void PercussionPlaysTheKitAndAMissingProgramIsSilent()
    {
        var synth = Synth();
        synth.NoteOn(9, 38, 100); // channel 10 is percussion
        Assert.True(Read(synth, 4000).Max(Math.Abs) > 0.01f);

        var silent = Synth();
        silent.SetProgram(1, 33); // the font has only program 0
        silent.NoteOn(1, 40, 100);
        Assert.Equal(0, Read(silent, 4000).Max(Math.Abs));
    }

    [Fact]
    public void BankOneTwentySelectsPercussionOnAnyChannel()
    {
        var synth = Synth();
        synth.SetBank(10, 120);
        synth.SetProgram(10, 0);
        synth.NoteOn(10, 38, 100);
        Assert.True(Read(synth, 4000).Max(Math.Abs) > 0.01f);
    }

    [Fact]
    public void AllNotesOffReleasesEveryVoice()
    {
        var synth = Synth();
        foreach (var key in new[] { 60, 64, 67 }) synth.NoteOn(0, key, 100);
        Read(synth, 2000);
        synth.AllNotesOff();
        Read(synth, Rate / 10);
        Assert.Equal(0, Read(synth, 2000).Max(Math.Abs));
    }

    [Fact]
    public void MoreNotesThanVoicesReplaceTheOldest()
    {
        var synth = Synth();
        for (var key = 40; key < 60; key++) synth.NoteOn(0, key, 100); // eight voices
        var heard = Read(synth, 4000);
        Assert.True(heard.Max(Math.Abs) > 0.01f);
        Assert.All(heard, v => Assert.False(float.IsNaN(v)));
    }
}

file static class ComparerExtension
{
    public static IEqualityComparer<float> ToComparer(this float tolerance) => new Tolerance(tolerance);

    private sealed class Tolerance(float amount) : IEqualityComparer<float>
    {
        public bool Equals(float x, float y) => Math.Abs(x - y) <= amount;

        public int GetHashCode(float obj) => 0;
    }
}

/// <summary>How a preset zone and an instrument zone are added up into what a note plays.</summary>
public sealed class RegionTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private Region Build(Action<Zone> preset, Action<Zone> instrument)
    {
        var font = SoundBank.Load(TinySoundFont.Write(_folder)).Font;
        var (presetZone, instrumentZone) = (new Zone { Link = 0 }, new Zone { Link = 0 });
        preset(presetZone);
        instrument(instrumentZone);
        return Region.Build(font, null, presetZone, null, instrumentZone)!;
    }

    [Fact]
    public void AddressOffsetsAtPresetLevelAreIgnored()
    {
        var plain = Build(_ => { }, _ => { });
        var offset = Build(p => { p.Generators[0] = 500; p.Generators[1] = -500; p.Generators[2] = 100; p.Generators[3] = -100; }, _ => { });
        Assert.Equal((plain.Start, plain.End, plain.LoopStart, plain.LoopEnd), (offset.Start, offset.End, offset.LoopStart, offset.LoopEnd));

        var shifted = Build(_ => { }, i => i.Generators[0] = 500);
        Assert.Equal(plain.Start + 500, shifted.Start);
    }

    [Fact]
    public void WithoutResonanceTheFilterIsFlatUntilItsCutoff()
    {
        Assert.Equal(0.707f, Build(_ => { }, _ => { }).Resonance, 3);
        Assert.True(Build(_ => { }, i => i.Generators[9] = 200).Resonance > 7f); // 20 dB of peak
    }
}
