❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.5.0

# SHVLCHCK Soundtrack Editor 0.9.5.0: release notes

## About this release

Game packs exported as OGG can now be played in a game. Before, `StemPlayer` and the generated `SoundtrackSetup.cs` only worked with WAV packs, which are about 447 MB per song. An OGG pack is far smaller and plays the same way, including the break, the game states and all three versions of each stinger. No new outside libraries are used; the reader is our own Ogg Vorbis decoder from 0.9.3.0.

## Source code

### Added

- `PackAudio` in `SHVLCHCK.Soundtrack.Runtime`: reads a pack's audio file as 16 bit stereo samples, from WAV or Ogg Vorbis (recognised by the file's contents, not its name). A mono OGG file is played in both ears.
- `PackSounds.Load` in `SHVLCHCK.Soundtrack.MonoGame`: turns a pack's audio file, WAV or OGG, into a `SoundEffect`. The generated `SoundtrackSetup.cs` uses it for stingers.

### Changed

- `OggVorbisDecoder` and `DecodedAudio` moved from `SHVLCHCK.Soundtrack.Export` to `SHVLCHCK.Soundtrack.Audio` (namespace `SHVLCHCK.Soundtrack.Audio`), so the runtime library can use them without the exporter.
- `StemPlayer` reads WAV or OGG stems and break. OGG is decoded when the pack loads, with the stems read side by side, so loading takes longer than for WAV, and the decoded music takes the same memory as a WAV pack. It also checks that each file's sample rate matches the manifest.
- `PackKit` writes `SoundtrackSetup.cs` for every pack with stems, WAV or OGG. The README of an OGG pack now has the same MonoGame steps and says the pack is decoded on load.
- The manual (`05-game-integration.md`, `04-projects-and-exports.md`, `06-reference.md`) and `README.md` no longer say OGG packs cannot be played.

### Tests

- An OGG pack plays like the WAV pack of the same song, including state change and break; an OGG `.sndtrk` plays and its stingers decode; a stem that is neither WAV nor OGG is refused.
- The pack kit tests now expect the C# file and the decoding note for OGG packs.

### Not changed

- The pack's stems are still decoded in full when it loads; streaming from disk would need a streaming decoder and is not part of this release.
