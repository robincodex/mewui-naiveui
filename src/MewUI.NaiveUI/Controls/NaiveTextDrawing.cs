using Aprillz.MewUI;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Stateless text layout and drawing helpers using <see cref="ITextEngine"/> and <see cref="ITextRenderContext"/>
/// without mutating control dependency properties during <c>OnRender</c>.
/// </summary>
/// <remarks>
/// Assigning <see cref="Aprillz.MewUI.Controls.TextElement.FontSize"/> or
/// <see cref="Aprillz.MewUI.Controls.TextElement.FontWeight"/> inside <c>OnRender</c> triggers layout invalidation
/// (<c>InvalidateMeasure</c>) on every frame, causing MewUI's non-continuous message pump to spin at 100% CPU.
/// These helpers derive an immutable <see cref="TextRunStyle"/> per text run so multi-weight and multi-size
/// custom controls render cleanly with zero layout side effects.
/// </remarks>
internal static class NaiveTextDrawing
{
    /// <summary>
    /// Draws <paramref name="text"/> inside <paramref name="bounds"/> using an explicit <see cref="TextRunStyle"/>
    /// derived from <paramref name="baseStyle"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory for text shaping.
    /// </param>
    /// <param name="dpi">
    /// Current window DPI value.
    /// </param>
    /// <param name="baseStyle">
    /// Control's baseline <see cref="TextRunStyle"/>.
    /// </param>
    /// <param name="text">
    /// Text string to draw.
    /// </param>
    /// <param name="bounds">
    /// Target bounding rectangle in DIPs.
    /// </param>
    /// <param name="color">
    /// Foreground text color.
    /// </param>
    /// <param name="fontSize">
    /// Optional font size override in DIPs; preserves <paramref name="baseStyle"/> when <c>null</c>.
    /// </param>
    /// <param name="fontWeight">
    /// Optional font weight override; preserves <paramref name="baseStyle"/> when <c>null</c>.
    /// </param>
    /// <param name="horizontalAlignment">
    /// Horizontal alignment inside <paramref name="bounds"/>.
    /// </param>
    /// <param name="verticalAlignment">
    /// Vertical alignment inside <paramref name="bounds"/>.
    /// </param>
    /// <param name="wrapping">
    /// Line wrapping mode.
    /// </param>
    /// <param name="trimming">
    /// Overflow trimming mode.
    /// </param>
    /// <param name="owner">
    /// Optional layout cache owner element.
    /// </param>
    /// <param name="transient">
    /// Whether the layout should be treated as transient in the engine cache.
    /// </param>
    internal static void Draw(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        string text,
        Rect bounds,
        Color color,
        double? fontSize = null,
        FontWeight? fontWeight = null,
        TextAlignment horizontalAlignment = TextAlignment.Left,
        TextAlignment verticalAlignment = TextAlignment.Center,
        TextWrapping wrapping = TextWrapping.NoWrap,
        TextTrimming trimming = TextTrimming.None,
        object? owner = null,
        bool transient = true
    )
    {
        if (string.IsNullOrEmpty(text) || bounds.Width <= 0.0 || bounds.Height <= 0.0)
        {
            return;
        }

        TextRunStyle style = baseStyle with
        {
            FontSize = fontSize ?? baseStyle.FontSize,
            Weight = fontWeight ?? baseStyle.Weight,
        };

        TextLayoutRequest request = new()
        {
            Text = text.AsMemory(),
            Dpi = dpi,
            DefaultStyle = style,
            Paragraph = new TextParagraphStyle
            {
                MaxWidth = bounds.Width,
                MaxHeight = bounds.Height,
                Wrapping = wrapping,
                Trimming = trimming,
                Alignment = horizontalAlignment,
            },
            Transient = false,
        };

        ITextLayout layout = factory.TextEngine.GetOrCreateLayout(
            request,
            transient ? TextLayoutCachePolicy.Content : TextLayoutCachePolicy.Owner,
            owner
        );

        double contentHeight =
            layout.ContentHeight > 0.0 ? layout.ContentHeight : layout.MeasuredSize.Height;
        double originY = verticalAlignment switch
        {
            TextAlignment.Center => bounds.Y + (bounds.Height - contentHeight) * 0.5,
            TextAlignment.Bottom => bounds.Y + bounds.Height - contentHeight,
            _ => bounds.Y,
        };

        TextDrawOptions options = new(
            color,
            ReadOnlyMemory<TextPaintSpan>.Empty,
            ReadOnlyMemory<TextOverlay>.Empty,
            transient ? null : owner,
            false
        );

        context.Text.Draw(layout, new Point(bounds.X, originY), in options);
    }

    /// <summary>
    /// Measures <paramref name="text"/> using an explicit <see cref="TextRunStyle"/> derived from
    /// <paramref name="baseStyle"/> without mutating control font properties.
    /// </summary>
    /// <param name="factory">
    /// Active graphics factory for text shaping.
    /// </param>
    /// <param name="dpi">
    /// Current window DPI value.
    /// </param>
    /// <param name="baseStyle">
    /// Control's baseline <see cref="TextRunStyle"/>.
    /// </param>
    /// <param name="text">
    /// Text string to measure.
    /// </param>
    /// <param name="maxWidth">
    /// Maximum layout width in DIPs.
    /// </param>
    /// <param name="fontSize">
    /// Optional font size override in DIPs; preserves <paramref name="baseStyle"/> when <c>null</c>.
    /// </param>
    /// <param name="fontWeight">
    /// Optional font weight override; preserves <paramref name="baseStyle"/> when <c>null</c>.
    /// </param>
    /// <param name="wrapping">
    /// Line wrapping mode.
    /// </param>
    /// <param name="transient">
    /// Whether the measurement should be treated as transient in the engine cache.
    /// </param>
    /// <returns>
    /// Measured text dimensions in DIPs.
    /// </returns>
    internal static Size Measure(
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        string text,
        double maxWidth = double.PositiveInfinity,
        double? fontSize = null,
        FontWeight? fontWeight = null,
        TextWrapping wrapping = TextWrapping.NoWrap,
        bool transient = true
    )
    {
        if (string.IsNullOrEmpty(text))
        {
            return Size.Empty;
        }

        TextRunStyle style = baseStyle with
        {
            FontSize = fontSize ?? baseStyle.FontSize,
            Weight = fontWeight ?? baseStyle.Weight,
        };

        TextLayoutRequest request = new()
        {
            Text = text.AsMemory(),
            Dpi = dpi,
            DefaultStyle = style,
            Paragraph = new TextParagraphStyle
            {
                MaxWidth = maxWidth,
                Wrapping = wrapping,
                Trimming = TextTrimming.None,
                Alignment = TextAlignment.Left,
            },
            Transient = transient,
        };

        ITextLayout layout = factory.TextEngine.GetOrCreateLayout(
            request,
            TextLayoutCachePolicy.Content,
            owner: null
        );
        return layout.MeasuredSize;
    }
}
