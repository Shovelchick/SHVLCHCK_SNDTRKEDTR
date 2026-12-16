using NAudio.SoundFont;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>A SoundFont the user supplies. Its license is theirs to check.</summary>
public sealed class SoundBank
{
    private SoundBank(SoundFont font, string path) => (Font, Path) = (font, path);

    internal SoundFont Font { get; }

    public string Path { get; }

    /// <exception cref="InvalidDataException">The file is not a SoundFont that can be read.</exception>
    public static SoundBank Load(string path)
    {
        try
        {
            return new SoundBank(new SoundFont(path), path);
        }
        catch (Exception e) when (e is not (IOException or UnauthorizedAccessException or OutOfMemoryException))
        {
            // The parser reports damaged files with many different exception types.
            throw new InvalidDataException("The file is not a readable SoundFont.", e);
        }
    }
}
