using System.Security.Cryptography;
using System.Text;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class AdventureComposerTests
{
    private static string Describe(Song song) => string.Join(';',
        new[] { song.Intro, song.Loop }.SelectMany(s => s.Tracks).SelectMany(t =>
            t.Notes.Select(n => $"{t.Role},{n.Start},{n.Length},{n.Pitch},{n.Velocity}")))
        + $"|{song.Tonic},{song.Mode},{song.Bpm}";

    private static IEnumerable<Song> ManySongs() => Enumerable.Range(0, 500).Select(i => AdventureComposer.Compose((ulong)i));

    [Fact]
    public void SameSeedGivesTheSameNotes() =>
        Assert.Equal(Describe(AdventureComposer.Compose(42)), Describe(AdventureComposer.Compose(42)));

    [Fact]
    public void DifferentSeedsGiveDifferentSongs() =>
        Assert.Equal(500, ManySongs().Select(Describe).Distinct().Count());

    // If this fails, old seeds now sound different: raise AdventureComposer.Version and update the hash.
    [Fact]
    public void Version1OutputHasNotChanged()
    {
        var all = string.Join('\n', new ulong[] { 1, 2, 3, 1234 }.Select(s => Describe(AdventureComposer.Compose(s))));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all)))[..16];
        Assert.Equal("A6BA3C7ECCA1CC29", hash);
    }

    [Fact]
    public void PitchedNotesStayInKeyAndEveryNoteFitsItsSection()
    {
        foreach (var song in ManySongs())
            foreach (var section in new[] { song.Intro, song.Loop })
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
    public void IntroIsTwoBarsAndLoopIsEight()
    {
        var song = AdventureComposer.Compose(7);
        Assert.Equal((2, 8), (song.Intro.Bars, song.Loop.Bars));
    }
}
