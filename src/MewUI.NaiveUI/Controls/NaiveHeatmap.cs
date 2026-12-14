using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specifies built-in NaiveUI color ramp presets for <see cref="NaiveHeatmap"/>.
/// </summary>
public enum NaiveHeatmapColorTheme
{
    /// <summary>
    /// Classic emerald green contribution ramp (default).
    /// </summary>
    Green,

    /// <summary>
    /// Ocean blue intensity ramp.
    /// </summary>
    Blue,

    /// <summary>
    /// Warm amber-orange intensity ramp.
    /// </summary>
    Orange,

    /// <summary>
    /// Violet-purple intensity ramp.
    /// </summary>
    Purple,

    /// <summary>
    /// Crimson-red intensity ramp.
    /// </summary>
    Red,
}

/// <summary>
/// Represents a single calendar day data point displayed inside <see cref="NaiveHeatmap"/>.
/// </summary>
/// <param name="Date">
/// Calendar date represented by the cell.
/// </param>
/// <param name="Value">
/// Numeric intensity value for the date, or <c>null</c> / <c>0</c> for an inactive cell.
/// </param>
public readonly record struct NaiveHeatmapDataPoint(DateOnly Date, double? Value)
{
    /// <summary>
    /// Creates a <see cref="NaiveHeatmapDataPoint"/> from a Unix timestamp in milliseconds (matching NaiveUI's <c>timestamp</c> field).
    /// </summary>
    /// <param name="timestampMilliseconds">
    /// Unix epoch milliseconds in UTC.
    /// </param>
    /// <param name="value">
    /// Numeric intensity value.
    /// </param>
    /// <returns>
    /// Constructed <see cref="NaiveHeatmapDataPoint"/>.
    /// </returns>
    public static NaiveHeatmapDataPoint FromUnixMilliseconds(
        long timestampMilliseconds,
        double? value
    ) =>
        new(
            DateOnly.FromDateTime(
                DateTimeOffset.FromUnixTimeMilliseconds(timestampMilliseconds).UtcDateTime
            ),
            value
        );
}

/// <summary>
/// NaiveUI calendar activity heatmap matching <c>n-heatmap</c> with 5 built-in Light/Dark color themes,
/// custom color ramps, configurable first day of week, month &amp; weekday labels, bottom color legend,
/// loading skeleton state, interactive hover tooltips, and cell click events.
/// </summary>
public class NaiveHeatmap : Control
{
    /// <summary>
    /// Width reserved on the left for weekday labels when <see cref="ShowWeekLabels"/> is enabled.
    /// </summary>
    private const double WeekLabelColumnWidth = 34.0;

    /// <summary>
    /// Height reserved on the top for month labels when <see cref="ShowMonthLabels"/> is enabled.
    /// </summary>
    private const double MonthLabelRowHeight = 20.0;

    /// <summary>
    /// Height reserved at the bottom for the Less/More color indicator when <see cref="ShowColorIndicator"/> is enabled.
    /// </summary>
    private const double IndicatorRowHeight = 24.0;

    /// <summary>
    /// Internal positioned cell cache rebuilt when data or range changes.
    /// </summary>
    /// <param name="Date">
    /// Calendar date.
    /// </param>
    /// <param name="Value">
    /// Value for this date, or <c>null</c> if absent.
    /// </param>
    /// <param name="WeekColumn">
    /// Zero-based horizontal week index.
    /// </param>
    /// <param name="DayRow">
    /// Zero-based vertical day-of-week row (<c>0..6</c>).
    /// </param>
    private readonly record struct HeatmapCell(
        DateOnly Date,
        double? Value,
        int WeekColumn,
        int DayRow
    );

    /// <summary>
    /// Registered source data dictionary keyed by <see cref="DateOnly"/>.
    /// </summary>
    private readonly Dictionary<DateOnly, double?> _dataMap = [];

    /// <summary>
    /// Cached matrix cells for the active date range.
    /// </summary>
    private readonly List<HeatmapCell> _cells = [];

    /// <summary>
    /// Cached month header placements <c>(WeekColumn, Month1Based)</c> resolved against <see cref="NaiveI18n.Current"/> during rendering.
    /// </summary>
    private readonly List<(int Column, int Month)> _monthLabels = [];

    /// <summary>
    /// Explicit custom left legend text, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customLessText;

    /// <summary>
    /// Explicit custom right legend text, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customMoreText;

    /// <summary>
    /// Tracks whether this heatmap is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="ColorTheme"/>.
    /// </summary>
    private NaiveHeatmapColorTheme _colorTheme = NaiveHeatmapColorTheme.Green;

    /// <summary>
    /// Backing field for <see cref="ActiveColors"/>.
    /// </summary>
    private IReadOnlyList<Color>? _activeColors;

    /// <summary>
    /// Backing field for <see cref="EmptyColor"/>.
    /// </summary>
    private Color? _emptyColor;

    /// <summary>
    /// Backing field for <see cref="FirstDayOfWeek"/>.
    /// </summary>
    private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;

    /// <summary>
    /// Backing field for <see cref="StartDate"/>.
    /// </summary>
    private DateOnly? _startDate;

    /// <summary>
    /// Backing field for <see cref="EndDate"/>.
    /// </summary>
    private DateOnly? _endDate;

    /// <summary>
    /// Backing field for <see cref="HeatmapSize"/>.
    /// </summary>
    private NaiveSize _heatmapSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="XGap"/>.
    /// </summary>
    private double _xGap = 3.0;

    /// <summary>
    /// Backing field for <see cref="YGap"/>.
    /// </summary>
    private double _yGap = 3.0;

    /// <summary>
    /// Backing field for <see cref="CellRadius"/>.
    /// </summary>
    private double _cellRadius = 2.0;

    /// <summary>
    /// Backing field for <see cref="ShowWeekLabels"/>.
    /// </summary>
    private bool _showWeekLabels = true;

    /// <summary>
    /// Backing field for <see cref="ShowMonthLabels"/>.
    /// </summary>
    private bool _showMonthLabels = true;

    /// <summary>
    /// Backing field for <see cref="ShowColorIndicator"/>.
    /// </summary>
    private bool _showColorIndicator = true;

    /// <summary>
    /// Backing field for <see cref="ShowTooltip"/>.
    /// </summary>
    private bool _showTooltip = true;

    /// <summary>
    /// Backing field for <see cref="Loading"/>.
    /// </summary>
    private bool _loading;

    /// <summary>
    /// Backing field for <see cref="MaxValue"/>.
    /// </summary>
    private double? _maxValue;

    /// <summary>
    /// Computed maximum positive data value in <see cref="_cells"/>.
    /// </summary>
    private double _observedMaxValue = 1.0;

    /// <summary>
    /// Total week columns in the current matrix.
    /// </summary>
    private int _weekCount;

    /// <summary>
    /// Index of the currently hovered cell in <see cref="_cells"/>, or <c>-1</c> if none.
    /// </summary>
    private int _hoveredCellIndex = -1;

    /// <summary>
    /// Occurs when a heatmap calendar cell is clicked.
    /// </summary>
    public event Action<NaiveHeatmapDataPoint>? CellClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveHeatmap"/> class.
    /// </summary>
    public NaiveHeatmap()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        RebuildMatrix();
    }

    /// <summary>
    /// Gets or sets the built-in color ramp preset (mirrors <c>color-theme</c>).
    /// </summary>
    public NaiveHeatmapColorTheme ColorTheme
    {
        get => _colorTheme;
        set
        {
            if (_colorTheme != value)
            {
                _colorTheme = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a custom active color ramp sorted from lowest to highest intensity (mirrors <c>active-colors</c>; overrides <see cref="ColorTheme"/>).
    /// </summary>
    public IReadOnlyList<Color>? ActiveColors
    {
        get => _activeColors;
        set
        {
            _activeColors = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom fill color for inactive/empty cells.
    /// </summary>
    public Color? EmptyColor
    {
        get => _emptyColor;
        set
        {
            if (_emptyColor != value)
            {
                _emptyColor = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the first day of the week corresponding to row 0 (mirrors <c>first-day-of-week</c>; defaults to <see cref="DayOfWeek.Monday"/>).
    /// </summary>
    public DayOfWeek FirstDayOfWeek
    {
        get => _firstDayOfWeek;
        set
        {
            if (_firstDayOfWeek != value)
            {
                _firstDayOfWeek = value;
                RebuildMatrix();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit start date of the displayed range, or <c>null</c> to infer automatically.
    /// </summary>
    public DateOnly? StartDate
    {
        get => _startDate;
        set
        {
            if (_startDate != value)
            {
                _startDate = value;
                RebuildMatrix();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit end date of the displayed range, or <c>null</c> to infer automatically.
    /// </summary>
    public DateOnly? EndDate
    {
        get => _endDate;
        set
        {
            if (_endDate != value)
            {
                _endDate = value;
                RebuildMatrix();
            }
        }
    }

    /// <summary>
    /// Gets or sets the cell size tier (<see cref="NaiveSize.Small"/> 10px, <see cref="NaiveSize.Medium"/> 12px, <see cref="NaiveSize.Large"/> 15px).
    /// </summary>
    public NaiveSize HeatmapSize
    {
        get => _heatmapSize;
        set
        {
            if (_heatmapSize != value)
            {
                _heatmapSize = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the horizontal spacing between week columns in DIPs (mirrors <c>x-gap</c>).
    /// </summary>
    public double XGap
    {
        get => _xGap;
        set
        {
            double clamped = Math.Max(1.0, value);
            if (Math.Abs(_xGap - clamped) > 0.001)
            {
                _xGap = clamped;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the vertical spacing between day rows in DIPs (mirrors <c>y-gap</c>).
    /// </summary>
    public double YGap
    {
        get => _yGap;
        set
        {
            double clamped = Math.Max(1.0, value);
            if (Math.Abs(_yGap - clamped) > 0.001)
            {
                _yGap = clamped;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the cell corner radius in DIPs.
    /// </summary>
    public double CellRadius
    {
        get => _cellRadius;
        set
        {
            double clamped = Math.Max(0.0, value);
            if (Math.Abs(_cellRadius - clamped) > 0.001)
            {
                _cellRadius = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether weekday labels are rendered on the left (mirrors <c>show-week-labels</c>).
    /// </summary>
    public bool ShowWeekLabels
    {
        get => _showWeekLabels;
        set
        {
            if (_showWeekLabels != value)
            {
                _showWeekLabels = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether month labels are rendered along the top (mirrors <c>show-month-labels</c>).
    /// </summary>
    public bool ShowMonthLabels
    {
        get => _showMonthLabels;
        set
        {
            if (_showMonthLabels != value)
            {
                _showMonthLabels = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the bottom Less/More color indicator legend is shown (mirrors <c>show-color-indicator</c>).
    /// </summary>
    public bool ShowColorIndicator
    {
        get => _showColorIndicator;
        set
        {
            if (_showColorIndicator != value)
            {
                _showColorIndicator = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hovering a cell displays an inline floating tooltip (mirrors <c>tooltip</c>).
    /// </summary>
    public bool ShowTooltip
    {
        get => _showTooltip;
        set
        {
            if (_showTooltip != value)
            {
                _showTooltip = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the heatmap renders in a muted skeleton loading state (mirrors <c>loading</c>).
    /// </summary>
    public bool Loading
    {
        get => _loading;
        set
        {
            if (_loading != value)
            {
                _loading = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit upper bound for intensity scaling, or <c>null</c> to auto-scale from data.
    /// </summary>
    public double? MaxValue
    {
        get => _maxValue;
        set
        {
            if (_maxValue != value)
            {
                _maxValue = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the left legend text (defaults to <see cref="NaiveLocale.HeatmapLess"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string LessText
    {
        get => _customLessText ?? NaiveI18n.Current.HeatmapLess;
        set
        {
            _customLessText = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the right legend text (defaults to <see cref="NaiveLocale.HeatmapMore"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string MoreText
    {
        get => _customMoreText ?? NaiveI18n.Current.HeatmapMore;
        set
        {
            _customMoreText = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom tooltip formatter receiving the hovered <see cref="NaiveHeatmapDataPoint"/>.
    /// </summary>
    public Func<NaiveHeatmapDataPoint, string>? FormatTooltip { get; set; }

    /// <summary>
    /// Gets the total number of calendar day cells currently laid out in the heatmap matrix.
    /// </summary>
    public int CellCount => _cells.Count;

    /// <summary>
    /// Gets the total number of week columns in the current matrix.
    /// </summary>
    public int WeekCount => _weekCount;

    /// <summary>
    /// Replaces the heatmap dataset fluently.
    /// </summary>
    /// <param name="data">
    /// Sequence of calendar data points.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetData(IEnumerable<NaiveHeatmapDataPoint> data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _dataMap.Clear();
        foreach (NaiveHeatmapDataPoint pt in data)
        {
            _dataMap[pt.Date] = pt.Value;
        }

        RebuildMatrix();
        return this;
    }

    /// <summary>
    /// Configures explicit <see cref="StartDate"/> and <see cref="EndDate"/> fluently.
    /// </summary>
    /// <param name="start">
    /// Range start date.
    /// </param>
    /// <param name="end">
    /// Range end date.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetDateRange(DateOnly start, DateOnly end)
    {
        _startDate = start;
        _endDate = end;
        RebuildMatrix();
        return this;
    }

    /// <summary>
    /// Configures <see cref="ColorTheme"/> fluently.
    /// </summary>
    /// <param name="theme">
    /// Built-in color theme preset.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetColorTheme(NaiveHeatmapColorTheme theme)
    {
        ColorTheme = theme;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ActiveColors"/> fluently.
    /// </summary>
    /// <param name="colors">
    /// Ordered active colors from lightest to darkest.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetActiveColors(params Color[] colors)
    {
        ActiveColors = colors;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeatmapSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetSize(NaiveSize size)
    {
        HeatmapSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FirstDayOfWeek"/> fluently.
    /// </summary>
    /// <param name="firstDay">
    /// Starting weekday for row 0.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetFirstDayOfWeek(DayOfWeek firstDay)
    {
        FirstDayOfWeek = firstDay;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Loading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether skeleton loading mode is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeatmap"/> instance.
    /// </returns>
    public NaiveHeatmap SetLoading(bool loading = true)
    {
        Loading = loading;
        return this;
    }

    /// <summary>
    /// Maps a numeric cell value onto a zero-based active color level index in <c>[0, levelCount - 1]</c>,
    /// or <c>-1</c> when inactive (<c>null</c> or <c>&lt;= 0</c>).
    /// </summary>
    /// <param name="value">
    /// Cell value.
    /// </param>
    /// <param name="maxValue">
    /// Reference maximum positive value.
    /// </param>
    /// <param name="levelCount">
    /// Number of active color levels.
    /// </param>
    /// <returns>
    /// Color level index, or <c>-1</c> for an empty cell.
    /// </returns>
    public static int ResolveColorLevel(double? value, double maxValue, int levelCount)
    {
        if (!value.HasValue || value.Value <= 0.0 || levelCount <= 0)
        {
            return -1;
        }

        double denom = Math.Max(0.0001, maxValue);
        double ratio = Math.Clamp(value.Value / denom, 0.0, 1.0);
        int idx = (int)Math.Ceiling(ratio * levelCount) - 1;
        return Math.Clamp(idx, 0, levelCount - 1);
    }

    /// <summary>
    /// Measures the full calendar grid, optional month/weekday labels, and bottom legend.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double cell = ResolveCellSize();
        double leftW = _showWeekLabels ? WeekLabelColumnWidth : 0.0;
        double topH = _showMonthLabels ? MonthLabelRowHeight : 0.0;
        double bottomH = _showColorIndicator ? IndicatorRowHeight : 0.0;

        double gridW =
            _weekCount > 0 ? _weekCount * cell + Math.Max(0, _weekCount - 1) * _xGap : 0.0;
        double gridH = 7.0 * cell + 6.0 * _yGap;

        return new Size(leftW + gridW + 4.0, topH + gridH + bottomH + 4.0);
    }

    /// <summary>
    /// Renders month headers, weekday labels, calendar intensity cells, color legend, and hovered cell tooltip.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveLocale locale = NaiveI18n.Current;
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle textRunStyle = GetTextRunStyle();
        double cell = ResolveCellSize();
        double leftW = _showWeekLabels ? WeekLabelColumnWidth : 0.0;
        double topH = _showMonthLabels ? MonthLabelRowHeight : 0.0;
        double gridX = Bounds.X + leftW;
        double gridY = Bounds.Y + topH;
        double stepX = cell + _xGap;
        double stepY = cell + _yGap;

        // 1. Month labels along top edge
        if (_showMonthLabels)
        {
            double lastLabelRight = double.NegativeInfinity;
            foreach ((int col, int month) in _monthLabels)
            {
                double x = gridX + col * stepX;
                if (x < lastLabelRight + 6.0)
                {
                    continue;
                }

                string label = locale.GetMonthShort(month - 1);
                Rect labelRect = new(x, Bounds.Y, 40.0, topH - 2.0);
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in textRunStyle,
                    label,
                    labelRect,
                    palette.Text3,
                    fontSize: 11.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
                lastLabelRight = x + 26.0;
            }
        }

        // 2. Weekday labels down the left edge (rows 0, 2, 4, 6 for uncluttered NaiveUI rhythm)
        if (_showWeekLabels)
        {
            for (int row = 0; row < 7; row += 2)
            {
                int dow = ((int)_firstDayOfWeek + row) % 7;
                Rect wkRect = new(Bounds.X, gridY + row * stepY - 1.0, leftW - 6.0, cell + 2.0);
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in textRunStyle,
                    locale.GetWeekdayShort(dow),
                    wkRect,
                    palette.Text3,
                    fontSize: 10.5,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Right,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
        }

        // 3. Calendar matrix cells
        IReadOnlyList<Color> ramp = ResolveActiveColorRamp(palette.IsDark);
        Color emptyFill = _emptyColor
            ?? (palette.IsDark ? Color.FromRgb(42, 42, 48) : Color.FromRgb(235, 237, 240));
        double maxVal = _maxValue ?? _observedMaxValue;

        Rect hoveredRect = Rect.Empty;
        for (int i = 0; i < _cells.Count; i++)
        {
            HeatmapCell item = _cells[i];
            Rect cellRect = new(
                gridX + item.WeekColumn * stepX,
                gridY + item.DayRow * stepY,
                cell,
                cell
            );

            Color fill;
            if (_loading)
            {
                fill = palette.IsDark
                    ? Color.FromArgb(46, 255, 255, 255)
                    : Color.FromRgb(232, 234, 238);
            }
            else
            {
                int level = ResolveColorLevel(item.Value, maxVal, ramp.Count);
                fill = level < 0 ? emptyFill : ramp[level];
            }

            context.FillRoundedRectangle(cellRect, _cellRadius, _cellRadius, fill);

            if (i == _hoveredCellIndex && !_loading)
            {
                hoveredRect = cellRect;
                context.DrawRoundedRectangle(
                    cellRect,
                    _cellRadius,
                    _cellRadius,
                    palette.Text1.WithAlpha(180),
                    1.2,
                    strokeInset: true
                );
            }
        }

        // 4. Bottom-right Less [■][■][■][■][■] More legend
        if (_showColorIndicator)
        {
            string lessLabel = LessText;
            string moreLabel = MoreText;
            double lessW = Math.Max(
                30.0,
                Math.Ceiling(
                    NaiveTextDrawing
                        .Measure(
                            factory,
                            dpi,
                            in textRunStyle,
                            lessLabel,
                            double.PositiveInfinity,
                            fontSize: 10.5,
                            fontWeight: FontWeight.Normal,
                            wrapping: TextWrapping.NoWrap,
                            transient: true
                        )
                        .Width
                ) + 2.0
            );
            double moreW = Math.Max(
                34.0,
                Math.Ceiling(
                    NaiveTextDrawing
                        .Measure(
                            factory,
                            dpi,
                            in textRunStyle,
                            moreLabel,
                            double.PositiveInfinity,
                            fontSize: 10.5,
                            fontWeight: FontWeight.Normal,
                            wrapping: TextWrapping.NoWrap,
                            transient: true
                        )
                        .Width
                ) + 2.0
            );

            double gridW =
                _weekCount > 0 ? _weekCount * cell + Math.Max(0, _weekCount - 1) * _xGap : 0.0;
            double legendY = gridY + 7.0 * cell + 6.0 * _yGap + 6.0;
            double boxSize = Math.Clamp(cell, 10.0, 12.0);
            int swatchCount = 1 + ramp.Count;
            double swatchesW = swatchCount * boxSize + (swatchCount - 1) * 3.0;
            double totalLegendW = lessW + 4.0 + swatchesW + 4.0 + moreW;
            double startX = Math.Max(gridX, gridX + gridW - totalLegendW);

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                lessLabel,
                new Rect(startX, legendY, lessW, boxSize + 2.0),
                palette.Text3,
                fontSize: 10.5,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Right,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );

            double sx = startX + lessW + 4.0;
            for (int s = 0; s < swatchCount; s++)
            {
                Color c = s == 0 ? emptyFill : ramp[s - 1];
                context.FillRoundedRectangle(
                    new Rect(sx + s * (boxSize + 3.0), legendY + 1.0, boxSize, boxSize),
                    _cellRadius,
                    _cellRadius,
                    c
                );
            }

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                moreLabel,
                new Rect(sx + swatchesW + 4.0, legendY, moreW, boxSize + 2.0),
                palette.Text3,
                fontSize: 10.5,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }

        // 5. Floating hover tooltip rendered cleanly over the heatmap
        if (_showTooltip && !_loading && _hoveredCellIndex >= 0 && _hoveredCellIndex < _cells.Count)
        {
            HeatmapCell hovered = _cells[_hoveredCellIndex];
            NaiveHeatmapDataPoint pt = new(hovered.Date, hovered.Value);
            string tip = FormatTooltip is not null
                ? FormatTooltip(pt)
                : $"{hovered.Date:yyyy-MM-dd} · {(hovered.Value.HasValue ? hovered.Value.Value.ToString("0.##", CultureInfo.InvariantCulture) : "0")}";

            double tipW = Math.Max(104.0, tip.Length * 7.2 + 18.0);
            double tipH = 26.0;
            double tipX = Math.Clamp(
                hoveredRect.X + (hoveredRect.Width - tipW) * 0.5,
                Bounds.X + 2.0,
                Math.Max(Bounds.X + 2.0, Bounds.Right - tipW - 2.0)
            );
            double tipY = hoveredRect.Y - tipH - 6.0;
            if (tipY < Bounds.Y)
            {
                tipY = hoveredRect.Bottom + 6.0;
            }

            Rect tipRect = new(tipX, tipY, tipW, tipH);
            Color tipBg = palette.IsDark
                ? Color.FromArgb(240, 72, 72, 78)
                : Color.FromArgb(230, 38, 38, 42);
            context.DrawBoxShadow(tipRect, 4.0, 8.0, palette.ShadowColor, 0.0, 2.0);
            context.FillRoundedRectangle(tipRect, 4.0, 4.0, tipBg);
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                tip,
                tipRect,
                Color.FromRgb(255, 255, 255),
                fontSize: 11.5,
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

    /// <summary>
    /// Tracks hovered calendar cell index and updates pointer cursor.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_loading)
        {
            return;
        }

        Point local = e.GetPosition(this);
        int hitIndex = HitTestCell(local);
        if (hitIndex != _hoveredCellIndex)
        {
            _hoveredCellIndex = hitIndex;
            Cursor = hitIndex >= 0 ? CursorType.Hand : CursorType.Arrow;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hovered cell highlight and tooltip when the pointer exits.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredCellIndex != -1)
        {
            _hoveredCellIndex = -1;
            Cursor = CursorType.Arrow;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Raises <see cref="CellClicked"/> when a heatmap calendar cell is left-clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_loading || e.Button != MouseButton.Left)
        {
            return;
        }

        Point local = e.GetPosition(this);
        int hitIndex = HitTestCell(local);
        if (hitIndex >= 0 && hitIndex < _cells.Count)
        {
            e.Handled = true;
            HeatmapCell cell = _cells[hitIndex];
            CellClicked?.Invoke(new NaiveHeatmapDataPoint(cell.Date, cell.Value));
        }
    }

    /// <summary>
    /// Recomputes calendar matrix cells, week columns, month header placements, and observed maximum value.
    /// </summary>
    private void RebuildMatrix()
    {
        _cells.Clear();
        _monthLabels.Clear();
        _hoveredCellIndex = -1;

        DateOnly end;
        DateOnly start;

        if (_startDate.HasValue && _endDate.HasValue)
        {
            start = _startDate.Value;
            end = _endDate.Value;
        }
        else if (_dataMap.Count > 0)
        {
            DateOnly minD = _dataMap.Keys.Min();
            DateOnly maxD = _dataMap.Keys.Max();
            end = _endDate ?? maxD;
            start = _startDate ?? (minD < SafeAddDays(end, -90) ? minD : SafeAddDays(end, -364));
        }
        else
        {
            end = _endDate ?? DateOnly.FromDateTime(DateTime.Today);
            start = _startDate ?? SafeAddDays(end, -364);
        }

        if (start > end)
        {
            (start, end) = (end, start);
        }

        int startOffset = (((int)start.DayOfWeek - (int)_firstDayOfWeek) + 7) % 7;
        double maxPositive = 0.0;
        int lastMonth = -1;
        int maxCol = 0;

        int startDay = start.DayNumber;
        int endDay = end.DayNumber;
        int dayIndex = 0;
        for (int dayNum = startDay; dayNum <= endDay; dayNum++, dayIndex++)
        {
            DateOnly d = DateOnly.FromDayNumber(dayNum);
            int slot = startOffset + dayIndex;
            int col = slot / 7;
            int row = slot % 7;
            maxCol = Math.Max(maxCol, col);

            _dataMap.TryGetValue(d, out double? val);
            if (val.HasValue && val.Value > maxPositive)
            {
                maxPositive = val.Value;
            }

            _cells.Add(new HeatmapCell(d, val, col, row));

            if (d.Month != lastMonth && (d.Day <= 7 || dayIndex == 0))
            {
                _monthLabels.Add((col, d.Month));
                lastMonth = d.Month;
            }
        }

        _weekCount = _cells.Count > 0 ? maxCol + 1 : 0;
        _observedMaxValue = maxPositive > 0.0 ? maxPositive : 1.0;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so calendar headers and legends update live.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <see langword="null"/> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is not null)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            InvalidateVisual();
        }
        else if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }
    }

    /// <summary>
    /// Unsubscribes from <see cref="NaiveI18n.Changed"/> on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        base.OnDispose();
    }

    /// <summary>
    /// Repaints the heatmap whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => InvalidateVisual();

    /// <summary>
    /// Adds <paramref name="days"/> to <paramref name="date"/> while clamping within <see cref="DateOnly.MinValue"/>..<see cref="DateOnly.MaxValue"/>.
    /// </summary>
    /// <param name="date">
    /// Starting date.
    /// </param>
    /// <param name="days">
    /// Signed day offset.
    /// </param>
    /// <returns>
    /// Clamped <see cref="DateOnly"/> result.
    /// </returns>
    private static DateOnly SafeAddDays(DateOnly date, int days)
    {
        long target = (long)date.DayNumber + days;
        int clamped = (int)
            Math.Clamp(target, DateOnly.MinValue.DayNumber, DateOnly.MaxValue.DayNumber);
        return DateOnly.FromDayNumber(clamped);
    }

    /// <summary>
    /// Hit-tests a control-local point against the calendar cell matrix.
    /// </summary>
    /// <param name="localPoint">
    /// Local coordinates relative to this control's origin.
    /// </param>
    /// <returns>
    /// Index into <see cref="_cells"/>, or <c>-1</c> if outside any cell.
    /// </returns>
    private int HitTestCell(Point localPoint)
    {
        double cell = ResolveCellSize();
        double leftW = _showWeekLabels ? WeekLabelColumnWidth : 0.0;
        double topH = _showMonthLabels ? MonthLabelRowHeight : 0.0;
        double stepX = cell + _xGap;
        double stepY = cell + _yGap;

        double gx = localPoint.X - leftW;
        double gy = localPoint.Y - topH;
        if (gx < 0.0 || gy < 0.0)
        {
            return -1;
        }

        int col = (int)Math.Floor(gx / stepX);
        int row = (int)Math.Floor(gy / stepY);
        if (col < 0 || col >= _weekCount || row < 0 || row >= 7)
        {
            return -1;
        }

        double remX = gx - col * stepX;
        double remY = gy - row * stepY;
        if (remX > cell || remY > cell)
        {
            return -1;
        }

        for (int i = 0; i < _cells.Count; i++)
        {
            if (_cells[i].WeekColumn == col && _cells[i].DayRow == row)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Resolves cell side length in DIPs from <see cref="HeatmapSize"/>.
    /// </summary>
    /// <returns>
    /// Square cell dimension in DIPs.
    /// </returns>
    private double ResolveCellSize() =>
        _heatmapSize switch
        {
            NaiveSize.Tiny => 8.0,
            NaiveSize.Small => 10.0,
            NaiveSize.Large => 15.0,
            _ => 12.0,
        };

    /// <summary>
    /// Resolves the ordered 4-step active color ramp for Light or Dark mode.
    /// </summary>
    /// <param name="isDark">
    /// Whether Dark Mode is active.
    /// </param>
    /// <returns>
    /// Active color ramp from lowest to highest intensity.
    /// </returns>
    private IReadOnlyList<Color> ResolveActiveColorRamp(bool isDark)
    {
        if (_activeColors is { Count: > 0 })
        {
            return _activeColors;
        }

        return (_colorTheme, isDark) switch
        {
            (NaiveHeatmapColorTheme.Blue, false) =>
            [
                Color.FromHex("#D6E8FF"),
                Color.FromHex("#85BFFF"),
                Color.FromHex("#3B91F5"),
                Color.FromHex("#145CC4"),
            ],
            (NaiveHeatmapColorTheme.Blue, true) =>
            [
                Color.FromHex("#143054"),
                Color.FromHex("#1D4D8C"),
                Color.FromHex("#2E74CE"),
                Color.FromHex("#60A5FA"),
            ],
            (NaiveHeatmapColorTheme.Orange, false) =>
            [
                Color.FromHex("#FFE8C2"),
                Color.FromHex("#FFC56B"),
                Color.FromHex("#F59E0B"),
                Color.FromHex("#B45309"),
            ],
            (NaiveHeatmapColorTheme.Orange, true) =>
            [
                Color.FromHex("#4A2B0A"),
                Color.FromHex("#7C440C"),
                Color.FromHex("#C26B0E"),
                Color.FromHex("#FBBF24"),
            ],
            (NaiveHeatmapColorTheme.Purple, false) =>
            [
                Color.FromHex("#EADCF8"),
                Color.FromHex("#C59BF0"),
                Color.FromHex("#9353D3"),
                Color.FromHex("#5B21B6"),
            ],
            (NaiveHeatmapColorTheme.Purple, true) =>
            [
                Color.FromHex("#2E184A"),
                Color.FromHex("#4C277C"),
                Color.FromHex("#7E3AF2"),
                Color.FromHex("#C084FC"),
            ],
            (NaiveHeatmapColorTheme.Red, false) =>
            [
                Color.FromHex("#FDD8DE"),
                Color.FromHex("#F694A4"),
                Color.FromHex("#E04864"),
                Color.FromHex("#A51B36"),
            ],
            (NaiveHeatmapColorTheme.Red, true) =>
            [
                Color.FromHex("#4C1520"),
                Color.FromHex("#7E2034"),
                Color.FromHex("#C93452"),
                Color.FromHex("#FB7185"),
            ],
            (_, true) =>
            [
                Color.FromHex("#0E4429"),
                Color.FromHex("#006D32"),
                Color.FromHex("#26A641"),
                Color.FromHex("#63E2B7"),
            ],
            _ =>
            [
                Color.FromHex("#C6F0D8"),
                Color.FromHex("#7AD8A4"),
                Color.FromHex("#2FB872"),
                Color.FromHex("#18A058"),
            ],
        };
    }
}
