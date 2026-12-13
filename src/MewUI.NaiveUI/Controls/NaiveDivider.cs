using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI hairline divider supporting horizontal/vertical orientations, dashed lines, and embedded titles.
/// </summary>
/// <remarks>
/// Uses <see cref="NaivePalette.Divider"/> (1px `#EFEFF5` in Light Mode and 9% white in Dark Mode) matching the Sketch library.
/// </remarks>
public class NaiveDivider : Control
{
    /// <summary>
    /// Dash pattern used when <see cref="IsDashed"/> is enabled.
    /// </summary>
    private static readonly double[] DashedPattern = [4.0, 4.0];

    /// <summary>
    /// Cached stroke style for dashed divider segments.
    /// </summary>
    private static readonly StrokeStyle DashedStrokeStyle = new() { DashArray = DashedPattern };

    /// <summary>
    /// Identifies the <see cref="Orientation"/> property.
    /// </summary>
    public static readonly MewProperty<Orientation> OrientationProperty =
        MewProperty<Orientation>.Register<NaiveDivider>(
            nameof(Orientation),
            Orientation.Horizontal,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsDashed"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsDashedProperty =
        MewProperty<bool>.Register<NaiveDivider>(
            nameof(IsDashed),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Title"/> property.
    /// </summary>
    public static readonly MewProperty<string?> TitleProperty =
        MewProperty<string?>.Register<NaiveDivider>(
            nameof(Title),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="TitlePlacement"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveTitlePlacement> TitlePlacementProperty =
        MewProperty<NaiveTitlePlacement>.Register<NaiveDivider>(
            nameof(TitlePlacement),
            NaiveTitlePlacement.Center,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDivider"/> class.
    /// </summary>
    public NaiveDivider()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
        FontWeight = FontWeight.Medium;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDivider"/> class with an inline title.
    /// </summary>
    /// <param name="title">
    /// Optional divider title text.
    /// </param>
    /// <param name="placement">
    /// Horizontal placement for <paramref name="title"/>.
    /// </param>
    public NaiveDivider(string title, NaiveTitlePlacement placement = NaiveTitlePlacement.Center)
        : this()
    {
        Title = title;
        TitlePlacement = placement;
    }

    /// <summary>
    /// Gets or sets whether the divider draws horizontally or vertically.
    /// </summary>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the divider line uses dashes.
    /// </summary>
    public bool IsDashed
    {
        get => GetValue(IsDashedProperty);
        set => SetValue(IsDashedProperty, value);
    }

    /// <summary>
    /// Gets or sets optional inline title text for horizontal dividers.
    /// </summary>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets horizontal alignment for <see cref="Title"/>.
    /// </summary>
    public NaiveTitlePlacement TitlePlacement
    {
        get => GetValue(TitlePlacementProperty);
        set => SetValue(TitlePlacementProperty, value);
    }

    /// <summary>
    /// Configures <see cref="Orientation"/> as vertical fluently.
    /// </summary>
    /// <returns>
    /// The current <see cref="NaiveDivider"/> instance.
    /// </returns>
    public NaiveDivider Vertical()
    {
        Orientation = Orientation.Vertical;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Stretch;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsDashed"/> fluently.
    /// </summary>
    /// <param name="dashed">
    /// Whether to draw a dashed line.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDivider"/> instance.
    /// </returns>
    public NaiveDivider Dashed(bool dashed = true)
    {
        IsDashed = dashed;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Title"/> and <see cref="TitlePlacement"/> fluently.
    /// </summary>
    /// <param name="title">
    /// Inline title text.
    /// </param>
    /// <param name="placement">
    /// Horizontal title placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDivider"/> instance.
    /// </returns>
    public NaiveDivider WithTitle(
        string title,
        NaiveTitlePlacement placement = NaiveTitlePlacement.Center
    )
    {
        Title = title;
        TitlePlacement = placement;
        return this;
    }

    /// <summary>
    /// Measures the divider height or width depending on orientation and presence of a title.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired divider size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (Orientation == Orientation.Vertical)
        {
            return new Size(9.0, 16.0);
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            return new Size(16.0, 16.0);
        }

        Size titleSize = MeasureEngineText(
            Title.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );
        return new Size(
            titleSize.Width + 48.0,
            Math.Max(22.0, Math.Ceiling(titleSize.Height) + 4.0)
        );
    }

    /// <summary>
    /// Renders the solid or dashed divider segments and optional inline title.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color lineColor = palette.Divider;
        double thickness = NaiveTheme.Metrics.DividerThickness;

        if (Orientation == Orientation.Vertical)
        {
            double x =
                Bounds.Width <= 2.0
                    ? Bounds.X + Bounds.Width * 0.5
                    : Math.Round(Bounds.X + Bounds.Width * 0.5) + 0.5;
            DrawSegment(
                context,
                new Point(x, Bounds.Y),
                new Point(x, Bounds.Y + Bounds.Height),
                lineColor,
                thickness
            );
            return;
        }

        double y =
            Bounds.Height <= 2.0
                ? Bounds.Y + Bounds.Height * 0.5
                : Math.Round(Bounds.Y + Bounds.Height * 0.5) + 0.5;
        if (string.IsNullOrWhiteSpace(Title))
        {
            DrawSegment(
                context,
                new Point(Bounds.X, y),
                new Point(Bounds.X + Bounds.Width, y),
                lineColor,
                thickness
            );
            return;
        }

        // Measure title width and partition horizontal line into left and right segments.
        Size titleSize = MeasureEngineText(
            Title.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );
        const double gap = 12.0;
        double titleWidth = Math.Min(titleSize.Width, Math.Max(0, Bounds.Width - gap * 2.0));

        double titleX = TitlePlacement switch
        {
            NaiveTitlePlacement.Left => Bounds.X + Math.Min(28.0, Bounds.Width * 0.1) + gap,
            NaiveTitlePlacement.Right => Bounds.X
                + Bounds.Width
                - Math.Min(28.0, Bounds.Width * 0.1)
                - gap
                - titleWidth,
            _ => Bounds.X + (Bounds.Width - titleWidth) * 0.5,
        };

        double leftEnd = titleX - gap;
        double rightStart = titleX + titleWidth + gap;

        if (leftEnd > Bounds.X)
        {
            DrawSegment(
                context,
                new Point(Bounds.X, y),
                new Point(leftEnd, y),
                lineColor,
                thickness
            );
        }

        if (rightStart < Bounds.X + Bounds.Width)
        {
            DrawSegment(
                context,
                new Point(rightStart, y),
                new Point(Bounds.X + Bounds.Width, y),
                lineColor,
                thickness
            );
        }

        Rect textRect = new(titleX, Bounds.Y, titleWidth + 2.0, Bounds.Height);
        DrawEngineText(
            context,
            Title.AsSpan(),
            textRect,
            palette.Text1,
            TextAlignment.Center,
            TextAlignment.Center,
            TextWrapping.NoWrap,
            TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Draws a single solid or dashed line segment.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="start">
    /// Segment start point.
    /// </param>
    /// <param name="end">
    /// Segment end point.
    /// </param>
    /// <param name="color">
    /// Stroke color.
    /// </param>
    /// <param name="thickness">
    /// Stroke thickness in DIPs.
    /// </param>
    private void DrawSegment(
        IGraphicsContext context,
        Point start,
        Point end,
        Color color,
        double thickness
    )
    {
        if (IsDashed)
        {
            context.DrawLine(start, end, new Pen(color, thickness, DashedStrokeStyle));
        }
        else
        {
            context.DrawLine(start, end, color, thickness, pixelSnap: true);
        }
    }
}
