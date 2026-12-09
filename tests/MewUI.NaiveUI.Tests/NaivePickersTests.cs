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
