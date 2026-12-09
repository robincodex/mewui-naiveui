using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Three-column Hour / Minute / Second selector hosted inside <see cref="NaiveTimePicker"/>'s overlay popup.
/// </summary>
internal sealed class NaiveTimeSelectorPanel : UserControl
{
    /// <summary>
    /// Currently selected hour (0..23).
    /// </summary>
    private int _hour;

    /// <summary>
    /// Currently selected minute (0..59).
    /// </summary>
    private int _minute;

    /// <summary>
    /// Currently selected second (0..59).
    /// </summary>
    private int _second;

    /// <summary>
    /// Hour buttons for highlighting active selection.
    /// </summary>
    private readonly List<NaiveButton> _hourButtons = [];

    /// <summary>
    /// Minute buttons for highlighting active selection.
    /// </summary>
    private readonly List<NaiveButton> _minuteButtons = [];

    /// <summary>
    /// Second buttons for highlighting active selection.
    /// </summary>
    private readonly List<NaiveButton> _secondButtons = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTimeSelectorPanel"/> class.
    /// </summary>
    /// <param name="initialTime">
    /// Initial time selection, or <c>null</c> for current local time.
    /// </param>
    /// <param name="onConfirm">
    /// Callback invoked with the confirmed <see cref="TimeOnly"/>.
    /// </param>
    internal NaiveTimeSelectorPanel(TimeOnly? initialTime, Action<TimeOnly> onConfirm)
    {
        TimeOnly start = initialTime ?? TimeOnly.FromDateTime(DateTime.Now);
        _hour = start.Hour;
        _minute = start.Minute;
        _second = start.Second;

        StackPanel columnsRow = new() { Orientation = Orientation.Horizontal, Spacing = 4.0 };
        columnsRow.Add(BuildColumn(24, _hourButtons, v => SelectPart(ref _hour, v, _hourButtons)));
        columnsRow.Add(new NaiveDivider().Vertical());
        columnsRow.Add(
            BuildColumn(60, _minuteButtons, v => SelectPart(ref _minute, v, _minuteButtons))
        );
        columnsRow.Add(new NaiveDivider().Vertical());
        columnsRow.Add(
            BuildColumn(60, _secondButtons, v => SelectPart(ref _second, v, _secondButtons))
        );

        RefreshHighlights();

        NaiveButton nowBtn = new NaiveButton("Now").Size(NaiveSize.Tiny).Quaternary();
        nowBtn.Click += () =>
        {
            TimeOnly now = TimeOnly.FromDateTime(DateTime.Now);
            onConfirm(new TimeOnly(now.Hour, now.Minute, now.Second));
        };

        NaiveButton okBtn = new NaiveButton("OK")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Tiny);
        okBtn.Click += () => onConfirm(new TimeOnly(_hour, _minute, _second));

        DockPanel footer = new() { LastChildFill = false, Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(nowBtn, Dock.Left);
        DockPanel.SetDock(okBtn, Dock.Right);
        footer.Add(nowBtn);
        footer.Add(okBtn);

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0 };
        root.Add(columnsRow);
        root.Add(new NaiveDivider { Margin = new Thickness(0, 6, 0, 0) });
        root.Add(footer);
        Content = root;
    }

    /// <summary>
    /// Builds a scrollable numeric column for hours, minutes, or seconds.
    /// </summary>
    /// <param name="count">
    /// Number of entries (24 or 60).
    /// </param>
    /// <param name="buttons">
    /// List receiving created buttons.
    /// </param>
    /// <param name="onPick">
    /// Selection handler.
    /// </param>
    /// <returns>
    /// Configured <see cref="ScrollViewer"/> column.
    /// </returns>
    private static ScrollViewer BuildColumn(
        int count,
        List<NaiveButton> buttons,
        Action<int> onPick
    )
    {
        StackPanel stack = new() { Orientation = Orientation.Vertical, Spacing = 2.0 };
        for (int i = 0; i < count; i++)
        {
            int val = i;
            NaiveButton btn = new NaiveButton($"{val:D2}").Size(NaiveSize.Small).Quaternary();
            btn.Width = 52.0;
            btn.Click += () => onPick(val);
            buttons.Add(btn);
            stack.Add(btn);
        }

        return new ScrollViewer
        {
            Width = 60.0,
            Height = 200.0,
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Content = stack,
        };
    }

    /// <summary>
    /// Updates a single time component and refreshes button highlights.
    /// </summary>
    /// <param name="field">
    /// Reference to <see cref="_hour"/>, <see cref="_minute"/>, or <see cref="_second"/>.
    /// </param>
    /// <param name="value">
    /// Selected numeric value.
    /// </param>
    /// <param name="buttons">
    /// Buttons in the updated column.
    /// </param>
    private static void SelectPart(ref int field, int value, List<NaiveButton> buttons)
    {
        field = value;
        ApplyColumnHighlight(buttons, value);
    }

    /// <summary>
    /// Synchronizes active highlights across all three time columns.
    /// </summary>
    private void RefreshHighlights()
    {
        ApplyColumnHighlight(_hourButtons, _hour);
        ApplyColumnHighlight(_minuteButtons, _minute);
        ApplyColumnHighlight(_secondButtons, _second);
    }

    /// <summary>
    /// Highlights the active button inside a single column with NaiveUI secondary primary styling.
    /// </summary>
    /// <param name="buttons">
    /// Column buttons.
    /// </param>
    /// <param name="activeIndex">
    /// Selected index.
    /// </param>
    private static void ApplyColumnHighlight(List<NaiveButton> buttons, int activeIndex)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            bool active = i == activeIndex;
            buttons[i].IsSecondary = active;
            buttons[i].IsQuaternary = !active;
            buttons[i].ButtonType = active ? NaiveButtonType.Primary : NaiveButtonType.Default;
        }
    }
}

/// <summary>
/// NaiveUI time picker input control opening an anchored Hour / Minute / Second selector panel in <see cref="OverlayLayer"/>.
/// </summary>
/// <remarks>
/// Mirrors <c>数据录入/时间选择器</c> from the Sketch design library with <c>HH:mm:ss</c> formatting, clock icon, and Now shortcut.
/// </remarks>
public class NaiveTimePicker : Control
{
    /// <summary>
    /// Active anchored overlay backdrop while open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Owner window hosting the overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Cached local hit rectangle for the clear button.
    /// </summary>
    private Rect _clearRect;

    /// <summary>
    /// Backing field for <see cref="SelectedTime"/>.
    /// </summary>
    private TimeOnly? _selectedTime;

    /// <summary>
    /// Backing field for <see cref="Placeholder"/>.
    /// </summary>
    private string _placeholder = "Select time";

    /// <summary>
    /// Occurs whenever <see cref="SelectedTime"/> changes.
    /// </summary>
    public event Action<TimeOnly?>? SelectedTimeChanged;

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
    /// Gets or sets the placeholder text displayed when <see cref="SelectedTime"/> is <c>null</c>.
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
    /// Gets or sets the time format string (defaults to <c>"HH:mm:ss"</c>).
    /// </summary>
    public string Format { get; set; } = "HH:mm:ss";

    /// <summary>
    /// Gets or sets a value indicating whether hovering a populated value reveals a clear button.
    /// </summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets a value indicating whether the time selector popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Returns the formatted time text or empty string when unset.
    /// </summary>
    /// <returns>
    /// Formatted time string.
    /// </returns>
    public string GetFormattedText() =>
        _selectedTime.HasValue ? _selectedTime.Value.ToString(Format) : string.Empty;

    /// <summary>
    /// Opens the anchored three-column time selector inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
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

        NaiveTimeSelectorPanel selector = new(_selectedTime, picked =>
        {
            Close();
            SelectedTime = picked;
        });

        NaivePopoverSurface surface = new(selector, isTooltipStyle: false)
        {
            Padding = new Thickness(10, 10, 10, 10),
            Margin = NaiveOverlayAnchorHelper.ComputeBelowMargin(window, this, 230.0, 265.0),
        };

        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the time selector popup if open.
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
    /// Measures the time picker input bar to NaiveUI's 34px medium height.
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
        return new Size(w, NaiveTheme.Metrics.HeightMedium);
    }

    /// <summary>
    /// Renders the input frame, formatted time or placeholder, and trailing clock/clear icon.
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

        string display = _selectedTime.HasValue ? GetFormattedText() : _placeholder;
        Color fg =
            !IsEffectivelyEnabled ? palette.TextDisabled
            : _selectedTime.HasValue ? palette.Text2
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
            IsClearable && _selectedTime.HasValue && IsMouseOver && IsEffectivelyEnabled;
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
            NaiveIcons.Draw(context, NaiveIconKind.Clock, iconRect, palette.Text3);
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
            SelectedTime = null;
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
