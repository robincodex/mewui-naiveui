using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI progress indicator supporting linear bars (with processing shimmer), circular rings,
/// open-bottom dashboard gauges, and concentric multiple-circle rings.
/// </summary>
/// <remarks>
/// Mirrors <c>n-progress</c> from NaiveUI with <see cref="NaiveProgressType.Line"/>,
/// <see cref="NaiveProgressType.Circle"/>, <see cref="NaiveProgressType.Dashboard"/>, and
/// <see cref="NaiveProgressType.MultipleCircle"/> modes, semantic colors, custom rail/fill/text overrides,
/// custom radii, custom indicator formatters, and VSync processing animation.
/// </remarks>
public class NaiveProgress : Control
{
    /// <summary>
    /// Shared rounded stroke style reused across circular, dashboard, and multiple-circle progress arcs.
    /// </summary>
    private static readonly StrokeStyle RoundedCapStyle = new()
    {
        LineCap = StrokeLineCap.Round,
        LineJoin = StrokeLineJoin.Round,
    };

    /// <summary>
    /// Cycle period in seconds for the linear <see cref="Processing"/> shimmer wave.
    /// </summary>
    private const double ProcessingPeriodSeconds = 2.0;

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
    /// Identifies the <see cref="Processing"/> property.
    /// </summary>
    public static readonly MewProperty<bool> ProcessingProperty =
        MewProperty<bool>.Register<NaiveProgress>(
            nameof(Processing),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="GapDegree"/> property.
    /// </summary>
    public static readonly MewProperty<double> GapDegreeProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(GapDegree),
            75.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="GapOffsetDegree"/> property.
    /// </summary>
    public static readonly MewProperty<double> GapOffsetDegreeProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(GapOffsetDegree),
            0.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="OffsetDegree"/> property.
    /// </summary>
    public static readonly MewProperty<double> OffsetDegreeProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(OffsetDegree),
            0.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CircleGap"/> property.
    /// </summary>
    public static readonly MewProperty<double> CircleGapProperty =
        MewProperty<double>.Register<NaiveProgress>(
            nameof(CircleGap),
            4.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Unit"/> property.
    /// </summary>
    public static readonly MewProperty<string> UnitProperty =
        MewProperty<string>.Register<NaiveProgress>(
            nameof(Unit),
            "%",
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Backing field for <see cref="ColorOverride"/>.
    /// </summary>
    private Color? _colorOverride;

    /// <summary>
    /// Backing field for <see cref="RailColorOverride"/>.
    /// </summary>
    private Color? _railColorOverride;

    /// <summary>
    /// Backing field for <see cref="IndicatorTextColor"/>.
    /// </summary>
    private Color? _indicatorTextColor;

    /// <summary>
    /// Backing field for <see cref="BorderRadiusOverride"/>.
    /// </summary>
    private double? _borderRadiusOverride;

    /// <summary>
    /// Backing field for <see cref="FillBorderRadiusOverride"/>.
    /// </summary>
    private double? _fillBorderRadiusOverride;

    /// <summary>
    /// Backing field for <see cref="Percentages"/>.
    /// </summary>
    private IReadOnlyList<double>? _percentages;

    /// <summary>
    /// Backing field for <see cref="RingColors"/>.
    /// </summary>
    private IReadOnlyList<Color>? _ringColors;

    /// <summary>
    /// Backing field for <see cref="FormatIndicator"/>.
    /// </summary>
    private Func<double, string>? _formatIndicator;

    /// <summary>
    /// Whether this control is currently attached to a visual root.
    /// </summary>
    private bool _isAttached;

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
        set
        {
            SetValue(PercentageProperty, Math.Clamp(value, 0.0, 100.0));
            SyncProcessingSubscription();
        }
    }

    /// <summary>
    /// Gets or sets the progress geometry mode (Line, Circle, Dashboard, or MultipleCircle).
    /// </summary>
    public NaiveProgressType ProgressType
    {
        get => GetValue(ProgressTypeProperty);
        set
        {
            SetValue(ProgressTypeProperty, value);
            HorizontalAlignment = IsCircularType(value)
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Stretch;
            SyncProcessingSubscription();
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
    /// Gets or sets a value indicating whether the percentage or status indicator is displayed.
    /// </summary>
    public bool ShowIndicator
    {
        get => IndicatorPlacement != NaiveProgressIndicatorPlacement.None;
        set
        {
            if (!value)
            {
                IndicatorPlacement = NaiveProgressIndicatorPlacement.None;
            }
            else if (IndicatorPlacement == NaiveProgressIndicatorPlacement.None)
            {
                IndicatorPlacement = NaiveProgressIndicatorPlacement.Outside;
            }
        }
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
    /// Gets or sets the outer diameter in DIPs for circular, dashboard, and multiple-circle modes.
    /// </summary>
    public double CircleDiameter
    {
        get => GetValue(CircleDiameterProperty);
        set => SetValue(CircleDiameterProperty, Math.Max(32.0, value));
    }

    /// <summary>
    /// Gets or sets the stroke thickness in DIPs for circular, dashboard, and multiple-circle rings.
    /// </summary>
    public double CircleStrokeWidth
    {
        get => GetValue(CircleStrokeWidthProperty);
        set => SetValue(CircleStrokeWidthProperty, Math.Max(2.0, value));
    }

    /// <summary>
    /// Gets or sets a value indicating whether to animate NaiveUI's processing shimmer wave on linear bars.
    /// </summary>
    public bool Processing
    {
        get => GetValue(ProcessingProperty);
        set
        {
            SetValue(ProcessingProperty, value);
            SyncProcessingSubscription();
        }
    }

    /// <summary>
    /// Gets or sets the open gap angle in degrees for <see cref="NaiveProgressType.Dashboard"/> (default <c>75</c>).
    /// </summary>
    public double GapDegree
    {
        get => GetValue(GapDegreeProperty);
        set => SetValue(GapDegreeProperty, Math.Clamp(value, 0.0, 295.0));
    }

    /// <summary>
    /// Gets or sets the rotation offset in degrees for the dashboard open gap (default <c>0</c>, bottom-centered).
    /// </summary>
    public double GapOffsetDegree
    {
        get => GetValue(GapOffsetDegreeProperty);
        set => SetValue(GapOffsetDegreeProperty, value);
    }

    /// <summary>
    /// Gets or sets the starting angle offset in degrees for <see cref="NaiveProgressType.Circle"/> and <see cref="NaiveProgressType.MultipleCircle"/>.
    /// </summary>
    public double OffsetDegree
    {
        get => GetValue(OffsetDegreeProperty);
        set => SetValue(OffsetDegreeProperty, value);
    }

    /// <summary>
    /// Gets or sets the spacing in DIPs between concentric rings in <see cref="NaiveProgressType.MultipleCircle"/>.
    /// </summary>
    public double CircleGap
    {
        get => GetValue(CircleGapProperty);
        set => SetValue(CircleGapProperty, Math.Max(1.0, value));
    }

    /// <summary>
    /// Gets or sets the unit suffix appended to numeric progress labels (defaults to <c>"%"</c>).
    /// </summary>
    public string Unit
    {
        get => GetValue(UnitProperty);
        set => SetValue(UnitProperty, value ?? string.Empty);
    }

    /// <summary>
    /// Gets or sets an optional explicit active fill color overriding <see cref="Status"/>.
    /// </summary>
    public Color? ColorOverride
    {
        get => _colorOverride;
        set
        {
            _colorOverride = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit track rail color overriding the theme default.
    /// </summary>
    public Color? RailColorOverride
    {
        get => _railColorOverride;
        set
        {
            _railColorOverride = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit indicator text color override.
    /// </summary>
    public Color? IndicatorTextColor
    {
        get => _indicatorTextColor;
        set
        {
            _indicatorTextColor = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit corner radius in DIPs for the linear track rail.
    /// </summary>
    public double? BorderRadiusOverride
    {
        get => _borderRadiusOverride;
        set
        {
            _borderRadiusOverride = value.HasValue ? Math.Max(0.0, value.Value) : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit corner radius in DIPs for the filled linear progress segment.
    /// </summary>
    public double? FillBorderRadiusOverride
    {
        get => _fillBorderRadiusOverride;
        set
        {
            _fillBorderRadiusOverride = value.HasValue ? Math.Max(0.0, value.Value) : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the list of ring percentages (outermost to innermost) for <see cref="NaiveProgressType.MultipleCircle"/>.
    /// </summary>
    public IReadOnlyList<double>? Percentages
    {
        get => _percentages;
        set
        {
            _percentages = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets optional per-ring stroke colors for <see cref="NaiveProgressType.MultipleCircle"/>.
    /// </summary>
    public IReadOnlyList<Color>? RingColors
    {
        get => _ringColors;
        set
        {
            _ringColors = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom formatter for the rendered progress indicator label.
    /// </summary>
    public Func<double, string>? FormatIndicator
    {
        get => _formatIndicator;
        set
        {
            _formatIndicator = value;
            InvalidateVisual();
        }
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
    /// Progress geometry mode.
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
    /// Configures <see cref="ShowIndicator"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the indicator.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetShowIndicator(bool show)
    {
        ShowIndicator = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Processing"/> fluently.
    /// </summary>
    /// <param name="processing">
    /// Whether to animate the linear processing shimmer wave.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetProcessing(bool processing = true)
    {
        Processing = processing;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ColorOverride"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Explicit fill/arc color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetColor(Color? color)
    {
        ColorOverride = color;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RailColorOverride"/> fluently.
    /// </summary>
    /// <param name="railColor">
    /// Explicit rail background color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetRailColor(Color? railColor)
    {
        RailColorOverride = railColor;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IndicatorTextColor"/> fluently.
    /// </summary>
    /// <param name="textColor">
    /// Explicit indicator text color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetIndicatorTextColor(Color? textColor)
    {
        IndicatorTextColor = textColor;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TrackHeight"/> fluently.
    /// </summary>
    /// <param name="height">
    /// Linear track height in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetTrackHeight(double height)
    {
        TrackHeight = height;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CircleDiameter"/> and optional <see cref="CircleStrokeWidth"/> fluently.
    /// </summary>
    /// <param name="diameter">
    /// Outer ring diameter in DIPs.
    /// </param>
    /// <param name="strokeWidth">
    /// Optional ring stroke width in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetCircleMetrics(double diameter, double? strokeWidth = null)
    {
        CircleDiameter = diameter;
        if (strokeWidth.HasValue)
        {
            CircleStrokeWidth = strokeWidth.Value;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="BorderRadiusOverride"/> and optional <see cref="FillBorderRadiusOverride"/> fluently.
    /// </summary>
    /// <param name="borderRadius">
    /// Track rail corner radius in DIPs.
    /// </param>
    /// <param name="fillBorderRadius">
    /// Optional filled bar corner radius in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetBorderRadius(double borderRadius, double? fillBorderRadius = null)
    {
        BorderRadiusOverride = borderRadius;
        FillBorderRadiusOverride = fillBorderRadius;
        return this;
    }

    /// <summary>
    /// Configures <see cref="GapDegree"/> and optional <see cref="GapOffsetDegree"/> fluently for dashboard mode.
    /// </summary>
    /// <param name="gapDegree">
    /// Open gap angle in degrees.
    /// </param>
    /// <param name="gapOffsetDegree">
    /// Optional rotation offset for the gap in degrees.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetGap(double gapDegree, double gapOffsetDegree = 0.0)
    {
        GapDegree = gapDegree;
        GapOffsetDegree = gapOffsetDegree;
        return this;
    }

    /// <summary>
    /// Configures <see cref="OffsetDegree"/> fluently.
    /// </summary>
    /// <param name="offsetDegree">
    /// Starting angle offset in degrees.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetOffsetDegree(double offsetDegree)
    {
        OffsetDegree = offsetDegree;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Percentages"/> and optional <see cref="RingColors"/> fluently for multiple-circle mode.
    /// </summary>
    /// <param name="percentages">
    /// Ordered ring percentage values (outermost first).
    /// </param>
    /// <param name="colors">
    /// Optional per-ring colors.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetMultipleCircles(
        IReadOnlyList<double> percentages,
        IReadOnlyList<Color>? colors = null
    )
    {
        ProgressType = NaiveProgressType.MultipleCircle;
        Percentages = percentages;
        RingColors = colors;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CircleGap"/> fluently.
    /// </summary>
    /// <param name="gap">
    /// Ring spacing in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetCircleGap(double gap)
    {
        CircleGap = gap;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Unit"/> fluently.
    /// </summary>
    /// <param name="unit">
    /// Unit suffix appended to percentages.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetUnit(string unit)
    {
        Unit = unit;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FormatIndicator"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Custom indicator text formatter.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveProgress"/> instance.
    /// </returns>
    public NaiveProgress SetFormatIndicator(Func<double, string>? formatter)
    {
        FormatIndicator = formatter;
        return this;
    }

    /// <summary>
    /// Subscribes or unsubscribes from <see cref="NaiveSpinClock"/> when attached to or detached from a visual root.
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
        _isAttached = newRoot is not null;
        SyncProcessingSubscription();
    }

    /// <summary>
    /// Unsubscribes from the shared animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Measures the progress indicator for linear, circular, dashboard, or multiple-circle geometry.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (IsCircularType(ProgressType))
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
    /// Renders the progress indicator using the configured geometry mode and active theme palette.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color activeColor = ResolveFillColor(palette);
        Color railColor = _railColorOverride ?? palette.ProgressRail;

        switch (ProgressType)
        {
            case NaiveProgressType.Circle:
                RenderCircle(context, palette, activeColor, railColor);
                break;

            case NaiveProgressType.Dashboard:
                RenderDashboard(context, palette, activeColor, railColor);
                break;

            case NaiveProgressType.MultipleCircle:
                RenderMultipleCircle(context, palette, activeColor, railColor);
                break;

            case NaiveProgressType.Line:
            default:
                RenderLine(context, palette, activeColor, railColor);
                break;
        }
    }

    /// <summary>
    /// Formats the active percentage readout using <see cref="FormatIndicator"/> or <see cref="Unit"/>.
    /// </summary>
    /// <param name="percentage">
    /// Progress percentage in <c>[0, 100]</c>.
    /// </param>
    /// <returns>
    /// Formatted label string.
    /// </returns>
    internal string FormatLabel(double percentage) =>
        _formatIndicator is not null
            ? _formatIndicator(percentage)
            : $"{Math.Round(percentage):0}{Unit}";

    /// <summary>
    /// Determines whether <paramref name="type"/> uses square circular layout bounds.
    /// </summary>
    /// <param name="type">
    /// Progress geometry mode.
    /// </param>
    /// <returns>
    /// <c>true</c> for Circle, Dashboard, or MultipleCircle; otherwise <c>false</c>.
    /// </returns>
    private static bool IsCircularType(NaiveProgressType type) =>
        type
            is NaiveProgressType.Circle
                or NaiveProgressType.Dashboard
                or NaiveProgressType.MultipleCircle;

    /// <summary>
    /// Computes perceived luminance contrast text color against a filled bar background.
    /// </summary>
    /// <param name="background">
    /// Filled bar background color.
    /// </param>
    /// <returns>
    /// Dark ink on light fills, or pure white on dark/vivid fills.
    /// </returns>
    private static Color ResolveInsideContrastColor(Color background)
    {
        double luminance = 0.299 * background.R + 0.587 * background.G + 0.114 * background.B;
        return luminance > 165.0 ? Color.FromHex("#1F2225") : Color.FromHex("#FFFFFF");
    }

    /// <summary>
    /// Synchronizes subscription to <see cref="NaiveSpinClock"/> for linear <see cref="Processing"/> animations.
    /// </summary>
    private void SyncProcessingSubscription()
    {
        bool shouldAnimate =
            _isAttached && Processing && ProgressType == NaiveProgressType.Line && Percentage > 0.0;
        if (shouldAnimate)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }

    /// <summary>
    /// Renders a horizontal linear progress track, filled pill, optional processing shimmer, and percentage/status indicator.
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
    /// <param name="railColor">
    /// Track rail background color.
    /// </param>
    private void RenderLine(
        IGraphicsContext context,
        NaivePalette palette,
        Color activeColor,
        Color railColor
    )
    {
        double ratio = Percentage / 100.0;
        bool hasOutsideIndicator = IndicatorPlacement == NaiveProgressIndicatorPlacement.Outside;
        bool hasInsideIndicator = IndicatorPlacement == NaiveProgressIndicatorPlacement.Inside;
        const double indicatorGap = 8.0;
        string label = FormatLabel(Percentage);
        double indicatorWidth = Math.Max(42.0, label.Length * 7.8 + 4.0);

        double trackWidth = hasOutsideIndicator
            ? Math.Max(0.0, Bounds.Width - indicatorWidth - indicatorGap)
            : Bounds.Width;
        double trackHeight = hasInsideIndicator ? Math.Max(18.0, TrackHeight) : TrackHeight;
        double trackY = Bounds.Y + (Bounds.Height - trackHeight) * 0.5;
        double railRadius = _borderRadiusOverride ?? (trackHeight * 0.5);
        double fillRadius = _fillBorderRadiusOverride ?? railRadius;

        Rect railRect = new(Bounds.X, trackY, trackWidth, trackHeight);
        context.FillRoundedRectangle(railRect, railRadius, railRadius, railColor);

        double fillWidth = trackWidth * ratio;
        if (fillWidth > 0.5)
        {
            double clampedFill = Math.Min(
                trackWidth,
                Math.Max(Math.Min(trackWidth, fillRadius * 2.0), fillWidth)
            );
            Rect fillRect = new(Bounds.X, trackY, clampedFill, trackHeight);
            context.FillRoundedRectangle(fillRect, fillRadius, fillRadius, activeColor);

            // Draw NaiveUI's translucent sweep shimmer while Processing is active.
            if (Processing && fillRect.Width > 4.0)
            {
                double phase =
                    (NaiveSpinClock.ElapsedSeconds % ProcessingPeriodSeconds)
                    / ProcessingPeriodSeconds;
                double eased = 1.0 - Math.Pow(1.0 - phase, 2.0);
                double shimmerWidth = fillRect.Width * eased;
                double alpha = (1.0 - phase) * 0.42;
                if (shimmerWidth > 1.0 && alpha > 0.01)
                {
                    Color shimmerColor = Color.FromArgb(
                        (byte)Math.Clamp(alpha * 255.0, 0.0, 255.0),
                        255,
                        255,
                        255
                    );
                    Rect shimmerRect = new(fillRect.X, fillRect.Y, shimmerWidth, fillRect.Height);
                    context.FillRoundedRectangle(shimmerRect, fillRadius, fillRadius, shimmerColor);
                }
            }

            if (hasInsideIndicator && fillRect.Width >= 30.0)
            {
                Color labelColor = _indicatorTextColor ?? ResolveInsideContrastColor(activeColor);
                Rect labelRect = new(
                    fillRect.X,
                    fillRect.Y,
                    Math.Max(0.0, fillRect.Width - 6.0),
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
            bool showStatusIcon =
                _formatIndicator is null
                && Status is NaiveStatus.Success or NaiveStatus.Warning or NaiveStatus.Error;
            if (showStatusIcon)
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
                Rect labelRect = new(indX, Bounds.Y, indicatorWidth, Bounds.Height);
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    label,
                    labelRect,
                    _indicatorTextColor ?? palette.Text2,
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
    /// Renders a circular progress rail, active sweep arc starting from 12 o'clock (plus <see cref="OffsetDegree"/>), and centered indicator.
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
    /// <param name="railColor">
    /// Track rail stroke color.
    /// </param>
    private void RenderCircle(
        IGraphicsContext context,
        NaivePalette palette,
        Color activeColor,
        Color railColor
    )
    {
        double diameter = Math.Min(Bounds.Width, Bounds.Height);
        double stroke = Math.Min(CircleStrokeWidth, diameter * 0.2);
        double cx = Bounds.X + Bounds.Width * 0.5;
        double cy = Bounds.Y + Bounds.Height * 0.5;
        double radius = Math.Max(1.0, (diameter - stroke) * 0.5);

        // Draw full background rail ring.
        Rect ellipseRect = new(cx - radius, cy - radius, radius * 2.0, radius * 2.0);
        context.DrawEllipse(ellipseRect, railColor, stroke);

        // Draw active progress arc clockwise from -90 degrees + OffsetDegree.
        double ratio = Percentage / 100.0;
        if (ratio >= 0.999)
        {
            context.DrawEllipse(ellipseRect, activeColor, stroke);
        }
        else if (ratio > 0.001)
        {
            double startAngle = (-90.0 + OffsetDegree) * Math.PI / 180.0;
            double endAngle = startAngle + ratio * Math.PI * 2.0;
            DrawRoundedArc(context, cx, cy, radius, startAngle, endAngle, activeColor, stroke);
        }

        RenderCenterIndicator(context, palette, activeColor, diameter, cx, cy);
    }

    /// <summary>
    /// Renders an open-bottom dashboard gauge arc with configurable <see cref="GapDegree"/> and <see cref="GapOffsetDegree"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="activeColor">
    /// Stroke color of the active gauge arc.
    /// </param>
    /// <param name="railColor">
    /// Track rail stroke color.
    /// </param>
    private void RenderDashboard(
        IGraphicsContext context,
        NaivePalette palette,
        Color activeColor,
        Color railColor
    )
    {
        double diameter = Math.Min(Bounds.Width, Bounds.Height);
        double stroke = Math.Min(CircleStrokeWidth, diameter * 0.2);
        double cx = Bounds.X + Bounds.Width * 0.5;
        double cy = Bounds.Y + Bounds.Height * 0.5;
        double radius = Math.Max(1.0, (diameter - stroke) * 0.5);

        double gapDeg = Math.Clamp(GapDegree, 0.0, 295.0);
        double totalSweepDeg = 360.0 - gapDeg;
        // Center the open gap at bottom (+90 deg) shifted by GapOffsetDegree.
        double startDeg = 90.0 + gapDeg * 0.5 + GapOffsetDegree;
        double startRad = startDeg * Math.PI / 180.0;
        double fullEndRad = (startDeg + totalSweepDeg) * Math.PI / 180.0;

        // Draw open dashboard rail arc with rounded caps.
        DrawRoundedArc(context, cx, cy, radius, startRad, fullEndRad, railColor, stroke);

        double ratio = Percentage / 100.0;
        if (ratio > 0.001)
        {
            double activeEndRad = startRad + ratio * totalSweepDeg * Math.PI / 180.0;
            DrawRoundedArc(context, cx, cy, radius, startRad, activeEndRad, activeColor, stroke);
        }

        RenderCenterIndicator(context, palette, activeColor, diameter, cx, cy);
    }

    /// <summary>
    /// Renders concentric multiple-circle progress rings with per-ring colors and optional centered label.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="activeColor">
    /// Fallback stroke color when <see cref="RingColors"/> is unset.
    /// </param>
    /// <param name="railColor">
    /// Track rail stroke color.
    /// </param>
    private void RenderMultipleCircle(
        IGraphicsContext context,
        NaivePalette palette,
        Color activeColor,
        Color railColor
    )
    {
        double diameter = Math.Min(Bounds.Width, Bounds.Height);
        double cx = Bounds.X + Bounds.Width * 0.5;
        double cy = Bounds.Y + Bounds.Height * 0.5;

        IReadOnlyList<double> values = _percentages is { Count: > 0 } ? _percentages : [Percentage];
        double stroke = Math.Min(CircleStrokeWidth, diameter * 0.14);
        double ringStep = stroke + CircleGap;
        double outerRadius = Math.Max(2.0, (diameter - stroke) * 0.5);

        Color[] defaultColors = [palette.Info, palette.Success, palette.Warning, palette.Error];
        double startAngle = (-90.0 + OffsetDegree) * Math.PI / 180.0;

        for (int i = 0; i < values.Count; i++)
        {
            double radius = outerRadius - i * ringStep;
            if (radius <= stroke * 0.75)
            {
                break;
            }

            Color ringColor =
                _ringColors is not null && i < _ringColors.Count
                    ? _ringColors[i]
                    : (_colorOverride ?? defaultColors[i % defaultColors.Length]);

            Rect ellipseRect = new(cx - radius, cy - radius, radius * 2.0, radius * 2.0);
            context.DrawEllipse(ellipseRect, railColor, stroke);

            double ratio = Math.Clamp(values[i], 0.0, 100.0) / 100.0;
            if (ratio >= 0.999)
            {
                context.DrawEllipse(ellipseRect, ringColor, stroke);
            }
            else if (ratio > 0.001)
            {
                double endAngle = startAngle + ratio * Math.PI * 2.0;
                DrawRoundedArc(context, cx, cy, radius, startAngle, endAngle, ringColor, stroke);
            }
        }

        if (
            IndicatorPlacement != NaiveProgressIndicatorPlacement.None
            && _formatIndicator is not null
        )
        {
            string label = _formatIndicator(values[0]);
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                label,
                Bounds,
                _indicatorTextColor ?? palette.Text1,
                fontSize: Math.Clamp(diameter * 0.14, 11.0, 20.0),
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
    /// Draws the centered status icon or percentage readout inside circular and dashboard rings.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="activeColor">
    /// Active semantic color.
    /// </param>
    /// <param name="diameter">
    /// Ring outer diameter in DIPs.
    /// </param>
    /// <param name="cx">
    /// Center X coordinate.
    /// </param>
    /// <param name="cy">
    /// Center Y coordinate.
    /// </param>
    private void RenderCenterIndicator(
        IGraphicsContext context,
        NaivePalette palette,
        Color activeColor,
        double diameter,
        double cx,
        double cy
    )
    {
        if (IndicatorPlacement == NaiveProgressIndicatorPlacement.None)
        {
            return;
        }

        bool showStatusIcon =
            _formatIndicator is null
            && Status is NaiveStatus.Success or NaiveStatus.Warning or NaiveStatus.Error;
        if (showStatusIcon)
        {
            double iconSize = Math.Clamp(diameter * 0.28, 16.0, 36.0);
            Rect iconRect = new(cx - iconSize * 0.5, cy - iconSize * 0.5, iconSize, iconSize);
            NaiveIcons.Draw(context, NaiveIcons.FromStatus(Status), iconRect, activeColor);
        }
        else
        {
            string label = FormatLabel(Percentage);
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                label,
                Bounds,
                _indicatorTextColor ?? palette.Text1,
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
    /// Strokes a circular arc with rounded line caps and joins.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="cx">
    /// Center X coordinate.
    /// </param>
    /// <param name="cy">
    /// Center Y coordinate.
    /// </param>
    /// <param name="radius">
    /// Arc radius in DIPs.
    /// </param>
    /// <param name="startAngle">
    /// Clockwise start angle in radians.
    /// </param>
    /// <param name="endAngle">
    /// Clockwise end angle in radians.
    /// </param>
    /// <param name="color">
    /// Arc stroke color.
    /// </param>
    /// <param name="stroke">
    /// Stroke width in DIPs.
    /// </param>
    private static void DrawRoundedArc(
        IGraphicsContext context,
        double cx,
        double cy,
        double radius,
        double startAngle,
        double endAngle,
        Color color,
        double stroke
    )
    {
        PathGeometry arcPath = new();
        arcPath.Arc(cx, cy, radius, radius, startAngle, endAngle, counterClockwise: false);

        context.DrawPath(arcPath, new Pen(color, stroke, RoundedCapStyle));
    }

    /// <summary>
    /// Resolves the active bar or arc color for the configured <see cref="ColorOverride"/> or <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Resolved accent color (Info blue for Default progress bars, matching NaiveUI conventions).
    /// </returns>
    private Color ResolveFillColor(NaivePalette palette) =>
        _colorOverride
        ?? (Status == NaiveStatus.Default ? palette.Info : palette.GetSemanticColor(Status));
}
