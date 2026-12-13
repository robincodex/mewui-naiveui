using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Unit tests covering <see cref="NaiveTooltip"/>, <see cref="NaivePopselect"/>, and directional arrow rendering on
/// <see cref="NaivePopover"/>, <see cref="NaiveTooltip"/>, <see cref="NaivePopconfirm"/>, and <see cref="NaivePopselect"/>.
/// </summary>
public sealed class NaiveTooltipPopselectArrowTests
{
    /// <summary>
    /// Verifies <see cref="NaiveTooltip"/> defaults, open/close events, arrow visibility, disabled guard, and reusable rich content detachment.
    /// </summary>
    [Fact]
    public void NaiveTooltip_DefaultsEventsArrowAndReusableContent_WorkCleanly()
    {
        Window window = new();
        TextBlock richBody = new() { Text = "Rich tooltip content" };
        NaiveTooltip tooltip = new(new NaiveButton("Hover me"), "Simple hint");

        Assert.Equal(NaivePopoverTrigger.Hover, tooltip.Trigger);
        Assert.Equal(NaivePopoverPlacement.Top, tooltip.Placement);
        Assert.True(tooltip.IsTooltipStyle);
        Assert.True(tooltip.ShowArrow);
        Assert.True(tooltip.KeepAliveOnHover);
        Assert.Equal(100, tooltip.Delay);
        Assert.Equal(100, tooltip.Duration);

        List<bool> transitions = [];
        tooltip.ShowChanged += transitions.Add;

        tooltip.SetContent(richBody).SetPlacement(NaivePopoverPlacement.Bottom);
        tooltip.Open(window);
        Assert.True(tooltip.IsOpen);
        Assert.Equal(NaivePopoverArrowSide.Top, tooltip.ActiveArrowSide);

        tooltip.Close();
        Assert.False(tooltip.IsOpen);
        Assert.Equal(NaivePopoverArrowSide.None, tooltip.ActiveArrowSide);

        // Reopening with the same custom TooltipContent must succeed without stale parent errors.
        tooltip.SetShowArrow(false);
        tooltip.Open(window);
        Assert.True(tooltip.IsOpen);
        Assert.Equal(NaivePopoverArrowSide.None, tooltip.ActiveArrowSide);

        // Disabling immediately closes and prevents reopening.
        tooltip.SetDisabled(true);
        Assert.False(tooltip.IsOpen);
        tooltip.Open(window);
        Assert.False(tooltip.IsOpen);

        Assert.Equal([true, false, true, false], transitions);
    }

    /// <summary>
    /// Verifies that all 12 <see cref="NaivePopoverPlacement"/> directions map to the expected arrow side facing the trigger.
    /// </summary>
    [Fact]
    public void NaiveOverlayAnchorHelper_GetArrowSideForPlacement_MapsAllTwelveDirections()
    {
        (NaivePopoverPlacement Placement, NaivePopoverArrowSide Expected)[] cases =
        [
            (NaivePopoverPlacement.Top, NaivePopoverArrowSide.Bottom),
            (NaivePopoverPlacement.TopStart, NaivePopoverArrowSide.Bottom),
            (NaivePopoverPlacement.TopEnd, NaivePopoverArrowSide.Bottom),
            (NaivePopoverPlacement.Bottom, NaivePopoverArrowSide.Top),
            (NaivePopoverPlacement.BottomStart, NaivePopoverArrowSide.Top),
            (NaivePopoverPlacement.BottomEnd, NaivePopoverArrowSide.Top),
            (NaivePopoverPlacement.Left, NaivePopoverArrowSide.Right),
            (NaivePopoverPlacement.LeftStart, NaivePopoverArrowSide.Right),
            (NaivePopoverPlacement.LeftEnd, NaivePopoverArrowSide.Right),
            (NaivePopoverPlacement.Right, NaivePopoverArrowSide.Left),
            (NaivePopoverPlacement.RightStart, NaivePopoverArrowSide.Left),
            (NaivePopoverPlacement.RightEnd, NaivePopoverArrowSide.Left),
        ];

        foreach ((NaivePopoverPlacement placement, NaivePopoverArrowSide expected) in cases)
        {
            Assert.Equal(expected, NaiveOverlayAnchorHelper.GetArrowSideForPlacement(placement));
        }
    }

    /// <summary>
    /// Verifies <see cref="NaivePopover"/> and <see cref="NaivePopconfirm"/> render directional arrows by default and honor <c>ShowArrow = false</c>.
    /// </summary>
    [Fact]
    public void NaivePopoverAndPopconfirm_ShowArrowToggle_ConfiguresSurfaceArrow()
    {
        Window window = new();

        NaivePopover popover = new NaivePopover(
            new NaiveButton("Info"),
            "Popover details"
        ).SetPlacement(NaivePopoverPlacement.Right);
        Assert.True(popover.ShowArrow);
        popover.Open(window);
        Assert.True(popover.IsOpen);
        Assert.Equal(
            NaiveOverlayAnchorHelper.GetArrowSideForPlacement(popover.ResolvedPlacement),
            popover.ActiveArrowSide
        );
        popover.Close();

        popover.SetShowArrow(false);
        popover.Open(window);
        Assert.Equal(NaivePopoverArrowSide.None, popover.ActiveArrowSide);
        popover.Close();

        NaivePopconfirm confirm = new NaivePopconfirm(
            new NaiveButton("Delete"),
            "Delete item?"
        ).SetPlacement(NaivePopconfirmPlacement.Bottom);
        Assert.True(confirm.ShowArrow);
        confirm.Open(window);
        Assert.True(confirm.IsOpen);
        Assert.NotEqual(NaivePopoverArrowSide.None, confirm.ActiveArrowSide);
        confirm.Close();

        confirm.SetShowArrow(false);
        confirm.Open(window);
        Assert.Equal(NaivePopoverArrowSide.None, confirm.ActiveArrowSide);
        confirm.Close();
    }

    /// <summary>
    /// Verifies <see cref="NaivePopselect"/> single-select, multiple-select, disabled options, and grouped option lookup.
    /// </summary>
    [Fact]
    public void NaivePopselect_SingleMultipleDisabledAndGroups_WorkCleanly()
    {
        Window window = new();
        NaiveSelectOption optA = new("Drive My Car", "song1");
        NaiveSelectOption optB = new("Norwegian Wood", "song2", Disabled: true);
        NaiveSelectOption optC = new("You Won't See Me", "song3");

        NaivePopselect popselect = new NaivePopselect(
            new NaiveButton("Select Song"),
            [optA, optB, optC]
        )
            .SetPlacement(NaivePopoverPlacement.BottomStart)
            .SetScrollable(true, 200.0);

        Assert.True(popselect.ShowArrow);
        Assert.Equal(NaivePopoverTrigger.Click, popselect.Trigger);

        string? lastSingleValue = null;
        int singleFireCount = 0;
        popselect.ValueChanged += (val, _) =>
        {
            lastSingleValue = val;
            singleFireCount++;
        };

        popselect.Open(window);
        Assert.True(popselect.IsOpen);
        Assert.Equal(NaivePopoverArrowSide.Top, popselect.ActiveArrowSide);

        // Disabled option must be ignored and keep popup open.
        popselect.SelectOption(optB);
        Assert.True(popselect.IsOpen);
        Assert.Null(popselect.Value);
        Assert.Equal(0, singleFireCount);

        // Selecting an enabled option in single mode updates Value and closes popup.
        popselect.SelectOption(optA);
        Assert.False(popselect.IsOpen);
        Assert.Equal("song1", popselect.Value);
        Assert.Equal("Drive My Car", popselect.SelectedOption?.Label);
        Assert.Equal("song1", lastSingleValue);
        Assert.Equal(1, singleFireCount);

        // Multiple mode toggles values while keeping popup open.
        List<IReadOnlyList<string>> multiSnapshots = [];
        popselect.SetMultiple(true);
        popselect.SelectedValuesChanged += vals => multiSnapshots.Add(vals);
        popselect.Open(window);

        popselect.SelectOption(optA);
        popselect.SelectOption(optC);
        popselect.SelectOption(optA);
        Assert.True(popselect.IsOpen);
        Assert.Equal(["song3"], popselect.SelectedValues);
        Assert.Equal(3, multiSnapshots.Count);
        popselect.Close();

        // Grouped options lookup.
        popselect.SetGroups([
            new NaiveSelectGroupOption(
                "Beatles",
                [new NaiveSelectOption("Let It Be", "let-it-be")]
            ),
        ]);
        popselect.SetMultiple(false).SetValue("let-it-be");
        Assert.Equal("Let It Be", popselect.SelectedOption?.Label);
    }

    /// <summary>
    /// Verifies <see cref="NaivePopselect"/> reusable <c>#header</c>, <c>#action</c>, <c>#empty</c> slots, and <see cref="NaivePopselect.RenderLabel"/> reopen cleanly.
    /// </summary>
    [Fact]
    public void NaivePopselect_SlotsAndRenderLabel_DetachAndReopenCleanly()
    {
        Window window = new();
        TextBlock header = new() { Text = "Quick Picker" };
        TextBlock action = new() { Text = "Manage items" };
        TextBlock empty = new() { Text = "Nothing here" };

        NaivePopselect popselect = new NaivePopselect(new NaiveButton("Slots"))
            .SetHeader(header)
            .SetAction(action)
            .SetEmpty(empty)
            .SetSize(NaiveSize.Small);

        // Open and reopen in empty mode with custom #header / #empty / #action slots.
        popselect.Open(window);
        Assert.True(popselect.IsOpen);
        popselect.Close();
        Assert.False(popselect.IsOpen);

        popselect.Open(window);
        Assert.True(popselect.IsOpen);
        popselect.Close();

        // Switch to custom RenderLabel mode and reopen twice.
        popselect
            .SetOptions([new NaiveSelectOption("Alpha", "a"), new NaiveSelectOption("Beta", "b")])
            .SetRenderLabel(opt => new TextBlock { Text = $"* {opt.Label}" });

        popselect.Open(window);
        Assert.True(popselect.IsOpen);
        popselect.Close();

        popselect.SetShowArrow(false);
        popselect.Open(window);
        Assert.True(popselect.IsOpen);
        Assert.Equal(NaivePopoverArrowSide.None, popselect.ActiveArrowSide);
        popselect.Close();
    }
}
