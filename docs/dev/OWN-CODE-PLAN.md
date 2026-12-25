❰ [Back to repository main page](../../README.md)

# Plan: write our own code in place of outside libraries

**Decision (25 December 2026).** The engine stops depending on outside code libraries, one at a time, keeping the app working
after every step. MonoGame stays, with the SDL and OpenAL libraries it brings: replacing it would mean writing our own window,
graphics, input and audio output for Windows and macOS, and a game that uses the music needs MonoGame anyway. The operating
system's own features (starting a file dialog, opening a folder, the macOS display and audio calls) stay too, as long as the app
runs on Windows and macOS.

## Rules for every step

- **Write from the format, not from the library.** Each replacement is written from the published specification of the file
  format or the textbook description of the algorithm. A library's source is read only to find out what it does (its limits and
  defaults), never copied or adapted, so its license terms do not carry over.
- **Compare before and after.** Render the same songs on the commit before the step and on the commit after it with
  `tools/RenderCompare`, and report every difference. Where output cannot be identical, say how close it is.
- **Keep it working.** Each step ends with a solution that builds, passes its tests and runs on both systems, committed on its own.
- **Test the new code directly**, not only through what used it before.
- **Whoever fixes a bug owns it.** Every library replaced is a library whose bugs are now ours, so each step adds tests for the
  cases that matter.

## Where things stand (0.9.12.0)

| Library | Used for | Status |
|---------|----------|--------|
| NAudio (Core, Midi, Sampler) | MIDI events and files, filters, reverb, echo, chorus, SoundFont player, WAV reading in tests | **Replaced in 0.9.2.0** |
| NVorbis | Reading OGG files (the export tests, to check what was written) | **Replaced in 0.9.3.0** |
| Hexa.NET.ImGui (with Dear ImGui) | The editor's interface | **Replaced in 0.9.4.0** |
| OggVorbisEncoder | Writing OGG files | Planned, step 4, or keep |
| MonoGame | Window, graphics, input, audio output | Stays |

## Step 1: NAudio (done in 0.9.2.0)

What was replaced, and by what, all in `SHVLCHCK.Soundtrack.Audio`:

| Was | Now | Written from |
|-----|-----|--------------|
| `NAudio.Midi` events and `MidiFile` | `Midi/` | The Standard MIDI Files specification |
| `BiQuadFilter` | `Dsp/LowPassFilter` | The RBJ audio EQ cookbook |
| `ReverbEffect` | `Dsp/ReverbEffect` | The public domain Freeverb design (Schroeder and Moorer) |
| `DelayEffect` | `Dsp/EchoEffect` | A feedback delay line |
| `ChorusEffect` | `Dsp/ChorusEffect` | A swept delay line |
| `NAudio.SoundFont` and `SoundFontSampler` | `SoundFonts/` | The SoundFont 2.04 specification |
| `WaveFileReader` (tests) | `TestWav` in the export tests | The WAV (RIFF) format |

How the old behaviour was found out: the old effects were run on test signals and their impulse responses compared with ours
until the two matched. The echo, the filter and the reverb now match sample for sample (differences of 1e-7), and the chorus to
within 1e-4 on noise. The first full render of every style matched the old one to rounding error (119 to 140 dB signal to
difference), and the MIDI files written are byte for byte the same.

What is not the same: the SoundFont player. See the release notes for 0.9.2.0.

## Step 2: NVorbis (done in 0.9.3.0)

Used only by the export tests to read back the OGG files the editor wrote.

- Write a small Ogg Vorbis decoder from the Vorbis I specification (Xiph.Org): Ogg page and packet parsing, the three headers,
  codebooks, floor type 1, residue types 0 to 2, channel coupling, the inverse MDCT, windowing and overlap-add.
- Only files this program writes need to decode, which keeps the first version small. Reading arbitrary files is a later extension.
- Check: decode every OGG the exporter writes and compare with the samples that went in (the loss is the encoder's, so compare
  with the old decoder's output, which should agree to rounding error).
- Risk: medium. The format is well documented, and the decoder is deterministic, so it can be compared exactly.

## Step 3: ImGui (done in 0.9.4.0)

The editor's interface: every tab, button, slider, text box and scroll area.

- This is the largest step. It means our own immediate-mode layout, text drawing, input handling and clipping on top of
  MonoGame's `SpriteBatch`, and a replacement for Dear ImGui's font atlas, which we feed the Roboto fonts already shipped.
- Do it by screen, starting with the controls every screen shares (button, slider, checkbox, text box, combo, scroll, tooltip,
  popup), then replacing one tab at a time behind a switch, so the old and new interface can be compared side by side.
- Check: screenshots of every tab before and after, the existing editor tests, and a keyboard and mouse walk-through on both systems.
- Risk: high. It is a lot of surface area. It gives full control of the look.

## Step 4: OggVorbisEncoder

Writing OGG files.

- A basic encoder (fixed block sizes, one floor and residue configuration, no bit reservoir) is a few days of work but makes
  larger or worse sounding files than a tuned library. A good one (psychoacoustic noise shaping, tuned codebooks) is much more.
- Recommendation: do this last, and only if file size and quality are acceptable against the library's. Otherwise keep it as the
  one remaining dependency. WAV export does not need it.
- Check: file size and a listening test against the library's output at the same quality setting.

## Order and stopping points

Steps 1 and 2 are independent of the rest and can be stopped after. Step 3 can be stopped after any tab. Step 4 is optional.
