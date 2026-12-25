❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/RepositoryTemplate-336x220.png" alt="Repository Template">

  <h1>Known Issues</h1>

</div>

Known problems in version 0.9.11.0. Fixed ones are in the [changelog](CHANGELOG.md).

## Sound

- **SoundFont playback is partial.** The built-in SoundFont player does not support the modulation envelope, filter changes by envelope or LFO, pitch bend or the sustain pedal. Realistic parts may sound plainer than in a full SoundFont player.
- **No SoundFont is included**, and echo, drive and the per-part equalizer do not apply to SoundFont parts (use the Master row). Single-sample import is not built yet.
- **Peaks are soft-clipped**, not run through a look-ahead limiter.
- **Several sounds are first guesses.** The 32 stinger tunes, the sections C and Break, the Pad and Counter-melody, the five remixes and the five newer game states were tested but have not all been heard on screen. Expect to tune them by ear. Half-time drops the second half of each bar's drum notes, so fills are lost, and Swing moves only off-beat eighths.
- **The break in a pack** is one mix with every layer on. The game state's muting and intensity do not change it.

## Game packs

- **OGG packs use as much memory as WAV packs**, because the stems are decoded when the pack loads. OGG saves disk space only.
- **The stem player has a fixed tempo and key.** Use live synthesis for tempo, mood and key-aware stingers.
- **A single-file editor publish** keeps the SHVLCHCK libraries inside the program, so exported packs have no libraries beside them. The pack's README says where to get them.

## Platforms and testing

- **The new interface has not been tested on a Mac.** No test is reported yet.
- **Audio device recovery** (unplugging or changing the device while playing, added in 0.9.7.0) is tested only with a stand-in, not with a real device.
- **How the macOS version will ship is undecided.**
- **The 0.9.11.0 changes** (waiting for an export when closing, the progress bar on every tab) have not yet been tried on screen, on Windows or a Mac.
- **Screen readers are not supported.**

## Projects

- **Built-in stinger versions** are not saved in a project. They follow a cue's saved first version only while that is the original; once a cue's saved definition is edited, it has one version.
- **Closing cannot be cancelled.** MonoGame cannot cancel a window closing, so the editor cannot warn you about an export under way; it waits up to a minute instead.

***

❰ [Back to repository main page](../README.md)
