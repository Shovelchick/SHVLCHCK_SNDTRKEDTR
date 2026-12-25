using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;
using SHVLCHCK.Soundtrack.Runtime;
using RenderCompare;

if (args[0] == "render")
{
    var dir = args[1];
    Directory.CreateDirectory(dir);
    var sf = SoundBank.Load(TinySoundFont.Write(Directory.CreateTempSubdirectory().FullName));
    foreach (var style in Catalog.Styles.Select(s => s.Name))
    foreach (var seed in new ulong[] { 1, 2, 7 })
    {
        var sound = Sound.Of(style, sf);
        var renderer = new SongRenderer(new CompiledSong(Composer.Compose(seed)), sound);
        var buf = new float[48000 * 2 * 20];
        for (var at = 0; at < buf.Length; at += 1024) renderer.Render(buf.AsSpan(at, Math.Min(1024, buf.Length - at)));
        var bytes = new byte[buf.Length * 4];
        Buffer.BlockCopy(buf, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes(Path.Combine(dir, $"{style}-{seed}.f32"), bytes);
        if (style == "Chiptune") MidiFiles.Write(Path.Combine(dir, $"{style}-{seed}.mid"), Composer.Compose(seed));
    }
    // stingers / pack-ish: reverb tail after silence
    return;
}
if (args[0] == "compare")
{
    foreach (var f in Directory.GetFiles(args[1], "*.f32").OrderBy(x => x))
    {
        var g = Path.Combine(args[2], Path.GetFileName(f));
        var a = File.ReadAllBytes(f); var b = File.ReadAllBytes(g);
        var fa = new float[a.Length / 4]; var fb = new float[b.Length / 4];
        Buffer.BlockCopy(a, 0, fa, 0, a.Length); Buffer.BlockCopy(b, 0, fb, 0, b.Length);
        double se = 0, ss = 0, mx = 0, pa = 0, pb = 0;
        for (var i = 0; i < fa.Length; i++) { var d = fa[i] - fb[i]; se += d * d; ss += fa[i] * fa[i]; mx = Math.Max(mx, Math.Abs(d)); pa = Math.Max(pa, Math.Abs(fa[i])); pb = Math.Max(pb, Math.Abs(fb[i])); }
        Console.WriteLine($"{Path.GetFileNameWithoutExtension(f),-16} rms={Math.Sqrt(ss / fa.Length):F4} peak {pa:F3}->{pb:F3} maxdiff={mx:F5} snr={(se == 0 ? 999 : 10 * Math.Log10(ss / se)):F1} dB");
    }
    foreach (var f in Directory.GetFiles(args[1], "*.mid"))
        Console.WriteLine($"{Path.GetFileName(f)} midi bytes identical: {File.ReadAllBytes(f).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(args[2], Path.GetFileName(f))))}");
}
if (args[0] == "rms")
{
    foreach (var f in Directory.GetFiles(args[1], "Realistic*.f32").OrderBy(x => x))
    {
        double R(string p) { var b = File.ReadAllBytes(p); var x = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, x, 0, b.Length); return Math.Sqrt(x.Sum(v => (double)v * v) / x.Length); }
        var a = R(f); var c = R(Path.Combine(args[2], Path.GetFileName(f)));
        Console.WriteLine($"{Path.GetFileName(f)} before {a:F4} after {c:F4} ratio {a / c:F3}");
    }
}
if (args[0] == "bands")
{
    float[] Load(string p) { var b = File.ReadAllBytes(p); var x = new float[b.Length / 8]; for (var i = 0; i < x.Length; i++) x[i] = BitConverter.ToSingle(b, i * 8); return x; }
    double[] Spec(float[] x)
    {
        const int N = 8192; var acc = new double[N / 2];
        for (var s = 0; s + N <= x.Length; s += N)
        {
            var re = new double[N]; var im = new double[N];
            for (var i = 0; i < N; i++) re[i] = x[s + i] * (0.5 - 0.5 * Math.Cos(Math.Tau * i / N));
            for (int i = 1, j = 0; i < N; i++) { var bit = N >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) (re[i], re[j]) = (re[j], re[i]); }
            for (var len = 2; len <= N; len <<= 1)
            {
                var ang = -Math.Tau / len;
                for (var i = 0; i < N; i += len) for (var k = 0; k < len / 2; k++)
                {
                    var wr = Math.Cos(ang * k); var wi = Math.Sin(ang * k);
                    var ur = re[i + k]; var ui = im[i + k];
                    var vr = re[i + k + len / 2] * wr - im[i + k + len / 2] * wi; var vi = re[i + k + len / 2] * wi + im[i + k + len / 2] * wr;
                    re[i + k] = ur + vr; im[i + k] = ui + vi; re[i + k + len / 2] = ur - vr; im[i + k + len / 2] = ui - vi;
                }
            }
            for (var i = 0; i < N / 2; i++) acc[i] += re[i] * re[i] + im[i] * im[i];
        }
        return acc;
    }
    var a = Spec(Load(args[1])); var b2 = Spec(Load(args[2]));
    var edges = new[] { 40, 80, 160, 315, 630, 1250, 2500, 5000, 10000, 20000 };
    for (var e = 0; e + 1 < edges.Length; e++)
    {
        double Sum(double[] s) { double t = 0; for (var i = 0; i < s.Length; i++) { var f = i * 48000.0 / 8192; if (f >= edges[e] && f < edges[e + 1]) t += s[i]; } return t; }
        Console.WriteLine($"{edges[e],6}-{edges[e + 1],-6} Hz  before {10 * Math.Log10(Sum(a) + 1e-12):F1} dB  after {10 * Math.Log10(Sum(b2) + 1e-12):F1} dB");
    }
}
