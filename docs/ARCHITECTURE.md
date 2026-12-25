# SHVLCHCK Soundtrack Editor: architecture and phased plan

Status: phases 0 to 6 done, 2026-12-16. Platform testing is complete for Windows only. Left out of phase 3: single-sample and SFZ import, a look-ahead limiter and LUFS normalization. See the [phase 0 results](PHASE0-RESULTS.md). The game API below is an early sketch; the README shows the current one.

## 1. Goal and scope

A desktop editor and a small runtime library, built with MonoGame, .NET 11 and C#, for composing game soundtracks that adapt to gameplay. **Adaptive music matters most**, so the design is built around it from the first phase.

### 1.1 Requested features

| # | Feature | Phase |
|---|---------|-------|
| R1 | Genres (classical, rock, pop, ...) | 1 (one), 3 |
| R2 | Styles (chiptune, electronic, realistic, ...) | 1 (one), 3 |
| R3 | Effects (reverb, ...) | 3 |
| R4 | Real-time tempo, octave, etc. | 1 (tempo, octave), 2 |
| R5 | Remixes (simple, complex, slower, sadder) | 4 |
| R6 | Export WAV, OGG, ... | 1 (WAV), 5 |
| R7 | Sleek UI | every phase, polish in 6 |
| R8 | Adaptive layers, stems, state-driven fades, crossfades | 1, 2 |
| R9 | Seeds and named presets | 1 (seeds), 3 (presets) |
| R10 | Mood and intensity sliders | 4 |
| R11 | Seamless looping with intro and outro | 1 |
| R12 | Stingers in the current key and style | 2 |
| R13 | MIDI import and export | 5 |
| R14 | Stem export | 5 |
| R15 | Runtime library separate from the editor | 1, 2 |
| R16 | Undo/redo, waveform or piano roll, project file | 2 (file, undo), 4 (piano roll) |
| R17 | Generated music belongs to the user | 1 (notice), 5 (export metadata) |

### 1.2 Suggested additions

These were suggested by Claude, and are treated as accepted by implication. Cut any of them freely.

| # | Suggestion | Phase |
|---|------------|-------|
| S1 | Key, scale, chord progression and harmonic rules | 1 |
| S2 | Lock bars or instruments and regenerate the rest | 4 |
| S3 | Section structure (intro, A, B, bridge, outro) with variation | 2 |
| S4 | SoundFont (.sf2) and user sample import | 3 |
| S5 | Beat, bar and marker events | 2 |
| S6 | Vertical and horizontal adaptivity, quantized transitions | 1 (vertical), 2 |
| S7 | Ducking and sidechain | 2 |
| S8 | Simple parameter API and named game states | 1 |
| S9 | CPU budgets, pre-rendered stem fallback, streaming | 5 |
| S10 | Game-state simulator panel | 1 (basic), 2 |
| S11 | Mixer (volume, pan, mute, solo), limiter, LUFS normalization | 3 |
| S12 | Autosave, crash recovery, versioned project format | 2 |
| S13 | Batch export | 5 |
| S14 | Templates (boss fight, town, menu) | 6 |
| S15 | Keyboard navigation and scalable UI | 6 |
| S16 | Runtime works on every MonoGame platform | 6 |
| S17 | License notices for bundled SoundFonts and samples | 3 |

## 2. Core idea: music is data until the last moment

The engine stores music as **notes, sections and layers**, not as audio. Audio is produced only at the end.

```
genre + style + seed + mood
          |
      Composer  ----->  Song (sections, tracks, notes, chords, key, tempo)
                          |                    |
                          |                    +--> MIDI import/export
                          v
   game state --> Adaptive director --> Sequencer --> Instruments --> Stem buses --> Effects --> Master
                                                                                        |
                                                              live playback (MonoGame) or offline render (files)
```

This gives most of the requested features cheaply. Tempo, key and octave change live without time-stretching. Remixes are transforms on the song. Stems and MIDI fall out of the model. Stingers know the current key.

The editor, the exporter and the game runtime all use the same render path, so what you hear in the editor is what ships.

## 3. Solution layout

```
src/
  SHVLCHCK.Soundtrack.Core        Song model, music theory, composer, presets, project format. BCL only.
  SHVLCHCK.Soundtrack.Audio       Sequencer, instruments, buses, effects, offline render. Written in this repository: MIDI files, filters, effects and the SoundFont player (see `docs/dev/OWN-CODE-PLAN.md`).
  SHVLCHCK.Soundtrack.Runtime     Adaptive director, states, transitions, stingers, events.
  SHVLCHCK.Soundtrack.MonoGame    Output adapter: own OpenAL stream, DynamicSoundEffectInstance fallback.
  SHVLCHCK.Soundtrack.Export      WAV, OGG, MIDI, stems, batch.
  SHVLCHCK.Soundtrack.Editor      MonoGame DesktopGL application.
tests/
  one test project per library
samples/
  SampleGame                      Smallest game that uses only the runtime.
```

A game references `MonoGame` (which brings in Runtime, Audio and Core). It never references the editor or export code.

**Target frameworks.** The editor targets `net11.0`. The libraries multi-target `net10.0;net11.0`, so games on the current LTS release can use them. .NET 11 is a standard-term release ([support policy coverage](https://www.infoworld.com/article/4191704/end-of-support-looms-for-net-8-and-net-9.html)).

**MonoGame.** Use the latest 3.8.x (NuGet showed 3.8.6.1). It builds and runs on .NET 11.

## 4. Design

### 4.1 Song model (Core)

- Time is in ticks (480 per quarter note). Seconds come from a tempo map.
- `Song` has key, scale, chord progression, tempo, sections and tracks.
- A `Track` has a **role** (drums, bass, harmony, melody, percussion, pad, counter-melody). Roles drive layers and stems.
- A `Section` is intro, loop body (A, B, bridge) or outro, with its own markers and exit points.
- The model is immutable. An edit produces a new version that shares unchanged parts, which makes undo and redo simple and lets the audio thread read a stable snapshot.

### 4.2 Generation, seeds, genre and style

- **Genre** decides what is played: progressions, drum patterns, instrumentation by role, structure, tempo range.
- **Style** decides how it sounds: instruments and default effects.
- Both are data files (JSON), so adding one does not mean adding code. Any genre should work with any style.
- Use our own small random generator (PCG or xoshiro). `System.Random` with a seed is not guaranteed to stay the same across .NET versions.
- Give each section and role its own random stream derived from the seed. Then rerolling the drums does not change the melody (S2).
- The project file stores `generatorVersion` and the generated notes. A newer composer never silently changes an old project.
- The promise is **the same notes** from the same seed and generator version. Bit-identical audio across platforms is not promised.

### 4.3 Audio engine

- Internal format: 32-bit float, stereo, 48 kHz, in blocks of about 512 frames.
- A dedicated render thread mixes, converts to 16-bit PCM and feeds its own OpenAL stream, so a slow game frame does not cause a dropout. It queues 6 blocks, about 64 ms, and on macOS the thread takes the real-time (time-constraint) policy, without which it is woken late when other apps are busy. Measured latency on Windows with 6 blocks queued is about 115 to 165 ms.
- The render path does not allocate or take locks, to avoid garbage collection stutter. Game and UI threads send commands through a queue. Volume and filter changes are smoothed.
- Instruments are `SynthInstrument` (pulse, triangle, saw, noise, ADSR, one filter) and the SoundFont player in `SoundFontSynth`, which reads `.sf2` files with our own reader. Both are written in this repository from the file format specifications.
- One bus per role, each with volume, pan, mute, solo and an effect chain, then a master chain with a limiter. The effects (reverb, echo, chorus, equalizer, low-pass filter) are in `SHVLCHCK.Soundtrack.Audio/Dsp`.

### 4.4 Adaptive director (the priority)

- **Vertical:** each layer has an intensity threshold, with hysteresis so it does not flicker on and off.
- **Horizontal:** sections and whole cues branch, at the next beat, bar or phrase.
- **States:** a named state (exploration, combat, low health) sets layer levels, mood values, filter settings and the target cue.
- **Crossfades:** both cues run at once with equal-power gains, starting on a musical boundary.
- **Stingers:** built from the current key, chord and instruments, quantized to the next beat, with optional ducking of the music.
- **Events:** beat, bar, marker and section events are queued to the game thread and offset by output latency.

Intended game API:

```csharp
var music = new SoundtrackPlayer(project);
music.Play("overworld");
music.SetState("combat", Quantize.Bar);
music.Set("intensity", 0.7f);
music.Stinger("victory");
music.Beat += OnBeat;
music.Update(gameTime);
```

### 4.5 Looping (R11)

- Live: our own section sequencer jumps from loop end to loop start on the exact sample. Sounding notes and reverb tails continue across the jump, so there is nothing to click.
- Intro plays once and hands off to the loop. An outro is entered from a marked exit point.
- Export: render the loop twice and keep the second pass, so the tail of the end is already mixed into the start. Intro, loop and outro are separate files or one file with loop points (WAV `smpl` chunk, OGG `LOOPSTART`/`LOOPLENGTH` comments).
- Test: compare samples across the seam and fail on a discontinuity.

### 4.6 Mood, intensity and remixes

- Sliders: energy, tension, brightness. One documented table maps them to tempo, note density, mode, register, filter cutoff and active layers.
- A remix is a named set of transforms on a song (simplify, add complexity, change mode, half time, re-instrument). It produces a new variant and leaves the original alone. "Sadder" is a darker mode, slower tempo, lower register and softer timbre.

### 4.7 Project file and undo

- Plain, indented JSON (`.SHVLCHCK_SNDTRK_project`), so a project can be read and edited by hand. It holds `schemaVersion` and the whole project, with the song's notes stored. Zipped `.shvlproj` files from earlier versions still open. The project also stores its name, description, author, version, website, notes and notices. It holds no samples; a SoundFont is kept as a path.
- `schemaVersion` with a migration step per version.
- Autosave to a side file, with recovery on next start.
- Undo and redo are a stack of model versions with labels.

### 4.8 Editor UI

MonoGame has no editor widgets. The editor draws its own interface with our own code in `src/SHVLCHCK.Soundtrack.Editor/Ui/`: a TrueType reader and glyph atlas for the embedded Roboto fonts, a draw list that turns shapes and text into triangles, an immediate-mode layer (windows, tables, tabs, popups, text boxes, keyboard navigation) and a MonoGame renderer. Keep all editor logic in view models outside the UI calls.

### 4.9 Export

| Format | How | Note |
|--------|-----|------|
| WAV | `WavFile` and `WavExporter` (our own writer) | Phase 1 |
| OGG | `OggVorbisEncoder` (managed) to write, our own `OggVorbisDecoder` to read game packs | Encoder license checked; it stays the one outside library for this |
| FLAC, MP3, Opus | Not planned | Would need a native library such as libsndfile shipped alongside |
| MIDI | `MidiFile` (our own reader and writer) | Import needs a screen to assign roles to tracks |
| Stems | one offline render per role bus | Stems include bus effects but not the master limiter, so their sum only approximates the full mix |

### 4.10 Licensing (R17)

Text for the app, the README and export metadata:

> Music you create with SHVLCHCK Soundtrack Editor is yours. Its authors claim no rights to it and ask for no royalties or credit. Samples, SoundFonts and MIDI files that you import keep their own licenses.

Notes:

- Whether machine-generated music can be copyrighted at all varies by country. The notice says we claim nothing. It cannot promise legal protection.
- Phase 1 ships only synthesized sounds, so there is no third-party audio to license.
- Before bundling a SoundFont, check its license file. [GeneralUser GS](https://scancode-licensedb.aboutcode.org/generaluser-gs-2.0.html) allows commercial music, but its author cannot confirm where every sample came from. FluidR3 is reported as MIT, which has not been checked against its distribution.
- The engine repository has no license yet. That is the owner's choice.

## 5. What to take from the reference repositories

All three are MIT licensed, so code may be copied or depended on if the copyright and license notice travels with it. Keep a `THIRD-PARTY-NOTICES.md`. None of them were modified.

### NAudio (Mark Heath): was to be a NuGet dependency

> **Superseded in 0.9.2.0.** The engine no longer depends on NAudio. Its MIDI files, filters, effects and SoundFont player are written in this repository, from the file format specifications. This section records the original choice. The plan is in `docs/dev/OWN-CODE-PLAN.md`.

The local clone was the 3.4.0 development line. NuGet showed 3.3.0.

| Need | What NAudio had |
|------|-------------------|
| Tempo | `LiveTempoMap` (tempo changes while playing) |
| Scheduling | `EventTimeline<T>`, `SwingTransform` |
| Instruments | `IMidiInstrument`, `SoundFontSampler`, `SfzSampler`, envelopes, filters, LFO |
| Effects | `EffectChain`, `ReverbEffect`, `FdnReverbEffect`, delay, chorus, EQ, compressor, limiter |
| Offline render | `OfflineMidiRenderer` as the pattern |
| MIDI and WAV files | `MidiFile`, `WaveFileWriter` |

The plan was to use `NAudio.Core`, `NAudio.Midi` and `NAudio.Sampler`, which are cross-platform, and not the Windows-only output packages, since MonoGame does the output. `NAudio.Sampler` references `NAudio.SoundFile`, so check in phase 3 whether playing an `.sf2` file needs the native libsndfile.

That would have removed a large part of the work. NAudio knows nothing about sections, layers or game state, and that part is ours. Phase 0 showed that its loop handling can leave a note hanging and cannot exit into an outro, so the section sequencer was always going to be our own.

### Duack (Danilo Saiu): borrow patterns and small pieces, no dependency

A young preview library (0.1.0-preview.7) that plays finished audio clips with crossfades and ducking. It has no sample-accurate or beat-aligned scheduling, so it cannot be our playback core.

- `CrossfadeMath`: equal-power fade, including the clamp that avoids tiny negative gains.
- `DuckMixer`: attack, hold, release ducking.
- `MixStateManager`: named states that layer over user volumes without overwriting them. A good model for our game states.
- `VoiceLimiter`: caps and voice stealing.
- `IMusicBackend`: a core with no engine reference and thin adapters. We use the same split.
- Its `SFX/` and `Tracks/` layout: our exports could follow it, so Duack users can drop them in.

### MonoGame.Extended: optional, editor only

It has no audio code. `Tweening` can animate the UI, `Input.InputListeners` can handle shortcuts, and `Screens` can handle editor screens. Add it only when one of these is wanted. The runtime does not depend on it.

### Fonts

The local Google Fonts copy has families under the OFL, which allows bundling a UI font with its license file.

## 6. Phased plan

Each phase ends with something you can run and hear.

### Phase 0: spikes

- Solution skeleton, central package versions, tests, CI.
- MonoGame on .NET 11.
- Stream a tone through `DynamicSoundEffectInstance`. Measure latency and listen for dropouts under load.
- Loop a phrase with NAudio's `Transport` and change tempo while playing.
- UI library spike: docking and a scrolling note grid.

**Done when:** each risk above has a yes, or a chosen replacement.

### Phase 1: vertical slice

One genre (suggestion: a 4/4 adventure theme), one style (chiptune), our synth.

- Seeded generation with key and chords: drums, bass, harmony, melody.
- Intro plus seamless loop.
- Three states (exploration, combat, low health) through layer fades and a filter, quantized to the bar.
- Live tempo and octave.
- Minimal editor: seed, generate, play, state buttons, intensity slider.
- WAV export.
- `SampleGame` using only the runtime.
- Ownership notice.

**Done when:** a seed reproduces the same notes in a test, the seam test passes, states change on the bar in `SampleGame` without clicks, and the exported loop plays cleanly on repeat.

### Phase 2: adaptive runtime complete

Sections and branching, cue crossfades, stingers, ducking, beat and bar events, project file, undo and redo, autosave.

### Phase 3: sound and variety

Effect chains and mixer, limiter, electronic and realistic styles, SoundFont and sample import, more genres (classical, rock, pop), presets.

### Phase 4: shaping the music

Mood sliders, remixes, lock and regenerate, piano roll and waveform editing.

### Phase 5: getting music out and in

OGG and other formats, stems, batch export, MIDI import and export, pre-rendered stem playback for low CPU budgets.

### Phase 6: finish

UI polish, accessibility, templates, platform testing, runtime NuGet package.

## 7. Risks

| Risk | Response |
|------|----------|
| Generated music sounds mechanical | Hand-authored patterns and progressions with random variation, not notes chosen freely. Judge by ear at the end of phase 1. |
| "Realistic" styles sound weak | Depends on SoundFont quality and licensing. Set expectations: sampled, not orchestral-library quality. |
| Stutter from garbage collection or CPU load | Allocation-free render path, voice limits, pre-rendered fallback. |
| About 100 ms of audio latency delays state changes and beat events | State changes are quantized to the beat or bar, and events are offset by the latency. |
| The OpenAL extension is missing on some platforms | Fall back to `DynamicSoundEffectInstance`. Check iOS in phase 6. |
| Editor UI takes over the schedule | Keep it minimal until phase 4. |

## 8. Open choices

1. **First genre and style:** adventure theme in chiptune (recommended), because synthesis needs no third-party samples.
2. **License for the engine itself:** not needed until the repository or package is shared.
