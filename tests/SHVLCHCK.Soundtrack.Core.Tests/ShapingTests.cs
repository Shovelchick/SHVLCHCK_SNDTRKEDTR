// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class ShapingTests
{
    private static List<Note> Notes(Song song, Role role) => [.. song.A[role].Notes];

    [Fact]
    public void NeutralSettingsLeaveTheSongAlone()
    {
        var song = Composer.Compose(3);
        var arranged = Arranger.Arrange(song);
        Assert.Same(song, arranged.Song);
        Assert.Equal((1.0, 16_000f), (arranged.TempoScale, arranged.Cutoff));
    }

    [Fact]
    public void EveryMoodAndRemixStaysInKeyAndInside()
    {
        float[] values = [-1, 0, 1];
        foreach (var genre in Catalog.Genres)
            foreach (var energy in values)
                foreach (var tension in values)
                    foreach (var brightness in values)
                        for (var remix = 0; remix < 16; remix++)
                        {
                            var song = Arranger.Arrange(Composer.Compose(11, genre),
                                new Mood(energy, tension, brightness), (Remix)remix).Song;
                            foreach (var kind in Enum.GetValues<SectionKind>())
                                foreach (var track in song[kind].Tracks)
                                    foreach (var note in track.Notes)
                                    {
                                        Assert.InRange(note.Start + note.Length, 1, song[kind].LengthTicks);
                                        Assert.InRange(note.Velocity, 1, 127);
                                        if (track.Role is not (Role.Drums or Role.Percussion))
                                            Assert.True(Music.InScale(note.Pitch, song.Tonic, song.Mode));
                                    }
                        }
    }

    [Fact]
    public void SimpleHasFewerNotesAndComplexMore()
    {
        var song = Composer.Compose(3);
        int Count(Remix remix) => Enum.GetValues<Role>()
            .Sum(role => Notes(Arranger.Arrange(song, remix: remix).Song, role).Count);
        Assert.True(Count(Remix.Simple) < Count(Remix.None) * 0.8);
        Assert.True(Count(Remix.Complex) > Count(Remix.None) * 1.2);
    }

    [Fact]
    public void SadderIsMinorSlowerLowerAndDuller()
    {
        var song = Enumerable.Range(0, 100).Select(i => Composer.Compose((ulong)i)).First(s => s.Mode == Mode.Major);
        var sad = Arranger.Arrange(song, remix: Remix.Sadder);
        Assert.Equal(Mode.Minor, sad.Song.Mode);
        Assert.InRange(sad.TempoScale, 0.8, 0.9);
        Assert.True(sad.Cutoff < 16_000);
        Assert.True(Notes(sad.Song, Role.Melody).Average(n => n.Pitch) < Notes(song, Role.Melody).Average(n => n.Pitch) - 10);
        Assert.Equal(Mode.Major, song.Mode);
    }

    [Fact]
    public void RegeneratingKeepsLockedPartsAndBars()
    {
        var song = Composer.Compose(3);
        var locks = new Locks().Toggle(Role.Bass).Toggle(SectionKind.A, 2);
        var next = Composer.Regenerate(song, 99, locks);

        Assert.Equal(song.A.Chords, next.A.Chords);
        Assert.Equal(Notes(song, Role.Bass), Notes(next, Role.Bass));
        Assert.NotEqual(Notes(song, Role.Melody), Notes(next, Role.Melody));
        static IEnumerable<Note> Bar(Song s, int bar) => s.A[Role.Melody].Notes.Where(n => n.Start / Music.TicksPerBar == bar);
        Assert.Equal(Bar(song, 2), Bar(next, 2));
        Assert.Equal(99UL, next.Seed);
    }
}
