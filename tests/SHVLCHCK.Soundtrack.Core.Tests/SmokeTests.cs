namespace SHVLCHCK.Soundtrack.Core.Tests;

public class SmokeTests
{
    [Fact]
    public void TestProjectRunsOnNet11() => Assert.Equal(11, Environment.Version.Major);
}
