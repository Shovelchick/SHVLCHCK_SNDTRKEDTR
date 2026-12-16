using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// Everything that decides how a song sounds. A sampled style without a SoundFont falls back to the
/// style's synth voices.
/// </summary>
public sealed record Sound(Style Style, Mix Mix, SoundBank? Bank = null, float Cutoff = SongRenderer.OpenCutoff)
{
    public static Sound Of(string style, SoundBank? bank = null)
    {
        var found = Catalog.FindStyle(style);
        return new Sound(found, found.Mix, bank);
    }

    public static Sound Default { get; } = Of("Chiptune");

    public bool Sampled => Style.Sampled && Bank is not null;
}
