// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// One role's strip on the mixer. Volume 1 leaves the part as the style made it. <c>Eq</c> is the part's own
/// equalizer, which a SoundFont style does not use.
/// </summary>
public sealed record Channel(
    float Volume = 1, float Pan = 0, float Reverb = 0, float Echo = 0, bool Mute = false, bool Solo = false,
    Tone Eq = default);

/// <summary>
/// The mixer: a strip per role, the shared reverb and echo they send to, and the equalizer for the
/// whole mix (<c>Master</c>).
/// </summary>
public sealed record Mix(
    Channel Drums, Channel Bass, Channel Harmony, Channel Melody, Channel Percussion, Channel Pad, Channel CounterMelody,
    float RoomSize = 0.5f, float EchoBeats = 0.75f, float EchoFeedback = 0.3f, Tone Master = default)
{
    /// <summary>The strip of one role.</summary>
    /// <param name="role">The role.</param>
    public Channel this[Role role] => role switch
    {
        Role.Drums => Drums,
        Role.Bass => Bass,
        Role.Harmony => Harmony,
        Role.Melody => Melody,
        Role.Percussion => Percussion,
        Role.Pad => Pad,
        _ => CounterMelody,
    };

    /// <summary>A copy with another strip for one role.</summary>
    /// <param name="role">The role.</param>
    /// <param name="channel">The new strip.</param>
    /// <returns>The changed mix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is null.</exception>
    public Mix With(Role role, Channel channel)
    {
        ArgumentNullException.ThrowIfNull(channel);
        return role switch
        {
            Role.Drums => this with { Drums = channel },
            Role.Bass => this with { Bass = channel },
            Role.Harmony => this with { Harmony = channel },
            Role.Melody => this with { Melody = channel },
            Role.Percussion => this with { Percussion = channel },
            Role.Pad => this with { Pad = channel },
            _ => this with { CounterMelody = channel },
        };
    }

    /// <summary>The volume a role is heard at once mute and solo are taken into account.</summary>
    public float Level(Role role)
    {
        var channel = this[role];
        var soloed = Drums.Solo || Bass.Solo || Harmony.Solo || Melody.Solo || Percussion.Solo
            || Pad.Solo || CounterMelody.Solo;
        return channel.Mute || (soloed && !channel.Solo) ? 0 : Math.Clamp(channel.Volume, 0, 2);
    }
}
