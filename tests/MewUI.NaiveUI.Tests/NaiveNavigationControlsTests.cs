using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies Phase 2 navigation controls (<see cref="NaiveBreadcrumb"/>, <see cref="NaiveTabs"/>, <see cref="NaiveSteps"/>, <see cref="NaivePagination"/>, and <see cref="NaiveMenu"/>).
/// </summary>
public sealed class NaiveNavigationControlsTests
{
    /// <summary>
    /// Ensures <see cref="NaiveBreadcrumb"/> manages items and custom separators cleanly.
    /// </summary>
    [Fact]
    public void NaiveBreadcrumb_AddsItemsAndSeparator()
    {
        NaiveBreadcrumb bc = new NaiveBreadcrumb()
            .SetSeparator(">")
            .AddItem("Home", NaiveIconKind.User)
            .AddItem("Components")
            .AddItem("Breadcrumb");

        Assert.Equal(">", bc.Separator);
        Assert.Equal(3, bc.Items.Count);
        Assert.Equal("Breadcrumb", bc.Items[2].Label);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTabs"/> handles tab addition, selection, disabled guards, and removal cleanly.
    /// </summary>
    [Fact]
    public void NaiveTabs_SelectsAndRemovesPanes()
    {
        NaiveText contentA = new("Pane A");
        NaiveText contentB = new("Pane B");

        NaiveTabs tabs = new NaiveTabs()
            .SetType(NaiveTabType.Card)
            .Closable()
            .AddTab("a", "Tab A", contentA)
            .AddTab("b", "Tab B", contentB)
            .AddTab("c", "Disabled", null, disabled: true);

        Assert.Equal(0, tabs.SelectedIndex);
        Assert.Equal("a", tabs.SelectedPane?.Key);

        tabs.SelectIndex(2);
        Assert.Equal(0, tabs.SelectedIndex);

        tabs.SelectIndex(1);
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Equal("b", tabs.SelectedPane?.Key);

        Assert.True(tabs.RemoveTab("b"));
        Assert.Equal(2, tabs.Panes.Count);
        Assert.Equal(1, tabs.SelectedIndex);
    }

    /// <summary>
    /// Ensures <see cref="NaiveSteps"/> resolves Finish, Process, Error, and Wait step states accurately.
    /// </summary>
    [Fact]
    public void NaiveSteps_ResolvesStepStatusesByIndex()
    {
        NaiveSteps steps = new NaiveSteps()
            .AddStep("Create")
            .AddStep("Verify")
            .AddStep("Deploy")
            .SetCurrent(2, NaiveStepStatus.Error);

        Assert.Equal(NaiveStepStatus.Finish, steps.ResolveStepStatus(0));
        Assert.Equal(NaiveStepStatus.Error, steps.ResolveStepStatus(1));
        Assert.Equal(NaiveStepStatus.Wait, steps.ResolveStepStatus(2));
    }

    /// <summary>
    /// Ensures <see cref="NaivePagination"/> builds smart ellipsis tokens for large page counts and clamps bounds.
    /// </summary>
    [Fact]
    public void NaivePagination_BuildsEllipsisTokensAndClampsPages()
    {
        IReadOnlyList<int> small = NaivePagination.BuildPageTokens(2, 5);
        Assert.Equal([1, 2, 3, 4, 5], small);

        IReadOnlyList<int> middle = NaivePagination.BuildPageTokens(10, 20);
        Assert.Equal([1, 0, 9, 10, 11, 0, 20], middle);

        NaivePagination pager = new(1, 10);
        int notified = 0;
        pager.PageChanged += p => notified = p;
        pager.Page = 99;

        Assert.Equal(10, pager.Page);
        Assert.Equal(10, notified);
    }

    /// <summary>
    /// Ensures <see cref="NaiveMenu"/> manages options, submenu expansion toggles, and selection state.
    /// </summary>
    [Fact]
    public void NaiveMenu_ManagesSubmenuExpansionAndSelection()
    {
        NaiveMenu menu = new NaiveMenu()
            .AddOption(new NaiveMenuOption("home", "Home", NaiveIconKind.User))
            .AddOption(
                new NaiveMenuOption(
                    "group",
                    "Navigation",
                    NaiveIconKind.ChevronRight,
                    children: [new NaiveMenuOption("tabs", "Tabs")]
                )
            )
            .Expand("group");

        Assert.True(menu.IsExpanded("group"));
        menu.ToggleExpanded("group");
        Assert.False(menu.IsExpanded("group"));

        menu.SelectedKey = "tabs";
        Assert.Equal("tabs", menu.SelectedKey);
    }

    /// <summary>
    /// Verifies <see cref="NaiveMenu"/> accordion mode, <see cref="NaiveMenu.ShowOption"/>, groups, dividers, and horizontal mode sizing.
    /// </summary>
    [Fact]
    public void NaiveMenu_SupportsAccordionShowOptionGroupsAndHorizontalMode()
    {
        NaiveMenu menu = new NaiveMenu()
            .SetAccordion(true)
            .SetOptions([
                NaiveMenuOption.Group("sec", "SECTION", [new NaiveMenuOption("a", "Alpha")]),
                NaiveMenuOption.Divider("div1"),
                new NaiveMenuOption(
                    "sub1",
                    "Submenu 1",
                    children: [new NaiveMenuOption("s1a", "Item 1A")]
                ),
                new NaiveMenuOption(
                    "sub2",
                    "Submenu 2",
                    children: [new NaiveMenuOption("s2a", "Item 2A")]
                ),
            ])
            .Expand("sub1");

        Assert.True(menu.IsExpanded("sub1"));
        Assert.False(menu.IsExpanded("sub2"));

        // ShowOption reveals deep child and accordion collapses sibling sub1.
        Assert.True(menu.ShowOption("s2a"));
        Assert.False(menu.IsExpanded("sub1"));
        Assert.True(menu.IsExpanded("sub2"));

        menu.Mode = NaiveMenuMode.Horizontal;
        menu.Measure(new Size(600.0, 200.0));
        Assert.True(menu.DesiredSize.Height > 0.0 && menu.DesiredSize.Height < 80.0);
    }

    /// <summary>
    /// Verifies <see cref="NaiveTabs"/> BeforeLeave guard, SelectKey, Bar style, Placement, Addable, and Prefix/Suffix slots.
    /// </summary>
    [Fact]
    public void NaiveTabs_SupportsBeforeLeavePlacementBarAndAddable()
    {
        NaiveTabs tabs = new NaiveTabs()
            .SetType(NaiveTabType.Bar)
            .SetPlacement(NaiveTabPlacement.Left)
            .SetJustifyContent(NaiveTabJustify.SpaceEvenly)
            .Addable(true)
            .SetSlots(
                prefix: new Aprillz.MewUI.Controls.StackPanel { Width = 20.0, Height = 20.0 },
                suffix: new Aprillz.MewUI.Controls.StackPanel { Width = 20.0, Height = 20.0 }
            )
            .AddTab("one", "One", new Aprillz.MewUI.Controls.StackPanel { Height = 40.0 })
            .AddTab("two", "Two", new Aprillz.MewUI.Controls.StackPanel { Height = 40.0 });

        tabs.BeforeLeave = (next, _) => next != "two";
        Assert.False(tabs.SelectKey("two"));
        Assert.Equal("one", tabs.SelectedKey);

        tabs.BeforeLeave = null;
        Assert.True(tabs.SelectKey("two"));
        Assert.Equal("two", tabs.SelectedKey);
        Assert.True(tabs.IsAddable);
        Assert.Equal(NaiveTabPlacement.Left, tabs.Placement);

        tabs.Placement = NaiveTabPlacement.Bottom;
        tabs.Measure(new Size(500.0, 200.0));
        Assert.True(tabs.DesiredSize.Height > 0.0);
    }
}
