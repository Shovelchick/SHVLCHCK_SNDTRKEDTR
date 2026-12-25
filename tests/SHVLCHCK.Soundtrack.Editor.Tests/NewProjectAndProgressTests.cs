// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

public sealed class NewProjectAndProgressTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private EditorModel Model() => new(Path.Combine(_folder, "projects"), Path.Combine(_folder, "autosave"));

    [Fact]
    public void ANewProjectReplacesTheOneOpenAndIsClean()
    {
        var model = Model();
        model.SetDetails("Mine", "", "Me", "2.0", "", "", "");
        model.Generate(77);
        Assert.True(model.Dirty);

        model.NewProject();

        Assert.False(model.Dirty);
        Assert.Equal("", model.Project.Name);
        Assert.Equal(1UL, model.Project.Song.Seed);
        Assert.Null(model.ProjectDataFolder);
        Assert.Equal("Started a new project", model.Message);
    }

    [Fact]
    public void ANewProjectLeavesSavedProjectsAlone()
    {
        var model = Model();
        model.SetDetails("Keep me", "", "", "", "", "", "");
        model.Save("keep");
        var file = Directory.GetFiles(Path.Combine(_folder, "projects")).Single();
        var before = File.ReadAllBytes(file);

        model.NewProject();

        Assert.Equal(before, File.ReadAllBytes(file));
        model.Open("keep");
        Assert.Equal("Keep me", model.Project.Name);
    }

    [Fact]
    public async Task AudioAndMidiExportsReportProgressWhileRunning()
    {
        var model = Model();
        model.SetTempo(240);
        model.WavFolder = Path.Combine(_folder, "wavs");
        Assert.Null(model.Progress);

        model.Export();
        Assert.Equal(JobKind.Audio, model.Progress!.Kind);
        await model.Job!;
        model.Update(TimeSpan.Zero);
        Assert.Null(model.Progress);

        model.MidiFolder = Path.Combine(_folder, "midi");
        model.ExportMidi();
        Assert.Equal(JobKind.Midi, model.Progress!.Kind);
        await model.Job!;
        model.Update(TimeSpan.Zero);
        Assert.Null(model.Progress);
    }

    [Fact]
    public void AGamePackReportsRisingProgressFromZeroToOneWithAStatus()
    {
        var seen = new List<(double Fraction, string Status)>();
        var file = Path.Combine(_folder, "p.sndtrk");
        GamePack.ExportArchive(Composer.Compose(2), file, AudioFormat.Ogg, bpm: 240, states: [SHVLCHCK.Soundtrack.Runtime.GameState.Exploration],
            contents: new PackContents { ExcludedStingers = Enum.GetValues<StingerKind>().ToHashSet() },
            progress: (fraction, status) => seen.Add((fraction, status)));

        Assert.Equal(seen.OrderBy(s => s.Fraction), seen);
        Assert.Equal(1, seen[^1].Fraction);
        Assert.InRange(seen[0].Fraction, 0, 0.01);
        Assert.All(seen, s => Assert.False(string.IsNullOrWhiteSpace(s.Status)));
        Assert.Contains(seen, s => s.Status.StartsWith("Rendering the exploration mix"));
        Assert.Contains(seen, s => s.Status.StartsWith("Compressing"));
    }

    [Fact]
    public void LeavingOutTheSetupFileIsRecordedAndChangesTheReadme()
    {
        var file = Path.Combine(_folder, "p.sndtrk");
        var manifest = GamePack.ExportArchive(Composer.Compose(2), file, AudioFormat.Ogg, bpm: 240,
            states: [SHVLCHCK.Soundtrack.Runtime.GameState.Exploration],
            contents: new PackContents { SetupFile = false, ExcludedStingers = Enum.GetValues<StingerKind>().ToHashSet() });

        Assert.Equal(SHVLCHCK.Soundtrack.Runtime.PackManifest.NotIncluded, manifest.Setup);
        Assert.Equal(SHVLCHCK.Soundtrack.Runtime.PackManifest.NotIncluded, SHVLCHCK.Soundtrack.Runtime.PackManifest.Load(file).Setup);
        Assert.Throws<InvalidDataException>(() => SHVLCHCK.Soundtrack.Runtime.PackManifest.ReadFile(file, "SoundtrackSetup.cs"));
        var readme = System.Text.Encoding.UTF8.GetString(SHVLCHCK.Soundtrack.Runtime.PackManifest.ReadFile(file, "README.md"));
        Assert.Contains("- **C# setup file:** SoundtrackSetup.cs", readme);
        Assert.Contains("Use `StemPlayer`", readme);
        Assert.DoesNotContain("| `SoundtrackSetup.cs` |", readme);
    }

    [Fact]
    public void ThePackWithTheSetupFileNamesItInTheManifest()
    {
        var file = Path.Combine(_folder, "p.sndtrk");
        var manifest = GamePack.ExportArchive(Composer.Compose(2), file, AudioFormat.Ogg, bpm: 240,
            states: [SHVLCHCK.Soundtrack.Runtime.GameState.Exploration],
            contents: new PackContents { ExcludedStingers = Enum.GetValues<StingerKind>().ToHashSet() });
        Assert.Equal("SoundtrackSetup.cs", manifest.Setup);
        Assert.NotEmpty(SHVLCHCK.Soundtrack.Runtime.PackManifest.ReadFile(file, "SoundtrackSetup.cs"));
    }
}
