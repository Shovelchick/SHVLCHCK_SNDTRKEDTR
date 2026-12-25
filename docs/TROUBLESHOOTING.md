❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/RepositoryTemplate-336x220.png" alt="Repository Template">

  <h1>Troubleshooting</h1>

</div>

Quick fixes for common problems. The [manual's troubleshooting table](man/06-reference.md#troubleshooting) covers more, and [Known issues](KNOWN-ISSUES.md) lists what is not fixed yet.

| Problem | What to try |
| --- | --- |
| The editor will not start | Run it in a normal graphical session with a supported GPU and driver. A headless or remote session may fail before the window opens. Report the exception shown. |
| The editor says the folder beside the program cannot be written to | Move the program to a folder you can write to. `config`, `Project`, `autosave` and the other folders are created beside it. |
| No sound | Press Play (F5). Check the system audio output, mute and solo on MIXER, the game state and the intensity. Read the bottom strip for audio errors. |
| Sound stops after unplugging or changing the audio device | The output tries to recover. If it does not, please report it with the device type, since this has not been tried with a real device. |
| Audio gaps or clicks | Close other heavy programs and check the bottom strip for underruns. In a game, call `Update` every frame. |
| A game state or section does not change at once | A change takes hold on the next bar or four-bar phrase. At 60 BPM a phrase is 16 seconds. |
| A part is silent | Check mute and solo, the intensity threshold, the game state and the remix. |
| Realistic sounds like a synthesiser | Load a readable `.sf2` file on FILES and choose Realistic. Without one the plain fallback plays. |
| A SoundFont sounds plain | The player does not support the modulation envelope, filter changes by envelope or LFO, pitch bend or the sustain pedal. See [Known issues](KNOWN-ISSUES.md). |
| An export seems stuck | A game pack is large (hundreds of MB in WAV) and takes a while. Watch the progress bar, which shows on every tab. Closing the editor waits up to a minute for it to finish. |
| An exported file is missing | Exports go to their own folders (`soundtracks`, `sndtrk`, `midi`), not the last Save folder. Check the folders in Options. WAV and OGG files get their final name only when complete. |
| The recovery prompt keeps coming back | Choose Recover and save under a new name, or Discard if you do not need it. Check `config` and `autosave` are writable. |
| A project will not open | Read the field the message names. Schema 5 rejects unknown fields. Keep the original file. |
| NEW asks to save | You have unsaved work. Choose "Save and start new", "Start new" or "Keep working". |
| The game cannot load a pack | Check `manifest.json` and the files beside it. Stems must be 48 kHz stereo, WAV 16-bit or Ogg Vorbis. A pack with no stems cannot be loaded by the stem player. |
| A game build cannot find the libraries | They are not in the pack. Reference `src/SHVLCHCK.Soundtrack.MonoGame` or the built DLLs, and keep your own MonoGame package. |
| Loading an OGG pack is slow | OGG is decoded when the pack loads. Load it behind a loading screen, or use WAV. |
| Native Save or Load dialog does not open | Use the typed paths. macOS uses osascript, Windows PowerShell, and Linux zenity or kdialog. |

If it is still not fixed, open an issue (see [Support](SUPPORT.md)) with the version, your system and what you did.

***

❰ [Back to repository main page](../README.md)
