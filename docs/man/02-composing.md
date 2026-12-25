# 2. Composition and editing

[Manual contents](README.md) · [Key ideas](concepts.md) · [Previous](01-getting-started.md) · [Next: Sound and adaptive music](03-sound-and-adaptation.md)

## Music terminology

The same words, with how they fit together, are on the [Key ideas](concepts.md) page.

- **Seed:** a number used by the deterministic composer to choose musical material.
- **Genre:** rules for what is played: rhythms, chord progressions, melodies and tempo.
- **Style:** how the composition sounds: synth instruments or sampled instruments and mixer defaults.
- **Beat and bar:** the timing grid is 4/4, four quarter-note beats per bar.
- **Section:** a named portion of a song. A generated song has Intro (2 bars), A (8), B (8), C (8), Break (4) and Outro (2).
- **Role/layer:** one part of the music (Drums, Bass, Harmony, Melody, Percussion, Pad or Counter-melody).
- **Pad:** long chords held under everything, one chord for each bar or two. It fills out the sound, most of all in Ambient, Horror and Orchestral.
- **Counter-melody:** a second, quieter tune that answers the melody, a third or more below it. It is silent in the Break, and games can fade it in as intensity rises.
- **Stem:** an audio file holding an individual role for separate playback/mixing.
- **BPM:** beats per minute. A bar takes 240 / BPM seconds in 4/4.
- **Key and mode:** tonic (home note) and scale used for pitched parts. The composer supports Major, Minor, Mixolydian and Dorian modes; available modes depend on the genre.
- **Stinger:** a short musical cue over the current theme.

## Select a template

Templates are starting points, not audio recordings. Selecting one replaces the current
composition and its tempo, style, mix, mood, remix and locks, while preserving a loaded
SoundFont path. It also starts a fresh project, so the NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES and
NOTICES on PROJECT are cleared: choose the template first, then fill them in. Save important work first.
Choose a template at the top of the **SONG** tab, in **Starting point**, beside Genre and Style.

![The Template list open on the SONG tab, showing Overworld, Night drive, Boss fight, Town, Menu, Arcade rush, Royal court and Neon dungeon](images/song-template-list.png)

The list scrolls to show all twelve templates.

| Template | Genre | Style | Seed | Extra shaping |
| --- | --- | --- | ---: | --- |
| Overworld | Adventure | Chiptune | 1 | None |
| Night drive | Pop | Electronic | 21 | None |
| Boss fight | Rock | Electronic | 66 | Energy +0.6, Tension +0.8 |
| Town | Adventure | Chiptune | 34 | Energy -0.3, Brightness +0.6 |
| Menu | Pop | Electronic | 12 | Energy -0.6, Tension -0.5, Simple |
| Arcade rush | Rock | Chiptune | 8 | None |
| Royal court | Classical | Chiptune | 5 | None |
| Neon dungeon | Adventure | Electronic | 13 | None |
| Drifting | Ambient | Soft pads | 3 | Energy -0.4 |
| Crypt | Horror | Soft pads | 9 | Tension +0.6 |
| Chrome highway | Synthwave | Retro synth | 27 | None |
| Final battle | Orchestral | Electronic | 40 | Energy +0.5, Tension +0.5 |

## Genre and style

The shipped genres are Adventure (game-like melodic themes), Classical (classical-inspired
patterns), Rock (rhythmic, guitar/band-oriented writing), Pop (repeating popular-music
patterns), Ambient (slow, sparse and drum-light, for exploration and menus), Horror (tense,
minor-key and sparse, for dungeons and stealth), Synthwave (driving bass and arpeggios, for
action and racing) and Orchestral (big drums and long chords, for bosses and cutscenes).

| Genre | Generated BPM | Available modes |
| --- | --- | --- |
| Adventure | 108–136 | Major, Mixolydian, Dorian, Minor |
| Classical | 76–108 | Major, Minor |
| Rock | 116–148 | Mixolydian, Minor, Dorian |
| Pop | 92–124 | Major, Minor |
| Ambient | 60–84 | Major, Dorian, Minor |
| Horror | 68–96 | Minor, Dorian |
| Synthwave | 100–132 | Minor, Dorian |
| Orchestral | 80–112 | Minor, Major, Dorian |

The genre changes the notes; selecting another genre recomposes using the
current stored song seed and resets tempo to that composition's tempo.

| Style | What it uses |
| --- | --- |
| Chiptune | Built-in retro chip-like synthetic voices and drums |
| Electronic | Built-in electronic synthetic voices and drum-machine sounds |
| Realistic | Sampled instruments from a licensed .sf2 file; simple synth fallback without one |
| Soft pads | Slow, warm, chorused synth voices with long releases and plenty of reverb |
| Retro synth | Detuned saw voices with heavy chorus and echo |
| Handheld | Thin, narrow-pulse chip voices and drums, with a dry mix |

Changing style also replaces the current mixer with that style's defaults. The style does
not need to match the genre: try Classical/Electronic or Rock/Chiptune. To preserve an
existing mix, save a separate project before switching.

## Generate and audition a seed

1. On **SONG**, enter a whole number between 0 and 2,147,483,647.
2. Click **Generate seed**, or press Enter in the seed field. The plus/minus buttons change
   the candidate number only; generate to apply it.
3. Alternatively, click **Random**. It chooses a number in 0–999,999 and immediately composes.
4. Press Play to audition. If music is already playing, edits to a different theme can
   transition rather than instantly replace it.
5. Confirm the stored seed at the bottom of the window.

![SONG tab: Generate seed, the seed box with minus, plus and Random, and the four section buttons A, B, C and Break](images/song-tab.png)

The **Section** buttons at the middle of the tab ask the player to move to that section. The one that is playing
is lit white. They are described under [Tempo, octave and structure](#tempo-octave-and-structure).

The same seed and genre on the same composer version (currently 2) give the same original
notes. Style, tempo, mixer, mood, manual edits and rerolled notes can make projects with the
same seed sound different. A project stores the actual notes, so keep the project rather
than relying on a seed to reconstruct your final work. The seed input is a candidate, not
an authoritative project readout; after loading or varying a song, check the status strip
before generating again.

Full generation and genre changes replace notes and clear bar locks; only the part-lock
selection is retained by those operations. To protect notes during rewriting, use
**Vary the rest**, not Generate seed.

## Tempo, octave and structure

| Control | Behavior |
| --- | --- |
| Play (F5) | Starts/restarts the arranged song from its intro |
| Stop (F6) | Stops without the outro |
| End | Requests the outro and then silence; runtime default is next bar |
| Tempo (MIXER tab) | Adjust base tempo, 60–200 BPM in editor |
| Octave (MIXER tab) | Shift playback by -2 to +2 octaves |
| A / B / C / Break | Request a section change at a four-bar phrase boundary |

The player normally runs Intro, then A, B, A and C, and repeats that loop until ended. The Break is not in the loop: it plays only when you press its button on the SONG tab (or the game asks for it), and then A follows. C has its own chords and tune for contrast, and the Break is four quiet bars, mostly harmony and light percussion. Explicit section
requests jump at a musical boundary; use the status and pending-section message to see
when a request takes effect. The generated outro provides a musical ending. Imported songs
can have different section lengths.

## Shape the mood

On **MOOD**, sliders range from -1 to +1. Zero is neutral. Changes apply on
release and are used to arrange the stored song non-destructively.

![MOOD tab: the Energy, Tension and Brightness sliders, Reset mood, the nine remix checkboxes with Swing ticked, and Keep these parts with Melody ticked above Vary the rest](images/mood-tab.png)

The tab has three groups. **Mood** is the three sliders, and the line under them says the tempo and key the song
now plays in (here "Plays at 112 BPM in A Minor"). **Remix** is the nine checkboxes. **New variation** is the
part locks and the **Vary the rest** button, described [below](#create-a-variation-without-losing-a-motif).

| Slider | Negative | Positive |
| --- | --- | --- |
| Energy | Slower, softer, thinner drums | Faster, louder notes, busier drums |
| Tension | Thinner bass/harmony | Driving bass pulses and added sevenths |
| Brightness | Lower cutoff; sufficiently negative makes it minor and drops melody register | Sufficiently positive makes it major |

Energy can scale tempo by up to 15%; tension by up to 5%. They multiply rather than
add. Brightness changes mode at -0.5 or +0.5; Sadder takes precedence over bright major
mode. **Reset mood** returns the three sliders to zero, not the remix choices.

### Remixes

- **Simple:** reduces notes and percussion, holds selected notes longer.
- **Complex:** increases subdivision and movement.
- **Slower:** multiplies tempo by 0.75.
- **Sadder:** multiplies tempo by 0.85, changes to minor, drops the melody register and
  darkens the sound.
- **Faster:** multiplies tempo by 1.25, for timers and chases.
- **Happier:** multiplies tempo by 1.1, changes to major and raises the melody an octave.
- **Half-time:** the drums play at half speed while the tempo stays the same. Each bar's
  first two beats are stretched over the whole bar, so the snare moves from beat 2 to
  beat 3 and the second half of the bar's drum notes are dropped.
- **Swing:** delays each off-beat eighth note by a sixth of a beat, for a shuffled feel.
  It covers every part except the Pad, whose chords are held.
- **Muffled:** cuts frequencies above 1,200 Hz, for pause menus and underwater scenes.

Remixes change only how the song is played; the stored notes stay as written.
Simple and Complex are mutually exclusive, as are Slower and Faster, and Sadder and
Happier: turning one on turns its opposite off (a project file holding both plays
neither). The rest may be combined freely.
For example, a 120 BPM base tempo with Slower alone is 90 BPM. Use the displayed arranged
tempo to check combined transformations. Runtime tempo updates are clamped to 40–240 BPM.

## Create a variation without losing a motif

1. Save a copy of the project.
2. On **MOOD**, check **Melody** under **Keep these parts**.
3. Optionally check another role, such as Bass.
4. On **EDIT**, select a section and click the header of any bar to protect it.
5. Return to **MOOD** and click **Vary the rest**.
6. Listen, then use undo if the result is not preferable.

The picture on the MOOD tab above shows **Melody** ticked under **Keep these parts**. The picture of the
[EDIT tab](#edit-the-notes) shows two bars locked: their number turns white and reads "2 locked" and "6 locked".

Variation preserves the underlying harmonic framework and tempo while rewriting unlocked
notes. A role lock covers that role throughout all sections; a bar lock covers all roles
in the selected section/bar, based on each note's start. It is not a prohibition on
manual editing or subsequent mood transforms. The new seed is shown in the status strip;
because variations reuse old harmony and locked notes, that seed alone cannot regenerate
the exact result with ordinary Generate seed.

## Edit the notes

1. Open **EDIT**.
2. Select Intro, A, B, C, Break or Outro, then tick one or more parts (one checkbox for each part, in the part's color). Every ticked part is drawn in its own color, and the part ticked last is drawn solid while the others are fainter. Unticking the last shown part is not possible, as one part always stays shown.
3. The note grid has time increasing left to right and pitch increasing bottom to top.
   Strong vertical lines divide bars; smaller lines divide beats.
4. Click an empty location to add a note to the part ticked last. Click an existing note of that part to remove it. The other ticked parts are for reference and are not changed.
5. Click a numbered bar header to toggle its variation lock.
6. Play the theme. A playhead appears when the displayed section is playing.

![EDIT tab: sections Intro, A, B, C, Break and Outro; the Drums, Bass and Melody parts ticked and drawn in red, yellow and green; bars 2 and 6 locked](images/edit-tab.png)

In the picture, three parts are ticked and drawn together. Drums (red, the small marks at the bottom) was ticked
last, so a click would change the drums. Melody (green, top) and Bass (yellow, middle) are for reference. Bars 2
and 6 are locked, so **Vary the rest** will leave their notes alone.

Notes are added on a sixteenth-note grid (16 positions per bar). Pitched notes snap down
to the nearest scale pitch when clicked outside the scale. Drum pitches refer to percussion
sounds rather than pitched scale degrees. Note lengths and velocity for new notes are
set by the editor; it is not a full DAW piano roll with drag resizing, velocity lanes or
arbitrary chromatic note entry.

![EDIT tab with Swing on: the text "Showing the mood or remix version." and the Keep it and edit button](images/edit-remix-version.png)

If the tab says **Showing the mood or remix version**, as above, click **Keep it and edit** to
commit the arranged notes and effective tempo as the base song. It clears mood and remix
settings; a filter-only effect may therefore not retain exactly the same timbre. This action
is undoable. When the arranged notes are already the stored notes, editing remains available.

## Inspect the waveform

At the top of **FILES**, click **Draw** (or **Redraw**). The editor renders the intro and one
pass of the loop (A, B, A, C) for the selected state and plots the peak amplitudes. The line marked
**Loop starts** separates the intro from the main body. During playback a position line
tracks the main sections. If the project or requested state changes, the plot is marked
**Out of date**; redraw it. It is a peak overview, not an editable sample waveform or LUFS meter. The
[picture of the FILES tab](04-projects-and-exports.md#export-a-wav-or-ogg-mix) shows a drawn waveform with the
**Loop starts** line. The SONG tab also draws a live waveform and a whole-song waveform while a song plays.

Source references: [catalog](../../src/SHVLCHCK.Soundtrack.Core/Catalog.cs),
[composer](../../src/SHVLCHCK.Soundtrack.Core/Composer.cs),
[arranger](../../src/SHVLCHCK.Soundtrack.Core/Arranger.cs),
[notes and mood views](../../src/SHVLCHCK.Soundtrack.Editor/EditorViews.cs),
[editor model](../../src/SHVLCHCK.Soundtrack.Editor/EditorModel.cs).
