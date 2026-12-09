using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies Phase 3 overlay controls (<see cref="NaiveNotification"/>, <see cref="NaiveDrawer"/>, <see cref="NaivePopover"/>, and <see cref="NaivePopconfirm"/>).
/// </summary>
public sealed class NaiveOverlayControlsTests
{
    /// <summary>
    /// Ensures <see cref="NaiveNotification"/> mounts corner cards in <see cref="Aprillz.MewUI.Controls.OverlayLayer"/> and cleans up on close.
    /// </summary>
    [Fact]
    public void NaiveNotification_ShowAndClose_ManagesOverlayLifecycle()
    {
        Window window = new();
        NaiveNotificationService service = NaiveNotification.GetService(window);

        NaiveNotificationHandle handle = NaiveNotification.Create(
            window,
            "Build Complete",
            "All targets compiled with zero warnings.",
            NaiveStatus.Success,
            meta: "Just now",
            durationMs: 0
        );

        Assert.Equal(1, service.ActiveCount);
        Assert.Equal(1, window.OverlayLayer.Count);

        handle.Close();
        Assert.True(handle.IsDismissed);
        Assert.Equal(0, service.ActiveCount);
        Assert.Equal(0, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaiveDrawer"/> opens inside the owner's <see cref="Aprillz.MewUI.Controls.OverlayLayer"/> and completes its task upon close.
    /// </summary>
    [Fact]
    public void NaiveDrawer_ShowAndClose_CompletesTaskAndRemovesOverlay()
    {
        Window window = new();
        NaiveDrawerHandle handle = NaiveDrawer.Show(
            window,
            new NaiveDrawerOptions
            {
                Title = "Settings",
                Placement = NaiveDrawerPlacement.Right,
                Size = 360.0,
                Content = new NaiveText("Drawer body"),
            }
        );

        Assert.False(handle.IsClosed);
        Assert.False(handle.ClosedTask.IsCompleted);
        Assert.Equal(1, window.OverlayLayer.Count);

        handle.Close();
        Assert.True(handle.IsClosed);
        Assert.True(handle.ClosedTask.IsCompleted);
        Assert.Equal(0, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaivePopover"/> and <see cref="NaivePopconfirm"/> open and close cleanly on an explicit window.
    /// </summary>
    [Fact]
    public void NaivePopoverAndPopconfirm_OpenAndClose_ManageOverlayCleanly()
    {
        Window window = new();

        NaivePopover popover = new(new NaiveButton("Info"), "Details tooltip");
        popover.Open(window);
        Assert.True(popover.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);

        popover.Close();
        Assert.False(popover.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);

        NaivePopconfirm confirm = new(new NaiveButton("Delete"), "Delete this record?");
        confirm.Open(window);
        Assert.True(confirm.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);

        confirm.Close();
        Assert.False(confirm.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);
    }
}
