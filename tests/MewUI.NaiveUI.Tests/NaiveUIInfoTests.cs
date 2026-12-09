using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies basic assembly metadata for the MewUI NaiveUI library.
/// </summary>
public sealed class NaiveUIInfoTests
{
    /// <summary>
    /// Ensures the library name constant matches the expected package identifier.
    /// </summary>
    [Fact]
    public void Name_MatchesExpectedPackageId()
    {
        Assert.Equal("MewUI.NaiveUI", NaiveUIInfo.Name);
    }
}
