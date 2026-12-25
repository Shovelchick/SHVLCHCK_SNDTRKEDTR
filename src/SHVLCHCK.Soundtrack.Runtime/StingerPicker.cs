// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>
/// Chooses which version of a stinger to play, so that a cue heard again and again does not sound the same each time.
/// A stinger never plays the same version twice in a row.
/// </summary>
/// <param name="random">The source of choices, or null for a new one.</param>
public sealed class StingerPicker(Random? random = null)
{
    private readonly Random _random = random ?? new Random();
    private readonly Dictionary<string, int> _last = [];

    /// <summary>Chooses a version and remembers it.</summary>
    /// <param name="name">The stinger's name.</param>
    /// <param name="count">How many versions it has.</param>
    /// <returns>The version, from 0 to <paramref name="count"/> - 1. It differs from the last one for this name when there is more than one.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is less than one.</exception>
    public int Next(string name, int count)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        lock (_last)
        {
            var version = !_last.TryGetValue(name, out var last) ? _random.Next(count)
                : count == 1 ? 0
                : (last + 1 + _random.Next(count - 1)) % count;
            _last[name] = version;
            return version;
        }
    }

    /// <summary>Records a version chosen by someone else, so the next choice for this name differs from it.</summary>
    /// <param name="name">The stinger's name.</param>
    /// <param name="version">The version that played.</param>
    public void Played(string name, int version)
    {
        ArgumentNullException.ThrowIfNull(name);
        lock (_last) _last[name] = version;
    }
}
