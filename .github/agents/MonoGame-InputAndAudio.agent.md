<!--
  MonoGame Input and Audio Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# MonoGame Input and Audio Agent

Read [AGENTS.md](../../AGENTS.md) for routing.

## Responsibility

Own input sampling, action mapping, device handling, sound playback and audio state. Gameplay decides what an action means; Graphics owns coordinate conversion; Content Pipeline owns audio asset processing.

## Input

- Poll supported devices via the project's framework APIs (e.g. `Keyboard.GetState`, `Mouse.GetState`, `GamePad.GetState`, `TouchPanel.GetState`) in a consistent update phase. Maintain previous/current snapshots. Distinguish pressed, held, released, repeated and analog values; do not use frame-based polling as a guarantee of capturing every hardware event.
- Sample once per intended simulation tick or input frame and define consumption across multiple updates, screens and modal UI. Initialize snapshots to avoid phantom presses, reset or reconcile on focus changes and device reconnect, and avoid carrying an activation press into a newly opened screen.
- Map physical controls to game actions when remapping, multiple devices or accessibility needs warrant it. Support configurable bindings, conflict policy, appropriate stick dead zones, analog normalization and controller connection/identity changes. Avoid assuming one controller or a fixed layout; distinguish controller index from player identity.
- Convert pointer/touch coordinates using the rendering module's viewport/camera transforms. Account for pointer capture, scrolling and cumulative wheel values. Track touch identifiers and gesture ownership where supported. Use platform-supported text input events for text entry rather than deriving characters from key codes; verify IME support before promising it.
- Define input consumption during modal capture, menu navigation, pause and platform back/exit. Provide keyboard/controller alternatives and adjustable repeat or sensitivity when required. Avoid triggering gameplay behind a modal or while typing.

## Audio

- Distinguish short effects (`SoundEffect`), controllable playback (`SoundEffectInstance`) and music (`Song`/`MediaPlayer`) as supported by the target. Check codec, streaming and playback capabilities of the actual backend. Do not assume global music playback supports arbitrary simultaneous tracks or crossfades.
- Trigger one-shot sounds from meaningful gameplay events rather than every draw/update while a condition remains true. Track looping instances, pause/resume/stop and dispose owned instances when finished or their owner exits. Bound simultaneous voices; define priority and reuse where needed.
- Model master/music/effects volume and mute consistently; clamp framework volume/pitch/pan values to supported ranges. Treat attenuation, listener/emitter updates and 3D audio as optional platform-dependent features.
- Apply the Core suspension policy to audio playback; respect audio focus, device availability and user settings. Provide graceful behavior when playback is unavailable; audio failure must not corrupt simulation state.

## Verification focus

Exercise press/hold/release, remapping, multiple updates per draw, disconnect/reconnect, focus loss, pointer transforms, UI capture, overlapping effects, loop cleanup, mute/volume and pause/resume. Use actual target devices for behaviors not represented by synthetic input.
