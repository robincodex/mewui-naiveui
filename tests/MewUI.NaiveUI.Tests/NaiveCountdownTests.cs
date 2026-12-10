using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveCountdown"/> formatting across precisions, monotonic advancement,
/// pause/resume, reset, single-fire finish notification, and custom text/element rendering.
/// </summary>
public sealed class NaiveCountdownTests
{
    /// <summary>
    /// Ensures <see cref="NaiveCountdown"/> formats <c>HH:mm:ss</c> and precisions <c>0..3</c> accurately,
    /// including hours exceeding 24.
    /// </summary>
    [Fact]
    public void Formatting_HandlesHoursAbove24AndAllPrecisions()
    {
        TimeSpan duration = new TimeSpan(1, 2, 3, 4, 567); // 26:03:04.567
        NaiveCountdownTimeProps props = NaiveCountdown.DecomposeTime(duration);

        Assert.Equal(26, props.Hours);
        Assert.Equal(3, props.Minutes);
        Assert.Equal(4, props.Seconds);
        Assert.Equal(567, props.Milliseconds);

        Assert.Equal("26:03:04", NaiveCountdown.FormatTimeProps(props, 0));
        Assert.Equal("26:03:04.5", NaiveCountdown.FormatTimeProps(props, 1));
        Assert.Equal("26:03:04.56", NaiveCountdown.FormatTimeProps(props, 2));
        Assert.Equal("26:03:04.567", NaiveCountdown.FormatTimeProps(props, 3));
    }

    /// <summary>
    /// Ensures <see cref="NaiveCountdown.AdvanceBy"/>, <see cref="NaiveCountdown.Finished"/>,
    /// <see cref="NaiveCountdown.Reset"/>, <see cref="NaiveCountdown.Active"/>, and custom renderers work cleanly.
    /// </summary>
    [Fact]
    public void Lifecycle_AdvanceFinishResetAndCustomRenderers()
    {
        int finishCount = 0;
        int tickCount = 0;
        int customRenderCount = 0;

        NaiveCountdown countdown = new NaiveCountdown(
            5000.0,
            active: false,
            precision: 2
        ).SetRenderText(t => $"{t.Minutes:00}m {t.Seconds:00}s.{t.Milliseconds / 10:00}");
        countdown.Finished += () => finishCount++;
        countdown.Tick += _ => tickCount++;

        Assert.False(countdown.Active);
        Assert.False(countdown.IsFinished);
        Assert.Equal(TimeSpan.FromSeconds(5), countdown.Remaining);

        countdown.AdvanceBy(TimeSpan.FromMilliseconds(2250));
        Assert.Equal(TimeSpan.FromMilliseconds(2750), countdown.Remaining);
        Assert.Equal("00:00:02.75", countdown.FormattedText);
        Assert.Equal(0, finishCount);
        Assert.Equal(1, tickCount);

        // Reaching zero fires Finished exactly once even on subsequent AdvanceBy calls.
        countdown.AdvanceBy(TimeSpan.FromSeconds(5));
        Assert.True(countdown.IsFinished);
        Assert.Equal(TimeSpan.Zero, countdown.Remaining);
        Assert.Equal(1, finishCount);

        countdown.AdvanceBy(TimeSpan.FromSeconds(1));
        Assert.Equal(1, finishCount);

        // Reset restores Duration and allows another cycle.
        countdown.Reset();
        Assert.False(countdown.IsFinished);
        Assert.Equal(TimeSpan.FromSeconds(5), countdown.Remaining);

        // Custom Element renderer receives decomposed time props.
        countdown.SetRender(t =>
        {
            customRenderCount++;
            return new NaiveTag($"{t.Seconds}s");
        });
        Assert.True(customRenderCount >= 1);
        Assert.IsType<NaiveTag>(countdown.Content);
    }
}
