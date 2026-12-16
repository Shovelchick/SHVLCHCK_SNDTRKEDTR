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
    public Rng(ulong seed, string stream)
    {
        // FNV-1a, because string.GetHashCode differs between runs.
        var hash = 14695981039346656037UL;
        foreach (var c in stream) hash = unchecked((hash ^ c) * 1099511628211UL);
        _increment = (hash << 1) | 1;
        NextUInt();
        _state = unchecked(_state + seed);
        NextUInt();
    }

    public uint NextUInt()
    {
        var old = _state;
        _state = unchecked(old * 6364136223846793005UL + _increment);
        var shifted = unchecked((uint)(((old >> 18) ^ old) >> 27));
        return uint.RotateRight(shifted, (int)(old >> 59));
    }

    /// <summary>Returns a value from zero up to, but not including, <paramref name="max"/>.</summary>
    public int Next(int max) => (int)(((ulong)NextUInt() * (uint)max) >> 32);

    public bool Chance(int percent) => Next(100) < percent;

    public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];
}
