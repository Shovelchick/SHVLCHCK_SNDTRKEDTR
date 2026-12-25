// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.IO.Compression;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>
/// Exports everything a game needs from one theme: a mix per state, a stem per role, the stingers,
/// the outro, the break, a MIDI file and a manifest.
/// </summary>
public static class GamePack
{
    private const double Tail = 1.5; // seconds left after a one shot, for releases and echoes

    /// <summary>Writes a pack into a folder, which is created if needed.</summary>
    /// <param name="song">The theme to export.</param>
    /// <param name="folder">Where to write.</param>
    /// <param name="format">The audio format of every file.</param>
    /// <param name="bpm">The tempo, or null for the song's own.</param>
    /// <param name="octave">Octaves to shift the music by.</param>
    /// <param name="sound">The instruments, or null for the synth.</param>
    /// <param name="states">The states to mix, or null for all eight built-in states.</param>
    /// <returns>The manifest, which is also saved in the folder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="folder"/> is empty.</exception>
    public static PackManifest Export(Song song, string folder, AudioFormat format = AudioFormat.Wav,
        double? bpm = null, int octave = 0, Sound? sound = null, IReadOnlyList<GameState>? states = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        sound ??= Sound.Default;
        var saveStateSettings = states is not null;
        states ??= [GameState.Exploration, GameState.Combat, GameState.LowHealth, GameState.Safe, GameState.Stealth, GameState.Chase, GameState.Boss, GameState.Paused];
        var tempo = bpm ?? song.Bpm;
        Directory.CreateDirectory(folder);

        var (start, end) = (0, 0);
        string Looping(string name, GameState state, Sound with)
        {
            var (samples, intro) = WavExporter.Render(song, state, tempo, octave, with);
            var loop = (samples.Length / 2 - intro) / 2;
            (start, end) = (intro + loop, intro + 2 * loop);
            return Write(name, samples, (start, end));
        }

        string Write(string name, ReadOnlySpan<float> samples, (int, int)? loop = null)
        {
            var relative = name + AudioFile.Extension(format);
            var path = Path.Combine(folder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AudioFile.Write(path, format, samples, SongRenderer.SampleRate, Ownership.Notice, loop);
            return relative.Replace('\\', '/');
        }

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string UniqueFileName(string name)
        {
            var stem = FileSafe(name);
            var candidate = stem;
            for (var suffix = 2; !usedNames.Add(candidate); suffix++) candidate = $"{stem}-{suffix}";
            return candidate;
        }
        var mixes = states.ToDictionary(s => s.Name, s => Looping(Path.Combine("states", UniqueFileName(s.Name)), s, sound));

        // Every layer on and unfiltered; the game chooses what to hear.
        var everything = new GameState("stems", 1, SongRenderer.OpenCutoff, []);
        var stems = Enum.GetValues<Role>().ToDictionary(r => r.ToString(), r => Looping(
            Path.Combine("stems", r.ToString().ToLowerInvariant()), everything, sound with { Mix = Only(sound.Mix, r) }));

        var genre = Catalog.Genres.FirstOrDefault(g => g.Name == song.Genre) ?? Catalog.Genres[0];
        float[] OneShot(SongRenderer renderer, int ticks)
        {
            renderer.Bpm = tempo;
            renderer.Octave = octave;
            var seconds = ticks * 60.0 / (tempo * Music.TicksPerBeat) + Tail;
            var samples = new float[(int)(seconds * SongRenderer.SampleRate) * 2];
            renderer.Render(samples);
            return samples;
        }

        // Every stinger has several versions. The first is also listed on its own, as older packs listed it.
        var stingerVersions = Enum.GetValues<StingerKind>().ToDictionary(k => k.ToString(), k =>
            Enumerable.Range(0, Stingers.VersionsOf(k, sound.StingerDefinitions)).Select(version =>
            {
                var section = Stingers.Write(k, song.Tonic, song.Mode, 0, sound.StingerDefinitions, version);
                var renderer = new SongRenderer(CompiledSong.Once(section, song.Bpm, genre), sound);
                var stem = k.ToString().ToLowerInvariant() + (version == 0 ? "" : $"-{version + 1}");
                return Write(Path.Combine("stingers", stem), OneShot(renderer, section.LengthTicks));
            }).ToArray());
        var stingers = stingerVersions.ToDictionary(s => s.Key, s => s.Value[0]);

        var ending = new SongRenderer(new CompiledSong(song), sound);
        ending.Jump(SectionKind.Outro);
        var outro = Write("outro", OneShot(ending, song.Outro.LengthTicks));

        // The break plays on its own, all its layers on; the stem player stops the loop for it and then returns to A.
        var rest = new SongRenderer(CompiledSong.Once(song.Break, song.Bpm, genre), sound);
        var breakFile = Write("break", OneShot(rest, song.Break.LengthTicks));
        var breakFrames = (int)Math.Round(song.Break.LengthTicks * 60.0 / (tempo * Music.TicksPerBeat) * SongRenderer.SampleRate);

        MidiFiles.Write(Path.Combine(folder, "song.mid"), song, tempo, sound.Instruments);

        var manifest = new PackManifest(PackManifest.CurrentVersion, tempo, SongRenderer.SampleRate, start, end,
            mixes, stems, stingers, outro, "song.mid", Ownership.Notice,
            saveStateSettings ? [.. states.Select(s => new StateSettings(s.Name, s.Intensity, s.Cutoff, s.Muted))] : null,
            saveStateSettings ? states.Select(s => s.Thresholds).FirstOrDefault(t => t is not null) : null,
            breakFile, breakFrames, stingerVersions);
        manifest.Save(folder);
        return manifest;
    }

    /// <summary>
    /// Writes a pack into a folder named after the file, then compresses that folder into a <c>.sndtrk</c> file.
    /// The folder is only a working copy; it is removed once the file is written.
    /// </summary>
    /// <param name="song">The theme to export.</param>
    /// <param name="archivePath">The file to write. Its name, without the extension, names the folder inside it.</param>
    /// <param name="format">The audio format of every file.</param>
    /// <param name="bpm">The tempo, or null for the song's own.</param>
    /// <param name="octave">Octaves to shift the music by.</param>
    /// <param name="sound">The instruments, or null for the synth.</param>
    /// <param name="states">The states to mix, or null for all eight built-in states.</param>
    /// <returns>The manifest.</returns>
    /// <remarks>
    /// The file also holds what a game needs to use the pack: instructions, and for WAV a C# file that plays it
    /// (see <see cref="PackKit"/>).
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="archivePath"/> is empty.</exception>
    public static PackManifest ExportArchive(Song song, string archivePath, AudioFormat format = AudioFormat.Wav,
        double? bpm = null, int octave = 0, Sound? sound = null, IReadOnlyList<GameState>? states = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        var staging = Directory.CreateTempSubdirectory("shvlchck-pack");
        try
        {
            var folder = Path.Combine(staging.FullName, Path.GetFileNameWithoutExtension(archivePath));
            var manifest = Export(song, folder, format, bpm, octave, sound, states);
            PackKit.Write(folder, Path.GetFileNameWithoutExtension(archivePath), manifest);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(archivePath))!);
            var temporary = archivePath + ".tmp";
            File.Delete(temporary);
            ZipFile.CreateFromDirectory(folder, temporary, CompressionLevel.Optimal, includeBaseDirectory: true);
            File.Move(temporary, archivePath, overwrite: true);
            return manifest;
        }
        finally
        {
            staging.Delete(recursive: true);
        }
    }

    // Solos one role, clearing any solo the user had set elsewhere.
    private static Mix Only(Mix mix, Role role) => Enum.GetValues<Role>()
        .Aggregate(mix, (all, r) => all.With(r, all[r] with { Solo = r == role }));

    private static string FileSafe(string name) =>
        string.Concat(name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-'));
}
