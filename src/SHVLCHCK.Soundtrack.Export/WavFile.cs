// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>Writes 16-bit stereo WAV with a comment and, optionally, loop points that game tools read.</summary>
internal static class WavFile
{
    public static void Write(string path, ReadOnlySpan<float> samples, int sampleRate, string comment,
        (int Start, int End)? loop)
    {
        using var writer = new BinaryWriter(File.Create(path));
        var text = Encoding.ASCII.GetBytes(comment + "\0");
        var paddedText = text.Length + (text.Length & 1);
        var dataBytes = samples.Length * 2;
        var riffBytes = 4 + (8 + 16) + (8 + dataBytes) + (8 + 4 + 8 + paddedText) + (loop is null ? 0 : 8 + 60);

        void Id(string id) => writer.Write(Encoding.ASCII.GetBytes(id));

        Id("RIFF"); writer.Write(riffBytes); Id("WAVE");

        Id("fmt "); writer.Write(16);
        writer.Write((short)1); writer.Write((short)2);
        writer.Write(sampleRate); writer.Write(sampleRate * 4);
        writer.Write((short)4); writer.Write((short)16);

        Id("data"); writer.Write(dataBytes);
        foreach (var sample in samples) writer.Write((short)(Math.Clamp(sample, -1f, 1f) * short.MaxValue));

        Id("LIST"); writer.Write(4 + 8 + paddedText); Id("INFO");
        Id("ICMT"); writer.Write(text.Length); writer.Write(text);
        if (paddedText != text.Length) writer.Write((byte)0);

        if (loop is not { } points) return;
        Id("smpl"); writer.Write(60);
        writer.Write(0); writer.Write(0);                     // manufacturer, product
        writer.Write(1_000_000_000 / sampleRate);             // sample period in nanoseconds
        writer.Write(60); writer.Write(0);                    // root note, pitch fraction
        writer.Write(0); writer.Write(0);                     // SMPTE format and offset
        writer.Write(1); writer.Write(0);                     // one loop, no extra data
        writer.Write(0); writer.Write(0);                     // loop id, forward
        writer.Write(points.Start); writer.Write(points.End - 1); // last frame is included
        writer.Write(0); writer.Write(0);                     // fraction, repeat forever
    }
}
