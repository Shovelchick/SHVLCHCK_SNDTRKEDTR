using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using NAudio.Wave;

// Streams a quiet 440 Hz tone two ways and listens to the system mix (loopback) for latency and gaps.
// Nothing captured is written to disk.
const int Rate = 48_000, Block = 512;

// Creating any sound object makes MonoGame open its audio device and OpenAL context.
using var keepDevice = new DynamicSoundEffectInstance(Rate, AudioChannels.Stereo);

Console.WriteLine("mode      depth  game stall  GC load   latency ms  gaps  longest gap ms");
foreach (var (stallMs, gc) in new[] { (0, false), (100, false), (0, true) })
foreach (var mode in new[] { "monogame", "openal" })
foreach (var depth in new[] { 3, 6, 12 })
{
    var r = Run(mode, depth, stallMs, gc);
    Console.WriteLine($"{mode,-9} {depth,5}  {stallMs,7} ms  {(gc ? "yes" : "no"),7}   {r.Latency,10:F0}  {r.Gaps,4}  {r.Longest,14:F0}");
    Thread.Sleep(300);
}

static (double Latency, int Gaps, double Longest) Run(string mode, int depth, int stallMs, bool gcLoad)
{
    var clock = Stopwatch.StartNew();
    var heard = new List<float>(Rate * 8);
    var onsetHeardAt = double.NaN;
    var onsetIndex = -1;
    using var capture = new WasapiLoopbackCapture();
    var format = capture.WaveFormat;
    capture.DataAvailable += (_, e) =>
    {
        var now = clock.Elapsed.TotalSeconds;
        var frames = e.BytesRecorded / format.BlockAlign;
        for (var i = 0; i < frames; i++)
        {
            var sample = BitConverter.ToSingle(e.Buffer, i * format.BlockAlign);
            heard.Add(sample);
            if (onsetIndex < 0 && Math.Abs(sample) > 0.005f)
            {
                onsetIndex = heard.Count - 1;
                onsetHeardAt = now - (frames - i) / (double)format.SampleRate;
            }
        }
    };
    capture.StartRecording();

    const double ToneStart = 0.5, ToneEnd = 3.5;
    var phase = 0.0;
    var toneSubmittedAt = double.NaN;
    var pcm = new byte[Block * 4];

    void Fill()
    {
        var t = clock.Elapsed.TotalSeconds;
        var on = t >= ToneStart;
        if (on && double.IsNaN(toneSubmittedAt)) toneSubmittedAt = t;
        for (var i = 0; i < Block; i++)
        {
            var value = on ? (short)(Math.Sin(phase) * 0.03 * short.MaxValue) : (short)0;
            if (on) phase += 2 * Math.PI * 440 / Rate;
            pcm[i * 4] = pcm[i * 4 + 2] = (byte)value;
            pcm[i * 4 + 1] = pcm[i * 4 + 3] = (byte)(value >> 8);
        }
    }

    var running = true;
    var load = new Thread(() =>
    {
        var keep = new object[20_000];
        var i = 0;
        while (Volatile.Read(ref running)) keep[i++ % keep.Length] = new byte[4096];
    }) { IsBackground = true };
    if (gcLoad) load.Start();

    DynamicSoundEffectInstance? instance = null;
    Thread? audio = null;
    if (mode == "monogame")
    {
        instance = new DynamicSoundEffectInstance(Rate, AudioChannels.Stereo);
        while (instance.PendingBufferCount < depth) { Fill(); instance.SubmitBuffer(pcm); }
        instance.Play();
    }
    else
    {
        audio = new Thread(() =>
        {
            using var stream = new OpenAlStream(depth);
            while (Volatile.Read(ref running))
            {
                while (stream.HasRoom) { Fill(); stream.Submit(pcm, Rate); }
                Thread.Sleep(2);
            }
        }) { Priority = ThreadPriority.Highest, IsBackground = true };
        audio.Start();
    }

    // A stand-in for a 60 Hz game loop, with an optional hitch once a second.
    var nextStall = 1.0;
    while (clock.Elapsed.TotalSeconds < ToneEnd)
    {
        FrameworkDispatcher.Update();
        if (instance is not null)
            while (instance.PendingBufferCount < depth) { Fill(); instance.SubmitBuffer(pcm); }
        if (stallMs > 0 && clock.Elapsed.TotalSeconds >= nextStall) { Thread.Sleep(stallMs); nextStall += 1; }
        Thread.Sleep(16);
    }

    capture.StopRecording();
    Volatile.Write(ref running, false);
    audio?.Join();
    if (gcLoad) load.Join();
    instance?.Stop();
    instance?.Dispose();
    Thread.Sleep(100);

    if (onsetIndex < 0) return (double.NaN, -1, -1);

    // A gap is a 2 ms window of silence inside the tone. The last 100 ms are ignored.
    var window = format.SampleRate / 500;
    var end = Math.Min(heard.Count, onsetIndex + (int)((ToneEnd - ToneStart - 0.3) * format.SampleRate));
    int gaps = 0, run = 0, longest = 0;
    for (var start = onsetIndex; start + window <= end; start += window)
    {
        var peak = 0f;
        for (var i = start; i < start + window; i++) peak = Math.Max(peak, Math.Abs(heard[i]));
        if (peak < 0.005f) { if (run++ == 0) gaps++; longest = Math.Max(longest, run); }
        else run = 0;
    }
    return ((onsetHeardAt - toneSubmittedAt) * 1000, gaps, longest * 2.0);
}
