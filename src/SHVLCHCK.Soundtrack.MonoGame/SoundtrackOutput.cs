using Microsoft.Xna.Framework.Audio;
using SHVLCHCK.Soundtrack.Audio;

namespace SHVLCHCK.Soundtrack.MonoGame;

/// <summary>Fills a buffer with 48 kHz interleaved stereo samples.</summary>
public delegate void AudioSource(Span<float> buffer);

/// <summary>
/// Sends an <see cref="AudioSource"/> to the speakers. It normally runs its own thread and OpenAL
/// stream, so a slow game frame does not interrupt the music. Where that is not available it falls
/// back to <see cref="DynamicSoundEffectInstance"/>, which needs <see cref="Update"/> every frame.
/// </summary>
public sealed class SoundtrackOutput : IDisposable
{
    private const int BlockFrames = 512;
    private const int Depth = 3, FallbackDepth = 12;

    private readonly AudioSource _source;
    private readonly float[] _samples = new float[BlockFrames * 2];
    private readonly byte[] _pcm = new byte[BlockFrames * 4];
    private readonly Thread? _thread;
    private DynamicSoundEffectInstance? _fallback;
    private volatile bool _running = true;

    /// <summary>Starts sending audio to the speakers.</summary>
    /// <param name="source">Called on the audio thread to fill each block.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public SoundtrackOutput(AudioSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;

        using var started = new ManualResetEventSlim();
        Exception? failure = null;
        _thread = new Thread(() =>
        {
            OpenAlStream stream;
            try { stream = new OpenAlStream(Depth); }
            catch (Exception e) { failure = e; started.Set(); return; }
            started.Set();
            using (stream) Pump(stream);
        })
        { Name = "soundtrack audio", IsBackground = true, Priority = ThreadPriority.Highest };
        _thread.Start();
        started.Wait();

        if (failure is null) return;
        FallbackReason = failure.Message;
        _fallback = new DynamicSoundEffectInstance(SongRenderer.SampleRate, AudioChannels.Stereo);
        Update();
        _fallback.Play();
    }

    /// <summary>Why the fallback is in use, or null when the dedicated stream is running.</summary>
    public string? FallbackReason { get; }

    /// <summary>An error that stopped the audio thread, or null.</summary>
    public Exception? Error { get; private set; }

    /// <summary>Call once per game frame. It does work only in the fallback.</summary>
    public void Update()
    {
        if (_fallback is null) return;
        while (_fallback.PendingBufferCount < FallbackDepth)
        {
            Fill();
            _fallback.SubmitBuffer(_pcm);
        }
    }

    /// <summary>Stops the audio thread and releases the output.</summary>
    public void Dispose()
    {
        _running = false;
        _thread?.Join();
        _fallback?.Dispose();
        _fallback = null;
    }

    private void Pump(OpenAlStream stream)
    {
        try
        {
            while (_running)
            {
                while (stream.HasRoom)
                {
                    Fill();
                    stream.Submit(_pcm, SongRenderer.SampleRate);
                }
                Thread.Sleep(2);
            }
        }
        // An exception escaping a thread would end the game; music is not worth that.
        catch (Exception e) { Error = e; }
    }

    private void Fill()
    {
        _source(_samples);
        for (var i = 0; i < _samples.Length; i++)
        {
            var value = (short)(Math.Clamp(_samples[i], -1f, 1f) * short.MaxValue);
            _pcm[2 * i] = (byte)value;
            _pcm[2 * i + 1] = (byte)(value >> 8);
        }
    }
}
