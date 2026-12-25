❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/RepositoryTemplate-336x220.png" alt="Repository Template">

  <h1>Roadmap</h1>

</div>

This roadmap lists what is done and what is open. It holds no dates. The plan for 1.0 waits until the owner decides it.

## Done

- Composing from a seed with genres, styles, templates, locks and variations (0.1 to 0.4).
- Sections A, B, C and Break, parts, remixes, eight game states, 15 stingers with versions, and schema 5 projects (0.9.0.0).
- The project's own engine and interface in place of NAudio, NVorbis and ImGui (0.9.2.0 to 0.9.4.0).
- OGG game packs that play in games (0.9.5.0).
- Two code reviews worked through (0.9.6.0 to 0.9.8.0 and 0.9.11.0).
- Choosing what goes in a game pack, a NEW button, and export progress (0.9.9.0 to 0.9.11.0).
- The license texts shipped with the editor, and a folder publish so OpenAL Soft stays a separate file (0.9.12.0).

## Open

- **Mac testing.** The new interface and the editor on a Mac have not been reported as tested.
- **Audio device recovery** has not been tried with a real device.
- **How the macOS version ships** is undecided.
- **SoundFont playback** lacks the modulation envelope, filter changes by envelope or LFO, pitch bend and the sustain pedal.
- **OGG packs use as much memory as WAV packs** because they are decoded when loaded.
- **NuGet.** The libraries are not published to NuGet.
- **Single-sample import** is not built.
- **A look-ahead limiter** instead of soft clipping is not built.
- **Tuning by ear.** Stingers, sections, remixes and states need listening to.
- **OggVorbisEncoder** is the last third-party codec in use. Replacing it is undecided; keeping it is the current choice.

## 1.0

Not planned yet. See [Known issues](KNOWN-ISSUES.md) for what is open today.

***

❰ [Back to repository main page](../README.md)
