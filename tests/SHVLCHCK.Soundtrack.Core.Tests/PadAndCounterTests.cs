// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class PadAndCounterTests
{
    private static IEnumerable<Song> Songs() =>
        Catalog.Genres.SelectMany(genre => Enumerable.Range(0, 40).Select(i => Composer.Compose((ulong)i, genre)));

    [Fact]
    public void EverySectionHasAllSevenParts()
    {
        Assert.Equal(7, Enum.GetValues<Role>().Length);
        foreach (var song in Songs().Take(60))
            foreach (var kind in Song.Order)
                Assert.Equal(Enum.GetValues<Role>(), song[kind].Tracks.Select(t => t.Role));
    }

    [Fact]
    public void EveryGenrePlaysAPadAndACounterMelodyInTheLoopSections()
    {
        foreach (var genre in Catalog.Genres)
            foreach (var kind in new[] { SectionKind.Intro, SectionKind.A, SectionKind.B, SectionKind.C })
            {
                var song = Composer.Compose(7, genre);
                Assert.NotEmpty(song[kind][Role.Pad].Notes);
                Assert.NotEmpty(song[kind][Role.CounterMelody].Notes);
            }
    }

    [Fact]
    public void PadChordsAreHeldForWholeBarsAndStayInKey()
    {
        foreach (var song in Songs())
            foreach (var kind in new[] { SectionKind.A, SectionKind.B, SectionKind.C })
                foreach (var note in song[kind][Role.Pad].Notes)
                {
                    Assert.Equal(0, note.Start % Music.TicksPerBar);
                    Assert.True(note.Length >= Music.TicksPerBar - Music.TicksPerStep);
                    Assert.True(note.Start + note.Length <= song[kind].LengthTicks);
                    Assert.True(Music.InScale(note.Pitch, song.Tonic, song.Mode));
                }
    }

    [Fact]
    public void CounterMelodyIsQuieterThanAndBelowTheMelody()
    {
        foreach (var song in Songs())
            foreach (var kind in new[] { SectionKind.A, SectionKind.B, SectionKind.C })
            {
                var section = song[kind];
                var melody = section[Role.Melody].Notes;
                foreach (var note in section[Role.CounterMelody].Notes)
                {
                    Assert.True(Music.InScale(note.Pitch, song.Tonic, song.Mode));
                    Assert.True(note.Velocity < melody.Min(n => n.Velocity));
                    Assert.True(note.Start + note.Length <= section.LengthTicks);
                    var heard = melody.LastOrDefault(n => n.Start <= note.Start);
                    if (heard.Length > 0) Assert.True(note.Pitch < heard.Pitch);
                }
            }
    }

    [Fact]
    public void TheBreakKeepsItsPadButHasNoCounterMelody()
    {
        foreach (var song in Songs().Take(60))
        {
            Assert.Empty(song.Break[Role.CounterMelody].Notes);
            Assert.NotEmpty(song.Break[Role.Pad].Notes);
        }
    }

    [Fact]
    public void LockingThePadOrCounterMelodyKeepsItWhenVaried()
    {
        var song = Composer.Compose(3, "Ambient");
        var kept = Composer.Regenerate(song, 99, new Locks().Toggle(Role.Pad).Toggle(Role.CounterMelody));
        Assert.Equal(song.A[Role.Pad].Notes, kept.A[Role.Pad].Notes);
        Assert.Equal(song.C[Role.CounterMelody].Notes, kept.C[Role.CounterMelody].Notes);
        Assert.NotEqual(song.A[Role.Melody].Notes, kept.A[Role.Melody].Notes);
        var free = Enumerable.Range(1, 12).Select(s => Composer.Regenerate(song, (ulong)s)).ToList();
        Assert.Contains(free, v => !v.A[Role.Pad].Notes.SequenceEqual(song.A[Role.Pad].Notes)); // the voicing is the pad's only choice
        Assert.Contains(free, v => !v.A[Role.CounterMelody].Notes.SequenceEqual(song.A[Role.CounterMelody].Notes));
    }

    [Fact]
    public void PartLocksHaveRoomForSevenPartsAndBarLocksAreStillTenPerSection()
    {
        var locks = default(Locks);
        foreach (var role in Enum.GetValues<Role>()) locks = locks.Toggle(role);
        Assert.All(Enum.GetValues<Role>(), role => Assert.True(locks.Part(role)));
        locks = locks.Toggle(Role.Pad);
        Assert.False(locks.Part(Role.Pad));
        Assert.True(locks.Part(Role.CounterMelody));

        var bars = default(Locks);
        foreach (var kind in Song.Order) bars = bars.Toggle(kind, 9);
        Assert.All(Song.Order, kind => Assert.True(bars.Bar(kind, 9)));
        Assert.All(Song.Order, kind => Assert.False(bars.Bar(kind, 8)));
        Assert.Equal(0, bars.Parts);
    }

    [Fact]
    public void TheMixerHasAStripAndASoloForEachNewPart()
    {
        var mix = Catalog.FindStyle("Electronic").Mix;
        Assert.Equal(1, mix.Level(Role.Pad));
        var soloed = mix.With(Role.Pad, mix.Pad with { Solo = true });
        Assert.Equal(1, soloed.Level(Role.Pad));
        Assert.Equal(0, soloed.Level(Role.Melody));
        var muted = mix.With(Role.CounterMelody, mix.CounterMelody with { Mute = true });
        Assert.Equal(0, muted.Level(Role.CounterMelody));
        Assert.Equal(1, muted.Level(Role.Pad));
    }

    [Fact]
    public void LayersJoinInOrderOfIntensity()
    {
        var layers = LayerThresholds.Default;
        Assert.True(layers.Threshold(Role.Pad) < layers.Threshold(Role.Melody));
        Assert.True(layers.Threshold(Role.Melody) < layers.Threshold(Role.CounterMelody));
        Assert.True(layers.Threshold(Role.CounterMelody) < layers.Threshold(Role.Percussion));
    }

    [Fact]
    public void EveryStyleAndGenreSuppliesBothParts()
    {
        foreach (var style in Catalog.Styles)
        {
            Assert.True(style.Pad.Level > 0 && style.CounterMelody.Level > 0, style.Name);
            Assert.True(style.CounterMelody.Level <= style.Melody.Level, style.Name);
        }
        foreach (var genre in Catalog.Genres)
        {
            Assert.NotEmpty(genre.Voicings);
            Assert.NotEmpty(genre.Answers);
            Assert.InRange(genre.PadProgram, 0, 127);
            Assert.InRange(genre.CounterProgram, 0, 127);
        }
    }

    [Fact]
    public void ArrangerKeepsTheCounterMelodyInKey()
    {
        var song = Composer.Compose(5, "Pop");
        foreach (var remix in new[] { Remix.Simple, Remix.Complex, Remix.Sadder })
        {
            var arranged = Arranger.Arrange(song, new Mood(0.6f, 0.6f, -0.6f), remix).Song;
            Assert.All(arranged.A[Role.CounterMelody].Notes, n => Assert.True(Music.InScale(n.Pitch, arranged.Tonic, arranged.Mode)));
        }
    }
}
