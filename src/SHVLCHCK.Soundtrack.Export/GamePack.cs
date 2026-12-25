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
    /// <param name="contents">The components to write, or null for all of them. The manifest names the others as <see cref="PackManifest.NotIncluded"/>.</param>
    /// <param name="progress">Told how far along the export is (0 to 1) and what it is doing, from the thread that exports.</param>
    /// <returns>The manifest, which is also saved in the folder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="folder"/> is empty.</exception>
    public static PackManifest Export(Song song, string folder, AudioFormat format = AudioFormat.Wav,
        double? bpm = null, int octave = 0, Sound? sound = null, IReadOnlyList<GameState>? states = null,
        PackContents? contents = null, Action<double, string>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        sound ??= Sound.Default;
        contents ??= PackContents.All;
        var saveStateSettings = states is not null;
        states ??= [GameState.Exploration, GameState.Combat, GameState.LowHealth, GameState.Safe, GameState.Stealth, GameState.Chase, GameState.Boss, GameState.Paused];
        var tempo = bpm ?? song.Bpm;
        Directory.CreateDirectory(folder);

        // One step for each file that is rendered (each stinger counts once), so the progress moves evenly.
        var steps = states.Count(contents.Includes) + Enum.GetValues<Role>().Count(contents.Includes)
            + Enum.GetValues<StingerKind>().Count(contents.Includes) + (contents.Outro ? 1 : 0) + (contents.Break ? 1 : 0) + (contents.Midi ? 1 : 0);
        var finished = 0;
        void Doing(string what) => progress?.Invoke((double)finished++ / Math.Max(1, steps), $"{what} ({finished} of {steps})");

        // The loop points come from the song, so a pack with no looping file still says where the loop would be.
        var (introFrames, loopFrames) = WavExporter.LoopFrames(song, tempo);
        var (start, end) = (introFrames + loopFrames, introFrames + 2 * loopFrames);
        string Looping(string what, string name, GameState state, Sound with)
        {
            Doing(what);
            var (samples, _) = WavExporter.Render(song, state, tempo, octave, with);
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
        var mixes = states.ToDictionary(s => s.Name, s => contents.Includes(s)
            ? Looping($"Rendering the {s.Name} mix", Path.Combine("states", UniqueFileName(s.Name)), s, sound)
            : PackManifest.NotIncluded);

        // Every layer on and unfiltered; the game chooses what to hear.
        var everything = new GameState("stems", 1, SongRenderer.OpenCutoff, []);
        var stems = Enum.GetValues<Role>().ToDictionary(r => r.ToString(), r => contents.Includes(r)
            ? Looping($"Rendering the {r.Label().ToLowerInvariant()} stem", Path.Combine("stems", r.ToString().ToLowerInvariant()), everything, sound with { Mix = Only(sound.Mix, r) })
            : PackManifest.NotIncluded);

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
        var stingerVersions = Enum.GetValues<StingerKind>().Where(contents.Includes).ToDictionary(k => k.ToString(), k =>
        {
            Doing($"Rendering the {k} stinger");
            return Enumerable.Range(0, Stingers.VersionsOf(k, sound.StingerDefinitions)).Select(version =>
            {
                var section = Stingers.Write(k, song.Tonic, song.Mode, 0, sound.StingerDefinitions, version);
                var renderer = new SongRenderer(CompiledSong.Once(section, song.Bpm, genre), sound);
                var stem = k.ToString().ToLowerInvariant() + (version == 0 ? "" : $"-{version + 1}");
                return Write(Path.Combine("stingers", stem), OneShot(renderer, section.LengthTicks));
            }).ToArray();
        });
        var stingers = Enum.GetValues<StingerKind>().ToDictionary(k => k.ToString(),
            k => stingerVersions.TryGetValue(k.ToString(), out var files) ? files[0] : PackManifest.NotIncluded);

        var outro = PackManifest.NotIncluded;
        if (contents.Outro)
        {
            Doing("Rendering the outro");
            var ending = new SongRenderer(new CompiledSong(song), sound);
            ending.Jump(SectionKind.Outro);
            outro = Write("outro", OneShot(ending, song.Outro.LengthTicks));
        }

        // The break plays on its own, all its layers on; the stem player stops the loop for it and then returns to A.
        var (breakFile, breakFrames) = (PackManifest.NotIncluded, 0);
        if (contents.Break)
        {
            Doing("Rendering the break");
            var rest = new SongRenderer(CompiledSong.Once(song.Break, song.Bpm, genre), sound);
            breakFile = Write("break", OneShot(rest, song.Break.LengthTicks));
            breakFrames = (int)Math.Round(song.Break.LengthTicks * 60.0 / (tempo * Music.TicksPerBeat) * SongRenderer.SampleRate);
        }

        var midi = PackManifest.NotIncluded;
        if (contents.Midi)
        {
            Doing("Writing the MIDI file");
            midi = "song.mid";
            MidiFiles.Write(Path.Combine(folder, midi), song, tempo, sound.Instruments);
        }

        var manifest = new PackManifest(PackManifest.CurrentVersion, tempo, SongRenderer.SampleRate, start, end,
            mixes, stems, stingers, outro, midi, Ownership.Notice,
            saveStateSettings ? [.. states.Select(s => new StateSettings(s.Name, s.Intensity, s.Cutoff, s.Muted))] : null,
            saveStateSettings ? states.Select(s => s.Thresholds).FirstOrDefault(t => t is not null) : null,
            breakFile, breakFrames, stingerVersions);
        manifest.Save(folder);
        progress?.Invoke(1, "Done rendering");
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
    /// <param name="contents">The components to write, or null for all of them.</param>
    /// <param name="progress">Told how far along the export is (0 to 1) and what it is doing, from the thread that exports.</param>
    /// <returns>The manifest.</returns>
    /// <remarks>
    /// The file also holds what a game needs to use the pack: instructions, and for WAV a C# file that plays it
    /// (see <see cref="PackKit"/>).
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="archivePath"/> is empty.</exception>
    public static PackManifest ExportArchive(Song song, string archivePath, AudioFormat format = AudioFormat.Wav,
        double? bpm = null, int octave = 0, Sound? sound = null, IReadOnlyList<GameState>? states = null,
        PackContents? contents = null, Action<double, string>? progress = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        contents ??= PackContents.All;
        var staging = Directory.CreateTempSubdirectory("shvlchck-pack");
        try
        {
            var folder = Path.Combine(staging.FullName, Path.GetFileNameWithoutExtension(archivePath));
            // Rendering is nearly all the work; the rest is shown as the last few percent.
            var manifest = Export(song, folder, format, bpm, octave, sound, states, contents,
                progress is null ? null : (done, what) => progress(done * 0.95, what));
            progress?.Invoke(0.95, "Writing the instructions");
            var withSetup = contents.SetupFile && PackKit.IsPlayable(manifest);
            manifest = manifest with { Setup = withSetup ? PackKit.SetupName : PackManifest.NotIncluded };
            manifest.Save(folder);
            PackKit.Write(folder, Path.GetFileNameWithoutExtension(archivePath), manifest);
            progress?.Invoke(0.97, "Compressing the pack");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(archivePath))!);
            var temporary = archivePath + ".tmp";
            File.Delete(temporary);
            ZipFile.CreateFromDirectory(folder, temporary, CompressionLevel.Optimal, includeBaseDirectory: true);
            File.Move(temporary, archivePath, overwrite: true);
            progress?.Invoke(1, "Done");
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
