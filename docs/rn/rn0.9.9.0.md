❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.9.0

# SHVLCHCK Soundtrack Editor 0.9.9.0: release notes

## About this release

A full game pack is large (about 320 to 450 MB of WAV for one song), and a game that needs only a main theme does not need most of it. You can now choose what goes in a pack.

## Editor

### Added

- **Choose what to export.** **Export game pack...** on the FILES tab opens a panel with a tick box for each component, in four groups: the mix of each game state, the stem of each part, each of the 15 stingers, and the outro, break and MIDI file. The panel shows about how big the pack will be, and a tooltip on each choice shows its own size.
- **Include all components** ticks everything. **Include nothing** clears every tick, so you can tick just a main theme. **Export** stays off until something is ticked. The choices are kept for the rest of the session.
- **Export all saved projects** still writes every component.

## Source code

### Added

- `PackContents` says which components `GamePack.Export` and `GamePack.ExportArchive` write (new `contents` argument; null is everything, as before).
- `PackSizes.Estimate` gives about how big each component will be without rendering anything.
- `PackManifest.NotIncluded` (`not-included-in-game-pack`) and `PackManifest.IsIncluded`.
- The generated `SoundtrackSetup.cs` has `HasStinger(name)` and `HasBreak`, and `PlayBreak` returns whether it played.

### Changed

- A component that is left out is still in `manifest.json` (every state, part and stinger, the outro, the break and the MIDI file), with `not-included-in-game-pack` where its file name would be. Its `stingerVersions` entry is missing, and `breakFrames` is 0 for a missing break.
- The manifest spelling is "game-pack" with a "ck", as the rest of the app says "game pack".
- `StemPlayer` skips stems and a break the manifest marks as not included. With no stems it throws `InvalidDataException` saying the pack has no stems.
- The generated `SoundtrackSetup.cs` skips stingers that are left out, and its methods for them do nothing. `PlayBreak` is always there, and returns false if the pack has no break. A pack with no stems has no `SoundtrackSetup.cs`, as before.
- The pack's `README.md` lists only what is in the pack, and has a "Left out of this pack" section.
- The loop points in a manifest come from the song and not from the last looping file written, so a pack with no mix or stem still has them.

### What a game gets for something left out

- A **state** is still played, from the stems in the pack, because every state's settings stay in the manifest. (The state's own mix file is for other engines.)
- A **stem** that is left out is silent. With no stems the pack cannot be loaded by `StemPlayer`.
- A **stinger** or the **break** that is left out does nothing. It does not throw.
- Packs exported by older versions have no such entries and load as before.

### Tests

- A main theme only pack holds one mix and the manifest, and names everything else as not included.
- Loop points are the same whatever is included, and match a rendered mix.
- `StemPlayer` plays a pack with some stems, stingers and the break left out, and refuses one with no stems with a clear message.
- The setup file and README of a partial pack say what is left out; a full pack has no "Left out" section.
- The size estimate is within 3% of the files of a WAV pack, and Ogg is much smaller.

### Not tested

- The panel itself (it is drawn by the editor's own interface, which has no automated test), and its look at the minimum window width, on macOS.
