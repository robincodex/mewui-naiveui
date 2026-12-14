using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Identifies which edge of a floating <see cref="NaivePopoverSurface"/> displays a directional pointer arrow.
/// </summary>
internal enum NaivePopoverArrowSide
{
    /// <summary>
    /// No directional arrow is rendered.
    /// </summary>
    None,

    /// <summary>
    /// Renders an upward-pointing arrow along the top edge of the card (popup sits below trigger).
    /// </summary>
    Top,

    /// <summary>
    /// Renders a downward-pointing arrow along the bottom edge of the card (popup sits above trigger).
    /// </summary>
    Bottom,

    /// <summary>
    /// Renders a left-pointing arrow along the left edge of the card (popup sits to the right of trigger).
    /// </summary>
    Left,

    /// <summary>
    /// Renders a right-pointing arrow along the right edge of the card (popup sits to the left of trigger).
    /// </summary>
    Right,
}

/// <summary>
/// Shared helper locating the ancestor <see cref="Window"/> and positioning anchored overlay surfaces with directional arrows.
/// </summary>
internal static class NaiveOverlayAnchorHelper
{
    /// <summary>
    /// Gap in DIPs between trigger bounds and the floating card edge when a directional arrow is displayed.
    /// </summary>
    internal const double ArrowAnchorGap = 10.0;

    /// <summary>
    /// Gap in DIPs between trigger bounds and the floating card edge when no directional arrow is displayed.
    /// </summary>
    internal const double PlainAnchorGap = 6.0;

    /// <summary>
    /// Walks the element parent chain upward to locate the hosting <see cref="Window"/>.
    /// </summary>
    /// <param name="element">
    /// Descendant element.
    /// </param>
    /// <returns>
    /// Hosting <see cref="Window"/>, or <c>null</c> if detached.
    /// </returns>
    internal static Window? FindWindow(Element? element)
    {
        Element? current = element;
        while (current is not null)
        {
            if (current is Window window)
            {
                return window;
            }

            current = current.Parent ?? current.LogicalParent;
        }

        return null;
    }

    /// <summary>
    /// Computes clamped top-left overlay placement right below <paramref name="anchor"/> within <paramref name="window"/>.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <param name="anchor">
    /// Trigger control.
    /// </param>
    /// <param name="estimatedWidth">
    /// Estimated popup width in DIPs.
    /// </param>
    /// <param name="estimatedHeight">
    /// Estimated popup height in DIPs.
    /// </param>
    /// <returns>
    /// Margin positioning the popup cleanly within window bounds.
    /// </returns>
    internal static Thickness ComputeBelowMargin(
        Window window,
        Element anchor,
        double estimatedWidth,
        double estimatedHeight
    )
    {
        Rect a = anchor.Bounds;
        double maxW = window.ClientSize.Width > 0 ? window.ClientSize.Width : 1024.0;
        double maxH = window.ClientSize.Height > 0 ? window.ClientSize.Height : 768.0;

        double left = Math.Clamp(a.X, 12.0, Math.Max(12.0, maxW - estimatedWidth - 12.0));
        double top = a.Y + a.Height + PlainAnchorGap;
        if (top + estimatedHeight > maxH - 12.0 && a.Y - estimatedHeight - PlainAnchorGap >= 12.0)
        {
            top = a.Y - estimatedHeight - PlainAnchorGap;
        }

        return new Thickness(left, Math.Max(12.0, top), 0, 0);
    }

    /// <summary>
    /// Measures a mounted <see cref="NaivePopoverSurface"/> at zero margin, resolves 12-way anchor placement with
    /// automatic viewport-edge flipping against <see cref="Window.ClientSize"/>, configures its directional arrow,
    /// and re-arranges the overlay cleanly.
    /// </summary>
    /// <param name="window">
    /// Host window owning the overlay layer.
    /// </param>
    /// <param name="backdrop">
    /// Enclosing overlay backdrop hosting <paramref name="surface"/>.
    /// </param>
    /// <param name="surface">
    /// Mounted floating surface card.
    /// </param>
    /// <param name="anchorBounds">
    /// Window-space bounds of the trigger control.
    /// </param>
    /// <param name="preferredPlacement">
    /// Preferred 12-way placement relative to <paramref name="anchorBounds"/>.
    /// </param>
    /// <param name="showArrow">
    /// Whether to display a directional arrow pointing toward the trigger center.
    /// </param>
    /// <param name="fallbackWidth">
    /// Fallback card width used when headless tests lack a graphics backend.
    /// </param>
    /// <param name="fallbackHeight">
    /// Fallback card height used when headless tests lack a graphics backend.
    /// </param>
    /// <param name="edgeMargin">
    /// Minimum clearance kept between the card and window viewport edges.
    /// </param>
    /// <returns>
    /// The resolved placement after any automatic viewport flip.
    /// </returns>
    internal static NaivePopoverPlacement PositionSurface(
        Window window,
        NaiveAnchoredOverlayBackdrop? backdrop,
        NaivePopoverSurface surface,
        Rect anchorBounds,
        NaivePopoverPlacement preferredPlacement,
        bool showArrow,
        double fallbackWidth = 220.0,
        double fallbackHeight = 64.0,
        double edgeMargin = 12.0
    )
    {
        double winW = window.ClientSize.Width > 0.0 ? window.ClientSize.Width : 1024.0;
        double winH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;

        // Phase 1: Measure unconstrained card size at zero margin and without arrow padding.
        surface.ConfigureArrow(NaivePopoverArrowSide.None, 0.0);
        surface.Margin = new Thickness(0.0);

        try
        {
            window.PerformLayout();
            surface.Measure(
                new Size(Math.Max(80.0, winW - edgeMargin * 2.0), double.PositiveInfinity)
            );
        }
        catch (InvalidOperationException)
        {
            // Headless unit tests without an initialized graphics factory fall back to estimated dimensions.
        }

        double cardW =
            surface.DesiredSize.Width > 1.0
                ? surface.DesiredSize.Width
                : (surface.Bounds.Width > 1.0 ? surface.Bounds.Width : fallbackWidth);
        double cardH =
            surface.DesiredSize.Height > 1.0
                ? surface.DesiredSize.Height
                : (surface.Bounds.Height > 1.0 ? surface.Bounds.Height : fallbackHeight);

        // Phase 2: Resolve primary side with auto-flip and compute cross-axis alignment.
        double gap = showArrow ? ArrowAnchorGap : PlainAnchorGap;
        NaivePopoverPlacement resolved = ResolvePlacement(
            preferredPlacement,
            anchorBounds,
            cardW,
            cardH,
            winW,
            winH,
            gap,
            edgeMargin,
            out double rawLeft,
            out double rawTop
        );

        double clampedLeft = Math.Clamp(
            rawLeft,
            edgeMargin,
            Math.Max(edgeMargin, winW - cardW - edgeMargin)
        );
        double clampedTop = Math.Clamp(
            rawTop,
            edgeMargin,
            Math.Max(edgeMargin, winH - cardH - edgeMargin)
        );

        // Phase 3: Point the arrow directly toward the trigger center even if the card was edge-clamped.
        NaivePopoverArrowSide arrowSide = showArrow
            ? GetArrowSideForPlacement(resolved)
            : NaivePopoverArrowSide.None;
        double arrowOffset = arrowSide switch
        {
            NaivePopoverArrowSide.Top or NaivePopoverArrowSide.Bottom => (
                anchorBounds.X + anchorBounds.Width * 0.5
            ) - clampedLeft,
            NaivePopoverArrowSide.Left or NaivePopoverArrowSide.Right => (
                anchorBounds.Y + anchorBounds.Height * 0.5
            ) - clampedTop,
            _ => 0.0,
        };

        surface.ConfigureArrow(arrowSide, arrowOffset);

        // Compensate margin on Top/Left arrow sides so cardRect stays at (clampedLeft, clampedTop)
        // while the protruding arrow triangle sits fully inside surface.Bounds.
        double marginLeft =
            arrowSide == NaivePopoverArrowSide.Left
                ? clampedLeft - NaivePopoverSurface.ArrowHeight
                : clampedLeft;
        double marginTop =
            arrowSide == NaivePopoverArrowSide.Top
                ? clampedTop - NaivePopoverSurface.ArrowHeight
                : clampedTop;

        surface.Margin = new Thickness(marginLeft, marginTop, 0.0, 0.0);

        // Phase 4: Explicitly invalidate both measure and arrange so OverlayLayer commits the new offset and arrow padding.
        backdrop?.InvalidateArrange();
        surface.InvalidateMeasure();
        surface.InvalidateArrange();
        try
        {
            window.PerformLayout();
        }
        catch (InvalidOperationException)
        {
            // Headless unit test without graphics backend.
        }

        return resolved;
    }

    /// <summary>
    /// Computes raw top-left card coordinates for a 12-way placement and flips across the primary axis when clipped.
    /// </summary>
    /// <param name="preferred">
    /// Preferred 12-way placement.
    /// </param>
    /// <param name="anchor">
    /// Trigger bounds in window coordinates.
    /// </param>
    /// <param name="cardW">
    /// Measured card width in DIPs.
    /// </param>
    /// <param name="cardH">
    /// Measured card height in DIPs.
    /// </param>
    /// <param name="winW">
    /// Host window client width in DIPs.
    /// </param>
    /// <param name="winH">
    /// Host window client height in DIPs.
    /// </param>
    /// <param name="gap">
    /// Gap between trigger edge and card edge in DIPs.
    /// </param>
    /// <param name="edgeMargin">
    /// Minimum viewport edge clearance in DIPs.
    /// </param>
    /// <param name="left">
    /// Resulting unclamped horizontal card coordinate.
    /// </param>
    /// <param name="top">
    /// Resulting unclamped vertical card coordinate.
    /// </param>
    /// <returns>
    /// Resolved placement after optional automatic flipping.
    /// </returns>
    private static NaivePopoverPlacement ResolvePlacement(
        NaivePopoverPlacement preferred,
        Rect anchor,
        double cardW,
        double cardH,
        double winW,
        double winH,
        double gap,
        double edgeMargin,
        out double left,
        out double top
    )
    {
        NaivePopoverPlacement resolved = preferred;

        switch (preferred)
        {
            case NaivePopoverPlacement.Top:
            case NaivePopoverPlacement.TopStart:
            case NaivePopoverPlacement.TopEnd:
                left = ComputeHorizontalCrossAxis(preferred, anchor, cardW);
                top = anchor.Y - cardH - gap;
                if (top < edgeMargin && anchor.Bottom + gap + cardH <= winH - edgeMargin)
                {
                    top = anchor.Bottom + gap;
                    resolved = preferred switch
                    {
                        NaivePopoverPlacement.TopStart => NaivePopoverPlacement.BottomStart,
                        NaivePopoverPlacement.TopEnd => NaivePopoverPlacement.BottomEnd,
                        _ => NaivePopoverPlacement.Bottom,
                    };
                }

                break;

            case NaivePopoverPlacement.Bottom:
            case NaivePopoverPlacement.BottomStart:
            case NaivePopoverPlacement.BottomEnd:
                left = ComputeHorizontalCrossAxis(preferred, anchor, cardW);
                top = anchor.Bottom + gap;
                if (top + cardH > winH - edgeMargin && anchor.Y - cardH - gap >= edgeMargin)
                {
                    top = anchor.Y - cardH - gap;
                    resolved = preferred switch
                    {
                        NaivePopoverPlacement.BottomStart => NaivePopoverPlacement.TopStart,
                        NaivePopoverPlacement.BottomEnd => NaivePopoverPlacement.TopEnd,
                        _ => NaivePopoverPlacement.Top,
                    };
                }

                break;

            case NaivePopoverPlacement.Left:
            case NaivePopoverPlacement.LeftStart:
            case NaivePopoverPlacement.LeftEnd:
                left = anchor.X - cardW - gap;
                top = ComputeVerticalCrossAxis(preferred, anchor, cardH);
                if (left < edgeMargin && anchor.Right + gap + cardW <= winW - edgeMargin)
                {
                    left = anchor.Right + gap;
                    resolved = preferred switch
                    {
                        NaivePopoverPlacement.LeftStart => NaivePopoverPlacement.RightStart,
                        NaivePopoverPlacement.LeftEnd => NaivePopoverPlacement.RightEnd,
                        _ => NaivePopoverPlacement.Right,
                    };
                }

                break;

            case NaivePopoverPlacement.Right:
            case NaivePopoverPlacement.RightStart:
            case NaivePopoverPlacement.RightEnd:
            default:
                left = anchor.Right + gap;
                top = ComputeVerticalCrossAxis(preferred, anchor, cardH);
                if (left + cardW > winW - edgeMargin && anchor.X - cardW - gap >= edgeMargin)
                {
                    left = anchor.X - cardW - gap;
                    resolved = preferred switch
                    {
                        NaivePopoverPlacement.RightStart => NaivePopoverPlacement.LeftStart,
                        NaivePopoverPlacement.RightEnd => NaivePopoverPlacement.LeftEnd,
                        _ => NaivePopoverPlacement.Left,
                    };
                }

                break;
        }

        return resolved;
    }

    /// <summary>
    /// Computes horizontal card coordinate for top/bottom placements.
    /// </summary>
    /// <param name="placement">
    /// Top or bottom placement variant.
    /// </param>
    /// <param name="anchor">
    /// Trigger bounds.
    /// </param>
    /// <param name="cardW">
    /// Measured card width.
    /// </param>
    /// <returns>
    /// Horizontal card origin.
    /// </returns>
    private static double ComputeHorizontalCrossAxis(
        NaivePopoverPlacement placement,
        Rect anchor,
        double cardW
    ) =>
        placement switch
        {
            NaivePopoverPlacement.TopStart or NaivePopoverPlacement.BottomStart => anchor.X,
            NaivePopoverPlacement.TopEnd or NaivePopoverPlacement.BottomEnd => anchor.Right - cardW,
            _ => anchor.X + (anchor.Width - cardW) * 0.5,
        };

    /// <summary>
    /// Computes vertical card coordinate for left/right placements.
    /// </summary>
    /// <param name="placement">
    /// Left or right placement variant.
    /// </param>
    /// <param name="anchor">
    /// Trigger bounds.
    /// </param>
    /// <param name="cardH">
    /// Measured card height.
    /// </param>
    /// <returns>
    /// Vertical card origin.
    /// </returns>
    private static double ComputeVerticalCrossAxis(
        NaivePopoverPlacement placement,
        Rect anchor,
        double cardH
    ) =>
        placement switch
        {
            NaivePopoverPlacement.LeftStart or NaivePopoverPlacement.RightStart => anchor.Y,
            NaivePopoverPlacement.LeftEnd or NaivePopoverPlacement.RightEnd => anchor.Bottom
                - cardH,
            _ => anchor.Y + (anchor.Height - cardH) * 0.5,
        };

    /// <summary>
    /// Maps a resolved popup placement to the card edge facing the trigger element.
    /// </summary>
    /// <param name="placement">
    /// Resolved popup placement.
    /// </param>
    /// <returns>
    /// Card edge on which the directional arrow points toward the trigger.
    /// </returns>
    internal static NaivePopoverArrowSide GetArrowSideForPlacement(
        NaivePopoverPlacement placement
    ) =>
        placement switch
        {
            NaivePopoverPlacement.Top
            or NaivePopoverPlacement.TopStart
            or NaivePopoverPlacement.TopEnd => NaivePopoverArrowSide.Bottom,
            NaivePopoverPlacement.Bottom
            or NaivePopoverPlacement.BottomStart
            or NaivePopoverPlacement.BottomEnd => NaivePopoverArrowSide.Top,
            NaivePopoverPlacement.Left
            or NaivePopoverPlacement.LeftStart
            or NaivePopoverPlacement.LeftEnd => NaivePopoverArrowSide.Right,
            NaivePopoverPlacement.Right
            or NaivePopoverPlacement.RightStart
            or NaivePopoverPlacement.RightEnd => NaivePopoverArrowSide.Left,
            _ => NaivePopoverArrowSide.None,
        };
}

/// <summary>
/// Floating popover card surface rendered inside <see cref="OverlayLayer"/> with optional NaiveUI directional arrow.
/// </summary>
internal sealed class NaivePopoverSurface : UserControl
{
    /// <summary>
    /// Altitude in DIPs of the triangular directional arrow protruding from the card edge.
    /// </summary>
    internal const double ArrowHeight = 6.0;

    /// <summary>
    /// Half-width in DIPs of the triangular directional arrow base along the card edge.
    /// </summary>
    internal const double ArrowHalfWidth = 6.0;

    /// <summary>
    /// Cached stroke style for crisp arrow contour strokes on light/dark popover cards.
    /// </summary>
    private static readonly StrokeStyle ArrowBorderStrokeStyle = new()
    {
        LineCap = StrokeLineCap.Round,
        LineJoin = StrokeLineJoin.Round,
    };

    /// <summary>
    /// Whether dark tooltip invert styling is applied.
    /// </summary>
    private readonly bool _isTooltipStyle;

    /// <summary>
    /// Base inner content padding prior to any directional arrow inset reservation.
    /// </summary>
    private readonly Thickness _basePadding;

    /// <summary>
    /// Optional hover-enter callback used to keep hover-triggered popovers/tooltips alive while the pointer is inside.
    /// </summary>
    private readonly Action? _onPointerEnter;

    /// <summary>
    /// Optional hover-leave callback used to schedule dismissal after leaving the floating surface.
    /// </summary>
    private readonly Action? _onPointerLeave;

    /// <summary>
    /// Edge of the card currently displaying a directional pointer arrow.
    /// </summary>
    private NaivePopoverArrowSide _arrowSide = NaivePopoverArrowSide.None;

    /// <summary>
    /// Center coordinate of the arrow along the active card edge, measured from the card's left or top edge.
    /// </summary>
    private double _arrowCenterOffset;

    /// <summary>
    /// Cached closed fill geometry for the directional arrow.
    /// </summary>
    private PathGeometry? _cachedArrowFillPath;

    /// <summary>
    /// Cached open two-leg stroke geometry outlining the exposed diagonal edges of the arrow.
    /// </summary>
    private PathGeometry? _cachedArrowStrokePath;

    /// <summary>
    /// Cached card rectangle associated with <see cref="_cachedArrowFillPath"/>.
    /// </summary>
    private Rect _cachedCardRect;

    /// <summary>
    /// Cached arrow side associated with <see cref="_cachedArrowFillPath"/>.
    /// </summary>
    private NaivePopoverArrowSide _cachedArrowSide = NaivePopoverArrowSide.None;

    /// <summary>
    /// Cached arrow offset associated with <see cref="_cachedArrowFillPath"/>.
    /// </summary>
    private double _cachedArrowOffset = double.NaN;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopoverSurface"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner popover content.
    /// </param>
    /// <param name="isTooltipStyle">
    /// Whether to render as a compact dark tooltip pill.
    /// </param>
    /// <param name="contentPadding">
    /// Optional explicit inner content padding overriding the default popover or tooltip padding.
    /// </param>
    /// <param name="onPointerEnter">
    /// Optional callback invoked when the pointer enters the floating surface.
    /// </param>
    /// <param name="onPointerLeave">
    /// Optional callback invoked when the pointer leaves the floating surface.
    /// </param>
    internal NaivePopoverSurface(
        Element content,
        bool isTooltipStyle,
        Thickness? contentPadding = null,
        Action? onPointerEnter = null,
        Action? onPointerLeave = null
    )
    {
        _isTooltipStyle = isTooltipStyle;
        _basePadding = contentPadding
            ?? (isTooltipStyle ? new Thickness(12, 8, 12, 8) : new Thickness(14, 10, 14, 10));
        _onPointerEnter = onPointerEnter;
        _onPointerLeave = onPointerLeave;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = _basePadding;
        Content = content;
    }

    /// <summary>
    /// Gets the currently configured arrow edge for diagnostics and unit tests.
    /// </summary>
    internal NaivePopoverArrowSide ArrowSide => _arrowSide;

    /// <summary>
    /// Gets the currently configured arrow offset along the active card edge.
    /// </summary>
    internal double ArrowCenterOffset => _arrowCenterOffset;

    /// <summary>
    /// Configures the directional pointer arrow edge and center offset, expanding <see cref="Control.Padding"/> on the
    /// arrow edge so the triangle renders strictly inside <see cref="Element.Bounds"/> with zero retained-surface clipping.
    /// </summary>
    /// <param name="side">
    /// Card edge displaying the arrow, or <see cref="NaivePopoverArrowSide.None"/> to hide it.
    /// </param>
    /// <param name="centerOffset">
    /// Target arrow center coordinate relative to the card's left (for top/bottom) or top (for left/right) edge.
    /// </param>
    internal void ConfigureArrow(NaivePopoverArrowSide side, double centerOffset)
    {
        _arrowSide = side;
        _arrowCenterOffset = centerOffset;
        _cachedArrowFillPath = null;
        _cachedArrowStrokePath = null;

        Padding = side switch
        {
            NaivePopoverArrowSide.Top => new Thickness(
                _basePadding.Left,
                _basePadding.Top + ArrowHeight,
                _basePadding.Right,
                _basePadding.Bottom
            ),
            NaivePopoverArrowSide.Bottom => new Thickness(
                _basePadding.Left,
                _basePadding.Top,
                _basePadding.Right,
                _basePadding.Bottom + ArrowHeight
            ),
            NaivePopoverArrowSide.Left => new Thickness(
                _basePadding.Left + ArrowHeight,
                _basePadding.Top,
                _basePadding.Right,
                _basePadding.Bottom
            ),
            NaivePopoverArrowSide.Right => new Thickness(
                _basePadding.Left,
                _basePadding.Top,
                _basePadding.Right + ArrowHeight,
                _basePadding.Bottom
            ),
            _ => _basePadding,
        };

        InvalidateVisual();
    }

    /// <summary>
    /// Notifies hover-aware owners when the pointer enters the floating surface.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        _onPointerEnter?.Invoke();
    }

    /// <summary>
    /// Notifies hover-aware owners when the pointer leaves the floating surface.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _onPointerLeave?.Invoke();
    }

    /// <summary>
    /// Prevents clicks inside the popover surface from dismissing the overlay backdrop.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        e.Handled = true;
    }

    /// <summary>
    /// Renders the elevated popover or tooltip card, drop shadow, and optional directional pointer arrow.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;

        // Inset surface Bounds on the arrow edge so cardRect matches the exact popup card dimensions.
        Rect rawCard = _arrowSide switch
        {
            NaivePopoverArrowSide.Top => new Rect(
                Bounds.X,
                Bounds.Y + ArrowHeight,
                Bounds.Width,
                Math.Max(0.0, Bounds.Height - ArrowHeight)
            ),
            NaivePopoverArrowSide.Bottom => new Rect(
                Bounds.X,
                Bounds.Y,
                Bounds.Width,
                Math.Max(0.0, Bounds.Height - ArrowHeight)
            ),
            NaivePopoverArrowSide.Left => new Rect(
                Bounds.X + ArrowHeight,
                Bounds.Y,
                Math.Max(0.0, Bounds.Width - ArrowHeight),
                Bounds.Height
            ),
            NaivePopoverArrowSide.Right => new Rect(
                Bounds.X,
                Bounds.Y,
                Math.Max(0.0, Bounds.Width - ArrowHeight),
                Bounds.Height
            ),
            _ => Bounds,
        };

        Rect cardRect = GetSnappedBorderBounds(rawCard);

        Color fill = _isTooltipStyle
            ? (palette.IsDark ? Color.FromHex("#48484E") : Color.FromHex("#262626"))
            : palette.PopoverBackground;

        context.DrawBoxShadow(cardRect, radius, 16.0, palette.ShadowColor, 0.0, 5.0);
        context.FillRoundedRectangle(cardRect, radius, radius, fill);

        if (_arrowSide != NaivePopoverArrowSide.None)
        {
            EnsureArrowGeometry(cardRect, radius);

            // Subtle shadow edge on the two exposed diagonal legs keeps white Light-mode arrows crisp on white pages.
            if (!_isTooltipStyle && _cachedArrowStrokePath is not null)
            {
                Color contourColor = palette.IsDark
                    ? Color.FromArgb(46, 0, 0, 0)
                    : Color.FromArgb(28, 0, 0, 0);
                context.DrawPath(
                    _cachedArrowStrokePath,
                    new Pen(contourColor, 1.25, ArrowBorderStrokeStyle)
                );
            }

            if (_cachedArrowFillPath is not null)
            {
                context.FillPath(_cachedArrowFillPath, fill);
            }
        }
    }

    /// <summary>
    /// Builds and caches the closed fill and open leg-stroke <see cref="PathGeometry"/> instances for the current arrow layout.
    /// </summary>
    /// <param name="cardRect">
    /// Snapped popup card rectangle in window coordinates.
    /// </param>
    /// <param name="radius">
    /// Card corner radius used to keep the arrow clear of rounded corners.
    /// </param>
    private void EnsureArrowGeometry(Rect cardRect, double radius)
    {
        if (
            _cachedArrowFillPath is not null
            && _cachedArrowSide == _arrowSide
            && _cachedCardRect == cardRect
            && Math.Abs(_cachedArrowOffset - _arrowCenterOffset) < 0.01
        )
        {
            return;
        }

        _cachedCardRect = cardRect;
        _cachedArrowSide = _arrowSide;
        _cachedArrowOffset = _arrowCenterOffset;

        double minCornerClearance = radius + ArrowHalfWidth + 2.0;

        Point baseA;
        Point tip;
        Point baseB;

        switch (_arrowSide)
        {
            case NaivePopoverArrowSide.Top:
            {
                double maxInset = Math.Min(cardRect.Width * 0.5, minCornerClearance);
                double cx =
                    cardRect.X
                    + Math.Clamp(
                        _arrowCenterOffset,
                        maxInset,
                        Math.Max(maxInset, cardRect.Width - maxInset)
                    );
                double baseY = cardRect.Y + 1.0;
                baseA = new Point(cx - ArrowHalfWidth, baseY);
                tip = new Point(cx, cardRect.Y - ArrowHeight);
                baseB = new Point(cx + ArrowHalfWidth, baseY);
                break;
            }

            case NaivePopoverArrowSide.Bottom:
            {
                double maxInset = Math.Min(cardRect.Width * 0.5, minCornerClearance);
                double cx =
                    cardRect.X
                    + Math.Clamp(
                        _arrowCenterOffset,
                        maxInset,
                        Math.Max(maxInset, cardRect.Width - maxInset)
                    );
                double baseY = cardRect.Bottom - 1.0;
                baseA = new Point(cx - ArrowHalfWidth, baseY);
                tip = new Point(cx, cardRect.Bottom + ArrowHeight);
                baseB = new Point(cx + ArrowHalfWidth, baseY);
                break;
            }

            case NaivePopoverArrowSide.Left:
            {
                double maxInset = Math.Min(cardRect.Height * 0.5, minCornerClearance);
                double cy =
                    cardRect.Y
                    + Math.Clamp(
                        _arrowCenterOffset,
                        maxInset,
                        Math.Max(maxInset, cardRect.Height - maxInset)
                    );
                double baseX = cardRect.X + 1.0;
                baseA = new Point(baseX, cy - ArrowHalfWidth);
                tip = new Point(cardRect.X - ArrowHeight, cy);
                baseB = new Point(baseX, cy + ArrowHalfWidth);
                break;
            }

            case NaivePopoverArrowSide.Right:
            default:
            {
                double maxInset = Math.Min(cardRect.Height * 0.5, minCornerClearance);
                double cy =
                    cardRect.Y
                    + Math.Clamp(
                        _arrowCenterOffset,
                        maxInset,
                        Math.Max(maxInset, cardRect.Height - maxInset)
                    );
                double baseX = cardRect.Right - 1.0;
                baseA = new Point(baseX, cy - ArrowHalfWidth);
                tip = new Point(cardRect.Right + ArrowHeight, cy);
                baseB = new Point(baseX, cy + ArrowHalfWidth);
                break;
            }
        }

        PathGeometry fillPath = new();
        fillPath.MoveTo(baseA.X, baseA.Y);
        fillPath.LineTo(tip.X, tip.Y);
        fillPath.LineTo(baseB.X, baseB.Y);
        fillPath.Close();
        _cachedArrowFillPath = fillPath;

        PathGeometry strokePath = new();
        strokePath.MoveTo(baseA.X, baseA.Y);
        strokePath.LineTo(tip.X, tip.Y);
        strokePath.LineTo(baseB.X, baseB.Y);
        _cachedArrowStrokePath = strokePath;
    }
}

/// <summary>
/// Transparent overlay wrapper anchoring a floating popover surface inside a window's <see cref="OverlayLayer"/>.
/// </summary>
internal sealed class NaiveAnchoredOverlayBackdrop : UserControl
{
    /// <summary>
    /// Dismissal callback invoked when clicking outside or pressing Escape.
    /// </summary>
    private readonly Action _onDismiss;

    /// <summary>
    /// Whether clicking the transparent backdrop area outside the popup surface dismisses the overlay.
    /// </summary>
    private readonly bool _captureBackdropClicks;

    /// <summary>
    /// Optional key handler invoked before default Escape dismissal (e.g., for keyboard navigation in popselect).
    /// </summary>
    private readonly Action<KeyEventArgs>? _onKeyDown;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAnchoredOverlayBackdrop"/> class.
    /// </summary>
    /// <param name="popupSurface">
    /// Positioned floating surface.
    /// </param>
    /// <param name="onDismiss">
    /// Dismissal callback.
    /// </param>
    /// <param name="captureBackdropClicks">
    /// Whether clicking the transparent backdrop dismisses the overlay; when <c>false</c>, outside pointers pass through
    /// while the hosted <paramref name="popupSurface"/> remains interactive for hover keep-alive and clicks.
    /// </param>
    /// <param name="onKeyDown">
    /// Optional keyboard handler invoked prior to Escape dismissal.
    /// </param>
    internal NaiveAnchoredOverlayBackdrop(
        Element popupSurface,
        Action onDismiss,
        bool captureBackdropClicks = true,
        Action<KeyEventArgs>? onKeyDown = null
    )
    {
        _onDismiss = onDismiss;
        _captureBackdropClicks = captureBackdropClicks;
        _onKeyDown = onKeyDown;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        BorderThickness = 0.0;
        Padding = new Thickness(0.0);
        IsHitTestVisible = true;
        Focusable = captureBackdropClicks;
        Content = popupSurface;
    }

    /// <summary>
    /// Routes hit-testing so non-capturing hover overlays stay transparent outside the popup surface while keeping the
    /// floating surface itself hit-testable for <c>keep-alive-on-hover</c>.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Matched visual element, or <c>null</c> to pass through.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        UIElement? hit = base.OnHitTest(point);
        if (!_captureBackdropClicks && ReferenceEquals(hit, this))
        {
            return null;
        }

        return hit;
    }

    /// <summary>
    /// Explicitly arranges the hosted popup surface honoring updated <see cref="FrameworkElement.Margin"/> offsets
    /// even when the full-window backdrop bounds do not change between layout passes.
    /// </summary>
    /// <param name="bounds">
    /// Full overlay layer bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        if (Content is null)
        {
            return;
        }

        Content.Arrange(bounds);
    }

    /// <summary>
    /// Dismisses the floating overlay when the user clicks outside the surface.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_captureBackdropClicks && !e.Handled)
        {
            e.Handled = true;
            _onDismiss();
        }
    }

    /// <summary>
    /// Forwards keyboard navigation and dismisses the floating overlay when Escape is pressed.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled)
        {
            _onKeyDown?.Invoke(e);
        }

        if (!e.Handled && e.Key == Key.Escape)
        {
            e.Handled = true;
            _onDismiss();
        }
    }
}

/// <summary>
/// NaiveUI floating popover wrapper anchoring rich content relative to a trigger element via <see cref="OverlayLayer"/>.
/// </summary>
/// <remarks>
/// Mirrors <c>n-popover</c> with 12-way anchor placement (<see cref="NaivePopoverPlacement"/>), directional pointer
/// arrow (<see cref="ShowArrow"/>), Click / Hover / Focus / Manual triggers, hover open/close delays, and
/// <see cref="KeepAliveOnHover"/>.
/// </remarks>
public class NaivePopover : UserControl
{
    /// <summary>
    /// Currently mounted overlay host when the popover is open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active popover surface wrapping <see cref="PopoverContent"/> so reusable content can be detached cleanly on close.
    /// </summary>
    private NaivePopoverSurface? _activeSurface;

    /// <summary>
    /// Window currently hosting <see cref="_activeOverlay"/>.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Pending hover-enter delay timer.
    /// </summary>
    private DispatcherTimer? _openTimer;

    /// <summary>
    /// Pending hover-leave grace timer.
    /// </summary>
    private DispatcherTimer? _closeTimer;

    /// <summary>
    /// Whether the pointer is currently over the trigger wrapper.
    /// </summary>
    private bool _isPointerOverTrigger;

    /// <summary>
    /// Whether the pointer is currently over the floating popover surface.
    /// </summary>
    private bool _isPointerOverSurface;

    /// <summary>
    /// Backing field for <see cref="Trigger"/>.
    /// </summary>
    private NaivePopoverTrigger _trigger = NaivePopoverTrigger.Click;

    /// <summary>
    /// Backing field for <see cref="Placement"/>.
    /// </summary>
    private NaivePopoverPlacement _placement = NaivePopoverPlacement.Top;

    /// <summary>
    /// Backing field for <see cref="ResolvedPlacement"/>.
    /// </summary>
    private NaivePopoverPlacement _resolvedPlacement = NaivePopoverPlacement.Top;

    /// <summary>
    /// Backing field for <see cref="ShowArrow"/>.
    /// </summary>
    private bool _showArrow = true;

    /// <summary>
    /// Backing field for <see cref="IsTooltipStyle"/>.
    /// </summary>
    private bool _isTooltipStyle;

    /// <summary>
    /// Backing field for <see cref="Disabled"/>.
    /// </summary>
    private bool _disabled;

    /// <summary>
    /// Backing field for <see cref="KeepAliveOnHover"/>.
    /// </summary>
    private bool _keepAliveOnHover = true;

    /// <summary>
    /// Backing field for <see cref="Delay"/>.
    /// </summary>
    private int _delay = 100;

    /// <summary>
    /// Backing field for <see cref="Duration"/>.
    /// </summary>
    private int _duration = 100;

    /// <summary>
    /// Backing field for <see cref="MaxWidthOverride"/>.
    /// </summary>
    private double _maxWidth = 280.0;

    /// <summary>
    /// Backing field for <see cref="PopoverContent"/>.
    /// </summary>
    private Element? _popoverContent;

    /// <summary>
    /// Backing field for <see cref="Text"/>.
    /// </summary>
    private string? _text;

    /// <summary>
    /// Occurs whenever the popover opens or closes.
    /// </summary>
    public event Action<bool>? OpenChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopover"/> class.
    /// </summary>
    public NaivePopover()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopover"/> class wrapping a trigger element with text content.
    /// </summary>
    /// <param name="target">
    /// Trigger control.
    /// </param>
    /// <param name="text">
    /// Popover message text.
    /// </param>
    /// <param name="trigger">
    /// Interaction trigger mode.
    /// </param>
    public NaivePopover(
        Element target,
        string text,
        NaivePopoverTrigger trigger = NaivePopoverTrigger.Click
    )
        : this()
    {
        _text = text;
        _trigger = trigger;
        Target = target;
    }

    /// <summary>
    /// Gets or sets the trigger element that opens the popover.
    /// </summary>
    public Element? Target
    {
        get => Content;
        set
        {
            DetachTargetHandlers(Content);
            Content = value;
            AttachTargetHandlers(value);
        }
    }

    /// <summary>
    /// Gets or sets the interaction mode that opens the popover.
    /// </summary>
    public NaivePopoverTrigger Trigger
    {
        get => _trigger;
        set => _trigger = value;
    }

    /// <summary>
    /// Gets or sets the preferred 12-way anchor placement relative to the trigger (defaults to <see cref="NaivePopoverPlacement.Top"/>).
    /// </summary>
    public NaivePopoverPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>
    /// Gets the most recently resolved placement after automatic viewport-edge flipping.
    /// </summary>
    public NaivePopoverPlacement ResolvedPlacement => _resolvedPlacement;

    /// <summary>
    /// Gets or sets a value indicating whether to display a directional arrow pointing toward the trigger (defaults to <c>true</c>).
    /// </summary>
    public bool ShowArrow
    {
        get => _showArrow;
        set => _showArrow = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render using NaiveUI's compact dark tooltip surface.
    /// </summary>
    public bool IsTooltipStyle
    {
        get => _isTooltipStyle;
        set => _isTooltipStyle = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether opening the popover is disabled.
    /// </summary>
    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            if (value)
            {
                Close();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether moving the pointer onto the floating surface keeps a hover-triggered popover open.
    /// </summary>
    public bool KeepAliveOnHover
    {
        get => _keepAliveOnHover;
        set => _keepAliveOnHover = value;
    }

    /// <summary>
    /// Gets or sets the hover-enter delay in milliseconds before opening (defaults to <c>100</c>).
    /// </summary>
    public int Delay
    {
        get => _delay;
        set => _delay = Math.Max(0, value);
    }

    /// <summary>
    /// Gets or sets the hover-leave grace duration in milliseconds before closing (defaults to <c>100</c>).
    /// </summary>
    public int Duration
    {
        get => _duration;
        set => _duration = Math.Max(0, value);
    }

    /// <summary>
    /// Gets or sets the maximum width in DIPs for default plain-text popover content (defaults to <c>280</c>).
    /// </summary>
    public double MaxWidthOverride
    {
        get => _maxWidth;
        set => _maxWidth = Math.Max(60.0, value);
    }

    /// <summary>
    /// Gets or sets plain text displayed inside the popover when <see cref="PopoverContent"/> is not set.
    /// </summary>
    public string? Text
    {
        get => _text;
        set => _text = value;
    }

    /// <summary>
    /// Gets or sets custom floating content displayed when the popover opens.
    /// </summary>
    public Element? PopoverContent
    {
        get => _popoverContent;
        set => _popoverContent = value;
    }

    /// <summary>
    /// Gets a value indicating whether the popover is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Gets the active surface arrow side for internal diagnostics and tests.
    /// </summary>
    internal NaivePopoverArrowSide ActiveArrowSide =>
        _activeSurface?.ArrowSide ?? NaivePopoverArrowSide.None;

    /// <summary>
    /// Configures tooltip visual styling fluently.
    /// </summary>
    /// <param name="tooltip">
    /// Whether to use dark tooltip styling.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover TooltipStyle(bool tooltip = true)
    {
        IsTooltipStyle = tooltip;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred 12-way anchor placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover SetPlacement(NaivePopoverPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ShowArrow"/> fluently.
    /// </summary>
    /// <param name="showArrow">
    /// Whether to display the directional pointer arrow.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover SetShowArrow(bool showArrow)
    {
        ShowArrow = showArrow;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Trigger"/> fluently.
    /// </summary>
    /// <param name="trigger">
    /// Trigger interaction mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover SetTrigger(NaivePopoverTrigger trigger)
    {
        Trigger = trigger;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Disabled"/> fluently.
    /// </summary>
    /// <param name="disabled">
    /// Whether opening is disabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover SetDisabled(bool disabled)
    {
        Disabled = disabled;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Delay"/> and <see cref="Duration"/> hover timings fluently.
    /// </summary>
    /// <param name="delayMs">
    /// Hover-enter delay in milliseconds.
    /// </param>
    /// <param name="durationMs">
    /// Hover-leave grace duration in milliseconds.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover SetHoverTiming(int delayMs, int durationMs = 100)
    {
        Delay = delayMs;
        Duration = durationMs;
        return this;
    }

    /// <summary>
    /// Sets <see cref="KeepAliveOnHover"/> fluently.
    /// </summary>
    /// <param name="keepAlive">
    /// Whether hovering the floating surface keeps it open.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover SetKeepAliveOnHover(bool keepAlive)
    {
        KeepAliveOnHover = keepAlive;
        return this;
    }

    /// <summary>
    /// Opens the popover anchored relative to this control inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window override useful in unit tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        CancelTimers();

        if (_disabled || IsOpen)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        Element body = _popoverContent
            ?? new TextBlock
            {
                Text = _text ?? string.Empty,
                FontSize = 13.0,
                MaxWidth = _maxWidth,
                TextWrapping = TextWrapping.Wrap,
                Foreground = _isTooltipStyle
                    ? Color.FromHex("#FFFFFF")
                    : NaiveTheme.ResolvePalette(Theme).Text2,
            };

        bool isHover = _trigger == NaivePopoverTrigger.Hover;
        NaivePopoverSurface surface = new(
            body,
            _isTooltipStyle,
            onPointerEnter: isHover && _keepAliveOnHover ? HandleSurfacePointerEnter : null,
            onPointerLeave: isHover && _keepAliveOnHover ? HandleSurfacePointerLeave : null
        )
        {
            Margin = new Thickness(0.0),
        };

        bool captureClicks = _trigger == NaivePopoverTrigger.Click;
        _activeSurface = surface;
        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close, captureClicks);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);

        _resolvedPlacement = NaiveOverlayAnchorHelper.PositionSurface(
            window,
            _activeOverlay,
            surface,
            Bounds,
            _placement,
            _showArrow,
            fallbackWidth: _isTooltipStyle ? 180.0 : 240.0,
            fallbackHeight: _isTooltipStyle ? 36.0 : 64.0
        );

        OpenChanged?.Invoke(true);
    }

    /// <summary>
    /// Toggles the popover open or closed.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window override.
    /// </param>
    public void Toggle(Window? explicitWindow = null)
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open(explicitWindow);
        }
    }

    /// <summary>
    /// Closes the popover if currently open and detaches any reusable custom <see cref="PopoverContent"/>.
    /// </summary>
    public void Close()
    {
        CancelTimers();
        _isPointerOverSurface = false;

        if (_activeOverlay is null)
        {
            return;
        }

        // Detach custom PopoverContent so reopening never encounters a stale parent reference.
        if (_activeSurface is not null)
        {
            _activeSurface.Content = null;
            _activeSurface = null;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
        OpenChanged?.Invoke(false);
    }

    /// <summary>
    /// Closes any active overlay and stops pending timers when detached from the visual tree.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <c>null</c> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is null)
        {
            _isPointerOverTrigger = false;
            Close();
        }
    }

    /// <summary>
    /// Ensures any active popover overlay, timers, and target subscriptions are cleaned up on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isPointerOverTrigger = false;
        Close();
        DetachTargetHandlers(Content);
        base.OnDispose();
    }

    /// <summary>
    /// Schedules opening the popover on pointer hover when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Hover"/>.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        _isPointerOverTrigger = true;
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            CancelCloseTimer();
            ScheduleHoverOpen();
        }
    }

    /// <summary>
    /// Schedules closing the popover on pointer exit when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Hover"/>.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isPointerOverTrigger = false;
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            CancelOpenTimer();
            ScheduleHoverClose();
        }
    }

    /// <summary>
    /// Toggles the popover on left-click when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Click"/>.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (
            Content is not Button
            && _trigger == NaivePopoverTrigger.Click
            && e.Button == MouseButton.Left
        )
        {
            HandleTriggerClick();
        }
    }

    /// <summary>
    /// Subscribes click and focus handlers to a newly assigned trigger element.
    /// </summary>
    /// <param name="target">
    /// Target element being attached.
    /// </param>
    private void AttachTargetHandlers(Element? target)
    {
        if (target is Button btn)
        {
            btn.Click += HandleTriggerClick;
        }

        if (target is NaiveInput naiveInput)
        {
            naiveInput.InputFocused += HandleTriggerGotFocus;
            naiveInput.InputBlurred += HandleTriggerLostFocus;
        }
        else if (target is UIElement ui)
        {
            ui.GotFocus += HandleTriggerGotFocus;
            ui.LostFocus += HandleTriggerLostFocus;
        }
    }

    /// <summary>
    /// Unsubscribes click and focus handlers from a previously assigned trigger element.
    /// </summary>
    /// <param name="target">
    /// Target element being detached.
    /// </param>
    private void DetachTargetHandlers(Element? target)
    {
        if (target is Button btn)
        {
            btn.Click -= HandleTriggerClick;
        }

        if (target is NaiveInput naiveInput)
        {
            naiveInput.InputFocused -= HandleTriggerGotFocus;
            naiveInput.InputBlurred -= HandleTriggerLostFocus;
        }
        else if (target is UIElement ui)
        {
            ui.GotFocus -= HandleTriggerGotFocus;
            ui.LostFocus -= HandleTriggerLostFocus;
        }
    }

    /// <summary>
    /// Opens the popover when the wrapped trigger acquires keyboard focus in <see cref="NaivePopoverTrigger.Focus"/> mode.
    /// </summary>
    private void HandleTriggerGotFocus()
    {
        if (_trigger == NaivePopoverTrigger.Focus)
        {
            Open();
        }
    }

    /// <summary>
    /// Closes the popover when the wrapped trigger loses keyboard focus in <see cref="NaivePopoverTrigger.Focus"/> mode.
    /// </summary>
    private void HandleTriggerLostFocus()
    {
        if (_trigger == NaivePopoverTrigger.Focus)
        {
            Close();
        }
    }

    /// <summary>
    /// Keeps a hover-triggered popover alive when the pointer transitions from the trigger onto the floating surface.
    /// </summary>
    private void HandleSurfacePointerEnter()
    {
        _isPointerOverSurface = true;
        CancelCloseTimer();
    }

    /// <summary>
    /// Schedules dismissal after the pointer exits the floating surface in hover mode.
    /// </summary>
    private void HandleSurfacePointerLeave()
    {
        _isPointerOverSurface = false;
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            ScheduleHoverClose();
        }
    }

    /// <summary>
    /// Opens immediately in headless tests or after <see cref="Delay"/> milliseconds during interactive hover.
    /// </summary>
    private void ScheduleHoverOpen()
    {
        if (_disabled || IsOpen)
        {
            return;
        }

        if (!Application.IsRunning || _delay <= 0)
        {
            Open();
            return;
        }

        CancelOpenTimer();
        DispatcherTimer timer = new(TimeSpan.FromMilliseconds(_delay));
        timer.Tick += () =>
        {
            CancelOpenTimer();
            if (_isPointerOverTrigger && !_disabled && _trigger == NaivePopoverTrigger.Hover)
            {
                Open();
            }
        };
        _openTimer = timer;
        timer.Start();
    }

    /// <summary>
    /// Closes immediately in headless tests or after <see cref="Duration"/> milliseconds if pointer left both trigger and surface.
    /// </summary>
    private void ScheduleHoverClose()
    {
        if (!IsOpen)
        {
            return;
        }

        if (!Application.IsRunning || _duration <= 0)
        {
            if (!_isPointerOverTrigger && (!_keepAliveOnHover || !_isPointerOverSurface))
            {
                Close();
            }

            return;
        }

        CancelCloseTimer();
        DispatcherTimer timer = new(TimeSpan.FromMilliseconds(_duration));
        timer.Tick += () =>
        {
            CancelCloseTimer();
            if (!_isPointerOverTrigger && (!_keepAliveOnHover || !_isPointerOverSurface))
            {
                Close();
            }
        };
        _closeTimer = timer;
        timer.Start();
    }

    /// <summary>
    /// Stops, disposes, and clears any active hover-open delay timer.
    /// </summary>
    private void CancelOpenTimer()
    {
        if (_openTimer is not null)
        {
            _openTimer.Stop();
            _openTimer.Dispose();
            _openTimer = null;
        }
    }

    /// <summary>
    /// Stops, disposes, and clears any active hover-close grace timer.
    /// </summary>
    private void CancelCloseTimer()
    {
        if (_closeTimer is not null)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            _closeTimer = null;
        }
    }

    /// <summary>
    /// Stops and clears both hover timers.
    /// </summary>
    private void CancelTimers()
    {
        CancelOpenTimer();
        CancelCloseTimer();
    }

    /// <summary>
    /// Toggles open/close state when a click trigger activates.
    /// </summary>
    private void HandleTriggerClick()
    {
        if (_trigger != NaivePopoverTrigger.Click || _disabled)
        {
            return;
        }

        Toggle();
    }
}
