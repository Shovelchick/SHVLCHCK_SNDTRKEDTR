// SHVLCHCK Soundtrack Engine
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
public sealed record GameState(string Name, float Intensity, float Cutoff, IReadOnlyList<Role> Muted)
{
    /// <summary>Calm play: only the quieter layers.</summary>
    public static GameState Exploration { get; } = new("exploration", 0.4f, SongRenderer.OpenCutoff, []);
    /// <summary>Fighting: every layer.</summary>
    public static GameState Combat { get; } = new("combat", 1f, SongRenderer.OpenCutoff, []);
    /// <summary>Danger: a muffled mix with the melody dropped.</summary>
    public static GameState LowHealth { get; } = new("low health", 0.55f, 800, [Role.Melody]);

    /// <summary>Whether a layer sounds in this state at the given intensity.</summary>
    public bool Plays(Role role, float intensity, bool wasOn = false) =>
        !Muted.Contains(role) && Layers.IsOn(role, intensity, wasOn);
}

/// <summary>The intensity at which each layer joins.</summary>
public static class Layers
{
    /// <summary>A layer leaves only this far below where it joined, so it does not flicker.</summary>
    public const float Hysteresis = 0.05f;

    /// <summary>The intensity at which a layer joins.</summary>
    /// <param name="role">The layer.</param>
    /// <returns>A value from 0 to 1.</returns>
    public static float Threshold(Role role) => role switch
    {
        Role.Harmony => 0f,
        Role.Bass => 0.15f,
        Role.Melody => 0.3f,
        Role.Drums => 0.5f,
        _ => 0.75f,
    };

    /// <summary>Whether a layer sounds at an intensity.</summary>
    /// <param name="role">The layer.</param>
    /// <param name="intensity">The current intensity, 0 to 1.</param>
    /// <param name="wasOn">Whether the layer was sounding, which keeps it on slightly longer.</param>
    /// <returns>True if the layer sounds.</returns>
    public static bool IsOn(Role role, float intensity, bool wasOn) =>
        intensity >= Threshold(role) - (wasOn ? Hysteresis : 0);
}
