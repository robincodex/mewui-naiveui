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
        // DateTime formatting and synchronization with SelectedDate.
        NaiveDatePicker dtPicker = new(NaiveDatePickerType.DateTime);
        dtPicker.SelectedDateTime = new DateTime(2026, 12, 9, 14, 30, 5);
        Assert.Equal("2026-12-09 14:30:05", dtPicker.GetFormattedText());
        Assert.Equal(new DateOnly(2026, 12, 9), dtPicker.SelectedDate);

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
}
