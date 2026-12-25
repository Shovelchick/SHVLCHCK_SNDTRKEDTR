// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Security.Cryptography;
using System.Text;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export.Tests;

// Keep the fingerprints independent of the project's JSON schema and enum serialization.
internal static class FileFormatBaselineData
{
    internal static string Fingerprint(IEnumerable<Section> sections)
    {
        var text = new StringBuilder();
        foreach (var section in sections)
        {
            text.AppendLine(FormattableString.Invariant($"section:{section.Name}:{section.Bars}"));
            foreach (var chord in section.Chords)
                text.AppendLine(FormattableString.Invariant($"chord:{chord}"));
            foreach (var track in section.Tracks.Where(t => t.Role <= Role.Percussion)) // the five parts the baselines were frozen with
            {
                text.AppendLine($"role:{track.Role}");
                foreach (var note in track.Notes)
                    text.AppendLine(FormattableString.Invariant($"{note.Start}:{note.Length}:{note.Pitch}:{note.Velocity}"));
            }
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString().Replace("\r\n", "\n"))));
    }

    internal static string Fingerprint(Song song) =>
        Fingerprint(new[] { SectionKind.Intro, SectionKind.A, SectionKind.B, SectionKind.Outro }.Select(kind => song[kind]));

    internal static IEnumerable<string> StingerFingerprints()
    {
        foreach (var kind in Enum.GetValues<StingerKind>())
            foreach (var mode in Enum.GetValues<Mode>())
                foreach (var tonic in new[] { 0, 7 })
                    for (var chord = 0; chord < 7; chord++)
                        yield return FormattableString.Invariant(
                            $"{kind}|{mode}|{tonic}|{chord}|{Stingers.Bars(kind)}|{Fingerprint([Stingers.Write(kind, tonic, mode, chord)])}");
    }

    internal static IEnumerable<string> ArrangerFingerprints()
    {
        foreach (var seed in new ulong[] { 1, 5, 11 })
            foreach (var mood in new[] { default(Mood), new Mood(0.7f, 0.8f, -0.6f), new Mood(-0.7f, -0.8f, 0.6f) })
                for (var flags = 0; flags < 16; flags++)
                {
                    var arranged = Arranger.Arrange(Composer.Compose(seed), mood, (Remix)flags);
                    // Round continuous values so harmless platform floating-point differences do not fail the test.
                    yield return FormattableString.Invariant(
                        $"{seed}|{mood.Energy}|{mood.Tension}|{mood.Brightness}|{flags}|{arranged.TempoScale:F6}|{arranged.Cutoff:F1}|{arranged.Song.Mode}|{Fingerprint(arranged.Song)}");
                }
    }

    internal static IEnumerable<(string Name, double[] Rms)> SoundWindows()
    {
        var song = Composer.Compose(4);
        var states = new[] { GameState.Exploration, GameState.Combat, GameState.LowHealth };
        foreach (var style in Catalog.Styles.Where(s => s.Name is "Chiptune" or "Electronic" or "Realistic")) // the 0.3.6 baseline predates later styles
            foreach (var state in states)
            {
                var renderer = new SongRenderer(new CompiledSong(song), Sound.Of(style.Name));
                renderer.SetCutoff(state.Cutoff, immediate: true);
                foreach (var role in Enum.GetValues<Role>())
                    renderer.SetLayer(role, role <= Role.Percussion && state.Plays(role, state.Intensity) ? 1 : 0, immediate: true); // the baseline has five parts
                var samples = new float[SongRenderer.SampleRate / 10 * 2];
                var rms = new double[30];
                for (var i = 0; i < rms.Length; i++)
                {
                    renderer.Render(samples);
                    rms[i] = Math.Sqrt(samples.Average(sample => (double)sample * sample));
                }
                yield return ($"{style.Name}|{state.Name}", rms);
            }
    }
}
