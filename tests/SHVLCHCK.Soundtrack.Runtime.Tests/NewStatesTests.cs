// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class NewStatesTests
{
    private static string[] Heard(GameState state) =>
        [.. Enum.GetValues<Role>().Where(r => state.Plays(r, state.Intensity)).Select(r => r.ToString())];

    [Fact]
    public void SafePlaysOnlyHarmonyAndMelody() =>
        Assert.Equal(["Harmony", "Melody"], Heard(GameState.Safe));

    [Fact]
    public void StealthPlaysOnlyBassAndPercussion() =>
        Assert.Equal(["Bass", "Percussion"], Heard(GameState.Stealth));

    [Fact]
    public void ChasePlaysDrumsBassHarmonyAndPercussionWithNoMelody() =>
        Assert.Equal(["Drums", "Bass", "Harmony", "Percussion"], Heard(GameState.Chase));

    [Fact]
    public void BossPlaysEveryPartAndCombatLeavesTheCounterMelodyOut()
    {
        Assert.Equal(Enum.GetValues<Role>().Select(r => r.ToString()), Heard(GameState.Boss));
        Assert.DoesNotContain("CounterMelody", Heard(GameState.Combat));
        Assert.Contains("Pad", Heard(GameState.Combat));
    }

    [Fact]
    public void PausedIsMuffledHarmonyAndBass()
    {
        Assert.Equal(["Bass", "Harmony"], Heard(GameState.Paused).Order());
        Assert.True(GameState.Paused.Cutoff < GameState.LowHealth.Cutoff);
    }

    [Fact]
    public void EveryBuiltInStateHasARuntimeState() =>
        Assert.All(StateSettings.Defaults, s => Assert.Equal(s.Name, GameState.FromProject(Project.FromSeed(1), s.Name).Name));

    [Fact]
    public void AProjectSavedWithOnlyTheOldThreeStatesStillOffersTheNewOnes()
    {
        var project = Project.FromSeed(1) with { States = StateSettings.Defaults.Take(3).ToList() };
        Assert.Equal(8, project.EffectiveStates.Count);
        Assert.Equal("boss", GameState.FromProject(project, "boss").Name);
    }
}
