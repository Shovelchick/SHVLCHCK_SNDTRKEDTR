❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.2.0

# SHVLCHCK Soundtrack Editor 0.9.2.0: release notes

## About this release

The engine no longer uses NAudio. The code that NAudio did for it (MIDI files, a filter, reverb, echo, chorus and the SoundFont player) is now in this repository, written from the published format specifications. MonoGame stays. Replacing the other libraries is planned in `docs/dev/OWN-CODE-PLAN.md`.

## Source code

### Added

- `SHVLCHCK.Soundtrack.Audio.Midi`: MIDI events (`NoteEvent`, `NoteOnEvent`, `ControlChangeEvent`, `PatchChangeEvent`, `TextEvent`, `TempoEvent`, `TimeSignatureEvent`), `MidiEventCollection` and `MidiFile`, which reads and writes Standard MIDI Files (running status, variable length times, note on with no velocity as note off, files cut short reported as `InvalidDataException`).
- `SHVLCHCK.Soundtrack.Audio.Dsp`: `LowPassFilter`, `ReverbEffect` (the public domain Freeverb design), `EchoEffect`, `ChorusEffect` and `DelayLine`.
- `SHVLCHCK.Soundtrack.Audio.SoundFonts`: a SoundFont 2 reader and a sixteen-channel player. It supports preset and instrument zones and global zones, key and velocity ranges, generators added up as the specification describes, loops (continuous and until release), the volume envelope (delay, attack, hold, decay, sustain, release), tuning, pan, initial attenuation, the low-pass filter and its resonance, vibrato (the vibrato LFO, and the modulation LFO treated as a second vibrato), exclusive classes, percussion on channel 10 and on any channel set to bank 120, and 96 voices with stealing.
- `tools/RenderCompare`, a throwaway tool that renders songs and compares two renders. See its README.
- New tests for all of the above (`OwnCodeTests.cs`), and a small WAV reader for the export tests (`TestWav.cs`).

### Changed

- `StemPlayer` and `SongRenderer` use `LowPassFilter`; `SynthBand` uses `ChorusEffect`; `SongRenderer` uses `ReverbEffect` and `EchoEffect`. `SynthInstrument` no longer implements NAudio's `IMidiInstrument` and has no `WaveFormat`.
- The SoundFont reverb send now feeds the renderer's reverb, so the song's room size applies to SoundFont styles as it does to the synthesised ones. Echo is still not sent from SoundFont parts.
- The pack kit's README no longer mentions NAudio's DLLs.
- The version is 0.9.2.0 (the packages are 0.9.2).

### Removed

- The `NAudio.Core`, `NAudio.Midi`, `NAudio.Sampler` and `NAudio.Wasapi` packages, `spikes/AudioSpike` (a Phase 0 experiment that used NAudio's Windows-only loopback capture) and `NAudioSequencerTests` (which recorded how NAudio's sequencer behaved, not ours). NAudio is out of `THIRD-PARTY-NOTICES.md`.

### Fixed

- A layer that is muted before a SoundFont song starts, as a game state can do, was played at full volume until it was first faded; now it is silent.
- `CustomStatesAndCuesAreUsedOnPlaybackAndInPacks` failed two times in three, because the stinger it plays is one of three versions chosen at random and only the first was emptied. It now asks for the first.

## How the new code compares with NAudio

Songs were rendered before and after, 20 seconds each, three songs in every style, and compared. `tools/RenderCompare` does it again.

| Style | Result |
|-------|--------|
| Chiptune, Electronic, Retro synth, Soft pads, Handheld | Identical to rounding error: the signal is 119 to 140 dB above the difference, and the largest difference in any sample is 0.00001. |
| MIDI export (three songs) | Byte for byte identical. |
| Realistic (SoundFont) | Different, as expected. See below. |

The effects were matched against NAudio's by feeding both the same signals. The echo and the filter agree to 1e-7, the reverb exactly, and the chorus to a total squared difference of 1e-4 over two seconds of noise (its low-frequency oscillator keeps its phase in a 32-bit number, as NAudio's does, which is what makes the difference this small).

### The SoundFont player

This is a new player rather than a copy of NAudio's, and it has not been tried with a full General MIDI SoundFont, because there is none on the test machine. It was compared on the one-sample SoundFont the tests use:

- Loudness is the same (within 1 percent) and the energy in every frequency band is within about 2 dB. The waveform is not identical (5.6 dB signal to difference), as it should not be when the envelope, interpolation and reverb are different code.
- The player is silent for a channel whose program the SoundFont does not have, as NAudio's was. Missing banks fall back to bank 0, and a missing kit to the first kit.
- Level is set by a single constant (`SampleGain`) chosen to match the old output on that font. A real SoundFont with a different recorded level, or with large initial attenuation values, may be louder or quieter than before by a few decibels. Please listen to a song with your SoundFont and tell me if it is.
- Not supported: modulators other than the General MIDI defaults (velocity, volume and expression follow the squared curves of the specification; pan is linear; the reverb send is a controller), the modulation envelope, filter changes by envelope or LFO, pitch bend, the sustain pedal, and 24-bit samples (the extra bits are ignored).

## Known issues

- The SoundFont player has not been heard with a real SoundFont. See above.
- OGG reading and writing, and the editor's interface, still use NVorbis, OggVorbisEncoder and ImGui. They are the next steps in the plan.
- Existing issues listed in earlier releases are not addressed by this release.

## Manual verification

- Open a project in a SoundFont style (Realistic) with a General MIDI SoundFont. Play it, compare its loudness and tone with 0.9.1.0, and check the drums, bass, harmony, melody, pad and counter-melody all sound and the MIXER's volume, pan and reverb sliders work.
- Play a synthesised style with a fresh project and compare it with 0.9.1.0: it should sound the same.
- Export a game pack and check its README no longer mentions NAudio, then use the pack in a game with only the `SHVLCHCK.Soundtrack` projects referenced.
- Export MIDI, open it in another program, and import it again.
