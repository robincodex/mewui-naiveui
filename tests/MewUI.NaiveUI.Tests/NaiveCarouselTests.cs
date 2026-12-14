using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Unit tests covering <see cref="NaiveCarousel"/> navigation, looping, multi-slide layout, effects, and custom slots.
/// </summary>
public sealed class NaiveCarouselTests
{
    /// <summary>
    /// Verifies <see cref="NaiveCarousel"/> defaults, <c>Next</c>/<c>Prev</c>/<c>To</c> navigation, loop wrapping,
    /// non-loop boundary clamping, and <see cref="NaiveCarousel.CurrentIndexChanged"/> notifications.
    /// </summary>
    [Fact]
    public void NaiveCarousel_NavigationLoopAndNonLoop_RaisesCurrentIndexChanged()
    {
        NaiveCarousel carousel = new([new Border(), new Border(), new Border(), new Border()]);

        Assert.Equal(4, carousel.Slides.Count);
        Assert.Equal(0, carousel.CurrentIndex);
        Assert.Equal(NaiveCarouselEffect.Slide, carousel.Effect);
        Assert.Equal(NaiveCarouselDirection.Horizontal, carousel.Direction);
        Assert.True(carousel.Loop);
        Assert.True(carousel.ShowDots);
        Assert.False(carousel.ShowArrow);

        List<(int Current, int Last)> changes = [];
        carousel.CurrentIndexChanged += (cur, last) => changes.Add((cur, last));

        carousel.Next();
        Assert.Equal(1, carousel.CurrentIndex);

        carousel.To(3);
        Assert.Equal(3, carousel.CurrentIndex);

        // Loop wraps forward 3 -> 0 and backward 0 -> 3.
        carousel.Next();
        Assert.Equal(0, carousel.CurrentIndex);

        carousel.Prev();
        Assert.Equal(3, carousel.CurrentIndex);

        Assert.Equal([(1, 0), (3, 1), (0, 3), (3, 0)], changes);

        // Non-loop mode with SlidesPerView = 2 clamps valid indices to [0, 2].
        carousel.SetLoop(false).SetSlidesPerView(2).SetCurrentIndex(0);
        carousel.Prev();
        Assert.Equal(0, carousel.CurrentIndex);

        carousel.Next();
        carousel.Next();
        carousel.Next();
        Assert.Equal(2, carousel.CurrentIndex);
    }

    /// <summary>
    /// Verifies headless measure and arrange across Slide (single &amp; multi-slide), Fade, and Card effects.
    /// </summary>
    [Fact]
    public void NaiveCarousel_EffectsAndMultiSlideLayout_ArrangeExpectedBounds()
    {
        Border s0 = new();
        Border s1 = new();
        Border s2 = new();
        Border s3 = new();

        NaiveCarousel carousel = new NaiveCarousel([s0, s1, s2, s3])
            .SetSlidesPerView(3, spaceBetween: 20.0)
            .SetLoop(true);

        carousel.Measure(new Size(640.0, 240.0));
        carousel.Arrange(new Rect(0.0, 0.0, 640.0, 240.0));

        // 3 slides with 20px gaps across 640px -> each slide is (640 - 40) / 3 = 200px wide.
        Assert.InRange(s0.Bounds.Width, 199.5, 200.5);
        Assert.InRange(s0.Bounds.X, -0.5, 0.5);
        Assert.InRange(s1.Bounds.X, 219.5, 220.5);
        Assert.InRange(s2.Bounds.X, 439.5, 440.5);

        // Switch to Card effect and verify active card centers at 56% width x 90% height.
        carousel.SetEffect(NaiveCarouselEffect.Card);
        carousel.Measure(new Size(600.0, 200.0));
        carousel.Arrange(new Rect(0.0, 0.0, 600.0, 200.0));

        Assert.InRange(s0.Bounds.Width, 335.5, 336.5);
        Assert.InRange(s0.Bounds.Height, 179.5, 180.5);
        Assert.InRange(s0.Bounds.X, 131.5, 132.5);
        Assert.InRange(s0.Bounds.Y, 9.5, 10.5);

        // Switch to Fade + Vertical and verify full viewport bounds.
        carousel.SetEffect(NaiveCarouselEffect.Fade).SetDirection(NaiveCarouselDirection.Vertical);
        carousel.Measure(new Size(400.0, 260.0));
        carousel.Arrange(new Rect(10.0, 20.0, 400.0, 260.0));

        Assert.Equal(400.0, s0.Bounds.Width);
        Assert.Equal(260.0, s0.Bounds.Height);
    }

    /// <summary>
    /// Verifies custom <see cref="NaiveCarousel.RenderArrow"/> / <see cref="NaiveCarousel.RenderDots"/> slots,
    /// <see cref="NaiveCarousel.ClearSlides"/>, and safe disposal.
    /// </summary>
    [Fact]
    public void NaiveCarousel_CustomSlotsAutoplayAndClear_WorkCleanly()
    {
        NaiveCarouselSlotContext? lastArrowCtx = null;
        NaiveCarouselSlotContext? lastDotsCtx = null;

        NaiveCarousel carousel = new NaiveCarousel([new Border(), new Border(), new Border()])
            .SetShowArrow(true)
            .SetShowDots(true)
            .SetAutoplay(true, 1500)
            .SetDotType(NaiveCarouselDotType.Line)
            .SetDotPlacement(NaiveCarouselDotPlacement.Right)
            .SetTrigger(NaiveCarouselTrigger.Hover)
            .SetDraggable(true)
            .SetKeyboard(true)
            .SetMousewheel(true)
            .SetRenderArrow(ctx =>
            {
                lastArrowCtx = ctx;
                return new Border();
            })
            .SetRenderDots(ctx =>
            {
                lastDotsCtx = ctx;
                return new Border();
            });

        Assert.NotNull(lastArrowCtx);
        Assert.NotNull(lastDotsCtx);
        Assert.Equal(3, lastArrowCtx!.Total);
        Assert.Equal(0, lastArrowCtx.CurrentIndex);

        // Trigger navigation through slot context callbacks.
        lastArrowCtx.ToNext();
        Assert.Equal(1, carousel.CurrentIndex);
        Assert.Equal(1, lastDotsCtx!.CurrentIndex);

        lastDotsCtx.To(2);
        Assert.Equal(2, carousel.CurrentIndex);

        carousel.ClearSlides();
        Assert.Empty(carousel.Slides);
        Assert.Equal(0, carousel.CurrentIndex);

        carousel.Dispose();
    }
}
