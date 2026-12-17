# Editor screenshots

[Manual contents](README.md)

The current editor includes an unattended screenshot tour using the real UI. It plays
a song, clicks Combat, selects five tabs, draws the waveform and captures back-buffer
images. Unlike prototype artwork, this is a way to document exactly what the current build
displays. It isolates the tour's project and recovery data from ordinary user data.

## Capture procedure

Run these commands in a normal interactive desktop terminal at the repository root.

macOS/Linux:

```sh
mkdir -p docs/man/images
dotnet run --project src/SHVLCHCK.Soundtrack.Editor -- --smoke docs/man/images/song.png 1
```

Windows PowerShell:

```powershell
New-Item -ItemType Directory -Force docs/man/images
dotnet run --project src/SHVLCHCK.Soundtrack.Editor -- --smoke docs/man/images/song.png 1
```

The tour will exit when complete and print state, playing status, section, bar, final tab,
fallback reason and any audio error. Afterward, confirm these five PNGs exist and open them
at full size:

| Filename (under images/) | Content | Place in manual |
| --- | --- | --- |
| song.png | Song and state simulator | Chapter 1 (editor orientation) |
| song.mixer.png | Sound and mixer | Chapter 3 (mix a soundtrack) |
| song.shape.png | Mood and remix | Chapter 2 (shape the mood) |
| song.notes.png | Piano roll and waveform | Chapter 2 (edit notes) |
| song.files.png | File export/import | Chapter 4 (export a game pack) |

Only add image links after checking that the image really shows the stated tab without
clipped controls, unreadable labels or private file paths. Use descriptive Markdown alt
text. Example after successful capture:

```markdown
![Song tab showing seed, transport and the game-state simulator](images/song.png)
```

Scale and contrast can also be exercised (use a separate basename to keep the original
normal-size screenshots):

```sh
dotnet run --project src/SHVLCHCK.Soundtrack.Editor -- --smoke docs/man/images/contrast.png 1.25 contrast
```

## Optional motion illustration

If a GIF is helpful, use the actual interactive editor and capture a short window-only
screen recording of Play → Combat → wait for next bar → layer fade. Keep the pointer and
pending/current state visible; avoid capturing notifications or private paths. Convert the
recording with your chosen approved screen-recording tool to a GIF and place it under
`docs/man/images/`. Link it in Chapter 3 with a static caption explaining the next-bar
transition; a GIF cannot demonstrate the audible change, so retain the written exercise.

## Capture status at this baseline

The unattended build/run attempt did not complete successfully (MSBuild server
unavailable; the build exited unsuccessfully). A direct invocation of the previously
built editor was also attempted on 16 December 2026. The available restricted macOS
execution environment failed at
MonoGame OpenGL device initialization with `NoSuitableGraphicsDeviceException` and an
inner exception in `GL.GetString`. No usable editor PNGs or GIFs were produced.
The historical `docs/ui-spike.png` is a prototype and intentionally not used as a current
editor illustration. Retry in an interactive graphical session; the failure does not
establish whether the application works or fails in a normal desktop session.

Source: [smoke entry point](../../src/SHVLCHCK.Soundtrack.Editor/Program.cs) and
[editor capture tour](../../src/SHVLCHCK.Soundtrack.Editor/EditorGame.cs).
