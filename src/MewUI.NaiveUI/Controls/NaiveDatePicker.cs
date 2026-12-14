using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a quick-select shortcut button rendered in the footer bar of a <see cref="NaiveDatePicker"/>,
/// mirroring NaiveUI's <c>shortcuts</c> prop for both single dates and date ranges.
/// </summary>
public sealed class NaiveDateShortcut
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDateShortcut"/> class.
    /// </summary>
    /// <param name="label">
    /// Display label on the shortcut button.
    /// </param>
    /// <param name="singleResolver">
    /// Optional single date-time resolver.
    /// </param>
    /// <param name="rangeResolver">
    /// Optional start/end date-time range resolver.
    /// </param>
    private NaiveDateShortcut(
        string label,
        Func<DateTime>? singleResolver,
        Func<(DateTime Start, DateTime End)>? rangeResolver
    )
    {
        Label = label;
        SingleResolver = singleResolver;
        RangeResolver = rangeResolver;
    }

    /// <summary>
    /// Gets the display label of this shortcut.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// Gets the single date-time resolver when configured for single-value pickers.
    /// </summary>
    public Func<DateTime>? SingleResolver { get; }

    /// <summary>
    /// Gets the date-time range resolver when configured for range pickers.
    /// </summary>
    public Func<(DateTime Start, DateTime End)>? RangeResolver { get; }

    /// <summary>
    /// Creates a shortcut resolving a dynamic single <see cref="DateTime"/>.
    /// </summary>
    /// <param name="label">
    /// Shortcut label.
    /// </param>
    /// <param name="resolve">
    /// Resolver invoked when clicked.
    /// </param>
    /// <returns>
    /// A configured <see cref="NaiveDateShortcut"/>.
    /// </returns>
    public static NaiveDateShortcut ForDate(string label, Func<DateTime> resolve) =>
        new(label, resolve, null);

    /// <summary>
    /// Creates a shortcut resolving a fixed <see cref="DateOnly"/>.
    /// </summary>
    /// <param name="label">
    /// Shortcut label.
    /// </param>
    /// <param name="date">
    /// Target date.
    /// </param>
    /// <returns>
    /// A configured <see cref="NaiveDateShortcut"/>.
    /// </returns>
    public static NaiveDateShortcut ForDate(string label, DateOnly date) =>
        new(label, () => date.ToDateTime(TimeOnly.MinValue), null);

    /// <summary>
    /// Creates a shortcut resolving a dynamic <see cref="DateTime"/> range.
    /// </summary>
    /// <param name="label">
    /// Shortcut label.
    /// </param>
    /// <param name="resolve">
    /// Range resolver invoked when clicked.
    /// </param>
    /// <returns>
    /// A configured <see cref="NaiveDateShortcut"/>.
    /// </returns>
    public static NaiveDateShortcut ForRange(
        string label,
        Func<(DateTime Start, DateTime End)> resolve
    ) => new(label, null, resolve);

    /// <summary>
    /// Creates a shortcut resolving a fixed <see cref="DateOnly"/> range.
    /// </summary>
    /// <param name="label">
    /// Shortcut label.
    /// </param>
    /// <param name="start">
    /// Range start date.
    /// </param>
    /// <param name="end">
    /// Range end date.
    /// </param>
    /// <returns>
    /// A configured <see cref="NaiveDateShortcut"/>.
    /// </returns>
    public static NaiveDateShortcut ForRange(string label, DateOnly start, DateOnly end) =>
        new(label, null, () =>
            (start.ToDateTime(TimeOnly.MinValue), end.ToDateTime(new TimeOnly(23, 59, 59)))
        );
}

/// <summary>
/// NaiveUI date picker matching <c>n-date-picker</c> across Date, DateTime, DateRange, DateTimeRange, Month, Year,
/// Quarter, and Week modes with dual-calendar range selection, inline time steppers, year/month drill-down navigation,
/// shortcuts, disabled-date predicates, customizable footer actions, inline panel mode, sizes, and validation statuses.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>数据录入/日期选择器</c> and NaiveUI web <c>n-date-picker</c>. Renders trigger and panel
/// content via stateless <see cref="NaiveTextDrawing"/> (zero layout side-effects during render) and supports
/// both anchored floating overlay mode and inline <see cref="IsPanel"/> mode.
/// </remarks>
public class NaiveDatePicker : UserControl
{
    /// <summary>
    /// NaiveUI enter transition curve matching CSS <c>cubic-bezier(0.0, 0.0, 0.2, 1.0)</c>.
    /// </summary>
    private static readonly Func<double, double> EnterEasing = Easing.CubicBezier(
        0.0,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Configured footer shortcut buttons.
    /// </summary>
    private readonly List<NaiveDateShortcut> _shortcuts = [];

    /// <summary>
    /// Active anchored overlay backdrop when open in popup mode.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active popup surface when open.
    /// </summary>
    private NaiveDatePickerPopupSurface? _activeSurface;

    /// <summary>
    /// Active composite panel hosted inside <see cref="_activeSurface"/> when open in popup mode.
    /// </summary>
    private NaiveDatePickerCompositePanel? _activeComposite;

    /// <summary>
    /// Inline composite panel hosted directly as <see cref="ContentControl.Content"/> when <see cref="IsPanel"/> is <c>true</c>.
    /// </summary>
    private NaiveDatePickerCompositePanel? _inlineComposite;

    /// <summary>
    /// Host window owning the active overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Active VSync reveal clock for popup opening.
    /// </summary>
    private AnimationClock? _openClock;

    /// <summary>
    /// Cached local hit rectangle for the trailing clear button.
    /// </summary>
    private Rect _clearRect;

    /// <summary>
    /// Tracks whether this control is attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Backing field for <see cref="PickerType"/>.
    /// </summary>
    private NaiveDatePickerType _pickerType = NaiveDatePickerType.Date;

    /// <summary>
    /// Backing field for <see cref="PickerSize"/>.
    /// </summary>
    private NaiveSize _pickerSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="SelectedDateTime"/> (and synchronized <see cref="SelectedDate"/>).
    /// </summary>
    private DateTime? _selectedDateTime;

    /// <summary>
    /// Backing field for <see cref="SelectedRange"/>.
    /// </summary>
    private (DateTime Start, DateTime End)? _selectedRange;

    /// <summary>
    /// Explicit custom single-mode placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Explicit custom range start placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customStartPlaceholder;

    /// <summary>
    /// Explicit custom range end placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customEndPlaceholder;

    /// <summary>
    /// Tracks whether this date picker is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Explicit custom range separator text override; when <c>null</c>, renders NaiveUI's right-arrow vector icon.
    /// </summary>
    private string? _separatorOverride;

    /// <summary>
    /// Explicit user format override, or <c>null</c> to resolve automatically per <see cref="PickerType"/>.
    /// </summary>
    private string? _formatOverride;

    /// <summary>
    /// Backing field for <see cref="TimePickerFormat"/>.
    /// </summary>
    private string _timePickerFormat = "HH:mm:ss";

    /// <summary>
    /// Explicit footer actions override, or <c>null</c> to resolve NaiveUI defaults per <see cref="PickerType"/>.
    /// </summary>
    private NaiveDatePickerActions? _actionsOverride;

    /// <summary>
    /// Backing field for <see cref="IsDateDisabled"/>.
    /// </summary>
    private Func<DateOnly, bool>? _isDateDisabled;

    /// <summary>
    /// Backing field for <see cref="IsPanel"/>.
    /// </summary>
    private bool _isPanel;

    /// <summary>
    /// Tracks whether the user explicitly set a custom width on this picker.
    /// </summary>
    private bool _hasExplicitWidth;

    /// <summary>
    /// Occurs whenever <see cref="SelectedDate"/> changes.
    /// </summary>
    public event Action<DateOnly?>? SelectedDateChanged;

    /// <summary>
    /// Occurs whenever <see cref="SelectedDateTime"/> changes.
    /// </summary>
    public event Action<DateTime?>? SelectedDateTimeChanged;

    /// <summary>
    /// Occurs whenever <see cref="SelectedRange"/> changes in range modes.
    /// </summary>
    public event Action<(DateTime Start, DateTime End)?>? SelectedRangeChanged;

    /// <summary>
    /// Occurs when the user clicks the inline or footer Clear button.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDatePicker"/> class.
    /// </summary>
    public NaiveDatePicker()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDatePicker"/> class with a specific <see cref="NaiveDatePickerType"/>.
    /// </summary>
    /// <param name="pickerType">
    /// Initial selection mode.
    /// </param>
    public NaiveDatePicker(NaiveDatePickerType pickerType)
        : this()
    {
        PickerType = pickerType;
    }

    /// <summary>
    /// Gets or sets the picker mode (<c>Date</c>, <c>DateTime</c>, <c>DateRange</c>, <c>DateTimeRange</c>,
    /// <c>Month</c>, <c>Year</c>, <c>Quarter</c>, or <c>Week</c>).
    /// </summary>
    public NaiveDatePickerType PickerType
    {
        get => _pickerType;
        set
        {
            if (_pickerType == value)
            {
                return;
            }

            _pickerType = value;
            if (_isPanel)
            {
                RebuildInlinePanel();
            }

            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier of the input trigger.
    /// </summary>
    public NaiveSize PickerSize
    {
        get => _pickerSize;
        set
        {
            _pickerSize = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the validation status border color (<c>Default</c>, <c>Success</c>, <c>Warning</c>, or <c>Error</c>).
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the selected date value (synchronized with <see cref="SelectedDateTime"/>), or <c>null</c> when cleared.
    /// </summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDateTime.HasValue ? DateOnly.FromDateTime(_selectedDateTime.Value) : null;
        set
        {
            DateTime? next = value.HasValue
                ? value.Value.ToDateTime(
                    _selectedDateTime.HasValue
                        ? TimeOnly.FromDateTime(_selectedDateTime.Value)
                        : TimeOnly.MinValue
                )
                : null;
            SetSelectedDateTimeInternal(next);
        }
    }

    /// <summary>
    /// Gets or sets the selected date and time value (for single modes), or <c>null</c> when cleared.
    /// </summary>
    public DateTime? SelectedDateTime
    {
        get => _selectedDateTime;
        set => SetSelectedDateTimeInternal(value);
    }

    /// <summary>
    /// Gets or sets the selected start and end date-time pair (for <c>DateRange</c> and <c>DateTimeRange</c> modes).
    /// </summary>
    public (DateTime Start, DateTime End)? SelectedRange
    {
        get => _selectedRange;
        set
        {
            (DateTime Start, DateTime End)? normalized = value.HasValue
                ? (
                    value.Value.Start <= value.Value.End
                        ? value.Value
                        : (value.Value.End, value.Value.Start)
                )
                : null;

            if (_selectedRange != normalized)
            {
                _selectedRange = normalized;
                _inlineComposite?.SyncFromOwner();
                InvalidateVisual();
                SelectedRangeChanged?.Invoke(_selectedRange);
            }
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text displayed in single modes when unset
    /// (defaults to <see cref="NaiveLocale.DatePlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.DatePlaceholder;
        set
        {
            _customPlaceholder = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the start-date placeholder displayed in range modes when unset
    /// (defaults to <see cref="NaiveLocale.StartDatePlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string StartPlaceholder
    {
        get => _customStartPlaceholder ?? NaiveI18n.Current.StartDatePlaceholder;
        set
        {
            _customStartPlaceholder = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the end-date placeholder displayed in range modes when unset
    /// (defaults to <see cref="NaiveLocale.EndDatePlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string EndPlaceholder
    {
        get => _customEndPlaceholder ?? NaiveI18n.Current.EndDatePlaceholder;
        set
        {
            _customEndPlaceholder = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a custom text separator rendered between start and end values in range modes.
    /// Defaults to <c>"-"</c> for formatted text and draws a right-arrow icon in the input trigger unless explicitly overridden.
    /// </summary>
    public string Separator
    {
        get => _separatorOverride ?? "-";
        set
        {
            _separatorOverride = string.IsNullOrEmpty(value) ? null : value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the display format string; defaults cleanly per <see cref="PickerType"/> when not explicitly overridden.
    /// </summary>
    public string Format
    {
        get => _formatOverride ?? GetDefaultFormat(_pickerType);
        set
        {
            _formatOverride = string.IsNullOrEmpty(value) ? null : value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the format string applied to the embedded <see cref="NaiveTimePicker"/> inside
    /// <c>DateTime</c> and <c>DateTimeRange</c> panels (matching NaiveUI <c>time-picker-format</c>; defaults to <c>"HH:mm:ss"</c>).
    /// </summary>
    public string TimePickerFormat
    {
        get => _timePickerFormat;
        set
        {
            string normalized = string.IsNullOrWhiteSpace(value) ? "HH:mm:ss" : value;
            if (string.Equals(_timePickerFormat, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _timePickerFormat = normalized;
            if (_isPanel)
            {
                RebuildInlinePanel();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hovering a populated selection reveals a clear button.
    /// </summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the calendar renders directly inline instead of inside a popup overlay.
    /// </summary>
    public bool IsPanel
    {
        get => _isPanel;
        set
        {
            if (_isPanel == value)
            {
                return;
            }

            _isPanel = value;
            Cursor = value ? null : CursorType.Hand;
            if (value)
            {
                Close();
                RebuildInlinePanel();
            }
            else
            {
                _inlineComposite?.CloseNestedPopups();
                _inlineComposite = null;
                Content = null;
                Padding = new Thickness(0);
            }

            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the footer action buttons displayed inside the picker panel.
    /// </summary>
    public NaiveDatePickerActions Actions
    {
        get => _actionsOverride ?? GetDefaultActions(_pickerType);
        set
        {
            _actionsOverride = value;
            if (_isPanel)
            {
                RebuildInlinePanel();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional predicate returning <c>true</c> for dates that should be disabled.
    /// </summary>
    public Func<DateOnly, bool>? IsDateDisabled
    {
        get => _isDateDisabled;
        set
        {
            _isDateDisabled = value;
            _inlineComposite?.InvalidateCalendar();
        }
    }

    /// <summary>
    /// Gets the configured footer shortcuts.
    /// </summary>
    public IReadOnlyList<NaiveDateShortcut> Shortcuts => _shortcuts;

    /// <summary>
    /// Gets a value indicating whether the picker operates in a range mode (<c>DateRange</c> or <c>DateTimeRange</c>).
    /// </summary>
    public bool IsRangeMode =>
        _pickerType is NaiveDatePickerType.DateRange or NaiveDatePickerType.DateTimeRange;

    /// <summary>
    /// Gets a value indicating whether the picker includes time selection (<c>DateTime</c> or <c>DateTimeRange</c>).
    /// </summary>
    public bool HasTimePart =>
        _pickerType is NaiveDatePickerType.DateTime or NaiveDatePickerType.DateTimeRange;

    /// <summary>
    /// Gets a value indicating whether the calendar popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Configures <see cref="PickerType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Target picker mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetType(NaiveDatePickerType type)
    {
        PickerType = type;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PickerSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetSize(NaiveSize size)
    {
        PickerSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder prompt text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures range <see cref="StartPlaceholder"/> and <see cref="EndPlaceholder"/> fluently.
    /// </summary>
    /// <param name="startPlaceholder">
    /// Start placeholder text.
    /// </param>
    /// <param name="endPlaceholder">
    /// End placeholder text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetRangePlaceholders(string startPlaceholder, string endPlaceholder)
    {
        StartPlaceholder = startPlaceholder;
        EndPlaceholder = endPlaceholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Format"/> fluently.
    /// </summary>
    /// <param name="format">
    /// Custom .NET format string.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetFormat(string format)
    {
        Format = format;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TimePickerFormat"/> fluently for the embedded time picker in <c>DateTime</c> and
    /// <c>DateTimeRange</c> modes.
    /// </summary>
    /// <param name="format">
    /// Time format string (for example <c>"HH:mm:ss"</c> or <c>"HH:mm"</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetTimePickerFormat(string format)
    {
        TimePickerFormat = format;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether the inline clear button is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsPanel"/> inline panel mode fluently.
    /// </summary>
    /// <param name="panel">
    /// <c>true</c> to render directly inline; <c>false</c> for popup trigger mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker AsPanel(bool panel = true)
    {
        IsPanel = panel;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Actions"/> footer buttons fluently.
    /// </summary>
    /// <param name="actions">
    /// Bitwise combination of <see cref="NaiveDatePickerActions"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetActions(NaiveDatePickerActions actions)
    {
        Actions = actions;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsDateDisabled"/> predicate fluently.
    /// </summary>
    /// <param name="predicate">
    /// Predicate returning <c>true</c> for dates that cannot be selected.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetDateDisabled(Func<DateOnly, bool>? predicate)
    {
        IsDateDisabled = predicate;
        return this;
    }

    /// <summary>
    /// Replaces the footer shortcut list fluently.
    /// </summary>
    /// <param name="shortcuts">
    /// Shortcut descriptors to show in the footer bar.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetShortcuts(IEnumerable<NaiveDateShortcut> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        List<NaiveDateShortcut> nextShortcuts = [.. shortcuts];
        _shortcuts.Clear();
        _shortcuts.AddRange(nextShortcuts);
        if (_isPanel)
        {
            RebuildInlinePanel();
        }

        return this;
    }

    /// <summary>
    /// Configures an explicit trigger width fluently.
    /// </summary>
    /// <param name="width">
    /// Trigger width in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker SetWidth(double width)
    {
        Width = width;
        _hasExplicitWidth = true;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable the picker; <c>false</c> to enable it.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDatePicker"/> instance.
    /// </returns>
    public NaiveDatePicker Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        Cursor = disabled || _isPanel ? null : CursorType.Hand;
        if (disabled)
        {
            Close();
        }

        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Formats the active selection using <see cref="Format"/> and <see cref="PickerType"/>, or returns empty string when unset.
    /// </summary>
    /// <returns>
    /// Formatted date, date-time, quarter, week, or range text.
    /// </returns>
    public string GetFormattedText()
    {
        if (IsRangeMode)
        {
            if (!_selectedRange.HasValue)
            {
                return string.Empty;
            }

            string s = FormatSingleDateTime(_selectedRange.Value.Start);
            string e = FormatSingleDateTime(_selectedRange.Value.End);
            return $"{s} {Separator} {e}";
        }

        return _selectedDateTime.HasValue
            ? FormatSingleDateTime(_selectedDateTime.Value)
            : string.Empty;
    }

    /// <summary>
    /// Opens the anchored calendar popup inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window for headless tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen || _isPanel || !IsEffectivelyEnabled)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        NaiveDatePickerCompositePanel composite = new(this, isInline: false);
        Size panelSize = composite.ComputePreferredSize();
        Thickness finalMargin = NaiveOverlayAnchorHelper.ComputeBelowMargin(
            window,
            this,
            panelSize.Width + 2.0,
            panelSize.Height + 2.0
        );

        NaiveDatePickerPopupSurface surface = new(composite) { Margin = finalMargin };

        _activeComposite = composite;
        _activeSurface = surface;
        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);

        AnimatePopupReveal(surface, finalMargin);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the calendar popup (and any nested embedded time picker popup) if open.
    /// </summary>
    public void Close()
    {
        StopOpenAnimation();
        _activeComposite?.CloseNestedPopups();
        _inlineComposite?.CloseNestedPopups();
        if (_activeOverlay is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _activeSurface = null;
        _activeComposite = null;
        _hostWindow = null;
        InvalidateVisual();
    }

    /// <summary>
    /// Applies a <see cref="NaiveDateShortcut"/> programmatically, updating the single date or range value.
    /// </summary>
    /// <param name="shortcut">
    /// Shortcut to execute.
    /// </param>
    /// <param name="closePopup">
    /// Whether to close an open popup after applying the shortcut.
    /// </param>
    public void ApplyShortcut(NaiveDateShortcut shortcut, bool closePopup = true)
    {
        ArgumentNullException.ThrowIfNull(shortcut);
        if (IsRangeMode)
        {
            if (shortcut.RangeResolver is not null)
            {
                SelectedRange = shortcut.RangeResolver();
            }
            else if (shortcut.SingleResolver is not null)
            {
                DateTime dt = shortcut.SingleResolver();
                SelectedRange = (dt, dt);
            }
        }
        else
        {
            if (shortcut.SingleResolver is not null)
            {
                SelectedDateTime = shortcut.SingleResolver();
            }
            else if (shortcut.RangeResolver is not null)
            {
                SelectedDateTime = shortcut.RangeResolver().Start;
            }
        }

        if (closePopup)
        {
            Close();
        }
    }

    /// <summary>
    /// Tracks visual tree attachment and closes any open popup when detached.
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
        if (_isAttached)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            ApplyLocale();
        }
        else
        {
            if (_localeSubscribed)
            {
                NaiveI18n.Changed -= HandleLocaleChanged;
                _localeSubscribed = false;
            }

            Close();
        }
    }

    /// <summary>
    /// Cleans up active popup overlays, locale subscription, and animations on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Refreshes trigger placeholders and any inline panel when the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => ApplyLocale();

    /// <summary>
    /// Repaints the date picker trigger and inline calendar panel for the active locale.
    /// </summary>
    private void ApplyLocale()
    {
        _inlineComposite?.RefreshLocale();
        InvalidateVisual();
    }

    /// <summary>
    /// Measures either the inline embedded panel or the compact NaiveUI trigger bar.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (_isPanel && _inlineComposite is not null)
        {
            return base.MeasureContent(availableSize);
        }

        double defaultWidth = _pickerType switch
        {
            NaiveDatePickerType.DateTimeRange => 370.0,
            NaiveDatePickerType.DateRange => 270.0,
            NaiveDatePickerType.DateTime => 220.0,
            _ => 210.0,
        };
        double w = !double.IsNaN(Width) && (_hasExplicitWidth || Width > 0) ? Width : defaultWidth;
        double h = NaiveTheme.Metrics.GetControlHeight(_pickerSize);
        return new Size(w, h);
    }

    /// <summary>
    /// Renders either the bordered inline panel frame or the trigger input bar with single/range readouts and icons.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double radius = metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        if (_isPanel)
        {
            context.FillRoundedRectangle(rect, radius, radius, palette.CardBackground);
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                palette.IsDark ? palette.Border : palette.Divider,
                1.0,
                strokeInset: true
            );
            return;
        }

        bool enabled = IsEffectivelyEnabled;
        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color accentBorder = ResolveAccentBorder(palette);
        Color border =
            !enabled ? palette.Divider
            : IsOpen ? accentBorder
            : IsMouseOver ? ResolveHoverBorder(palette)
            : _status is NaiveStatus.Warning or NaiveStatus.Error ? accentBorder
            : palette.Border;

        if (enabled && IsOpen)
        {
            Rect focusRing = new(rect.X - 1.5, rect.Y - 1.5, rect.Width + 3.0, rect.Height + 3.0);
            context.DrawRoundedRectangle(
                focusRing,
                radius + 1.5,
                radius + 1.5,
                accentBorder.WithAlpha(51),
                2.0,
                strokeInset: false
            );
        }

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(rect, radius, radius, border, 1.0, strokeInset: true);

        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        double fontSize = metrics.GetFontSize(_pickerSize);
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = fontSize,
            Weight = FontWeight.Normal,
        };

        bool hasValue = IsRangeMode ? _selectedRange.HasValue : _selectedDateTime.HasValue;
        double textAreaLeft = rect.X + 12.0;
        double textAreaWidth = Math.Max(0.0, rect.Width - 40.0);

        if (IsRangeMode)
        {
            double sepW = 24.0;
            double halfW = Math.Max(0.0, (textAreaWidth - sepW) * 0.5);
            string startText = _selectedRange.HasValue
                ? FormatSingleDateTime(_selectedRange.Value.Start)
                : StartPlaceholder;
            string endText = _selectedRange.HasValue
                ? FormatSingleDateTime(_selectedRange.Value.End)
                : EndPlaceholder;
            Color valueFg =
                !enabled ? palette.TextDisabled
                : _selectedRange.HasValue ? palette.Text2
                : palette.Placeholder;

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                startText,
                new Rect(textAreaLeft, rect.Y, halfW, rect.Height),
                valueFg,
                fontSize: fontSize,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            Color sepColor = enabled ? palette.Text3 : palette.TextDisabled;
            if (!string.IsNullOrEmpty(_separatorOverride))
            {
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in baseStyle,
                    _separatorOverride,
                    new Rect(textAreaLeft + halfW, rect.Y, sepW, rect.Height),
                    sepColor,
                    fontSize: fontSize,
                    horizontalAlignment: TextAlignment.Center,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
            else
            {
                const double arrowSize = 14.0;
                Rect arrowRect = new(
                    textAreaLeft + halfW + (sepW - arrowSize) * 0.5,
                    rect.Y + (rect.Height - arrowSize) * 0.5,
                    arrowSize,
                    arrowSize
                );
                NaiveIcons.Draw(context, NaiveIconKind.ArrowRight, arrowRect, sepColor);
            }

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                endText,
                new Rect(textAreaLeft + halfW + sepW, rect.Y, halfW, rect.Height),
                valueFg,
                fontSize: fontSize,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }
        else
        {
            string display = hasValue ? GetFormattedText() : Placeholder;
            Color fg =
                !enabled ? palette.TextDisabled
                : hasValue ? palette.Text2
                : palette.Placeholder;
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                display,
                new Rect(textAreaLeft, rect.Y, textAreaWidth, rect.Height),
                fg,
                fontSize: fontSize,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }

        // Trailing circular clear button or calendar icon.
        bool showClear = IsClearable && hasValue && IsMouseOver && enabled;
        if (showClear)
        {
            const double btnSize = 16.0;
            double btnX = rect.Right - 9.0 - btnSize;
            double btnY = rect.Y + (rect.Height - btnSize) * 0.5;
            Rect btnRect = new(btnX, btnY, btnSize, btnSize);
            _clearRect = new Rect(
                btnX - Bounds.X - 3.0,
                btnY - Bounds.Y - 3.0,
                btnSize + 6.0,
                btnSize + 6.0
            );
            context.FillRoundedRectangle(
                btnRect,
                btnSize * 0.5,
                btnSize * 0.5,
                palette.Text3.WithAlpha(165)
            );
            const double glyphSize = 10.0;
            Rect glyphRect = new(
                btnX + (btnSize - glyphSize) * 0.5,
                btnY + (btnSize - glyphSize) * 0.5,
                glyphSize,
                glyphSize
            );
            Color glyphColor = palette.IsDark ? Color.FromHex("#18181C") : Color.FromHex("#FFFFFF");
            NaiveIcons.Draw(context, NaiveIconKind.Close, glyphRect, glyphColor);
        }
        else
        {
            _clearRect = default;
            const double iconSize = 15.0;
            double iconX = rect.Right - 10.0 - iconSize;
            double iconY = rect.Y + (rect.Height - iconSize) * 0.5;
            NaiveIcons.Draw(
                context,
                NaiveIconKind.Calendar,
                new Rect(iconX, iconY, iconSize, iconSize),
                enabled ? palette.Text3 : palette.TextDisabled
            );
        }
    }

    /// <summary>
    /// Repaints hover state when pointer enters the trigger.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (!_isPanel)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Restores default visual state when pointer leaves the trigger.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (!_isPanel)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears selection on clear icon click or toggles the calendar popup in trigger mode.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_isPanel || !IsEffectivelyEnabled || e.Button != MouseButton.Left)
        {
            return;
        }

        e.Handled = true;
        Point pos = e.GetPosition(this);
        if (_clearRect.Width > 0 && _clearRect.Contains(pos))
        {
            ClearSelection(raiseCleared: true);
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

    /// <summary>
    /// Formats a single <see cref="DateTime"/> respecting <see cref="PickerType"/> (Quarter/Week special formats)
    /// and any explicit <see cref="Format"/> override.
    /// </summary>
    /// <param name="dt">
    /// Date-time value to format.
    /// </param>
    /// <returns>
    /// Formatted string.
    /// </returns>
    internal string FormatSingleDateTime(DateTime dt)
    {
        if (!string.IsNullOrEmpty(_formatOverride))
        {
            return dt.ToString(_formatOverride, CultureInfo.InvariantCulture);
        }

        return _pickerType switch
        {
            NaiveDatePickerType.DateTime or NaiveDatePickerType.DateTimeRange => dt.ToString(
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture
            ),
            NaiveDatePickerType.Month => dt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            NaiveDatePickerType.Year => dt.ToString("yyyy", CultureInfo.InvariantCulture),
            NaiveDatePickerType.Quarter => $"{dt.Year:D4}-Q{(dt.Month - 1) / 3 + 1}",
            NaiveDatePickerType.Week => $"{ISOWeek.GetYear(dt):D4}-W{ISOWeek.GetWeekOfYear(dt):D2}",
            _ => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
    }

    /// <summary>
    /// Clears the active single or range selection and optionally raises <see cref="Cleared"/>.
    /// </summary>
    /// <param name="raiseCleared">
    /// Whether to invoke <see cref="Cleared"/>.
    /// </param>
    internal void ClearSelection(bool raiseCleared)
    {
        if (IsRangeMode)
        {
            SelectedRange = null;
        }
        else
        {
            SetSelectedDateTimeInternal(null);
        }

        if (raiseCleared)
        {
            Cleared?.Invoke();
        }
    }

    /// <summary>
    /// Updates <see cref="_selectedDateTime"/> and notifies both <see cref="SelectedDateChanged"/> and
    /// <see cref="SelectedDateTimeChanged"/> without redundant invocations.
    /// </summary>
    /// <param name="next">
    /// New date-time value, or <c>null</c> to clear.
    /// </param>
    private void SetSelectedDateTimeInternal(DateTime? next)
    {
        DateOnly? oldDate = _selectedDateTime.HasValue
            ? DateOnly.FromDateTime(_selectedDateTime.Value)
            : null;
        DateOnly? newDate = next.HasValue ? DateOnly.FromDateTime(next.Value) : null;
        bool dateTimeChanged = _selectedDateTime != next;

        if (!dateTimeChanged)
        {
            return;
        }

        _selectedDateTime = next;
        _inlineComposite?.SyncFromOwner();
        InvalidateVisual();

        if (oldDate != newDate)
        {
            SelectedDateChanged?.Invoke(newDate);
        }

        SelectedDateTimeChanged?.Invoke(_selectedDateTime);
    }

    /// <summary>
    /// Reconstructs the embedded inline calendar panel when <see cref="IsPanel"/> is <c>true</c>.
    /// </summary>
    private void RebuildInlinePanel()
    {
        _inlineComposite?.CloseNestedPopups();
        _inlineComposite = new NaiveDatePickerCompositePanel(this, isInline: true);
        Padding = new Thickness(1);
        Content = _inlineComposite;
    }

    /// <summary>
    /// Animates the popup reveal smoothly via VSync <see cref="AnimationClock"/>.
    /// </summary>
    /// <param name="surface">
    /// Popup surface to animate.
    /// </param>
    /// <param name="finalMargin">
    /// Target resting margin.
    /// </param>
    private void AnimatePopupReveal(NaiveDatePickerPopupSurface surface, Thickness finalMargin)
    {
        StopOpenAnimation();
        if (!Application.IsRunning || !_isAttached)
        {
            surface.Margin = finalMargin;
            return;
        }

        const double offsetStart = -5.0;
        surface.Margin = new Thickness(finalMargin.Left, finalMargin.Top + offsetStart, 0, 0);

        AnimationClock clock = new(TimeSpan.FromMilliseconds(140), EnterEasing)
        {
            TickCallback = p =>
            {
                double t = Math.Clamp(p, 0.0, 1.0);
                double dy = offsetStart * (1.0 - t);
                surface.Margin = new Thickness(finalMargin.Left, finalMargin.Top + dy, 0, 0);
            },
            CompletedCallback = () =>
            {
                surface.Margin = finalMargin;
                _openClock = null;
            },
        };
        _openClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops and clears the active popup reveal clock if running.
    /// </summary>
    private void StopOpenAnimation()
    {
        if (_openClock is not null)
        {
            _openClock.Stop();
            _openClock = null;
        }
    }

    /// <summary>
    /// Resolves the focused/validation border color for the active <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Accent border color.
    /// </returns>
    private Color ResolveAccentBorder(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.Primary,
        };

    /// <summary>
    /// Resolves the pointer-hover border color for the active <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Hover border color.
    /// </returns>
    private Color ResolveHoverBorder(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.PrimaryHover,
        };

    /// <summary>
    /// Resolves the default display format for <paramref name="type"/>.
    /// </summary>
    /// <param name="type">
    /// Picker mode.
    /// </param>
    /// <returns>
    /// Canonical NaiveUI format string.
    /// </returns>
    private static string GetDefaultFormat(NaiveDatePickerType type) =>
        type switch
        {
            NaiveDatePickerType.DateTime or NaiveDatePickerType.DateTimeRange =>
                "yyyy-MM-dd HH:mm:ss",
            NaiveDatePickerType.Month => "yyyy-MM",
            NaiveDatePickerType.Year => "yyyy",
            NaiveDatePickerType.Quarter => "yyyy-'Q'q",
            NaiveDatePickerType.Week => "yyyy-'W'ww",
            _ => "yyyy-MM-dd",
        };

    /// <summary>
    /// Resolves the default footer actions matching NaiveUI <c>n-date-picker</c> per mode.
    /// </summary>
    /// <param name="type">
    /// Picker mode.
    /// </param>
    /// <returns>
    /// Default footer actions flags.
    /// </returns>
    private static NaiveDatePickerActions GetDefaultActions(NaiveDatePickerType type) =>
        type switch
        {
            NaiveDatePickerType.DateTime
            or NaiveDatePickerType.DateRange
            or NaiveDatePickerType.DateTimeRange => NaiveDatePickerActions.Clear
                | NaiveDatePickerActions.Now
                | NaiveDatePickerActions.Confirm,
            _ => NaiveDatePickerActions.Clear | NaiveDatePickerActions.Now,
        };
}

/// <summary>
/// Opaque elevated popup surface hosting <see cref="NaiveDatePickerCompositePanel"/>.
/// </summary>
internal sealed class NaiveDatePickerPopupSurface : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDatePickerPopupSurface"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner composite date picker panel.
    /// </param>
    internal NaiveDatePickerPopupSurface(Element content)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = new Thickness(1);
        Content = content;
    }

    /// <summary>
    /// Prevents clicks inside the date picker popup from bubbling to the dismissal backdrop.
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
    /// Renders the opaque NaiveUI popover surface with drop shadow and Dark Mode hairline border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        context.DrawBoxShadow(rect, radius, 16.0, palette.ShadowColor, 0.0, 5.0);
        context.FillRoundedRectangle(rect, radius, radius, palette.PopoverBackground);
        if (palette.IsDark)
        {
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                palette.Border,
                1.0,
                strokeInset: true
            );
        }
    }
}

/// <summary>
/// Composes NaiveUI web's optional top editable Date + <see cref="NaiveTimePicker"/> header bar
/// (for <c>DateTime</c> and <c>DateTimeRange</c> modes) above <see cref="NaiveDatePickerPanel"/>.
/// </summary>
internal sealed class NaiveDatePickerCompositePanel : UserControl
{
    /// <summary>
    /// Total height of the top Date + Time header bar including its flush bottom 1px divider in DIPs.
    /// </summary>
    private const double HeaderInputBarHeight = 45.0;

    /// <summary>
    /// Accepted date input strings when the user types directly into a top header date <see cref="TextBox"/>.
    /// </summary>
    private static readonly string[] DateInputFormats =
    [
        "yyyy-MM-dd",
        "yyyy/MM/dd",
        "yyyy-M-d",
        "yyyy/M/d",
    ];

    /// <summary>
    /// Owning <see cref="NaiveDatePicker"/> instance.
    /// </summary>
    private readonly NaiveDatePicker _owner;

    /// <summary>
    /// Inner calendar grid and footer panel.
    /// </summary>
    private readonly NaiveDatePickerPanel _calendarPanel;

    /// <summary>
    /// Editable date input box for single <c>DateTime</c> or range start date.
    /// </summary>
    private readonly TextBox? _startDateInput;

    /// <summary>
    /// Embedded <see cref="NaiveTimePicker"/> for single <c>DateTime</c> or range start time.
    /// </summary>
    private readonly NaiveTimePicker? _startTimeInput;

    /// <summary>
    /// Editable end date input box for <c>DateTimeRange</c>.
    /// </summary>
    private readonly TextBox? _endDateInput;

    /// <summary>
    /// Embedded <see cref="NaiveTimePicker"/> for <c>DateTimeRange</c> end time.
    /// </summary>
    private readonly NaiveTimePicker? _endTimeInput;

    /// <summary>
    /// Re-entrancy guard preventing header synchronization from echoing back into calendar state.
    /// </summary>
    private bool _suppressHeaderSync;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDatePickerCompositePanel"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning date picker control.
    /// </param>
    /// <param name="isInline">
    /// Whether hosted inline inside <see cref="NaiveDatePicker"/> (<c>IsPanel = true</c>).
    /// </param>
    internal NaiveDatePickerCompositePanel(NaiveDatePicker owner, bool isInline)
    {
        _owner = owner;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = new Thickness(0);

        _calendarPanel = new NaiveDatePickerPanel(owner, isInline);
        if (!owner.HasTimePart)
        {
            Content = _calendarPanel;
            return;
        }

        _calendarPanel.PendingStateChanged += SyncHeaderFromPanel;

        string timeFormat = owner.TimePickerFormat;
        bool use12Hours = timeFormat.Contains('h') || timeFormat.Contains('t');
        StackPanel headerRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            Padding = new Thickness(10, 8, 10, 8),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (owner.IsRangeMode)
        {
            NaiveLocale locale = NaiveI18n.Current;
            _startDateInput = CreateDateInput(owner.StartPlaceholder, 110.0, isStart: true);
            _startTimeInput = CreateTimeInput(
                timeFormat,
                use12Hours,
                locale.StartTimePlaceholder,
                118.0,
                isStart: true
            );
            NaiveIcon arrow = new(NaiveIconKind.ArrowRight, 14.0)
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 2, 0),
            };
            _endDateInput = CreateDateInput(owner.EndPlaceholder, 110.0, isStart: false);
            _endTimeInput = CreateTimeInput(
                timeFormat,
                use12Hours,
                locale.EndTimePlaceholder,
                118.0,
                isStart: false
            );

            headerRow.Add(_startDateInput);
            headerRow.Add(_startTimeInput);
            headerRow.Add(arrow);
            headerRow.Add(_endDateInput);
            headerRow.Add(_endTimeInput);
        }
        else
        {
            _startDateInput = CreateDateInput("yyyy-MM-dd", 118.0, isStart: true);
            _startTimeInput = CreateTimeInput(
                timeFormat,
                use12Hours,
                "HH:mm:ss",
                120.0,
                isStart: true
            );
            headerRow.Add(_startDateInput);
            headerRow.Add(_startTimeInput);
        }

        NaiveDivider divider = new() { Height = 1.0, Margin = new Thickness(0) };
        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0.0 };
        root.Add(headerRow);
        root.Add(divider);
        root.Add(_calendarPanel);
        Content = root;

        SyncHeaderFromPanel();
    }

    /// <summary>
    /// Computes the preferred composite dimensions including the optional Date+Time top header bar.
    /// </summary>
    /// <returns>
    /// Preferred panel size in DIPs.
    /// </returns>
    internal Size ComputePreferredSize()
    {
        Size calendarSize = _calendarPanel.ComputePreferredSize();
        return _owner.HasTimePart
            ? new Size(calendarSize.Width, HeaderInputBarHeight + calendarSize.Height)
            : calendarSize;
    }

    /// <summary>
    /// Synchronizes calendar and top header controls from the owning <see cref="NaiveDatePicker"/>.
    /// </summary>
    internal void SyncFromOwner()
    {
        _calendarPanel.SyncFromOwner();
        SyncHeaderFromPanel();
    }

    /// <summary>
    /// Refreshes localized header placeholders and repaints the inner calendar grid after a runtime locale change.
    /// </summary>
    internal void RefreshLocale()
    {
        if (_owner.IsRangeMode)
        {
            NaiveLocale locale = NaiveI18n.Current;
            if (_startDateInput is not null)
            {
                _startDateInput.Placeholder = _owner.StartPlaceholder;
            }

            if (_startTimeInput is not null)
            {
                _startTimeInput.Placeholder = locale.StartTimePlaceholder;
            }

            if (_endDateInput is not null)
            {
                _endDateInput.Placeholder = _owner.EndPlaceholder;
            }

            if (_endTimeInput is not null)
            {
                _endTimeInput.Placeholder = locale.EndTimePlaceholder;
            }
        }

        _calendarPanel.InvalidateVisual();
        InvalidateVisual();
    }

    /// <summary>
    /// Invalidates the inner calendar grid visual (for example when <see cref="NaiveDatePicker.IsDateDisabled"/> changes).
    /// </summary>
    internal void InvalidateCalendar() => _calendarPanel.InvalidateVisual();

    /// <summary>
    /// Closes any open nested <see cref="NaiveTimePicker"/> popups hosted in the header bar.
    /// </summary>
    internal void CloseNestedPopups()
    {
        _startTimeInput?.Close();
        _endTimeInput?.Close();
    }

    /// <summary>
    /// Builds a NaiveUI Small editable date <see cref="TextBox"/> wired for live date parsing and blur recovery.
    /// </summary>
    /// <param name="placeholder">
    /// Input placeholder text.
    /// </param>
    /// <param name="width">
    /// Fixed input width in DIPs.
    /// </param>
    /// <param name="isStart">
    /// <c>true</c> for single/start date; <c>false</c> for range end date.
    /// </param>
    /// <returns>
    /// Configured <see cref="TextBox"/>.
    /// </returns>
    private TextBox CreateDateInput(string placeholder, double width, bool isStart)
    {
        TextBox input = new TextBox
        {
            Placeholder = placeholder,
            Width = width,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        }.NaiveSize(NaiveSize.Small);

        input.TextChanged += text => HandleDateTextChanged(input, isStart, text);
        input.LostFocus += () => HandleDateInputLostFocus(input, isStart);
        return input;
    }

    /// <summary>
    /// Builds a NaiveUI Small embedded <see cref="NaiveTimePicker"/> synchronized with pending calendar time.
    /// </summary>
    /// <param name="timeFormat">
    /// Time format string inherited from <see cref="NaiveDatePicker.TimePickerFormat"/>.
    /// </param>
    /// <param name="use12Hours">
    /// Whether 12-hour mode is inferred from <paramref name="timeFormat"/>.
    /// </param>
    /// <param name="placeholder">
    /// Placeholder text when time is unset.
    /// </param>
    /// <param name="width">
    /// Fixed trigger width in DIPs.
    /// </param>
    /// <param name="isStart">
    /// <c>true</c> for single/start time; <c>false</c> for range end time.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveTimePicker"/>.
    /// </returns>
    private NaiveTimePicker CreateTimeInput(
        string timeFormat,
        bool use12Hours,
        string placeholder,
        double width,
        bool isStart
    )
    {
        NaiveTimePicker picker = new NaiveTimePicker { Use12Hours = use12Hours, Width = width }
            .SetSize(NaiveSize.Small)
            .SetFormat(timeFormat)
            .SetPlaceholder(placeholder)
            .Clearable(false)
            .SetActions(NaiveTimePickerActions.Now | NaiveTimePickerActions.Confirm);

        picker.SelectedTimeChanged += time => HandleTimeInputChanged(isStart, time);
        return picker;
    }

    /// <summary>
    /// Parses typed date strings from a header <see cref="TextBox"/> and updates the calendar selection live.
    /// </summary>
    /// <param name="input">
    /// Source date text box.
    /// </param>
    /// <param name="isStart">
    /// <c>true</c> for single/start date; <c>false</c> for range end date.
    /// </param>
    /// <param name="text">
    /// Current raw input text.
    /// </param>
    private void HandleDateTextChanged(TextBox input, bool isStart, string text)
    {
        if (_suppressHeaderSync)
        {
            return;
        }

        string trimmed = text.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            input.NaiveStatus(NaiveStatus.Default);
            return;
        }

        if (
            DateOnly.TryParseExact(
                trimmed,
                DateInputFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly parsed
            )
            && _owner.IsDateDisabled?.Invoke(parsed) != true
        )
        {
            input.NaiveStatus(NaiveStatus.Default);
            _suppressHeaderSync = true;
            try
            {
                _calendarPanel.SetPendingDate(isStart, parsed);
                SyncTimeInputsOnly();
            }
            finally
            {
                _suppressHeaderSync = false;
            }
        }
        else if (trimmed.Length >= 10)
        {
            input.NaiveStatus(NaiveStatus.Error);
        }
    }

    /// <summary>
    /// Restores canonical <c>yyyy-MM-dd</c> formatting and clears any transient parse error when a date input loses focus.
    /// </summary>
    /// <param name="input">
    /// Target date text box.
    /// </param>
    /// <param name="isStart">
    /// <c>true</c> for single/start date; <c>false</c> for range end date.
    /// </param>
    private void HandleDateInputLostFocus(TextBox input, bool isStart)
    {
        if (_suppressHeaderSync)
        {
            return;
        }

        input.NaiveStatus(NaiveStatus.Default);
        DateTime? pending = _owner.IsRangeMode
            ? (isStart ? _calendarPanel.PendingStart : _calendarPanel.PendingEnd)
            : _calendarPanel.PendingSingle;

        string canonical = pending.HasValue
            ? pending.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;
        if (!string.Equals(input.Text, canonical, StringComparison.Ordinal))
        {
            _suppressHeaderSync = true;
            try
            {
                input.Text = canonical;
            }
            finally
            {
                _suppressHeaderSync = false;
            }
        }
    }

    /// <summary>
    /// Applies a time chosen in an embedded <see cref="NaiveTimePicker"/> to the pending calendar selection.
    /// </summary>
    /// <param name="isStart">
    /// <c>true</c> for single/start time; <c>false</c> for range end time.
    /// </param>
    /// <param name="time">
    /// Newly selected time, or <c>null</c>.
    /// </param>
    private void HandleTimeInputChanged(bool isStart, TimeOnly? time)
    {
        if (_suppressHeaderSync || !time.HasValue)
        {
            return;
        }

        _suppressHeaderSync = true;
        try
        {
            _calendarPanel.SetPendingTime(isStart, time.Value);
            SyncDateInputsOnly();
        }
        finally
        {
            _suppressHeaderSync = false;
        }
    }

    /// <summary>
    /// Pushes pending calendar state to all top header date and time controls without feedback recursion.
    /// </summary>
    private void SyncHeaderFromPanel()
    {
        if (!_owner.HasTimePart || _suppressHeaderSync)
        {
            return;
        }

        _suppressHeaderSync = true;
        try
        {
            SyncDateInputsOnly();
            SyncTimeInputsOnly();
        }
        finally
        {
            _suppressHeaderSync = false;
        }
    }

    /// <summary>
    /// Updates header date <see cref="TextBox"/> values from the calendar's pending dates.
    /// </summary>
    private void SyncDateInputsOnly()
    {
        if (_owner.IsRangeMode)
        {
            ApplyDateText(_startDateInput, _calendarPanel.PendingStart);
            ApplyDateText(_endDateInput, _calendarPanel.PendingEnd);
        }
        else
        {
            ApplyDateText(_startDateInput, _calendarPanel.PendingSingle);
        }
    }

    /// <summary>
    /// Updates header <see cref="NaiveTimePicker"/> values from the calendar's pending times.
    /// </summary>
    private void SyncTimeInputsOnly()
    {
        if (_owner.IsRangeMode)
        {
            if (_startTimeInput is not null)
            {
                _startTimeInput.SelectedTime = _calendarPanel.PendingStart.HasValue
                    ? TimeOnly.FromDateTime(_calendarPanel.PendingStart.Value)
                    : null;
            }

            if (_endTimeInput is not null)
            {
                _endTimeInput.SelectedTime = _calendarPanel.PendingEnd.HasValue
                    ? TimeOnly.FromDateTime(_calendarPanel.PendingEnd.Value)
                    : null;
            }
        }
        else if (_startTimeInput is not null)
        {
            _startTimeInput.SelectedTime = _calendarPanel.PendingSingle.HasValue
                ? TimeOnly.FromDateTime(_calendarPanel.PendingSingle.Value)
                : null;
        }
    }

    /// <summary>
    /// Formats <paramref name="value"/> as <c>yyyy-MM-dd</c> into <paramref name="input"/> and clears error status.
    /// </summary>
    /// <param name="input">
    /// Target text box.
    /// </param>
    /// <param name="value">
    /// Pending date-time value, or <c>null</c>.
    /// </param>
    private static void ApplyDateText(TextBox? input, DateTime? value)
    {
        if (input is null)
        {
            return;
        }

        input.NaiveStatus(NaiveStatus.Default);
        string text = value.HasValue
            ? value.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;
        if (!string.Equals(input.Text, text, StringComparison.Ordinal))
        {
            input.Text = text;
        }
    }
}

/// <summary>
/// Interactive stateless-text calendar, month/year/quarter/week grid, dual-calendar range selector,
/// and shortcut/action footer hosted inside <see cref="NaiveDatePicker"/>.
/// </summary>
internal sealed class NaiveDatePickerPanel : Control
{
    /// <summary>
    /// Internal active sub-grid view mode allowing header drill-down from Days to Months and Years.
    /// </summary>
    private enum PanelView
    {
        /// <summary>
        /// Standard 7×6 monthly day grid (single or dual calendar).
        /// </summary>
        Days,

        /// <summary>
        /// 3×4 month grid (<c>Jan..Dec</c>).
        /// </summary>
        Months,

        /// <summary>
        /// 3×4 decade year grid.
        /// </summary>
        Years,

        /// <summary>
        /// 2×2 quarter grid (<c>Q1..Q4</c>).
        /// </summary>
        Quarters,
    }

    /// <summary>
    /// Single day cell dimension in DIPs.
    /// </summary>
    private const double CellSize = 32.0;

    /// <summary>
    /// Default single calendar grid width (<c>7 × 32 + 16</c> DIPs) for date-only modes.
    /// </summary>
    private const double BaseSinglePaneWidth = CellSize * 7.0 + 16.0;

    /// <summary>
    /// Expanded single calendar pane width in DIPs when <see cref="NaiveDatePicker.HasTimePart"/> is <c>true</c>
    /// so the top Date + <see cref="NaiveTimePicker"/> header bar fits cleanly without truncation.
    /// </summary>
    private const double DateTimeSinglePaneWidth = 264.0;

    /// <summary>
    /// Top navigation header height in DIPs.
    /// </summary>
    private const double HeaderHeight = 36.0;

    /// <summary>
    /// Weekday label strip height in DIPs.
    /// </summary>
    private const double WeekdayHeight = 24.0;

    /// <summary>
    /// Grid body height matching 6 rows of 32px cells (<c>192px</c>).
    /// </summary>
    private const double GridBodyHeight = CellSize * 6.0;

    /// <summary>
    /// Footer bar height containing shortcuts and action buttons in DIPs.
    /// </summary>
    private const double FooterHeight = 40.0;

    /// <summary>
    /// Owning <see cref="NaiveDatePicker"/> instance.
    /// </summary>
    private readonly NaiveDatePicker _owner;

    /// <summary>
    /// Whether this panel is rendered inline (<see cref="NaiveDatePicker.IsPanel"/>) rather than inside a popup.
    /// </summary>
    private readonly bool _isInline;

    /// <summary>
    /// Cached interactive hit zones rebuilt on each render pass in local coordinates.
    /// </summary>
    private readonly List<(Rect Rect, Action OnClick)> _clickTargets = [];

    /// <summary>
    /// Cached day cell hit areas for hover highlight and range preview band calculation.
    /// </summary>
    private readonly List<(Rect Rect, DateOnly Date, bool Disabled)> _dayHits = [];

    /// <summary>
    /// Cached month/year/quarter tile hit areas for hover highlight.
    /// </summary>
    private readonly List<(Rect Rect, int Key, bool Disabled)> _tileHits = [];

    /// <summary>
    /// Current active grid view mode.
    /// </summary>
    private PanelView _activeView;

    /// <summary>
    /// Displayed calendar year (left calendar in range mode).
    /// </summary>
    private int _viewYear;

    /// <summary>
    /// Displayed calendar month 1..12 (left calendar in range mode).
    /// </summary>
    private int _viewMonth;

    /// <summary>
    /// Pending single date-time edited inside the panel before confirmation.
    /// </summary>
    private DateTime? _pendingSingle;

    /// <summary>
    /// Pending range start date-time edited inside the panel.
    /// </summary>
    private DateTime? _pendingStart;

    /// <summary>
    /// Pending range end date-time edited inside the panel.
    /// </summary>
    private DateTime? _pendingEnd;

    /// <summary>
    /// Tracks whether the user has picked the first range endpoint and is hovering to pick the second.
    /// </summary>
    private bool _awaitingRangeEnd;

    /// <summary>
    /// Currently hovered calendar date, or <c>null</c>.
    /// </summary>
    private DateOnly? _hoveredDate;

    /// <summary>
    /// Currently hovered month/year/quarter tile key, or <c>-1</c>.
    /// </summary>
    private int _hoveredTile = -1;

    /// <summary>
    /// Raised whenever pending single or range values change inside the calendar panel so the
    /// enclosing <see cref="NaiveDatePickerCompositePanel"/> keeps its top Date+Time inputs synchronized.
    /// </summary>
    internal event Action? PendingStateChanged;

    /// <summary>
    /// Gets the active single pane width in DIPs.
    /// </summary>
    private double PaneWidth => _owner.HasTimePart ? DateTimeSinglePaneWidth : BaseSinglePaneWidth;

    /// <summary>
    /// Gets the current pending single date-time value edited inside the panel.
    /// </summary>
    internal DateTime? PendingSingle => _pendingSingle;

    /// <summary>
    /// Gets the current pending range start date-time value edited inside the panel.
    /// </summary>
    internal DateTime? PendingStart => _pendingStart;

    /// <summary>
    /// Gets the current pending range end date-time value edited inside the panel.
    /// </summary>
    internal DateTime? PendingEnd => _pendingEnd;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDatePickerPanel"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning date picker control.
    /// </param>
    /// <param name="isInline">
    /// Whether hosted inline inside <see cref="NaiveDatePicker"/>.
    /// </param>
    internal NaiveDatePickerPanel(NaiveDatePicker owner, bool isInline)
    {
        _owner = owner;
        _isInline = isInline;
        FontSize = 13.0;
        Cursor = CursorType.Hand;
        _activeView = ResolveInitialView(owner.PickerType);
        SyncFromOwner();
    }

    /// <summary>
    /// Computes the preferred panel dimensions in DIPs for the active mode and footer.
    /// </summary>
    /// <returns>
    /// Preferred panel size in DIPs.
    /// </returns>
    internal Size ComputePreferredSize()
    {
        bool isDual = _owner.IsRangeMode && _activeView == PanelView.Days;
        double width = isDual ? PaneWidth * 2.0 + 1.0 : PaneWidth;
        double bodyHeight =
            _activeView == PanelView.Days ? WeekdayHeight + GridBodyHeight : GridBodyHeight;
        bool hasFooter =
            _owner.Shortcuts.Count > 0 || _owner.Actions != NaiveDatePickerActions.None;
        double footerH = hasFooter ? FooterHeight : 4.0;
        return new Size(width, HeaderHeight + bodyHeight + footerH + 4.0);
    }

    /// <summary>
    /// Applies a date typed into the top header date input, preserving the existing time component
    /// and navigating the visible calendar month to the edited date.
    /// </summary>
    /// <param name="isStart">
    /// <c>true</c> for single <c>DateTime</c> or range start; <c>false</c> for range end.
    /// </param>
    /// <param name="date">
    /// Parsed date value.
    /// </param>
    internal void SetPendingDate(bool isStart, DateOnly date)
    {
        if (_owner.IsRangeMode)
        {
            if (isStart)
            {
                TimeOnly time = _pendingStart.HasValue
                    ? TimeOnly.FromDateTime(_pendingStart.Value)
                    : TimeOnly.MinValue;
                _pendingStart = date.ToDateTime(time);
                _viewYear = date.Year;
                _viewMonth = date.Month;
            }
            else
            {
                TimeOnly time = _pendingEnd.HasValue
                    ? TimeOnly.FromDateTime(_pendingEnd.Value)
                    : new TimeOnly(23, 59, 59);
                _pendingEnd = date.ToDateTime(time);
                if (!_pendingStart.HasValue)
                {
                    _viewYear = date.Year;
                    _viewMonth = date.Month;
                }
            }

            _awaitingRangeEnd = _pendingStart.HasValue && !_pendingEnd.HasValue;
            if (
                _pendingStart.HasValue
                && _pendingEnd.HasValue
                && ((_owner.Actions & NaiveDatePickerActions.Confirm) == 0 || _isInline)
            )
            {
                _owner.SelectedRange = (_pendingStart.Value, _pendingEnd.Value);
            }
        }
        else
        {
            TimeOnly time = _pendingSingle.HasValue
                ? TimeOnly.FromDateTime(_pendingSingle.Value)
                : TimeOnly.MinValue;
            _pendingSingle = date.ToDateTime(time);
            _viewYear = date.Year;
            _viewMonth = date.Month;
            if ((_owner.Actions & NaiveDatePickerActions.Confirm) == 0 || _isInline)
            {
                _owner.SelectedDateTime = _pendingSingle;
            }
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Applies a time chosen in an embedded top header <see cref="NaiveTimePicker"/>,
    /// preserving (or initializing) the corresponding calendar date.
    /// </summary>
    /// <param name="isStart">
    /// <c>true</c> for single <c>DateTime</c> or range start; <c>false</c> for range end.
    /// </param>
    /// <param name="time">
    /// Chosen time value.
    /// </param>
    internal void SetPendingTime(bool isStart, TimeOnly time)
    {
        if (_owner.IsRangeMode)
        {
            if (isStart)
            {
                DateOnly baseDate = _pendingStart.HasValue
                    ? DateOnly.FromDateTime(_pendingStart.Value)
                    : DateOnly.FromDateTime(DateTime.Today);
                _pendingStart = baseDate.ToDateTime(time);
            }
            else
            {
                DateOnly baseDate = _pendingEnd.HasValue
                    ? DateOnly.FromDateTime(_pendingEnd.Value)
                    : (
                        _pendingStart.HasValue
                            ? DateOnly.FromDateTime(_pendingStart.Value)
                            : DateOnly.FromDateTime(DateTime.Today)
                    );
                _pendingEnd = baseDate.ToDateTime(time);
            }

            _awaitingRangeEnd = _pendingStart.HasValue && !_pendingEnd.HasValue;
            if (
                _pendingStart.HasValue
                && _pendingEnd.HasValue
                && ((_owner.Actions & NaiveDatePickerActions.Confirm) == 0 || _isInline)
            )
            {
                _owner.SelectedRange = (_pendingStart.Value, _pendingEnd.Value);
            }
        }
        else
        {
            DateOnly baseDate = _pendingSingle.HasValue
                ? DateOnly.FromDateTime(_pendingSingle.Value)
                : DateOnly.FromDateTime(DateTime.Today);
            _pendingSingle = baseDate.ToDateTime(time);
            if ((_owner.Actions & NaiveDatePickerActions.Confirm) == 0 || _isInline)
            {
                _owner.SelectedDateTime = _pendingSingle;
            }
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Synchronizes pending selection and displayed month/year with the owning <see cref="NaiveDatePicker"/>.
    /// </summary>
    internal void SyncFromOwner()
    {
        _pendingSingle = _owner.SelectedDateTime;
        _pendingStart = _owner.SelectedRange?.Start;
        _pendingEnd = _owner.SelectedRange?.End;
        _awaitingRangeEnd = false;

        DateTime anchor = _owner.IsRangeMode
            ? (_pendingStart ?? DateTime.Today)
            : (_pendingSingle ?? DateTime.Today);
        (_viewYear, _viewMonth) = ClampViewYearMonth(anchor.Year, anchor.Month, _owner.IsRangeMode);
        PendingStateChanged?.Invoke();
        InvalidateVisual();
    }

    /// <summary>
    /// Measures the panel dimensions.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired panel size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize) => ComputePreferredSize();

    /// <summary>
    /// Renders navigation headers, calendar/month/year/quarter grids, optional time steppers, and footer shortcuts/actions.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _clickTargets.Clear();
        _dayHits.Clear();
        _tileHits.Clear();

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = 13.0,
            Weight = FontWeight.Normal,
        };

        bool isDual = _owner.IsRangeMode && _activeView == PanelView.Days;
        double cursorY;

        // Phase 1: Render calendar body (single/dual days, months, years, or quarters).
        if (isDual)
        {
            (_viewYear, _viewMonth) = ClampViewYearMonth(_viewYear, _viewMonth, isDualRange: true);
            DateOnly rightMonth = new DateOnly(_viewYear, _viewMonth, 1).AddMonths(1);
            RenderDayPane(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                0.0,
                _viewYear,
                _viewMonth,
                showLeftNav: true,
                showRightNav: false
            );

            // 1px vertical hairline dividing left and right range calendars flush from top to footer.
            double divX = Bounds.X + PaneWidth + 0.5;
            context.DrawLine(
                new Point(divX, Bounds.Y),
                new Point(divX, Bounds.Y + HeaderHeight + WeekdayHeight + GridBodyHeight),
                palette.Divider,
                1.0,
                pixelSnap: true
            );

            RenderDayPane(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                PaneWidth + 1.0,
                rightMonth.Year,
                rightMonth.Month,
                showLeftNav: false,
                showRightNav: true
            );
            cursorY = HeaderHeight + WeekdayHeight + GridBodyHeight;
        }
        else if (_activeView == PanelView.Days)
        {
            RenderDayPane(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                0.0,
                _viewYear,
                _viewMonth,
                showLeftNav: true,
                showRightNav: true
            );
            cursorY = HeaderHeight + WeekdayHeight + GridBodyHeight;
        }
        else if (_activeView == PanelView.Months)
        {
            RenderMonthGrid(context, factory, dpi, in baseStyle, palette);
            cursorY = HeaderHeight + GridBodyHeight;
        }
        else if (_activeView == PanelView.Years)
        {
            RenderYearGrid(context, factory, dpi, in baseStyle, palette);
            cursorY = HeaderHeight + GridBodyHeight;
        }
        else
        {
            RenderQuarterGrid(context, factory, dpi, in baseStyle, palette);
            cursorY = HeaderHeight + GridBodyHeight;
        }

        // Phase 2: Render footer bar with shortcuts on left and action buttons on right.
        if (_owner.Shortcuts.Count > 0 || _owner.Actions != NaiveDatePickerActions.None)
        {
            RenderFooterBar(context, factory, dpi, in baseStyle, palette, cursorY);
        }
    }

    /// <summary>
    /// Updates hovered date or tile highlights on pointer movement.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);

        if (_activeView == PanelView.Days)
        {
            DateOnly? hitDate = null;
            foreach ((Rect r, DateOnly d, bool disabled) in _dayHits)
            {
                if (!disabled && r.Contains(pos))
                {
                    hitDate = d;
                    break;
                }
            }

            if (hitDate != _hoveredDate)
            {
                _hoveredDate = hitDate;
                InvalidateVisual();
            }
        }
        else
        {
            int hitTile = -1;
            foreach ((Rect r, int key, bool disabled) in _tileHits)
            {
                if (!disabled && r.Contains(pos))
                {
                    hitTile = key;
                    break;
                }
            }

            if (hitTile != _hoveredTile)
            {
                _hoveredTile = hitTile;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Clears hovered date/tile highlights when the pointer leaves the panel.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredDate.HasValue || _hoveredTile != -1)
        {
            _hoveredDate = null;
            _hoveredTile = -1;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Dispatches clicks to navigation arrows, day/month/year/quarter tiles, time steppers, shortcuts, and actions.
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
        foreach ((Rect targetRect, Action action) in _clickTargets)
        {
            if (targetRect.Contains(pos))
            {
                e.Handled = true;
                action();
                return;
            }
        }
    }

    /// <summary>
    /// Renders one 7×6 monthly calendar pane (used standalone or side-by-side for range pickers).
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="paneOffsetX">
    /// Local horizontal offset of this calendar pane.
    /// </param>
    /// <param name="year">
    /// Calendar year.
    /// </param>
    /// <param name="month">
    /// Calendar month (1..12).
    /// </param>
    /// <param name="showLeftNav">
    /// Whether to render <c>«</c> (prev year) and <c>‹</c> (prev month) arrows.
    /// </param>
    /// <param name="showRightNav">
    /// Whether to render <c>›</c> (next month) and <c>»</c> (next year) arrows.
    /// </param>
    private void RenderDayPane(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette,
        double paneOffsetX,
        int year,
        int month,
        bool showLeftNav,
        bool showRightNav
    )
    {
        double gridWidth = CellSize * 7.0;
        double padX = paneOffsetX + (PaneWidth - gridWidth) * 0.5;

        // Navigation buttons (Prev Year, Prev Month, Next Month, Next Year).
        bool isDualRange = _owner.IsRangeMode && _activeView == PanelView.Days;
        (int clampedY, int clampedM) = ClampViewYearMonth(_viewYear, _viewMonth, isDualRange);
        int currentMonthIndex = (clampedY - 1) * 12 + (clampedM - 1);
        int maxMonthIndex = isDualRange ? (9999 - 1) * 12 + 10 : (9999 - 1) * 12 + 11;

        if (showLeftNav)
        {
            AddNavButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(padX, 4.0, 24.0, 28.0),
                "«",
                () => StepCalendarMonths(-12),
                enabled: currentMonthIndex > 0
            );
            AddNavButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(padX + 24.0, 4.0, 24.0, 28.0),
                "‹",
                () => StepCalendarMonths(-1),
                enabled: currentMonthIndex > 0
            );
        }

        if (showRightNav)
        {
            AddNavButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(padX + gridWidth - 48.0, 4.0, 24.0, 28.0),
                "›",
                () => StepCalendarMonths(1),
                enabled: currentMonthIndex < maxMonthIndex
            );
            AddNavButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(padX + gridWidth - 24.0, 4.0, 24.0, 28.0),
                "»",
                () => StepCalendarMonths(12),
                enabled: currentMonthIndex < maxMonthIndex
            );
        }

        // Clickable Year-Month header title allowing drill-down into Month grid (single calendar modes).
        Rect titleLocal = new(padX + 52.0, 4.0, gridWidth - 104.0, 28.0);
        if (!_owner.IsRangeMode)
        {
            _clickTargets.Add((titleLocal, () =>
                {
                    _activeView = PanelView.Months;
                    InvalidateVisual();
                }));
        }

        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            $"{year:D4}-{month:D2}",
            new Rect(
                Bounds.X + titleLocal.X,
                Bounds.Y + titleLocal.Y,
                titleLocal.Width,
                titleLocal.Height
            ),
            palette.Text1,
            fontSize: 14.0,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );

        bool isWeekMode = _owner.PickerType == NaiveDatePickerType.Week;
        NaiveLocale locale = NaiveI18n.Current;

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
                factory,
                dpi,
                in baseStyle,
                locale.GetWeekdayMin(c, isWeekMode),
                wdRect,
                palette.Text3,
                fontSize: 12.0,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                owner: this,
                transient: true
            );
        }

        // Compute effective range preview bounds for DateRange / DateTimeRange.
        (DateOnly? rangeStart, DateOnly? rangeEnd) = ResolveVisualRange();

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        double gridTop = HeaderHeight + WeekdayHeight;
        DateOnly? selectedSingleDate = _pendingSingle.HasValue
            ? DateOnly.FromDateTime(_pendingSingle.Value)
            : null;

        for (int idx = 0; idx < 42; idx++)
        {
            DateOnly? maybeDay = TryComputeCalendarCellDate(year, month, isWeekMode, idx);
            if (!maybeDay.HasValue)
            {
                continue;
            }

            DateOnly day = maybeDay.Value;
            int row = idx / 7;
            int col = idx % 7;
            bool inMonth = day.Month == month && day.Year == year;
            bool disabled = _owner.IsDateDisabled?.Invoke(day) == true;

            Rect localCell = new(
                padX + col * CellSize,
                gridTop + row * CellSize,
                CellSize,
                CellSize
            );
            _dayHits.Add((localCell, day, disabled));

            if (!disabled)
            {
                DateOnly capturedDay = day;
                _clickTargets.Add((localCell, () => HandleDayClick(capturedDay)));
            }

            Rect drawCell = new(
                Bounds.X + localCell.X + 3.0,
                Bounds.Y + localCell.Y + 3.0,
                CellSize - 6.0,
                CellSize - 6.0
            );

            bool isSelectedEndpoint = false;
            bool inRangeBand = false;
            bool isWeekSelected = false;
            bool isWeekHovered = false;

            if (_owner.IsRangeMode && inMonth && rangeStart.HasValue)
            {
                if (rangeEnd.HasValue)
                {
                    isSelectedEndpoint = day == rangeStart.Value || day == rangeEnd.Value;
                    inRangeBand = day > rangeStart.Value && day < rangeEnd.Value;
                }
                else
                {
                    isSelectedEndpoint = day == rangeStart.Value;
                }
            }
            else if (isWeekMode)
            {
                if (selectedSingleDate.HasValue && IsSameIsoWeek(day, selectedSingleDate.Value))
                {
                    isWeekSelected = true;
                }
                else if (_hoveredDate.HasValue && IsSameIsoWeek(day, _hoveredDate.Value))
                {
                    isWeekHovered = true;
                }
            }
            else if (
                !_owner.IsRangeMode
                && selectedSingleDate.HasValue
                && day == selectedSingleDate.Value
            )
            {
                isSelectedEndpoint = true;
            }

            // Draw continuous tinted range band or week highlight band.
            if (inRangeBand || (isWeekSelected && !disabled))
            {
                Rect bandRect = new(
                    Bounds.X + localCell.X,
                    Bounds.Y + localCell.Y + 3.0,
                    CellSize,
                    CellSize - 6.0
                );
                Color bandFill = isWeekSelected
                    ? palette.Primary
                    : palette.Primary.WithAlpha(palette.IsDark ? (byte)52 : (byte)32);
                context.FillRectangle(bandRect, bandFill);
            }
            else if (isWeekHovered && !disabled)
            {
                Rect bandRect = new(
                    Bounds.X + localCell.X,
                    Bounds.Y + localCell.Y + 3.0,
                    CellSize,
                    CellSize - 6.0
                );
                context.FillRectangle(bandRect, palette.HoverBackground);
            }

            if (disabled)
            {
                context.FillRectangle(
                    new Rect(
                        Bounds.X + localCell.X,
                        Bounds.Y + localCell.Y + 3.0,
                        CellSize,
                        CellSize - 6.0
                    ),
                    palette.InputDisabledBackground
                );
            }
            else if (isSelectedEndpoint)
            {
                context.FillRoundedRectangle(drawCell, 3.0, 3.0, palette.Primary);
            }
            else if (_hoveredDate == day && !isWeekMode)
            {
                context.FillRoundedRectangle(drawCell, 3.0, 3.0, palette.HoverBackground);
            }

            if (day == today && !isSelectedEndpoint && !isWeekSelected)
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
                disabled ? palette.TextDisabled
                : (isSelectedEndpoint || isWeekSelected) ? palette.PrimaryText
                : !inMonth ? palette.TextDisabled
                : day == today ? palette.Primary
                : palette.Text2;

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                day.Day.ToString(CultureInfo.InvariantCulture),
                drawCell,
                fg,
                fontSize: 13.0,
                fontWeight: isSelectedEndpoint || isWeekSelected
                    ? FontWeight.Medium
                    : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Renders the 3×4 Month selection grid (<c>Jan..Dec</c>).
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    private void RenderMonthGrid(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette
    )
    {
        _viewYear = Math.Clamp(_viewYear, 1, 9999);
        double gridW = CellSize * 7.0;
        double padX = (PaneWidth - gridW) * 0.5;
        AddNavButton(
            context,
            factory,
            dpi,
            in baseStyle,
            palette,
            new Rect(padX, 4.0, 28.0, 28.0),
            "«",
            () =>
            {
                if (_viewYear > 1)
                {
                    _viewYear--;
                    InvalidateVisual();
                }
            },
            enabled: _viewYear > 1
        );
        AddNavButton(
            context,
            factory,
            dpi,
            in baseStyle,
            palette,
            new Rect(padX + gridW - 28.0, 4.0, 28.0, 28.0),
            "»",
            () =>
            {
                if (_viewYear < 9999)
                {
                    _viewYear++;
                    InvalidateVisual();
                }
            },
            enabled: _viewYear < 9999
        );

        Rect titleLocal = new(padX + 36.0, 4.0, gridW - 72.0, 28.0);
        _clickTargets.Add((titleLocal, () =>
            {
                _activeView = PanelView.Years;
                InvalidateVisual();
            }));
        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            _viewYear.ToString(CultureInfo.InvariantCulture),
            new Rect(
                Bounds.X + titleLocal.X,
                Bounds.Y + titleLocal.Y,
                titleLocal.Width,
                titleLocal.Height
            ),
            palette.Text1,
            fontSize: 14.0,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );

        double tileW = gridW / 3.0;
        double tileH = GridBodyHeight / 4.0;
        for (int m = 1; m <= 12; m++)
        {
            int idx = m - 1;
            int row = idx / 3;
            int col = idx % 3;
            bool selected =
                _pendingSingle.HasValue
                && _pendingSingle.Value.Year == _viewYear
                && _pendingSingle.Value.Month == m;
            bool disabled = _owner.IsDateDisabled?.Invoke(new DateOnly(_viewYear, m, 1)) == true;

            Rect local = new(
                padX + col * tileW + 6.0,
                HeaderHeight + row * tileH + 8.0,
                tileW - 12.0,
                tileH - 16.0
            );
            _tileHits.Add((local, m, disabled));
            if (!disabled)
            {
                int capturedMonth = m;
                _clickTargets.Add((local, () => HandleMonthTileClick(capturedMonth)));
            }

            DrawGridTile(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                local,
                NaiveI18n.Current.GetMonthShort(idx),
                selected,
                _hoveredTile == m,
                disabled
            );
        }
    }

    /// <summary>
    /// Renders the 3×4 decade Year selection grid.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    private void RenderYearGrid(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette
    )
    {
        _viewYear = Math.Clamp(_viewYear, 1, 9999);
        double gridW = CellSize * 7.0;
        double padX = (PaneWidth - gridW) * 0.5;
        int decadeStart = Math.Clamp((_viewYear / 10) * 10, 1, 9990);
        int decadeEnd = Math.Min(9999, decadeStart + 11);

        AddNavButton(
            context,
            factory,
            dpi,
            in baseStyle,
            palette,
            new Rect(padX, 4.0, 28.0, 28.0),
            "«",
            () =>
            {
                _viewYear = Math.Max(1, _viewYear - 10);
                InvalidateVisual();
            },
            enabled: decadeStart > 1
        );
        AddNavButton(
            context,
            factory,
            dpi,
            in baseStyle,
            palette,
            new Rect(padX + gridW - 28.0, 4.0, 28.0, 28.0),
            "»",
            () =>
            {
                _viewYear = Math.Min(9999, _viewYear + 10);
                InvalidateVisual();
            },
            enabled: decadeEnd < 9999
        );

        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            $"{decadeStart} - {decadeEnd}",
            new Rect(Bounds.X + padX + 36.0, Bounds.Y + 4.0, gridW - 72.0, 28.0),
            palette.Text1,
            fontSize: 14.0,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );

        double tileW = gridW / 3.0;
        double tileH = GridBodyHeight / 4.0;
        for (int i = 0; i < 12; i++)
        {
            int yr = decadeStart + i;
            if (yr < 1 || yr > 9999)
            {
                continue;
            }

            int row = i / 3;
            int col = i % 3;
            bool selected = _pendingSingle.HasValue && _pendingSingle.Value.Year == yr;
            bool disabled = _owner.IsDateDisabled?.Invoke(new DateOnly(yr, 1, 1)) == true;

            Rect local = new(
                padX + col * tileW + 6.0,
                HeaderHeight + row * tileH + 8.0,
                tileW - 12.0,
                tileH - 16.0
            );
            _tileHits.Add((local, yr, disabled));
            if (!disabled)
            {
                int capturedYear = yr;
                _clickTargets.Add((local, () => HandleYearTileClick(capturedYear)));
            }

            DrawGridTile(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                local,
                yr.ToString(CultureInfo.InvariantCulture),
                selected,
                _hoveredTile == yr,
                disabled
            );
        }
    }

    /// <summary>
    /// Renders the 2×2 Quarter selection grid (<c>Q1..Q4</c>).
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    private void RenderQuarterGrid(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette
    )
    {
        _viewYear = Math.Clamp(_viewYear, 1, 9999);
        double gridW = CellSize * 7.0;
        double padX = (PaneWidth - gridW) * 0.5;

        AddNavButton(
            context,
            factory,
            dpi,
            in baseStyle,
            palette,
            new Rect(padX, 4.0, 28.0, 28.0),
            "«",
            () =>
            {
                if (_viewYear > 1)
                {
                    _viewYear--;
                    InvalidateVisual();
                }
            },
            enabled: _viewYear > 1
        );
        AddNavButton(
            context,
            factory,
            dpi,
            in baseStyle,
            palette,
            new Rect(padX + gridW - 28.0, 4.0, 28.0, 28.0),
            "»",
            () =>
            {
                if (_viewYear < 9999)
                {
                    _viewYear++;
                    InvalidateVisual();
                }
            },
            enabled: _viewYear < 9999
        );

        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            _viewYear.ToString(CultureInfo.InvariantCulture),
            new Rect(Bounds.X + padX + 36.0, Bounds.Y + 4.0, gridW - 72.0, 28.0),
            palette.Text1,
            fontSize: 14.0,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );

        double tileW = gridW / 2.0;
        double tileH = GridBodyHeight / 2.0;
        for (int q = 1; q <= 4; q++)
        {
            int idx = q - 1;
            int row = idx / 2;
            int col = idx % 2;
            int startMonth = (q - 1) * 3 + 1;
            bool selected =
                _pendingSingle.HasValue
                && _pendingSingle.Value.Year == _viewYear
                && ((_pendingSingle.Value.Month - 1) / 3 + 1) == q;
            bool disabled =
                _owner.IsDateDisabled?.Invoke(new DateOnly(_viewYear, startMonth, 1)) == true;

            Rect local = new(
                padX + col * tileW + 10.0,
                HeaderHeight + row * tileH + 20.0,
                tileW - 20.0,
                tileH - 40.0
            );
            _tileHits.Add((local, q, disabled));
            if (!disabled)
            {
                int capturedQuarter = q;
                _clickTargets.Add((local, () => HandleQuarterTileClick(capturedQuarter)));
            }

            DrawGridTile(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                local,
                NaiveI18n.Current.GetQuarterShort(q - 1),
                selected,
                _hoveredTile == q,
                disabled
            );
        }
    }

    /// <summary>
    /// Renders the footer hairline, left-aligned shortcut pills, and right-aligned action buttons.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="topY">
    /// Local top Y offset of the footer bar.
    /// </param>
    private void RenderFooterBar(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette,
        double topY
    )
    {
        double lineY = Bounds.Y + topY + 0.5;
        context.DrawLine(
            new Point(Bounds.X, lineY),
            new Point(Bounds.Right, lineY),
            palette.Divider,
            1.0,
            pixelSnap: true
        );

        double btnY = topY + 7.0;
        const double btnH = 26.0;

        // Right-aligned action buttons (Confirm -> Now/Today -> Clear, placed right-to-left).
        NaiveLocale locale = NaiveI18n.Current;
        double rightCursor = Bounds.Width - 10.0;
        NaiveDatePickerActions actions = _owner.Actions;

        if ((actions & NaiveDatePickerActions.Confirm) != 0)
        {
            string confirmLabel = locale.Confirm;
            double w = MeasureFooterButtonWidth(factory, dpi, in baseStyle, confirmLabel, 54.0);
            rightCursor -= w;
            AddFooterButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(rightCursor, btnY, w, btnH),
                confirmLabel,
                isPrimary: true,
                HandleConfirmClick
            );
            rightCursor -= 6.0;
        }

        if ((actions & NaiveDatePickerActions.Now) != 0)
        {
            string nowLabel = _owner.HasTimePart ? locale.Now : locale.Today;
            double w = MeasureFooterButtonWidth(factory, dpi, in baseStyle, nowLabel, 46.0);
            rightCursor -= w;
            AddFooterButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(rightCursor, btnY, w, btnH),
                nowLabel,
                isPrimary: false,
                HandleNowClick
            );
            rightCursor -= 6.0;
        }

        if ((actions & NaiveDatePickerActions.Clear) != 0)
        {
            string clearLabel = locale.Clear;
            double w = MeasureFooterButtonWidth(factory, dpi, in baseStyle, clearLabel, 46.0);
            rightCursor -= w;
            AddFooterButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(rightCursor, btnY, w, btnH),
                clearLabel,
                isPrimary: false,
                () =>
                {
                    _pendingSingle = null;
                    _pendingStart = null;
                    _pendingEnd = null;
                    _awaitingRangeEnd = false;
                    PendingStateChanged?.Invoke();
                    _owner.ClearSelection(raiseCleared: true);
                    if (!_isInline)
                    {
                        _owner.Close();
                    }
                    else
                    {
                        InvalidateVisual();
                    }
                }
            );
            rightCursor -= 6.0;
        }

        // Left-aligned shortcut pills inside remaining space.
        double leftCursor = 10.0;
        foreach (NaiveDateShortcut shortcut in _owner.Shortcuts)
        {
            Size measured = NaiveTextDrawing.Measure(
                factory,
                dpi,
                in baseStyle,
                shortcut.Label,
                fontSize: 12.0
            );
            double chipW = Math.Ceiling(measured.Width) + 16.0;
            if (leftCursor + chipW > rightCursor)
            {
                break;
            }

            NaiveDateShortcut captured = shortcut;
            AddFooterButton(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(leftCursor, btnY, chipW, btnH),
                shortcut.Label,
                isPrimary: false,
                () =>
                {
                    _owner.ApplyShortcut(captured, closePopup: !_isInline);
                    SyncFromOwner();
                }
            );
            leftCursor += chipW + 6.0;
        }
    }

    /// <summary>
    /// Computes the horizontal width for a calendar footer action button so localized labels never clip.
    /// </summary>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="label">
    /// Localized button label.
    /// </param>
    /// <param name="minWidth">
    /// Minimum button width in DIPs.
    /// </param>
    /// <returns>
    /// Computed button width in DIPs.
    /// </returns>
    private static double MeasureFooterButtonWidth(
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        string label,
        double minWidth
    )
    {
        Size measured = NaiveTextDrawing.Measure(factory, dpi, in baseStyle, label, fontSize: 12.0);
        return Math.Max(minWidth, Math.Ceiling(measured.Width) + 18.0);
    }

    /// <summary>
    /// Draws a Month, Year, or Quarter grid tile.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="local">
    /// Local tile rectangle.
    /// </param>
    /// <param name="label">
    /// Tile label text.
    /// </param>
    /// <param name="selected">
    /// Whether this tile is selected.
    /// </param>
    /// <param name="hovered">
    /// Whether this tile is hovered.
    /// </param>
    /// <param name="disabled">
    /// Whether this tile is disabled.
    /// </param>
    private void DrawGridTile(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette,
        Rect local,
        string label,
        bool selected,
        bool hovered,
        bool disabled
    )
    {
        Rect drawRect = new(Bounds.X + local.X, Bounds.Y + local.Y, local.Width, local.Height);
        if (disabled)
        {
            context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.InputDisabledBackground);
        }
        else if (selected)
        {
            context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.Primary);
        }
        else if (hovered)
        {
            context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
        }

        Color fg =
            disabled ? palette.TextDisabled
            : selected ? palette.PrimaryText
            : palette.Text2;

        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            label,
            drawRect,
            fg,
            fontSize: 13.0,
            fontWeight: selected ? FontWeight.Medium : FontWeight.Normal,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Draws a header navigation button (<c>«</c>, <c>‹</c>, <c>›</c>, <c>»</c>) and registers its click target.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="local">
    /// Local button bounds.
    /// </param>
    /// <param name="glyph">
    /// Navigation symbol text.
    /// </param>
    /// <param name="onClick">
    /// Click callback.
    /// </param>
    /// <param name="enabled">
    /// Whether navigation in this direction stays within valid <see cref="DateOnly"/> bounds.
    /// </param>
    private void AddNavButton(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette,
        Rect local,
        string glyph,
        Action onClick,
        bool enabled = true
    )
    {
        if (enabled)
        {
            _clickTargets.Add((local, onClick));
        }

        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            glyph,
            new Rect(Bounds.X + local.X, Bounds.Y + local.Y, local.Width, local.Height),
            enabled ? palette.Text2 : palette.TextDisabled,
            fontSize: 15.0,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Draws a compact footer shortcut or action button and registers its click target.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="local">
    /// Local button bounds.
    /// </param>
    /// <param name="text">
    /// Button caption.
    /// </param>
    /// <param name="isPrimary">
    /// Whether to fill with the primary accent color (for Confirm).
    /// </param>
    /// <param name="onClick">
    /// Click callback.
    /// </param>
    private void AddFooterButton(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette,
        Rect local,
        string text,
        bool isPrimary,
        Action onClick
    )
    {
        _clickTargets.Add((local, onClick));
        Rect drawRect = new(Bounds.X + local.X, Bounds.Y + local.Y, local.Width, local.Height);
        if (isPrimary)
        {
            context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.Primary);
        }
        else
        {
            context.DrawRoundedRectangle(
                drawRect,
                3.0,
                3.0,
                palette.Border,
                1.0,
                strokeInset: true
            );
        }

        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            text,
            drawRect,
            isPrimary ? palette.PrimaryText : palette.Text2,
            fontSize: 12.0,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Advances the displayed calendar month by <paramref name="deltaMonths"/>.
    /// </summary>
    /// <param name="deltaMonths">
    /// Signed month delta.
    /// </param>
    private void StepCalendarMonths(int deltaMonths)
    {
        bool isDualRange = _owner.IsRangeMode && _activeView == PanelView.Days;
        (_viewYear, _viewMonth) = StepYearMonthClamped(
            _viewYear,
            _viewMonth,
            deltaMonths,
            isDualRange
        );
        InvalidateVisual();
    }

    /// <summary>
    /// Computes the calendar date for cell <paramref name="cellIndex"/> (<c>0..41</c>) of the requested month using
    /// <see cref="DateOnly.DayNumber"/> arithmetic, returning <c>null</c> for slots outside <see cref="DateOnly.MinValue"/>..<see cref="DateOnly.MaxValue"/>.
    /// </summary>
    /// <param name="year">
    /// Displayed calendar year (<c>1..9999</c>).
    /// </param>
    /// <param name="month">
    /// Displayed calendar month (<c>1..12</c>).
    /// </param>
    /// <param name="isWeekMode">
    /// Whether the grid starts weeks on Monday (ISO-8601 week mode) rather than Sunday.
    /// </param>
    /// <param name="cellIndex">
    /// Zero-based slot index within the 6×7 calendar grid (<c>0..41</c>).
    /// </param>
    /// <returns>
    /// Resolved <see cref="DateOnly"/>, or <c>null</c> when the slot falls outside representable calendar range.
    /// </returns>
    internal static DateOnly? TryComputeCalendarCellDate(
        int year,
        int month,
        bool isWeekMode,
        int cellIndex
    )
    {
        DateOnly firstOfMonth = new(Math.Clamp(year, 1, 9999), Math.Clamp(month, 1, 12), 1);
        int leadingDays = isWeekMode
            ? ((int)firstOfMonth.DayOfWeek + 6) % 7
            : (int)firstOfMonth.DayOfWeek;
        long targetDayNumber = (long)firstOfMonth.DayNumber - leadingDays + cellIndex;
        if (
            targetDayNumber < DateOnly.MinValue.DayNumber
            || targetDayNumber > DateOnly.MaxValue.DayNumber
        )
        {
            return null;
        }

        return DateOnly.FromDayNumber((int)targetDayNumber);
    }

    /// <summary>
    /// Clamps a displayed <c>(Year, Month)</c> anchor within representable <see cref="DateOnly"/> bounds, reserving
    /// room for the trailing month when <paramref name="isDualRange"/> is <c>true</c>.
    /// </summary>
    /// <param name="year">
    /// Candidate calendar year.
    /// </param>
    /// <param name="month">
    /// Candidate calendar month.
    /// </param>
    /// <param name="isDualRange">
    /// Whether a second adjacent month pane is rendered to the right.
    /// </param>
    /// <returns>
    /// Valid clamped <c>(Year, Month)</c> pair.
    /// </returns>
    internal static (int Year, int Month) ClampViewYearMonth(int year, int month, bool isDualRange)
    {
        int y = Math.Clamp(year, 1, 9999);
        int m = Math.Clamp(month, 1, 12);
        if (isDualRange && y == 9999 && m == 12)
        {
            return (9999, 11);
        }

        return (y, m);
    }

    /// <summary>
    /// Advances a <c>(Year, Month)</c> anchor by <paramref name="deltaMonths"/> while clamping within representable bounds.
    /// </summary>
    /// <param name="year">
    /// Starting calendar year.
    /// </param>
    /// <param name="month">
    /// Starting calendar month.
    /// </param>
    /// <param name="deltaMonths">
    /// Signed month delta.
    /// </param>
    /// <param name="isDualRange">
    /// Whether a second adjacent month pane is rendered to the right.
    /// </param>
    /// <returns>
    /// Clamped <c>(Year, Month)</c> pair.
    /// </returns>
    internal static (int Year, int Month) StepYearMonthClamped(
        int year,
        int month,
        int deltaMonths,
        bool isDualRange
    )
    {
        (int clampedY, int clampedM) = ClampViewYearMonth(year, month, isDualRange);
        int maxMonthIndex = isDualRange ? (9999 - 1) * 12 + 10 : (9999 - 1) * 12 + 11;
        long nextIndex = (long)(clampedY - 1) * 12 + (clampedM - 1) + deltaMonths;
        int clampedIndex = (int)Math.Clamp(nextIndex, 0L, maxMonthIndex);
        return (clampedIndex / 12 + 1, clampedIndex % 12 + 1);
    }

    /// <summary>
    /// Handles clicking a calendar day cell in single, week, datetime, or range modes.
    /// </summary>
    /// <param name="day">
    /// Clicked calendar date.
    /// </param>
    private void HandleDayClick(DateOnly day)
    {
        if (_owner.IsRangeMode)
        {
            if (!_awaitingRangeEnd || !_pendingStart.HasValue)
            {
                TimeOnly startTime = _pendingStart.HasValue
                    ? TimeOnly.FromDateTime(_pendingStart.Value)
                    : TimeOnly.MinValue;
                _pendingStart = day.ToDateTime(startTime);
                _pendingEnd = null;
                _awaitingRangeEnd = true;
                PendingStateChanged?.Invoke();
                InvalidateVisual();
                return;
            }

            TimeOnly endTime = _pendingEnd.HasValue
                ? TimeOnly.FromDateTime(_pendingEnd.Value)
                : new TimeOnly(23, 59, 59);
            DateTime first = _pendingStart.Value;
            DateTime second = day.ToDateTime(endTime);
            (_pendingStart, _pendingEnd) = first <= second ? (first, second) : (second, first);
            _awaitingRangeEnd = false;
            PendingStateChanged?.Invoke();

            if ((_owner.Actions & NaiveDatePickerActions.Confirm) == 0 || _isInline)
            {
                _owner.SelectedRange = (_pendingStart.Value, _pendingEnd.Value);
                if (!_isInline && !_owner.HasTimePart)
                {
                    _owner.Close();
                }
            }

            InvalidateVisual();
            return;
        }

        TimeOnly time = _pendingSingle.HasValue
            ? TimeOnly.FromDateTime(_pendingSingle.Value)
            : TimeOnly.MinValue;
        _pendingSingle = day.ToDateTime(time);
        PendingStateChanged?.Invoke();

        if ((_owner.Actions & NaiveDatePickerActions.Confirm) == 0 || _isInline)
        {
            _owner.SelectedDateTime = _pendingSingle;
            if (!_isInline && !_owner.HasTimePart)
            {
                _owner.Close();
            }
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Handles clicking a month tile in <see cref="PanelView.Months"/>.
    /// </summary>
    /// <param name="month">
    /// Selected month (1..12).
    /// </param>
    private void HandleMonthTileClick(int month)
    {
        _viewMonth = month;
        if (_owner.PickerType == NaiveDatePickerType.Month)
        {
            _pendingSingle = new DateTime(_viewYear, month, 1);
            _owner.SelectedDateTime = _pendingSingle;
            if (!_isInline)
            {
                _owner.Close();
            }
            else
            {
                InvalidateVisual();
            }

            return;
        }

        _activeView = PanelView.Days;
        InvalidateVisual();
    }

    /// <summary>
    /// Handles clicking a year tile in <see cref="PanelView.Years"/>.
    /// </summary>
    /// <param name="year">
    /// Selected year.
    /// </param>
    private void HandleYearTileClick(int year)
    {
        _viewYear = year;
        if (_owner.PickerType == NaiveDatePickerType.Year)
        {
            _pendingSingle = new DateTime(year, 1, 1);
            _owner.SelectedDateTime = _pendingSingle;
            if (!_isInline)
            {
                _owner.Close();
            }
            else
            {
                InvalidateVisual();
            }

            return;
        }

        _activeView =
            _owner.PickerType == NaiveDatePickerType.Quarter
                ? PanelView.Quarters
                : PanelView.Months;
        InvalidateVisual();
    }

    /// <summary>
    /// Handles clicking a quarter tile in <see cref="PanelView.Quarters"/>.
    /// </summary>
    /// <param name="quarter">
    /// Selected quarter (1..4).
    /// </param>
    private void HandleQuarterTileClick(int quarter)
    {
        int startMonth = (quarter - 1) * 3 + 1;
        _pendingSingle = new DateTime(_viewYear, startMonth, 1);
        _owner.SelectedDateTime = _pendingSingle;
        if (!_isInline)
        {
            _owner.Close();
        }
        else
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles clicking the Today / Now footer action button.
    /// </summary>
    private void HandleNowClick()
    {
        DateTime now = _owner.HasTimePart ? DateTime.Now : DateTime.Today;
        if (_owner.IsRangeMode)
        {
            DateTime end = _owner.HasTimePart
                ? now
                : now.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            _pendingStart = now;
            _pendingEnd = end;
            _awaitingRangeEnd = false;
            _owner.SelectedRange = (now, end);
        }
        else
        {
            _pendingSingle = now;
            _owner.SelectedDateTime = now;
        }

        _viewYear = now.Year;
        _viewMonth = now.Month;
        PendingStateChanged?.Invoke();
        if (!_isInline)
        {
            _owner.Close();
        }
        else
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Commits pending date-time or range edits and closes the popup.
    /// </summary>
    private void HandleConfirmClick()
    {
        if (_owner.IsRangeMode)
        {
            if (_pendingStart.HasValue)
            {
                DateTime end = _pendingEnd ?? _pendingStart.Value;
                _owner.SelectedRange = (_pendingStart.Value, end);
            }
        }
        else if (_pendingSingle.HasValue)
        {
            _owner.SelectedDateTime = _pendingSingle.Value;
        }

        if (!_isInline)
        {
            _owner.Close();
        }
    }

    /// <summary>
    /// Computes normalized visual range start/end dates including live hover preview while picking the second endpoint.
    /// </summary>
    /// <returns>
    /// Normalized start and end dates for rendering range endcaps and bands.
    /// </returns>
    private (DateOnly? Start, DateOnly? End) ResolveVisualRange()
    {
        if (!_pendingStart.HasValue)
        {
            return (null, null);
        }

        DateOnly start = DateOnly.FromDateTime(_pendingStart.Value);
        DateOnly? end = _pendingEnd.HasValue
            ? DateOnly.FromDateTime(_pendingEnd.Value)
            : (_awaitingRangeEnd ? _hoveredDate : null);

        if (end.HasValue && end.Value < start)
        {
            return (end.Value, start);
        }

        return (start, end);
    }

    /// <summary>
    /// Resolves the initial grid view corresponding to <paramref name="type"/>.
    /// </summary>
    /// <param name="type">
    /// Picker mode.
    /// </param>
    /// <returns>
    /// Initial <see cref="PanelView"/>.
    /// </returns>
    private static PanelView ResolveInitialView(NaiveDatePickerType type) =>
        type switch
        {
            NaiveDatePickerType.Month => PanelView.Months,
            NaiveDatePickerType.Year => PanelView.Years,
            NaiveDatePickerType.Quarter => PanelView.Quarters,
            _ => PanelView.Days,
        };

    /// <summary>
    /// Determines whether two dates fall within the same ISO-8601 week.
    /// </summary>
    /// <param name="a">
    /// First date.
    /// </param>
    /// <param name="b">
    /// Second date.
    /// </param>
    /// <returns>
    /// <c>true</c> if both dates share the same ISO week year and week number.
    /// </returns>
    private static bool IsSameIsoWeek(DateOnly a, DateOnly b)
    {
        DateTime da = a.ToDateTime(TimeOnly.MinValue);
        DateTime db = b.ToDateTime(TimeOnly.MinValue);
        return ISOWeek.GetYear(da) == ISOWeek.GetYear(db)
            && ISOWeek.GetWeekOfYear(da) == ISOWeek.GetWeekOfYear(db);
    }
}
