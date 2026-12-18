// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json.Nodes;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public sealed class ToneTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name + ProjectFile.Extension);

    [Fact]
    public void EqualizerSettingsSurviveSavingAndLoading()
    {
        var project = Project.FromSeed(8);
        project = project with
        {
            Mix = project.Mix.With(Role.Melody, project.Mix.Melody with { Eq = new Tone(Low: -3, High: 4.5f) }) with
            {
                Master = new Tone(LowMid: 2, Mid: -1.5f),
            },
        };
        ProjectFile.Save(At("eq"), project);
        var loaded = ProjectFile.Load(At("eq"));
        Assert.Equal(new Tone(Low: -3, High: 4.5f), loaded.Mix.Melody.Eq);
        Assert.Equal(new Tone(LowMid: 2, Mid: -1.5f), loaded.Mix.Master);
        Assert.True(loaded.Mix.Drums.Eq.IsFlat);
    }

    [Fact]
    public void AProjectFromBeforeTheEqualizerOpensFlat()
    {
        ProjectFile.Save(At("old"), Project.FromSeed(8));
        var root = JsonNode.Parse(File.ReadAllText(At("old")))!;
        var mix = root["project"]!["mix"]!.AsObject();
        mix.Remove("master");
        foreach (var (_, channel) in mix.ToArray())
            if (channel is JsonObject strip) strip.Remove("eq");
        File.WriteAllText(At("old"), root.ToJsonString());

        var loaded = ProjectFile.Load(At("old"));
        Assert.True(loaded.Mix.Master.IsFlat);
        Assert.True(loaded.Mix.Bass.Eq.IsFlat);
    }
}
