using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies data display and extra NaiveUI controls (<see cref="NaiveStatistic"/>, <see cref="NaiveTimeline"/>, <see cref="NaiveBadge"/>, <see cref="NaiveCollapse"/>, and <see cref="NaiveResult"/>).
/// </summary>
public sealed class NaiveDataDisplayControlsTests
{
    /// <summary>
    /// Ensures <see cref="NaiveStatistic"/> configures label, value, prefix, suffix, and status cleanly.
    /// </summary>
    [Fact]
    public void NaiveStatistic_ConfiguresDisplayFields()
    {
        NaiveStatistic stat = new NaiveStatistic("Active Users", "1,234,567")
            .SetPrefix("+")
            .SetSuffix("/ day")
            .SetStatus(NaiveStatus.Success);

        Assert.Equal("Active Users", stat.Label);
        Assert.Equal("1,234,567", stat.Value);
        Assert.Equal("+", stat.Prefix);
        Assert.Equal("/ day", stat.Suffix);
        Assert.Equal(NaiveStatus.Success, stat.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTimeline"/> appends semantic items in chronological order.
    /// </summary>
    [Fact]
    public void NaiveTimeline_AppendsItems()
    {
        NaiveTimeline timeline = new NaiveTimeline()
            .AddItem("Created", "Initial repo setup", "09:00", NaiveStatus.Info)
            .AddItem("Released", "v1.0 published", "12:00", NaiveStatus.Success);

        Assert.Equal(2, timeline.Items.Count);
        Assert.Equal(NaiveStatus.Success, timeline.Items[1].Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveBadge"/> formats numeric counts and overflow ceilings accurately.
    /// </summary>
    [Fact]
    public void NaiveBadge_FormatsValueAndOverflow()
    {
        NaiveBadge badge = new NaiveBadge(150).SetMax(99);
        Assert.Equal("99+", badge.FormatBadgeText());

        badge.Value = 42;
        Assert.Equal("42", badge.FormatBadgeText());
    }

    /// <summary>
    /// Ensures <see cref="NaiveCollapse"/> enforces single-open accordion mode when enabled.
    /// </summary>
    [Fact]
    public void NaiveCollapse_AccordionCollapsesSiblings()
    {
        NaiveCollapse collapse = new NaiveCollapse()
            .Accordion()
            .AddItem("first", "Section 1", new NaiveText("Body 1"), isExpanded: true)
            .AddItem("second", "Section 2", new NaiveText("Body 2"), isExpanded: false);

        Assert.True(collapse.Items[0].IsExpanded);
        Assert.False(collapse.Items[1].IsExpanded);

        collapse.Toggle("second");

        Assert.False(collapse.Items[0].IsExpanded);
        Assert.True(collapse.Items[1].IsExpanded);
    }

    /// <summary>
    /// Ensures <see cref="NaiveResult"/> configures HTTP and semantic status presets cleanly.
    /// </summary>
    [Fact]
    public void NaiveResult_ConfiguresStatusAndFooter()
    {
        NaiveButton retryBtn = new NaiveButton("Go Home").Type(NaiveButtonType.Primary);
        NaiveResult result = new NaiveResult(
            NaiveResultStatus.Http404,
            "404 Not Found",
            "The requested page does not exist."
        ).SetFooter(retryBtn);

        Assert.Equal(NaiveResultStatus.Http404, result.Status);
        Assert.Equal("404 Not Found", result.Title);
        Assert.Same(retryBtn, result.Footer);
    }
}
