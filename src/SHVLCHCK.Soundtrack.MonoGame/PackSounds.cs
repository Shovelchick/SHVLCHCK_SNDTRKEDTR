// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;
using Microsoft.Xna.Framework.Audio;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.MonoGame;

/// <summary>Turns the short sounds of a game pack, such as its stingers, into MonoGame sound effects.</summary>
public static class PackSounds
{
    /// <summary>Reads one audio file of a pack, WAV or Ogg Vorbis, as a sound effect.</summary>
    /// <param name="pack">The pack folder, or a <c>.sndtrk</c> file.</param>
    /// <param name="relative">The file's name within the pack, as the manifest gives it.</param>
    /// <returns>A sound effect, which the caller disposes.</returns>
    /// <exception cref="InvalidDataException">The file is missing or cannot be read.</exception>
    public static SoundEffect Load(string pack, string relative)
    {
        var (samples, rate) = PackAudio.Read(pack, relative);
        var pcm = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), samples[i]);
        return new SoundEffect(pcm, rate, AudioChannels.Stereo);
    }
}
