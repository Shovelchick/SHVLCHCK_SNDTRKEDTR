// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class OggVorbisDecoderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private DecodedAudio RoundTrip(float[] samples, int rate = 48_000, (int, int)? loop = null)
    {
        var path = Path.Combine(_folder, "t.ogg");
        AudioFile.Write(path, AudioFormat.Ogg, samples, rate, "note", loop);
        return OggVorbisDecoder.Decode(path);
    }

    private static double Snr(float[] reference, float[] decoded)
    {
        double signal = 0, noise = 0;
        for (var i = 0; i < reference.Length; i++)
        {
            signal += (double)reference[i] * reference[i];
            noise += Math.Pow(reference[i] - decoded[i], 2);
        }
        return 10 * Math.Log10(signal / Math.Max(noise, 1e-20));
    }

    [Fact]
    public void ADecodedFileHasItsLengthRateChannelsAndTags()
    {
        var samples = new float[48_000 * 2];
        for (var i = 0; i < samples.Length; i++) samples[i] = 0.5f * MathF.Sin(MathF.Tau * 440 * (i / 2) / 48_000);
        var audio = RoundTrip(samples, 48_000, (100, 40_000));

        Assert.Equal((2, 48_000, 48_000), (audio.Channels, audio.SampleRate, audio.Frames));
        Assert.Equal("note", audio.Tags["COMMENT"]);
        Assert.Equal("100", audio.Tags["LOOPSTART"]);
        Assert.Equal("39900", audio.Tags["LOOPLENGTH"]);
        Assert.True(Snr(samples, audio.Samples) > 30);
    }

    [Fact]
    public void LoudBurstsAfterSilenceDecodeThroughBlockSizeChanges()
    {
        // Silence, then clicks and noise: the encoder switches between its short and long blocks here.
        var random = new Random(7);
        var samples = new float[44_100 * 2 * 2];
        for (var frame = 22_050; frame < 22_050 + 3000; frame++)
            samples[frame * 2] = samples[frame * 2 + 1] = (float)(random.NextDouble() - 0.5) * 0.6f;
        for (var frame = 40_000; frame < 40_020; frame++) samples[frame * 2] = 0.8f;
        var audio = RoundTrip(samples, 44_100);

        Assert.Equal(samples.Length, audio.Samples.Length);
        // White noise is coded coarsely, so the check is that sound is where it was and not elsewhere.
        Assert.True(Snr(samples, audio.Samples) > 3);
        Assert.All(audio.Samples.Take(40_000), s => Assert.InRange(s, -0.05f, 0.05f));
        Assert.True(audio.Samples.Skip(44_100).Take(6000).Max(s => Math.Abs(s)) > 0.2f);
        Assert.True(audio.Samples.Skip(79_900).Take(200).Max(s => Math.Abs(s)) > 0.3f);
    }

    [Fact]
    public void ChannelsKeepTheirOwnSound()
    {
        var samples = new float[48_000 * 2];
        for (var i = 0; i < 48_000; i++)
        {
            samples[i * 2] = 0.5f * MathF.Sin(MathF.Tau * 330 * i / 48_000);
            samples[i * 2 + 1] = 0.25f * MathF.Sin(MathF.Tau * 1200 * i / 48_000);
        }
        var audio = RoundTrip(samples);
        Assert.True(Snr(samples, audio.Samples) > 25);
    }

    [Fact]
    public void AnEmptyFileDecodesToNoSamples()
    {
        var audio = RoundTrip([]);
        Assert.Equal(0, audio.Frames);
    }

    [Fact]
    public void ThingsThatAreNotOggVorbisAreRefused()
    {
        Assert.Throws<InvalidDataException>(() => OggVorbisDecoder.Decode([1, 2, 3]));
        Assert.Throws<InvalidDataException>(() => OggVorbisDecoder.Decode(new byte[100]));
        var path = Path.Combine(_folder, "w.wav");
        AudioFile.Write(path, AudioFormat.Wav, new float[200], 48_000, "c");
        Assert.Throws<InvalidDataException>(() => OggVorbisDecoder.Decode(path));
        Assert.Throws<ArgumentNullException>(() => OggVorbisDecoder.Decode((byte[])null!));
    }


    [Fact]
    public void DamagedFilesAreRefusedWithInvalidDataAndNothingElse()
    {
        var path = Path.Combine(_folder, "t.ogg");
        var tone = new float[4800 * 2];
        for (var i = 0; i < tone.Length; i++) tone[i] = 0.4f * MathF.Sin(MathF.Tau * 300 * (i / 2) / 48_000);
        AudioFile.Write(path, AudioFormat.Ogg, tone, 48_000, "c", (10, 4000));
        var original = File.ReadAllBytes(path);

        // Sizes that are far larger than the file: the vendor text, then the number of comments.
        var comment = original.AsSpan().IndexOf("\u0003vorbis"u8);
        foreach (var at in new[] { comment + 7, comment + 7 + 4 + 4 })
        {
            var bytes = (byte[])original.Clone();
            bytes.AsSpan(at, 4).Fill(0xFF);
            try { OggVorbisDecoder.Decode(bytes); }
            catch (InvalidDataException) { }
        }

        var random = new Random(3);
        for (var run = 0; run < 1500; run++)
        {
            var bytes = (byte[])original.Clone();
            for (var k = 0; k <= run % 4; k++) bytes[random.Next(run % 2 == 0 ? Math.Min(600, bytes.Length) : bytes.Length)] = (byte)random.Next(256);
            try { OggVorbisDecoder.Decode(bytes); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void ADecodedFileHoldsExactlyTheSamplesTheLastPageSays()
    {
        // The decoder writes into one array sized from the last page, so a file that ends mid-block must not come out
        // longer or shorter than its length, and a file with a nonsense last page must still decode.
        var samples = new float[48_017 * 2];
        for (var i = 0; i < samples.Length; i++) samples[i] = 0.3f * MathF.Sin(MathF.Tau * 220 * (i / 2) / 48_000);
        var audio = RoundTrip(samples);
        Assert.Equal(48_017, audio.Frames);

        var path = Path.Combine(_folder, "t.ogg");
        var bytes = File.ReadAllBytes(path);
        var last = bytes.AsSpan().LastIndexOf("OggS"u8);
        BitConverter.GetBytes(long.MaxValue).CopyTo(bytes, last + 6);
        var nonsense = OggVorbisDecoder.Decode(bytes);
        Assert.InRange(nonsense.Frames, 48_017, 49_100);
    }

    [Fact]
    public void ACutOffFileDoesNotCrash()
    {
        var path = Path.Combine(_folder, "t.ogg");
        AudioFile.Write(path, AudioFormat.Ogg, new float[48_000 * 2], 48_000, "c");
        var bytes = File.ReadAllBytes(path);
        foreach (var length in new[] { 10, 60, 200, bytes.Length / 2 })
        {
            try { OggVorbisDecoder.Decode(bytes[..length]); }
            catch (InvalidDataException) { }
        }
    }
}
