// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// What a new variation must leave alone: whole parts, and single bars of the sections.
/// </summary>
/// <param name="Parts">One bit per <see cref="Role"/>.</param>
/// <param name="Bars">Ten bits per <see cref="SectionKind"/>.</param>
public readonly record struct Locks(int Parts = 0, ulong Bars = 0)
{
    /// <summary>Whether a whole part is locked.</summary>
    /// <param name="role">The part.</param>
    /// <returns>True if it is locked.</returns>
    public bool Part(Role role) => (Parts & (1 << (int)role)) != 0;

    /// <summary>Whether a bar of a section is locked.</summary>
    /// <param name="section">The section.</param>
    /// <param name="bar">The bar, from 0.</param>
    /// <returns>True if it is locked.</returns>
    public bool Bar(SectionKind section, int bar) => bar is >= 0 and < BarsPerSection && (Bars & Bit(section, bar)) != 0;

    /// <summary>Locks a part, or unlocks it if it was locked.</summary>
    /// <param name="role">The part.</param>
    /// <returns>The changed locks.</returns>
    public Locks Toggle(Role role) => this with { Parts = Parts ^ (1 << (int)role) };

    /// <summary>Locks a bar, or unlocks it if it was locked. Only the first ten bars of a section can be locked.</summary>
    /// <param name="section">The section.</param>
    /// <param name="bar">The bar, from 0.</param>
    /// <returns>The changed locks.</returns>
    public Locks Toggle(SectionKind section, int bar) =>
        bar is >= 0 and < BarsPerSection ? this with { Bars = Bars ^ Bit(section, bar) } : this;

    private const int BarsPerSection = 10;

    private static ulong Bit(SectionKind section, int bar) => 1UL << ((int)section * BarsPerSection + bar);
}
