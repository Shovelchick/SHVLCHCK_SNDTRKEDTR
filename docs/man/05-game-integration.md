# 5. Game integration

[Manual contents](README.md) · [Key ideas](concepts.md) · [Previous](04-projects-and-exports.md) · [Next: Reference](06-reference.md)

## Choose a playback strategy

| Strategy | Advantages | Trade-offs |
| --- | --- | --- |
| Live synthesis: `SoundtrackPlayer` | Gameplay-driven state, section, tempo, octave, mood revisions, key-aware cues and events | Needs synthesis CPU and suitable audio output |
| Pre-rendered stems: `StemPlayer` | Synchronized adaptive layers with lower synthesis cost | Loads WAV or OGG stems into RAM (OGG is decoded at load); fixed tempo/key/notes; fewer runtime controls |
| Ordinary audio playback | Use existing audio system with state mixes or loop-only files | Game must implement transitions, cue mixing and loop handling |

Only the live runtime can generate new arrangements and stingers as it plays. Exporting a
project to audio is not required to use the live player.

## Reference packages

The engine's libraries target `net10.0;net11.0`. Add the correct MonoGame package for
your target platform alongside the adapter. The editor is not required by a game.
The current repository packages are version 0.9.12 (check `Directory.Build.props`) and are not published according to
the project README.

Build the packages from the engine repository root:

```sh
dotnet pack SHVLCHCK.Soundtrack.slnx -c Release -o artifacts
```

Configure the resulting `artifacts` directory as a local NuGet source in your game
development environment. Keep your ordinary sources for dependency restoration.
For a separate non-centrally-managed game project, add a reference such as:

```xml
<ItemGroup>
  <PackageReference Include="SHVLCHCK.Soundtrack.MonoGame" Version="0.9.12" />
</ItemGroup>
```

If the game manages packages centrally, add its version to the central package file
instead. Do not add conflicting MonoGame platform backends. A desktop GL game can use
MonoGame.Framework.DesktopGL 3.8.6.1, the engine repository's version. In a game within
the same checkout, a project reference to
`src/SHVLCHCK.Soundtrack.MonoGame/SHVLCHCK.Soundtrack.MonoGame.csproj` is another option
(use a relative path appropriate for your game project).

## Run the supplied sample

From the repository root:

```sh
dotnet run --project samples/SampleGame
```

The sample starts a theme immediately, shows five columns for layer levels, changes
background color for each game state and flashes a strip on the beat. The window title
shows the current state, bar and beat, genre and style.

| Key | Action |
| --- | --- |
| 1 / 2 / 3 | Exploration / Combat / Low health |
| Up / Down | Increase / decrease intensity by 0.1 |
| B | Switch between A and B |
| V / L / G | Victory / Level up / Game over |
| D | Duck music |
| E | End with outro |
| N | Next seed/theme |
| T | Cycle genre |
| S | Cycle Chiptune and Electronic (sample has no SoundFont) |

Experiment with the transitions and compare them with the editor.

## Integrate live synthesis in a MonoGame game

The following members belong inside your existing `Game` subclass. Merge lifecycle
methods with those your game already implements rather than adding duplicate overrides.
Call commands from gameplay code only when the state/event changes.

```csharp
using Microsoft.Xna.Framework;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.MonoGame;
using SHVLCHCK.Soundtrack.Runtime;
```

```csharp
private readonly SoundtrackPlayer _music = new();
private SoundtrackOutput? _musicOutput;

protected override void LoadContent()
{
    base.LoadContent();
    _musicOutput = new SoundtrackOutput(_music.Render);
    _music.Event += OnMusicEvent;

    var song = Composer.Compose(seed: 42, genre: "Adventure");
    _music.Play(song, sound: Sound.Of("Electronic"));
}

protected override void Update(GameTime gameTime)
{
    // Update other game systems and send music commands as needed.
    _musicOutput?.Update();
    _music.Update();
    base.Update(gameTime);
}

private void OnMusicEvent(MusicEvent e)
{
    if (e.Kind == MusicEventKind.Beat && e.Beat == 1)
    {
        // Synchronize a non-audio visual effect to the downbeat.
    }
}

protected override void UnloadContent()
{
    _music.Event -= OnMusicEvent;
    _musicOutput?.Dispose();
    _musicOutput = null;
    base.UnloadContent();
}
```

The output starts its audio stream during construction; Play starts the theme through
the render path. The runtime and output must both be serviced once per game update
(`SoundtrackPlayer.Update` delivers events; `SoundtrackOutput.Update` feeds the fallback
when needed). Dispose output on shutdown before releasing anything its render callback
needs. Preserve your existing game's content ownership.

### React to game state

For example, your encounter system can choose a desired state only when the health or
enemy status changes. Store the previous **requested** value to avoid sending the same
command repeatedly while the change is pending.

```csharp
// GameState also has Safe, Stealth, Chase, Boss and Paused. The editor's simulator picks between all eight
// in this order, first match wins: Paused, Low health, Boss, Chase, Combat, Stealth, Safe, Exploration.
private GameState _requestedState = GameState.Exploration;

private void UpdateMusicState(float healthFraction, bool enemiesNearby)
{
    var wanted = healthFraction < 0.3f
        ? GameState.LowHealth
        : enemiesNearby ? GameState.Combat : GameState.Exploration;

    if (wanted != _requestedState)
    {
        _requestedState = wanted;
        _music.SetState(wanted);
    }
}

private void OnEncounterWon() => _music.Stinger(StingerKind.Victory);
private void OnDialogueStarted() => _music.Duck(level: 0.3f, seconds: 3);
```

### Load an edited project at runtime

Ship your own saved project file and any required licensed SoundFont. Resolve the path
relative to your game's asset/storage policy; do not rely on the editor machine's
absolute path. The following code uses the exact data saved by the editor, including
mood and remix transformations. Run on the game/control thread, not the audio callback.

```csharp
var project = ProjectFile.Load(projectPath);
var arrangement = project.Arrange();

// Resolve the SoundFont from a deployed path if this project requires one.
SoundBank? bank = project.SoundFont is { } path
    ? SoundBank.Load(path)  // replace path with the resolved deployed path
    : null;

var sound = Sound.From(project, bank, arrangement.Cutoff);

_music.SetState(GameState.FromProject(project, "exploration"), Quantize.Immediate);

_music.SetOctave(project.Octave);
_music.Play(
    arrangement.Song,
    bpm: project.Tempo * arrangement.TempoScale,
    sound: sound);
```

Here `projectPath` is an existing `.SHVLCHCK_SNDTRK_project` file path (or an older `.shvlproj`) provided by your game.
Handle missing/corrupt files and bank loading errors, and choose an appropriate fallback
theme if needed. For a shipped Chiptune or Electronic project, no bank is needed.
For states, call `GameState.FromProject(project, name)` instead of the static presets.
The saved stinger definitions follow the live theme through `Sound.From`. When exporting a project's
pack directly, supply `project.EffectiveStates.Select(s => GameState.FromProject(project, s.Name)).ToArray()`
as the `states` argument to `GamePack.ExportArchive`.

### Revise a playing theme or crossfade

These examples assume `song` is the original stored song for the currently playing
theme:

```csharp
var arrangement = Arranger.Arrange(song, new Mood(Tension: 0.8f));
_music.Revise(arrangement.Song, cutoff: arrangement.Cutoff);
_music.SetTempo(song.Bpm * arrangement.TempoScale);

_music.GoTo(SectionKind.B);  // next four-bar phrase
_music.GoTo(SectionKind.Break);  // four quiet bars, then back to A
_music.Play(Composer.Compose(73, "Rock"),
    fadeSeconds: 2, sound: Sound.Of("Electronic")); // different cue
```

Use Revise for a compatible song structure and keep the same playback place; call Play
for a new theme or new instrumentation. The example sets tempo separately; the tempo
command is not quantized with the note revision.

## Runtime API reference

Methods are commands processed by the render path. Default boundaries apply while a song
is playing; idle commands may be applied earlier. `Quantize` supports Immediate, Beat,
Bar and Phrase (four bars).

| Member of SoundtrackPlayer | Default / effect |
| --- | --- |
| Constructor(initialState?) | Starts with Exploration if no state supplied |
| Play(song, when, fadeSeconds, bpm, sound) | Bar, 2 s fade, song tempo, default Chiptune sound |
| Revise(song, when, cutoff) | Bar; compatible notes/cutoff, retaining position |
| SetState(state, when) | Bar; sets intensity, muted roles and cutoff |
| SetIntensity(value) | Clamp 0–1, until next state change |
| SetTempo(bpm) | Clamp 40–240 BPM |
| SetOctave(octaves) | Clamp -2 to +2 |
| SetMix(mix) | Change active mix; another Play brings its own sound |
| GoTo(section, when) | Phrase; request section |
| Stinger(kind, when, version) | Beat; key-aware cue + underlying duck. Without a version, one of three is chosen that is not the one played last |
| Duck(level, seconds) | 0.3 gain for 2 seconds |
| End(when) | Bar; outro then stop |
| Stop() | Immediate command, subject to already-buffered audio |
| Status | Snapshot of state, pending state/section, Playing, Section, Bar, Beat, Position, Intensity, LayerGains |
| Event | Beat, Section, State, Stinger, Ended |
| OutputLatency | Estimated event delivery compensation, default 100 ms |
| Update() | Deliver due events on game thread |
| Render(Span<float>) | Fill 48 kHz interleaved stereo buffer; audio thread only |

Music events include a kind, name (where relevant), one-based bar and beat. Set
`OutputLatency` based on measured audible latency if beat-synchronized visuals matter.
The editor uses estimates of 140 ms for the dedicated stream and 200 ms for fallback.
It is not a hard real-time guarantee.

### Custom game states

You can define your own state with a display name, intensity, low-pass cutoff in Hz
and explicitly excluded roles:

```csharp
var stealth = new GameState(
    "stealth", 0.25f, 2400f, new[] { Role.Drums, Role.Percussion });
_music.SetState(stealth);
```

The editor and the pack panel offer the eight built-in states (plus any extra states saved in the project's
JSON). A state of your own that is not in the project is supplied by your game. The export API accepts custom
states for state-mix rendering through its optional `states` argument.

## Play pre-rendered stems

Export a game pack first, in WAV or OGG. Pass the `.sndtrk` file to `StemPlayer.Load`, or an unpacked
pack folder (the directory containing `manifest.json`), not the manifest file itself.

```csharp
private StemPlayer? _stems;
private SoundtrackOutput? _stemOutput;

// In LoadContent (or when replacing a soundtrack):
_stems = StemPlayer.Load("sndtrk/adventure-1-chiptune.sndtrk"); // or a pack folder
_stemOutput = new SoundtrackOutput(_stems.Render);

// When game state changes:
_stems.SetStateByName("combat"); // next bar by default; reads saved pack settings when present

// To play the quiet break, then return to the start of A:
_stems.PlayBreak(); // next bar by default; returns false for a pack without a break

// In Update:
_stemOutput?.Update();

// On shutdown or before replacing:
_stemOutput?.Dispose();
_stemOutput = null;
_stems = null;
```

The field declarations and statements above belong in the corresponding lifecycle
methods; `packFolder` is your deployed folder path. `StemPlayer` reads 48 kHz stereo
stems into memory, either 16-bit WAV or Ogg Vorbis. An OGG pack is much smaller on disk, but its stems are decoded when the pack loads, which takes a moment (do it behind a loading screen), and the decoded music takes the same memory as a WAV pack. It aligns all stems
and loops according to the manifest. State changes fade gains and adjust the filter.
Its public control interface has State, SetState, SetStateByName, HasBreak, PlayBreak and Render; it is not a drop-in
replacement for all live player capabilities. For a different intensity, submit a new
GameState with that intensity. There is no live note/tempo editing, built-in stinger
trigger or beat event API in StemPlayer; play the pack's one-shots separately through
your game's audio system if desired. Choose either live or stem output, unless you
intentionally mix separate streams.

### What a pack carries

Every `.sndtrk` file the editor exports holds, beside the stems and `manifest.json`:

- `README.md`: setup steps for MonoGame, the pack's contents, how to get the runtime libraries, and the loop points for any other engine.
- `SoundtrackSetup.cs`: a class written for that pack. It loads the pack, plays and updates it, changes state with `SetState`, has a method for each state the pack contains (for example `Combat()`), and plays each stinger by name (`PlayStinger("Victory")` plays a different one of its three versions each time, `PlayStinger("Victory", 0)` a particular one). Copy it into your game and change its namespace.

### What a pack leaves out

The editor can export a pack without some of its components (see [Choose what goes in the pack](04-projects-and-exports.md#choose-what-goes-in-the-pack)).
manifest.json still lists every state, part and stinger, with `not-included-in-game-pack` instead of a file name for each one left out; PackManifest.IsIncluded(entry) tests for it.
A game can still ask for anything, and nothing crashes:

| The game asks for | A pack that leaves it out gives |
| --- | --- |
| A state | The state still plays, made from the stems the pack has, because every state's settings stay in the manifest. The mix file of the state is for other engines |
| A part (stem) | That part is silent. A pack with no stems at all cannot be loaded by StemPlayer, which throws InvalidDataException saying so, and has no SoundtrackSetup.cs |
| A stinger | Nothing plays. SoundtrackSetup.HasStinger(name) says whether it is there, and the generated method for it does nothing |
| The break | PlayBreak() returns false and nothing plays. HasBreak says whether it is there |

The runtime libraries are not in the pack. The README says how to get them: build the repository and reference `SHVLCHCK.Soundtrack.MonoGame`, reference the built DLLs, or use NuGet packages if they are published. A pack exported as OGG gets the same files, and the generated `SoundtrackSetup.cs` decodes its stingers with `PackSounds.Load`.

## Audio output and deployment

`SoundtrackOutput` normally uses a dedicated OpenAL thread and queues six 512-frame
blocks (~64 ms at 48 kHz), plus platform/device latency. If the dedicated stream
cannot initialize, it uses MonoGame's DynamicSoundEffectInstance and needs
`Update` every frame. Inspect `FallbackReason`, `Error`, and `Underruns` (dedicated
stream only) for diagnostics. The `Failed` callback is raised on the audio thread;
record errors without blocking it or touching graphics.

Avoid allocating, file loading, game UI calls or heavy computation in a custom audio
source callback. The runtime itself accepts commands from the game thread and renders
on the audio thread. Measure CPU, memory, underruns and event timing on each supported
target; do not assume desktop results also apply to a mobile or console backend.

Source references: [sample](../../samples/SampleGame/Program.cs),
[player](../../src/SHVLCHCK.Soundtrack.Runtime/SoundtrackPlayer.cs),
[stem player](../../src/SHVLCHCK.Soundtrack.Runtime/StemPlayer.cs),
[output adapter](../../src/SHVLCHCK.Soundtrack.MonoGame/SoundtrackOutput.cs),
[sound](../../src/SHVLCHCK.Soundtrack.Audio/Sound.cs), [package notes](../../src/PACKAGE.md).
