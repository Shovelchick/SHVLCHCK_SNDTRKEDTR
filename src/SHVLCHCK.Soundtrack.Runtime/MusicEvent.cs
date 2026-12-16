namespace SHVLCHCK.Soundtrack.Runtime;

public enum MusicEventKind { Beat, Section, State, Stinger, Ended }

/// <summary>Something that happened in the music.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Name">The section, state or stinger, where there is one.</param>
/// <param name="Bar">Bar within the section, from 1.</param>
/// <param name="Beat">Beat within the bar, from 1.</param>
public readonly record struct MusicEvent(MusicEventKind Kind, string Name, int Bar, int Beat);
