// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Collections;

namespace SHVLCHCK.Soundtrack.Audio.Midi;

/// <summary>The tracks of a MIDI file and the resolution that times them.</summary>
public sealed class MidiEventCollection : IEnumerable<IList<MidiEvent>>
{
    private readonly List<List<MidiEvent>> _tracks = [];

    /// <summary>Creates an empty collection.</summary>
    /// <param name="fileType">0 for one track, 1 for several that play together.</param>
    /// <param name="deltaTicksPerQuarterNote">The ticks in a beat.</param>
    /// <exception cref="ArgumentOutOfRangeException">The type or the resolution is out of range.</exception>
    public MidiEventCollection(int fileType, int deltaTicksPerQuarterNote)
    {
        if (fileType is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(fileType));
        if (deltaTicksPerQuarterNote is < 1 or > short.MaxValue) throw new ArgumentOutOfRangeException(nameof(deltaTicksPerQuarterNote));
        FileType = fileType;
        DeltaTicksPerQuarterNote = deltaTicksPerQuarterNote;
    }

    /// <summary>0 for one track, 1 for several that play together, 2 for several that play one after another.</summary>
    public int FileType { get; }

    /// <summary>The ticks in a beat.</summary>
    public int DeltaTicksPerQuarterNote { get; }

    /// <summary>How many tracks there are.</summary>
    public int Tracks => _tracks.Count;

    /// <summary>The events of a track.</summary>
    /// <param name="track">The track, from 0.</param>
    public IList<MidiEvent> this[int track] => _tracks[track];

    /// <summary>Adds an empty track.</summary>
    /// <returns>Its events.</returns>
    public IList<MidiEvent> AddTrack()
    {
        var track = new List<MidiEvent>();
        _tracks.Add(track);
        return track;
    }

    /// <summary>
    /// Puts every track in time order, with ties kept in the order they were added except that meta events come
    /// first, and ends each with an end of track event. Call it before <see cref="MidiFile.Export"/>.
    /// </summary>
    public void PrepareForExport()
    {
        foreach (var track in _tracks)
        {
            track.RemoveAll(e => e is MetaEvent { MetaEventType: MetaEventType.EndTrack });
            var last = track.Count == 0 ? 0 : track.Max(e => e.AbsoluteTime);
            // OrderBy is stable.
            var ordered = track.OrderBy(e => e.AbsoluteTime).ThenBy(e => e is MetaEvent ? 0 : 1).ToList();
            ordered.Add(new MetaEvent(MetaEventType.EndTrack, [], last));
            track.Clear();
            track.AddRange(ordered);
        }
    }

    /// <inheritdoc />
    public IEnumerator<IList<MidiEvent>> GetEnumerator() => _tracks.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
