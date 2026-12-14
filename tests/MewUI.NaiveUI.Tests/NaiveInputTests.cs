using System.Globalization;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveInput"/>, <see cref="NaiveInputGroup"/>, and <see cref="NaiveInputNumber"/>
/// behaviors, constraints, formatting/parsing, and <see cref="NaiveForm"/> integration.
/// </summary>
public sealed class NaiveInputTests
{
    /// <summary>
    /// Ensures <see cref="NaiveInput"/> enforces <see cref="NaiveInput.MaxLength"/>, handles <see cref="NaiveInput.Clear"/>,
    /// supports Password/Textarea/Pair modes, joins inside <see cref="NaiveInputGroup"/>, and integrates with <see cref="NaiveForm"/>.
    /// </summary>
    [Fact]
    public void NaiveInput_ModesConstraintsClearGroupAndFormValidation()
    {
        string? observed = null;
        bool clearedFired = false;

        NaiveInput input = new NaiveInput("Username")
            .Clearable()
            .SetMaxLength(5)
            .ShowCounter()
            .SetPrefix(NaiveIconKind.User)
            .SetSuffix("@dev")
            .SetAllowInput(s => !s.Contains(' '));

        input.ValueChanged += v => observed = v;
        input.Cleared += () => clearedFired = true;

        // MaxLength truncates programmatic assignment cleanly.
        input.Value = "abcdefgh";
        Assert.Equal("abcde", input.Value);
        Assert.Equal("abcde", observed);

        input.Clear();
        Assert.Equal(string.Empty, input.Value);
        Assert.True(clearedFired);

        // Password and Textarea mode switching.
        NaiveInput pwd = new NaiveInput().AsPassword(NaivePasswordRevealMode.Click).SetValue("sec");
        Assert.Equal(NaiveInputType.Password, pwd.InputType);
        Assert.Equal(NaivePasswordRevealMode.Click, pwd.ShowPasswordOn);
        Assert.Equal("sec", pwd.Value);

        NaiveInput area = new NaiveInput().AsTextarea(rows: 4).SetMaxLength(100).ShowCounter();
        Assert.Equal(NaiveInputType.Textarea, area.InputType);
        Assert.Equal(4, area.Rows);

        // Pair mode stores both halves and clears both.
        NaiveInput pair = new NaiveInput().AsPair("→", "Min", "Max").Clearable();
        pair.PairValue = ("10", "20");
        Assert.Equal(("10", "20"), pair.PairValue);
        pair.Clear();
        Assert.Equal((string.Empty, string.Empty), pair.PairValue);

        // InputGroup joins label, input, and button seamlessly.
        NaiveInputGroup group = new NaiveInputGroup()
            .Size(NaiveSize.Small)
            .Add(new NaiveInputGroupLabel("https://"))
            .Add(new NaiveInput("domain"))
            .Add(new NaiveButton("Go").Type(NaiveButtonType.Primary));
        Assert.Equal(NaiveSize.Small, group.GroupSize);

        // NaiveFormItem wires validation status onto NaiveInput.
        NaiveInput formInput = new("Email");
        NaiveFormItem item = new("Email", formInput, required: true, validator: () =>
            formInput.Value.Contains('@') ? null : "Invalid email"
        );
        NaiveForm form = new NaiveForm().AddItem(item);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, formInput.Status);

        formInput.Value = "a@b.com";
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, formInput.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveInputNumber"/> enforces Min/Max clamping, Step, Precision, custom Format/Parse,
    /// Validator checks, nullable Clear, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveInputNumber_SteppingBoundsPrecisionFormatParseValidatorAndFormValidation()
    {
        decimal? observed = null;
        NaiveInputNumber num = new NaiveInputNumber(10m)
            .SetRange(0m, 20m)
            .SetStep(2.5m)
            .SetPrecision(2)
            .SetButtonPlacement(NaiveInputNumberButtonPlacement.Both)
            .Clearable();
        num.ValueChanged += v => observed = v;

        Assert.Equal("10.00", num.GetFormattedText());

        num.Increment();
        Assert.Equal(12.50m, num.Value);
        Assert.Equal(12.50m, observed);

        num.Decrement();
        Assert.Equal(10.00m, num.Value);

        // Clamping to Max and Min.
        num.Value = 999m;
        Assert.Equal(20.00m, num.Value);
        num.Value = -50m;
        Assert.Equal(0.00m, num.Value);

        // Clearable resets to null.
        num.Clear();
        Assert.Null(num.Value);
        Assert.Equal(string.Empty, num.GetFormattedText());

        // Custom Format & Parse.
        NaiveInputNumber currency = new NaiveInputNumber(1234.5m).SetFormatAndParse(
            v => v.HasValue ? $"$ {v.Value.ToString("N2", CultureInfo.InvariantCulture)}" : "",
            raw =>
                decimal.TryParse(
                    raw.Replace("$", "").Replace(",", "").Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal d
                )
                    ? d
                    : null
        );
        Assert.Equal("$ 1,234.50", currency.GetFormattedText());

        // Custom Validator blocks invalid steps.
        NaiveInputNumber evenOnly = new NaiveInputNumber(4m)
            .SetStep(1m)
            .SetValidator(v => v % 2m == 0m);
        evenOnly.Increment(); // 5 fails validator -> value stays 4
        Assert.Equal(4m, evenOnly.Value);
        evenOnly.SetStep(2m).Increment(); // 6 passes validator
        Assert.Equal(6m, evenOnly.Value);

        // NaiveFormItem wires validation status onto NaiveInputNumber.
        NaiveInputNumber qty = new NaiveInputNumber().SetRange(1m, 10m);
        NaiveFormItem formItem = new("Quantity", qty, required: true, validator: () =>
            qty.Value.HasValue ? null : "Required"
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, qty.Status);

        qty.Value = 3m;
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, qty.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveGroupElevationStackPanel"/> elevates validation-flagged members above
    /// resting siblings while preserving linear order at baseline and wiring into both group controls.
    /// </summary>
    [Fact]
    public void NaiveGroupElevationStackPanel_OrdersStatusAndInteractiveChildrenAboveSiblings()
    {
        NaiveInputGroupLabel prefix = new("https://");
        NaiveInput restingInput = new("domain");
        NaiveInputNumber restingNumber = new(1m);
        NaiveButton restingButton = new("Go");

        Assert.Equal(
            NaiveGroupElevationStackPanel.BaseTier,
            NaiveGroupElevationStackPanel.GetElevationTier(prefix)
        );
        Assert.Equal(
            NaiveGroupElevationStackPanel.BaseTier,
            NaiveGroupElevationStackPanel.GetElevationTier(restingInput)
        );
        Assert.Equal(
            NaiveGroupElevationStackPanel.BaseTier,
            NaiveGroupElevationStackPanel.GetElevationTier(restingNumber)
        );
        Assert.Equal(
            NaiveGroupElevationStackPanel.BaseTier,
            NaiveGroupElevationStackPanel.GetElevationTier(restingButton)
        );

        // Disabled controls never elevate even when carrying an error status.
        NaiveInput disabledErrorInput = new NaiveInput("disabled")
            .SetStatus(NaiveStatus.Error)
            .Disabled();
        Assert.Equal(
            NaiveGroupElevationStackPanel.BaseTier,
            NaiveGroupElevationStackPanel.GetElevationTier(disabledErrorInput)
        );

        // Enabled Error/Warning controls elevate to StatusTier above resting siblings.
        NaiveInput errorInput = new NaiveInput("error").SetStatus(NaiveStatus.Error);
        NaiveInputNumber warningNumber = new NaiveInputNumber(2m).SetStatus(NaiveStatus.Warning);
        Assert.Equal(
            NaiveGroupElevationStackPanel.StatusTier,
            NaiveGroupElevationStackPanel.GetElevationTier(errorInput)
        );
        Assert.Equal(
            NaiveGroupElevationStackPanel.StatusTier,
            NaiveGroupElevationStackPanel.GetElevationTier(warningNumber)
        );

        NaiveInputGroupLabel suffix = new(".com");
        Assert.Equal(
            [0, 1, 2],
            NaiveGroupElevationStackPanel.ComputeRenderOrder([prefix, restingInput, suffix])
        );
        Assert.Equal(
            [0, 2, 1],
            NaiveGroupElevationStackPanel.ComputeRenderOrder([prefix, errorInput, suffix])
        );

        NaiveInputGroup inputGroup = new NaiveInputGroup().Add(prefix).Add(errorInput).Add(suffix);
        Assert.IsType<NaiveGroupElevationStackPanel>(inputGroup.Content);

        NaiveButtonGroup buttonGroup = new NaiveButtonGroup()
            .Add(new NaiveButton("Left"))
            .Add(new NaiveButton("Right"));
        Assert.IsType<NaiveGroupElevationStackPanel>(buttonGroup.Content);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveInputNumber"/> enforces precision-aligned <see cref="NaiveInputNumber.Min"/>/<see cref="NaiveInputNumber.Max"/>
    /// bounds without rounding past limits, raises <see cref="NaiveInputNumber.ValueChanged"/> when precision alters the value,
    /// and avoids <see cref="OverflowException"/> when stepping near decimal extremes or with huge step sizes.
    /// </summary>
    [Fact]
    public void NaiveInputNumber_PrecisionBoundsAndExtremeSteps_StayWithinRangeWithoutOverflow()
    {
        // Upper-bound rounding must stay <= Max (0.16m at precision 1 -> 0.1m, not 0.2m).
        decimal? lastNotified = null;
        NaiveInputNumber upper = new NaiveInputNumber(0.16m).SetRange(0m, 0.16m);
        upper.ValueChanged += v => lastNotified = v;
        upper.SetPrecision(1);
        Assert.Equal(0.1m, upper.Value);
        Assert.Equal(0.1m, lastNotified);

        // Lower-bound rounding must stay >= Min (0.04m at precision 1 with Min=0.04m -> 0.1m, not 0.0m).
        NaiveInputNumber lower = new NaiveInputNumber(0.04m).SetRange(0.04m, 0.16m).SetPrecision(1);
        Assert.Equal(0.1m, lower.Value);

        // Degenerate interval with no representable value at precision 1 falls back to strict [Min, Max].
        NaiveInputNumber narrow = new NaiveInputNumber(0.15m)
            .SetRange(0.12m, 0.18m)
            .SetPrecision(1);
        Assert.InRange(narrow.Value!.Value, 0.12m, 0.18m);

        // Stepping at decimal.MaxValue / decimal.MinValue must not throw OverflowException.
        NaiveInputNumber maxNum = new(decimal.MaxValue);
        maxNum.Increment();
        Assert.Equal(decimal.MaxValue, maxNum.Value);

        NaiveInputNumber minNum = new(decimal.MinValue);
        minNum.Decrement();
        Assert.Equal(decimal.MinValue, minNum.Value);

        // Huge step in both directions must clamp cleanly without overflow.
        NaiveInputNumber hugeStep = new NaiveInputNumber(10m)
            .SetRange(-50m, 50m)
            .SetStep(decimal.MaxValue);
        hugeStep.Increment();
        Assert.Equal(50m, hugeStep.Value);
        hugeStep.Decrement();
        Assert.Equal(-50m, hugeStep.Value);
    }
}
