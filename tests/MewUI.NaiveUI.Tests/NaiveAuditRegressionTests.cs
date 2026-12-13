using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Regression tests verifying lifecycle, overlay detachment, layout invalidation, and headless safety fixes
/// discovered during the repository-wide audit.
/// </summary>
public class NaiveAuditRegressionTests
{
    /// <summary>
    /// Verifies that <see cref="NaivePopover"/> detaches reusable custom <see cref="NaivePopover.PopoverContent"/>
    /// on close so reopening never throws or retains a stale visual parent.
    /// </summary>
    [Fact]
    public void NaivePopover_ReopenWithCustomContent_DetachesCleanly()
    {
        Window window = new();
        StackPanel customBody = new();
        NaivePopover popover = new(new NaiveButton("Open"), "Fallback")
        {
            PopoverContent = customBody,
        };

        popover.Open(window);
        Assert.True(popover.IsOpen);
        Assert.NotNull(customBody.Parent);

        popover.Close();
        Assert.False(popover.IsOpen);
        Assert.Null(customBody.Parent);

        // Reopen with the exact same custom element.
        popover.Open(window);
        Assert.True(popover.IsOpen);
        popover.Close();
        Assert.Null(customBody.Parent);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDropdownMenuList"/> measures safely in headless tests without a graphics backend.
    /// </summary>
    [Fact]
    public void NaiveDropdown_MeasureAndLifecycle_AreHeadlessSafe()
    {
        Window window = new();
        NaiveDropdown dropdown = new NaiveDropdown(new NaiveButton("Menu"))
            .AddOption("edit", "Edit Item", NaiveIconKind.Info)
            .AddDivider()
            .AddOption("delete", "Delete Item", NaiveIconKind.Close);

        dropdown.Open(window);
        Assert.True(dropdown.IsOpen);
        dropdown.Close();
        Assert.False(dropdown.IsOpen);

        NaiveDropdownMenuList menuList = new(dropdown.Options, _ => { });
        menuList.Measure(new Size(300.0, 300.0));
        Assert.True(menuList.DesiredSize.Width >= 148.0);
        Assert.Equal(34.0 * 2 + 9.0, menuList.DesiredSize.Height);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveTree"/> updates measured height when nodes are expanded, toggled, or collapsed.
    /// </summary>
    [Fact]
    public void NaiveTree_ExpandAndCollapse_InvalidateAndUpdateMeasure()
    {
        NaiveTree tree = new NaiveTree().SetNodes([
            new NaiveTreeNode(
                "root",
                "Root",
                [new NaiveTreeNode("c1", "Child 1"), new NaiveTreeNode("c2", "Child 2")]
            ),
        ]);

        tree.Measure(new Size(260.0, 400.0));
        double collapsedH = tree.DesiredSize.Height;

        tree.ExpandAll();
        tree.Measure(new Size(260.0, 400.0));
        double expandedH = tree.DesiredSize.Height;

        Assert.True(expandedH > collapsedH);
        Assert.Equal(28.0 * 3, expandedH);

        tree.CollapseAll();
        tree.Measure(new Size(260.0, 400.0));
        Assert.Equal(collapsedH, tree.DesiredSize.Height);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDataTable{TItem}"/> updates measured height when items or <see cref="NaiveDataTable{TItem}.TableSize"/> change.
    /// </summary>
    [Fact]
    public void NaiveDataTable_SetItemsAndTableSize_UpdateMeasure()
    {
        NaiveDataTable<string> table = new NaiveDataTable<string>()
            .AddColumn(new NaiveTableColumn<string>("name", "Name", s => s))
            .SetItems(["A", "B"]);

        table.Measure(new Size(400.0, 600.0));
        double hTwoMedium = table.DesiredSize.Height;

        table.SetItems(["A", "B", "C", "D"]);
        table.Measure(new Size(400.0, 600.0));
        double hFourMedium = table.DesiredSize.Height;
        Assert.True(hFourMedium > hTwoMedium);

        table.SetSize(NaiveSize.Small);
        table.Measure(new Size(400.0, 600.0));
        Assert.True(table.DesiredSize.Height < hFourMedium);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveMessageService"/> and <see cref="NaiveNotificationService"/> handle duplicate
    /// close calls and immediate window-close cleanup cleanly.
    /// </summary>
    [Fact]
    public void NaiveMessageAndNotification_DuplicateCloseAndImmediateClear_AreSafe()
    {
        Window window = new();
        NaiveMessageService msgService = NaiveMessage.GetService(window);
        NaiveMessageHandle msgHandle = msgService.Show(
            new NaiveMessageOptions { Content = "Hello", DurationMs = 0 }
        );
        Assert.Equal(1, msgService.ActiveCount);

        // Duplicate close must be a safe no-op.
        msgHandle.Close();
        msgHandle.Close();
        Assert.Equal(0, msgService.ActiveCount);

        msgService.Show(new NaiveMessageOptions { Content = "Pending", DurationMs = 0 });
        msgService.ClearAllImmediate();
        Assert.Equal(0, msgService.ActiveCount);

        NaiveNotificationService notifService = NaiveNotification.GetService(window);
        NaiveNotificationHandle notifHandle = notifService.Show(
            new NaiveNotificationOptions
            {
                Title = "Notice",
                Content = "Body",
                DurationMs = 0,
            }
        );
        Assert.Equal(1, notifService.ActiveCount);
        notifHandle.Close();
        notifHandle.Close();
        Assert.Equal(0, notifService.ActiveCount);

        notifService.Show(
            new NaiveNotificationOptions
            {
                Title = "Pending",
                Content = "Body",
                DurationMs = 0,
            }
        );
        notifService.ClearAllImmediate();
        Assert.Equal(0, notifService.ActiveCount);
    }
}
