// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;
using System.Text;

namespace SHVLCHCK.Soundtrack.Audio.Midi;

/// <summary>
/// Reads and writes standard MIDI files, as laid out in the MIDI 1.0 specification: a header chunk,
/// then a chunk per track of delta-timed events.
/// </summary>
public sealed class MidiFile
{
    private MidiFile(MidiEventCollection events) => Events = events;

    /// <summary>The tracks of the file.</summary>
    public MidiEventCollection Events { get; }

    /// <summary>The ticks in a beat. Negative if the file is timed in frames, which is not supported.</summary>
    public int DeltaTicksPerQuarterNote { get; private init; }

    /// <summary>Reads a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="strictChecking">Reserved: the reader always accepts files whose chunks are a little off.</param>
    /// <exception cref="InvalidDataException">The file is not a MIDI file, or is cut short.</exception>
    public MidiFile(string path, bool strictChecking = true) : this(Read(File.ReadAllBytes(path), out var ticks))
        => DeltaTicksPerQuarterNote = ticks;

    private static MidiEventCollection Read(byte[] bytes, out int ticks)
    {
        var at = 0;
        if (bytes.Length < 14 || !Tag(bytes, 0, "MThd")) throw new InvalidDataException("The file is not a MIDI file.");
        var headerLength = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(4));
        if (headerLength < 6 || headerLength > bytes.Length - 8) throw new InvalidDataException("The MIDI header is damaged.");
        var type = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(8));
        var tracks = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(10));
        ticks = BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(12));
        var events = new MidiEventCollection(Math.Min((int)type, 2), ticks > 0 ? ticks : 1);
        at = 8 + headerLength;

        while (events.Tracks < tracks)
        {
            if (at + 8 > bytes.Length) throw new InvalidDataException("The MIDI file is cut short.");
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(at + 4));
            var start = at + 8;
            if (length > bytes.Length - start) throw new InvalidDataException("The MIDI file is cut short.");
            var isTrack = Tag(bytes, at, "MTrk");
            at = start + (int)length;
            if (isTrack) ReadTrack(bytes[start..(start + (int)length)], events.AddTrack());
        }
        return events;
    }

    private static bool Tag(byte[] bytes, int at, string tag) =>
        bytes.AsSpan(at, 4).SequenceEqual(Encoding.ASCII.GetBytes(tag));

    private static void ReadTrack(byte[] data, IList<MidiEvent> track)
    {
        var at = 0;
        long time = 0;
        var status = 0;
        // Notes that have started and not yet stopped, oldest first.
        var open = new List<NoteOnEvent>();

        byte Next() => at < data.Length ? data[at++] : throw new InvalidDataException("The MIDI file is cut short.");
        int Variable()
        {
            var value = 0;
            for (var i = 0; i < 4; i++)
            {
                var b = Next();
                value = value << 7 | (b & 0x7F);
                if ((b & 0x80) == 0) return value;
            }
            throw new InvalidDataException("A MIDI time is too long.");
        }

        while (at < data.Length)
        {
            time += Variable();
            var first = Next();
            if (first >= 0x80) status = first;
            else if (status == 0) throw new InvalidDataException("A MIDI event has no status.");
            else at--;

            if (status == 0xFF)
            {
                var type = Next();
                var length = Variable();
                if (length > data.Length - at) throw new InvalidDataException("The MIDI file is cut short.");
                var payload = data[at..(at + length)];
                at += length;
                status = 0; // running status does not carry over a meta event
                if (type == (byte)MetaEventType.EndTrack) break;
                track.Add(type switch
                {
                    (byte)MetaEventType.SetTempo when length == 3 && (payload[0] | payload[1] | payload[2]) != 0 =>
                        new TempoEvent(payload[0] << 16 | payload[1] << 8 | payload[2], time),
                    >= 1 and <= 9 => new TextEvent((MetaEventType)type, payload, time),
                    _ => new MetaEvent((MetaEventType)type, payload, time),
                });
                continue;
            }
            if (status is 0xF0 or 0xF7)
            {
                var length = Variable();
                if (length > data.Length - at) throw new InvalidDataException("The MIDI file is cut short.");
                at += length;
                status = 0;
                continue;
            }
            if (status >= 0xF0) throw new InvalidDataException("A MIDI event is not valid here.");

            var command = status & 0xF0;
            var channel = (status & 0x0F) + 1;
            switch (command)
            {
                case 0x80 or 0x90:
                {
                    var note = Next() & 0x7F;
                    var velocity = Next() & 0x7F;
                    if (command == 0x90)
                    {
                        var on = new NoteOnEvent(time, channel, note, velocity);
                        track.Add(on);
                        if (velocity > 0) { open.Add(on); break; }
                    }
                    else track.Add(new NoteEvent(time, channel, MidiCommandCode.NoteOff, note, velocity));

                    // A release ends the oldest note on the same channel and pitch.
                    var index = open.FindIndex(o => o.Channel == channel && o.NoteNumber == note);
                    if (index >= 0)
                    {
                        open[index].OffEvent = new NoteEvent(time, channel, MidiCommandCode.NoteOff, note, 0);
                        open.RemoveAt(index);
                    }
                    break;
                }
                case 0xB0:
                    track.Add(new ControlChangeEvent(time, channel, (MidiController)(Next() & 0x7F), Next() & 0x7F));
                    break;
                case 0xC0:
                    track.Add(new PatchChangeEvent(time, channel, Next() & 0x7F));
                    break;
                case 0xD0:
                    Next(); // channel pressure
                    break;
                default: // key pressure, other controllers' two bytes, pitch bend
                    Next();
                    Next();
                    break;
            }
        }
    }

    /// <summary>Writes the tracks as a MIDI file. Call <see cref="MidiEventCollection.PrepareForExport"/> first.</summary>
    /// <param name="path">Where to write.</param>
    /// <param name="events">The tracks.</param>
    public static void Export(string path, MidiEventCollection events)
    {
        ArgumentNullException.ThrowIfNull(events);
        using var stream = new MemoryStream();
        stream.Write("MThd"u8);
        WriteInt(stream, 6);
        WriteShort(stream, events.FileType);
        WriteShort(stream, events.Tracks);
        WriteShort(stream, events.DeltaTicksPerQuarterNote);

        for (var t = 0; t < events.Tracks; t++)
        {
            using var body = new MemoryStream();
            long previous = 0;
            foreach (var e in events[t])
            {
                WriteVariable(body, (int)Math.Max(0, e.AbsoluteTime - previous));
                previous = Math.Max(previous, e.AbsoluteTime);
                e.WriteTo(body);
            }
            stream.Write("MTrk"u8);
            WriteInt(stream, (int)body.Length);
            body.WriteTo(stream);
        }
        File.WriteAllBytes(path, stream.ToArray());
    }

    internal static void WriteVariable(Stream stream, int value)
    {
        if (value is < 0 or > 0x0FFFFFFF) throw new ArgumentOutOfRangeException(nameof(value), "A MIDI time or length is too large.");
        Span<byte> bytes = stackalloc byte[4];
        var count = 0;
        bytes[count++] = (byte)(value & 0x7F);
        for (value >>= 7; value > 0; value >>= 7) bytes[count++] = (byte)(value & 0x7F | 0x80);
        for (var i = count - 1; i >= 0; i--) stream.WriteByte(bytes[i]);
    }

    private static void WriteInt(Stream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        stream.Write(bytes);
    }

    private static void WriteShort(Stream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(bytes, (short)value);
        stream.Write(bytes);
    }
}
