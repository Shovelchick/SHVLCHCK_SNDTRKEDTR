// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>What the pretend game is doing, as ticked on the STATES tab.</summary>
/// <param name="Health">The player's health, 0 to 1.</param>
/// <param name="Enemies">Enemies are nearby.</param>
/// <param name="Boss">A boss fight is on.</param>
/// <param name="Chased">The player is being chased.</param>
/// <param name="Sneaking">The player is sneaking.</param>
/// <param name="Safe">The player is somewhere safe.</param>
/// <param name="Paused">The game is paused.</param>
internal readonly record struct GameSituation(float Health, bool Enemies = false, bool Boss = false,
    bool Chased = false, bool Sneaking = false, bool Safe = false, bool Paused = false)
{
    /// <summary>Full health and nothing ticked. A struct made with <c>new()</c> would have no health, so use this.</summary>
    public static GameSituation Calm => new(1);
}

/// <summary>Picks the game state for a situation. When several apply, the first match wins.</summary>
internal static class StateSimulator
{
    /// <summary>Health below this is low health.</summary>
    public const float LowHealthBelow = 0.3f;

    /// <summary>The order the rules are tried in.</summary>
    public const string Order = "Paused, Low health, Boss, Chase, Combat, Stealth, Safe, then Exploration";

    /// <summary>Chooses the state.</summary>
    /// <param name="now">The situation.</param>
    /// <returns>The state name, and why it won.</returns>
    public static (string State, string Reason) Choose(GameSituation now)
    {
        if (now.Paused) return ("paused", "the game is paused");
        if (now.Health < LowHealthBelow) return ("low health", $"health is below {LowHealthBelow:0.00}");
        if (now.Boss) return ("boss", "a boss fight is on");
        if (now.Chased) return ("chase", "the player is being chased");
        if (now.Enemies) return ("combat", "enemies are nearby");
        if (now.Sneaking) return ("stealth", "the player is sneaking");
        if (now.Safe) return ("safe", "the player is in a safe place");
        return ("exploration", "nothing else applies");
    }
}
