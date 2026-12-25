❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.4.0

# SHVLCHCK Soundtrack Editor 0.9.4.0: release notes

## About this release

The editor no longer uses Dear ImGui. Its interface is drawn by code in this repository, written from the TrueType format description and from how an immediate-mode interface works, not from any library's source. MonoGame stays, and OggVorbisEncoder is the only other library still on the list in `docs/dev/OWN-CODE-PLAN.md`.

## Source code

### Added

- `SHVLCHCK.Soundtrack.Editor/Ui/`:
  - `TrueTypeFont`: reads a TrueType file (tables `head`, `hhea`, `hmtx`, `maxp`, `cmap` formats 4 and 12, `loca`, `glyf` with composite glyphs) and fills glyph outlines into anti-aliased coverage bitmaps.
  - `FontAtlas`: packs glyph bitmaps into one texture, with a white square for plain shapes.
  - `TextLayout`: measures and wraps text.
  - `DrawList`: turns rectangles, rounded rectangles, lines, paths, check marks and text into triangles with clip rectangles.
  - `GuiRenderer`: draws the lists with MonoGame (`BasicEffect`, scissor rectangles).
  - `Gui`: the interface layer. IDs and the `##` and `###` label rules, layout (`SameLine`, `Dummy`, cursor), windows with scroll bars, child areas, popups, modals, combos, tooltips, tables, tab bars, buttons, checkboxes, radio buttons, selectables, sliders, progress bars, text boxes (single line, multiline, whole numbers) with selection, undo and redo and clipboard, and keyboard navigation with Tab, arrow keys, Space and Enter.
- Tests (`GuiDrawingTests.cs`, `GuiControlTests.cs`, `GuiHarness.cs`): font reading and drawing, wrapping, the atlas, draw list shapes and clipping, layout, tables, every control, popups, tooltips, tabs, text editing and keyboard navigation, all run without a screen.

### Changed

- The editor calls `Gui` where it called `ImGui`; `EditorGame`, `EditorViews`, `ProgressButtons`, `Theme` and `MacClipboard` were changed to match.
- `MacClipboard` now connects the SDL clipboard to the new text boxes.

### Removed

- `ImGuiRenderer.cs`, the `Hexa.NET.ImGui` package, its row in `THIRD-PARTY-NOTICES.md`, and `cimgui` in the native library list.
- `spikes/UiSpike`.
- The version is 0.9.4.0.

## How it was checked

- The editor was started in its screenshot mode before and after, and the seven tabs and the Help and Options dialogs were compared. Positions match to within a pixel or two. Remaining differences are letter shapes, because the old text was hinted, and a word here and there wrapping differently.
- The tooltip appears after the same wait, and the Combat button press in the screenshot run works.
- 82 new tests pass; all other tests are unchanged.

## Known issues

- Only Windows was run. The macOS parts (Command key as Control, SDL clipboard, Retina scale) are written to match the old behaviour but have not been run on a Mac.
- Text is not hinted, so it is a little softer than before.
- A multiline text box has no scroll bar of its own; it scrolls with the caret.
- Screen readers still cannot see the controls (as before).
- OggVorbisEncoder is still used.

## Manual verification

- Open every tab, move the sliders, type in the seed box and the folder boxes, copy and paste, open the Help, Options and Notifications dialogs, and use Tab and the arrow keys.
- On a Mac, check that text is sharp, Command+C, Command+V and Command+Z work in text boxes, and that the window cannot be made narrower than 1080.
