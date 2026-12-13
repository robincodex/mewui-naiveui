using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Unit tests covering upgraded <see cref="NaiveAlert"/>, <see cref="NaiveBadge"/>, <see cref="NaivePopconfirm"/>,
/// and <see cref="NaiveProgress"/> controls along with new <see cref="NaiveMarquee"/>, <see cref="NaiveSkeleton"/>,
/// and <see cref="NaiveSplit"/> controls.
/// </summary>
public class NaiveFeedbackLayoutBatchTests
{
    /// <summary>
    /// Verifies that <see cref="NaiveAlert"/> respects <see cref="NaiveAlert.BeforeClose"/> guards, raises
    /// <see cref="NaiveAlert.Closed"/> and <see cref="NaiveAlert.AfterLeave"/>, and restores cleanly.
    /// </summary>
    [Fact]
    public void NaiveAlert_BeforeClose_And_Restore_WorkAsExpected()
    {
        NaiveAlert alert = new NaiveAlert("Title", "Body text", NaiveStatus.Warning)
            .Closable()
            .Bordered(false);
        alert.AnimateClose = false;

        int closedCount = 0;
        int afterLeaveCount = 0;
        alert.Closed += () => closedCount++;
        alert.AfterLeave += () => afterLeaveCount++;

        // Guard blocks dismissal.
        alert.BeforeClose = () => false;
        alert.Close();
        Assert.True(alert.IsVisible);
        Assert.Equal(0, closedCount);

        // Allow dismissal.
        alert.BeforeClose = () => true;
        alert.Close();
        Assert.False(alert.IsVisible);
        Assert.Equal(1, closedCount);
        Assert.Equal(1, afterLeaveCount);

        // Restore resets state.
        alert.Restore();
        Assert.True(alert.IsVisible);
        Assert.False(alert.IsBordered);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveAlert"/> supports custom <see cref="NaiveAlert.HeaderContent"/>,
    /// <see cref="NaiveAlert.IconContent"/>, and body content slots.
    /// </summary>
    [Fact]
    public void NaiveAlert_SupportsCustomHeaderIconAndContentSlots()
    {
        StackPanel customHeader = new();
        NaiveIcon customIcon = new(NaiveIconKind.Star, 18.0);
        StackPanel customBody = new();

        NaiveAlert alert = new NaiveAlert()
            .SetStatus(NaiveStatus.Info)
            .SetHeader(customHeader)
            .SetIcon(customIcon)
            .SetContent(customBody);

        Assert.Same(customHeader, alert.HeaderContent);
        Assert.Same(customIcon, alert.IconContent);
        Assert.Same(customBody, alert.AlertContent);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveBadge"/> handles text labels, max overflow, Show/ShowZero visibility,
    /// processing ripple flags, color overrides, and coordinate offsets.
    /// </summary>
    [Fact]
    public void NaiveBadge_HandlesTextOverflowVisibilityAndOffset()
    {
        NaiveBadge numeric = new NaiveBadge(0).SetShowZero(false);
        Assert.False(numeric.IsBadgeVisible());

        numeric.SetShowZero(true);
        Assert.True(numeric.IsBadgeVisible());
        Assert.Equal("0", numeric.FormatBadgeText());

        numeric.Value = 150;
        numeric.SetMax(99);
        Assert.Equal("99+", numeric.FormatBadgeText());

        numeric.SetShow(false);
        Assert.False(numeric.IsBadgeVisible());

        NaiveBadge textBadge = new NaiveBadge("New")
            .SetColor(Color.FromHex("#722ED1"))
            .SetProcessing(true)
            .SetOffset(-6.0, 4.0);
        Assert.True(textBadge.IsBadgeVisible());
        Assert.Equal("New", textBadge.FormatBadgeText());
        Assert.True(textBadge.Processing);
        Assert.Equal(Color.FromHex("#722ED1"), textBadge.ColorOverride);
        Assert.Equal(new Point(-6.0, 4.0), textBadge.Offset);
    }

    /// <summary>
    /// Verifies that <see cref="NaivePopconfirm"/> opens, closes, raises <see cref="NaivePopconfirm.ShowChanged"/>,
    /// and cleanly detaches reusable custom slots so reopening never fails.
    /// </summary>
    [Fact]
    public void NaivePopconfirm_OpenCloseAndReusableSlots_WorkCleanly()
    {
        Window window = new();
        NaiveIcon customIcon = new(NaiveIconKind.Star, 16.0);
        StackPanel customBody = new();
        StackPanel customAction = new();

        NaivePopconfirm popconfirm = new NaivePopconfirm(
            new NaiveButton("Trigger"),
            "Confirm action?"
        )
            .SetPlacement(NaivePopconfirmPlacement.Right)
            .SetIcon(customIcon)
            .SetContent(customBody)
            .SetAction(customAction)
            .SetPositiveText("Yes")
            .SetNegativeText(null);

        List<bool> states = [];
        popconfirm.ShowChanged += open => states.Add(open);

        popconfirm.Open(window);
        Assert.True(popconfirm.IsOpen);

        popconfirm.Close();
        Assert.False(popconfirm.IsOpen);
        Assert.Null(customIcon.Parent);
        Assert.Null(customBody.Parent);
        Assert.Null(customAction.Parent);

        // Reopen using the same custom slot elements.
        popconfirm.Toggle(window);
        Assert.True(popconfirm.IsOpen);
        popconfirm.Toggle(window);
        Assert.False(popconfirm.IsOpen);

        Assert.Equal([true, false, true, false], states);
        Assert.Equal(NaivePopconfirmPlacement.Right, popconfirm.Placement);
        Assert.Null(popconfirm.NegativeText);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveProgress"/> supports Dashboard and MultipleCircle modes, Processing shimmer,
    /// custom indicator formatters, and accurate clamping.
    /// </summary>
    [Fact]
    public void NaiveProgress_SupportsDashboardMultipleCircleProcessingAndFormatting()
    {
        NaiveProgress line = new NaiveProgress(125.0)
            .SetProcessing(true)
            .SetUnit(" pts")
            .SetBorderRadius(4.0, 2.0);
        Assert.Equal(100.0, line.Percentage);
        Assert.True(line.Processing);
        Assert.Equal("100 pts", line.FormatLabel(line.Percentage));
        Assert.Equal(4.0, line.BorderRadiusOverride);
        Assert.Equal(2.0, line.FillBorderRadiusOverride);

        line.SetFormatIndicator(p => $"{p:0}/100");
        Assert.Equal("100/100", line.FormatLabel(line.Percentage));

        line.SetShowIndicator(false);
        Assert.Equal(NaiveProgressIndicatorPlacement.None, line.IndicatorPlacement);
        Assert.False(line.ShowIndicator);

        NaiveProgress dashboard = new NaiveProgress(60.0)
            .SetType(NaiveProgressType.Dashboard)
            .SetGap(320.0, 15.0)
            .SetCircleMetrics(140.0, 8.0);
        Assert.Equal(NaiveProgressType.Dashboard, dashboard.ProgressType);
        Assert.Equal(295.0, dashboard.GapDegree);
        Assert.Equal(15.0, dashboard.GapOffsetDegree);
        dashboard.Measure(new Size(300.0, 300.0));
        Assert.Equal(new Size(140.0, 140.0), dashboard.DesiredSize);

        NaiveProgress multi = new NaiveProgress()
            .SetMultipleCircles([80.0, 55.0, 30.0])
            .SetCircleGap(6.0);
        Assert.Equal(NaiveProgressType.MultipleCircle, multi.ProgressType);
        Assert.Equal(3, multi.Percentages?.Count);
        Assert.Equal(6.0, multi.CircleGap);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveMarquee"/> advances scroll distance when active, freezes while paused,
    /// and resets cleanly.
    /// </summary>
    [Fact]
    public void NaiveMarquee_ScrollsPausesAndResets()
    {
        NaiveMarquee marquee = new NaiveMarquee()
            .SetSpeed(50.0)
            .SetDirection(NaiveMarqueeDirection.Right)
            .SetAutoFill(true)
            .SetItemGap(24.0)
            .Add(new StackPanel { Width = 120.0, Height = 24.0 });

        Assert.False(marquee.IsEffectivelyPaused);
        marquee.AdvanceBy(2.0);
        Assert.Equal(100.0, marquee.ScrollDistance, precision: 3);

        marquee.Pause();
        Assert.True(marquee.IsEffectivelyPaused);
        marquee.AdvanceBy(3.0);
        Assert.Equal(100.0, marquee.ScrollDistance, precision: 3);

        marquee.Resume();
        Assert.False(marquee.IsEffectivelyPaused);
        marquee.AdvanceBy(1.0);
        Assert.Equal(150.0, marquee.ScrollDistance, precision: 3);

        marquee.ResetScroll();
        Assert.Equal(0.0, marquee.ScrollDistance, precision: 3);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveSkeleton"/> resolves row heights, corner radii, and repeated layout metrics accurately.
    /// </summary>
    [Fact]
    public void NaiveSkeleton_ComputesGeometryAndRepeatMetrics()
    {
        NaiveSkeleton textSkeleton = new NaiveSkeleton()
            .SetText()
            .SetRepeat(3)
            .SetRowSpacing(10.0)
            .SetAnimated(false);
        Assert.Equal(16.0, textSkeleton.ResolveRowHeight());
        textSkeleton.Measure(new Size(300.0, 200.0));
        Assert.Equal(300.0, textSkeleton.DesiredSize.Width);
        Assert.Equal(16.0 * 3 + 10.0 * 2, textSkeleton.DesiredSize.Height);

        NaiveSkeleton sharp = new NaiveSkeleton().SetSharp();
        Assert.Equal(0.0, sharp.ResolveCornerRadius(20.0));

        NaiveSkeleton round = new NaiveSkeleton().SetRound();
        Assert.Equal(10.0, round.ResolveCornerRadius(20.0));

        NaiveSkeleton circle = new NaiveSkeleton().SetCircle().SetSize(44.0);
        circle.Measure(new Size(300.0, 200.0));
        Assert.Equal(new Size(44.0, 44.0), circle.DesiredSize);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveSplit"/> computes Ratio and Pixel pane bounds, clamps to Min/Max,
    /// and updates state via drag coordinates.
    /// </summary>
    [Fact]
    public void NaiveSplit_ComputesRatioPixelLayoutAndDragClamping()
    {
        StackPanel p1 = new();
        StackPanel p2 = new();
        NaiveSplit split = new NaiveSplit(p1, p2, NaiveSplitDirection.Horizontal)
            .SetRange(0.2, 0.8)
            .SetSize(0.5)
            .SetResizeTriggerSize(4.0);

        double? reported = null;
        int dragMoves = 0;
        split.SplitSizeChanged += v => reported = v;
        split.DragMove += _ => dragMoves++;

        split.Measure(new Size(404.0, 200.0));
        split.Arrange(new Rect(0.0, 0.0, 404.0, 200.0));

        // 404 - 4 = 400 available -> 200 each at 0.5 ratio.
        Assert.Equal(200.0, split.Pane1Bounds.Width, precision: 2);
        Assert.Equal(200.0, split.Pane2Bounds.Width, precision: 2);
        Assert.Equal(204.0, split.Pane2Bounds.X, precision: 2);

        // Drag far right should clamp at Max = 0.8.
        split.ApplyDragPosition(new Point(390.0, 50.0));
        Assert.Equal(0.8, split.Size, precision: 3);
        Assert.Equal(0.8, reported!.Value, precision: 3);
        Assert.Equal(1, dragMoves);

        // Pixel mode clamping.
        NaiveSplit pixelSplit = new NaiveSplit(
            new StackPanel(),
            new StackPanel(),
            NaiveSplitDirection.Vertical
        ).SetSizeUnit(NaiveSplitSizeUnit.Pixel, size: 120.0, min: 80.0, max: 200.0);

        Assert.Equal(120.0, pixelSplit.ComputePane1Length(403.0), precision: 2);
        pixelSplit.Size = 40.0;
        Assert.Equal(80.0, pixelSplit.Size, precision: 2);
        pixelSplit.Size = 999.0;
        Assert.Equal(200.0, pixelSplit.Size, precision: 2);
    }
}
