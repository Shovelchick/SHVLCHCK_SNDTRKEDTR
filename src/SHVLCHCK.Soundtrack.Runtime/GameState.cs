// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>What the music should do while the game is in a named state.</summary>
/// <param name="Name">Shown in tools.</param>
/// <param name="Intensity">From 0 to 1. Higher values bring in more layers.</param>
/// <param name="Cutoff">Master low-pass frequency in hertz.</param>
/// <param name="Muted">Layers kept silent in this state whatever the intensity.</param>
/// <param name="Thresholds">The layer settings, or the original defaults.</param>
public sealed record GameState(string Name, float Intensity, float Cutoff, IReadOnlyList<Role> Muted, LayerThresholds? Thresholds = null)
{
    /// <summary>Calm play: only the quieter layers.</summary>
    public static GameState Exploration { get; } = BuiltIn("exploration");
    /// <summary>Fighting: every layer.</summary>
    public static GameState Combat { get; } = BuiltIn("combat");
    /// <summary>Danger: a muffled mix with the melody dropped.</summary>
    public static GameState LowHealth { get; } = BuiltIn("low health");
    /// <summary>Towns, shops and save rooms: harmony and melody only.</summary>
    public static GameState Safe { get; } = BuiltIn("safe");
    /// <summary>Sneaking: bass and light percussion, no melody.</summary>
    public static GameState Stealth { get; } = BuiltIn("stealth");
    /// <summary>Being chased: drums, bass, harmony and percussion at full intensity, no melody.</summary>
    public static GameState Chase { get; } = BuiltIn("chase");
    /// <summary>A boss fight: every layer, including the counter-melody.</summary>
    public static GameState Boss { get; } = BuiltIn("boss");
    /// <summary>Menus: a quiet, muffled harmony and bass.</summary>
    public static GameState Paused { get; } = BuiltIn("paused");

    private static GameState BuiltIn(string name)
    {
        var state = StateSettings.Defaults.Single(s => s.Name == name);
        return new GameState(state.Name, state.Intensity, state.Cutoff, state.Muted);
    }

    /// <summary>Whether a layer sounds in this state at the given intensity.</summary>
    public bool Plays(Role role, float intensity, bool wasOn = false) =>
        !Muted.Contains(role) && intensity >= (Thresholds ?? LayerThresholds.Default).Threshold(role)
            - (wasOn ? (Thresholds ?? LayerThresholds.Default).Hysteresis : 0);

    /// <summary>Uses the named state and thresholds from a project.</summary>
    /// <param name="project">The project.</param>
    /// <param name="name">The state's name.</param>
    /// <returns>The runtime state.</returns>
    public static GameState FromProject(Project project, string name)
    {
        ArgumentNullException.ThrowIfNull(project);
        var state = project.EffectiveStates.FirstOrDefault(s => s.Name == name)
            ?? throw new InvalidDataException($"No state named {name}.");
        return new GameState(state.Name, state.Intensity, state.Cutoff, state.Muted, project.EffectiveLayers);
    }
}

/// <summary>The intensity at which each layer joins.</summary>
public static class Layers
{
    /// <summary>A layer leaves only this far below where it joined, so it does not flicker.</summary>
    public const float Hysteresis = 0.05f;

    /// <summary>The intensity at which a layer joins.</summary>
    /// <param name="role">The layer.</param>
    /// <returns>A value from 0 to 1.</returns>
    public static float Threshold(Role role) => LayerThresholds.Default.Threshold(role);

    /// <summary>Whether a layer sounds at an intensity.</summary>
    /// <param name="role">The layer.</param>
    /// <param name="intensity">The current intensity, 0 to 1.</param>
    /// <param name="wasOn">Whether the layer was sounding, which keeps it on slightly longer.</param>
    /// <returns>True if the layer sounds.</returns>
    public static bool IsOn(Role role, float intensity, bool wasOn) =>
        intensity >= Threshold(role) - (wasOn ? Hysteresis : 0);
}
