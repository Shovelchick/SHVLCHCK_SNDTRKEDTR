// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;

namespace SHVLCHCK.Soundtrack.Export.Tests;

/// <summary>What a test needs from a WAV file: its format and its sample bytes.</summary>
internal sealed record TestWav(int SampleRate, int Channels, int BitsPerSample, byte[] Data)
{
    /// <summary>The length of the audio.</summary>
    public TimeSpan TotalTime => TimeSpan.FromSeconds((double)Data.Length / (SampleRate * Channels * BitsPerSample / 8));

    /// <summary>Reads the format and data chunks of a PCM WAV file.</summary>
    public static TestWav Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
        (int Rate, int Channels, int Bits)? format = null;
        var at = 12;
        while (at + 8 <= bytes.Length)
        {
            var id = System.Text.Encoding.ASCII.GetString(bytes, at, 4);
            var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at + 4));
            var body = at + 8;
            if (id == "fmt ")
                format = (BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(body + 4)),
                    BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(body + 2)),
                    BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(body + 14)));
            else if (id == "data" && format is { } f)
                return new TestWav(f.Rate, f.Channels, f.Bits, bytes.AsSpan(body, Math.Min(size, bytes.Length - body)).ToArray());
            at = body + size + (size & 1);
        }
        throw new InvalidDataException("No audio found in the WAV file.");
    }
}
