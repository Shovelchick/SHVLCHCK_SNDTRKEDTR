// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

/// <summary>Writes a very small SoundFont: one looped sine wave as both an instrument and a drum kit.</summary>
internal static class TinySoundFont
{
    public static string Write(string folder)
    {
        const int Period = 100, Length = Period * 40;
        var samples = Bytes(w =>
        {
            for (var i = 0; i < Length; i++) w.Write((short)(12_000 * Math.Sin(Math.Tau * i / Period)));
            w.Write(new byte[92]); // the 46 zero points the format asks for after a sample
        });

        var info = List("INFO",
            Chunk("ifil", Bytes(w => { w.Write((ushort)2); w.Write((ushort)4); })),
            Chunk("isng", Name("EMU8000", 8)),
            Chunk("INAM", Name("Tiny", 6)));
        var data = List("sdta", Chunk("smpl", samples));
        var presets = List("pdta",
            Chunk("phdr", Bytes(w =>
            {
                void Preset(string name, ushort program, ushort bank, ushort bag)
                {
                    w.Write(Name(name, 20));
                    w.Write(program);
                    w.Write(bank);
                    w.Write(bag);
                    w.Write(new byte[12]);
                }
                Preset("Tone", 0, 0, 0);
                Preset("Kit", 0, 128, 1);
                Preset("EOP", 0, 0, 2);
            })),
            Chunk("pbag", Words(0, 0, 1, 0, 2, 0)),
            Chunk("pmod", new byte[10]),
            Chunk("pgen", Words(41, 0, 41, 0, 0, 0)), // 41 names the instrument
            Chunk("inst", Bytes(w =>
            {
                w.Write(Name("Sine", 20));
                w.Write((ushort)0);
                w.Write(Name("EOI", 20));
                w.Write((ushort)1);
            })),
            Chunk("ibag", Words(0, 0, 2, 0)),
            Chunk("imod", new byte[10]),
            Chunk("igen", Words(54, 1, 53, 0, 0, 0)), // loop, then the sample
            Chunk("shdr", Bytes(w =>
            {
                w.Write(Name("Sine", 20));
                foreach (var point in (int[])[0, Length, Period, Length - Period, 44_000]) w.Write(point);
                w.Write((byte)69);
                w.Write((byte)0);
                w.Write((ushort)0);
                w.Write((ushort)1);
                w.Write(Name("EOS", 46));
            })));

        var path = Path.Combine(folder, "tiny.sf2");
        File.WriteAllBytes(path, Chunk("RIFF", [.. "sfbk"u8, .. info, .. data, .. presets]));
        return path;
    }

    private static byte[] Bytes(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true)) write(writer);
        return stream.ToArray();
    }

    private static byte[] Words(params int[] values) => Bytes(w =>
    {
        foreach (var value in values) w.Write((ushort)value);
    });

    private static byte[] Name(string text, int length)
    {
        var bytes = new byte[length];
        Encoding.ASCII.GetBytes(text, bytes);
        return bytes;
    }

    private static byte[] Chunk(string id, byte[] data) => Bytes(w =>
    {
        w.Write(Encoding.ASCII.GetBytes(id));
        w.Write(data.Length);
        w.Write(data);
        if (data.Length % 2 != 0) w.Write((byte)0);
    });

    private static byte[] List(string type, params byte[][] chunks) =>
        Chunk("LIST", [.. Encoding.ASCII.GetBytes(type), .. chunks.SelectMany(c => c)]);
}
