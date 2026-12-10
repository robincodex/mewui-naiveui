using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveSlider"/> single and range values, stepping, mark snapping, orientation/reverse math,
/// headless measurement, keyboard/drag interactions, tooltip overlays, stylesheet registration, and form validation.
/// </summary>
public sealed class NaiveSliderTests
{
    /// <summary>
    /// Ensures single-thumb clamping, fractional step precision, bounds updates, and <see cref="NaiveSlider.ValueChanged"/> notifications work accurately.
    /// </summary>
    [Fact]
    public void SingleMode_ClampingStepPrecisionAndEvents()
    {
        List<double> changes = [];
        NaiveSlider slider = new NaiveSlider(25.0).SetStep(0.1);
        slider.ValueChanged += v => changes.Add(v);

        Assert.Equal(25.0, slider.Value);
        Assert.False(slider.IsRange);

        // Decimal step quantization eliminates IEEE-754 noise (0.30000000000000004 -> 0.3).
        slider.Value = 0.1 + 0.2;
        Assert.Equal(0.3, slider.Value);
        Assert.Equal("0.3", slider.FormatValue(slider.Value));

        // Clamps above maximum and below minimum.
        slider.Value = 150.0;
        Assert.Equal(100.0, slider.Value);

        slider.Value = -25.0;
        Assert.Equal(0.0, slider.Value);

        // Redundant same-value assignment does not re-fire ValueChanged.
        int countBefore = changes.Count;
        slider.Value = 0.0;
        Assert.Equal(countBefore, changes.Count);

        // SetBounds re-clamps existing value cleanly.
        slider.SetBounds(10.0, 50.0);
        Assert.Equal(10.0, slider.Minimum);
        Assert.Equal(50.0, slider.Maximum);
        Assert.Equal(10.0, slider.Value);

        // Non-positive steps coerce to 1.
        slider.Step = 0.0;
        Assert.Equal(1.0, slider.Step);
    }

    /// <summary>
    /// Ensures dual-thumb range mode preserves <c>RangeStart &lt;= RangeEnd</c>, quantizes bounds, and fires <see cref="NaiveSlider.RangeValueChanged"/>.
    /// </summary>
    [Fact]
    public void RangeMode_OrderingQuantizationAndEvents()
    {
        (double Start, double End)? observed = null;
        NaiveSlider slider = new NaiveSlider((70.0, 20.0)).SetStep(5.0);
        slider.RangeValueChanged += (s, e) => observed = (s, e);

        Assert.True(slider.IsRange);
        Assert.Equal((20.0, 70.0), slider.RangeValue);

        // Reversed assignment normalizes cleanly and snaps to step 5.
        slider.RangeValue = (82.0, 14.0);
        Assert.Equal(15.0, slider.RangeStart);
        Assert.Equal(80.0, slider.RangeEnd);
        Assert.Equal((15.0, 80.0), observed);

        // Pushing RangeStart past RangeEnd swaps cleanly while keeping invariant.
        slider.RangeStart = 95.0;
        Assert.Equal(80.0, slider.RangeStart);
        Assert.Equal(95.0, slider.RangeEnd);
    }

    /// <summary>
    /// Ensures <see cref="NaiveSlider.StepToMarks"/> snaps exclusively to valid mark keys within bounds.
    /// </summary>
    [Fact]
    public void MarksAndStepToMarks_SnapsOnlyToValidMarks()
    {
        Dictionary<double, string> marks = new()
        {
            [0.0] = "0°C",
            [20.0] = "20°C",
            [37.0] = "37°C",
            [100.0] = "100°C",
            [150.0] = "Out of bounds",
        };

        NaiveSlider slider = new NaiveSlider(25.0).SetMarks(marks).SnapToMarks();

        // 25 is closer to 20 than 37.
        Assert.Equal(20.0, slider.Value);

        slider.Value = 32.0;
        Assert.Equal(37.0, slider.Value);

        slider.Value = 99.0;
        Assert.Equal(100.0, slider.Value);
    }

    /// <summary>
    /// Ensures horizontal, vertical, and reversed coordinate mappings and headless measurements behave consistently.
    /// </summary>
    [Fact]
    public void OrientationReverseGeometryAndHeadlessMeasurement()
    {
        Dictionary<double, string> marks = new()
        {
            [0.0] = "0%",
            [50.0] = "50%",
            [100.0] = "100%",
        };

        // Horizontal without marks vs with marks.
        NaiveSlider horizPlain = new(50.0);
        horizPlain.Measure(new Size(300.0, double.PositiveInfinity));
        Assert.True(horizPlain.DesiredSize.Width >= 200.0);
        Assert.True(horizPlain.DesiredSize.Height >= 22.0);

        NaiveSlider horizMarked = new NaiveSlider(50.0).SetMarks(marks);
        horizMarked.Measure(new Size(300.0, double.PositiveInfinity));
        Assert.True(horizMarked.DesiredSize.Height > horizPlain.DesiredSize.Height);

        // Vertical without marks vs with marks.
        NaiveSlider vertPlain = new NaiveSlider(50.0).Vertical();
        vertPlain.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.True(vertPlain.DesiredSize.Height >= 150.0);

        NaiveSlider vertMarked = new NaiveSlider(50.0).Vertical().SetMarks(marks);
        vertMarked.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.True(vertMarked.DesiredSize.Width > vertPlain.DesiredSize.Width);

        // Ratio mapping with and without reverse.
        NaiveSlider normal = new(25.0);
        Assert.Equal(0.25, normal.ValueToRatio(25.0), precision: 4);

        normal.Reverse(true);
        Assert.Equal(0.75, normal.ValueToRatio(25.0), precision: 4);

        // PointToValue round-trips accurately after Arrange in horizontal and vertical modes.
        normal.Reverse(false);
        normal.Arrange(new Rect(0, 0, 224.0, 24.0));
        Point center50 = normal.GetLocalHandleCenter(0);
        Assert.Equal(50.0, normal.PointToValue(new Point(112.0, center50.Y)));

        normal.Reverse(true);
        Assert.Equal(0.0, normal.PointToValue(new Point(224.0, center50.Y)));
        Assert.Equal(100.0, normal.PointToValue(new Point(0.0, center50.Y)));

        vertPlain.Arrange(new Rect(0, 0, 24.0, 224.0));
        Assert.Equal(100.0, vertPlain.PointToValue(new Point(12.0, 0.0)));
        Assert.Equal(0.0, vertPlain.PointToValue(new Point(12.0, 224.0)));

        vertPlain.Reverse(true);
        Assert.Equal(0.0, vertPlain.PointToValue(new Point(12.0, 0.0)));
        Assert.Equal(100.0, vertPlain.PointToValue(new Point(12.0, 224.0)));
    }

    /// <summary>
    /// Ensures tooltip visibility rules, formatting, orientation-based default placement, and <see cref="OverlayLayer"/> mounting work cleanly.
    /// </summary>
    [Fact]
    public void TooltipVisibilityPlacementFormattingAndOverlayLifecycle()
    {
        Window window = new();
        NaiveSlider slider = new NaiveSlider(42.0).SetFormatTooltip(v => $"{v:0}°C");

        Assert.Equal("42°C", slider.FormatValue(42.0));
        Assert.Equal(NaiveSliderTooltipPlacement.Top, slider.ResolveTooltipPlacement());

        slider.Vertical(true);
        Assert.Equal(NaiveSliderTooltipPlacement.Right, slider.ResolveTooltipPlacement());

        slider.SetTooltipPlacement(NaiveSliderTooltipPlacement.Left);
        Assert.Equal(NaiveSliderTooltipPlacement.Left, slider.ResolveTooltipPlacement());

        // Default ShowTooltip (null) does not mount while idle/unhovered.
        slider.SyncTooltipOverlay(window);
        Assert.False(slider.IsTooltipOverlayMounted);

        // AlwaysShowTooltip mounts cleanly into OverlayLayer.
        slider.AlwaysShowTooltip(true);
        slider.SyncTooltipOverlay(window);
        Assert.True(slider.IsTooltipOverlayMounted);

        // TooltipEnabled = false unmounts overlay.
        slider.Tooltip(false);
        slider.SyncTooltipOverlay(window);
        Assert.False(slider.IsTooltipOverlayMounted);

        // ShowTooltip = false suppresses even when TooltipEnabled = true.
        slider.Tooltip(true).AlwaysShowTooltip(false);
        slider.SyncTooltipOverlay(window);
        Assert.False(slider.IsTooltipOverlayMounted);
    }

    /// <summary>
    /// Ensures keyboard navigation (arrows, PageUp/PageDown, Home/End, reverse, marks, and disabled/keyboard-off guards) works accurately.
    /// </summary>
    [Fact]
    public void KeyboardNavigation_RespectsStepReverseMarksAndGuards()
    {
        TestableNaiveSlider slider = new(50.0);
        slider.SetStep(5.0);

        slider.SendKey(Key.Right);
        Assert.Equal(55.0, slider.Value);

        slider.SendKey(Key.Left);
        Assert.Equal(50.0, slider.Value);

        slider.SendKey(Key.PageUp);
        Assert.Equal(100.0, slider.Value);

        slider.SendKey(Key.Home);
        Assert.Equal(0.0, slider.Value);

        slider.SendKey(Key.End);
        Assert.Equal(100.0, slider.Value);

        // Reversed slider flips Left/Right semantics.
        slider.Value = 50.0;
        slider.Reverse(true);
        slider.SendKey(Key.Right);
        Assert.Equal(45.0, slider.Value);
        slider.SendKey(Key.Left);
        Assert.Equal(50.0, slider.Value);

        // StepToMarks steps between defined mark keys.
        slider.Reverse(false);
        slider.SetMarks(
            new Dictionary<double, string>
            {
                [0.0] = "A",
                [25.0] = "B",
                [75.0] = "C",
                [100.0] = "D",
            }
        );
        slider.SnapToMarks(true);
        slider.Value = 25.0;
        slider.SendKey(Key.Right);
        Assert.Equal(75.0, slider.Value);
        slider.SendKey(Key.Left);
        Assert.Equal(25.0, slider.Value);

        // KeyboardEnabled = false ignores key input.
        slider.Keyboard(false);
        slider.SendKey(Key.Right);
        Assert.Equal(25.0, slider.Value);

        // Disabled slider ignores key input.
        slider.Keyboard(true).Disabled(true);
        slider.SendKey(Key.Right);
        Assert.Equal(25.0, slider.Value);
    }

    /// <summary>
    /// Ensures <see cref="NaiveFormItem"/> propagates validation status onto <see cref="NaiveSlider"/>
    /// and <see cref="NaiveTheme.CreateStyleSheet"/> registers built-in <see cref="Slider"/>.
    /// </summary>
    [Fact]
    public void FormValidationAndBuiltInSliderStylesheetIntegration()
    {
        NaiveSlider slider = new(10.0);
        NaiveFormItem item = new("Volume", slider, required: true, validator: () =>
            slider.Value >= 20.0 ? null : "Volume must be at least 20"
        );
        NaiveForm form = new NaiveForm().AddItem(item);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, slider.Status);

        slider.Value = 35.0;
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, slider.Status);

        StyleSheet sheet = NaiveTheme.CreateStyleSheet();
        Assert.NotNull(sheet.GetByType(typeof(Slider)));
    }

    /// <summary>
    /// Test helper subclass exposing protected keyboard handler for deterministic headless assertions.
    /// </summary>
    private sealed class TestableNaiveSlider : NaiveSlider
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TestableNaiveSlider"/> class.
        /// </summary>
        /// <param name="value">
        /// Initial value.
        /// </param>
        internal TestableNaiveSlider(double value)
            : base(value) { }

        /// <summary>
        /// Dispatches a synthetic key-down event directly into <see cref="NaiveSlider.OnKeyDown"/>.
        /// </summary>
        /// <param name="key">
        /// Key to simulate.
        /// </param>
        internal void SendKey(Key key) => OnKeyDown(new KeyEventArgs(key, 0, ModifierKeys.None));
    }
}
