// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using OggVorbisEncoder;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>The audio file formats the engine can write.</summary>
public enum AudioFormat
{
    /// <summary>16-bit PCM WAV.</summary>
    Wav,

    /// <summary>Ogg Vorbis.</summary>
    Ogg,
}

/// <summary>Writes interleaved stereo samples as WAV or Ogg Vorbis, with loop points where given.</summary>
public static class AudioFile
{
    private const int Block = 512;
    private const int Priming = 1024;

    /// <summary>The file extension of a format.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The extension, with its dot.</returns>
    public static string Extension(AudioFormat format) => format == AudioFormat.Wav ? ".wav" : ".ogg";

    /// <summary>Writes a file.</summary>
    /// <param name="path">Where to write.</param>
    /// <param name="format">Which format.</param>
    /// <param name="samples">Interleaved stereo samples.</param>
    /// <param name="sampleRate">Frames per second.</param>
    /// <param name="comment">Text stored in the file.</param>
    /// <param name="loop">First frame of the loop, and the frame after its last.</param>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="comment"/> is null.</exception>
    public static void Write(string path, AudioFormat format, ReadOnlySpan<float> samples, int sampleRate,
        string comment, (int Start, int End)? loop = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(comment);
        // Written beside the real file and renamed when it is whole, so that a file is never left half-written.
        var temporary = path + ".tmp";
        try
        {
            if (format == AudioFormat.Wav) WavFile.Write(temporary, samples, sampleRate, comment, loop);
            else WriteOgg(temporary, samples, sampleRate, comment, loop);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static void WriteOgg(string path, ReadOnlySpan<float> samples, int sampleRate, string comment,
        (int Start, int End)? loop)
    {
        // Keep the quality below 0.6: above it this encoder distorts badly (0 dB signal to noise on a
        // tone). 0.5 measures near 39 dB.
        var info = VorbisInfo.InitVariableBitRate(2, sampleRate, 0.5f);
        var comments = new Comments();
        comments.AddTag("COMMENT", comment);
        if (loop is var (start, end))
        {
            // The tag names several game engines read.
            comments.AddTag("LOOPSTART", start.ToString(System.Globalization.CultureInfo.InvariantCulture));
            comments.AddTag("LOOPLENGTH", (end - start).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var stream = new OggStream(1);
        stream.PacketIn(HeaderPacketBuilder.BuildInfoPacket(info));
        stream.PacketIn(HeaderPacketBuilder.BuildCommentsPacket(comments));
        stream.PacketIn(HeaderPacketBuilder.BuildBooksPacket(info));

        using var file = File.Create(path);
        Flush(stream, file, force: true);

        var state = ProcessingState.Create(info);
        float[][] channels = [new float[Block], new float[Block]];
        // Players of this encoder's output start one block in (checked with a second Ogg Vorbis decoder), so put a block of
        // silence in front. Without it the music would start late and the loop points would be wrong.
        var frames = samples.Length / 2;
        var total = frames + Priming;
        for (var done = 0; done < total; done += Block)
        {
            var count = Math.Min(Block, total - done);
            for (var i = 0; i < count; i++)
            {
                var at = done + i;
                at -= Priming;
                (channels[0][i], channels[1][i]) =
                    at >= 0 ? (samples[at * 2], samples[at * 2 + 1]) : (0f, 0f);
            }
            state.WriteData(channels, count, 0);
            Encode(state, stream, file);
        }
        state.WriteEndOfStream();
        Encode(state, stream, file);
        Flush(stream, file, force: true);
    }

    private static void Encode(ProcessingState state, OggStream stream, Stream file)
    {
        while (!stream.Finished && state.PacketOut(out var packet))
        {
            stream.PacketIn(packet);
            Flush(stream, file, force: false);
        }
    }

    private static void Flush(OggStream stream, Stream file, bool force)
    {
        while (stream.PageOut(out var page, force))
        {
            file.Write(page.Header);
            file.Write(page.Body);
        }
    }
}
