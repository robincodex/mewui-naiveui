using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Interactive monthly calendar grid hosted inside <see cref="NaiveDatePicker"/>'s anchored overlay popup.
/// </summary>
internal sealed class NaiveCalendarPanel : Control
{
    /// <summary>
    /// Weekday column headers starting from Sunday.
    /// </summary>
    private static readonly string[] Weekdays = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];

    /// <summary>
    /// Size of each day cell in DIPs.
    /// </summary>
    private const double CellSize = 32.0;

    /// <summary>
    /// Header bar height in DIPs.
    /// </summary>
    private const double HeaderHeight = 36.0;

    /// <summary>
    /// Weekday strip height in DIPs.
    /// </summary>
    private const double WeekdayHeight = 26.0;

    /// <summary>
    /// Footer bar height in DIPs.
    /// </summary>
    private const double FooterHeight = 36.0;

    /// <summary>
    /// Currently displayed calendar year.
    /// </summary>
    private int _viewYear;

    /// <summary>
    /// Currently displayed calendar month (1..12).
    /// </summary>
    private int _viewMonth;

    /// <summary>
    /// Currently selected date, if any.
    /// </summary>
    private readonly DateOnly? _selectedDate;

    /// <summary>
    /// Callback invoked when the user picks a date.
    /// </summary>
    private readonly Action<DateOnly> _onPicked;

    /// <summary>
    /// Cached day cell hit areas paired with their dates.
    /// </summary>
    private readonly List<(Rect LocalRect, DateOnly Date, bool InCurrentMonth)> _dayCells = [];

    /// <summary>
    /// Hit area for the previous-month button.
    /// </summary>
    private Rect _prevMonthRect;

    /// <summary>
    /// Hit area for the next-month button.
    /// </summary>
    private Rect _nextMonthRect;

    /// <summary>
    /// Hit area for the Today shortcut button.
    /// </summary>
    private Rect _todayRect;

    /// <summary>
    /// Currently hovered day cell index, or <c>-1</c>.
    /// </summary>
    private int _hoveredDay = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCalendarPanel"/> class.
    /// </summary>
    /// <param name="selectedDate">
    /// Currently selected date, or <c>null</c>.
    /// </param>
    /// <param name="onPicked">
    /// Selection callback.
    /// </param>
    internal NaiveCalendarPanel(DateOnly? selectedDate, Action<DateOnly> onPicked)
    {
        _selectedDate = selectedDate;
        _onPicked = onPicked;
        DateOnly anchor = selectedDate ?? DateOnly.FromDateTime(DateTime.Today);
        _viewYear = anchor.Year;
        _viewMonth = anchor.Month;
        FontSize = 13.0;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Measures the fixed 7×6 calendar panel dimensions.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired calendar panel size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize) =>
        new(
            CellSize * 7.0 + 16.0,
            HeaderHeight + WeekdayHeight + CellSize * 6.0 + FooterHeight + 8.0
        );

    /// <summary>
    /// Renders the month navigation header, weekday strip, 42-day grid, and Today footer button.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _dayCells.Clear();
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double padX = 8.0;
        double gridWidth = CellSize * 7.0;

        // Month header navigation bar.
        _prevMonthRect = new Rect(padX, 4.0, 28.0, 28.0);
        _nextMonthRect = new Rect(padX + gridWidth - 28.0, 4.0, 28.0, 28.0);

        NaiveIcons.Draw(
            context,
            NaiveIconKind.ChevronLeft,
            new Rect(
                Bounds.X + _prevMonthRect.X + 7.0,
                Bounds.Y + _prevMonthRect.Y + 7.0,
                14.0,
                14.0
            ),
            palette.Text2
        );
        NaiveIcons.Draw(
            context,
            NaiveIconKind.ChevronRight,
            new Rect(
                Bounds.X + _nextMonthRect.X + 7.0,
                Bounds.Y + _nextMonthRect.Y + 7.0,
                14.0,
                14.0
            ),
            palette.Text2
        );

        string monthTitle = $"{_viewYear:D4}-{_viewMonth:D2}";
        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            GetTextRunStyle(),
            monthTitle,
            new Rect(Bounds.X + padX + 32.0, Bounds.Y, gridWidth - 64.0, HeaderHeight),
            palette.Text1,
            fontSize: 14.0,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.None,
            owner: this,
            transient: true
        );

        // Weekday column labels.
        for (int c = 0; c < 7; c++)
        {
            Rect wdRect = new(
                Bounds.X + padX + c * CellSize,
                Bounds.Y + HeaderHeight,
                CellSize,
                WeekdayHeight
            );
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                Weekdays[c],
                wdRect,
                palette.Text3,
                fontSize: 12.0,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }

        // 6x7 day grid.
        DateOnly firstOfMonth = new(_viewYear, _viewMonth, 1);
        int leadingDays = (int)firstOfMonth.DayOfWeek;
        DateOnly gridStart = firstOfMonth.AddDays(-leadingDays);
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        double gridTop = HeaderHeight + WeekdayHeight;

        for (int idx = 0; idx < 42; idx++)
        {
            DateOnly day = gridStart.AddDays(idx);
            int row = idx / 7;
            int col = idx % 7;
            bool inMonth = day.Month == _viewMonth && day.Year == _viewYear;
            bool isSelected = _selectedDate.HasValue && _selectedDate.Value == day;
            bool isToday = day == today;
            bool isHovered = idx == _hoveredDay;

            Rect localCell = new(
                padX + col * CellSize,
                gridTop + row * CellSize,
                CellSize,
                CellSize
            );
            _dayCells.Add((localCell, day, inMonth));

            Rect drawCell = new(
                Bounds.X + localCell.X + 3.0,
                Bounds.Y + localCell.Y + 3.0,
                CellSize - 6.0,
                CellSize - 6.0
            );

            if (isSelected)
            {
                context.FillRoundedRectangle(drawCell, 3.0, 3.0, palette.Primary);
            }
            else if (isHovered)
            {
                context.FillRoundedRectangle(drawCell, 3.0, 3.0, palette.HoverBackground);
            }

            if (isToday && !isSelected)
            {
                context.DrawRoundedRectangle(
                    drawCell,
                    3.0,
                    3.0,
                    palette.Primary,
                    1.0,
                    strokeInset: true
                );
            }

            Color fg =
                isSelected ? palette.PrimaryText
                : !inMonth ? palette.TextDisabled
                : isToday ? palette.Primary
                : palette.Text2;

            DrawEngineText(
                context,
                day.Day.ToString().AsSpan(),
                drawCell,
                fg,
                TextAlignment.Center,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );
        }

        // Footer divider and Today shortcut button.
        double footerY = gridTop + CellSize * 6.0 + 4.0;
        context.DrawLine(
            new Point(Bounds.X, Bounds.Y + footerY),
            new Point(Bounds.X + Bounds.Width, Bounds.Y + footerY),
            palette.Divider,
            1.0,
            pixelSnap: true
        );

        _todayRect = new Rect(padX + gridWidth - 64.0, footerY + 6.0, 64.0, 26.0);
        Rect todayDraw = new(
            Bounds.X + _todayRect.X,
            Bounds.Y + _todayRect.Y,
            _todayRect.Width,
            _todayRect.Height
        );
        context.DrawRoundedRectangle(todayDraw, 3.0, 3.0, palette.Border, 1.0, strokeInset: true);
        DrawEngineText(
            context,
            "Today".AsSpan(),
            todayDraw,
            palette.Primary,
            TextAlignment.Center,
            TextAlignment.Center,
            TextWrapping.NoWrap,
            TextTrimming.None,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Updates hovered day index as the pointer moves across the calendar grid.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int hit = -1;
        for (int i = 0; i < _dayCells.Count; i++)
        {
            if (_dayCells[i].LocalRect.Contains(pos))
            {
                hit = i;
                break;
            }
        }

        if (hit != _hoveredDay)
        {
            _hoveredDay = hit;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hovered day highlight when pointer leaves the calendar.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredDay != -1)
        {
            _hoveredDay = -1;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles month stepping, Today shortcut, and day selection clicks.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left)
        {
            return;
        }

        Point pos = e.GetPosition(this);
        if (_prevMonthRect.Contains(pos))
        {
            e.Handled = true;
            DateOnly prev = new DateOnly(_viewYear, _viewMonth, 1).AddMonths(-1);
            _viewYear = prev.Year;
            _viewMonth = prev.Month;
            InvalidateVisual();
            return;
        }

        if (_nextMonthRect.Contains(pos))
        {
            e.Handled = true;
            DateOnly next = new DateOnly(_viewYear, _viewMonth, 1).AddMonths(1);
            _viewYear = next.Year;
            _viewMonth = next.Month;
            InvalidateVisual();
            return;
        }

        if (_todayRect.Contains(pos))
        {
            e.Handled = true;
            _onPicked(DateOnly.FromDateTime(DateTime.Today));
            return;
        }

        for (int i = 0; i < _dayCells.Count; i++)
        {
            if (_dayCells[i].LocalRect.Contains(pos))
            {
                e.Handled = true;
                _onPicked(_dayCells[i].Date);
                return;
            }
        }
    }
}

/// <summary>
/// NaiveUI date picker input field opening an anchored Sketch-faithful monthly calendar overlay.
/// </summary>
/// <remarks>
/// Mirrors <c>数据录入/日期选择器</c> from the Sketch design library: 34px input height, <c>yyyy-MM-dd</c> readout,
/// emerald selected day fill, clearable value, and Today shortcut.
/// </remarks>
public class NaiveDatePicker : Control
{
    /// <summary>
    /// Active anchored calendar overlay when open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Host window owning the overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Cached local hit rectangle for the clear button.
    /// </summary>
    private Rect _clearRect;

    /// <summary>
    /// Backing field for <see cref="SelectedDate"/>.
    /// </summary>
    private DateOnly? _selectedDate;

    /// <summary>
    /// Backing field for <see cref="Placeholder"/>.
    /// </summary>
    private string _placeholder = "Select date";

    /// <summary>
    /// Occurs whenever <see cref="SelectedDate"/> changes.
    /// </summary>
    public event Action<DateOnly?>? SelectedDateChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDatePicker"/> class.
    /// </summary>
    public NaiveDatePicker()
    {
        Width = 220.0;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Gets or sets the selected date value, or <c>null</c> when cleared.
    /// </summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (_selectedDate != value)
            {
                _selectedDate = value;
                InvalidateVisual();
                SelectedDateChanged?.Invoke(_selectedDate);
            }
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="SelectedDate"/> is <c>null</c>.
    /// </summary>
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the date format string used for display (defaults to <c>"yyyy-MM-dd"</c>).
    /// </summary>
    public string Format { get; set; } = "yyyy-MM-dd";

    /// <summary>
    /// Gets or sets a value indicating whether a clear icon appears when a date is selected.
    /// </summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets a value indicating whether the calendar popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Formats <see cref="SelectedDate"/> using <see cref="Format"/>, or returns empty string when unset.
    /// </summary>
    /// <returns>
    /// Formatted date text.
    /// </returns>
    public string GetFormattedText() =>
        _selectedDate.HasValue ? _selectedDate.Value.ToString(Format) : string.Empty;

    /// <summary>
    /// Opens the anchored calendar popup inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window for headless tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen || !IsEffectivelyEnabled)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        NaiveCalendarPanel calendar = new(_selectedDate, picked =>
        {
            Close();
            SelectedDate = picked;
        });

        NaivePopoverSurface surface = new(calendar, isTooltipStyle: false)
        {
            Padding = new Thickness(6, 6, 6, 6),
            Margin = NaiveOverlayAnchorHelper.ComputeBelowMargin(window, this, 260.0, 310.0),
        };

        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the calendar popup if open.
    /// </summary>
    public void Close()
    {
        if (_activeOverlay is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
        InvalidateVisual();
    }

    /// <summary>
    /// Measures the date picker input bar to NaiveUI's 34px medium height.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired input size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double w = double.IsNaN(Width) ? 220.0 : Width;
        return new Size(w, NaiveTheme.Metrics.HeightMedium);
    }

    /// <summary>
    /// Renders the input frame, formatted date or placeholder, and trailing calendar/clear icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        Color bg = IsEffectivelyEnabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border =
            !IsEffectivelyEnabled ? palette.Divider
            : IsOpen ? palette.Primary
            : IsMouseOver ? palette.PrimaryHover
            : palette.Border;

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(rect, radius, radius, border, 1.0, strokeInset: true);

        string display = _selectedDate.HasValue ? GetFormattedText() : _placeholder;
        Color fg =
            !IsEffectivelyEnabled ? palette.TextDisabled
            : _selectedDate.HasValue ? palette.Text2
            : palette.Placeholder;

        Rect textRect = new(rect.X + 12.0, rect.Y, Math.Max(0, rect.Width - 42.0), rect.Height);
        DrawEngineText(
            context,
            display.AsSpan(),
            textRect,
            fg,
            TextAlignment.Left,
            TextAlignment.Center,
            TextWrapping.NoWrap,
            TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );

        const double iconSize = 15.0;
        double iconX = rect.X + rect.Width - 10.0 - iconSize;
        double iconY = rect.Y + (rect.Height - iconSize) * 0.5;
        Rect iconRect = new(iconX, iconY, iconSize, iconSize);

        bool showClear =
            IsClearable && _selectedDate.HasValue && IsMouseOver && IsEffectivelyEnabled;
        if (showClear)
        {
            _clearRect = new Rect(
                iconX - Bounds.X - 4.0,
                iconY - Bounds.Y - 4.0,
                iconSize + 8.0,
                iconSize + 8.0
            );
            NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, palette.Text3);
        }
        else
        {
            _clearRect = default;
            NaiveIcons.Draw(context, NaiveIconKind.Calendar, iconRect, palette.Text3);
        }
    }

    /// <summary>
    /// Repaints hover state (including clear icon swap) when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores default visual state when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Clears the value when clicking the clear icon, or toggles the calendar overlay.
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

        e.Handled = true;
        Point pos = e.GetPosition(this);
        if (_clearRect.Width > 0 && _clearRect.Contains(pos))
        {
            SelectedDate = null;
            return;
        }

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }
}
