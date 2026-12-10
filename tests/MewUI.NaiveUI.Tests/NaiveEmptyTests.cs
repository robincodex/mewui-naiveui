using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveEmpty"/> sizing tiers, visibility flags, icon/description/extra slots, and headless layout measurement.
/// </summary>
public sealed class NaiveEmptyTests
{
    /// <summary>
    /// Ensures default description, four size tiers, visibility toggles, and custom slots configure cleanly without throwing in headless tests.
    /// </summary>
    [Fact]
    public void NaiveEmpty_DefaultsSizesVisibilityAndSlots()
    {
        NaiveEmpty empty = new();
        Assert.Equal("No Data", empty.Description);
        Assert.True(empty.ShowIcon);
        Assert.True(empty.ShowDescription);
        Assert.Equal(NaiveEmptySize.Medium, empty.EmptySize);
        Assert.Equal(40.0, empty.ResolveIconSize());
        Assert.Equal(14.0, empty.ResolveFontSize());

        empty.SetSize(NaiveEmptySize.Small);
        Assert.Equal(34.0, empty.ResolveIconSize());

        empty.SetSize(NaiveEmptySize.Large);
        Assert.Equal(46.0, empty.ResolveIconSize());
        Assert.Equal(15.0, empty.ResolveFontSize());

        empty.SetSize(NaiveEmptySize.Huge);
        Assert.Equal(52.0, empty.ResolveIconSize());
        Assert.Equal(16.0, empty.ResolveFontSize());

        NaiveButton retry = new("Refresh");
        NaiveText customDesc = new("Nothing matched your filter.");
        NaiveIcon customIcon = new(NaiveIconKind.Search, 44.0);

        empty
            .SetDescription("Custom fallback")
            .SetIcon(customIcon)
            .SetDescription(customDesc)
            .SetExtra(retry)
            .WithIcon(true)
            .WithDescription(true);

        Assert.Same(customIcon, empty.IconContent);
        Assert.Same(customDesc, empty.DescriptionContent);
        Assert.Same(retry, empty.ExtraContent);

        // Hiding description and extra measures the pure vector icon cleanly without a graphics backend.
        empty.WithDescription(false).SetExtra(null).SetIcon((Element?)null);
        Assert.False(empty.ShowDescription);
        empty.Measure(new Size(320.0, 240.0));
        Assert.Equal(52.0, empty.DesiredSize.Width);
        Assert.Equal(52.0, empty.DesiredSize.Height);

        empty.WithIcon(false);
        Assert.False(empty.ShowIcon);
    }
}
