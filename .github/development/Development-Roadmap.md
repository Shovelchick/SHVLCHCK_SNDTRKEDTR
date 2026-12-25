# SHVLCHCK_SNDTRK: Development roadmap

## Table of Contents

- [Modifications](#modifications)
  - [General](#general)
  - [PROJECT tab](#project-tab)
  - [SOUND tab](#sound-tab)
  - [MIXER tab](#mixer-tab)
  - [EQ](#eq)
  - [Mood tab](#mood-tab)
  - [STATES tab](#states-tab)
  - [EDIT tab](#edit-tab)
  - [FILES tab](#files-tab)
  - [NOTIFICATIONS button](#notifications-button)
  - [OPTIONS button](#options-button)
  - [HELP button](#help-button)
- [Questions](#questions)

## Modifications

### General

- The manifest file has "\u" characters. Check other files, and for other characters
- Export as other formats?
- Add section to README and manual about projects that were referenced
- Add some space below the play buttons for the above text
- put what belongs in config files
- autosave when changes are made
- Warning if something isn't saved before exit/new
- Update README in .sndtrk
- Can choose if .sndtrk has wav/ogg
- Allow user to choose Hz
- Allow the user to choose what is exported into pack (some games may not need stingers, etc.)

Choosing a template clears NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES and NOTICES (UsePreset in EditorModel.cs).

Export all saved projects only looks at the top of the projects folder. SAVE offers to put each project in its own folder, so those projects are skipped.

On STATES at the default window height, the Pad and Counter-melody meters sit under the bottom strip until you scroll.



### PROJECT tab

- Add a "New" button
- Unless the "New" button is clicked, keep the information in the boxes.

- Change the text on the "Create project folder" to the following, and make the popup wide enough to display on a single line (reduce the font size if necessary)

```
Create <foldername>?
```

- Make the text at the bottom that says (for example) "Saved adventure-1-chiptune.wav in..." the same size as the "OWNERSHIP" text

### SOUND tab

Modify the SOUND tab:

- Template should be renamed "Preset"
- Both waveforms should show colors
- Location square in the "whole song" should be bright something

### MIXER tab

- more space between "Part" heading and parts

### EQ

- Lines still aren't flat
- Should they start/end that way?
- tracking line thinner

### Mood tab

### STATES tab

- Overlap

### EDIT tab

- Allow multiple

### FILES tab

- Freezes when wav/ogg are saved
- Show progress when saving
- Remove draw
- Export as ogg
- Save soundtracks as ogg, and effects as wav

### NOTIFICATIONS button

### OPTIONS button

### HELP button

## Questions

- Why is `adventure-1-chiptune-exploration-loop.wav` smaller than `adventure-1-chiptune-exploration.wav
- Why are seeds named "Seed 21: C# Mixolydian", etc.?
