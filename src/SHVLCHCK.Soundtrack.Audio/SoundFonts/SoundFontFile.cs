// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text;

namespace SHVLCHCK.Soundtrack.Audio.SoundFonts;

/// <summary>One recorded sample in a SoundFont, and where its loop is.</summary>
internal sealed record SampleHeader(string Name, int Start, int End, int StartLoop, int EndLoop, int SampleRate,
    int OriginalPitch, int PitchCorrection);

/// <summary>
/// The settings of one zone: the generators it sets, by SoundFont generator number, and the key and velocity
/// ranges it covers. A zone whose <see cref="Link"/> is -1 is the global zone, which supplies defaults.
/// </summary>
internal sealed class Zone
{
    public const int Unset = int.MinValue;

    public int KeyLow = 0, KeyHigh = 127, VelLow = 0, VelHigh = 127;
    public int Link = -1;
    public readonly int[] Generators = [.. Enumerable.Repeat(Unset, SoundFontFile.GeneratorCount)];

    public bool Covers(int key, int velocity) =>
        key >= KeyLow && key <= KeyHigh && velocity >= VelLow && velocity <= VelHigh;
}

internal sealed record Instrument(string Name, Zone? Global, Zone[] Zones);

internal sealed record Preset(string Name, int Number, int Bank, Zone? Global, Zone[] Zones);

/// <summary>
/// A SoundFont 2 file, read from the layout in the SoundFont 2.04 technical specification: a RIFF file with
/// the 16-bit samples, and tables of presets, instruments and samples that say how to play them.
/// </summary>
internal sealed class SoundFontFile
{
    public const int GeneratorCount = 64;

    public const int InstrumentGenerator = 41, KeyRange = 43, VelocityRange = 44, SampleId = 53;

    private SoundFontFile(short[] samples, SampleHeader[] headers, Instrument[] instruments, Preset[] presets)
        => (Samples, Headers, Instruments, Presets) = (samples, headers, instruments, presets);

    public short[] Samples { get; }

    public SampleHeader[] Headers { get; }

    public Instrument[] Instruments { get; }

    public Preset[] Presets { get; }

    /// <summary>Reads a SoundFont.</summary>
    /// <exception cref="InvalidDataException">The file is not a usable SoundFont.</exception>
    /// <exception cref="EndOfStreamException">The file ends before its chunks do.</exception>
    public static SoundFontFile Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        using var reader = new BinaryReader(stream, Encoding.ASCII);

        if (Id(reader) != "RIFF") throw new InvalidDataException("The file is not a RIFF file.");
        var riffEnd = Math.Min(stream.Length, 8L + reader.ReadUInt32());
        if (Id(reader) != "sfbk") throw new InvalidDataException("The file is not a SoundFont.");

        short[]? samples = null;
        Dictionary<string, byte[]> tables = [];
        while (stream.Position + 8 <= riffEnd)
        {
            var id = Id(reader);
            var size = reader.ReadUInt32();
            var end = stream.Position + size + (size & 1);
            if (end > stream.Length) throw new EndOfStreamException("The SoundFont is cut short.");
            if (id == "LIST")
            {
                var kind = Id(reader);
                while (stream.Position + 8 <= end)
                {
                    var chunk = Id(reader);
                    var length = reader.ReadUInt32();
                    var next = stream.Position + length + (length & 1);
                    if (next > stream.Length) throw new EndOfStreamException("The SoundFont is cut short.");
                    if (kind == "sdta" && chunk == "smpl")
                    {
                        samples = new short[length / 2];
                        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(samples.AsSpan()));
                        if (!BitConverter.IsLittleEndian)
                            for (var i = 0; i < samples.Length; i++) samples[i] = System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(samples[i]);
                    }
                    else if (kind == "pdta") tables[chunk] = reader.ReadBytes((int)length);
                    stream.Position = next;
                }
            }
            stream.Position = end;
        }

        if (samples is null) throw new InvalidDataException("The SoundFont has no samples.");
        foreach (var name in new[] { "phdr", "pbag", "pgen", "inst", "ibag", "igen", "shdr" })
            if (!tables.ContainsKey(name)) throw new InvalidDataException($"The SoundFont has no {name} table.");

        var headers = Headers_(tables["shdr"], samples.Length);
        var instruments = Instruments_(tables["inst"], tables["ibag"], tables["igen"], headers.Length);
        var presets = Presets_(tables["phdr"], tables["pbag"], tables["pgen"], instruments.Length);
        return new SoundFontFile(samples, headers, instruments, presets);
    }

    private static string Id(BinaryReader reader) => Encoding.ASCII.GetString(reader.ReadBytes(4) is { Length: 4 } bytes
        ? bytes : throw new EndOfStreamException());

    private static string Name(ReadOnlySpan<byte> bytes)
    {
        var end = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(end < 0 ? bytes : bytes[..end]);
    }

    private static int U16(byte[] b, int at) => b[at] | b[at + 1] << 8;

    private static long U32(byte[] b, int at) => (uint)(b[at] | b[at + 1] << 8 | b[at + 2] << 16 | b[at + 3] << 24);

    private static SampleHeader[] Headers_(byte[] table, int sampleCount)
    {
        const int Size = 46;
        var count = table.Length / Size - 1; // the last record only ends the list
        var result = new SampleHeader[Math.Max(0, count)];
        for (var i = 0; i < result.Length; i++)
        {
            var at = i * Size;
            var start = (int)Math.Min(U32(table, at + 20), sampleCount);
            var end = (int)Math.Clamp(U32(table, at + 24), start, sampleCount);
            var loopStart = (int)Math.Clamp(U32(table, at + 28), start, end);
            var loopEnd = (int)Math.Clamp(U32(table, at + 32), loopStart, end);
            result[i] = new SampleHeader(Name(table.AsSpan(at, 20)), start, end, loopStart, loopEnd,
                (int)U32(table, at + 36), table[at + 40], (sbyte)table[at + 41]);
        }
        return result;
    }

    // Reads the generators of one bag (zone) from the generator list.
    private static Zone ReadZone(byte[] generators, int from, int to, int linkOperator)
    {
        var zone = new Zone();
        for (var g = from; g < to && (g + 1) * 4 <= generators.Length; g++)
        {
            var at = g * 4;
            var oper = U16(generators, at);
            var lo = generators[at + 2];
            var hi = generators[at + 3];
            var amount = (short)(lo | hi << 8);
            if (oper == KeyRange) (zone.KeyLow, zone.KeyHigh) = (lo, hi);
            else if (oper == VelocityRange) (zone.VelLow, zone.VelHigh) = (lo, hi);
            else if (oper == linkOperator) zone.Link = (ushort)amount;
            else if (oper < GeneratorCount) zone.Generators[oper] = amount;
        }
        return zone;
    }

    // Splits a run of bags into its global zone, if the first has no link, and the zones that do play something.
    private static (Zone? Global, Zone[] Zones) ReadZones(byte[] bags, byte[] generators, int firstBag, int lastBag,
        int linkOperator, int linkLimit)
    {
        var zones = new List<Zone>();
        Zone? global = null;
        for (var b = firstBag; b < lastBag && (b + 2) * 4 <= bags.Length; b++)
        {
            var zone = ReadZone(generators, U16(bags, b * 4), U16(bags, (b + 1) * 4), linkOperator);
            if (zone.Link < 0)
            {
                if (b == firstBag) global = zone;
            }
            else if (zone.Link < linkLimit) zones.Add(zone);
        }
        return (global, [.. zones]);
    }

    private static Instrument[] Instruments_(byte[] table, byte[] bags, byte[] generators, int sampleCount)
    {
        const int Size = 22;
        var count = Math.Max(0, table.Length / Size - 1);
        var result = new Instrument[count];
        for (var i = 0; i < count; i++)
        {
            var (global, zones) = ReadZones(bags, generators, U16(table, i * Size + 20), U16(table, (i + 1) * Size + 20),
                SampleId, sampleCount);
            result[i] = new Instrument(Name(table.AsSpan(i * Size, 20)), global, zones);
        }
        return result;
    }

    private static Preset[] Presets_(byte[] table, byte[] bags, byte[] generators, int instrumentCount)
    {
        const int Size = 38;
        var count = Math.Max(0, table.Length / Size - 1);
        var result = new Preset[count];
        for (var i = 0; i < count; i++)
        {
            var at = i * Size;
            var (global, zones) = ReadZones(bags, generators, U16(table, at + 24), U16(table, at + Size + 24),
                InstrumentGenerator, instrumentCount);
            result[i] = new Preset(Name(table.AsSpan(at, 20)), U16(table, at + 20), U16(table, at + 22), global, zones);
        }
        return result;
    }
}
