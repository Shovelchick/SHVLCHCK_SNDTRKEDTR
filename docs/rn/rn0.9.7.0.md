❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.7.0

# SHVLCHCK Soundtrack Editor 0.9.7.0: release notes

## About this release

The smaller items from the code review of 0.9.5.0. Nothing is added and no file format changes.

## Source code

### Fixed

- **Memory while loading an OGG pack.** `OggVorbisDecoder` kept every decoded block in a list and then copied them into one array. It now decodes straight into one array sized from the file's last page. `StemPlayer` also reads at most three stems at a time instead of all of them, which lowers the peak memory of a load.
- **Errors when loading a pack.** `StemPlayer.Load` gave an `AggregateException` when a file of a pack folder was missing. It now throws the file's own error (an `IOException`), as `PackManifest.Load` does.
- **Pack file names.** A name in a manifest must stay inside the pack folder. A full path or a `..` is refused with `InvalidDataException`. A stem whose name is not one of the parts (for example a number) is ignored instead of breaking the load.
- **Audio device lost.** If the headphones are unplugged or the default device changes, `SoundtrackOutput` now closes the dead output and opens the new one, trying again every second until it works. A failure while opening the output also no longer leaves the device and its context open.
- **SoundFont playback.** A sample now starts when the volume envelope's delay is over, instead of the delay running through its first milliseconds. A filter with no resonance is flat until its cutoff, instead of having a small bump there. Start, end and loop address offsets set on a preset are ignored, as the SoundFont specification says.
- **A program folder that cannot be written to.** The editor still keeps its settings and projects beside the program. If that folder cannot be written to, it now says so when it starts, instead of losing the settings and failing at the first save.

### Tests

- A pack file name outside the folder, or a full path, is refused. A missing stem in a folder pack gives an `IOException`, and a stem named `99` is ignored.
- The decoder gives exactly the length the last page says, and still decodes when that number is nonsense.
- SoundFont zones: preset address offsets are ignored, and a filter without resonance has Q 0.707.
- The program folder check reports a folder that does not exist and not one that can be written to.

### Not tested

- The audio device change and the failed open need a real device to unplug, so they are not covered by tests.
- A Mac app opened from Downloads is still to be tried on a Mac.
- The change to the SoundFont delay is not covered by a test; it needs a font with a delay set.
