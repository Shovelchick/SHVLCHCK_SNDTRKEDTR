// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Security.Cryptography;
using System.Text;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class ComposerTests
{
    private static string Describe(Song song) => string.Join(';',
        new[] { song.Intro, song.A, song.B, song.Outro }.SelectMany(s => s.Tracks).SelectMany(t =>
            t.Notes.Select(n => $"{t.Role},{n.Start},{n.Length},{n.Pitch},{n.Velocity}")))
        + $"|{song.Tonic},{song.Mode},{song.Bpm}";

    private static IEnumerable<Song> ManySongs() => Enumerable.Range(0, 500).Select(i => Composer.Compose((ulong)i));

    [Fact]
    public void SameSeedGivesTheSameNotes() =>
        Assert.Equal(Describe(Composer.Compose(42)), Describe(Composer.Compose(42)));

    [Fact]
    public void DifferentSeedsGiveDifferentSongs() =>
        Assert.Equal(500, ManySongs().Select(Describe).Distinct().Count());

    // If this fails, old seeds now sound different: raise Composer.Version and update the hash.
    [Fact]
    public void Version2OutputHasNotChanged()
    {
        var all = string.Join('\n', new ulong[] { 1, 2, 3, 1234 }.Select(s => Describe(Composer.Compose(s))));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all)))[..16];
        Assert.Equal("358BDAD86164AAF3", hash);
    }

    [Fact]
    public void PitchedNotesStayInKeyAndEveryNoteFitsItsSection()
    {
        foreach (var song in ManySongs())
            foreach (var section in new[] { song.Intro, song.A, song.B, song.Outro })
                foreach (var track in section.Tracks)
                {
                    Assert.NotEmpty(track.Notes);
                    foreach (var note in track.Notes)
                    {
                        Assert.InRange(note.Start, 0, section.LengthTicks - 1);
                        Assert.InRange(note.Start + note.Length, note.Start + 1, section.LengthTicks);
                        Assert.InRange(note.Pitch, 24, 108);
                        if (track.Role is not (Role.Drums or Role.Percussion))
                            Assert.True(Music.InScale(note.Pitch, song.Tonic, song.Mode));
                    }
                }
    }

    [Fact]
    public void SectionsHaveTheirLengthsAndBDiffersFromA()
    {
        var song = Composer.Compose(7);
        Assert.Equal((2, 8, 8, 2), (song.Intro.Bars, song.A.Bars, song.B.Bars, song.Outro.Bars));
        Assert.All(ManySongs(), s => Assert.NotEqual(s.A.Chords, s.B.Chords));
    }
}
