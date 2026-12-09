using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies feedback and overlay components (<see cref="NaiveAlert"/>, <see cref="NaiveProgress"/>, <see cref="NaiveMessage"/>, and <see cref="NaiveModal"/>).
/// </summary>
public sealed class NaiveFeedbackControlsTests
{
    /// <summary>
    /// Ensures <see cref="NaiveAlert"/> updates status, title, message, icon, and closable properties.
    /// </summary>
    [Fact]
    public void NaiveAlert_FluentConfiguration_UpdatesState()
    {
        NaiveAlert alert = new NaiveAlert()
            .SetStatus(NaiveStatus.Warning)
            .SetTitle("Attention")
            .SetMessage("Please check your configuration.")
            .WithIcon(true)
            .Closable();

        Assert.Equal(NaiveStatus.Warning, alert.Status);
        Assert.Equal("Attention", alert.Title);
        Assert.Equal("Please check your configuration.", alert.Message);
        Assert.True(alert.ShowIcon);
        Assert.True(alert.IsClosable);
    }

    /// <summary>
    /// Ensures <see cref="NaiveProgress"/> clamps percentage values into [0, 100] and configures type and placement.
    /// </summary>
    [Fact]
    public void NaiveProgress_ClampsPercentageAndConfiguresModes()
    {
        NaiveProgress progress = new NaiveProgress(145.0, NaiveStatus.Success)
            .SetType(NaiveProgressType.Circle)
            .SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside);

        Assert.Equal(100.0, progress.Percentage);
        Assert.Equal(NaiveProgressType.Circle, progress.ProgressType);
        Assert.Equal(NaiveStatus.Success, progress.Status);
        Assert.Equal(NaiveProgressIndicatorPlacement.Inside, progress.IndicatorPlacement);

        progress.SetPercentage(-25.0);
        Assert.Equal(0.0, progress.Percentage);
    }

    /// <summary>
    /// Ensures <see cref="NaiveMessage"/> mounts toasts into a window's <see cref="Aprillz.MewUI.Controls.OverlayLayer"/> and cleans up on close.
    /// </summary>
    [Fact]
    public void NaiveMessage_ShowAndClose_ManagesOverlayLifecycle()
    {
        Window window = new();
        NaiveMessageService service = NaiveMessage.GetService(window);

        NaiveMessageHandle handle = NaiveMessage.Success(
            window,
            "Saved successfully",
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
    /// Ensures <see cref="NaiveModal"/> overlay mode mounts into the owner window's <see cref="Aprillz.MewUI.Controls.OverlayLayer"/>.
    /// </summary>
    [Fact]
    public void NaiveModal_ShowOverlayAsync_MountsBackdropOverlay()
    {
        Window window = new();
        Task<bool> task = NaiveModal.ConfirmAsync(
            window,
            "Delete Item",
            "Are you sure you want to delete this item?",
            NaiveStatus.Error
        );

        Assert.False(task.IsCompleted);
        Assert.Equal(1, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaiveSpin"/> configures preset/custom diameters, descriptions, stroke overrides, and wrapped content.
    /// </summary>
    [Fact]
    public void NaiveSpin_ConfiguresStandaloneAndWrapperModes()
    {
        NaiveSpin standalone = new NaiveSpin()
            .SetSize(NaiveSize.Large)
            .SetDescription("Loading...")
            .SetStroke(Color.FromHex("#2080F0"))
            .SetStrokeWidth(4.0);

        Assert.True(standalone.Show);
        Assert.Equal(40.0, standalone.GetEffectiveDiameter());
        Assert.Equal("Loading...", standalone.Description);
        Assert.Equal(Color.FromHex("#2080F0"), standalone.StrokeColor);
        Assert.Equal(4.0, standalone.StrokeWidth);

        standalone.SetSize(56.0);
        Assert.Equal(56.0, standalone.GetEffectiveDiameter());

        NaiveCard card = new("Wrapped");
        NaiveSpin wrapper = new(card, show: false, description: "Syncing");
        Assert.Same(card, wrapper.SpinContent);
        Assert.False(wrapper.Show);

        standalone.Dispose();
        wrapper.Dispose();
    }
}
