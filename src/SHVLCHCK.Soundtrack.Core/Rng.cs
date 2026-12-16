// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// A small PCG32 generator. <see cref="Random"/> is not used because its seeded sequence
/// is not guaranteed to stay the same across .NET versions.
/// </summary>
public sealed class Rng
{
    private ulong _state;
    private readonly ulong _increment;

    /// <summary>Creates a stream. Different <paramref name="stream"/> names give independent sequences.</summary>
    /// <param name="seed">Chooses the sequence.</param>
    /// <param name="stream">Names the stream.</param>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is null.</exception>
    public Rng(ulong seed, string stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        // FNV-1a, because string.GetHashCode differs between runs.
        var hash = 14695981039346656037UL;
        foreach (var c in stream) hash = unchecked((hash ^ c) * 1099511628211UL);
        _increment = (hash << 1) | 1;
        NextUInt();
        _state = unchecked(_state + seed);
        NextUInt();
    }

    /// <summary>Returns the next 32 random bits.</summary>
    /// <returns>A number from zero to <see cref="uint.MaxValue"/>.</returns>
    public uint NextUInt()
    {
        var old = _state;
        _state = unchecked(old * 6364136223846793005UL + _increment);
        var shifted = unchecked((uint)(((old >> 18) ^ old) >> 27));
        return uint.RotateRight(shifted, (int)(old >> 59));
    }

    /// <summary>Returns a value from zero up to, but not including, <paramref name="max"/>.</summary>
    public int Next(int max) => (int)(((ulong)NextUInt() * (uint)max) >> 32);

    /// <summary>Returns true with the given likelihood.</summary>
    /// <param name="percent">From 0 to 100.</param>
    /// <returns>True or false.</returns>
    public bool Chance(int percent) => Next(100) < percent;

    /// <summary>Chooses one item.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items to choose from. There must be at least one.</param>
    /// <returns>The chosen item.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
    public T Pick<T>(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items[Next(items.Count)];
    }
}
