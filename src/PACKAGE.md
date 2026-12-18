# SHVLCHCK Soundtrack Editor

Generated, adaptive music for games.

| Package | What it does |
|---|---|
| `SHVLCHCK.Soundtrack.MonoGame` | Plays through a MonoGame game. Add your platform's MonoGame package too. |
| `SHVLCHCK.Soundtrack.Runtime` | Player, game states, transitions, stingers and stem playback. Works without MonoGame. |
| `SHVLCHCK.Soundtrack.Export` | WAV, OGG, MIDI and game pack export. Tools need it; games usually do not. |
| `SHVLCHCK.Soundtrack.Core`, `.Audio` | Composition and synthesis, pulled in by the others. |

```csharp
var player = new SoundtrackPlayer();
var output = new SoundtrackOutput(player.Render);
player.Play(Composer.Compose(seed: 42));
player.SetState(GameState.Combat);

// in Game.Update
output.Update();
player.Update();
```

Music you create with SHVLCHCK Soundtrack Editor is yours. SoundFonts, samples and MIDI files you import keep their own licenses.
