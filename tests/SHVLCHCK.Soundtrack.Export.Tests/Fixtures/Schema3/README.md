# Version 0.3.6 project-format regression fixtures

These files were captured from the unchanged schema 3 implementation on macOS arm64 using .NET 11.0.1.

- Six project fixtures: each built-in style, a mood/remix combination, a custom mix and EQ, and an engine-exported MIDI file reimported using `MidiFiles.Read`.
- The accompanying SHA-256 files fingerprint section names, chords, roles and note fields, including order, rather than JSON formatting.
- `stingers.txt`: fingerprints for all 13 stinger kinds, all four modes, all seven starting chords and two tonics.
- `arrangements.txt`: fingerprints and continuous parameters for three seeds, three moods and every combination of the four remix flags.
- `rms.txt`: thirty 100 ms RMS windows for each built-in style and each built-in state at 48 kHz, using the existing renderer. Realistic uses its synth fallback (no external SoundFont). The test allows an absolute tolerance of 0.001 or relative tolerance of 3%, whichever is greater.

The fingerprints and RMS values are frozen expectations. Do not refresh them from a newer engine simply to make a regression test pass.
