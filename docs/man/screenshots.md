# Editor screenshots

[Manual contents](README.md)

The pictures in this manual are real captures of the running editor, version 0.9.12.0, made on
Windows 11. Nothing is drawn by hand or taken from the old prototype.

## How these were made

- The editor ran at its default window size (1102 by 852 pixels) with the default black and white scheme.
- Each picture is the editor window alone, captured at full pixel size.
- A sample project, "Overworld demo" (the Overworld template, Adventure, Chiptune, seed 1), was used for all of them, with a made-up author and
  website. No personal project or private path appears.
- The editor was run from a folder made only for the captures, so the folder names in the pictures of the
  FILES tab and the prompts belong to that folder, not to yours.
- Some pictures show a song that was playing, so the beat lights and the section shown in the bottom strip
  differ from picture to picture.

## The pictures

| File (in `images/`) | Shows | Used in |
| --- | --- | --- |
| `project-tab.png` | PROJECT tab with the details filled in | [Chapter 1](01-getting-started.md#editor-orientation) |
| `recovery-prompt.png` | Unsaved work found at start | [Chapter 4](04-projects-and-exports.md#recover-unsaved-work) |
| `song-tab.png` | SONG tab while playing | [Chapter 1](01-getting-started.md#editor-orientation), [chapter 2](02-composing.md#generate-and-audition-a-seed) |
| `song-template-list.png` | The Template list | [Chapter 2](02-composing.md#select-a-template) |
| `mixer-tab.png` | MIXER tab | [Chapter 3](03-sound-and-adaptation.md#mix-a-soundtrack) |
| `equalizer-tab.png` | EQUALIZER tab with the Master curve changed | [Chapter 3](03-sound-and-adaptation.md#shape-the-sound-with-the-equalizer) |
| `mood-tab.png` | MOOD tab with Swing and Keep Melody ticked | [Chapter 2](02-composing.md#shape-the-mood) |
| `edit-tab.png` | EDIT tab: three parts shown, two bars locked | [Chapter 2](02-composing.md#edit-the-notes) |
| `edit-remix-version.png` | EDIT tab showing the remix version, with **Keep it and edit** | [Chapter 2](02-composing.md#edit-the-notes) |
| `states-tab.png` | STATES tab with Combat chosen | [Chapter 3](03-sound-and-adaptation.md#change-states-in-the-editor) |
| `states-simulator-boss.png` | The simulator choosing Boss | [Chapter 3](03-sound-and-adaptation.md#game-simulator-exercise) |
| `states-scrolled-layers.png` | STATES tab scrolled to show all seven layer meters | [Chapter 3](03-sound-and-adaptation.md#change-states-in-the-editor) |
| `files-tab.png` | FILES tab | [Chapter 4](04-projects-and-exports.md#export-a-wav-or-ogg-mix) |
| `game-pack-panel.png` | Export game pack panel, everything ticked | [Chapter 4](04-projects-and-exports.md#choose-what-goes-in-the-pack) |
| `game-pack-panel-partial.png` | The panel with a smaller choice | [Chapter 4](04-projects-and-exports.md#choose-what-goes-in-the-pack) |
| `export-progress.png` | A game pack exporting, with the progress bar | [Chapter 4](04-projects-and-exports.md#choose-what-goes-in-the-pack) |
| `new-project-prompt.png` | The NEW prompt | [Chapter 4](04-projects-and-exports.md#create-save-and-reopen) |
| `create-project-folder-prompt.png` | Offer to make the project's folder | [Chapter 4](04-projects-and-exports.md#folders-and-data) |
| `options-panel.png` | Options with the folder settings | [Chapter 4](04-projects-and-exports.md#folders-and-data) |
| `help-panel.png` | Help for the current tab | [Chapter 6](06-reference.md#keyboard-controls-and-settings) |

## Taking them again

When the look of the editor changes, retake the pictures that changed. Run the editor from a folder that holds
nothing of yours (a copy of the build output is enough), choose the Overworld template, and capture the window
alone, so that no other window, notification or personal path is in the picture. Check each picture at full
size for clipped controls and unreadable text before adding it.

The editor also has an unattended tour that draws its tabs into image files, which is useful for a quick check of
the look at different text scales. It needs a desktop with a working graphics device:

```powershell
dotnet run --project src/SHVLCHCK.Soundtrack.Editor -- --smoke docs/man/images/tour.png 1
dotnet run --project src/SHVLCHCK.Soundtrack.Editor -- --smoke docs/man/images/contrast.png 1.25 contrast
```

It plays a song, clicks Combat, selects five tabs, draws the waveform and writes one image for each. Use a
different base name from the pictures above, so that they are not replaced.

Source: [smoke entry point](../../src/SHVLCHCK.Soundtrack.Editor/Program.cs) and
[editor capture tour](../../src/SHVLCHCK.Soundtrack.Editor/EditorGame.cs).
