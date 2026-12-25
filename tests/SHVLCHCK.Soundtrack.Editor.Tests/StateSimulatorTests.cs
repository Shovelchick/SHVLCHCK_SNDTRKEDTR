// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Editor.Tests;

public class StateSimulatorTests
{
    [Fact]
    public void NothingTickedIsExploration() =>
        Assert.Equal("exploration", StateSimulator.Choose(GameSituation.Calm).State);

    [Theory]
    [InlineData("paused")]
    [InlineData("low health")]
    [InlineData("boss")]
    [InlineData("chase")]
    [InlineData("combat")]
    [InlineData("stealth")]
    [InlineData("safe")]
    [InlineData("exploration")]
    public void WithEverythingTickedFromHereDownTheFirstMatchWins(string expected)
    {
        var order = new[] { "paused", "low health", "boss", "chase", "combat", "stealth", "safe", "exploration" };
        var from = Array.IndexOf(order, expected);
        var situation = new GameSituation(
            Health: from <= 1 && expected == "low health" ? 0.1f : 1,
            Enemies: from <= 4, Boss: from <= 2, Chased: from <= 3, Sneaking: from <= 5, Safe: from <= 6, Paused: expected == "paused");
        Assert.Equal(expected, StateSimulator.Choose(situation).State);
    }

    [Fact]
    public void LowHealthBeatsBossButPauseBeatsLowHealth()
    {
        Assert.Equal("low health", StateSimulator.Choose(new GameSituation(0.1f, Boss: true)).State);
        Assert.Equal("paused", StateSimulator.Choose(new GameSituation(0.1f, Boss: true, Paused: true)).State);
    }

    [Fact]
    public void TheReasonSaysWhyTheStateWon() =>
        Assert.Contains("boss", StateSimulator.Choose(new GameSituation(1, Boss: true, Safe: true)).Reason);
}
