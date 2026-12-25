// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text;

namespace SHVLCHCK.Soundtrack.Audio.Midi;

/// <summary>One event in a MIDI track: a time and what happens then.</summary>
public class MidiEvent
{
    /// <summary>Creates an event.</summary>
    /// <param name="absoluteTime">When it happens, in ticks from the start.</param>
    /// <param name="channel">The channel, 1 to 16.</param>
    /// <param name="commandCode">The kind of event.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="channel"/> is not from 1 to 16.</exception>
    public MidiEvent(long absoluteTime, int channel, MidiCommandCode commandCode)
    {
        if (channel is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(channel), "A channel is from 1 to 16.");
        AbsoluteTime = absoluteTime;
        Channel = channel;
        CommandCode = commandCode;
    }

    /// <summary>When the event happens, in ticks from the start of the track.</summary>
    public long AbsoluteTime { get; set; }

    /// <summary>The channel, from 1 to 16.</summary>
    public int Channel { get; }

    /// <summary>The kind of event.</summary>
    public MidiCommandCode CommandCode { get; }

    /// <summary>The bytes after the delta time: the status byte and its data.</summary>
    internal virtual void WriteTo(Stream stream) => stream.WriteByte((byte)((int)CommandCode | (Channel - 1)));
}

/// <summary>A note starting or stopping.</summary>
public class NoteEvent : MidiEvent
{
    private int _note, _velocity;

    /// <summary>Creates a note event.</summary>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    /// <param name="channel">The channel, 1 to 16.</param>
    /// <param name="commandCode">Note on or note off.</param>
    /// <param name="noteNumber">The pitch, 0 to 127. Middle C is 60.</param>
    /// <param name="velocity">How hard, 0 to 127.</param>
    /// <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>
    public NoteEvent(long absoluteTime, int channel, MidiCommandCode commandCode, int noteNumber, int velocity)
        : base(absoluteTime, channel, commandCode)
    {
        NoteNumber = noteNumber;
        Velocity = velocity;
    }

    /// <summary>The pitch, from 0 to 127.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public int NoteNumber
    {
        get => _note;
        set => _note = value is >= 0 and <= 127 ? value : throw new ArgumentOutOfRangeException(nameof(value), "A note is from 0 to 127.");
    }

    /// <summary>How hard the note is struck, from 0 to 127.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public int Velocity
    {
        get => _velocity;
        set => _velocity = value is >= 0 and <= 127 ? value : throw new ArgumentOutOfRangeException(nameof(value), "A velocity is from 0 to 127.");
    }

    internal override void WriteTo(Stream stream)
    {
        base.WriteTo(stream);
        stream.WriteByte((byte)NoteNumber);
        stream.WriteByte((byte)Velocity);
    }
}

/// <summary>A note starting, with the event that ends it when the length is known.</summary>
public sealed class NoteOnEvent : NoteEvent
{
    /// <summary>Creates a note that has a matching note off.</summary>
    /// <param name="absoluteTime">When it starts, in ticks.</param>
    /// <param name="channel">The channel, 1 to 16.</param>
    /// <param name="noteNumber">The pitch, 0 to 127.</param>
    /// <param name="velocity">How hard, 0 to 127.</param>
    /// <param name="duration">How long it lasts, in ticks.</param>
    public NoteOnEvent(long absoluteTime, int channel, int noteNumber, int velocity, int duration)
        : base(absoluteTime, channel, MidiCommandCode.NoteOn, noteNumber, velocity)
        => OffEvent = new NoteEvent(absoluteTime + duration, channel, MidiCommandCode.NoteOff, noteNumber, 0);

    internal NoteOnEvent(long absoluteTime, int channel, int noteNumber, int velocity)
        : base(absoluteTime, channel, MidiCommandCode.NoteOn, noteNumber, velocity)
    {
    }

    /// <summary>The event that releases the note, or null if the file never did.</summary>
    public NoteEvent? OffEvent { get; internal set; }
}

/// <summary>A controller changing, such as volume, pan or bank select.</summary>
public sealed class ControlChangeEvent : MidiEvent
{
    private int _value;

    /// <summary>Creates a controller change.</summary>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    /// <param name="channel">The channel, 1 to 16.</param>
    /// <param name="controller">The controller.</param>
    /// <param name="value">The new value, 0 to 127.</param>
    public ControlChangeEvent(long absoluteTime, int channel, MidiController controller, int value)
        : base(absoluteTime, channel, MidiCommandCode.ControlChange)
    {
        Controller = controller;
        ControllerValue = value;
    }

    /// <summary>The controller.</summary>
    public MidiController Controller { get; }

    /// <summary>The value, from 0 to 127.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public int ControllerValue
    {
        get => _value;
        set => _value = value is >= 0 and <= 127 ? value : throw new ArgumentOutOfRangeException(nameof(value), "A controller value is from 0 to 127.");
    }

    internal override void WriteTo(Stream stream)
    {
        base.WriteTo(stream);
        stream.WriteByte((byte)Controller);
        stream.WriteByte((byte)ControllerValue);
    }
}

/// <summary>A channel switching to another instrument.</summary>
public sealed class PatchChangeEvent : MidiEvent
{
    /// <summary>Creates a patch change.</summary>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    /// <param name="channel">The channel, 1 to 16.</param>
    /// <param name="patch">The General MIDI program, 0 to 127.</param>
    public PatchChangeEvent(long absoluteTime, int channel, int patch) : base(absoluteTime, channel, MidiCommandCode.PatchChange)
    {
        if (patch is < 0 or > 127) throw new ArgumentOutOfRangeException(nameof(patch), "A program is from 0 to 127.");
        Patch = patch;
    }

    /// <summary>The program, from 0 to 127.</summary>
    public int Patch { get; }

    internal override void WriteTo(Stream stream)
    {
        base.WriteTo(stream);
        stream.WriteByte((byte)Patch);
    }
}

/// <summary>An event that describes the file rather than the music. Channel 1 is used only to fill the field.</summary>
public class MetaEvent : MidiEvent
{
    /// <summary>Creates a meta event.</summary>
    /// <param name="type">The kind.</param>
    /// <param name="data">The bytes it carries.</param>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    public MetaEvent(MetaEventType type, byte[] data, long absoluteTime) : base(absoluteTime, 1, MidiCommandCode.MetaEvent)
    {
        MetaEventType = type;
        Data = data;
    }

    /// <summary>The kind of meta event.</summary>
    public MetaEventType MetaEventType { get; }

    internal byte[] Data { get; }

    internal override void WriteTo(Stream stream)
    {
        stream.WriteByte(0xFF);
        stream.WriteByte((byte)MetaEventType);
        MidiFile.WriteVariable(stream, Data.Length);
        stream.Write(Data);
    }
}

/// <summary>A piece of text: a track name, a marker or a comment.</summary>
public sealed class TextEvent : MetaEvent
{
    /// <summary>Creates a text event.</summary>
    /// <param name="text">The text.</param>
    /// <param name="type">What the text is.</param>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    public TextEvent(string text, MetaEventType type, long absoluteTime)
        : base(type, Encoding.Latin1.GetBytes(text), absoluteTime) => Text = text;

    internal TextEvent(MetaEventType type, byte[] data, long absoluteTime)
        : base(type, data, absoluteTime) => Text = Encoding.Latin1.GetString(data);

    /// <summary>The text.</summary>
    public string Text { get; }
}

/// <summary>The tempo, from then on.</summary>
public sealed class TempoEvent : MetaEvent
{
    /// <summary>Creates a tempo event.</summary>
    /// <param name="microsecondsPerQuarterNote">The length of a beat. 500000 is 120 beats per minute.</param>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    public TempoEvent(int microsecondsPerQuarterNote, long absoluteTime)
        : base(MetaEventType.SetTempo, Bytes(microsecondsPerQuarterNote), absoluteTime)
        => MicrosecondsPerQuarterNote = microsecondsPerQuarterNote;

    /// <summary>The length of a beat, in microseconds.</summary>
    public int MicrosecondsPerQuarterNote { get; }

    /// <summary>The tempo in beats per minute.</summary>
    public double Tempo => 60_000_000.0 / MicrosecondsPerQuarterNote;

    private static byte[] Bytes(int microseconds)
    {
        if (microseconds is < 1 or > 0xFFFFFF) throw new ArgumentOutOfRangeException(nameof(microseconds), "A tempo is from 1 to 16777215 microseconds.");
        return [(byte)(microseconds >> 16), (byte)(microseconds >> 8), (byte)microseconds];
    }
}

/// <summary>The time signature, from then on.</summary>
public sealed class TimeSignatureEvent : MetaEvent
{
    /// <summary>Creates a time signature event.</summary>
    /// <param name="absoluteTime">When it happens, in ticks.</param>
    /// <param name="numerator">Beats in a bar.</param>
    /// <param name="denominator">The note that gets a beat, as a power of two: 2 is a quarter note.</param>
    /// <param name="ticksInMetronomeClick">MIDI clocks in a metronome click.</param>
    /// <param name="no32ndNotesInQuarterNote">32nd notes in a quarter note, normally 8.</param>
    public TimeSignatureEvent(long absoluteTime, int numerator, int denominator, int ticksInMetronomeClick, int no32ndNotesInQuarterNote)
        : base(MetaEventType.TimeSignature,
            [(byte)numerator, (byte)denominator, (byte)ticksInMetronomeClick, (byte)no32ndNotesInQuarterNote], absoluteTime)
    {
    }
}
