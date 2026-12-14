using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveDatePicker"/> and <see cref="NaiveTimePicker"/> state, formatting, and overlay lifecycle.
/// </summary>
public sealed class NaivePickersTests
{
    /// <summary>
    /// Ensures <see cref="NaiveDatePicker"/> formats dates accurately and manages its calendar overlay cleanly.
    /// </summary>
    [Fact]
    public void NaiveDatePicker_FormatsAndTogglesOverlay()
    {
        Window window = new();
        DateOnly? observed = null;
        NaiveDatePicker picker = new();
        picker.SelectedDateChanged += d => observed = d;

        picker.SelectedDate = new DateOnly(2026, 12, 9);
        Assert.Equal("2026-12-09", picker.GetFormattedText());
        Assert.Equal(new DateOnly(2026, 12, 9), observed);

        picker.Open(window);
        Assert.True(picker.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);

        picker.Close();
        Assert.False(picker.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaiveDatePicker"/> supports DateTime, DateRange, DateTimeRange, Month, Year, Quarter,
    /// Week formatting, range ordering, shortcuts, inline panel mode, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveDatePicker_ExtendedModesShortcutsPanelAndFormValidation()
    {
        // DateTime formatting, TimePickerFormat, and synchronization with SelectedDate.
        NaiveDatePicker dtPicker = new NaiveDatePicker(
            NaiveDatePickerType.DateTime
        ).SetTimePickerFormat("HH:mm");
        Assert.Equal("HH:mm", dtPicker.TimePickerFormat);
        dtPicker.SelectedDateTime = new DateTime(2026, 12, 9, 14, 30, 5);
        Assert.Equal("2026-12-09 14:30:05", dtPicker.GetFormattedText());
        Assert.Equal(new DateOnly(2026, 12, 9), dtPicker.SelectedDate);

        // DateTimeRange inline panel embeds the top Date+Time header bar cleanly.
        NaiveDatePicker dtRangePanel = new NaiveDatePicker(
            NaiveDatePickerType.DateTimeRange
        ).AsPanel();
        dtRangePanel.SelectedRange = (
            new DateTime(2026, 12, 5, 9, 30, 0),
            new DateTime(2026, 12, 18, 18, 0, 0)
        );
        Assert.NotNull(dtRangePanel.Content);
        Assert.Equal("2026-12-05 09:30:00 - 2026-12-18 18:00:00", dtRangePanel.GetFormattedText());

        // Month, Year, Quarter, and ISO Week formatting.
        NaiveDatePicker monthPicker = new(NaiveDatePickerType.Month)
        {
            SelectedDate = new DateOnly(2026, 4, 15),
        };
        Assert.Equal("2026-04", monthPicker.GetFormattedText());

        NaiveDatePicker yearPicker = new(NaiveDatePickerType.Year)
        {
            SelectedDate = new DateOnly(2026, 4, 15),
        };
        Assert.Equal("2026", yearPicker.GetFormattedText());

        NaiveDatePicker quarterPicker = new(NaiveDatePickerType.Quarter)
        {
            SelectedDate = new DateOnly(2026, 10, 1),
        };
        Assert.Equal("2026-Q4", quarterPicker.GetFormattedText());

        NaiveDatePicker weekPicker = new(NaiveDatePickerType.Week)
        {
            SelectedDate = new DateOnly(2026, 12, 9),
        };
        Assert.Equal("2026-W50", weekPicker.GetFormattedText());

        // DateRange normalizes reversed endpoints and applies range shortcuts.
        NaiveDatePicker rangePicker = new NaiveDatePicker(
            NaiveDatePickerType.DateRange
        ).SetShortcuts([
            NaiveDateShortcut.ForRange(
                "Week",
                new DateOnly(2026, 12, 1),
                new DateOnly(2026, 12, 7)
            ),
        ]);
        rangePicker.SelectedRange = (new DateTime(2026, 12, 18), new DateTime(2026, 12, 5));
        Assert.Equal(new DateTime(2026, 12, 5), rangePicker.SelectedRange?.Start);
        Assert.Equal("2026-12-05 - 2026-12-18", rangePicker.GetFormattedText());

        rangePicker.ApplyShortcut(rangePicker.Shortcuts[0]);
        Assert.Equal("2026-12-01 - 2026-12-07", rangePicker.GetFormattedText());

        // Inline Panel mode embeds the calendar directly and ignores popup Open().
        Window window = new();
        NaiveDatePicker panelPicker = new NaiveDatePicker(NaiveDatePickerType.Date).AsPanel();
        Assert.True(panelPicker.IsPanel);
        Assert.NotNull(panelPicker.Content);
        panelPicker.Open(window);
        Assert.False(panelPicker.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);

        // NaiveFormItem applies and clears NaiveDatePicker.Status on validation.
        NaiveDatePicker validated = new();
        NaiveFormItem formItem = new("Due Date", validated, required: true, validator: () =>
            validated.SelectedDate.HasValue ? null : "Required"
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, validated.Status);

        validated.SelectedDate = new DateOnly(2026, 12, 9);
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, validated.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTimePicker"/> formats times accurately and manages its selector overlay cleanly.
    /// </summary>
    [Fact]
    public void NaiveTimePicker_FormatsAndTogglesOverlay()
    {
        Window window = new();
        TimeOnly? observed = null;
        NaiveTimePicker picker = new();
        picker.SelectedTimeChanged += t => observed = t;

        picker.SelectedTime = new TimeOnly(14, 35, 9);
        Assert.Equal("14:35:09", picker.GetFormattedText());
        Assert.Equal(new TimeOnly(14, 35, 9), observed);

        picker.Open(window);
        Assert.True(picker.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);

        picker.Close();
        Assert.False(picker.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTimePicker"/> supports 12-hour AM/PM formatting, step intervals,
    /// explicit option lists, disabled-unit predicates, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveTimePicker_12HourStepsDisabledAndFormValidation()
    {
        NaiveTimePicker amPm = new NaiveTimePicker().SetUse12Hours();
        amPm.SelectedTime = new TimeOnly(14, 15, 0);
        Assert.Equal("02:15:00 PM", amPm.GetFormattedText());
        Assert.Equal(12, amPm.GetHourOptions().Count);
        Assert.Equal(12, amPm.GetHourOptions()[0]);

        NaiveTimePicker stepped = new NaiveTimePicker()
            .SetSteps(hourStep: 2, minuteStep: 15, secondStep: 30)
            .SetFormat("HH:mm");
        Assert.Equal(12, stepped.GetHourOptions().Count);
        Assert.Equal([0, 15, 30, 45], stepped.GetMinuteOptions());
        Assert.Equal([0, 30], stepped.GetSecondOptions());
        stepped.SelectedTime = new TimeOnly(9, 45, 0);
        Assert.Equal("09:45", stepped.GetFormattedText());

        stepped.Hours = [9, 12, 18];
        Assert.Equal([9, 12, 18], stepped.GetHourOptions());

        // NaiveFormItem applies and clears NaiveTimePicker.Status on validation.
        NaiveTimePicker validated = new NaiveTimePicker().SetDisabledTime(isHourDisabled: h =>
            h < 9 || h > 18
        );
        Assert.True(validated.IsHourDisabled!(8));
        Assert.False(validated.IsHourDisabled!(10));

        NaiveFormItem formItem = new("Meeting Time", validated, required: true, validator: () =>
            validated.SelectedTime.HasValue ? null : "Required"
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, validated.Status);

        validated.SelectedTime = new TimeOnly(10, 0, 0);
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, validated.Status);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveHeatmap"/> handles <see cref="DateOnly.MinValue"/> and <see cref="DateOnly.MaxValue"/>
    /// single-day ranges and near-minimum automatic start computation without throwing <see cref="ArgumentOutOfRangeException"/>.
    /// </summary>
    [Fact]
    public void NaiveHeatmap_ExtremeDateOnlyBounds_DoNotOverflow()
    {
        NaiveHeatmap maxHm = new NaiveHeatmap().SetDateRange(DateOnly.MaxValue, DateOnly.MaxValue);
        Assert.Equal(1, maxHm.CellCount);

        NaiveHeatmap minHm = new NaiveHeatmap().SetDateRange(DateOnly.MinValue, DateOnly.MinValue);
        Assert.Equal(1, minHm.CellCount);

        NaiveHeatmap nearMin = new NaiveHeatmap().SetData([
            new NaiveHeatmapDataPoint(new DateOnly(1, 2, 1), 3.0),
        ]);
        Assert.True(nearMin.CellCount >= 32);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDatePicker"/> calendar grid cell computation and month/range clamping stay safe
    /// at <c>0001-01</c> and <c>9999-12</c> without overflowing <see cref="DateOnly"/>.
    /// </summary>
    [Fact]
    public void NaiveDatePicker_ExtremeCalendarBounds_ClampSafelyWithoutOverflow()
    {
        // 0001-01-01 is a Monday: Sunday-first cell 0 falls before MinValue (null), cell 1 is 0001-01-01.
        Assert.Null(
            NaiveDatePickerPanel.TryComputeCalendarCellDate(1, 1, isWeekMode: false, cellIndex: 0)
        );
        Assert.Equal(
            DateOnly.MinValue,
            NaiveDatePickerPanel.TryComputeCalendarCellDate(1, 1, isWeekMode: false, cellIndex: 1)
        );

        // 9999-12-31 is a Friday: trailing slots after Dec 31 must return null instead of throwing.
        DateOnly? lastValid = null;
        int nullCount = 0;
        for (int i = 0; i < 42; i++)
        {
            DateOnly? d = NaiveDatePickerPanel.TryComputeCalendarCellDate(
                9999,
                12,
                isWeekMode: false,
                cellIndex: i
            );
            if (d.HasValue)
            {
                lastValid = d.Value;
            }
            else
            {
                nullCount++;
            }
        }

        Assert.Equal(DateOnly.MaxValue, lastValid);
        Assert.True(nullCount > 0);

        // Dual-month range view clamps 9999-12 left pane back to 9999-11 so right pane is 9999-12.
        Assert.Equal((9999, 11), NaiveDatePickerPanel.ClampViewYearMonth(9999, 12, true));
        Assert.Equal((9999, 12), NaiveDatePickerPanel.ClampViewYearMonth(9999, 12, false));

        // Stepping past Min/Max clamps cleanly.
        Assert.Equal((1, 1), NaiveDatePickerPanel.StepYearMonthClamped(1, 1, -12, false));
        Assert.Equal((9999, 11), NaiveDatePickerPanel.StepYearMonthClamped(9999, 11, 12, true));
        Assert.Equal((9999, 12), NaiveDatePickerPanel.StepYearMonthClamped(9999, 12, 1, false));
    }
}
