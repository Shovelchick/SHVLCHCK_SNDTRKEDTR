❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.3.0

# SHVLCHCK Soundtrack Editor 0.9.3.0: release notes

## About this release

The engine no longer uses NVorbis. The Ogg Vorbis reader that the export tests used to check the files the editor writes is now in this repository, written from the Vorbis I specification. MonoGame stays, and OggVorbisEncoder and ImGui are still the next steps in `docs/dev/OWN-CODE-PLAN.md`.

## Source code

### Added

- `OggVorbisDecoder` and `DecodedAudio` in `SHVLCHCK.Soundtrack.Export`: reads an Ogg Vorbis file (or its bytes) into interleaved float samples, its channel count and sample rate, and its comment tags (such as `LOOPSTART`). It covers Ogg pages and packets, the three headers, codebooks, floor type 1, residue types 0, 1 and 2, channel coupling, both block sizes with the correct window shapes, and an FFT-based inverse MDCT. Files that are not Ogg Vorbis, or that use floor type 0, are refused with `InvalidDataException`.
- Tests for it (`OggVorbisDecoderTests.cs`): length, rate, channels and tags, loud bursts after silence (which make the encoder switch block sizes), each channel keeping its own sound, an empty file, bad input and cut-off files.

### Changed

- The export tests read OGG files with `OggVorbisDecoder` instead of NVorbis, and the `NVorbis` package reference is gone from the solution.
- The version is 0.9.3.0.

## How it was checked

The decoder was compared with NVorbis on the 62 OGG files of a full game pack and on test tones and noise, before NVorbis was removed. Every file matched to rounding error (about 4e-7), with two exceptions that are not decoder differences:

- NVorbis clips samples to plus or minus 1.0, and the decoder here returns them as decoded. The encoder lets a few loud stinger samples go as high as 1.09.
- NVorbis returned 448 extra frames at the end of one file. The decoder returns the length the file states (its last page position), which is what NVorbis reported as the total.

## Known issues

- The decoder reads whole files at once, one stream per file. It is meant for checking exports and for tools, not for playing music; the stem player still reads WAV only.
- Floor type 0 (an old, rarely used form) is not supported.
- NVorbis still reaches games indirectly, because MonoGame itself depends on it. That is MonoGame's dependency, and it stays.
- OggVorbisEncoder and ImGui are still used.

## Manual verification

- Export a game pack as OGG, then open a few of its files in another audio program and check they play and loop as before (this release does not change how they are written).
