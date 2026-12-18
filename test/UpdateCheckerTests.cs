using Chronology.Services;
using Xunit;

namespace Chronology.Tests;

public class UpdateCheckerTests
{
    [Theory]
    [InlineData("v1.2.3"      , "1.2.3")]
    [InlineData("1.2.3"       , "1.2.3")]
    [InlineData("V1.2"        , "1.2.0")]
    [InlineData("v2"          , "2.0.0")]
    [InlineData("v1.2.3-beta" , "1.2.3")]
    [InlineData("v1.2.3+build", "1.2.3")]
    public void TryParseTag_ValidTag_ParsesNormalizedVersion(string tag, string expected)
    {
        Assert.True(UpdateChecker.TryParseTag(tag, out var version));
        Assert.Equal(Version.Parse(expected), version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("v1.x")]
    public void TryParseTag_InvalidTag_ReturnsFalse(string? tag)
    {
        Assert.False(UpdateChecker.TryParseTag(tag, out _));
    }

    [Fact]
    public void CurrentVersion_HasThreeComponents()
    {
        Assert.Equal(-1, UpdateChecker.CurrentVersion.Revision);
    }
}
