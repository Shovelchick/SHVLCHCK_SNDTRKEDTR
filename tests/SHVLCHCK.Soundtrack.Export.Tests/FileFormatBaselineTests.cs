// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Globalization;
using System.Text.Json.Nodes;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class FileFormatBaselineTests
{
    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Schema3", name);

    [Theory]
    [InlineData("chiptune", "Chiptune", 1UL)]
    [InlineData("electronic", "Electronic", 1UL)]
    [InlineData("realistic", "Realistic", 1UL)]
    [InlineData("mood-remix", "Chiptune", 5UL)]
    [InlineData("custom-mix", "Electronic", 11UL)]
    [InlineData("midi-import", "Chiptune", 0UL)]
    public void Schema3ProjectsRemainReadable(string name, string style, ulong seed)
    {
        var source = Fixture(name + ProjectFile.Extension);
        var root = JsonNode.Parse(File.ReadAllText(source))!;
        Assert.Equal(3, root["schemaVersion"]!.GetValue<int>());
        var project = ProjectFile.Load(source);
        Assert.Equal((style, seed), (project.Style, project.Song.Seed));
        Assert.Equal(File.ReadAllText(Fixture(name + ".sha256")).Trim(), FileFormatBaselineData.Fingerprint(project.Song));

        if (name == "mood-remix")
        {
            Assert.Equal(new Mood(0.7f, -0.2f, 0.5f), project.Mood);
            Assert.Equal(Remix.Complex | Remix.Slower, project.Remix);
        }
        if (name == "custom-mix")
        {
            Assert.Equal(0.73f, project.Mix.Bass.Volume);
            Assert.Equal(-0.25f, project.Mix.Bass.Pan);
            Assert.Equal(new Tone(Low: 2, Mid: -3), project.Mix.Bass.Eq);
            Assert.Equal(new Tone(High: 3), project.Mix.Master);
        }
        if (name == "midi-import") Assert.Equal(0, project.Song.GeneratorVersion);

        var folder = Directory.CreateTempSubdirectory("shvlchck").FullName;
        try
        {
            var target = Path.Combine(folder, "roundtrip" + ProjectFile.Extension);
            ProjectFile.Save(target, project);
            var loaded = ProjectFile.Load(target);
            Assert.Equal(FileFormatBaselineData.Fingerprint(project.Song), FileFormatBaselineData.Fingerprint(loaded.Song));
            Assert.Equal((project.Tempo, project.Octave, project.Style, project.Mood, project.Remix, project.Mix),
                (loaded.Tempo, loaded.Octave, loaded.Style, loaded.Mood, loaded.Remix, loaded.Mix));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void StingersMatchVersion036() =>
        // The first version of each of the original thirteen cues is unchanged; later cues have no baseline.
        Assert.Equal(File.ReadAllLines(Fixture("stingers.txt")), FileFormatBaselineData.StingerFingerprints()
            .Where(line => !line.StartsWith("Failure|", StringComparison.Ordinal) && !line.StartsWith("Reinforcements|", StringComparison.Ordinal)));

    [Fact]
    public void ArrangementsMatchVersion036() =>
        Assert.Equal(File.ReadAllLines(Fixture("arrangements.txt")), FileFormatBaselineData.ArrangerFingerprints());

    [Fact]
    public void StyleAndStateLoudnessMatchesVersion036()
    {
        var expected = File.ReadAllLines(Fixture("rms.txt")).Select(line => line.Split('|'))
            .ToDictionary(parts => $"{parts[0]}|{parts[1]}",
                parts => parts.Skip(2).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
        var actual = FileFormatBaselineData.SoundWindows().ToDictionary(window => window.Name, window => window.Rms);
        Assert.Equal(expected.Keys.Order(), actual.Keys.Order());
        foreach (var (name, windows) in actual)
        {
            var baseline = expected[name];
            Assert.Equal(baseline.Length, windows.Length);
            for (var i = 0; i < windows.Length; i++)
            {
                var tolerance = Math.Max(0.001, baseline[i] * 0.03);
                Assert.True(Math.Abs(baseline[i] - windows[i]) <= tolerance,
                    FormattableString.Invariant($"{name}, window {i}: expected {baseline[i]:F6}, measured {windows[i]:F6}"));
            }
        }
    }
}
