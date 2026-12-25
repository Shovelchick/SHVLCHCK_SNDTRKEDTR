# Phase 0 results

> Version 0.9.2.0 removed NAudio and with it `spikes/AudioSpike` (which used NAudio's WASAPI loopback capture) and the tests that recorded NAudio's sequencer. The results below stand as measured.

Measured 2026-12-16 on one Windows 11 machine with .NET SDK 11.0.101, MonoGame 3.8.6.1 and NAudio 3.3.0.

| Question | Answer |
|----------|--------|
| Does MonoGame work on .NET 11? | Yes. The solution builds, and a MonoGame DesktopGL window renders. |
| Can we stream generated audio without dropouts? | Yes, with our own OpenAL stream on a dedicated thread. Not with `DynamicSoundEffectInstance` and a short queue. |
| Does NAudio's sequencer loop cleanly and follow live tempo? | Tempo yes. Looping has two gaps, so we write our own sequencer. |
| Does Dear ImGui work for the editor? | Yes, through Hexa.NET.ImGui 2.2.9 (MIT) with a small MonoGame renderer. |

## Audio streaming (`spikes/AudioSpike`)

A 440 Hz tone at 48 kHz, in blocks of 512 frames (10.7 ms), checked by recording the system mix. Each row is one 3 second run per queue depth of 3, 6 and 12 blocks.

| Output | Condition | Gaps at depth 3 / 6 / 12 |
|--------|-----------|--------------------------|
| `DynamicSoundEffectInstance` | idle | 0 / 0 / 0 (one earlier run had 2 tiny gaps at depth 3) |
| `DynamicSoundEffectInstance` | game loop stalls 100 ms each second | 3 / 4 / 0, up to 78 ms long |
| `DynamicSoundEffectInstance` | heavy allocation on another thread | 0 / 0 / 0 |
| Own OpenAL stream | idle, stalls, allocation | 0 in every run |

Latency from submitting a block to hearing it in the system mix:

| Queue depth | Measured |
|-------------|----------|
| 3 | 93 to 128 ms |
| 6 | 116 to 166 ms |
| 12 | 186 to 221 ms |

The figures are noisy and exclude the sound card and speakers. The plan's earlier estimate of 30 to 45 ms was wrong.

**Why MonoGame's class stutters.** In MonoGame 3.8.6, finished buffers are only released when the game loop calls `FrameworkDispatcher.Update`, and the buffer queue has no lock. So audio must be submitted from the game thread, and a slow frame starves it.

**Decision.** The output adapter opens its own OpenAL device and context, bound to the audio thread with `ALC_EXT_thread_local_context`. It uses the OpenAL library MonoGame already ships. MonoGame reserves every source on its own context, so sharing that context does not work. Platforms without the extension (iOS and consoles are unchecked) fall back to `DynamicSoundEffectInstance` with a queue of about 12 blocks.

## Sequencer (`tests/SHVLCHCK.Soundtrack.Audio.Tests`)

The tests record NAudio 3.3.0's behaviour.

Works:

- Intro plays once, then the loop repeats on the exact sample.
- Tempo can change every block with no event skipped or doubled, and the new tempo survives the loop.

Does not work:

- A note-off exactly on the loop end is never sent, so the note hangs.
- Clearing the loop does not continue into the outro, because position is counted without wrapping.

**Decision.** Write a small section sequencer of our own, which handles intro, loop, outro and branches. Keep NAudio's `MidiEvent`, `IMidiInstrument`, tempo map, instruments and effects.

## Editor UI (`spikes/UiSpike`)

![UI spike](ui-spike.png)

Docked panels, a custom theme, the Inter font and a custom-drawn note grid that scrolls sideways all work. The scrolling and screenshot were scripted. Clicking and dragging by hand, keyboard text input and display scaling are not tested yet.

The renderer handles ImGui 1.92's dynamic font textures in about 100 lines.

## Not covered

- CI is written but has not run, because nothing has been pushed.
- Nothing was run on Linux or macOS.
- All audio figures come from one machine.
