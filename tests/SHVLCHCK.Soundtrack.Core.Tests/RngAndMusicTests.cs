// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class RngTests
{
    private static uint[] Draw(Rng rng, int count) => [.. Enumerable.Range(0, count).Select(_ => rng.NextUInt())];

    [Fact]
    public void ASeedAndStreamAlwaysGiveTheSameNumbers() =>
        Assert.Equal(Draw(new Rng(7, "drums"), 50), Draw(new Rng(7, "drums"), 50));

    [Fact]
    public void ADifferentSeedOrStreamGivesDifferentNumbers()
    {
        var baseline = Draw(new Rng(7, "drums"), 20);
        Assert.NotEqual(baseline, Draw(new Rng(8, "drums"), 20));
        Assert.NotEqual(baseline, Draw(new Rng(7, "bass"), 20));
    }

    [Fact]
    public void NextStaysBelowItsMaximumAndReachesEveryValue()
    {
        var rng = new Rng(3, "range");
        var seen = new HashSet<int>();
        for (var i = 0; i < 2000; i++)
        {
            var value = rng.Next(6);
            Assert.InRange(value, 0, 5);
            seen.Add(value);
        }
        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void NextWithAMaximumOfOneIsAlwaysZero()
    {
        var rng = new Rng(1, "one");
        for (var i = 0; i < 100; i++) Assert.Equal(0, rng.Next(1));
    }

    [Fact]
    public void ChanceOfZeroNeverHappensAndOfAHundredAlwaysDoes()
    {
        var rng = new Rng(2, "chance");
        for (var i = 0; i < 500; i++)
        {
            Assert.False(rng.Chance(0));
            Assert.True(rng.Chance(100));
        }
    }

    [Fact]
    public void ChanceFollowsItsPercentage()
    {
        var rng = new Rng(9, "fair");
        var hits = Enumerable.Range(0, 10_000).Count(_ => rng.Chance(30));
        Assert.InRange(hits, 2700, 3300);
    }

    [Fact]
    public void PickTakesOnlyFromTheList()
    {
        var rng = new Rng(4, "pick");
        string[] items = ["a", "b", "c"];
        var picked = Enumerable.Range(0, 200).Select(_ => rng.Pick<string>(items)).ToHashSet();
        Assert.Equal(items.ToHashSet(), picked);
    }

    [Fact]
    public void MissingArgumentsAreRefused()
    {
        Assert.Throws<ArgumentNullException>(() => new Rng(1, null!));
        Assert.Throws<ArgumentNullException>(() => new Rng(1, "x").Pick<int>(null!));
    }
}

public class MusicTests
{
    [Fact]
    public void TimeConstantsAgree()
    {
        Assert.Equal(4 * Music.TicksPerBeat, Music.TicksPerBar);
        Assert.Equal(Music.TicksPerBeat / 4, Music.TicksPerStep);
    }

    [Theory]
    [InlineData(Mode.Major, 0, 60)]
    [InlineData(Mode.Major, 2, 64)]
    [InlineData(Mode.Major, 6, 71)]
    [InlineData(Mode.Major, 7, 72)]
    [InlineData(Mode.Minor, 2, 63)]
    [InlineData(Mode.Minor, 5, 68)]
    [InlineData(Mode.Dorian, 5, 69)]
    [InlineData(Mode.Mixolydian, 6, 70)]
    [InlineData(Mode.Major, -1, 59)]
    [InlineData(Mode.Major, -7, 48)]
    [InlineData(Mode.Major, 14, 84)]
    public void PitchWalksTheScaleAcrossOctaves(Mode mode, int degree, int expected) =>
        Assert.Equal(expected, Music.Pitch(60, mode, degree));

    [Fact]
    public void EveryPitchOfEveryModeIsInItsScale()
    {
        foreach (var mode in Enum.GetValues<Mode>())
            for (var tonic = 0; tonic < 12; tonic++)
                for (var degree = -14; degree <= 14; degree++)
                    Assert.True(Music.InScale(Music.Pitch(48 + tonic, mode, degree), tonic, mode));
    }

    [Fact]
    public void InScaleKnowsWhichNotesBelong()
    {
        // C major: the white keys.
        int[] white = [0, 2, 4, 5, 7, 9, 11];
        for (var pitch = 0; pitch < 12; pitch++)
        {
            Assert.Equal(white.Contains(pitch), Music.InScale(pitch, 0, Mode.Major));
            Assert.Equal(white.Contains(pitch), Music.InScale(pitch + 60, 0, Mode.Major));
        }
        Assert.True(Music.InScale(-1, 0, Mode.Major)); // B below the range
        Assert.False(Music.InScale(-2, 0, Mode.Major));
    }

    [Fact]
    public void RemapMovesNotesToTheSameDegreeOfTheOtherMode()
    {
        Assert.Equal(63, Music.Remap(64, 0, Mode.Major, Mode.Minor)); // the third
        Assert.Equal(68, Music.Remap(69 - 0, 0, Mode.Major, Mode.Minor)); // the sixth
        Assert.Equal(60, Music.Remap(60, 0, Mode.Major, Mode.Minor)); // the tonic stays
        Assert.Equal(67, Music.Remap(67, 0, Mode.Major, Mode.Minor)); // the fifth stays
    }

    [Fact]
    public void RemapLeavesNotesOutsideTheScaleAlone() =>
        Assert.Equal(61, Music.Remap(61, 0, Mode.Major, Mode.Minor));

    [Fact]
    public void RemapFollowsTheTonic()
    {
        // D major's third is F sharp; in D minor it is F.
        Assert.Equal(65, Music.Remap(66, 2, Mode.Major, Mode.Minor));
    }

    [Fact]
    public void RemapThereAndBackIsTheIdentityForNotesOfTheScale()
    {
        foreach (var from in Enum.GetValues<Mode>())
            foreach (var to in Enum.GetValues<Mode>())
                for (var degree = 0; degree < 14; degree++)
                {
                    var pitch = Music.Pitch(60, from, degree);
                    Assert.Equal(pitch, Music.Remap(Music.Remap(pitch, 0, from, to), 0, to, from));
                }
    }
}

public class LocksTests
{
    [Fact]
    public void NothingIsLockedToStartWith()
    {
        var locks = new Locks();
        foreach (var role in Enum.GetValues<Role>()) Assert.False(locks.Part(role));
        foreach (var kind in Enum.GetValues<SectionKind>())
            for (var bar = 0; bar < 16; bar++) Assert.False(locks.Bar(kind, bar));
    }

    [Fact]
    public void ARoleCanBeLockedAndUnlockedWithoutTouchingTheOthers()
    {
        var locked = new Locks().Toggle(Role.Bass);
        Assert.True(locked.Part(Role.Bass));
        Assert.False(locked.Part(Role.Melody));
        Assert.Equal(new Locks(), locked.Toggle(Role.Bass));
    }

    [Fact]
    public void ABarIsLockedForItsOwnSectionOnly()
    {
        var locked = new Locks().Toggle(SectionKind.B, 3);
        Assert.True(locked.Bar(SectionKind.B, 3));
        Assert.False(locked.Bar(SectionKind.B, 2));
        Assert.False(locked.Bar(SectionKind.A, 3));
        Assert.False(locked.Bar(SectionKind.Outro, 3));
        Assert.Equal(new Locks(), locked.Toggle(SectionKind.B, 3));
    }

    [Fact]
    public void BarsBeyondTheSixteenthCannotBeLocked()
    {
        var locks = new Locks();
        Assert.Equal(locks, locks.Toggle(SectionKind.A, 16));
        Assert.False(locks.Toggle(SectionKind.A, 16).Bar(SectionKind.A, 16));
        Assert.False(new Locks(0, ulong.MaxValue).Bar(SectionKind.A, 99));
    }

    [Fact]
    public void EverySectionAndBarHasItsOwnBit()
    {
        var all = new Locks();
        foreach (var kind in Enum.GetValues<SectionKind>())
            for (var bar = 0; bar < 10; bar++) all = all.Toggle(kind, bar);
        Assert.Equal((1UL << 60) - 1, all.Bars);
    }
}

public class MixTests
{
    private static Mix Plain() => new(new Channel(), new Channel(), new Channel(), new Channel(), new Channel(), new Channel(), new Channel());

    [Fact]
    public void TheIndexerAndWithAgreeForEveryRole()
    {
        var mix = Plain();
        foreach (var role in Enum.GetValues<Role>())
        {
            var channel = new Channel(Volume: 0.5f, Pan: 0.25f);
            var changed = mix.With(role, channel);
            Assert.Equal(channel, changed[role]);
            foreach (var other in Enum.GetValues<Role>().Where(r => r != role)) Assert.Equal(mix[other], changed[other]);
        }
    }

    [Fact]
    public void WithRefusesNoChannel() => Assert.Throws<ArgumentNullException>(() => Plain().With(Role.Bass, null!));

    [Fact]
    public void LevelIsTheVolumeKeptInRange()
    {
        var mix = Plain().With(Role.Bass, new Channel(Volume: 0.4f))
            .With(Role.Melody, new Channel(Volume: 5))
            .With(Role.Drums, new Channel(Volume: -1));
        Assert.Equal(0.4f, mix.Level(Role.Bass));
        Assert.Equal(2f, mix.Level(Role.Melody));
        Assert.Equal(0f, mix.Level(Role.Drums));
        Assert.Equal(1f, mix.Level(Role.Harmony));
    }

    [Fact]
    public void MuteSilencesAPart() =>
        Assert.Equal(0f, Plain().With(Role.Bass, new Channel(Mute: true)).Level(Role.Bass));

    [Fact]
    public void SoloSilencesEveryOtherPart()
    {
        var mix = Plain().With(Role.Harmony, new Channel(Solo: true));
        Assert.Equal(1f, mix.Level(Role.Harmony));
        foreach (var role in Enum.GetValues<Role>().Where(r => r != Role.Harmony)) Assert.Equal(0f, mix.Level(role));
    }

    [Fact]
    public void SeveralSolosPlayTogetherAndMuteStillWins()
    {
        var mix = Plain().With(Role.Harmony, new Channel(Solo: true))
            .With(Role.Melody, new Channel(Solo: true))
            .With(Role.Bass, new Channel(Solo: true, Mute: true));
        Assert.Equal(1f, mix.Level(Role.Harmony));
        Assert.Equal(1f, mix.Level(Role.Melody));
        Assert.Equal(0f, mix.Level(Role.Bass));
        Assert.Equal(0f, mix.Level(Role.Drums));
    }

    [Fact]
    public void TheDefaultsAreAModerateRoomAndEcho()
    {
        var mix = Plain();
        Assert.Equal((0.5f, 0.75f, 0.3f), (mix.RoomSize, mix.EchoBeats, mix.EchoFeedback));
        Assert.True(mix.Master.IsFlat);
    }
}

public class SongStructureTests
{
    private static readonly Song Sample = Composer.Compose(11);

    [Fact]
    public void ASectionIsAsLongAsItsBars() =>
        Assert.All(Enum.GetValues<SectionKind>(), k => Assert.Equal(Sample[k].Bars * Music.TicksPerBar, Sample[k].LengthTicks));

    [Fact]
    public void TheSongIndexerFindsEverySection()
    {
        Assert.Same(Sample.Intro, Sample[SectionKind.Intro]);
        Assert.Same(Sample.A, Sample[SectionKind.A]);
        Assert.Same(Sample.B, Sample[SectionKind.B]);
        Assert.Same(Sample.Outro, Sample[SectionKind.Outro]);
    }

    [Fact]
    public void SongWithReplacesOnlyTheNamedSection()
    {
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            var replacement = Sample[kind] with { Name = "changed" };
            var changed = Sample.With(kind, replacement);
            Assert.Same(replacement, changed[kind]);
            foreach (var other in Enum.GetValues<SectionKind>().Where(k => k != kind))
                Assert.Same(Sample[other], changed[other]);
        }
        Assert.Throws<ArgumentNullException>(() => Sample.With(SectionKind.A, null!));
    }

    [Fact]
    public void EverySectionHasATrackForEveryRole()
    {
        foreach (var kind in Enum.GetValues<SectionKind>())
            foreach (var role in Enum.GetValues<Role>())
                Assert.Equal(role, Sample[kind][role].Role);
    }

    [Fact]
    public void SectionWithReplacesOneTrackAndSortsItsNotes()
    {
        var notes = new[] { new Note(960, 100, 62, 90), new Note(0, 100, 64, 90), new Note(0, 100, 60, 90) };
        var changed = Sample.A.With(Role.Melody, notes);
        Assert.Equal([new Note(0, 100, 60, 90), new Note(0, 100, 64, 90), new Note(960, 100, 62, 90)],
            changed[Role.Melody].Notes);
        Assert.Equal(Sample.A[Role.Bass].Notes, changed[Role.Bass].Notes);
        Assert.Equal(Sample.A.Tracks.Count, changed.Tracks.Count);
        Assert.Throws<ArgumentNullException>(() => Sample.A.With(Role.Melody, null!));
    }

    [Fact]
    public void ASectionMissingATrackReportsIt()
    {
        var empty = Sample.A with { Tracks = [] };
        Assert.Throws<InvalidOperationException>(() => empty[Role.Drums]);
    }
}

public class HistoryDetailTests
{
    [Fact]
    public void ANewHistoryHasNothingToUndoOrRedo()
    {
        var history = new History<string>("start");
        Assert.Equal("start", history.Present);
        Assert.Null(history.UndoLabel);
        Assert.Null(history.RedoLabel);
        Assert.False(history.Undo());
        Assert.False(history.Redo());
    }

    [Fact]
    public void ApplyingTheCurrentStateChangesNothing()
    {
        var history = new History<int>(5);
        history.Apply(5, "same");
        Assert.Null(history.UndoLabel);
        Assert.False(history.Undo());
    }

    [Fact]
    public void ApplyRefusesAMissingLabel() =>
        Assert.Throws<ArgumentNullException>(() => new History<int>(0).Apply(1, null!));

    [Fact]
    public void UndoNamesWhatItWillUndoAndRedoWhatItWillRedo()
    {
        var history = new History<int>(0);
        history.Apply(1, "first");
        history.Apply(2, "second");
        Assert.Equal("second", history.UndoLabel);
        history.Undo();
        Assert.Equal("first", history.UndoLabel);
        Assert.Equal("second", history.RedoLabel);
    }

    [Fact]
    public void ADifferentLabelStartsANewStepEvenWhenMerging()
    {
        var history = new History<int>(0);
        history.Apply(1, "tempo", merge: true);
        history.Apply(2, "octave", merge: true);
        history.Undo();
        Assert.Equal(1, history.Present);
    }

    [Fact]
    public void MergingIntoTheFirstChangeStillLeavesTheStartToUndoTo()
    {
        var history = new History<int>(0);
        history.Apply(1, "tempo", merge: true);
        history.Apply(2, "tempo", merge: true);
        Assert.True(history.Undo());
        Assert.Equal(0, history.Present);
        Assert.False(history.Undo());
    }

    [Fact]
    public void ANewChangeDropsWhatWasUndone()
    {
        var history = new History<int>(0);
        history.Apply(1, "a");
        history.Apply(2, "b");
        history.Undo();
        history.Apply(9, "c");
        Assert.False(history.Redo());
        Assert.Null(history.RedoLabel);
    }

    [Fact]
    public void ResetForgetsEverything()
    {
        var history = new History<int>(0);
        history.Apply(1, "a");
        history.Undo();
        history.Reset(42);
        Assert.Equal(42, history.Present);
        Assert.Null(history.UndoLabel);
        Assert.Null(history.RedoLabel);
        Assert.False(history.Undo());
        Assert.False(history.Redo());
    }
}

public class OwnershipTests
{
    [Fact]
    public void TheNoticeSaysTheMusicIsTheUsersAndNamesTheLicenses()
    {
        Assert.Contains("claim no rights", Ownership.Notice);
        Assert.Contains("Apache 2.0", Ownership.Notice);
        Assert.Contains("SoundFonts", Ownership.Notice);
        Assert.All(Ownership.Notice, c => Assert.True(c < 128)); // the notice is written into ASCII file tags
    }
}
