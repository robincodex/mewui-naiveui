using Aprillz.MewUI;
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
        Assert.Equal(1.0, collapse.Items[0].AnimationProgress);
        Assert.Equal(0.0, collapse.Items[1].AnimationProgress);

        collapse.Toggle("second");

        Assert.False(collapse.Items[0].IsExpanded);
        Assert.True(collapse.Items[1].IsExpanded);
        Assert.Equal(0.0, collapse.Items[0].AnimationProgress);
        Assert.Equal(1.0, collapse.Items[1].AnimationProgress);
        Assert.Equal(["second"], collapse.ExpandedKeys);
    }

    /// <summary>
    /// Verifies <see cref="NaiveCollapse"/> programmatic expansion helpers, disabled guards, and event payloads.
    /// </summary>
    [Fact]
    public void NaiveCollapse_ProgrammaticControlsAndDisabledGuards()
    {
        List<string> changedSnapshots = [];
        NaiveCollapseItem disabledItem = new NaiveCollapseItem(
            "locked",
            "Locked Panel",
            new NaiveText("Secret")
        ).SetDisabled(true);

        NaiveCollapse collapse = new NaiveCollapse()
            .AddItem("a", "Panel A", new NaiveText("Body A"))
            .AddItem("b", "Panel B", new NaiveText("Body B"))
            .AddItem(disabledItem);

        collapse.ExpandedKeysChanged += keys => changedSnapshots.Add(string.Join(",", keys));

        collapse.ExpandAll();
        Assert.Equal(["a", "b"], collapse.ExpandedKeys);
        Assert.False(disabledItem.IsExpanded);

        collapse.Toggle("locked");
        Assert.False(disabledItem.IsExpanded);

        collapse.SetExpandedKeys("b");
        Assert.Equal(["b"], collapse.ExpandedKeys);

        collapse.CollapseAll();
        Assert.Empty(collapse.ExpandedKeys);
        Assert.Equal(["a,b", "b", ""], changedSnapshots);
    }

    /// <summary>
    /// Verifies <see cref="NaiveCollapse"/> inherits and overrides <see cref="NaiveCollapseArrowPlacement"/>,
    /// <see cref="NaiveCollapseTriggerAreas"/>, and <see cref="NaiveCollapseDisplayDirective"/> cleanly.
    /// </summary>
    [Fact]
    public void NaiveCollapse_ConfigurationInheritanceAndDisplayDirective()
    {
        NaiveCollapseItem itemA = new("a", "Alpha", new NaiveText("Content A"), isExpanded: false);
        NaiveCollapseItem itemB = new NaiveCollapseItem(
            "b",
            "Beta",
            new NaiveText("Content B"),
            isExpanded: false
        )
            .SetArrowPlacement(NaiveCollapseArrowPlacement.Left)
            .SetTriggerAreas(NaiveCollapseTriggerAreas.Arrow)
            .SetDisplayDirective(NaiveCollapseDisplayDirective.Show);

        NaiveCollapse collapse = new NaiveCollapse()
            .SetArrowPlacement(NaiveCollapseArrowPlacement.Right)
            .SetTriggerAreas(NaiveCollapseTriggerAreas.Main | NaiveCollapseTriggerAreas.Arrow)
            .SetDisplayDirective(NaiveCollapseDisplayDirective.If)
            .AddItem(itemA)
            .AddItem(itemB);

        // Item A inherits container settings, including DisplayDirective.If detaching collapsed body content.
        Assert.Equal(NaiveCollapseArrowPlacement.Right, itemA.EffectiveArrowPlacement);
        Assert.Equal(
            NaiveCollapseTriggerAreas.Main | NaiveCollapseTriggerAreas.Arrow,
            itemA.EffectiveTriggerAreas
        );
        Assert.False(itemA.IsBodyContentMounted);

        // Item B overrides container settings, keeping collapsed body mounted under DisplayDirective.Show.
        Assert.Equal(NaiveCollapseArrowPlacement.Left, itemB.EffectiveArrowPlacement);
        Assert.Equal(NaiveCollapseTriggerAreas.Arrow, itemB.EffectiveTriggerAreas);
        Assert.True(itemB.IsBodyContentMounted);

        // Expanding Item A mounts its content; collapsing detaches it again.
        collapse.Expand("a");
        Assert.True(itemA.IsBodyContentMounted);
        collapse.Collapse("a");
        Assert.False(itemA.IsBodyContentMounted);

        // Headless measurement must succeed without a registered graphics backend.
        collapse.Measure(new Size(480.0, 600.0));
        Assert.True(collapse.DesiredSize.Height > 0.0);

        Assert.True(collapse.RemoveItem("a"));
        Assert.Single(collapse.Items);
        collapse.ClearItems();
        Assert.Empty(collapse.Items);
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
