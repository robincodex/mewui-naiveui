using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI progress indicator supporting linear bars (outside/inside/hidden percentage) and circular progress rings.
/// </summary>
/// <remarks>
/// Mirrors <c>反馈/进度条</c> and <c>反馈/进度圈</c> in the Sketch design library with semantic colors,
/// rounded caps, status icons, and configurable dimensions.
/// </remarks>
public class NaiveProgress : Control
{
    /// <summary>
    /// Identifies the <see cref="Percentage"/> property.
    /// </summary>
    public static readonly MewProperty<double> PercentageProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(Percentage),
            0.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ProgressType"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveProgressType> ProgressTypeProperty =
        MewProperty<NaiveProgressType>.Register<NaiveProgress>(
            nameof(ProgressType),
            NaiveProgressType.Line,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Status"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveStatus> StatusProperty =
        MewProperty<NaiveStatus>.Register<NaiveProgress>(
            nameof(Status),
            NaiveStatus.Default,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IndicatorPlacement"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveProgressIndicatorPlacement> IndicatorPlacementProperty =
        MewProperty<NaiveProgressIndicatorPlacement>.Register<NaiveProgress>(
            nameof(IndicatorPlacement),
            NaiveProgressIndicatorPlacement.Outside,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="TrackHeight"/> property.
    /// </summary>
    public static readonly MewProperty<double> TrackHeightProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(TrackHeight),
            8.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CircleDiameter"/> property.
    /// </summary>
    public static readonly MewProperty<double> CircleDiameterProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(CircleDiameter),
            120.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CircleStrokeWidth"/> property.
    /// </summary>
    public static readonly MewProperty<double> CircleStrokeWidthProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(CircleStrokeWidth),
            7.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveProgress"/> class.
    /// </summary>
    public NaiveProgress()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveProgress"/> class with an initial percentage and status.
    /// </summary>
    /// <param name="percentage">
    /// Progress value between 0 and 100.
    /// </param>
    /// <param name="status">
    /// Semantic progress color.
    /// </param>
    public NaiveProgress(double percentage, NaiveStatus status = NaiveStatus.Default)
        : this()
    {
        Percentage = percentage;
        Status = status;
    }

    /// <summary>
    /// Gets or sets the progress percentage clamped to the range <c>[0, 100]</c>.
    /// </summary>
    public double Percentage
    {
        get => GetValue(PercentageProperty);
        set => SetValue(PercentageProperty, Math.Clamp(value, 0.0, 100.0));
    }

    /// <summary>
    /// Gets or sets whether progress renders as a horizontal line or circular ring.
    /// </summary>
    public NaiveProgressType ProgressType
    {
        get => GetValue(ProgressTypeProperty);
        set
        {
            SetValue(ProgressTypeProperty, value);
            HorizontalAlignment =
                value == NaiveProgressType.Circle
                    ? HorizontalAlignment.Left
                    : HorizontalAlignment.Stretch;
        }
    }

    /// <summary>
    /// Gets or sets the semantic status color for the active progress arc or bar.
    /// </summary>
    public NaiveStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets where percentage or status indicators appear on linear progress bars.
    /// </summary>
    public NaiveProgressIndicatorPlacement IndicatorPlacement
    {
        get => GetValue(IndicatorPlacementProperty);
        set => SetValue(IndicatorPlacementProperty, value);
    }

    /// <summary>
    /// Gets or sets the linear progress bar height in DIPs (auto-expanded when indicator is inside).
    /// </summary>
    public double TrackHeight
    {
        get => GetValue(TrackHeightProperty);
        set => SetValue(TrackHeightProperty, Math.Max(4.0, value));
    }

    /// <summary>
    /// Gets or sets the outer diameter in DIPs when <see cref="ProgressType"/> is <see cref="NaiveProgressType.Circle"/>.
    /// </summary>
    public double CircleDiameter
    {
        get => GetValue(CircleDiameterProperty);
        set => SetValue(CircleDiameterProperty, Math.Max(32.0, value));
    }

    /// <summary>
    /// Gets or sets the stroke thickness in DIPs for circular progress rings.
    /// </summary>
    public double CircleStrokeWidth
    {
        get => GetValue(CircleStrokeWidthProperty);
        set => SetValue(CircleStrokeWidthProperty, Math.Max(2.0, value));
    }

    /// <summary>
    /// Configures <see cref="Percentage"/> fluently.
    /// </summary>
    /// <param name="percentage">
    /// Value between 0 and 100.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetPercentage(double percentage)
    {
        Percentage = percentage;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ProgressType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Line or Circle mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetType(NaiveProgressType type)
    {
        ProgressType = type;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IndicatorPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Indicator placement mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetIndicatorPlacement(NaiveProgressIndicatorPlacement placement)
    {
        IndicatorPlacement = placement;
        return this;
    }

    /// <summary>
    /// Measures the progress indicator for linear or circular geometry.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (ProgressType == NaiveProgressType.Circle)
        {
            return new Size(CircleDiameter, CircleDiameter);
        }

        double barHeight =
            IndicatorPlacement == NaiveProgressIndicatorPlacement.Inside
                ? Math.Max(18.0, TrackHeight)
                : Math.Max(
                    TrackHeight,
                    IndicatorPlacement == NaiveProgressIndicatorPlacement.None ? TrackHeight : 20.0
                );

        double width = double.IsInfinity(availableSize.Width) ? 240.0 : availableSize.Width;
        return new Size(Math.Max(60.0, width), barHeight);
    }

    /// <summary>
    /// Renders either the linear bar or the circular progress ring with percentage/status indicators.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color activeColor = ResolveFillColor(palette);

        if (ProgressType == NaiveProgressType.Circle)
        {
            RenderCircle(context, palette, activeColor);
        }
        else
        {
            RenderLine(context, palette, activeColor);
        }
    }

    /// <summary>
    /// Renders a horizontal linear progress track, filled pill, and optional percentage or status icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="activeColor">
    /// Fill color of the active progress segment.
    /// </param>
    private void RenderLine(IGraphicsContext context, NaivePalette palette, Color activeColor)
    {
        double ratio = Percentage / 100.0;
        bool hasOutsideIndicator = IndicatorPlacement == NaiveProgressIndicatorPlacement.Outside;
        bool hasInsideIndicator = IndicatorPlacement == NaiveProgressIndicatorPlacement.Inside;
        const double indicatorWidth = 42.0;
        const double indicatorGap = 8.0;

        double trackWidth = hasOutsideIndicator
            ? Math.Max(0, Bounds.Width - indicatorWidth - indicatorGap)
            : Bounds.Width;
        double trackHeight = hasInsideIndicator ? Math.Max(18.0, TrackHeight) : TrackHeight;
        double trackY = Bounds.Y + (Bounds.Height - trackHeight) * 0.5;
        double radius = trackHeight * 0.5;

        Rect railRect = new(Bounds.X, trackY, trackWidth, trackHeight);
        context.FillRoundedRectangle(railRect, radius, radius, palette.ProgressRail);

        double fillWidth = trackWidth * ratio;
        if (fillWidth > 0.5)
        {
            double clampedFill = Math.Max(Math.Min(trackWidth, trackHeight), fillWidth);
            Rect fillRect = new(Bounds.X, trackY, Math.Min(trackWidth, clampedFill), trackHeight);
            context.FillRoundedRectangle(fillRect, radius, radius, activeColor);

            if (hasInsideIndicator && fillRect.Width >= 30.0)
            {
                string label = $"{Math.Round(Percentage):0}%";
                Color labelColor = palette.IsDark
                    ? Color.FromHex("#000000")
                    : Color.FromHex("#FFFFFF");
                Rect labelRect = new(
                    fillRect.X,
                    fillRect.Y,
                    Math.Max(0, fillRect.Width - 6.0),
                    fillRect.Height
                );
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    label,
                    labelRect,
                    labelColor,
                    fontSize: 12.0,
                    horizontalAlignment: TextAlignment.Right,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
        }

        if (hasOutsideIndicator)
        {
            double indX = Bounds.X + trackWidth + indicatorGap;
            if (Status is NaiveStatus.Success or NaiveStatus.Warning or NaiveStatus.Error)
            {
                const double iconSize = 16.0;
                Rect iconRect = new(
                    indX,
                    Bounds.Y + (Bounds.Height - iconSize) * 0.5,
                    iconSize,
                    iconSize
                );
                NaiveIcons.Draw(context, NaiveIcons.FromStatus(Status), iconRect, activeColor);
            }
            else
            {
                string label = $"{Math.Round(Percentage):0}%";
                Rect labelRect = new(indX, Bounds.Y, indicatorWidth, Bounds.Height);
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    label,
                    labelRect,
                    palette.Text2,
                    fontSize: 13.0,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
        }
    }

    /// <summary>
    /// Renders a circular progress rail, active sweep arc starting from 12 o'clock, and centered indicator.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="activeColor">
    /// Stroke color of the active progress arc.
    /// </param>
    private void RenderCircle(IGraphicsContext context, NaivePalette palette, Color activeColor)
    {
        double diameter = Math.Min(Bounds.Width, Bounds.Height);
        double stroke = Math.Min(CircleStrokeWidth, diameter * 0.2);
        double cx = Bounds.X + Bounds.Width * 0.5;
        double cy = Bounds.Y + Bounds.Height * 0.5;
        double radius = Math.Max(1.0, (diameter - stroke) * 0.5);

        // Draw full background rail ring.
        Rect ellipseRect = new(cx - radius, cy - radius, radius * 2.0, radius * 2.0);
        context.DrawEllipse(ellipseRect, palette.ProgressRail, stroke);

        // Draw active progress arc clockwise from -90 degrees (top center).
        double ratio = Percentage / 100.0;
        if (ratio >= 0.999)
        {
            context.DrawEllipse(ellipseRect, activeColor, stroke);
        }
        else if (ratio > 0.001)
        {
            double startAngle = -Math.PI * 0.5;
            double endAngle = startAngle + ratio * Math.PI * 2.0;
            PathGeometry arcPath = new();
            arcPath.Arc(cx, cy, radius, radius, startAngle, endAngle, counterClockwise: false);

            StrokeStyle capStyle = new()
            {
                LineCap = StrokeLineCap.Round,
                LineJoin = StrokeLineJoin.Round,
            };
            context.DrawPath(arcPath, new Pen(activeColor, stroke, capStyle));
        }

        if (IndicatorPlacement == NaiveProgressIndicatorPlacement.None)
        {
            return;
        }

        // Draw centered status icon or percentage readout.
        if (Status is NaiveStatus.Success or NaiveStatus.Warning or NaiveStatus.Error)
        {
            double iconSize = Math.Clamp(diameter * 0.28, 16.0, 36.0);
            Rect iconRect = new(cx - iconSize * 0.5, cy - iconSize * 0.5, iconSize, iconSize);
            NaiveIcons.Draw(context, NaiveIcons.FromStatus(Status), iconRect, activeColor);
        }
        else
        {
            string label = $"{Math.Round(Percentage):0}%";
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                label,
                Bounds,
                palette.Text1,
                fontSize: Math.Clamp(diameter * 0.2, 12.0, 26.0),
                fontWeight: FontWeight.Medium,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Resolves the active bar or arc color for the configured <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Resolved accent color (Info blue for Default progress bars, matching NaiveUI conventions).
    /// </returns>
    private Color ResolveFillColor(NaivePalette palette) =>
        Status == NaiveStatus.Default ? palette.Info : palette.GetSemanticColor(Status);
}
