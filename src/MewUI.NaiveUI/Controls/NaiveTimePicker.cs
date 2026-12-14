using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI time picker control matching <c>n-time-picker</c> with stateless scrollable Hour / Minute / Second / AM-PM
/// columns, auto-scroll to active selection, custom formats and 12-hour mode, configurable steps or option lists,
/// per-unit disabled callbacks, customizable footer actions, sizes, and validation statuses.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>数据录入/时间选择器</c> and NaiveUI web <c>n-time-picker</c>. Replaces stateful button
/// lists with lightweight stateless <see cref="NaiveTimeColumnList"/> renderers so active selection and pointer hover
/// states never desynchronize or stick across column interactions.
/// </remarks>
public class NaiveTimePicker : Control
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
    /// Active anchored overlay backdrop while open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active floating popup surface while open.
    /// </summary>
    private NaiveTimePickerPopupSurface? _activeSurface;

    /// <summary>
    /// Owner window hosting the active overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Active VSync animation clock driving the popup reveal slide.
    /// </summary>
    private AnimationClock? _openClock;

    /// <summary>
    /// Cached local hit rectangle for the inline clear button.
    /// </summary>
    private Rect _clearRect;

    /// <summary>
    /// Tracks whether this control is attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Backing field for <see cref="SelectedTime"/>.
    /// </summary>
    private TimeOnly? _selectedTime;

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Tracks whether this time picker is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Explicit user format override, or <c>null</c> to resolve automatically from <see cref="Use12Hours"/>.
    /// </summary>
    private string? _formatOverride;

    /// <summary>
    /// Backing field for <see cref="Use12Hours"/>.
    /// </summary>
    private bool _use12Hours;

    /// <summary>
    /// Backing field for <see cref="PickerSize"/>.
    /// </summary>
    private NaiveSize _pickerSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="Actions"/>.
    /// </summary>
    private NaiveTimePickerActions _actions =
        NaiveTimePickerActions.Now | NaiveTimePickerActions.Confirm;

    /// <summary>
    /// Backing field for <see cref="HourStep"/>.
    /// </summary>
    private int _hourStep = 1;

    /// <summary>
    /// Backing field for <see cref="MinuteStep"/>.
    /// </summary>
    private int _minuteStep = 1;

    /// <summary>
    /// Backing field for <see cref="SecondStep"/>.
    /// </summary>
    private int _secondStep = 1;

    /// <summary>
    /// Optional explicit hour value list overriding <see cref="HourStep"/>.
    /// </summary>
    private IReadOnlyList<int>? _hours;

    /// <summary>
    /// Optional explicit minute value list overriding <see cref="MinuteStep"/>.
    /// </summary>
    private IReadOnlyList<int>? _minutes;

    /// <summary>
    /// Optional explicit second value list overriding <see cref="SecondStep"/>.
    /// </summary>
    private IReadOnlyList<int>? _seconds;

    /// <summary>
    /// Occurs whenever <see cref="SelectedTime"/> changes.
    /// </summary>
    public event Action<TimeOnly?>? SelectedTimeChanged;

    /// <summary>
    /// Occurs when the user clicks the inline or footer Clear button.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTimePicker"/> class.
    /// </summary>
    public NaiveTimePicker()
    {
        Width = 200.0;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Gets or sets the selected time value, or <c>null</c> when unset.
    /// </summary>
    public TimeOnly? SelectedTime
    {
        get => _selectedTime;
        set
        {
            if (_selectedTime != value)
            {
                _selectedTime = value;
                InvalidateVisual();
                SelectedTimeChanged?.Invoke(_selectedTime);
            }
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="SelectedTime"/> is <c>null</c>
    /// (defaults to <see cref="NaiveLocale.TimePlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.TimePlaceholder;
        set
        {
            _customPlaceholder = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the time format string (defaults to <c>"HH:mm:ss"</c>, or <c>"hh:mm:ss tt"</c> when
    /// <see cref="Use12Hours"/> is <c>true</c>). Also determines which selector columns are visible.
    /// </summary>
    public string Format
    {
        get => _formatOverride ?? (_use12Hours ? "hh:mm:ss tt" : "HH:mm:ss");
        set
        {
            _formatOverride = string.IsNullOrEmpty(value) ? null : value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether to display 12-hour clock format with an <c>AM</c>/<c>PM</c> column.
    /// </summary>
    public bool Use12Hours
    {
        get => _use12Hours;
        set
        {
            _use12Hours = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI height and typography size tier.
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
    /// Gets or sets a value indicating whether hovering a populated value reveals a clear button.
    /// </summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets or sets the footer action buttons displayed inside the popup panel.
    /// </summary>
    public NaiveTimePickerActions Actions
    {
        get => _actions;
        set => _actions = value;
    }

    /// <summary>
    /// Gets or sets the increment interval between hour options (defaults to <c>1</c>).
    /// </summary>
    public int HourStep
    {
        get => _hourStep;
        set => _hourStep = Math.Clamp(value, 1, 23);
    }

    /// <summary>
    /// Gets or sets the increment interval between minute options (defaults to <c>1</c>).
    /// </summary>
    public int MinuteStep
    {
        get => _minuteStep;
        set => _minuteStep = Math.Clamp(value, 1, 59);
    }

    /// <summary>
    /// Gets or sets the increment interval between second options (defaults to <c>1</c>).
    /// </summary>
    public int SecondStep
    {
        get => _secondStep;
        set => _secondStep = Math.Clamp(value, 1, 59);
    }

    /// <summary>
    /// Gets or sets an explicit list of selectable hours (0..23 in 24-hour mode, 1..12 in 12-hour mode).
    /// </summary>
    public IReadOnlyList<int>? Hours
    {
        get => _hours;
        set => _hours = value;
    }

    /// <summary>
    /// Gets or sets an explicit list of selectable minutes (0..59).
    /// </summary>
    public IReadOnlyList<int>? Minutes
    {
        get => _minutes;
        set => _minutes = value;
    }

    /// <summary>
    /// Gets or sets an explicit list of selectable seconds (0..59).
    /// </summary>
    public IReadOnlyList<int>? Seconds
    {
        get => _seconds;
        set => _seconds = value;
    }

    /// <summary>
    /// Gets or sets a callback returning <c>true</c> for disabled hours (0..23).
    /// </summary>
    public Func<int, bool>? IsHourDisabled { get; set; }

    /// <summary>
    /// Gets or sets a callback returning <c>true</c> for disabled minutes given <c>(minute, selectedHour)</c>.
    /// </summary>
    public Func<int, int?, bool>? IsMinuteDisabled { get; set; }

    /// <summary>
    /// Gets or sets a callback returning <c>true</c> for disabled seconds given <c>(second, selectedMinute, selectedHour)</c>.
    /// </summary>
    public Func<int, int?, int?, bool>? IsSecondDisabled { get; set; }

    /// <summary>
    /// Gets a value indicating whether the time selector popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder prompt text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Format"/> fluently.
    /// </summary>
    /// <param name="format">
    /// Custom .NET time format string.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetFormat(string format)
    {
        Format = format;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Use12Hours"/> fluently.
    /// </summary>
    /// <param name="use12Hours">
    /// Whether to use 12-hour AM/PM mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetUse12Hours(bool use12Hours = true)
    {
        Use12Hours = use12Hours;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PickerSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetSize(NaiveSize size)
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
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether the inline clear button is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Actions"/> fluently.
    /// </summary>
    /// <param name="actions">
    /// Footer action flags.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetActions(NaiveTimePickerActions actions)
    {
        Actions = actions;
        return this;
    }

    /// <summary>
    /// Configures hour, minute, and second step intervals fluently.
    /// </summary>
    /// <param name="hourStep">
    /// Hour step interval (1..23).
    /// </param>
    /// <param name="minuteStep">
    /// Minute step interval (1..59).
    /// </param>
    /// <param name="secondStep">
    /// Second step interval (1..59).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetSteps(int hourStep = 1, int minuteStep = 1, int secondStep = 1)
    {
        HourStep = hourStep;
        MinuteStep = minuteStep;
        SecondStep = secondStep;
        return this;
    }

    /// <summary>
    /// Configures per-unit disabled predicates fluently.
    /// </summary>
    /// <param name="isHourDisabled">
    /// Optional hour disabled predicate.
    /// </param>
    /// <param name="isMinuteDisabled">
    /// Optional minute disabled predicate receiving <c>(minute, selectedHour)</c>.
    /// </param>
    /// <param name="isSecondDisabled">
    /// Optional second disabled predicate receiving <c>(second, selectedMinute, selectedHour)</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker SetDisabledTime(
        Func<int, bool>? isHourDisabled = null,
        Func<int, int?, bool>? isMinuteDisabled = null,
        Func<int, int?, int?, bool>? isSecondDisabled = null
    )
    {
        IsHourDisabled = isHourDisabled;
        IsMinuteDisabled = isMinuteDisabled;
        IsSecondDisabled = isSecondDisabled;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable the picker; <c>false</c> to enable it.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimePicker"/> instance.
    /// </returns>
    public NaiveTimePicker Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        Cursor = disabled ? null : CursorType.Hand;
        if (disabled)
        {
            Close();
        }

        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Returns the formatted time text using <see cref="Format"/>, or empty string when unset.
    /// </summary>
    /// <returns>
    /// Formatted time string.
    /// </returns>
    public string GetFormattedText() =>
        _selectedTime.HasValue
            ? _selectedTime.Value.ToString(Format, CultureInfo.InvariantCulture)
            : string.Empty;

    /// <summary>
    /// Resolves the ordered list of selectable hour values according to <see cref="Hours"/>, <see cref="HourStep"/>,
    /// and <see cref="Use12Hours"/>.
    /// </summary>
    /// <returns>
    /// Selectable hour entries.
    /// </returns>
    public IReadOnlyList<int> GetHourOptions()
    {
        if (_hours is not null && _hours.Count > 0)
        {
            return _hours;
        }

        List<int> list = [];
        if (_use12Hours)
        {
            list.Add(12);
            for (int h = _hourStep; h < 12; h += _hourStep)
            {
                list.Add(h);
            }
        }
        else
        {
            for (int h = 0; h < 24; h += _hourStep)
            {
                list.Add(h);
            }
        }

        return list;
    }

    /// <summary>
    /// Resolves the ordered list of selectable minute values according to <see cref="Minutes"/> and <see cref="MinuteStep"/>.
    /// </summary>
    /// <returns>
    /// Selectable minute entries (0..59).
    /// </returns>
    public IReadOnlyList<int> GetMinuteOptions()
    {
        if (_minutes is not null && _minutes.Count > 0)
        {
            return _minutes;
        }

        List<int> list = [];
        for (int m = 0; m < 60; m += _minuteStep)
        {
            list.Add(m);
        }

        return list;
    }

    /// <summary>
    /// Resolves the ordered list of selectable second values according to <see cref="Seconds"/> and <see cref="SecondStep"/>.
    /// </summary>
    /// <returns>
    /// Selectable second entries (0..59).
    /// </returns>
    public IReadOnlyList<int> GetSecondOptions()
    {
        if (_seconds is not null && _seconds.Count > 0)
        {
            return _seconds;
        }

        List<int> list = [];
        for (int s = 0; s < 60; s += _secondStep)
        {
            list.Add(s);
        }

        return list;
    }

    /// <summary>
    /// Opens the anchored time selector popup inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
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

        NaiveTimeSelectorPanel selector = new(this);
        Size panelSize = selector.ComputePreferredSize();
        Thickness finalMargin = NaiveOverlayAnchorHelper.ComputeBelowMargin(
            window,
            this,
            panelSize.Width,
            panelSize.Height
        );

        NaiveTimePickerPopupSurface surface = new(selector) { Margin = finalMargin };

        _activeSurface = surface;
        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);

        selector.ScrollActiveColumnsIntoView(window);
        AnimatePopupReveal(surface, finalMargin);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the time selector popup if open.
    /// </summary>
    public void Close()
    {
        StopOpenAnimation();
        if (_activeOverlay is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _activeSurface = null;
        _hostWindow = null;
        InvalidateVisual();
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

            InvalidateVisual();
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
    /// Cleans up active popup overlays, locale subscription, and animation clocks on disposal.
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
    /// Repaints the time picker trigger whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => InvalidateVisual();

    /// <summary>
    /// Measures the time picker input bar to the height of <see cref="PickerSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired input size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double w = double.IsNaN(Width) ? 200.0 : Width;
        double h = NaiveTheme.Metrics.GetControlHeight(_pickerSize);
        return new Size(w, h);
    }

    /// <summary>
    /// Renders the input frame, focus ring, formatted time or placeholder, and trailing clock/clear icon.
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

        string display = _selectedTime.HasValue ? GetFormattedText() : Placeholder;
        Color fg =
            !enabled ? palette.TextDisabled
            : _selectedTime.HasValue ? palette.Text2
            : palette.Placeholder;

        double fontSize = metrics.GetFontSize(_pickerSize);
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = fontSize,
            Weight = FontWeight.Normal,
        };

        Rect textRect = new(rect.X + 12.0, rect.Y, Math.Max(0, rect.Width - 42.0), rect.Height);
        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            in baseStyle,
            display,
            textRect,
            fg,
            fontSize: fontSize,
            horizontalAlignment: TextAlignment.Left,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );

        bool showClear = IsClearable && _selectedTime.HasValue && IsMouseOver && enabled;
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
                NaiveIconKind.Clock,
                new Rect(iconX, iconY, iconSize, iconSize),
                enabled ? palette.Text3 : palette.TextDisabled
            );
        }
    }

    /// <summary>
    /// Repaints hover state when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores default border and icon when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Clears the value when clicking the clear icon, or toggles the time selector overlay.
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
    /// Clears <see cref="SelectedTime"/> and optionally raises <see cref="Cleared"/>.
    /// </summary>
    /// <param name="raiseCleared">
    /// Whether to invoke <see cref="Cleared"/>.
    /// </param>
    internal void ClearSelection(bool raiseCleared)
    {
        SelectedTime = null;
        if (raiseCleared)
        {
            Cleared?.Invoke();
        }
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
    private void AnimatePopupReveal(NaiveTimePickerPopupSurface surface, Thickness finalMargin)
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
}

/// <summary>
/// Opaque elevated popup surface hosting <see cref="NaiveTimeSelectorPanel"/>.
/// </summary>
internal sealed class NaiveTimePickerPopupSurface : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTimePickerPopupSurface"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner time selector panel.
    /// </param>
    internal NaiveTimePickerPopupSurface(Element content)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = new Thickness(0);
        Content = content;
    }

    /// <summary>
    /// Prevents clicks inside the popup from bubbling to the dismissal backdrop.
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
/// Multi-column Hour / Minute / Second / AM-PM time selector panel rendered with stateless
/// <see cref="NaiveTimeColumnList"/> controls and flush 1px dividers.
/// </summary>
internal sealed class NaiveTimeSelectorPanel : UserControl
{
    /// <summary>
    /// Fixed height of each scrollable time column in DIPs.
    /// </summary>
    internal const double ColumnHeight = 196.0;

    /// <summary>
    /// Fixed width of each numeric time column in DIPs.
    /// </summary>
    internal const double ColumnWidth = 64.0;

    /// <summary>
    /// Owning <see cref="NaiveTimePicker"/> instance.
    /// </summary>
    private readonly NaiveTimePicker _owner;

    /// <summary>
    /// Tracks active scrollable column descriptors for auto-scrolling and repainting.
    /// </summary>
    private readonly List<(ScrollViewer Scroll, NaiveTimeColumnList List)> _columns = [];

    /// <summary>
    /// Pending 24-hour value (0..23).
    /// </summary>
    private int _hour24;

    /// <summary>
    /// Pending minute value (0..59).
    /// </summary>
    private int _minute;

    /// <summary>
    /// Pending second value (0..59).
    /// </summary>
    private int _second;

    /// <summary>
    /// Whether the panel includes the Hour column based on <see cref="NaiveTimePicker.Format"/>.
    /// </summary>
    private readonly bool _showHours;

    /// <summary>
    /// Whether the panel includes the Minute column based on <see cref="NaiveTimePicker.Format"/>.
    /// </summary>
    private readonly bool _showMinutes;

    /// <summary>
    /// Whether the panel includes the Second column based on <see cref="NaiveTimePicker.Format"/>.
    /// </summary>
    private readonly bool _showSeconds;

    /// <summary>
    /// Whether the panel includes the AM/PM column.
    /// </summary>
    private readonly bool _showMeridiem;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTimeSelectorPanel"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning time picker control.
    /// </param>
    internal NaiveTimeSelectorPanel(NaiveTimePicker owner)
    {
        _owner = owner;
        TimeOnly start = owner.SelectedTime ?? TimeOnly.FromDateTime(DateTime.Now);
        _hour24 = start.Hour;
        _minute = start.Minute;
        _second = start.Second;

        string fmt = owner.Format;
        _showHours = fmt.Contains('H') || fmt.Contains('h');
        _showMinutes = fmt.Contains('m');
        _showSeconds = fmt.Contains('s');
        _showMeridiem = owner.Use12Hours || fmt.Contains('t');

        // Fall back to full HH:mm:ss if a custom format contains none of the standard tokens.
        if (!_showHours && !_showMinutes && !_showSeconds)
        {
            _showHours = _showMinutes = _showSeconds = true;
        }

        StackPanel columnsRow = new() { Orientation = Orientation.Horizontal, Spacing = 0 };

        if (_showHours)
        {
            IReadOnlyList<int> hours = owner.GetHourOptions();
            AddColumn(
                columnsRow,
                hours.Select(h => (h, $"{h:D2}")).ToList(),
                () => GetSelectedDisplayHour(),
                h => IsHourValueDisabled(h),
                HandleHourSelected
            );
        }

        if (_showMinutes)
        {
            IReadOnlyList<int> minutes = owner.GetMinuteOptions();
            AddColumn(
                columnsRow,
                minutes.Select(m => (m, $"{m:D2}")).ToList(),
                () => _minute,
                m => _owner.IsMinuteDisabled?.Invoke(m, _hour24) == true,
                HandleMinuteSelected
            );
        }

        if (_showSeconds)
        {
            IReadOnlyList<int> seconds = owner.GetSecondOptions();
            AddColumn(
                columnsRow,
                seconds.Select(s => (s, $"{s:D2}")).ToList(),
                () => _second,
                s => _owner.IsSecondDisabled?.Invoke(s, _minute, _hour24) == true,
                HandleSecondSelected
            );
        }

        if (_showMeridiem)
        {
            AddColumn(
                columnsRow,
                [(0, NaiveI18n.Current.Am), (1, NaiveI18n.Current.Pm)],
                () => _hour24 >= 12 ? 1 : 0,
                _ => false,
                HandleMeridiemSelected
            );
        }

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0 };
        root.Add(columnsRow);

        if (owner.Actions != NaiveTimePickerActions.None)
        {
            root.Add(new NaiveDivider { Height = 1.0, Margin = new Thickness(0) });
            root.Add(BuildFooterBar());
        }

        Content = root;
    }

    /// <summary>
    /// Computes the preferred popup size in DIPs based on active columns and footer actions.
    /// </summary>
    /// <returns>
    /// Preferred panel size in DIPs.
    /// </returns>
    internal Size ComputePreferredSize()
    {
        int colCount = _columns.Count;
        double width = Math.Max(156.0, colCount * ColumnWidth + Math.Max(0, colCount - 1));
        double height = ColumnHeight + (_owner.Actions != NaiveTimePickerActions.None ? 41.0 : 0.0);
        return new Size(width, height);
    }

    /// <summary>
    /// Scrolls every active time column so its selected value is centered in view once laid out.
    /// </summary>
    /// <param name="hostWindow">
    /// Optional host window to flush layout before applying scroll offsets.
    /// </param>
    internal void ScrollActiveColumnsIntoView(Window? hostWindow = null)
    {
        Action scrollAll = () =>
        {
            hostWindow?.PerformLayout();
            foreach ((ScrollViewer scroll, NaiveTimeColumnList list) in _columns)
            {
                int activeIdx = list.GetSelectedIndex();
                if (activeIdx < 0)
                {
                    continue;
                }

                double targetY = Math.Max(
                    0.0,
                    activeIdx * NaiveTimeColumnList.RowHeight
                        - (ColumnHeight - NaiveTimeColumnList.RowHeight) * 0.5
                );
                scroll.SetScrollOffsets(0.0, targetY);
            }
        };

        if (Application.IsRunning && Application.Current.Dispatcher is not null)
        {
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Normal, scrollAll);
        }
        else
        {
            scrollAll();
        }
    }

    /// <summary>
    /// Appends a flush vertical hairline divider (when not first) and a scrollable stateless column.
    /// </summary>
    /// <param name="row">
    /// Target horizontal column stack.
    /// </param>
    /// <param name="items">
    /// Ordered value/label pairs.
    /// </param>
    /// <param name="getSelectedValue">
    /// Delegate reading the active value for this column.
    /// </param>
    /// <param name="isItemDisabled">
    /// Predicate evaluating whether a value is disabled.
    /// </param>
    /// <param name="onSelect">
    /// Callback invoked when an enabled value is clicked.
    /// </param>
    private void AddColumn(
        StackPanel row,
        IReadOnlyList<(int Value, string Label)> items,
        Func<int> getSelectedValue,
        Func<int, bool> isItemDisabled,
        Action<int> onSelect
    )
    {
        if (_columns.Count > 0)
        {
            NaiveDivider divider = new NaiveDivider().Vertical();
            divider.Width = 1.0;
            divider.Margin = new Thickness(0);
            row.Add(divider);
        }

        NaiveTimeColumnList list = new(items, getSelectedValue, isItemDisabled, onSelect);
        ScrollViewer scroll = new()
        {
            Width = ColumnWidth,
            Height = ColumnHeight,
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Padding = new Thickness(4),
            Focusable = false,
            Content = list,
        };
        row.Add(scroll);
        _columns.Add((scroll, list));
    }

    /// <summary>
    /// Builds the compact NaiveUI footer bar hosting Clear, Now, and Confirm buttons.
    /// </summary>
    /// <returns>
    /// Footer layout element.
    /// </returns>
    private Element BuildFooterBar()
    {
        NaiveTimePickerActions actions = _owner.Actions;
        DockPanel footer = new() { LastChildFill = false, Padding = new Thickness(8, 7, 8, 7) };

        StackPanel leftStack = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        NaiveLocale locale = NaiveI18n.Current;
        if ((actions & NaiveTimePickerActions.Clear) != 0)
        {
            NaiveButton clearBtn = new NaiveButton(locale.Clear).Size(NaiveSize.Tiny).Quaternary();
            clearBtn.Click += () =>
            {
                _owner.ClearSelection(raiseCleared: true);
                _owner.Close();
            };
            leftStack.Add(clearBtn);
        }

        if ((actions & NaiveTimePickerActions.Now) != 0)
        {
            NaiveButton nowBtn = new NaiveButton(locale.Now).Size(NaiveSize.Tiny).Quaternary();
            nowBtn.Click += () =>
            {
                TimeOnly now = TimeOnly.FromDateTime(DateTime.Now);
                _hour24 = now.Hour;
                _minute = now.Minute;
                _second = now.Second;
                _owner.SelectedTime = new TimeOnly(_hour24, _minute, _second);
                _owner.Close();
            };
            leftStack.Add(nowBtn);
        }

        if (leftStack.Children.Count > 0)
        {
            DockPanel.SetDock(leftStack, Dock.Left);
            footer.Add(leftStack);
        }

        if ((actions & NaiveTimePickerActions.Confirm) != 0)
        {
            NaiveButton okBtn = new NaiveButton(locale.Ok)
                .Type(NaiveButtonType.Primary)
                .Size(NaiveSize.Tiny);
            okBtn.Click += () =>
            {
                _owner.SelectedTime = new TimeOnly(_hour24, _minute, _second);
                _owner.Close();
            };
            DockPanel.SetDock(okBtn, Dock.Right);
            footer.Add(okBtn);
        }

        return footer;
    }

    /// <summary>
    /// Returns the currently selected hour in 12-hour (1..12) or 24-hour (0..23) representation.
    /// </summary>
    /// <returns>
    /// Selected display hour.
    /// </returns>
    private int GetSelectedDisplayHour()
    {
        if (!_owner.Use12Hours)
        {
            return _hour24;
        }

        int h12 = _hour24 % 12;
        return h12 == 0 ? 12 : h12;
    }

    /// <summary>
    /// Evaluates whether display hour <paramref name="displayHour"/> is disabled by <see cref="NaiveTimePicker.IsHourDisabled"/>.
    /// </summary>
    /// <param name="displayHour">
    /// Hour displayed in the column (1..12 or 0..23).
    /// </param>
    /// <returns>
    /// <c>true</c> if disabled; otherwise <c>false</c>.
    /// </returns>
    private bool IsHourValueDisabled(int displayHour)
    {
        if (_owner.IsHourDisabled is null)
        {
            return false;
        }

        int hour24 = To24Hour(displayHour, _hour24 >= 12);
        return _owner.IsHourDisabled(hour24);
    }

    /// <summary>
    /// Updates <see cref="_hour24"/> and refreshes dependent Minute/Second disabled states.
    /// </summary>
    /// <param name="displayHour">
    /// Clicked display hour.
    /// </param>
    private void HandleHourSelected(int displayHour)
    {
        _hour24 = _owner.Use12Hours ? To24Hour(displayHour, _hour24 >= 12) : displayHour;
        OnComponentUpdated();
    }

    /// <summary>
    /// Updates <see cref="_minute"/> and refreshes dependent Second disabled states.
    /// </summary>
    /// <param name="minute">
    /// Clicked minute value.
    /// </param>
    private void HandleMinuteSelected(int minute)
    {
        _minute = minute;
        OnComponentUpdated();
    }

    /// <summary>
    /// Updates <see cref="_second"/>.
    /// </summary>
    /// <param name="second">
    /// Clicked second value.
    /// </param>
    private void HandleSecondSelected(int second)
    {
        _second = second;
        OnComponentUpdated();
    }

    /// <summary>
    /// Switches between AM (<paramref name="meridiem"/> = 0) and PM (<paramref name="meridiem"/> = 1).
    /// </summary>
    /// <param name="meridiem">
    /// <c>0</c> for AM, <c>1</c> for PM.
    /// </param>
    private void HandleMeridiemSelected(int meridiem)
    {
        bool targetPm = meridiem == 1;
        bool currentlyPm = _hour24 >= 12;
        if (targetPm != currentlyPm)
        {
            _hour24 = targetPm ? _hour24 + 12 : _hour24 - 12;
        }

        OnComponentUpdated();
    }

    /// <summary>
    /// Repaints all columns (so dependent disabled predicates update) and commits immediately if Confirm is hidden.
    /// </summary>
    private void OnComponentUpdated()
    {
        foreach ((_, NaiveTimeColumnList list) in _columns)
        {
            list.InvalidateVisual();
        }

        if ((_owner.Actions & NaiveTimePickerActions.Confirm) == 0)
        {
            _owner.SelectedTime = new TimeOnly(_hour24, _minute, _second);
        }
    }

    /// <summary>
    /// Converts a 12-hour value (1..12) and PM flag into a 24-hour value (0..23).
    /// </summary>
    /// <param name="hour12">
    /// 12-hour value (1..12).
    /// </param>
    /// <param name="isPm">
    /// <c>true</c> for PM; <c>false</c> for AM.
    /// </param>
    /// <returns>
    /// 24-hour value (0..23).
    /// </returns>
    private static int To24Hour(int hour12, bool isPm)
    {
        int baseHour = hour12 % 12;
        return isPm ? baseHour + 12 : baseHour;
    }
}

/// <summary>
/// Stateless scrollable numeric/meridiem column rendered with <see cref="NaiveTextDrawing"/> so hover and active
/// selection pills stay strictly synchronized without focus-state leakage.
/// </summary>
internal sealed class NaiveTimeColumnList : Control
{
    /// <summary>
    /// Height of each selectable row in DIPs (<c>32px</c>).
    /// </summary>
    internal const double RowHeight = 32.0;

    /// <summary>
    /// Ordered value/label entries rendered in this column.
    /// </summary>
    private readonly IReadOnlyList<(int Value, string Label)> _items;

    /// <summary>
    /// Delegate retrieving the active selected value.
    /// </summary>
    private readonly Func<int> _getSelectedValue;

    /// <summary>
    /// Predicate evaluating whether an item value is disabled.
    /// </summary>
    private readonly Func<int, bool> _isItemDisabled;

    /// <summary>
    /// Callback invoked when an enabled item is clicked.
    /// </summary>
    private readonly Action<int> _onSelect;

    /// <summary>
    /// Currently hovered row index, or <c>-1</c>.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTimeColumnList"/> class.
    /// </summary>
    /// <param name="items">
    /// Ordered value/label pairs.
    /// </param>
    /// <param name="getSelectedValue">
    /// Active value selector.
    /// </param>
    /// <param name="isItemDisabled">
    /// Disabled item predicate.
    /// </param>
    /// <param name="onSelect">
    /// Item click callback.
    /// </param>
    internal NaiveTimeColumnList(
        IReadOnlyList<(int Value, string Label)> items,
        Func<int> getSelectedValue,
        Func<int, bool> isItemDisabled,
        Action<int> onSelect
    )
    {
        _items = items;
        _getSelectedValue = getSelectedValue;
        _isItemDisabled = isItemDisabled;
        _onSelect = onSelect;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Focusable = false;
    }

    /// <summary>
    /// Locates the row index matching the active selected value, or <c>-1</c> if absent.
    /// </summary>
    /// <returns>
    /// Zero-based selected row index, or <c>-1</c>.
    /// </returns>
    internal int GetSelectedIndex()
    {
        int selected = _getSelectedValue();
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].Value == selected)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Measures total vertical column height across all items.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired column size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width =
            !double.IsInfinity(availableSize.Width) && availableSize.Width > 0
                ? availableSize.Width
                : NaiveTimeSelectorPanel.ColumnWidth - 8.0;
        return new Size(width, Math.Max(RowHeight, _items.Count * RowHeight));
    }

    /// <summary>
    /// Renders column rows with clean single-active emerald highlight, hover tint, and disabled dimming.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = 14.0,
            Weight = FontWeight.Normal,
        };

        int selectedValue = _getSelectedValue();
        int firstRow = 0;
        int lastRow = _items.Count - 1;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
        {
            firstRow = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / RowHeight));
            lastRow = Math.Min(
                _items.Count - 1,
                (int)Math.Floor((clip.Bottom - Bounds.Y) / RowHeight)
            );
        }

        Color activeBg = palette.IsDark
            ? palette.Primary.WithAlpha(42)
            : palette.Primary.WithAlpha(28);

        for (int i = firstRow; i <= lastRow; i++)
        {
            (int value, string label) = _items[i];
            bool disabled = _isItemDisabled(value);
            bool active = value == selectedValue;
            bool hovered = !disabled && i == _hoveredIndex;

            Rect rowRect = new(
                Bounds.X + 2.0,
                Bounds.Y + i * RowHeight + 2.0,
                Math.Max(0.0, Bounds.Width - 4.0),
                RowHeight - 4.0
            );

            if (active)
            {
                context.FillRoundedRectangle(rowRect, 3.0, 3.0, activeBg);
            }
            else if (hovered)
            {
                context.FillRoundedRectangle(rowRect, 3.0, 3.0, palette.HoverBackground);
            }

            Color fg =
                disabled ? palette.TextDisabled
                : active ? palette.Primary
                : palette.Text2;

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                label,
                rowRect,
                fg,
                fontSize: 14.0,
                fontWeight: active ? FontWeight.Medium : FontWeight.Normal,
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
    /// Updates hovered row index and hand cursor as the pointer moves across the column.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int idx = (int)Math.Floor(pos.Y / RowHeight);
        int hit = idx >= 0 && idx < _items.Count && !_isItemDisabled(_items[idx].Value) ? idx : -1;

        CursorType? nextCursor = hit >= 0 ? CursorType.Hand : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover highlight and resets cursor immediately when the pointer leaves the column.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (Cursor is not null)
        {
            Cursor = null;
        }

        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Selects the clicked enabled item immediately on left mouse down.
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
        int idx = (int)Math.Floor(pos.Y / RowHeight);
        if (idx >= 0 && idx < _items.Count && !_isItemDisabled(_items[idx].Value))
        {
            e.Handled = true;
            _onSelect(_items[idx].Value);
        }
    }
}
