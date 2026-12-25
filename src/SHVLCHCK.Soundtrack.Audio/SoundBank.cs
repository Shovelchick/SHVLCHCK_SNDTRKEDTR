// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.SoundFonts;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>A SoundFont the user supplies. Its license is theirs to check.</summary>
public sealed class SoundBank
{
    private SoundBank(SoundFontFile font, string path) => (Font, Path) = (font, path);

    internal SoundFontFile Font { get; }

    /// <summary>The file the bank was read from.</summary>
    public string Path { get; }

    /// <summary>Reads a SoundFont.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The bank.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The file is not a SoundFont that can be read.</exception>
    public static SoundBank Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            return new SoundBank(SoundFontFile.Read(path), path);
        }
        catch (Exception e) when (e is EndOfStreamException || e is not (IOException or UnauthorizedAccessException or OutOfMemoryException))
        {
            // The parser reports damaged files with many different exception types.
            throw new InvalidDataException("The file is not a readable SoundFont.", e);
        }
    }
}
