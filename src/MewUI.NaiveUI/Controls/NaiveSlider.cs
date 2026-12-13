using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Provides rendering state for a custom <see cref="NaiveSlider"/> handle drawn via <see cref="NaiveSlider.RenderThumb"/>.
/// </summary>
/// <param name="Index">
/// Zero-based handle index (<c>0</c> for single mode or range start; <c>1</c> for range end).
/// </param>
/// <param name="Value">
/// Current numerical value represented by this handle.
/// </param>
/// <param name="IsHovered">
/// Whether the pointer is currently hovering over this handle.
/// </param>
/// <param name="IsActive">
/// Whether this handle is currently being dragged.
/// </param>
/// <param name="IsFocused">
/// Whether this handle currently owns keyboard focus indication.
/// </param>
/// <param name="IsDisabled">
/// Whether the parent slider is disabled.
/// </param>
/// <param name="Palette">
/// Resolved active <see cref="NaivePalette"/> for the current Light or Dark theme.
/// </param>
public readonly record struct NaiveSliderThumbRenderContext(
    int Index,
    double Value,
    bool IsHovered,
    bool IsActive,
    bool IsFocused,
    bool IsDisabled,
    NaivePalette Palette
);

/// <summary>
/// NaiveUI slider input matching <c>n-slider</c> with single and dual-thumb range modes, discrete steps,
/// tick marks with active dots and labels, horizontal/vertical and reversed orientations, floating value
/// tooltips with directional carets, keyboard navigation, and custom thumb rendering.
/// </summary>
/// <remarks>
/// Mirrors <c>https://www.naiveui.com/zh-CN/components/slider</c>: 4px track rail, 18px elevated circular
/// handle, 8px bordered mark dots, smooth VSync hover transitions, mouse-captured drag gestures with
/// <see cref="DragStarted"/>/<see cref="DragEnded"/> lifecycle events, and scroll-aware overlay tooltips.
/// </remarks>
public class NaiveSlider : Control
{
    /// <summary>
    /// NaiveUI standard transition easing curve matching CSS <c>cubic-bezier(0.4, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Default preferred horizontal slider length when unconstrained in layout.
    /// </summary>
    private const double DefaultHorizontalLength = 220.0;

    /// <summary>
    /// Default preferred vertical slider length when unconstrained in layout.
    /// </summary>
    private const double DefaultVerticalLength = 180.0;

    /// <summary>
    /// Extra visual clearance on each side of the handle for drop shadows and focus halos.
    /// </summary>
    private const double HaloClearance = 3.0;

    /// <summary>
    /// Diameter of NaiveUI mark indicator dots along the track rail in DIPs.
    /// </summary>
    private const double DotDiameter = 8.0;

    /// <summary>
    /// Stroke thickness of mark indicator dot rings in DIPs.
    /// </summary>
    private const double DotBorderThickness = 2.0;

    /// <summary>
    /// Font size used for mark labels in DIPs.
    /// </summary>
    private const double MarkLabelFontSize = 12.5;

    /// <summary>
    /// Gap between the handle band and mark label text in DIPs.
    /// </summary>
    private const double MarkLabelGap = 6.0;

    /// <summary>
    /// Reserved line height for horizontal mark labels in DIPs.
    /// </summary>
    private const double MarkLabelLineHeight = 18.0;

    /// <summary>
    /// Numeric equality epsilon used to suppress spurious value change notifications.
    /// </summary>
    private const double ValueEpsilon = 1e-9;

    /// <summary>
    /// Identifies the <see cref="Minimum"/> property.
    /// </summary>
    public static readonly MewProperty<double> MinimumProperty =
        MewProperty<double>.Register<NaiveSlider>(
            nameof(Minimum),
            0.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Maximum"/> property.
    /// </summary>
    public static readonly MewProperty<double> MaximumProperty =
        MewProperty<double>.Register<NaiveSlider>(
            nameof(Maximum),
            100.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Step"/> property.
    /// </summary>
    public static readonly MewProperty<double> StepProperty =
        MewProperty<double>.Register<NaiveSlider>(
            nameof(Step),
            1.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="StepToMarks"/> property.
    /// </summary>
    public static readonly MewProperty<bool> StepToMarksProperty =
        MewProperty<bool>.Register<NaiveSlider>(
            nameof(StepToMarks),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsRange"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsRangeProperty =
        MewProperty<bool>.Register<NaiveSlider>(
            nameof(IsRange),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsVertical"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsVerticalProperty =
        MewProperty<bool>.Register<NaiveSlider>(
            nameof(IsVertical),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsReverse"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsReverseProperty =
        MewProperty<bool>.Register<NaiveSlider>(
            nameof(IsReverse),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="TooltipEnabled"/> property.
    /// </summary>
    public static readonly MewProperty<bool> TooltipEnabledProperty =
        MewProperty<bool>.Register<NaiveSlider>(
            nameof(TooltipEnabled),
            true,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ShowTooltip"/> property.
    /// </summary>
    public static readonly MewProperty<bool?> ShowTooltipProperty =
        MewProperty<bool?>.Register<NaiveSlider>(
            nameof(ShowTooltip),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="TooltipPlacement"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSliderTooltipPlacement?> TooltipPlacementProperty =
        MewProperty<NaiveSliderTooltipPlacement?>.Register<NaiveSlider>(
            nameof(TooltipPlacement),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="KeyboardEnabled"/> property.
    /// </summary>
    public static readonly MewProperty<bool> KeyboardEnabledProperty =
        MewProperty<bool>.Register<NaiveSlider>(
            nameof(KeyboardEnabled),
            true,
            MewPropertyOptions.None
        );

    /// <summary>
    /// Identifies the <see cref="Status"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveStatus> StatusProperty =
        MewProperty<NaiveStatus>.Register<NaiveSlider>(
            nameof(Status),
            NaiveStatus.Default,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="RailThickness"/> property.
    /// </summary>
    public static readonly MewProperty<double> RailThicknessProperty =
        MewProperty<double>.Register<NaiveSlider>(
            nameof(RailThickness),
            4.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="HandleSize"/> property.
    /// </summary>
    public static readonly MewProperty<double> HandleSizeProperty =
        MewProperty<double>.Register<NaiveSlider>(
            nameof(HandleSize),
            18.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="RailColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> RailColorProperty =
        MewProperty<Color?>.Register<NaiveSlider>(
            nameof(RailColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="FillColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> FillColorProperty =
        MewProperty<Color?>.Register<NaiveSlider>(
            nameof(FillColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="HandleColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> HandleColorProperty =
        MewProperty<Color?>.Register<NaiveSlider>(
            nameof(HandleColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ThumbIcon"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind> ThumbIconProperty =
        MewProperty<NaiveIconKind>.Register<NaiveSlider>(
            nameof(ThumbIcon),
            NaiveIconKind.None,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private double _value;

    /// <summary>
    /// Backing field for <see cref="RangeStart"/>.
    /// </summary>
    private double _rangeStart;

    /// <summary>
    /// Backing field for <see cref="RangeEnd"/>.
    /// </summary>
    private double _rangeEnd;

    /// <summary>
    /// Backing field for <see cref="Marks"/>.
    /// </summary>
    private IReadOnlyDictionary<double, string>? _marks;

    /// <summary>
    /// Backing field for <see cref="FormatTooltip"/>.
    /// </summary>
    private Func<double, string>? _formatTooltip;

    /// <summary>
    /// Backing field for <see cref="RenderThumb"/>.
    /// </summary>
    private Action<IGraphicsContext, Rect, NaiveSliderThumbRenderContext>? _renderThumb;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Currently dragged handle index (<c>-1</c> when idle, <c>0</c> for single/start, <c>1</c> for end).
    /// </summary>
    private int _draggingHandleIndex = -1;

    /// <summary>
    /// Currently hovered handle index (<c>-1</c> when none, <c>0</c> for single/start, <c>1</c> for end).
    /// </summary>
    private int _hoveredHandleIndex = -1;

    /// <summary>
    /// Active keyboard-focused handle index (<c>0</c> or <c>1</c> in range mode).
    /// </summary>
    private int _activeHandleIndex;

    /// <summary>
    /// Tracks whether the pointer is currently inside this slider.
    /// </summary>
    private bool _isPointerInside;

    /// <summary>
    /// Animated hover transition factor in <c>[0, 1]</c> driving rail/fill hover tinting.
    /// </summary>
    private double _hoverProgress;

    /// <summary>
    /// Active VSync animation clock driving <see cref="_hoverProgress"/>.
    /// </summary>
    private AnimationClock? _hoverClock;

    /// <summary>
    /// Window currently holding mouse capture during an active drag gesture.
    /// </summary>
    private Window? _captureWindow;

    /// <summary>
    /// Currently mounted tooltip overlay in the hosting window's <see cref="OverlayLayer"/>.
    /// </summary>
    private NaiveSliderTooltipOverlay? _tooltipOverlay;

    /// <summary>
    /// Window hosting <see cref="_tooltipOverlay"/>.
    /// </summary>
    private Window? _tooltipWindow;

    /// <summary>
    /// Ancestor <see cref="ScrollViewer"/> instances monitored to keep floating tooltips aligned during scrolling.
    /// </summary>
    private readonly List<ScrollViewer> _monitoredScrollViewers = [];

    /// <summary>
    /// Last arranged bounds recorded to detect layout shifts that require tooltip repainting.
    /// </summary>
    private Rect _lastArrangedBounds;

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes in single-thumb mode.
    /// </summary>
    public event Action<double>? ValueChanged;

    /// <summary>
    /// Occurs whenever <see cref="RangeStart"/> or <see cref="RangeEnd"/> changes in range mode.
    /// </summary>
    public event Action<double, double>? RangeValueChanged;

    /// <summary>
    /// Occurs when the user begins dragging a slider handle (mirrors NaiveUI <c>on-dragstart</c>).
    /// </summary>
    public event Action? DragStarted;

    /// <summary>
    /// Occurs when the user finishes dragging a slider handle (mirrors NaiveUI <c>on-dragend</c>).
    /// </summary>
    public event Action? DragEnded;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSlider"/> class.
    /// </summary>
    public NaiveSlider()
    {
        Focusable = true;
        Cursor = CursorType.Hand;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new single-thumb <see cref="NaiveSlider"/> with an initial value in the default <c>[0, 100]</c> range.
    /// </summary>
    /// <param name="value">
    /// Initial slider value.
    /// </param>
    public NaiveSlider(double value)
        : this(value, 0.0, 100.0) { }

    /// <summary>
    /// Initializes a new single-thumb <see cref="NaiveSlider"/> with an initial value and explicit bounds.
    /// </summary>
    /// <param name="value">
    /// Initial slider value.
    /// </param>
    /// <param name="minimum">
    /// Lower bound of the slider track.
    /// </param>
    /// <param name="maximum">
    /// Upper bound of the slider track.
    /// </param>
    public NaiveSlider(double value, double minimum, double maximum)
        : this()
    {
        SetValue(MinimumProperty, minimum);
        SetValue(MaximumProperty, Math.Max(minimum, maximum));
        _value = QuantizeValue(value);
        _rangeStart = _value;
        _rangeEnd = _value;
    }

    /// <summary>
    /// Initializes a new dual-thumb range <see cref="NaiveSlider"/> with initial start and end values.
    /// </summary>
    /// <param name="rangeValue">
    /// Initial lower and upper range values.
    /// </param>
    /// <param name="minimum">
    /// Lower bound of the slider track.
    /// </param>
    /// <param name="maximum">
    /// Upper bound of the slider track.
    /// </param>
    public NaiveSlider(
        (double Start, double End) rangeValue,
        double minimum = 0.0,
        double maximum = 100.0
    )
        : this()
    {
        SetValue(MinimumProperty, minimum);
        SetValue(MaximumProperty, Math.Max(minimum, maximum));
        SetValue(IsRangeProperty, true);
        double qStart = QuantizeValue(rangeValue.Start);
        double qEnd = QuantizeValue(rangeValue.End);
        _rangeStart = Math.Min(qStart, qEnd);
        _rangeEnd = Math.Max(qStart, qEnd);
        _value = _rangeEnd;
    }

    /// <summary>
    /// Gets or sets the current single-thumb slider value within <c>[Minimum, Maximum]</c>.
    /// </summary>
    public double Value
    {
        get => _value;
        set
        {
            double next = QuantizeValue(value);
            if (Math.Abs(_value - next) > ValueEpsilon)
            {
                _value = next;
                InvalidateVisual();
                RefreshTooltipOverlayVisual();
                ValueChanged?.Invoke(_value);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether dual-thumb range selection is active (mirrors NaiveUI <c>range</c>).
    /// </summary>
    public bool IsRange
    {
        get => GetValue(IsRangeProperty);
        set => SetValue(IsRangeProperty, value);
    }

    /// <summary>
    /// Gets or sets the lower handle value in range mode (<c>RangeStart &lt;= RangeEnd</c>).
    /// </summary>
    public double RangeStart
    {
        get => _rangeStart;
        set => SetRangeInternal(value, _rangeEnd, notify: true);
    }

    /// <summary>
    /// Gets or sets the upper handle value in range mode (<c>RangeStart &lt;= RangeEnd</c>).
    /// </summary>
    public double RangeEnd
    {
        get => _rangeEnd;
        set => SetRangeInternal(_rangeStart, value, notify: true);
    }

    /// <summary>
    /// Gets or sets both range bounds atomically as an ordered <c>(Start, End)</c> tuple.
    /// </summary>
    public (double Start, double End) RangeValue
    {
        get => (_rangeStart, _rangeEnd);
        set => SetRangeInternal(value.Start, value.End, notify: true);
    }

    /// <summary>
    /// Gets or sets the lower numerical bound of the slider track (defaults to <c>0</c>).
    /// </summary>
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// Gets or sets the upper numerical bound of the slider track (defaults to <c>100</c>).
    /// </summary>
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// Gets or sets the step increment granularity (defaults to <c>1</c>; values &lt;= 0 are coerced to <c>1</c>).
    /// </summary>
    public double Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value > 0.0 && double.IsFinite(value) ? value : 1.0);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the handle snaps exclusively to defined <see cref="Marks"/> keys
    /// (mirrors NaiveUI <c>step="mark"</c>).
    /// </summary>
    public bool StepToMarks
    {
        get => GetValue(StepToMarksProperty);
        set => SetValue(StepToMarksProperty, value);
    }

    /// <summary>
    /// Gets or sets optional tick marks keyed by track value with display labels rendered alongside the rail.
    /// </summary>
    public IReadOnlyDictionary<double, string>? Marks
    {
        get => _marks;
        set
        {
            _marks = value;
            if (StepToMarks)
            {
                ReclampValues(notify: false);
            }

            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the slider renders vertically (bottom-to-top by default).
    /// </summary>
    public bool IsVertical
    {
        get => GetValue(IsVerticalProperty);
        set => SetValue(IsVerticalProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether track direction is inverted (right-to-left horizontally or top-to-bottom vertically).
    /// </summary>
    public bool IsReverse
    {
        get => GetValue(IsReverseProperty);
        set => SetValue(IsReverseProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether floating value tooltips are enabled (mirrors NaiveUI <c>tooltip</c>).
    /// </summary>
    public bool TooltipEnabled
    {
        get => GetValue(TooltipEnabledProperty);
        set => SetValue(TooltipEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets tri-state tooltip visibility: <c>null</c> shows on hover/focus/drag, <c>true</c> always shows,
    /// and <c>false</c> suppresses tooltips (mirrors NaiveUI <c>show-tooltip</c>).
    /// </summary>
    public bool? ShowTooltip
    {
        get => GetValue(ShowTooltipProperty);
        set => SetValue(ShowTooltipProperty, value);
    }

    /// <summary>
    /// Gets or sets the preferred tooltip placement side, or <c>null</c> to use NaiveUI defaults
    /// (<see cref="NaiveSliderTooltipPlacement.Top"/> horizontally and <see cref="NaiveSliderTooltipPlacement.Right"/> vertically).
    /// </summary>
    public NaiveSliderTooltipPlacement? TooltipPlacement
    {
        get => GetValue(TooltipPlacementProperty);
        set => SetValue(TooltipPlacementProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom formatter producing tooltip display text from a handle value.
    /// </summary>
    public Func<double, string>? FormatTooltip
    {
        get => _formatTooltip;
        set
        {
            _formatTooltip = value;
            RefreshTooltipOverlayVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether keyboard arrow/Page/Home/End stepping is active (defaults to <c>true</c>).
    /// </summary>
    public bool KeyboardEnabled
    {
        get => GetValue(KeyboardEnabledProperty);
        set => SetValue(KeyboardEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets the semantic status accent color for the active track, active dots, and focus halo.
    /// </summary>
    public NaiveStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets the thickness of the slider track rail in DIPs (defaults to <c>4px</c>).
    /// </summary>
    public double RailThickness
    {
        get => GetValue(RailThicknessProperty);
        set => SetValue(RailThicknessProperty, Math.Max(2.0, value));
    }

    /// <summary>
    /// Gets or sets the diameter of the draggable slider handle in DIPs (defaults to <c>18px</c>).
    /// </summary>
    public double HandleSize
    {
        get => GetValue(HandleSizeProperty);
        set => SetValue(HandleSizeProperty, Math.Max(10.0, value));
    }

    /// <summary>
    /// Gets or sets an optional custom unfilled track rail color overriding the active theme token.
    /// </summary>
    public Color? RailColor
    {
        get => GetValue(RailColorProperty);
        set => SetValue(RailColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom active fill color overriding the active semantic/theme color.
    /// </summary>
    public Color? FillColor
    {
        get => GetValue(FillColorProperty);
        set => SetValue(FillColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom handle fill color overriding white.
    /// </summary>
    public Color? HandleColor
    {
        get => GetValue(HandleColorProperty);
        set => SetValue(HandleColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional built-in vector icon drawn centered inside the slider handle.
    /// </summary>
    public NaiveIconKind ThumbIcon
    {
        get => GetValue(ThumbIconProperty);
        set => SetValue(ThumbIconProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom thumb drawing delegate mirroring NaiveUI's <c>#thumb</c> slot.
    /// </summary>
    public Action<IGraphicsContext, Rect, NaiveSliderThumbRenderContext>? RenderThumb
    {
        get => _renderThumb;
        set
        {
            _renderThumb = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets a value indicating whether the user is currently dragging a handle.
    /// </summary>
    public bool IsDragging => _draggingHandleIndex >= 0;

    /// <summary>
    /// Gets a value indicating whether the floating tooltip overlay is currently mounted.
    /// </summary>
    internal bool IsTooltipOverlayMounted => _tooltipOverlay is not null;

    /// <summary>
    /// Configures <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Target single-thumb value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetValue(double value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRange"/> fluently.
    /// </summary>
    /// <param name="isRange">
    /// Whether dual-thumb range selection is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider Range(bool isRange = true)
    {
        IsRange = isRange;
        return this;
    }

    /// <summary>
    /// Enables range mode and configures <see cref="RangeStart"/> and <see cref="RangeEnd"/> atomically.
    /// </summary>
    /// <param name="start">
    /// Lower range bound.
    /// </param>
    /// <param name="end">
    /// Upper range bound.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetRangeValue(double start, double end)
    {
        IsRange = true;
        SetRangeInternal(start, end, notify: true);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Minimum"/> and <see cref="Maximum"/> atomically without intermediate clamping surprises.
    /// </summary>
    /// <param name="minimum">
    /// Lower track bound.
    /// </param>
    /// <param name="maximum">
    /// Upper track bound.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetBounds(double minimum, double maximum)
    {
        double clampedMax = Math.Max(minimum, maximum);
        SetValue(MinimumProperty, minimum);
        SetValue(MaximumProperty, clampedMax);
        ReclampValues(notify: false);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Step"/> fluently.
    /// </summary>
    /// <param name="step">
    /// Positive step increment size.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetStep(double step)
    {
        Step = step;
        return this;
    }

    /// <summary>
    /// Configures <see cref="StepToMarks"/> fluently (mirrors NaiveUI <c>step="mark"</c>).
    /// </summary>
    /// <param name="snapToMarks">
    /// Whether handles snap strictly to defined marks.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SnapToMarks(bool snapToMarks = true)
    {
        StepToMarks = snapToMarks;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Marks"/> fluently.
    /// </summary>
    /// <param name="marks">
    /// Dictionary mapping track values to mark label text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetMarks(IReadOnlyDictionary<double, string>? marks)
    {
        Marks = marks;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsVertical"/> fluently and adjusts default layout alignment for vertical display.
    /// </summary>
    /// <param name="vertical">
    /// Whether the slider renders vertically.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider Vertical(bool vertical = true)
    {
        IsVertical = vertical;
        if (vertical)
        {
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Stretch;
        }
        else
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Center;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="IsReverse"/> fluently.
    /// </summary>
    /// <param name="reverse">
    /// Whether track direction is reversed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider Reverse(bool reverse = true)
    {
        IsReverse = reverse;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TooltipEnabled"/> fluently.
    /// </summary>
    /// <param name="enabled">
    /// Whether floating value tooltips are enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider Tooltip(bool enabled = true)
    {
        TooltipEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowTooltip"/> fluently.
    /// </summary>
    /// <param name="show">
    /// <c>true</c> to always display tooltips, <c>false</c> to hide them, or <c>null</c> for hover/focus/drag behavior.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider AlwaysShowTooltip(bool? show = true)
    {
        ShowTooltip = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TooltipPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred tooltip placement side, or <c>null</c> for automatic orientation defaults.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetTooltipPlacement(NaiveSliderTooltipPlacement? placement)
    {
        TooltipPlacement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FormatTooltip"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Custom formatting delegate converting handle values to tooltip text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetFormatTooltip(Func<double, string>? formatter)
    {
        FormatTooltip = formatter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="KeyboardEnabled"/> fluently.
    /// </summary>
    /// <param name="enabled">
    /// Whether keyboard navigation is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider Keyboard(bool enabled = true)
    {
        KeyboardEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic status tint applied to the active track and dots.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures optional custom fill, rail, and handle colors fluently.
    /// </summary>
    /// <param name="fillColor">
    /// Optional custom active fill color.
    /// </param>
    /// <param name="railColor">
    /// Optional custom unfilled rail color.
    /// </param>
    /// <param name="handleColor">
    /// Optional custom handle fill color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetColors(
        Color? fillColor,
        Color? railColor = null,
        Color? handleColor = null
    )
    {
        FillColor = fillColor;
        RailColor = railColor;
        HandleColor = handleColor;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ThumbIcon"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Vector icon displayed inside the thumb.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetThumbIcon(NaiveIconKind icon)
    {
        ThumbIcon = icon;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderThumb"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom handle drawing callback.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider SetRenderThumb(
        Action<IGraphicsContext, Rect, NaiveSliderThumbRenderContext>? renderer
    )
    {
        RenderThumb = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="UIElement.IsEnabled"/> fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable the slider; <c>false</c> to enable it.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSlider"/> instance.
    /// </returns>
    public NaiveSlider Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        return this;
    }

    /// <summary>
    /// Formats a numerical handle value using <see cref="FormatTooltip"/> or clean invariant formatting.
    /// </summary>
    /// <param name="value">
    /// Numerical value to format.
    /// </param>
    /// <returns>
    /// Display string shown inside the value tooltip.
    /// </returns>
    public string FormatValue(double value)
    {
        if (_formatTooltip is not null)
        {
            return _formatTooltip(value) ?? string.Empty;
        }

        double normalized = Math.Abs(value) < ValueEpsilon ? 0.0 : value;
        return normalized.ToString("0.######", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Synchronizes tooltip overlay visibility for unit tests or programmatic window attachment.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window when running headless unit tests.
    /// </param>
    internal void SyncTooltipOverlay(Window? explicitWindow = null)
    {
        bool shouldShow = ShouldShowAnyTooltip();
        if (!shouldShow)
        {
            UnmountTooltipOverlay();
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            UnmountTooltipOverlay();
            return;
        }

        if (_tooltipOverlay is not null && _tooltipWindow == window)
        {
            _tooltipOverlay.InvalidateVisual();
            return;
        }

        UnmountTooltipOverlay();
        _tooltipWindow = window;
        _tooltipOverlay = new NaiveSliderTooltipOverlay(this, window);
        AttachScrollMonitors();
        window.OverlayLayer.Add(_tooltipOverlay);
        _tooltipOverlay.InvalidateVisual();
    }

    /// <summary>
    /// Quantizes and clamps a raw value according to current bounds, <see cref="Step"/>, and <see cref="StepToMarks"/>.
    /// </summary>
    /// <param name="raw">
    /// Candidate value.
    /// </param>
    /// <returns>
    /// Validated track value inside <c>[Minimum, Maximum]</c>.
    /// </returns>
    internal double QuantizeValue(double raw)
    {
        double min = Minimum;
        double max = Math.Max(min, Maximum);
        if (!double.IsFinite(raw))
        {
            raw = min;
        }

        double clamped = Math.Clamp(raw, min, max);
        if (Math.Abs(max - min) <= ValueEpsilon)
        {
            return min;
        }

        if (StepToMarks && _marks is { Count: > 0 })
        {
            double bestMark = clamped;
            double bestDistance = double.PositiveInfinity;
            bool found = false;
            foreach (double key in _marks.Keys)
            {
                if (!double.IsFinite(key) || key < min - ValueEpsilon || key > max + ValueEpsilon)
                {
                    continue;
                }

                double dist = Math.Abs(key - clamped);
                if (dist < bestDistance)
                {
                    bestDistance = dist;
                    bestMark = Math.Clamp(key, min, max);
                    found = true;
                }
            }

            if (found)
            {
                return bestMark;
            }
        }

        double step = Step;
        if (step <= 0.0 || !double.IsFinite(step))
        {
            return clamped;
        }

        double steps = Math.Round((clamped - min) / step, MidpointRounding.AwayFromZero);
        double snapped = Math.Clamp(min + steps * step, min, max);
        int decimals = Math.Max(GetDecimalPlaces(step), GetDecimalPlaces(min));
        if (decimals <= 10)
        {
            snapped = Math.Round(snapped, decimals, MidpointRounding.AwayFromZero);
        }

        return Math.Clamp(snapped, min, max);
    }

    /// <summary>
    /// Converts a handle value to its normalized track ratio in <c>[0, 1]</c>, honoring <see cref="IsReverse"/>.
    /// </summary>
    /// <param name="value">
    /// Track value.
    /// </param>
    /// <returns>
    /// Normalized axis progress where <c>0</c> is left (horizontal) or bottom (vertical) before reversal.
    /// </returns>
    internal double ValueToRatio(double value)
    {
        double min = Minimum;
        double max = Math.Max(min, Maximum);
        double span = max - min;
        double raw = span <= ValueEpsilon ? 0.0 : Math.Clamp((value - min) / span, 0.0, 1.0);
        return IsReverse ? 1.0 - raw : raw;
    }

    /// <summary>
    /// Converts a control-local point into its corresponding quantized track value.
    /// </summary>
    /// <param name="localPoint">
    /// Pointer position relative to this slider's top-left corner.
    /// </param>
    /// <returns>
    /// Quantized track value.
    /// </returns>
    internal double PointToValue(Point localPoint)
    {
        TrackGeometry g = ComputeLocalTrackGeometry(new Rect(0, 0, Bounds.Width, Bounds.Height));
        double min = Minimum;
        double max = Math.Max(min, Maximum);
        if (Math.Abs(max - min) <= ValueEpsilon)
        {
            return min;
        }

        double ratio;
        if (IsVertical)
        {
            double length = Math.Max(1.0, g.RailEnd - g.RailStart);
            // Vertical default goes bottom (min) to top (max); reverse flips to top -> bottom.
            double fromBottom = (g.RailEnd - localPoint.Y) / length;
            ratio = Math.Clamp(fromBottom, 0.0, 1.0);
        }
        else
        {
            double length = Math.Max(1.0, g.RailEnd - g.RailStart);
            ratio = Math.Clamp((localPoint.X - g.RailStart) / length, 0.0, 1.0);
        }

        if (IsReverse)
        {
            ratio = 1.0 - ratio;
        }

        double raw = min + ratio * (max - min);
        return QuantizeValue(raw);
    }

    /// <summary>
    /// Computes the handle center point in control-local coordinates for the requested handle index.
    /// </summary>
    /// <param name="handleIndex">
    /// <c>0</c> for single/range-start handle; <c>1</c> for range-end handle.
    /// </param>
    /// <returns>
    /// Handle center relative to this control's origin.
    /// </returns>
    internal Point GetLocalHandleCenter(int handleIndex)
    {
        TrackGeometry g = ComputeLocalTrackGeometry(new Rect(0, 0, Bounds.Width, Bounds.Height));
        double value = GetHandleValue(handleIndex);
        return ValueToPoint(value, g);
    }

    /// <summary>
    /// Returns the numerical value associated with a handle index.
    /// </summary>
    /// <param name="handleIndex">
    /// <c>0</c> for single/start; <c>1</c> for range end.
    /// </param>
    /// <returns>
    /// The handle's current value.
    /// </returns>
    internal double GetHandleValue(int handleIndex)
    {
        if (!IsRange)
        {
            return _value;
        }

        return handleIndex == 0 ? _rangeStart : _rangeEnd;
    }

    /// <summary>
    /// Determines whether the tooltip for a specific handle should currently be displayed.
    /// </summary>
    /// <param name="handleIndex">
    /// Handle index (<c>0</c> or <c>1</c>).
    /// </param>
    /// <returns>
    /// <c>true</c> if this handle's tooltip should be visible.
    /// </returns>
    internal bool ShouldShowTooltipForHandle(int handleIndex)
    {
        if (!TooltipEnabled || ShowTooltip == false || !IsVisible)
        {
            return false;
        }

        if (ShowTooltip == true)
        {
            return true;
        }

        if (!IsEffectivelyEnabled)
        {
            return false;
        }

        if (_draggingHandleIndex == handleIndex || _hoveredHandleIndex == handleIndex)
        {
            return true;
        }

        return IsFocused && _activeHandleIndex == handleIndex;
    }

    /// <summary>
    /// Resolves the effective tooltip placement side based on <see cref="TooltipPlacement"/> and <see cref="IsVertical"/>.
    /// </summary>
    /// <returns>
    /// Effective tooltip placement side.
    /// </returns>
    internal NaiveSliderTooltipPlacement ResolveTooltipPlacement()
    {
        if (TooltipPlacement.HasValue)
        {
            return TooltipPlacement.Value;
        }

        return IsVertical ? NaiveSliderTooltipPlacement.Right : NaiveSliderTooltipPlacement.Top;
    }

    /// <summary>
    /// Measures the slider rail, handle clearance, and optional mark labels in horizontal or vertical orientation.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired slider dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double bandThickness = Math.Max(HandleSize, RailThickness) + HaloClearance * 2.0;
        bool hasMarkLabels = HasAnyMarkLabels();

        if (IsVertical)
        {
            double width = bandThickness;
            if (hasMarkLabels)
            {
                double maxLabelWidth = MeasureMaxMarkLabelWidth();
                width += MarkLabelGap + maxLabelWidth + 4.0;
            }

            double height =
                !double.IsInfinity(availableSize.Height) && availableSize.Height > 0.0
                    ? Math.Min(availableSize.Height, DefaultVerticalLength)
                    : DefaultVerticalLength;

            if (!double.IsNaN(Height) && Height > 0.0)
            {
                height = Height;
            }

            return new Size(
                width + Padding.Left + Padding.Right,
                Math.Max(HandleSize + HaloClearance * 2.0, height) + Padding.Top + Padding.Bottom
            );
        }

        double desiredHeight = bandThickness;
        if (hasMarkLabels)
        {
            desiredHeight += MarkLabelGap + MarkLabelLineHeight;
        }

        double desiredWidth =
            !double.IsInfinity(availableSize.Width) && availableSize.Width > 0.0
                ? availableSize.Width
                : DefaultHorizontalLength;

        if (!double.IsNaN(Width) && Width > 0.0)
        {
            desiredWidth = Width;
        }

        return new Size(
            Math.Max(HandleSize + HaloClearance * 2.0, desiredWidth),
            desiredHeight + Padding.Top + Padding.Bottom
        );
    }

    /// <summary>
    /// Observes layout position updates so always-visible tooltip overlays repaint at the updated handle coordinates.
    /// </summary>
    /// <param name="bounds">
    /// Final arranged bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        base.ArrangeContent(bounds);
        if (bounds != _lastArrangedBounds)
        {
            _lastArrangedBounds = bounds;
            if (_tooltipOverlay is not null)
            {
                _tooltipOverlay.InvalidateVisual();
            }
            else if (_isAttached && ShouldShowAnyTooltip())
            {
                SyncTooltipOverlay();
            }
        }
    }

    /// <summary>
    /// Reacts to dependency property updates to keep values clamped, cursor accurate, and tooltip overlays synchronized.
    /// </summary>
    /// <param name="property">
    /// Changed property metadata.
    /// </param>
    protected override void OnMewPropertyChanged(MewProperty property)
    {
        base.OnMewPropertyChanged(property);

        if (
            property == MinimumProperty
            || property == MaximumProperty
            || property == StepProperty
            || property == StepToMarksProperty
        )
        {
            ReclampValues(notify: false);
            RefreshTooltipOverlayVisual();
        }
        else if (property == IsRangeProperty)
        {
            if (IsRange)
            {
                _rangeStart = QuantizeValue(_rangeStart);
                _rangeEnd = QuantizeValue(Math.Max(_rangeStart, _rangeEnd));
            }
            else
            {
                _activeHandleIndex = 0;
            }

            SyncTooltipOverlay();
        }
        else if (
            property == TooltipEnabledProperty
            || property == ShowTooltipProperty
            || property == TooltipPlacementProperty
            || property == IsVerticalProperty
            || property == IsReverseProperty
        )
        {
            SyncTooltipOverlay();
        }
        else if (property == IsEnabledProperty)
        {
            Cursor = IsEffectivelyEnabled ? CursorType.Hand : CursorType.No;
            if (!IsEffectivelyEnabled)
            {
                CancelActiveDrag(raiseDragEnd: false);
                _hoveredHandleIndex = -1;
                _isPointerInside = false;
                StartHoverAnimation(0.0);
            }

            SyncTooltipOverlay();
        }
    }

    /// <summary>
    /// Mounts always-on tooltips on visual tree attachment and tears down overlays, captures, and clocks on detachment.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        _isAttached = newRoot is not null;

        if (!_isAttached)
        {
            CancelActiveDrag(raiseDragEnd: false);
            StopHoverAnimation();
            _hoverProgress = 0.0;
            _hoveredHandleIndex = -1;
            _isPointerInside = false;
            UnmountTooltipOverlay();
        }
        else
        {
            Cursor = IsEffectivelyEnabled ? CursorType.Hand : CursorType.No;
            if (ShouldShowAnyTooltip())
            {
                // Defer mounting until the initial arrange populates real Bounds.
                if (Application.IsRunning)
                {
                    Application.Current.Dispatcher?.BeginInvoke(() =>
                    {
                        if (_isAttached)
                        {
                            SyncTooltipOverlay();
                        }
                    });
                }
                else
                {
                    SyncTooltipOverlay();
                }
            }
        }
    }

    /// <summary>
    /// Releases mouse capture, hover animation clocks, and tooltip overlays on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        CancelActiveDrag(raiseDragEnd: false);
        StopHoverAnimation();
        UnmountTooltipOverlay();
        base.OnDispose();
    }

    /// <summary>
    /// Refreshes active handle tooltip visibility when keyboard focus enters the slider.
    /// </summary>
    protected override void OnGotFocus()
    {
        base.OnGotFocus();
        InvalidateVisual();
        SyncTooltipOverlay();
    }

    /// <summary>
    /// Refreshes focus ring and tooltip visibility when keyboard focus leaves the slider.
    /// </summary>
    protected override void OnLostFocus()
    {
        base.OnLostFocus();
        InvalidateVisual();
        SyncTooltipOverlay();
    }

    /// <summary>
    /// Starts the smooth NaiveUI rail hover highlight when the pointer enters the slider.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (!IsEffectivelyEnabled)
        {
            Cursor = CursorType.No;
            return;
        }

        Cursor = CursorType.Hand;
        _isPointerInside = true;
        StartHoverAnimation(1.0);
    }

    /// <summary>
    /// Clears hover highlights and transient tooltips when the pointer leaves the slider (while not dragging).
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isPointerInside = false;
        if (_draggingHandleIndex < 0)
        {
            _hoveredHandleIndex = -1;
            StartHoverAnimation(0.0);
            InvalidateVisual();
            SyncTooltipOverlay();
        }
    }

    /// <summary>
    /// Begins handle dragging or jumps to the clicked track/mark position on left button press.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!IsEffectivelyEnabled || e.Button != MouseButton.Left)
        {
            return;
        }

        // Sample coordinates before any focus/event callback that could detach the control.
        Point localPos = e.GetPosition(this);
        Focus();

        int targetHandle = ResolveTargetHandleForPress(localPos, out bool directHandleHit);
        _activeHandleIndex = targetHandle;
        _draggingHandleIndex = targetHandle;
        _hoveredHandleIndex = targetHandle;

        // Capture pointer so drag remains smooth even when the cursor drifts outside Bounds.
        Window? window = NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is not null)
        {
            _captureWindow = window;
            window.CaptureMouse(this);
        }

        DragStarted?.Invoke();

        // Clicking the track or a mark moves the chosen handle immediately; clicking an existing handle keeps its value until dragged.
        if (!directHandleHit)
        {
            double clickedValue = ResolveClickTargetValue(localPos);
            ApplyHandleDragValue(clickedValue);
        }

        InvalidateVisual();
        SyncTooltipOverlay();
        e.Handled = true;
    }

    /// <summary>
    /// Updates hovered handle state or smoothly drags the active handle during pointer motion.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        Point localPos = e.GetPosition(this);
        if (_draggingHandleIndex >= 0)
        {
            double nextValue = PointToValue(localPos);
            ApplyHandleDragValue(nextValue);
            InvalidateVisual();
            RefreshTooltipOverlayVisual();
            e.Handled = true;
            return;
        }

        int hitHandle = HitTestHandle(localPos);
        if (hitHandle != _hoveredHandleIndex)
        {
            _hoveredHandleIndex = hitHandle;
            InvalidateVisual();
            SyncTooltipOverlay();
        }
    }

    /// <summary>
    /// Completes an active handle drag gesture, releases mouse capture, and invokes <see cref="DragEnded"/>.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_draggingHandleIndex < 0 || e.Button != MouseButton.Left)
        {
            return;
        }

        Point localPos = _isAttached ? e.GetPosition(this) : default;
        CancelActiveDrag(raiseDragEnd: true);

        if (_isAttached)
        {
            _hoveredHandleIndex = _isPointerInside ? HitTestHandle(localPos) : -1;
            if (!_isPointerInside)
            {
                StartHoverAnimation(0.0);
            }

            InvalidateVisual();
            SyncTooltipOverlay();
        }

        e.Handled = true;
    }

    /// <summary>
    /// Adjusts the active handle value via keyboard arrows, PageUp/PageDown, and Home/End when <see cref="KeyboardEnabled"/> is <c>true</c>.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEffectivelyEnabled || !KeyboardEnabled)
        {
            return;
        }

        double current = GetHandleValue(_activeHandleIndex);
        double? next = ComputeKeyboardTargetValue(current, e.Key);
        if (!next.HasValue)
        {
            return;
        }

        ApplyHandleValue(_activeHandleIndex, next.Value);
        InvalidateVisual();
        SyncTooltipOverlay();
        e.Handled = true;
    }

    /// <summary>
    /// Renders the NaiveUI slider rail, active fill bar, mark dots, mark labels, elevated circular handles,
    /// focus halos, and optional icons or custom thumbs.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        bool enabled = IsEffectivelyEnabled;
        double opacityScale = enabled ? 1.0 : 0.5;

        TrackGeometry g = ComputeLocalTrackGeometry(Bounds);
        double hoverT = enabled ? _hoverProgress : 0.0;

        Color baseRail = RailColor
            ?? (palette.IsDark ? Color.FromArgb(51, 255, 255, 255) : Color.FromHex("#DBDBDF"));
        Color hoverRail = RailColor is not null
            ? RailColor.Value.Lerp(
                palette.IsDark ? Color.FromHex("#FFFFFF") : Color.FromHex("#000000"),
                0.12
            )
            : (palette.IsDark ? Color.FromArgb(71, 255, 255, 255) : Color.FromHex("#C7C7CC"));
        Color railColor = ApplyOpacity(LerpColor(baseRail, hoverRail, hoverT), opacityScale);

        Color baseFill = ResolveFillBaseColor(palette);
        Color hoverFill = ResolveFillHoverColor(palette, baseFill);
        Color fillColor = ApplyOpacity(LerpColor(baseFill, hoverFill, hoverT), opacityScale);

        // 1. Draw the full unfilled rail track.
        double railRadius = g.RailThickness * 0.5;
        context.FillRoundedRectangle(g.RailRect, railRadius, railRadius, railColor);

        // 2. Draw the active filled segment between min/value (single) or start/end (range).
        Rect fillRect = ComputeFillRect(g);
        if (fillRect.Width > 0.0 && fillRect.Height > 0.0)
        {
            context.FillRoundedRectangle(fillRect, railRadius, railRadius, fillColor);
        }

        // 3. Draw mark dots along the rail and text labels beside/below the track.
        if (_marks is { Count: > 0 })
        {
            RenderMarks(context, g, palette, railColor, fillColor, opacityScale);
        }

        // 4. Draw draggable handle(s); render active/hovered handle last so it stacks cleanly on top when handles overlap.
        if (IsRange)
        {
            bool drawEndFirst = _draggingHandleIndex == 0 || _hoveredHandleIndex == 0;
            if (drawEndFirst)
            {
                RenderHandle(context, 1, g, palette, fillColor, opacityScale);
                RenderHandle(context, 0, g, palette, fillColor, opacityScale);
            }
            else
            {
                RenderHandle(context, 0, g, palette, fillColor, opacityScale);
                RenderHandle(context, 1, g, palette, fillColor, opacityScale);
            }
        }
        else
        {
            RenderHandle(context, 0, g, palette, fillColor, opacityScale);
        }
    }

    /// <summary>
    /// Renders mark indicator dots and positioned mark labels along the track.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="g">
    /// Computed track geometry in window coordinates.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="railColor">
    /// Resolved rail color (with disabled opacity applied).
    /// </param>
    /// <param name="fillColor">
    /// Resolved active fill color (with disabled opacity applied).
    /// </param>
    /// <param name="opacityScale">
    /// Effective opacity multiplier (<c>1.0</c> enabled, <c>0.5</c> disabled).
    /// </param>
    private void RenderMarks(
        IGraphicsContext context,
        TrackGeometry g,
        NaivePalette palette,
        Color railColor,
        Color fillColor,
        double opacityScale
    )
    {
        if (_marks is null)
        {
            return;
        }

        double min = Minimum;
        double max = Math.Max(min, Maximum);
        Color dotFill = ApplyOpacity(
            palette.IsDark ? Color.FromHex("#48484E") : Color.FromHex("#FFFFFF"),
            opacityScale
        );
        Color labelColor = IsEffectivelyEnabled ? palette.Text2 : palette.TextDisabled;

        foreach (KeyValuePair<double, string> entry in _marks)
        {
            double markVal = entry.Key;
            if (
                !double.IsFinite(markVal)
                || markVal < min - ValueEpsilon
                || markVal > max + ValueEpsilon
            )
            {
                continue;
            }

            Point dotCenter = ValueToPoint(markVal, g);
            Rect dotRect = new(
                dotCenter.X - DotDiameter * 0.5,
                dotCenter.Y - DotDiameter * 0.5,
                DotDiameter,
                DotDiameter
            );

            bool isActiveDot = IsValueInActiveSegment(markVal);
            Color dotStroke = isActiveDot ? fillColor : railColor;

            context.FillEllipse(dotRect, dotFill);
            context.DrawEllipse(dotRect, dotStroke, DotBorderThickness, strokeInset: true);

            if (string.IsNullOrEmpty(entry.Value))
            {
                continue;
            }

            double textWidth = MeasureTextWidthSafe(entry.Value, MarkLabelFontSize);
            if (IsVertical)
            {
                double labelX = g.TrackAxis + g.HandleSize * 0.5 + HaloClearance + MarkLabelGap;
                double labelW = Math.Max(textWidth + 4.0, Bounds.Right - labelX);
                double labelY = Math.Clamp(
                    dotCenter.Y - MarkLabelLineHeight * 0.5,
                    Bounds.Y,
                    Math.Max(Bounds.Y, Bounds.Bottom - MarkLabelLineHeight)
                );
                Rect labelRect = new(labelX, labelY, Math.Max(0.0, labelW), MarkLabelLineHeight);
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    entry.Value,
                    labelRect,
                    labelColor,
                    fontSize: MarkLabelFontSize,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
            else
            {
                double boxW = textWidth + 4.0;
                double labelX = Math.Clamp(
                    dotCenter.X - boxW * 0.5,
                    Bounds.X,
                    Math.Max(Bounds.X, Bounds.Right - boxW)
                );
                double labelY = g.TrackAxis + g.HandleSize * 0.5 + HaloClearance + MarkLabelGap;
                Rect labelRect = new(labelX, labelY, boxW, MarkLabelLineHeight);
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    entry.Value,
                    labelRect,
                    labelColor,
                    fontSize: MarkLabelFontSize,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Center,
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
    /// Renders a single slider handle with NaiveUI shadow, optional focus halo, icon, or custom thumb delegate.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="handleIndex">
    /// Handle index (<c>0</c> or <c>1</c>).
    /// </param>
    /// <param name="g">
    /// Computed track geometry in window coordinates.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="fillColor">
    /// Resolved active fill color.
    /// </param>
    /// <param name="opacityScale">
    /// Effective opacity multiplier.
    /// </param>
    private void RenderHandle(
        IGraphicsContext context,
        int handleIndex,
        TrackGeometry g,
        NaivePalette palette,
        Color fillColor,
        double opacityScale
    )
    {
        double value = GetHandleValue(handleIndex);
        Point center = ValueToPoint(value, g);
        double size = g.HandleSize;
        double radius = size * 0.5;
        Rect thumbRect = new(center.X - radius, center.Y - radius, size, size);

        bool enabled = IsEffectivelyEnabled;
        bool isActive = enabled && _draggingHandleIndex == handleIndex;
        bool isHovered = enabled && _hoveredHandleIndex == handleIndex;
        bool isFocused = enabled && IsFocused && _activeHandleIndex == handleIndex;

        // Draw subtle NaiveUI focus/active halo ring outside the circular thumb.
        if (isActive || isFocused)
        {
            double haloPad = 2.5;
            Rect haloRect = new(
                thumbRect.X - haloPad,
                thumbRect.Y - haloPad,
                thumbRect.Width + haloPad * 2.0,
                thumbRect.Height + haloPad * 2.0
            );
            Color haloColor = fillColor.WithAlpha(palette.IsDark ? (byte)76 : (byte)56);
            context.DrawEllipse(haloRect, haloColor, 3.0);
        }

        if (_renderThumb is not null)
        {
            NaiveSliderThumbRenderContext thumbCtx = new(
                handleIndex,
                value,
                isHovered,
                isActive,
                isFocused,
                !enabled,
                palette
            );
            _renderThumb(context, thumbRect, thumbCtx);
            return;
        }

        // Default NaiveUI elevated white circular handle.
        byte shadowAlpha = enabled ? (isHovered || isActive ? (byte)96 : (byte)72) : (byte)32;
        double shadowBlur = isHovered || isActive ? 6.0 : 4.0;
        context.DrawBoxShadow(
            thumbRect,
            radius,
            shadowBlur,
            Color.FromArgb(shadowAlpha, 0, 0, 0),
            0.0,
            1.0
        );

        Color baseHandle = HandleColor ?? Color.FromHex("#FFFFFF");
        Color thumbFill = ApplyOpacity(baseHandle, enabled ? 1.0 : 0.78);
        context.FillEllipse(thumbRect, thumbFill);

        // Crisp hairline border keeps white thumbs legible on white Light Mode surfaces.
        Color borderColor = palette.IsDark
            ? Color.FromArgb((byte)(enabled ? 36 : 20), 0, 0, 0)
            : Color.FromArgb((byte)(enabled ? 28 : 16), 0, 0, 0);
        context.DrawEllipse(thumbRect, borderColor, 1.0, strokeInset: true);

        if (ThumbIcon != NaiveIconKind.None)
        {
            double iconSize = size * 0.56;
            Rect iconRect = new(
                center.X - iconSize * 0.5,
                center.Y - iconSize * 0.5,
                iconSize,
                iconSize
            );
            NaiveIcons.Draw(context, ThumbIcon, iconRect, fillColor);
        }
    }

    /// <summary>
    /// Computes the filled track segment rectangle for single or range mode.
    /// </summary>
    /// <param name="g">
    /// Computed track geometry.
    /// </param>
    /// <returns>
    /// Rectangle representing the filled active portion of the rail.
    /// </returns>
    private Rect ComputeFillRect(TrackGeometry g)
    {
        double startValue = IsRange ? _rangeStart : Minimum;
        double endValue = IsRange ? _rangeEnd : _value;

        Point p1 = ValueToPoint(startValue, g);
        Point p2 = ValueToPoint(endValue, g);

        if (IsVertical)
        {
            double top = Math.Min(p1.Y, p2.Y);
            double bottom = Math.Max(p1.Y, p2.Y);
            return new Rect(
                g.TrackAxis - g.RailThickness * 0.5,
                top,
                g.RailThickness,
                Math.Max(0.0, bottom - top)
            );
        }

        double left = Math.Min(p1.X, p2.X);
        double right = Math.Max(p1.X, p2.X);
        return new Rect(
            left,
            g.TrackAxis - g.RailThickness * 0.5,
            Math.Max(0.0, right - left),
            g.RailThickness
        );
    }

    /// <summary>
    /// Determines whether a value lies inside the currently filled active track segment.
    /// </summary>
    /// <param name="value">
    /// Mark value to test.
    /// </param>
    /// <returns>
    /// <c>true</c> if the mark dot should render in the active accent color.
    /// </returns>
    private bool IsValueInActiveSegment(double value)
    {
        if (IsRange)
        {
            return value >= _rangeStart - ValueEpsilon && value <= _rangeEnd + ValueEpsilon;
        }

        return value >= Minimum - ValueEpsilon && value <= _value + ValueEpsilon;
    }

    /// <summary>
    /// Computes track rail origin, endpoints, and cross-axis centerline within the supplied <paramref name="bounds"/>.
    /// </summary>
    /// <param name="bounds">
    /// Target bounding rectangle (control-local or window-space).
    /// </param>
    /// <returns>
    /// Computed <see cref="TrackGeometry"/>.
    /// </returns>
    private TrackGeometry ComputeLocalTrackGeometry(Rect bounds)
    {
        double handle = HandleSize;
        double railThick = RailThickness;
        double endInset = handle * 0.5 + HaloClearance;
        double bandHalf = Math.Max(handle, railThick) * 0.5 + HaloClearance;
        bool hasLabels = HasAnyMarkLabels();

        if (IsVertical)
        {
            double axisX = hasLabels
                ? bounds.X + Padding.Left + bandHalf
                : bounds.X
                    + Padding.Left
                    + Math.Max(bandHalf, (bounds.Width - Padding.Left - Padding.Right) * 0.5);
            double top = bounds.Y + Padding.Top + endInset;
            double bottom = Math.Max(top, bounds.Bottom - Padding.Bottom - endInset);
            Rect railRect = new(
                axisX - railThick * 0.5,
                top,
                railThick,
                Math.Max(0.0, bottom - top)
            );
            return new TrackGeometry(axisX, top, bottom, railThick, handle, railRect);
        }

        double axisY = hasLabels
            ? bounds.Y + Padding.Top + bandHalf
            : bounds.Y
                + Padding.Top
                + Math.Max(bandHalf, (bounds.Height - Padding.Top - Padding.Bottom) * 0.5);
        double left = bounds.X + Padding.Left + endInset;
        double right = Math.Max(left, bounds.Right - Padding.Right - endInset);
        Rect horizRail = new(left, axisY - railThick * 0.5, Math.Max(0.0, right - left), railThick);
        return new TrackGeometry(axisY, left, right, railThick, handle, horizRail);
    }

    /// <summary>
    /// Maps a numerical track value to a 2D point along the rail centerline.
    /// </summary>
    /// <param name="value">
    /// Track value.
    /// </param>
    /// <param name="g">
    /// Computed track geometry.
    /// </param>
    /// <returns>
    /// Point on the track centerline.
    /// </returns>
    private Point ValueToPoint(double value, TrackGeometry g)
    {
        double ratio = ValueToRatio(value);
        double length = Math.Max(0.0, g.RailEnd - g.RailStart);
        if (IsVertical)
        {
            // ratio 0 = bottom (RailEnd), ratio 1 = top (RailStart).
            double y = g.RailEnd - ratio * length;
            return new Point(g.TrackAxis, y);
        }

        double x = g.RailStart + ratio * length;
        return new Point(x, g.TrackAxis);
    }

    /// <summary>
    /// Tests whether a local point hits one of the slider handles (with generous touch tolerance).
    /// </summary>
    /// <param name="localPos">
    /// Control-local pointer position.
    /// </param>
    /// <returns>
    /// Handle index (<c>0</c> or <c>1</c>), or <c>-1</c> if neither handle was hit.
    /// </returns>
    private int HitTestHandle(Point localPos)
    {
        double hitRadius = HandleSize * 0.5 + 4.0;
        double hitRadiusSq = hitRadius * hitRadius;

        if (!IsRange)
        {
            Point c0 = GetLocalHandleCenter(0);
            return DistanceSquared(localPos, c0) <= hitRadiusSq ? 0 : -1;
        }

        Point startCenter = GetLocalHandleCenter(0);
        Point endCenter = GetLocalHandleCenter(1);
        double d0 = DistanceSquared(localPos, startCenter);
        double d1 = DistanceSquared(localPos, endCenter);

        if (d0 <= hitRadiusSq && d1 <= hitRadiusSq)
        {
            return d0 <= d1 ? 0 : 1;
        }

        if (d1 <= hitRadiusSq)
        {
            return 1;
        }

        if (d0 <= hitRadiusSq)
        {
            return 0;
        }

        return -1;
    }

    /// <summary>
    /// Chooses which handle should respond to a mouse press on either a handle or the track/marks.
    /// </summary>
    /// <param name="localPos">
    /// Control-local pointer position.
    /// </param>
    /// <param name="directHandleHit">
    /// Outputs <c>true</c> if the press landed directly on an existing handle.
    /// </param>
    /// <returns>
    /// Selected handle index (<c>0</c> or <c>1</c>).
    /// </returns>
    private int ResolveTargetHandleForPress(Point localPos, out bool directHandleHit)
    {
        int hit = HitTestHandle(localPos);
        if (hit >= 0)
        {
            directHandleHit = true;
            return hit;
        }

        directHandleHit = false;
        if (!IsRange)
        {
            return 0;
        }

        double clickedValue = ResolveClickTargetValue(localPos);
        double distStart = Math.Abs(clickedValue - _rangeStart);
        double distEnd = Math.Abs(clickedValue - _rangeEnd);
        if (Math.Abs(distStart - distEnd) <= ValueEpsilon)
        {
            // When both handles overlap at the same value, pick the handle in the direction of the click.
            return clickedValue < _rangeStart ? 0 : 1;
        }

        return distStart < distEnd ? 0 : 1;
    }

    /// <summary>
    /// Resolves the target track value for a non-handle click, snapping directly to a clicked mark dot or label when hit.
    /// </summary>
    /// <param name="localPos">
    /// Control-local pointer position.
    /// </param>
    /// <returns>
    /// Quantized target track value.
    /// </returns>
    private double ResolveClickTargetValue(Point localPos)
    {
        if (_marks is { Count: > 0 })
        {
            TrackGeometry g = ComputeLocalTrackGeometry(
                new Rect(0, 0, Bounds.Width, Bounds.Height)
            );
            double min = Minimum;
            double max = Math.Max(min, Maximum);

            foreach (KeyValuePair<double, string> entry in _marks)
            {
                double markVal = entry.Key;
                if (
                    !double.IsFinite(markVal)
                    || markVal < min - ValueEpsilon
                    || markVal > max + ValueEpsilon
                )
                {
                    continue;
                }

                Point dotCenter = ValueToPoint(markVal, g);
                if (DistanceSquared(localPos, dotCenter) <= 64.0)
                {
                    return QuantizeValue(markVal);
                }

                if (!string.IsNullOrEmpty(entry.Value))
                {
                    double textWidth = MeasureTextWidthSafe(entry.Value, MarkLabelFontSize) + 6.0;
                    Rect labelHitRect;
                    if (IsVertical)
                    {
                        double lx = g.TrackAxis + g.HandleSize * 0.5 + HaloClearance + MarkLabelGap;
                        double ly = dotCenter.Y - MarkLabelLineHeight * 0.5;
                        labelHitRect = new Rect(lx, ly, textWidth, MarkLabelLineHeight);
                    }
                    else
                    {
                        double lx = Math.Clamp(
                            dotCenter.X - textWidth * 0.5,
                            0.0,
                            Math.Max(0.0, Bounds.Width - textWidth)
                        );
                        double ly = g.TrackAxis + g.HandleSize * 0.5 + HaloClearance + MarkLabelGap;
                        labelHitRect = new Rect(lx, ly, textWidth, MarkLabelLineHeight);
                    }

                    if (labelHitRect.Contains(localPos))
                    {
                        return QuantizeValue(markVal);
                    }
                }
            }
        }

        return PointToValue(localPos);
    }

    /// <summary>
    /// Applies a dragged value to the active handle, allowing range handles to cross smoothly while keeping <c>RangeStart &lt;= RangeEnd</c>.
    /// </summary>
    /// <param name="targetValue">
    /// Quantized target value from the pointer position.
    /// </param>
    private void ApplyHandleDragValue(double targetValue)
    {
        if (!IsRange)
        {
            Value = targetValue;
            return;
        }

        if (_draggingHandleIndex == 0)
        {
            if (targetValue > _rangeEnd)
            {
                // Seamlessly cross past the upper handle and transfer drag ownership to index 1.
                double previousEnd = _rangeEnd;
                _draggingHandleIndex = 1;
                _activeHandleIndex = 1;
                _hoveredHandleIndex = 1;
                SetRangeInternal(previousEnd, targetValue, notify: true);
            }
            else
            {
                SetRangeInternal(targetValue, _rangeEnd, notify: true);
            }
        }
        else if (_draggingHandleIndex == 1)
        {
            if (targetValue < _rangeStart)
            {
                // Seamlessly cross below the lower handle and transfer drag ownership to index 0.
                double previousStart = _rangeStart;
                _draggingHandleIndex = 0;
                _activeHandleIndex = 0;
                _hoveredHandleIndex = 0;
                SetRangeInternal(targetValue, previousStart, notify: true);
            }
            else
            {
                SetRangeInternal(_rangeStart, targetValue, notify: true);
            }
        }
    }

    /// <summary>
    /// Applies a keyboard-driven value change to a specific handle index.
    /// </summary>
    /// <param name="handleIndex">
    /// Handle index (<c>0</c> or <c>1</c>).
    /// </param>
    /// <param name="targetValue">
    /// Quantized target value.
    /// </param>
    private void ApplyHandleValue(int handleIndex, double targetValue)
    {
        if (!IsRange)
        {
            Value = targetValue;
            return;
        }

        if (handleIndex == 0)
        {
            if (targetValue > _rangeEnd)
            {
                _activeHandleIndex = 1;
                SetRangeInternal(_rangeEnd, targetValue, notify: true);
            }
            else
            {
                SetRangeInternal(targetValue, _rangeEnd, notify: true);
            }
        }
        else
        {
            if (targetValue < _rangeStart)
            {
                _activeHandleIndex = 0;
                SetRangeInternal(targetValue, _rangeStart, notify: true);
            }
            else
            {
                SetRangeInternal(_rangeStart, targetValue, notify: true);
            }
        }
    }

    /// <summary>
    /// Computes the next track value for a supported keyboard navigation key.
    /// </summary>
    /// <param name="current">
    /// Current handle value.
    /// </param>
    /// <param name="key">
    /// Pressed key.
    /// </param>
    /// <returns>
    /// New quantized value, or <c>null</c> if the key is not handled by the slider.
    /// </returns>
    private double? ComputeKeyboardTargetValue(double current, Key key)
    {
        int direction = 0;
        bool isLargeStep = false;
        bool isHome = false;
        bool isEnd = false;

        switch (key)
        {
            case Key.Right:
            case Key.Up:
                direction = IsReverse ? -1 : 1;
                break;
            case Key.Left:
            case Key.Down:
                direction = IsReverse ? 1 : -1;
                break;
            case Key.PageUp:
                direction = IsReverse ? -1 : 1;
                isLargeStep = true;
                break;
            case Key.PageDown:
                direction = IsReverse ? 1 : -1;
                isLargeStep = true;
                break;
            case Key.Home:
                isHome = true;
                break;
            case Key.End:
                isEnd = true;
                break;
            default:
                return null;
        }

        if (StepToMarks && _marks is { Count: > 0 })
        {
            List<double> sortedMarks = GetSortedValidMarkKeys();
            if (sortedMarks.Count > 0)
            {
                if (isHome)
                {
                    return sortedMarks[0];
                }

                if (isEnd)
                {
                    return sortedMarks[^1];
                }

                int currentIndex = 0;
                double minDist = double.PositiveInfinity;
                for (int i = 0; i < sortedMarks.Count; i++)
                {
                    double d = Math.Abs(sortedMarks[i] - current);
                    if (d < minDist)
                    {
                        minDist = d;
                        currentIndex = i;
                    }
                }

                int nextIndex = Math.Clamp(currentIndex + direction, 0, sortedMarks.Count - 1);
                return sortedMarks[nextIndex];
            }
        }

        double min = Minimum;
        double max = Math.Max(min, Maximum);
        if (isHome)
        {
            return QuantizeValue(min);
        }

        if (isEnd)
        {
            return QuantizeValue(max);
        }

        double delta = Step * (isLargeStep ? 10.0 : 1.0) * direction;
        return QuantizeValue(current + delta);
    }

    /// <summary>
    /// Updates <see cref="_rangeStart"/> and <see cref="_rangeEnd"/> with ordering, quantization, and optional event notification.
    /// </summary>
    /// <param name="start">
    /// Candidate lower bound.
    /// </param>
    /// <param name="end">
    /// Candidate upper bound.
    /// </param>
    /// <param name="notify">
    /// Whether to invoke <see cref="RangeValueChanged"/> when values change.
    /// </param>
    private void SetRangeInternal(double start, double end, bool notify)
    {
        double qStart = QuantizeValue(start);
        double qEnd = QuantizeValue(end);
        double nextStart = Math.Min(qStart, qEnd);
        double nextEnd = Math.Max(qStart, qEnd);

        bool changed =
            Math.Abs(_rangeStart - nextStart) > ValueEpsilon
            || Math.Abs(_rangeEnd - nextEnd) > ValueEpsilon;

        _rangeStart = nextStart;
        _rangeEnd = nextEnd;

        if (changed)
        {
            InvalidateVisual();
            RefreshTooltipOverlayVisual();
            if (notify)
            {
                RangeValueChanged?.Invoke(_rangeStart, _rangeEnd);
            }
        }
    }

    /// <summary>
    /// Re-clamps single and range values after bounds or snapping rules change.
    /// </summary>
    /// <param name="notify">
    /// Whether to raise value-changed notifications.
    /// </param>
    private void ReclampValues(bool notify)
    {
        double nextVal = QuantizeValue(_value);
        if (Math.Abs(_value - nextVal) > ValueEpsilon)
        {
            _value = nextVal;
            if (notify)
            {
                ValueChanged?.Invoke(_value);
            }
        }

        SetRangeInternal(_rangeStart, _rangeEnd, notify);
        InvalidateVisual();
    }

    /// <summary>
    /// Ends an active drag gesture, releases mouse capture, and optionally raises <see cref="DragEnded"/>.
    /// </summary>
    /// <param name="raiseDragEnd">
    /// Whether to raise <see cref="DragEnded"/> when a drag was active.
    /// </param>
    private void CancelActiveDrag(bool raiseDragEnd)
    {
        bool wasDragging = _draggingHandleIndex >= 0;
        _draggingHandleIndex = -1;

        if (_captureWindow is not null)
        {
            Window capture = _captureWindow;
            _captureWindow = null;
            capture.ReleaseMouseCapture();
        }

        if (wasDragging && raiseDragEnd)
        {
            DragEnded?.Invoke();
        }
    }

    /// <summary>
    /// Checks whether any handle tooltip should currently be displayed.
    /// </summary>
    /// <returns>
    /// <c>true</c> if at least one handle tooltip should be visible.
    /// </returns>
    private bool ShouldShowAnyTooltip()
    {
        if (ShouldShowTooltipForHandle(0))
        {
            return true;
        }

        return IsRange && ShouldShowTooltipForHandle(1);
    }

    /// <summary>
    /// Triggers a visual repaint on the mounted tooltip overlay if present.
    /// </summary>
    private void RefreshTooltipOverlayVisual()
    {
        if (_tooltipOverlay is not null)
        {
            _tooltipOverlay.InvalidateVisual();
        }
        else if (_isAttached && ShouldShowAnyTooltip())
        {
            SyncTooltipOverlay();
        }
    }

    /// <summary>
    /// Detaches any mounted tooltip overlay and unsubscribes ancestor scroll monitors.
    /// </summary>
    private void UnmountTooltipOverlay()
    {
        DetachScrollMonitors();
        if (_tooltipOverlay is not null)
        {
            _tooltipWindow?.OverlayLayer.Remove(_tooltipOverlay);
            _tooltipOverlay = null;
            _tooltipWindow = null;
        }
    }

    /// <summary>
    /// Subscribes to <see cref="ScrollViewer.ScrollChanged"/> on ancestor scroll containers so floating tooltips track scrolling.
    /// </summary>
    private void AttachScrollMonitors()
    {
        DetachScrollMonitors();
        Element? current = Parent ?? LogicalParent;
        while (current is not null)
        {
            if (current is ScrollViewer sv)
            {
                sv.ScrollChanged += HandleAncestorScrollChanged;
                _monitoredScrollViewers.Add(sv);
            }

            current = current.Parent ?? current.LogicalParent;
        }
    }

    /// <summary>
    /// Unsubscribes all monitored ancestor <see cref="ScrollViewer"/> scroll notifications.
    /// </summary>
    private void DetachScrollMonitors()
    {
        for (int i = 0; i < _monitoredScrollViewers.Count; i++)
        {
            _monitoredScrollViewers[i].ScrollChanged -= HandleAncestorScrollChanged;
        }

        _monitoredScrollViewers.Clear();
    }

    /// <summary>
    /// Repaints the floating tooltip overlay whenever an ancestor <see cref="ScrollViewer"/> scrolls.
    /// </summary>
    private void HandleAncestorScrollChanged() => _tooltipOverlay?.InvalidateVisual();

    /// <summary>
    /// Starts or short-circuits the VSync hover highlight animation toward <paramref name="target"/>.
    /// </summary>
    /// <param name="target">
    /// Target hover factor (<c>0.0</c> or <c>1.0</c>).
    /// </param>
    private void StartHoverAnimation(double target)
    {
        StopHoverAnimation();

        if (!Application.IsRunning || !_isAttached)
        {
            _hoverProgress = target;
            InvalidateVisual();
            return;
        }

        double start = _hoverProgress;
        if (Math.Abs(target - start) < 0.005)
        {
            _hoverProgress = target;
            InvalidateVisual();
            return;
        }

        AnimationClock clock = new(TimeSpan.FromMilliseconds(160), StandardEasing)
        {
            TickCallback = t =>
            {
                double clamped = Math.Clamp(t, 0.0, 1.0);
                _hoverProgress = start + (target - start) * clamped;
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _hoverProgress = target;
                _hoverClock = null;
                InvalidateVisual();
            },
        };
        _hoverClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops any active hover animation clock.
    /// </summary>
    private void StopHoverAnimation()
    {
        if (_hoverClock is not null)
        {
            _hoverClock.Stop();
            _hoverClock = null;
        }
    }

    /// <summary>
    /// Resolves the base active fill color from <see cref="FillColor"/> or <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Base active fill color.
    /// </returns>
    private Color ResolveFillBaseColor(NaivePalette palette)
    {
        if (FillColor.HasValue)
        {
            return FillColor.Value;
        }

        return Status == NaiveStatus.Default ? palette.Primary : palette.GetSemanticColor(Status);
    }

    /// <summary>
    /// Resolves the hovered active fill color corresponding to <paramref name="baseFill"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="baseFill">
    /// Base active fill color.
    /// </param>
    /// <returns>
    /// Hovered active fill color.
    /// </returns>
    private Color ResolveFillHoverColor(NaivePalette palette, Color baseFill)
    {
        if (FillColor.HasValue)
        {
            return baseFill.Lerp(Color.FromHex("#FFFFFF"), palette.IsDark ? 0.16 : 0.14);
        }

        return Status switch
        {
            NaiveStatus.Info => palette.InfoHover,
            NaiveStatus.Success => palette.SuccessHover,
            NaiveStatus.Warning => palette.WarningHover,
            NaiveStatus.Error => palette.ErrorHover,
            _ => palette.PrimaryHover,
        };
    }

    /// <summary>
    /// Returns whether <see cref="Marks"/> contains at least one non-empty label string.
    /// </summary>
    /// <returns>
    /// <c>true</c> if mark label space must be reserved during layout.
    /// </returns>
    private bool HasAnyMarkLabels()
    {
        if (_marks is null || _marks.Count == 0)
        {
            return false;
        }

        foreach (string label in _marks.Values)
        {
            if (!string.IsNullOrEmpty(label))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Measures the widest mark label for vertical slider width allocation.
    /// </summary>
    /// <returns>
    /// Maximum mark label width in DIPs.
    /// </returns>
    private double MeasureMaxMarkLabelWidth()
    {
        if (_marks is null || _marks.Count == 0)
        {
            return 0.0;
        }

        double maxWidth = 0.0;
        foreach (string label in _marks.Values)
        {
            if (!string.IsNullOrEmpty(label))
            {
                maxWidth = Math.Max(maxWidth, MeasureTextWidthSafe(label, MarkLabelFontSize));
            }
        }

        return Math.Ceiling(maxWidth);
    }

    /// <summary>
    /// Collects all valid finite mark keys inside <c>[Minimum, Maximum]</c> sorted ascending.
    /// </summary>
    /// <returns>
    /// Sorted list of valid mark keys.
    /// </returns>
    private List<double> GetSortedValidMarkKeys()
    {
        List<double> keys = [];
        if (_marks is null)
        {
            return keys;
        }

        double min = Minimum;
        double max = Math.Max(min, Maximum);
        foreach (double key in _marks.Keys)
        {
            if (double.IsFinite(key) && key >= min - ValueEpsilon && key <= max + ValueEpsilon)
            {
                keys.Add(Math.Clamp(key, min, max));
            }
        }

        keys.Sort();
        return keys;
    }

    /// <summary>
    /// Measures single-line text width safely, falling back to an approximation in headless unit tests.
    /// </summary>
    /// <param name="text">
    /// Text to measure.
    /// </param>
    /// <param name="fontSize">
    /// Font size in DIPs.
    /// </param>
    /// <returns>
    /// Estimated or exact rendered width in DIPs.
    /// </returns>
    private double MeasureTextWidthSafe(string text, double fontSize)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }

        try
        {
            return NaiveTextDrawing
                .Measure(
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    text,
                    double.PositiveInfinity,
                    fontSize: fontSize,
                    fontWeight: FontWeight.Normal,
                    wrapping: TextWrapping.NoWrap,
                    transient: true
                )
                .Width;
        }
        catch (InvalidOperationException)
        {
            return text.Length * fontSize * 0.65;
        }
    }

    /// <summary>
    /// Counts decimal places of a finite floating-point step value so quantized numbers avoid IEEE-754 noise.
    /// </summary>
    /// <param name="number">
    /// Step or bound value.
    /// </param>
    /// <returns>
    /// Number of significant decimal digits (capped at 10).
    /// </returns>
    private static int GetDecimalPlaces(double number)
    {
        if (!double.IsFinite(number))
        {
            return 0;
        }

        string text = Math.Abs(number).ToString("G12", CultureInfo.InvariantCulture);
        int expIdx = text.IndexOfAny(['e', 'E']);
        int extraExp = 0;
        if (expIdx >= 0)
        {
            if (
                int.TryParse(
                    text[(expIdx + 1)..],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int exp
                )
                && exp < 0
            )
            {
                extraExp = -exp;
            }

            text = text[..expIdx];
        }

        int dotIdx = text.IndexOf('.');
        int fracDigits = dotIdx >= 0 ? text.Length - dotIdx - 1 : 0;
        return Math.Clamp(fracDigits + extraExp, 0, 10);
    }

    /// <summary>
    /// Computes squared Euclidean distance between two points.
    /// </summary>
    /// <param name="a">
    /// First point.
    /// </param>
    /// <param name="b">
    /// Second point.
    /// </param>
    /// <returns>
    /// Squared distance in DIPs.
    /// </returns>
    private static double DistanceSquared(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }

    /// <summary>
    /// Scales a color's alpha channel by <paramref name="opacity"/>.
    /// </summary>
    /// <param name="color">
    /// Base color.
    /// </param>
    /// <param name="opacity">
    /// Opacity factor in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Color with scaled alpha.
    /// </returns>
    private static Color ApplyOpacity(Color color, double opacity) =>
        color.WithAlpha((byte)Math.Clamp(Math.Round(color.A * opacity), 0.0, 255.0));

    /// <summary>
    /// Linearly interpolates RGBA channels between two colors.
    /// </summary>
    /// <param name="from">
    /// Start color at <c>t = 0</c>.
    /// </param>
    /// <param name="to">
    /// End color at <c>t = 1</c>.
    /// </param>
    /// <param name="t">
    /// Interpolation factor clamped to <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Interpolated color.
    /// </returns>
    private static Color LerpColor(Color from, Color to, double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        return Color.FromArgb(
            (byte)Math.Round(from.A + (to.A - from.A) * u),
            (byte)Math.Round(from.R + (to.R - from.R) * u),
            (byte)Math.Round(from.G + (to.G - from.G) * u),
            (byte)Math.Round(from.B + (to.B - from.B) * u)
        );
    }

    /// <summary>
    /// Immutable layout metrics describing the slider track rail and cross-axis centerline.
    /// </summary>
    /// <param name="TrackAxis">
    /// Centerline coordinate (Y for horizontal sliders, X for vertical sliders).
    /// </param>
    /// <param name="RailStart">
    /// Start coordinate along the main axis (left for horizontal, top for vertical).
    /// </param>
    /// <param name="RailEnd">
    /// End coordinate along the main axis (right for horizontal, bottom for vertical).
    /// </param>
    /// <param name="RailThickness">
    /// Thickness of the rail stroke.
    /// </param>
    /// <param name="HandleSize">
    /// Diameter of the handle thumb.
    /// </param>
    /// <param name="RailRect">
    /// Full unfilled rail rectangle.
    /// </param>
    private readonly record struct TrackGeometry(
        double TrackAxis,
        double RailStart,
        double RailEnd,
        double RailThickness,
        double HandleSize,
        Rect RailRect
    );

    /// <summary>
    /// Non-hit-testable overlay rendering NaiveUI dark value tooltips with directional carets anchored to slider handles.
    /// </summary>
    private sealed class NaiveSliderTooltipOverlay : Control
    {
        /// <summary>
        /// Horizontal inner padding of the tooltip bubble in DIPs.
        /// </summary>
        private const double PaddingX = 10.0;

        /// <summary>
        /// Vertical inner padding of the tooltip bubble in DIPs.
        /// </summary>
        private const double PaddingY = 4.0;

        /// <summary>
        /// Tooltip text font size in DIPs.
        /// </summary>
        private const double TooltipFontSize = 13.0;

        /// <summary>
        /// Caret arrow altitude in DIPs.
        /// </summary>
        private const double ArrowHeight = 5.0;

        /// <summary>
        /// Caret arrow base half-width in DIPs.
        /// </summary>
        private const double ArrowHalfWidth = 5.0;

        /// <summary>
        /// Gap between the handle edge and the caret arrow tip in DIPs.
        /// </summary>
        private const double HandleGap = 5.0;

        /// <summary>
        /// Owning slider instance.
        /// </summary>
        private readonly NaiveSlider _owner;

        /// <summary>
        /// Host window providing coordinate space and clamping bounds.
        /// </summary>
        private readonly Window _window;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveSliderTooltipOverlay"/> class.
        /// </summary>
        /// <param name="owner">
        /// Owning slider control.
        /// </param>
        /// <param name="window">
        /// Host window.
        /// </param>
        internal NaiveSliderTooltipOverlay(NaiveSlider owner, Window window)
        {
            _owner = owner;
            _window = window;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            IsHitTestVisible = false;
            Focusable = false;
        }

        /// <summary>
        /// Ensures pointer hit-testing always passes straight through the tooltip overlay.
        /// </summary>
        /// <param name="point">
        /// Hit-test point.
        /// </param>
        /// <returns>
        /// Always <c>null</c>.
        /// </returns>
        protected override UIElement? OnHitTest(Point point) => null;

        /// <summary>
        /// Renders visible slider handle tooltip bubble(s) directly in window coordinates without layout invalidation.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            if (!_owner._isAttached || !_owner.IsVisible)
            {
                return;
            }

            if (_owner.Bounds.Width <= 0.0 || _owner.Bounds.Height <= 0.0)
            {
                return;
            }

            bool show0 = _owner.ShouldShowTooltipForHandle(0);
            bool show1 = _owner.IsRange && _owner.ShouldShowTooltipForHandle(1);
            if (!show0 && !show1)
            {
                return;
            }

            NaivePalette palette = NaiveTheme.ResolvePalette(_owner.Theme);
            NaiveSliderTooltipPlacement preferred = _owner.ResolveTooltipPlacement();

            TooltipLayout? layout0 = show0 ? BuildTooltipLayout(0, preferred) : null;
            TooltipLayout? layout1 = show1 ? BuildTooltipLayout(1, preferred) : null;

            // Gently separate colliding dual-handle tooltips when both are simultaneously visible.
            if (layout0.HasValue && layout1.HasValue)
            {
                ResolveDualOverlap(ref layout0, ref layout1);
            }

            if (layout0.HasValue)
            {
                DrawTooltip(context, layout0.Value, palette);
            }

            if (layout1.HasValue)
            {
                DrawTooltip(context, layout1.Value, palette);
            }
        }

        /// <summary>
        /// Computes clamped window-space bubble and arrow geometry for a single handle tooltip.
        /// </summary>
        /// <param name="handleIndex">
        /// Handle index (<c>0</c> or <c>1</c>).
        /// </param>
        /// <param name="preferred">
        /// Preferred placement side.
        /// </param>
        /// <returns>
        /// Computed <see cref="TooltipLayout"/>, or <c>null</c> if the handle is scrolled out of an ancestor viewport.
        /// </returns>
        private TooltipLayout? BuildTooltipLayout(
            int handleIndex,
            NaiveSliderTooltipPlacement preferred
        )
        {
            Point localCenter = _owner.GetLocalHandleCenter(handleIndex);
            Point anchor = ComputeWindowHandleCenter(localCenter);

            // Hide tooltips whose handle has scrolled outside any ancestor ScrollViewer viewport.
            if (!IsPointInsideAncestorScrollViewers(anchor))
            {
                return null;
            }

            string text = _owner.FormatValue(_owner.GetHandleValue(handleIndex));
            double textW = _owner.MeasureTextWidthSafe(text, TooltipFontSize);
            double bubbleW = Math.Max(28.0, Math.Ceiling(textW) + PaddingX * 2.0);
            double bubbleH = Math.Ceiling(TooltipFontSize * 1.35) + PaddingY * 2.0;

            double winW = _window.ClientSize.Width > 0.0 ? _window.ClientSize.Width : Bounds.Width;
            double winH =
                _window.ClientSize.Height > 0.0 ? _window.ClientSize.Height : Bounds.Height;
            double handleHalf = _owner.HandleSize * 0.5;
            double offset = handleHalf + HandleGap + ArrowHeight;

            // Flip placement automatically if the preferred side overflows window edges.
            NaiveSliderTooltipPlacement side = preferred;
            if (side == NaiveSliderTooltipPlacement.Top && anchor.Y - offset - bubbleH < 4.0)
            {
                side = NaiveSliderTooltipPlacement.Bottom;
            }
            else if (
                side == NaiveSliderTooltipPlacement.Bottom
                && anchor.Y + offset + bubbleH > winH - 4.0
            )
            {
                side = NaiveSliderTooltipPlacement.Top;
            }
            else if (side == NaiveSliderTooltipPlacement.Left && anchor.X - offset - bubbleW < 4.0)
            {
                side = NaiveSliderTooltipPlacement.Right;
            }
            else if (
                side == NaiveSliderTooltipPlacement.Right
                && anchor.X + offset + bubbleW > winW - 4.0
            )
            {
                side = NaiveSliderTooltipPlacement.Left;
            }

            Rect bubbleRect;
            switch (side)
            {
                case NaiveSliderTooltipPlacement.Bottom:
                    bubbleRect = new Rect(
                        Math.Clamp(
                            anchor.X - bubbleW * 0.5,
                            4.0,
                            Math.Max(4.0, winW - bubbleW - 4.0)
                        ),
                        anchor.Y + offset,
                        bubbleW,
                        bubbleH
                    );
                    break;

                case NaiveSliderTooltipPlacement.Left:
                    bubbleRect = new Rect(
                        anchor.X - offset - bubbleW,
                        Math.Clamp(
                            anchor.Y - bubbleH * 0.5,
                            4.0,
                            Math.Max(4.0, winH - bubbleH - 4.0)
                        ),
                        bubbleW,
                        bubbleH
                    );
                    break;

                case NaiveSliderTooltipPlacement.Right:
                    bubbleRect = new Rect(
                        anchor.X + offset,
                        Math.Clamp(
                            anchor.Y - bubbleH * 0.5,
                            4.0,
                            Math.Max(4.0, winH - bubbleH - 4.0)
                        ),
                        bubbleW,
                        bubbleH
                    );
                    break;

                default:
                    bubbleRect = new Rect(
                        Math.Clamp(
                            anchor.X - bubbleW * 0.5,
                            4.0,
                            Math.Max(4.0, winW - bubbleW - 4.0)
                        ),
                        anchor.Y - offset - bubbleH,
                        bubbleW,
                        bubbleH
                    );
                    break;
            }

            return new TooltipLayout(text, anchor, bubbleRect, side);
        }

        /// <summary>
        /// Nudges two overlapping range tooltips apart along the slider axis while preserving arrow anchoring.
        /// </summary>
        /// <param name="first">
        /// First handle tooltip layout.
        /// </param>
        /// <param name="second">
        /// Second handle tooltip layout.
        /// </param>
        private void ResolveDualOverlap(ref TooltipLayout? first, ref TooltipLayout? second)
        {
            if (!first.HasValue || !second.HasValue)
            {
                return;
            }

            TooltipLayout a = first.Value;
            TooltipLayout b = second.Value;
            if (a.Side != b.Side)
            {
                return;
            }

            const double minGap = 6.0;
            bool horizontalAxis =
                a.Side is NaiveSliderTooltipPlacement.Top or NaiveSliderTooltipPlacement.Bottom;

            if (horizontalAxis)
            {
                bool aIsLeft = a.BubbleRect.X <= b.BubbleRect.X;
                TooltipLayout left = aIsLeft ? a : b;
                TooltipLayout right = aIsLeft ? b : a;

                double overlap = left.BubbleRect.Right + minGap - right.BubbleRect.X;
                if (overlap > 0.0)
                {
                    double shift = overlap * 0.5;
                    double winW =
                        _window.ClientSize.Width > 0.0 ? _window.ClientSize.Width : Bounds.Width;
                    double newLeftX = Math.Max(4.0, left.BubbleRect.X - shift);
                    double newRightX = Math.Min(
                        Math.Max(4.0, winW - right.BubbleRect.Width - 4.0),
                        Math.Max(
                            newLeftX + left.BubbleRect.Width + minGap,
                            right.BubbleRect.X + shift
                        )
                    );

                    left = left with
                    {
                        BubbleRect = new Rect(
                            newLeftX,
                            left.BubbleRect.Y,
                            left.BubbleRect.Width,
                            left.BubbleRect.Height
                        ),
                    };
                    right = right with
                    {
                        BubbleRect = new Rect(
                            newRightX,
                            right.BubbleRect.Y,
                            right.BubbleRect.Width,
                            right.BubbleRect.Height
                        ),
                    };

                    first = aIsLeft ? left : right;
                    second = aIsLeft ? right : left;
                }
            }
            else
            {
                bool aIsTop = a.BubbleRect.Y <= b.BubbleRect.Y;
                TooltipLayout top = aIsTop ? a : b;
                TooltipLayout bottom = aIsTop ? b : a;

                double overlap = top.BubbleRect.Bottom + minGap - bottom.BubbleRect.Y;
                if (overlap > 0.0)
                {
                    double shift = overlap * 0.5;
                    double winH =
                        _window.ClientSize.Height > 0.0 ? _window.ClientSize.Height : Bounds.Height;
                    double newTopY = Math.Max(4.0, top.BubbleRect.Y - shift);
                    double newBottomY = Math.Min(
                        Math.Max(4.0, winH - bottom.BubbleRect.Height - 4.0),
                        Math.Max(
                            newTopY + top.BubbleRect.Height + minGap,
                            bottom.BubbleRect.Y + shift
                        )
                    );

                    top = top with
                    {
                        BubbleRect = new Rect(
                            top.BubbleRect.X,
                            newTopY,
                            top.BubbleRect.Width,
                            top.BubbleRect.Height
                        ),
                    };
                    bottom = bottom with
                    {
                        BubbleRect = new Rect(
                            bottom.BubbleRect.X,
                            newBottomY,
                            bottom.BubbleRect.Width,
                            bottom.BubbleRect.Height
                        ),
                    };

                    first = aIsTop ? top : bottom;
                    second = aIsTop ? bottom : top;
                }
            }
        }

        /// <summary>
        /// Draws a NaiveUI dark tooltip bubble, drop shadow, directional caret triangle, and formatted text.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        /// <param name="layout">
        /// Precomputed tooltip layout.
        /// </param>
        /// <param name="palette">
        /// Active NaiveUI color palette.
        /// </param>
        private void DrawTooltip(
            IGraphicsContext context,
            TooltipLayout layout,
            NaivePalette palette
        )
        {
            double radius = NaiveTheme.Metrics.BorderRadius;
            Color bg = palette.IsDark ? Color.FromHex("#48484E") : Color.FromHex("#262626");
            Color fg = palette.IsDark
                ? Color.FromArgb(230, 255, 255, 255)
                : Color.FromHex("#FFFFFF");
            Color shadow = Color.FromArgb(palette.IsDark ? (byte)96 : (byte)52, 0, 0, 0);

            context.DrawBoxShadow(layout.BubbleRect, radius, 10.0, shadow, 0.0, 2.0);
            context.FillRoundedRectangle(layout.BubbleRect, radius, radius, bg);

            // Draw directional triangular caret seamlessly joined to the bubble edge.
            PathGeometry arrow = BuildArrowPath(layout);
            context.FillPath(arrow, bg);

            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                _owner.GetTextRunStyle(),
                layout.Text,
                layout.BubbleRect,
                fg,
                fontSize: TooltipFontSize,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }

        /// <summary>
        /// Builds the triangular caret <see cref="PathGeometry"/> pointing from the tooltip bubble toward the handle.
        /// </summary>
        /// <param name="layout">
        /// Tooltip bubble and anchor layout.
        /// </param>
        /// <returns>
        /// Closed triangle path geometry.
        /// </returns>
        private static PathGeometry BuildArrowPath(TooltipLayout layout)
        {
            Rect r = layout.BubbleRect;
            PathGeometry path = new();

            switch (layout.Side)
            {
                case NaiveSliderTooltipPlacement.Bottom:
                {
                    double cx = Math.Clamp(layout.Anchor.X, r.X + 7.0, r.Right - 7.0);
                    double baseY = r.Y + 0.5;
                    path.MoveTo(cx - ArrowHalfWidth, baseY);
                    path.LineTo(cx, r.Y - ArrowHeight);
                    path.LineTo(cx + ArrowHalfWidth, baseY);
                    path.Close();
                    break;
                }

                case NaiveSliderTooltipPlacement.Left:
                {
                    double cy = Math.Clamp(layout.Anchor.Y, r.Y + 7.0, r.Bottom - 7.0);
                    double baseX = r.Right - 0.5;
                    path.MoveTo(baseX, cy - ArrowHalfWidth);
                    path.LineTo(r.Right + ArrowHeight, cy);
                    path.LineTo(baseX, cy + ArrowHalfWidth);
                    path.Close();
                    break;
                }

                case NaiveSliderTooltipPlacement.Right:
                {
                    double cy = Math.Clamp(layout.Anchor.Y, r.Y + 7.0, r.Bottom - 7.0);
                    double baseX = r.X + 0.5;
                    path.MoveTo(baseX, cy - ArrowHalfWidth);
                    path.LineTo(r.X - ArrowHeight, cy);
                    path.LineTo(baseX, cy + ArrowHalfWidth);
                    path.Close();
                    break;
                }

                default:
                {
                    double cx = Math.Clamp(layout.Anchor.X, r.X + 7.0, r.Right - 7.0);
                    double baseY = r.Bottom - 0.5;
                    path.MoveTo(cx - ArrowHalfWidth, baseY);
                    path.LineTo(cx, r.Bottom + ArrowHeight);
                    path.LineTo(cx + ArrowHalfWidth, baseY);
                    path.Close();
                    break;
                }
            }

            return path;
        }

        /// <summary>
        /// Translates a slider-local handle center point into window coordinates.
        /// </summary>
        /// <param name="localCenter">
        /// Handle center relative to <see cref="_owner"/>.
        /// </param>
        /// <returns>
        /// Handle center in <see cref="_window"/> coordinates.
        /// </returns>
        private Point ComputeWindowHandleCenter(Point localCenter)
        {
            try
            {
                return _owner.TranslatePoint(localCenter, _window);
            }
            catch (InvalidOperationException)
            {
                return new Point(_owner.Bounds.X + localCenter.X, _owner.Bounds.Y + localCenter.Y);
            }
        }

        /// <summary>
        /// Checks whether a window-space anchor point lies inside every ancestor <see cref="ScrollViewer"/> viewport.
        /// </summary>
        /// <param name="windowPoint">
        /// Point in window coordinates.
        /// </param>
        /// <returns>
        /// <c>true</c> if visible inside all ancestor scroll viewports.
        /// </returns>
        private bool IsPointInsideAncestorScrollViewers(Point windowPoint)
        {
            for (int i = 0; i < _owner._monitoredScrollViewers.Count; i++)
            {
                ScrollViewer sv = _owner._monitoredScrollViewers[i];
                Rect svBounds = sv.Bounds;
                if (svBounds.Width <= 0.0 || svBounds.Height <= 0.0)
                {
                    continue;
                }

                if (!svBounds.Contains(windowPoint))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Computed layout geometry for a single tooltip bubble.
        /// </summary>
        /// <param name="Text">
        /// Formatted tooltip text.
        /// </param>
        /// <param name="Anchor">
        /// Handle center point in window coordinates.
        /// </param>
        /// <param name="BubbleRect">
        /// Clamped tooltip bubble rectangle in window coordinates.
        /// </param>
        /// <param name="Side">
        /// Effective placement side after edge flipping.
        /// </param>
        private readonly record struct TooltipLayout(
            string Text,
            Point Anchor,
            Rect BubbleRect,
            NaiveSliderTooltipPlacement Side
        );
    }
}
