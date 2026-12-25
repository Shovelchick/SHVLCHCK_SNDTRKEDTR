// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;
using SHVLCHCK.Soundtrack.Audio;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>Reads the audio files of a game pack, WAV or Ogg Vorbis, into 16 bit stereo samples.</summary>
public static class PackAudio
{
    /// <summary>Reads one audio file of a pack. The format is recognised from the file's contents, not its name.</summary>
    /// <param name="pack">The pack folder, or a <c>.sndtrk</c> file.</param>
    /// <param name="relative">The file's name within the pack, as the manifest gives it.</param>
    /// <returns>Interleaved stereo samples, and the sample rate.</returns>
    /// <exception cref="InvalidDataException">The file is missing, or is not a 16 bit stereo WAV or an Ogg Vorbis file.</exception>
    public static (short[] Samples, int SampleRate) Read(string pack, string relative) =>
        Read(PackManifest.ReadFile(pack, relative), relative);

    /// <summary>Reads the bytes of an audio file of a pack.</summary>
    /// <param name="bytes">The whole file.</param>
    /// <param name="name">The file's name, for error messages.</param>
    /// <returns>Interleaved stereo samples, and the sample rate.</returns>
    /// <exception cref="InvalidDataException">The data is not a 16 bit stereo WAV or an Ogg Vorbis file.</exception>
    public static (short[] Samples, int SampleRate) Read(byte[] bytes, string name)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return bytes.AsSpan().StartsWith("OggS"u8) ? ReadOgg(bytes, name) : ReadWav(bytes, name);
    }

    /// <summary>True if the file name is one of an Ogg Vorbis file.</summary>
    /// <param name="name">The file name.</param>
    public static bool IsOgg(string name) => name.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase);

    // The whole file is decoded at once, then kept as 16 bit samples, which take the same room as the WAV file would.
    private static (short[], int) ReadOgg(byte[] bytes, string name)
    {
        DecodedAudio audio;
        try { audio = OggVorbisDecoder.Decode(bytes); }
        catch (InvalidDataException e) { throw new InvalidDataException($"{Path.GetFileName(name)} cannot be read: {e.Message}", e); }
        if (audio.Channels is not (1 or 2))
            throw new InvalidDataException($"{Path.GetFileName(name)} is not a mono or stereo Ogg Vorbis file.");

        var frames = audio.Frames;
        var samples = new short[frames * 2];
        for (var i = 0; i < frames; i++)
        {
            var left = audio.Samples[i * audio.Channels];
            var right = audio.Channels == 2 ? audio.Samples[i * 2 + 1] : left;
            samples[i * 2] = ToShort(left);
            samples[i * 2 + 1] = ToShort(right);
        }
        return (samples, audio.SampleRate);

        static short ToShort(float sample) => (short)Math.Clamp((int)MathF.Round(sample * 32768f), short.MinValue, short.MaxValue);
    }

    // Reads the 16 bit stereo WAV files the exporter writes.
    private static (short[], int) ReadWav(byte[] bytes, string name)
    {
        ReadOnlySpan<byte> file = bytes;
        if (file.Length >= 12 && file[..4].SequenceEqual("RIFF"u8) && file[8..12].SequenceEqual("WAVE"u8))
        {
            var stereo16 = false;
            var rate = 0;
            for (var at = 12; at + 8 <= file.Length;)
            {
                var id = file.Slice(at, 4);
                var size = BinaryPrimitives.ReadInt32LittleEndian(file[(at + 4)..]);
                if (size < 0 || size > file.Length - at - 8) break;
                var body = file.Slice(at + 8, size);
                if (id.SequenceEqual("fmt "u8) && size >= 16)
                {
                    stereo16 = BinaryPrimitives.ReadInt16LittleEndian(body) == 1
                        && BinaryPrimitives.ReadInt16LittleEndian(body[2..]) == 2
                        && BinaryPrimitives.ReadInt16LittleEndian(body[14..]) == 16;
                    rate = BinaryPrimitives.ReadInt32LittleEndian(body[4..]);
                }
                else if (id.SequenceEqual("data"u8) && stereo16)
                {
                    var samples = new short[size / 2];
                    for (var i = 0; i < samples.Length; i++)
                        samples[i] = BinaryPrimitives.ReadInt16LittleEndian(body[(i * 2)..]);
                    return (samples, rate);
                }
                at += 8 + size + (size & 1);
            }
        }
        throw new InvalidDataException($"{Path.GetFileName(name)} is not a 16 bit stereo WAV or an Ogg Vorbis file.");
    }
}
