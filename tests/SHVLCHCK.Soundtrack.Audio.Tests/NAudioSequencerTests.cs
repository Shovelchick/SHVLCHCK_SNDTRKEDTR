// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using NAudio.Midi;
using NAudio.Sequencing;
using NAudio.Wave;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

/// <summary>
/// Records how NAudio's sequencer behaves at a loop seam and under live tempo changes.
/// Two of these are why the engine has its own <see cref="SongRenderer"/>.
/// </summary>
public class NAudioSequencerTests
{
    private const int SampleRate = 48_000;
    private const long Beat = MusicalTime.CanonicalPpq;
    private const long Bar = Beat * 4;

    /// <summary>Records the exact frame at which each MIDI event reaches the instrument.</summary>
    private sealed class Recorder : IMidiInstrument
    {
        public long Frame { get; private set; }
        public List<(long Frame, bool On, int Note)> Events { get; } = [];
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 1);

        public int Read(Span<float> buffer)
        {
            buffer.Clear();
            Frame += buffer.Length;
            return buffer.Length;
        }

        public void ProcessMidiEvent(MidiEvent midiEvent)
        {
            var note = (NoteEvent)midiEvent;
            var on = note.CommandCode == MidiCommandCode.NoteOn && note.Velocity > 0;
            Events.Add((Frame, on, note.NoteNumber));
        }

        public void AllSoundOff() { }
    }

    private static void AddNote(EventTimeline<MidiEvent> timeline, long start, long end, int note)
    {
        timeline.Add(start, new NoteEvent(start, 1, MidiCommandCode.NoteOn, note, 100));
        timeline.Add(end, new NoteEvent(end, 1, MidiCommandCode.NoteOff, note, 0));
    }

    private static (SequencedMidiPlayer Player, Recorder Recorder) Start(
        EventTimeline<MidiEvent> timeline, ITempoMap tempo, LoopRegion? loop)
    {
        var transport = new Transport(tempo, SampleRate) { Loop = loop };
        var recorder = new Recorder();
        var player = new SequencedMidiPlayer(transport, timeline, recorder);
        transport.Play();
        return (player, recorder);
    }

    private static void Render(SequencedMidiPlayer player, double seconds, Action? beforeBlock = null)
    {
        var block = new float[512];
        for (long done = 0; done < seconds * SampleRate; done += block.Length)
        {
            beforeBlock?.Invoke();
            player.Read(block);
        }
    }

    [Fact]
    public void IntroPlaysOnceThenLoopRepeatsOnTheExactSample()
    {
        var timeline = new EventTimeline<MidiEvent>();
        AddNote(timeline, 0, Beat, 40);                 // intro, bar 1
        AddNote(timeline, Bar, Bar + Beat, 60);         // loop, bar 2
        var (player, recorder) = Start(timeline, new LiveTempoMap(120), new LoopRegion(Bar, Bar * 2));

        Render(player, 20.5); // one intro bar and nine loop bars, two seconds each

        var ons = recorder.Events.Where(e => e.On).ToList();
        Assert.Equal(1, ons.Count(e => e.Note == 40));
        Assert.Equal(
            Enumerable.Range(1, 10).Select(i => (long)i * 96_000),
            ons.Where(e => e.Note == 60).Select(e => e.Frame));
    }

    [Fact]
    public void NoteOffExactlyOnLoopEndIsNeverSent()
    {
        var timeline = new EventTimeline<MidiEvent>();
        AddNote(timeline, Beat * 3, Bar, 60);
        var (player, recorder) = Start(timeline, new LiveTempoMap(120), new LoopRegion(0, Bar));

        Render(player, 7);

        Assert.Equal(3, recorder.Events.Count(e => e.On));
        Assert.DoesNotContain(recorder.Events, e => !e.On); // the note would hang
    }

    [Fact]
    public void NoteOffOneTickBeforeLoopEndIsSentOnEveryPass()
    {
        var timeline = new EventTimeline<MidiEvent>();
        AddNote(timeline, Beat * 3, Bar - 1, 60);
        var (player, recorder) = Start(timeline, new LiveTempoMap(120), new LoopRegion(0, Bar));

        Render(player, 7);

        Assert.Equal(3, recorder.Events.Count(e => !e.On));
    }

    [Fact]
    public void TempoChangedEveryBlockStillSendsEveryEventOnce()
    {
        var timeline = new EventTimeline<MidiEvent>();
        for (var beat = 0; beat < 4; beat++)
            AddNote(timeline, beat * Beat, beat * Beat + Beat / 2, 60 + beat);

        var tempo = new LiveTempoMap(120);
        var (player, recorder) = Start(timeline, tempo, new LoopRegion(0, Bar));
        var random = new Random(1);
        Render(player, 30, () => tempo.SetTempo(random.Next(60, 200), player.Transport.CurrentTicks));

        // Notes must arrive in strict order 60, 61, 62, 63, 60, ... with nothing skipped or doubled.
        var notes = recorder.Events.Where(e => e.On).Select(e => e.Note).ToList();
        Assert.True(notes.Count > 40);
        Assert.Equal(Enumerable.Range(0, notes.Count).Select(i => 60 + i % 4), notes);
    }

    [Fact]
    public void TempoChangeSurvivesTheLoopWrap()
    {
        var timeline = new EventTimeline<MidiEvent>();
        AddNote(timeline, 0, Beat, 60);
        var tempo = new LiveTempoMap(120);
        var (player, recorder) = Start(timeline, tempo, new LoopRegion(0, Bar));

        Render(player, 3);
        tempo.SetTempo(240, player.Transport.CurrentTicks);
        Render(player, 5);

        var ons = recorder.Events.Where(e => e.On).Select(e => e.Frame).ToList();
        Assert.True(ons.Count >= 6);
        // At 240 BPM a bar is one second.
        Assert.All(ons.Zip(ons.Skip(1)).Skip(2), pair => Assert.InRange(pair.Second - pair.First, 47_998, 48_002));
    }

    [Fact]
    public void ClearingTheLoopDoesNotContinueIntoTheOutro()
    {
        var timeline = new EventTimeline<MidiEvent>();
        AddNote(timeline, 0, Beat, 60);                 // loop
        AddNote(timeline, Bar, Bar + Beat, 72);         // outro
        var (player, recorder) = Start(timeline, new LiveTempoMap(120), new LoopRegion(0, Bar));

        Render(player, 5);
        player.Transport.Loop = null;
        Render(player, 5);

        // NAudio counts position without wrapping, so the outro tick is already in the past.
        Assert.DoesNotContain(recorder.Events, e => e.Note == 72);
    }
}
