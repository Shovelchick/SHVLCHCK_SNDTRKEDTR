// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

public sealed class EditorModelDetailTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Projects => Path.Combine(_folder, "projects");

    private string Autosaves => Path.Combine(_folder, "autosave");

    private EditorModel Model(EditorConfig? config = null) => new(Projects, Autosaves, config);

    private string AutosaveFile => Path.Combine(Autosaves, "autosave" + ProjectFile.Extension);

    private static EditorConfig Config(string json)
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("shvlchck").FullName, "editor.json");
        File.WriteAllText(path, json);
        try { return EditorConfig.Load(path, out _); }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, recursive: true); }
    }

    // ---- the starting project and what the config decides ----

    [Fact]
    public void ANewModelHoldsTheStartingSongAndIsClean()
    {
        var model = Model();
        Assert.Equal((1UL, "Adventure", "Chiptune"), (model.Project.Song.Seed, model.Project.Song.Genre, model.Project.Style));
        Assert.False(model.Dirty);
        Assert.False(model.CanRecover);
        Assert.Null(model.UndoLabel);
        Assert.Null(model.RedoLabel);
        Assert.Equal("", model.Message);
        Assert.Equal(AudioFormatWav, model.Format);
        Assert.Null(model.Job);
    }

    private const SHVLCHCK.Soundtrack.Export.AudioFormat AudioFormatWav = SHVLCHCK.Soundtrack.Export.AudioFormat.Wav;

    [Fact]
    public void TheConfigChoosesTheStartingSong()
    {
        var model = Model(Config("{\"newProject\":{\"seed\":7,\"genre\":\"Rock\",\"style\":\"Electronic\"}}"));
        Assert.Equal((7UL, "Rock", "Electronic"), (model.Project.Song.Seed, model.Project.Song.Genre, model.Project.Style));
        Assert.Equal(Catalog.FindStyle("Electronic").Mix, model.Project.Mix);
    }

    [Fact]
    public void TheConfigSetsHowOftenUnsavedWorkIsKept()
    {
        var model = Model(Config("{\"audio\":{\"autosaveSeconds\":10}}"));
        model.Generate(9);
        model.Update(TimeSpan.FromSeconds(9));
        Assert.False(File.Exists(AutosaveFile));
        model.Update(TimeSpan.FromSeconds(1.5));
        Assert.True(File.Exists(AutosaveFile));
    }

    [Fact]
    public void ExportFoldersFallBackToTheProjectFolderUntilTheyAreSet()
    {
        var model = Model();
        Assert.Equal((Projects, Projects, Projects), (model.WavFolder, model.PackFolder, model.MidiFolder));
        model.WavFolder = "/w";
        model.PackFolder = "/p";
        model.MidiFolder = "/m";
        Assert.Equal(("/w", "/p", "/m"), (model.WavFolder, model.PackFolder, model.MidiFolder));
        model.ProjectFolder = "/elsewhere";
        Assert.Equal(("/w", "/p", "/m"), (model.WavFolder, model.PackFolder, model.MidiFolder)); // set ones stay
    }

    [Fact]
    public void TheFallbackFoldersFollowAMovedProjectFolder()
    {
        var model = Model();
        model.ProjectFolder = "/elsewhere";
        Assert.Equal("/elsewhere", model.WavFolder);
        Assert.Equal("/elsewhere", model.PackFolder);
        Assert.Equal("/elsewhere", model.MidiFolder);
    }

    [Fact]
    public void TellSetsTheMessageAndTheNextChangeClearsIt()
    {
        var model = Model();
        model.Tell("hello");
        Assert.Equal("hello", model.Message);
        model.SetTempo(100);
        Assert.Equal("", model.Message);
    }

    // ---- changes, undo, and the dirty flag ----

    [Fact]
    public void ChangesMakeTheProjectDirtyAndUndoingThemAllMakesItCleanAgain()
    {
        var model = Model();
        model.SetTempo(100);
        Assert.True(model.Dirty);
        Assert.Equal("tempo", model.UndoLabel);
        model.Undo();
        Assert.False(model.Dirty);
        Assert.Equal("tempo", model.RedoLabel);
        model.Redo();
        Assert.True(model.Dirty);
    }

    [Fact]
    public void UndoAndRedoWithNothingToDoChangeNothing()
    {
        var model = Model();
        model.Undo();
        model.Redo();
        Assert.Equal(1UL, model.Project.Song.Seed);
        Assert.False(model.Dirty);
    }

    [Fact]
    public void ADragOfTheTempoIsOneStepAndSoIsTheOctave()
    {
        var model = Model();
        model.SetTempo(100);
        model.SetTempo(101);
        model.SetTempo(102);
        model.SetOctave(1);
        model.SetOctave(2);
        model.Undo();
        Assert.Equal((102, 0), (model.Project.Tempo, model.Project.Octave));
        model.Undo();
        Assert.Equal(model.Project.Song.Bpm, model.Project.Tempo);
    }

    [Fact]
    public void DetailsAreKeptTogetherAndOneEditIsOneUndo()
    {
        var model = Model();
        model.SetDetails("N", "D", "A", "V", "Notes", "Notices", "W");
        model.SetDetails("N2", "D", "A", "V", "Notes", "Notices", "W");
        Assert.Equal(("N2", "D", "A", "V", "Notes", "Notices", "W"),
            (model.Project.Name, model.Project.Description, model.Project.Author, model.Project.Version,
                model.Project.Notes, model.Project.Notices, model.Project.Website));
        model.Undo();
        Assert.Equal("", model.Project.Name);
    }

    [Fact]
    public void GenerateMakesANewSongInTheSameGenreWithItsOwnTempo()
    {
        var model = Model();
        model.SetGenre("Rock");
        model.Generate(40);
        Assert.Equal((40UL, "Rock"), (model.Project.Song.Seed, model.Project.Song.Genre));
        Assert.Equal(model.Project.Song.Bpm, model.Project.Tempo);
    }

    [Fact]
    public void ANewSongKeepsLockedPartsLockedButClearsLockedBars()
    {
        var model = Model();
        model.ToggleLock(Role.Bass);
        model.ToggleLock(SectionKind.A, 2);
        model.Generate(5);
        Assert.True(model.Project.Locks.Part(Role.Bass));
        Assert.False(model.Project.Locks.Bar(SectionKind.A, 2));
    }

    [Fact]
    public void SetGenreKeepsTheSeedAndChangesTheSongAndTheTempo()
    {
        var model = Model();
        model.SetGenre("Classical");
        Assert.Equal((1UL, "Classical"), (model.Project.Song.Seed, model.Project.Song.Genre));
        Assert.Equal(model.Project.Song.Bpm, model.Project.Tempo);
        model.Undo();
        Assert.Equal("Adventure", model.Project.Song.Genre);
    }

    [Fact]
    public void AnUnknownGenreIsRefusedByTheCatalog() =>
        Assert.Throws<InvalidDataException>(() => Model().SetGenre("Polka"));

    [Fact]
    public void SetStyleBringsTheStylesOwnMixer()
    {
        var model = Model();
        model.SetMix(model.Project.Mix.With(Role.Bass, new Channel(Mute: true)));
        model.SetStyle("Electronic");
        Assert.Equal("Electronic", model.Project.Style);
        Assert.Equal(Catalog.FindStyle("Electronic").Mix, model.Project.Mix);
        model.Undo();
        Assert.True(model.Project.Mix.Bass.Mute);
    }

    [Fact]
    public void ATemplateGivesItsSongStyleAndMoodButKeepsTheSoundFontChoice()
    {
        var model = Model();
        model.UsePreset(Catalog.Presets.Single(p => p.Name == "Menu"));
        Assert.Equal(("Pop", "Electronic", 12UL), (model.Project.Song.Genre, model.Project.Style, model.Project.Song.Seed));
        Assert.Equal(Remix.Simple, model.Project.Remix);
        Assert.True(model.Project.Mood.Energy < 0);
        Assert.Equal("template", model.UndoLabel);
    }

    [Fact]
    public void MixerChangesAreUndoableAndMergeWhileDragging()
    {
        var model = Model();
        var mix = model.Project.Mix;
        model.SetMix(mix.With(Role.Drums, new Channel(Volume: 0.5f)));
        model.SetMix(mix.With(Role.Drums, new Channel(Volume: 0.4f)));
        Assert.Equal(0.4f, model.Project.Mix.Drums.Volume);
        model.Undo();
        Assert.Equal(mix, model.Project.Mix);
    }

    // ---- mood, remix and what the arrangement does ----

    [Fact]
    public void ANeutralMoodPlaysAtTheProjectTempoAndCanBeEdited()
    {
        var model = Model();
        Assert.Equal(model.Project.Tempo, model.PlayingTempo, 6);
        Assert.True(model.CanEditNotes);
        Assert.Same(model.Project.Song, model.Arranged.Song);
    }

    [Fact]
    public void AMoodChangesThePlayedTempoButLeavesTheStoredSongAlone()
    {
        var model = Model();
        var stored = model.Project.Song;
        model.SetMood(new Mood(Energy: 1));
        Assert.Equal(model.Project.Tempo * 1.15, model.PlayingTempo, 6);
        Assert.False(model.CanEditNotes);
        Assert.Same(stored, model.Project.Song);
    }

    [Fact]
    public void TheArrangementIsComputedOnceForTheSameInputs()
    {
        var model = Model();
        model.SetMood(new Mood(Tension: 0.7f));
        Assert.Same(model.Arranged, model.Arranged);
    }

    [Fact]
    public void RemixesSwitchOnAndOffAndSimpleAndComplexExcludeEachOther()
    {
        var model = Model();
        model.ToggleRemix(Remix.Simple);
        Assert.Equal(Remix.Simple, model.Project.Remix);
        model.ToggleRemix(Remix.Complex);
        Assert.Equal(Remix.Complex, model.Project.Remix);
        model.ToggleRemix(Remix.Slower);
        model.ToggleRemix(Remix.Sadder);
        Assert.Equal(Remix.Complex | Remix.Slower | Remix.Sadder, model.Project.Remix);
        model.ToggleRemix(Remix.Simple);
        Assert.Equal(Remix.Simple | Remix.Slower | Remix.Sadder, model.Project.Remix);
        model.ToggleRemix(Remix.Slower);
        model.ToggleRemix(Remix.Sadder);
        model.ToggleRemix(Remix.Simple);
        Assert.Equal(Remix.None, model.Project.Remix);
    }

    [Fact]
    public void FasterAndSlowerAndHappierAndSadderTurnEachOtherOffAndTheRestCombine()
    {
        var model = Model();
        model.ToggleRemix(Remix.Slower);
        model.ToggleRemix(Remix.Faster);
        Assert.Equal(Remix.Faster, model.Project.Remix);
        model.ToggleRemix(Remix.Sadder);
        model.ToggleRemix(Remix.Happier);
        Assert.Equal(Remix.Faster | Remix.Happier, model.Project.Remix);
        model.ToggleRemix(Remix.HalfTime);
        model.ToggleRemix(Remix.Swing);
        model.ToggleRemix(Remix.Muffled);
        Assert.Equal(Remix.Faster | Remix.Happier | Remix.HalfTime | Remix.Swing | Remix.Muffled, model.Project.Remix);
    }

    [Fact]
    public void KeepingAnArrangementBakesItIntoTheSongAndClearsTheMoodAndRemix()
    {
        var model = Model();
        model.SetMood(new Mood(Energy: 0.8f, Tension: 0.5f));
        model.ToggleRemix(Remix.Complex);
        var playing = model.PlayingTempo;
        var arranged = model.Arranged.Song;
        model.KeepArrangement();
        Assert.Equal((default(Mood), Remix.None), (model.Project.Mood, model.Project.Remix));
        Assert.Equal((int)Math.Round(playing), model.Project.Tempo);
        Assert.Equal(arranged[SectionKind.A][Role.Drums].Notes, model.Project.Song.A[Role.Drums].Notes);
        Assert.True(model.CanEditNotes);
        Assert.Equal("keep version", model.UndoLabel);
    }

    // ---- locks and variations ----

    [Fact]
    public void LocksToggleOnAndOff()
    {
        var model = Model();
        model.ToggleLock(Role.Melody);
        model.ToggleLock(SectionKind.B, 4);
        Assert.True(model.Project.Locks.Part(Role.Melody));
        Assert.True(model.Project.Locks.Bar(SectionKind.B, 4));
        model.ToggleLock(Role.Melody);
        model.ToggleLock(SectionKind.B, 4);
        Assert.Equal(default, model.Project.Locks);
    }

    [Fact]
    public void AVariationLeavesLockedPartsAndTheKeyAlone()
    {
        var model = Model();
        var before = model.Project.Song;
        model.ToggleLock(Role.Bass);
        model.Vary(77);
        var after = model.Project.Song;
        Assert.Equal(before.A[Role.Bass].Notes, after.A[Role.Bass].Notes);
        Assert.NotEqual(before.A[Role.Melody].Notes, after.A[Role.Melody].Notes);
        Assert.Equal((before.Tonic, before.Mode, before.Genre), (after.Tonic, after.Mode, after.Genre));
        Assert.Equal(77UL, after.Seed);
        Assert.Equal("variation", model.UndoLabel);
    }

    // ---- clicking notes in ----

    [Fact]
    public void ADrumHitIsSnappedToTheStepAndIsAShortHit()
    {
        var model = Model();
        var tick = 5 * Music.TicksPerStep + 40;
        model.ToggleNote(SectionKind.A, Role.Drums, tick, 40);
        var added = model.Project.Song.A[Role.Drums].Notes.Single(n => n.Pitch == 40);
        Assert.Equal((5 * Music.TicksPerStep, Music.TicksPerStep / 2, 96), (added.Start, added.Length, added.Velocity));
    }

    [Fact]
    public void APitchedNoteIsMovedDownIntoTheScale()
    {
        var model = Model();
        var song = model.Project.Song;
        var outside = Enumerable.Range(60, 12).First(p => !Music.InScale(p, song.Tonic, song.Mode));
        model.ToggleNote(SectionKind.B, Role.Melody, 0, outside);
        var added = model.Project.Song.B[Role.Melody].Notes.Where(n => !song.B[Role.Melody].Notes.Contains(n)).ToList();
        Assert.Single(added);
        Assert.True(Music.InScale(added[0].Pitch, song.Tonic, song.Mode));
        Assert.True(added[0].Pitch < outside);
    }

    [Fact]
    public void ANoteNearTheEndOfASectionIsShortenedToFit()
    {
        var model = Model();
        var last = model.Project.Song.Outro.LengthTicks - Music.TicksPerStep;
        var before = model.Project.Song.Outro[Role.Bass].Notes;
        model.ToggleNote(SectionKind.Outro, Role.Bass, last, 30);
        var added = model.Project.Song.Outro[Role.Bass].Notes.Except(before).Single();
        Assert.Equal(last, added.Start);
        Assert.True(added.Start + added.Length <= model.Project.Song.Outro.LengthTicks);
    }

    [Fact]
    public void ClickingAnExistingNoteRemovesItWhereverItSounds()
    {
        var model = Model();
        var note = model.Project.Song.A[Role.Melody].Notes.First();
        var count = model.Project.Song.A[Role.Melody].Notes.Count;
        model.ToggleNote(SectionKind.A, Role.Melody, note.Start + note.Length / 2, note.Pitch);
        Assert.Equal(count - 1, model.Project.Song.A[Role.Melody].Notes.Count);
        Assert.Equal("note", model.UndoLabel);
    }

    [Fact]
    public void NotesCannotBeEditedWhileAMoodOrRemixShapesTheSong()
    {
        var model = Model();
        model.ToggleRemix(Remix.Simple);
        var before = model.Project;
        model.ToggleNote(SectionKind.A, Role.Drums, 0, 40);
        Assert.Equal(before, model.Project);
    }

    // ---- saving, opening and the project list ----

    [Fact]
    public void ProjectNamesListsBothExtensionsOnceInOrderAndIgnoresOtherFiles()
    {
        var model = Model();
        Assert.Empty(model.ProjectNames()); // no folder yet
        Directory.CreateDirectory(Projects);
        foreach (var file in new[] { "b" + ProjectFile.Extension, "a" + ProjectFile.Extension, "a" + ProjectFile.LegacyExtension,
            "c" + ProjectFile.LegacyExtension, "notes.txt" })
            File.WriteAllText(Path.Combine(Projects, file), "");
        Assert.Equal(["a", "b", "c"], model.ProjectNames());
    }

    [Fact]
    public void SavingMakesTheFolderAndSaysWhereTheFileWent()
    {
        Directory.CreateDirectory(Autosaves); // the editor makes it at startup
        var model = Model();
        model.Generate(3);
        model.Save("mine");
        Assert.True(File.Exists(Path.Combine(Projects, "mine" + ProjectFile.Extension)));
        Assert.StartsWith("Saved mine" + ProjectFile.Extension, model.Message);
        Assert.Contains(Projects, model.Message);
    }

    [Fact]
    public void ANameWithAFolderSeparatorCannotEscapeTheProjectFolder()
    {
        var model = Model();
        model.Save("../escape");
        Assert.StartsWith("Save failed", model.Message);
        Assert.False(File.Exists(Path.Combine(_folder, "escape" + ProjectFile.Extension)));
        model.Open("../escape");
        Assert.StartsWith("Open failed", model.Message);
    }

    [Fact]
    public void AProjectSavedByAnEarlierVersionIsOpenedByName()
    {
        var model = Model();
        model.Generate(6);
        model.SaveTo(Path.Combine(Projects, "old" + ProjectFile.LegacyExtension));
        var other = Model();
        other.Open("old");
        Assert.Equal(6UL, other.Project.Song.Seed);
        Assert.StartsWith("Opened old", other.Message);
    }

    [Fact]
    public void OpeningAProjectClearsTheUndoHistoryAndTheDirtyFlag()
    {
        var model = Model();
        model.Generate(4);
        model.Save("a");
        model.SetTempo(77);
        model.Open("a");
        Assert.False(model.Dirty);
        Assert.Null(model.UndoLabel);
        Assert.Equal(4UL, model.Project.Song.Seed);
    }

    [Fact]
    public void OpeningADamagedProjectIsReportedAndKeepsTheCurrentOne()
    {
        var model = Model();
        model.Generate(4);
        Directory.CreateDirectory(Projects);
        File.WriteAllText(Path.Combine(Projects, "bad" + ProjectFile.Extension), "nonsense");
        model.Open("bad");
        Assert.StartsWith("Open failed", model.Message);
        Assert.Equal(4UL, model.Project.Song.Seed);
    }

    [Fact]
    public void ChangesAfterASaveMakeItDirtyAgain()
    {
        var model = Model();
        model.Save("a");
        Assert.False(model.Dirty);
        model.SetOctave(1);
        Assert.True(model.Dirty);
        model.Undo();
        Assert.False(model.Dirty);
    }

    // ---- recovery copies ----

    [Fact]
    public void AutosaveKeepsDirtyWorkAndDropsTheCopyOnceTheProjectIsCleanAgain()
    {
        var model = Model();
        model.Autosave();
        Assert.False(File.Exists(AutosaveFile)); // clean, nothing to keep
        model.Generate(3);
        model.Autosave();
        Assert.True(File.Exists(AutosaveFile));
        model.Undo();
        model.Autosave();
        Assert.False(File.Exists(AutosaveFile));
    }

    [Fact]
    public void AutosaveWritesAgainOnlyWhenTheProjectChanged()
    {
        var model = Model();
        model.Generate(3);
        model.Autosave();
        var written = File.GetLastWriteTimeUtc(AutosaveFile);
        File.SetLastWriteTimeUtc(AutosaveFile, written.AddHours(-1));
        var marked = File.GetLastWriteTimeUtc(AutosaveFile);
        model.Autosave();
        Assert.Equal(marked, File.GetLastWriteTimeUtc(AutosaveFile));
        model.SetTempo(99);
        model.Autosave();
        Assert.NotEqual(marked, File.GetLastWriteTimeUtc(AutosaveFile));
    }

    [Fact]
    public void WorkWaitingToBeRecoveredIsNotOverwrittenByAnAutosave()
    {
        var crashed = Model();
        crashed.Generate(8);
        crashed.Autosave();

        var next = Model();
        Assert.True(next.CanRecover);
        next.Generate(9);
        next.Autosave();
        next.Recover();
        Assert.Equal(8UL, next.Project.Song.Seed);
    }

    [Fact]
    public void RecoveringBringsBackTheWorkAndCanBeUndone()
    {
        var crashed = Model();
        crashed.Generate(8);
        crashed.Autosave();

        var next = Model();
        next.Recover();
        Assert.False(next.CanRecover);
        Assert.Equal(8UL, next.Project.Song.Seed);
        Assert.True(next.Dirty);
        Assert.Equal("recover", next.UndoLabel);
        Assert.StartsWith("Recovered", next.Message);
        next.Undo();
        Assert.Equal(1UL, next.Project.Song.Seed);
    }

    [Fact]
    public void DiscardingRecoveryDeletesTheCopy()
    {
        var crashed = Model();
        crashed.Generate(8);
        crashed.Autosave();
        var next = Model();
        next.DiscardRecovery();
        Assert.False(next.CanRecover);
        Assert.False(File.Exists(AutosaveFile));
        Assert.False(Model().CanRecover);
    }

    [Fact]
    public void ListeningToAndRecoveringFromNothingIsReported()
    {
        var model = Model();
        model.Listen();
        Assert.StartsWith("Listen failed", model.Message);
        model.Recover();
        Assert.StartsWith("Recover failed", model.Message);
    }

    [Fact]
    public void ListeningToUnsavedWorkStartsThePlayerWithoutChangingTheProject()
    {
        var crashed = Model();
        crashed.Generate(8);
        crashed.Autosave();

        var next = Model();
        var before = next.Project;
        next.Listen();
        var block = new float[1024];
        next.Player.Render(block);
        Assert.True(next.Player.Status.Playing);
        Assert.Equal(before, next.Project);
        Assert.True(next.CanRecover);
    }

    [Fact]
    public void AnAutosaveLeftByAnEarlierVersionIsRenamedSoItCanBeRecovered()
    {
        Directory.CreateDirectory(Autosaves);
        var source = Model();
        source.Generate(11);
        source.SaveTo(Path.Combine(_folder, "tmp" + ProjectFile.Extension));
        File.Move(Path.Combine(_folder, "tmp" + ProjectFile.Extension), Path.Combine(Autosaves, "autosave" + ProjectFile.LegacyExtension));

        var model = Model();
        Assert.True(model.CanRecover);
        Assert.True(File.Exists(AutosaveFile));
        Assert.False(File.Exists(Path.Combine(Autosaves, "autosave" + ProjectFile.LegacyExtension)));
        model.Recover();
        Assert.Equal(11UL, model.Project.Song.Seed);
    }

    [Fact]
    public void AnOldAutosaveDoesNotReplaceANewerOne()
    {
        Directory.CreateDirectory(Autosaves);
        File.WriteAllText(Path.Combine(Autosaves, "autosave" + ProjectFile.LegacyExtension), "old");
        ProjectFile.Save(AutosaveFile, Project.FromSeed(2));
        var model = Model();
        Assert.True(model.CanRecover);
        Assert.True(File.Exists(Path.Combine(Autosaves, "autosave" + ProjectFile.LegacyExtension)));
        model.Recover();
        Assert.Equal(2UL, model.Project.Song.Seed);
    }

    // ---- sound fonts and midi ----

    [Fact]
    public void ASoundFontThatCannotBeLoadedIsReportedAndLeavesTheProject()
    {
        var model = Model();
        File.WriteAllText(Path.Combine(_folder, "bad.sf2"), "not a sound font");
        model.SetSoundFont(Path.Combine(_folder, "bad.sf2"));
        Assert.StartsWith("Load SoundFont failed", model.Message);
        Assert.Null(model.Project.SoundFont);
        model.SetSoundFont(Path.Combine(_folder, "missing.sf2"));
        Assert.StartsWith("Load SoundFont failed", model.Message);
        Assert.Null(model.Project.SoundFont);
    }

    [Fact]
    public void ImportingAFileThatIsNotMidiIsReportedAndLeavesTheSong()
    {
        var model = Model();
        File.WriteAllText(Path.Combine(_folder, "bad.mid"), "nonsense");
        model.ImportMidi(Path.Combine(_folder, "bad.mid"));
        Assert.StartsWith("Import MIDI failed", model.Message);
        Assert.Equal(1UL, model.Project.Song.Seed);
        Assert.False(model.Dirty);
        model.ImportMidi(Path.Combine(_folder, "missing.mid"));
        Assert.StartsWith("Import MIDI failed", model.Message);
    }

    [Fact]
    public async Task ExportingMidiNamesTheFileAfterTheSongAndMakesTheFolder()
    {
        var model = Model();
        model.MidiFolder = Path.Combine(_folder, "midi", "deep");
        model.ExportMidi();
        await Finish(model);
        var file = Path.Combine(_folder, "midi", "deep", "adventure-1-chiptune.mid");
        Assert.True(File.Exists(file));
        Assert.Equal($"Saved {file}", model.Message);
    }

    [Fact]
    public async Task ExportingMidiWritesTheArrangedSongNotTheStoredOne()
    {
        var model = Model();
        model.MidiFolder = Path.Combine(_folder, "midi");
        model.SetMood(new Mood(Energy: 1));
        model.ExportMidi();
        await Finish(model);
        var read = SHVLCHCK.Soundtrack.Export.MidiFiles.Read(Directory.GetFiles(Path.Combine(_folder, "midi")).Single());
        Assert.Equal((int)Math.Round(model.PlayingTempo), read.Bpm);
    }

    // The export runs in the background; wait for it and let the model pick up its result.
    private static async Task Finish(EditorModel model)
    {
        if (model.Job is { } job) await job;
        model.Update(TimeSpan.Zero);
    }

    // ---- playing ----

    private static void Render(EditorModel model, int blocks = 4)
    {
        var block = new float[1024];
        for (var i = 0; i < blocks; i++) model.Player.Render(block);
    }

    [Fact]
    public void PlayStartsThePlayerAtTheArrangedTempo()
    {
        var model = Model();
        model.Play();
        Render(model);
        Assert.True(model.Player.Status.Playing);
    }

    [Fact]
    public void ChangesWhilePlayingReachThePlayerWithoutStoppingIt()
    {
        var model = Model();
        model.Play();
        Render(model);
        model.SetTempo(150);
        model.SetOctave(1);
        model.SetMix(model.Project.Mix.With(Role.Melody, new Channel(Mute: true)));
        model.SetMood(new Mood(Energy: 0.5f));
        model.Vary(9);
        model.SetStyle("Electronic");
        model.Undo();
        Render(model);
        Assert.True(model.Player.Status.Playing);
    }

    [Fact]
    public void ChangingTheStateTellsThePlayerAndTheWaveformFollowsIt()
    {
        var model = Model();
        model.Play();
        Render(model);
        model.SetState(GameState.Combat);
        Render(model, 1); // the player takes commands at its next block
        Assert.Equal("combat", model.Player.Status.PendingState);
    }

    [Fact]
    public void UpdateRunsTheBackgroundJobsAndTheAutosaveClockWithoutAJob()
    {
        var model = Model();
        model.Update(TimeSpan.FromMilliseconds(10));
        Assert.Null(model.Job);
        Assert.Equal("", model.Message);
    }

    // ---- exports ----

    [Fact]
    public async Task ExportWritesAFullAndALoopFileNamedAfterTheSongAndState()
    {
        var model = Model();
        model.SetTempo(240);
        model.WavFolder = Path.Combine(_folder, "wavs");
        model.Export();
        await Finish(model);
        var name = "adventure-1-chiptune-exploration";
        Assert.True(File.Exists(Path.Combine(_folder, "wavs", name + ".wav")));
        Assert.True(File.Exists(Path.Combine(_folder, "wavs", name + "-loop.wav")));
        Assert.StartsWith($"Saved {name}.wav and {name}-loop.wav", model.Message);
    }

    [Fact]
    public async Task ExportFollowsTheChosenAudioFormat()
    {
        var model = Model();
        model.SetTempo(240);
        model.WavFolder = Path.Combine(_folder, "oggs");
        model.Format = SHVLCHCK.Soundtrack.Export.AudioFormat.Ogg;
        model.Export();
        await Finish(model);
        var name = "adventure-1-chiptune-exploration";
        foreach (var file in new[] { name + ".ogg", name + "-loop.ogg" })
        {
            var path = Path.Combine(_folder, "oggs", file);
            Assert.Equal("OggS", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(path), 0, 4));
        }
        Assert.False(File.Exists(Path.Combine(_folder, "oggs", name + ".wav")));
    }

    [Fact]
    public async Task ExportNamesTheStateItWasMadeFor()
    {
        var model = Model();
        model.SetTempo(240);
        model.WavFolder = Path.Combine(_folder, "wavs");
        model.SetState(GameState.LowHealth);
        model.Export();
        await Finish(model);
        Assert.True(File.Exists(Path.Combine(_folder, "wavs", "adventure-1-chiptune-low-health.wav")));
    }

    [Fact]
    public async Task APackIsNamedAfterTheProjectWithUnusableCharactersReplacedAndOnlyOneRunsAtATime()
    {
        var model = Model();
        model.SetTempo(240);
        model.SetDetails("Boss/Fight", "", "", "", "", "", "");
        model.PackFolder = Path.Combine(_folder, "packs");

        model.ExportPack();
        Assert.Equal("Export pack is running...", model.Message);
        var job = model.Job!;
        model.ExportPack(); // already running, so this one is ignored
        Assert.Same(job, model.Job);
        model.ExportAllPacks(); // so is this
        Assert.Same(job, model.Job);

        await job;
        model.Update(TimeSpan.Zero);
        Assert.Null(model.Job);
        var file = Path.Combine(_folder, "packs", "Boss-Fight" + PackManifest.ArchiveExtension);
        Assert.True(File.Exists(file));
        Assert.Equal($"Saved the game pack {file}", model.Message);
        Assert.Single(Directory.GetFiles(Path.Combine(_folder, "packs")));
    }

    [Fact]
    public async Task AFailedPackExportIsReportedAndEndsTheJob()
    {
        var model = Model();
        model.SetTempo(240);
        var blocked = Path.Combine(_folder, "blocked");
        File.WriteAllText(blocked, "a file where the pack folder should be");
        model.PackFolder = Path.Combine(blocked, "inside");
        model.ExportPack();
        await Task.WhenAny(model.Job!);
        model.Update(TimeSpan.Zero);
        Assert.StartsWith("Export pack failed", model.Message);
        Assert.Null(model.Job);
    }

    [Fact]
    public void TheDefaultPackFormatIsWavAndCanBeChanged()
    {
        var model = Model();
        Assert.Equal(AudioFormatWav, model.Format);
        model.Format = SHVLCHCK.Soundtrack.Export.AudioFormat.Ogg;
        Assert.Equal(SHVLCHCK.Soundtrack.Export.AudioFormat.Ogg, model.Format);
    }

    // ---- the waveform ----

    [Fact]
    public void TheWaveformIsBuiltOnDemandCachedAndOutOfDateAfterAChange()
    {
        var model = Model();
        model.SetTempo(240);
        Assert.True(model.WaveformIsStale);
        var wave = model.Waveform();
        Assert.Equal(1000, wave.Peaks.Length);
        Assert.InRange(wave.LoopStart, 0f, 1f);
        Assert.True(wave.Frames > 0);
        Assert.Contains(wave.Peaks, p => p > 0.05f);
        Assert.All(wave.Peaks, p => Assert.InRange(p, 0f, 1f));
        Assert.False(model.WaveformIsStale);
        Assert.Same(wave, model.Waveform());

        model.SetOctave(1);
        Assert.True(model.WaveformIsStale);
        Assert.NotSame(wave, model.Waveform());
    }

    [Fact]
    public void TheWaveformIsStaleWhenAnotherStateIsRequested()
    {
        var model = Model();
        model.SetTempo(240);
        model.Waveform();
        model.SetState(GameState.Combat);
        Assert.True(model.WaveformIsStale);
    }

    [Fact]
    public void WithoutPlayingTheSongWaveformIsNeverStartedAndNothingIsReturned()
    {
        var model = Model();
        Assert.Null(model.SongWaveform(playing: false));
        Assert.True(model.WaveformIsStale);
    }
}

public sealed class KnownEditorModelProblems : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void SavingWorksEvenIfTheAutosaveFolderDoesNotExist()
    {
        var model = new EditorModel(Path.Combine(_folder, "projects"), Path.Combine(_folder, "never-made"));
        model.Save("mine");
        Assert.StartsWith("Saved", model.Message);
    }
}
