// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json.Serialization;

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// An equalizer setting: how much the sound is raised or lowered, in decibels, at five pitches, as on a graphic
/// equalizer. The default leaves the sound as it is. The curve through the five values is smooth; the filters behind it
/// are worked out so that it passes through each one.
/// </summary>
/// <param name="Low">Change at 80 Hz.</param>
/// <param name="LowMid">Change at 300 Hz.</param>
/// <param name="Mid">Change at 1 kHz.</param>
/// <param name="HighMid">Change at 3.5 kHz.</param>
/// <param name="High">Change at 10 kHz.</param>
[method: JsonConstructor]
public readonly record struct Tone(float Low = 0, float LowMid = 0, float Mid = 0, float HighMid = 0, float High = 0)
{
    /// <summary>The number of bands.</summary>
    public const int Bands = 5;

    /// <summary>The most a band can be turned up or down, in decibels.</summary>
    public const float MaxGain = 12;

    /// <summary>The gain of one band.</summary>
    /// <param name="band">From 0, the lowest, to 4, the highest.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="band"/> is not 0 to 4.</exception>
    [JsonIgnore]
    public float this[int band] => band switch
    {
        0 => Low,
        1 => LowMid,
        2 => Mid,
        3 => HighMid,
        4 => High,
        _ => throw new ArgumentOutOfRangeException(nameof(band)),
    };

    /// <summary>True when no band is turned up or down.</summary>
    [JsonIgnore]
    public bool IsFlat => Low == 0 && LowMid == 0 && Mid == 0 && HighMid == 0 && High == 0;

    /// <summary>A copy with another gain for one band, held within the range the equalizer allows.</summary>
    /// <param name="band">From 0, the lowest, to 4, the highest.</param>
    /// <param name="decibels">The new gain.</param>
    /// <returns>The changed setting.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="band"/> is not 0 to 4.</exception>
    public Tone With(int band, float decibels)
    {
        var gain = Math.Clamp(decibels, -MaxGain, MaxGain);
        return band switch
        {
            0 => this with { Low = gain },
            1 => this with { LowMid = gain },
            2 => this with { Mid = gain },
            3 => this with { HighMid = gain },
            4 => this with { High = gain },
            _ => throw new ArgumentOutOfRangeException(nameof(band)),
        };
    }
}
