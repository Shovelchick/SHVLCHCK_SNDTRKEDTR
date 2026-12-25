// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class ProjectSettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static Project Original() => ProjectFile.Load(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Schema3",
        "chiptune" + ProjectFile.Extension));

    private static float[] Render(Project project, Sound sound)
    {
        var samples = new float[48_000 * 2];
        new SongRenderer(new CompiledSong(project.Song), sound).Render(samples);
        return samples;
    }

    [Fact]
    public void ProjectSoundUsesSavedPatchesAndSurvivesRoundtrip()
    {
        var original = Original();
        Assert.Equal(Render(original, Sound.Of(original.Style) with { Mix = original.Mix }), Render(original, Sound.From(original)));
        var instruments = original.EffectiveInstruments;
        var edited = original with
        {
            Instruments = instruments with { Bass = instruments.Bass with { Level = 0 }, Melody = instruments.Melody with { Level = 0 },
                Harmony = instruments.Harmony with { Level = 0 } }
        };
        var path = Path.Combine(_folder, "edited");
        ProjectFile.Save(path, edited);
        var saved = ProjectFile.Load(path);
        Assert.NotEqual(Render(original, Sound.From(original)), Render(edited, Sound.From(edited)));
        Assert.Equal(Render(edited, Sound.From(edited)), Render(saved, Sound.From(saved)));
    }

    [Fact]
    public void CustomStatesAndCuesAreUsedOnPlaybackAndInPacks()
    {
        var original = Original();
        var states = original.EffectiveStates.Select(s => s.Name == "exploration"
            ? s with { Intensity = 0.25f, Muted = Enum.GetValues<Role>() }
            : s).ToArray();
        var definitions = original.EffectiveStingers.ToDictionary();
        var cue = definitions[StingerKind.Victory];
        definitions[StingerKind.Victory] = cue with { Bars = cue.Bars + 1, Notes = [], Drums = [] };
        var edited = original with { States = states, Layers = new LayerThresholds(Bass: 0.8f), StingerDefinitions = definitions };
        var state = GameState.FromProject(edited, "exploration");
        Assert.False(state.Plays(Role.Bass, 1));
        Assert.False(GameState.FromProject(edited, "combat").Plays(Role.Bass, 0.7f));
        Assert.True(GameState.FromProject(edited, "combat").Plays(Role.Bass, 0.8f));

        var player = new SoundtrackPlayer(state);
        player.Play(edited.Song, Quantize.Immediate, sound: Sound.From(edited));
        var samples = new float[48_000 * 2];
        player.Render(samples);
        Assert.All(samples, sample => Assert.Equal(0, sample));
        player.Revise(edited.Song, Quantize.Immediate);
        // The edited cue is the first version; the saved second and third versions still play, so ask for the first.
        player.Stinger(StingerKind.Victory, Quantize.Immediate, version: 0);
        player.Render(samples);
        Assert.All(samples, sample => Assert.Equal(0, sample));

        var exported = GamePack.Export(edited.Song, _folder, bpm: 240, sound: Sound.From(edited),
            states: edited.EffectiveStates.Select(s => GameState.FromProject(edited, s.Name)).ToArray());
        var manifest = PackManifest.Load(_folder);
        Assert.Equal(edited.EffectiveLayers, manifest.LayerSettings);
        Assert.NotNull(manifest.StateSettings);
        var stems = StemPlayer.Load(_folder);
        Assert.Equal(0.25f, stems.State.Intensity);
        stems.Render(samples);
        Assert.All(samples, sample => Assert.Equal(0, sample));
        stems.SetStateByName("combat", onBar: false);
        stems.Render(samples);
        Assert.Contains(samples, sample => Math.Abs(sample) > 0.001f);
        // A longer, silent cue must still be exported as a WAV with the saved duration.
        var file = Path.Combine(_folder, exported.Stingers["Victory"]);
        Assert.Equal((cue.Bars + 1) * 4 * 60.0 / 240 + 1.5, TestWav.Read(file).TotalTime.TotalSeconds, 2);
        var expected = WavExporter.Render(edited.Song, state, bpm: 240, sound: Sound.From(edited));
        Assert.All(expected.Samples, sample => Assert.Equal(0, sample));
    }
}
