// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>A project's named game state, intensity, filter and muted layers.</summary>
public sealed record StateSettings(string Name, float Intensity, float Cutoff, IReadOnlyList<Role> Muted)
{
    /// <summary>The states every project must have: the original three built-in ones.</summary>
    public static IReadOnlyList<string> Required { get; } = Array.AsReadOnly(["exploration", "combat", "low health"]);

    /// <summary>The built-in game states.</summary>
    public static IReadOnlyList<StateSettings> Defaults { get; } = Array.AsReadOnly<StateSettings>(
    [
        new("exploration", 0.4f, 16_000, []),
        new("combat", 1, 16_000, Array.AsReadOnly<Role>([Role.CounterMelody])),
        new("low health", 0.55f, 800, Array.AsReadOnly<Role>([Role.Melody, Role.CounterMelody])),
        new("safe", 0.35f, 16_000, Array.AsReadOnly<Role>([Role.Drums, Role.Bass, Role.Percussion, Role.Pad, Role.CounterMelody])),
        new("stealth", 0.8f, 16_000, Array.AsReadOnly<Role>([Role.Drums, Role.Harmony, Role.Melody, Role.Pad, Role.CounterMelody])),
        new("chase", 1, 16_000, Array.AsReadOnly<Role>([Role.Melody, Role.Pad, Role.CounterMelody])),
        new("boss", 1, 16_000, []),
        new("paused", 0.2f, 600, Array.AsReadOnly<Role>([Role.Drums, Role.Melody, Role.Percussion, Role.Pad, Role.CounterMelody])),
    ]);
}

/// <summary>The intensity of each layer's entry point, and how far below it the layer leaves.</summary>
public sealed record LayerThresholds(float Drums = 0.5f, float Bass = 0.15f, float Harmony = 0,
    float Melody = 0.3f, float Percussion = 0.75f, float Pad = 0.1f, float CounterMelody = 0.55f,
    float Hysteresis = 0.05f)
{
    /// <summary>The original layer thresholds.</summary>
    public static LayerThresholds Default { get; } = new();

    /// <summary>Gets the entry threshold of a role.</summary>
    /// <param name="role">The layer.</param>
    /// <returns>The intensity at which it joins.</returns>
    public float Threshold(Role role) => role switch
    {
        Role.Drums => Drums,
        Role.Bass => Bass,
        Role.Harmony => Harmony,
        Role.Melody => Melody,
        Role.Percussion => Percussion,
        Role.Pad => Pad,
        _ => CounterMelody,
    };
}
