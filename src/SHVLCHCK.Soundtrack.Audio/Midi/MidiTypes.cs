// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Audio.Midi;

/// <summary>The kind of a MIDI event, as the high half of its status byte.</summary>
public enum MidiCommandCode : byte
{
    /// <summary>A note is released.</summary>
    NoteOff = 0x80,
    /// <summary>A note starts. A velocity of zero means it is released.</summary>
    NoteOn = 0x90,
    /// <summary>A controller such as volume or pan changes.</summary>
    ControlChange = 0xB0,
    /// <summary>A channel switches to another instrument.</summary>
    PatchChange = 0xC0,
    /// <summary>A meta event: file information such as the tempo or a marker.</summary>
    MetaEvent = 0xFF,
}

/// <summary>The controllers the engine sends.</summary>
public enum MidiController : byte
{
    /// <summary>Selects the bank of instruments.</summary>
    BankSelect = 0,
    /// <summary>The volume of a channel.</summary>
    MainVolume = 7,
    /// <summary>The stereo position of a channel.</summary>
    Pan = 10,
    /// <summary>The volume of a channel on top of the main volume.</summary>
    Expression = 11,
}

/// <summary>The meta events the engine reads and writes.</summary>
public enum MetaEventType : byte
{
    /// <summary>Free text.</summary>
    TextEvent = 1,
    /// <summary>The name of a track.</summary>
    SequenceTrackName = 3,
    /// <summary>A marker that names a point in the song.</summary>
    Marker = 6,
    /// <summary>The end of a track.</summary>
    EndTrack = 0x2F,
    /// <summary>The tempo, in microseconds per quarter note.</summary>
    SetTempo = 0x51,
    /// <summary>The time signature.</summary>
    TimeSignature = 0x58,
}
