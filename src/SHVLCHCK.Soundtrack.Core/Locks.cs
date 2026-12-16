namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// What a new variation must leave alone: whole parts, and single bars of the sections.
/// </summary>
/// <param name="Parts">One bit per <see cref="Role"/>.</param>
/// <param name="Bars">Sixteen bits per <see cref="SectionKind"/>.</param>
public readonly record struct Locks(int Parts = 0, ulong Bars = 0)
{
    public bool Part(Role role) => (Parts & (1 << (int)role)) != 0;

    public bool Bar(SectionKind section, int bar) => bar < 16 && (Bars & Bit(section, bar)) != 0;

    public Locks Toggle(Role role) => this with { Parts = Parts ^ (1 << (int)role) };

    /// <summary>Only the first sixteen bars of a section can be locked.</summary>
    public Locks Toggle(SectionKind section, int bar) =>
        bar < 16 ? this with { Bars = Bars ^ Bit(section, bar) } : this;

    private static ulong Bit(SectionKind section, int bar) => 1UL << ((int)section * 16 + bar);
}
