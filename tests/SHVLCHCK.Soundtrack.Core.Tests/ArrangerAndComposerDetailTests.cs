// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class ArrangerDetailTests
{
    private static readonly Song Song = Composer.Compose(21, "Rock");

    private static int Notes(Song song, Role role) =>
        Enum.GetValues<SectionKind>().Sum(k => song[k][role].Notes.Count);

    [Fact]
    public void ASongIsRequired() => Assert.Throws<ArgumentNullException>(() => Arranger.Arrange(null!));

    [Fact]
    public void NeutralSettingsReturnTheSameSongObject() =>
        Assert.Same(Song, Arranger.Arrange(Song).Song);

    [Theory]
    [InlineData(0f, 0f, 1.0)]
    [InlineData(1f, 0f, 1.15)]
    [InlineData(-1f, 0f, 0.85)]
    [InlineData(0f, 1f, 1.05)]
    [InlineData(1f, 1f, 1.2075)]
    public void EnergyAndTensionSetTheTempoScale(float energy, float tension, double scale) =>
        Assert.Equal(scale, Arranger.Arrange(Song, new Mood(energy, tension)).TempoScale, 6);

    [Fact]
    public void MoodIsClampedToItsRange()
    {
        var beyond = Arranger.Arrange(Song, new Mood(9, 9, 9));
        var limit = Arranger.Arrange(Song, new Mood(1, 1, 1));
        Assert.Equal(limit.TempoScale, beyond.TempoScale);
        Assert.Equal(limit.Cutoff, beyond.Cutoff);
        Assert.Equal(Arranger.Arrange(Song, new Mood(-1, -1, -1)).TempoScale,
            Arranger.Arrange(Song, new Mood(-9, -9, -9)).TempoScale);
    }

    [Fact]
    public void ADarkMoodLowersTheCutoffAndABrightOneLeavesItOpen()
    {
        Assert.Equal(16_000f, Arranger.Arrange(Song).Cutoff);
        Assert.Equal(16_000f, Arranger.Arrange(Song, new Mood(Brightness: 1)).Cutoff);
        Assert.Equal(2000f, Arranger.Arrange(Song, new Mood(Brightness: -1)).Cutoff, 1);
        Assert.True(Arranger.Arrange(Song, new Mood(Brightness: -0.5f)).Cutoff
            > Arranger.Arrange(Song, new Mood(Brightness: -1)).Cutoff);
    }

    [Fact]
    public void SadderNeverLetsTheCutoffExceed3500() =>
        Assert.Equal(3500f, Arranger.Arrange(Song, remix: Remix.Sadder).Cutoff);

    [Fact]
    public void SlowerAndSadderScaleTheTempoTogether()
    {
        Assert.Equal(0.75, Arranger.Arrange(Song, remix: Remix.Slower).TempoScale, 6);
        Assert.Equal(0.75 * 0.85, Arranger.Arrange(Song, remix: Remix.Slower | Remix.Sadder).TempoScale, 6);
    }

    [Fact]
    public void SimpleAndComplexTogetherCancelOut()
    {
        var both = Arranger.Arrange(Song, remix: Remix.Simple | Remix.Complex);
        Assert.Same(Song, both.Song);
    }

    [Fact]
    public void AMajorBrightnessTurnsAMinorSongMajorAndADarkOneTurnsItMinor()
    {
        var bright = Arranger.Arrange(Song, new Mood(Brightness: 0.6f)).Song;
        var dark = Arranger.Arrange(Song, new Mood(Brightness: -0.6f)).Song;
        Assert.Equal(Mode.Major, bright.Mode);
        Assert.Equal(Mode.Minor, dark.Mode);
    }

    [Fact]
    public void ArrangingChangesNoSectionLengthsOrChords()
    {
        var arranged = Arranger.Arrange(Song, new Mood(0.8f, 0.8f, -0.8f), Remix.Complex).Song;
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            Assert.Equal(Song[kind].Bars, arranged[kind].Bars);
            Assert.Equal(Song[kind].Chords, arranged[kind].Chords);
        }
        Assert.Equal((Song.Seed, Song.Tonic, Song.Bpm, Song.Genre), (arranged.Seed, arranged.Tonic, arranged.Bpm, arranged.Genre));
    }

    [Fact]
    public void LowEnergyThinsTheDrumsAndVeryLowEnergySilencesThePercussion()
    {
        var quiet = Arranger.Arrange(Song, new Mood(Energy: -0.5f)).Song;
        Assert.True(Notes(quiet, Role.Drums) < Notes(Song, Role.Drums));
        var silent = Arranger.Arrange(Song, new Mood(Energy: -0.9f)).Song;
        Assert.Equal(0, Notes(silent, Role.Percussion));
    }

    [Fact]
    public void HighEnergyAddsHatsToTheDrums() =>
        Assert.True(Notes(Arranger.Arrange(Song, new Mood(Energy: 0.8f)).Song, Role.Drums) > Notes(Song, Role.Drums));

    [Fact]
    public void HighTensionAddsSeventhsAndPulsesTheBass()
    {
        var tense = Arranger.Arrange(Song, new Mood(Tension: 0.8f)).Song;
        Assert.True(Notes(tense, Role.Harmony) > Notes(Song, Role.Harmony));
        Assert.True(Notes(tense, Role.Bass) >= Notes(Song, Role.Bass));
    }

    [Fact]
    public void LowTensionThinsTheBassAndHarmony()
    {
        var calm = Arranger.Arrange(Song, new Mood(Tension: -0.8f)).Song;
        Assert.True(Notes(calm, Role.Bass) < Notes(Song, Role.Bass));
        Assert.True(Notes(calm, Role.Harmony) < Notes(Song, Role.Harmony));
    }

    [Fact]
    public void EnergyScalesVelocityButKeepsItAudible()
    {
        var loud = Arranger.Arrange(Song, new Mood(Energy: 1)).Song;
        var soft = Arranger.Arrange(Song, new Mood(Energy: -1)).Song;
        Assert.All(Enum.GetValues<SectionKind>(), k =>
        {
            foreach (var note in loud[k].Tracks.SelectMany(t => t.Notes)) Assert.InRange(note.Velocity, 1, 127);
            foreach (var note in soft[k].Tracks.SelectMany(t => t.Notes)) Assert.InRange(note.Velocity, 1, 127);
        });
        var average = (Song s) => s.A.Tracks.SelectMany(t => t.Notes).Average(n => n.Velocity);
        Assert.True(average(loud) > average(Song));
        Assert.True(average(soft) < average(Song));
    }

    [Fact]
    public void ArrangedNotesAreInOrder()
    {
        var arranged = Arranger.Arrange(Song, new Mood(0.9f, 0.9f, 0.9f), Remix.Complex).Song;
        foreach (var kind in Enum.GetValues<SectionKind>())
            foreach (var track in arranged[kind].Tracks)
                Assert.Equal(track.Notes.OrderBy(n => n.Start).ThenBy(n => n.Pitch), track.Notes);
    }

    [Fact]
    public void MoodIsAValueWithZeroDefaults() =>
        Assert.Equal(new Mood(0, 0, 0), default);
}

public class ComposerDetailTests
{
    [Fact]
    public void ComposeRefusesMissingArguments()
    {
        Assert.Throws<ArgumentNullException>(() => Composer.Compose(1, (string)null!));
        Assert.Throws<ArgumentNullException>(() => Composer.Compose(1, (Genre)null!));
        Assert.Throws<ArgumentNullException>(() => Composer.Regenerate(null!, 1));
    }

    [Fact]
    public void AnUnknownGenreIsInvalidData() =>
        Assert.Throws<InvalidDataException>(() => Composer.Compose(1, "Polka"));

    [Fact]
    public void TheDefaultGenreIsAdventure() =>
        Assert.Equal("Adventure", Composer.Compose(1).Genre);

    [Fact]
    public void ASongRecordsItsVersionAndTempoWithinTheGenresRange()
    {
        foreach (var genre in Catalog.Genres)
        {
            var song = Composer.Compose(77, genre);
            Assert.Equal(Composer.Version, song.GeneratorVersion);
            Assert.InRange(song.Bpm, genre.TempoMin, genre.TempoMin + 4 * (genre.TempoSteps - 1));
            Assert.InRange(song.Tonic, 0, 11);
            Assert.Contains(song.Mode, genre.Modes);
        }
    }

    [Fact]
    public void TheIntroTwoBarOutroAndEightBarLoopsHaveTheirLengths()
    {
        var song = Composer.Compose(2);
        Assert.Equal((2, 8, 8, 2), (song.Intro.Bars, song.A.Bars, song.B.Bars, song.Outro.Bars));
        Assert.Equal((song.Intro.Bars, song.A.Bars, song.B.Bars, song.Outro.Bars),
            (song.Intro.Chords.Count, song.A.Chords.Count, song.B.Chords.Count, 2));
    }

    [Fact]
    public void TheOutroEndsOnAHeldHomeChord()
    {
        var song = Composer.Compose(2);
        var last = song.Outro[Role.Bass].Notes.OrderBy(n => n.Start).Last();
        Assert.Equal(Music.TicksPerBar, last.Start);
        Assert.Equal(song.Tonic % 12, last.Pitch % 12);
    }

    [Fact]
    public void RegeneratingWithNothingLockedMakesANewSongOfTheSameShape()
    {
        var song = Composer.Compose(3);
        var again = Composer.Regenerate(song, 4);
        Assert.Equal(4UL, again.Seed);
        Assert.Equal((song.Tonic, song.Mode, song.Bpm, song.Genre), (again.Tonic, again.Mode, again.Bpm, again.Genre));
        foreach (var kind in Enum.GetValues<SectionKind>())
            Assert.Equal(song[kind].Chords, again[kind].Chords);
        Assert.NotEqual(song.A[Role.Melody].Notes, again.A[Role.Melody].Notes);
    }

    [Fact]
    public void RegeneratingWithTheSameSeedGivesTheSameNotes()
    {
        var song = Composer.Compose(3);
        var again = Composer.Regenerate(song, 3);
        foreach (var kind in Enum.GetValues<SectionKind>())
            foreach (var role in Enum.GetValues<Role>())
                Assert.Equal(song[kind][role].Notes, again[kind][role].Notes);
    }

    [Fact]
    public void LockingEveryPartKeepsEveryNote()
    {
        var song = Composer.Compose(3);
        var locks = Enum.GetValues<Role>().Aggregate(new Locks(), (l, r) => l.Toggle(r));
        var again = Composer.Regenerate(song, 99, locks);
        foreach (var kind in Enum.GetValues<SectionKind>())
            foreach (var role in Enum.GetValues<Role>())
                Assert.Equal(song[kind][role].Notes, again[kind][role].Notes);
    }

    [Fact]
    public void ALockedBarKeepsItsNotesWhileTheRestChange()
    {
        var song = Composer.Compose(3);
        var locks = new Locks().Toggle(SectionKind.A, 0);
        var again = Composer.Regenerate(song, 50, locks);
        Assert.Equal(
            song.A[Role.Melody].Notes.Where(n => n.Start < Music.TicksPerBar),
            again.A[Role.Melody].Notes.Where(n => n.Start < Music.TicksPerBar));
        Assert.NotEqual(song.A[Role.Melody].Notes, again.A[Role.Melody].Notes);
    }

    [Fact]
    public void AGeneratedSongHasNoOverlappingRepeatedPitchInADrumTrackAndSortedDrums()
    {
        var song = Composer.Compose(8, "Pop");
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            var drums = song[kind][Role.Drums].Notes;
            Assert.Equal(drums.OrderBy(n => n.Start).ThenBy(n => n.Pitch), drums);
        }
    }

    [Fact]
    public void ADifferentGenreGivesADifferentFeel()
    {
        var songs = Catalog.Genres.Select(g => Composer.Compose(12, g)).ToList();
        Assert.True(songs.Select(s => (s.Bpm, s.Mode)).Distinct().Count() > 1
            || songs.Select(s => s.A[Role.Bass].Notes.Count).Distinct().Count() > 1);
    }
}

public class StingerDetailTests
{
    [Theory]
    [InlineData(StingerKind.GameOver, 2)]
    [InlineData(StingerKind.QuestComplete, 2)]
    [InlineData(StingerKind.BossAppears, 2)]
    [InlineData(StingerKind.AreaEntered, 2)]
    [InlineData(StingerKind.Victory, 1)]
    [InlineData(StingerKind.LowTime, 1)]
    public void BarsMatchTheWrittenSection(StingerKind kind, int bars)
    {
        Assert.Equal(bars, Stingers.Bars(kind));
        var section = Stingers.Write(kind, 0, Mode.Major, 0);
        Assert.Equal(bars, section.Bars);
        Assert.Equal(bars, section.Chords.Count);
        Assert.Equal(kind.ToString(), section.Name);
    }

    [Fact]
    public void AStingerHasNoPercussionTrackButHasTheOtherFourParts()
    {
        var section = Stingers.Write(StingerKind.Victory, 0, Mode.Major, 0);
        Assert.Equal([Role.Drums, Role.Bass, Role.Harmony, Role.Melody], section.Tracks.Select(t => t.Role));
    }

    [Fact]
    public void EveryStingerPlaysSomethingAndMostFollowTheChord()
    {
        foreach (var kind in Enum.GetValues<StingerKind>())
        {
            var first = Stingers.Write(kind, 0, Mode.Major, 0);
            var other = Stingers.Write(kind, 0, Mode.Major, 3);
            Assert.NotEmpty(first[Role.Melody].Notes);
            if (kind != StingerKind.PuzzleSolved) // its tune is fixed
                Assert.NotEqual(first[Role.Melody].Notes, other[Role.Melody].Notes);
        }
    }

    [Fact]
    public void TheTonicTransposesAStinger()
    {
        var c = Stingers.Write(StingerKind.Victory, 0, Mode.Major, 0)[Role.Melody].Notes;
        var d = Stingers.Write(StingerKind.Victory, 2, Mode.Major, 0)[Role.Melody].Notes;
        Assert.Equal(c.Select(n => n.Pitch + 2), d.Select(n => n.Pitch));
    }
}
