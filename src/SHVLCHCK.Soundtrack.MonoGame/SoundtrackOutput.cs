// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Diagnostics;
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
    // About 64 ms of queued audio, to ride out a late wake-up.
    private const int Depth = 6, FallbackDepth = 12;

    private readonly AudioSource _source;
    private readonly float[] _samples = new float[BlockFrames * 2];
    private readonly byte[] _pcm = new byte[BlockFrames * 4];
    private readonly Thread? _thread;
    private DynamicSoundEffectInstance? _fallback;
    private readonly ManualResetEventSlim _stop = new();
    private volatile int _underruns;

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
            Pump(stream);
        })
        { Name = "soundtrack audio", IsBackground = true, Priority = ThreadPriority.Highest };
        _thread.Start();
        // Waits only for the stream to open or fail, so that the fallback can be chosen before returning.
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

    /// <summary>
    /// How many times the dedicated stream has run out of audio, each heard as a gap. Always zero in the
    /// fallback.
    /// </summary>
    public int Underruns => _underruns;

    /// <summary>
    /// Raised on the audio thread when an error stops it, after which the music is silent. The handler
    /// should only record the error: an exception it throws is ignored.
    /// </summary>
    public event Action<Exception>? Failed;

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
        _stop.Set();
        _thread?.Join();
        _fallback?.Dispose();
        _fallback = null;
    }

    private void Pump(OpenAlStream? stream)
    {
        try
        {
            // Without this, macOS wakes the thread late when other apps are busy or in front.
            if (OperatingSystem.IsMacOS()) MacAudioThread.MakeRealTime(TimeSpan.FromSeconds((double)BlockFrames / SongRenderer.SampleRate));
            var checkedAt = Stopwatch.GetTimestamp();
            while (!_stop.IsSet)
            {
                while (stream is not null && stream.HasRoom)
                {
                    Fill();
                    if (stream.Submit(_pcm, SongRenderer.SampleRate)) _underruns++;
                }
                // Headphones unplugged, or the default device changed: close the dead output and open the new one.
                if (Stopwatch.GetElapsedTime(checkedAt) >= TimeSpan.FromMilliseconds(stream is null ? 1000 : 500))
                {
                    checkedAt = Stopwatch.GetTimestamp();
                    if (stream is null || !stream.Connected) stream = Reopen(stream);
                }
                // Wakes at once when the output is disposed.
                _stop.Wait(2);
            }
        }
        // An exception escaping a thread would end the game; music is not worth that.
        catch (Exception e)
        {
            Error = e;
            try { Failed?.Invoke(e); }
            catch (Exception) { /* A faulty handler must not end the game either. */ }
        }
        finally
        {
            try { stream?.Dispose(); }
            catch (Exception) { /* The device may already be gone. */ }
        }
    }

    // Tries once to open the output again. Until it works the music is silent and this is tried every second.
    private static OpenAlStream? Reopen(OpenAlStream? old)
    {
        try { old?.Dispose(); }
        catch (Exception) { /* The device may already be gone. */ }
        try { return new OpenAlStream(Depth); }
        catch (Exception) { return null; }
    }

    private void Fill()
    {
        _source(_samples);
        for (var i = 0; i < _samples.Length; i++)
        {
            // A NaN from a broken effect would turn into a loud click, so it becomes silence.
            var sample = _samples[i];
            var value = float.IsNaN(sample) ? (short)0 : (short)(Math.Clamp(sample, -1f, 1f) * short.MaxValue);
            _pcm[2 * i] = (byte)value;
            _pcm[2 * i + 1] = (byte)(value >> 8);
        }
    }
}
