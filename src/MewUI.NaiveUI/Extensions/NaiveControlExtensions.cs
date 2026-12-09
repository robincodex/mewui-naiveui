using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI;

/// <summary>
/// Provides NaiveUI fluent configuration extensions for built-in <see cref="Aprillz.MewUI"/> controls and windows.
/// </summary>
/// <remarks>
/// These helpers bind named styles from <see cref="NaiveTheme"/> and apply Sketch-calibrated heights,
/// font sizes, paddings, and corner radii without wrapping or replacing native MewUI controls.
/// </remarks>
public static class NaiveControlExtensions
{
    /// <summary>
    /// Attaches the NaiveUI <see cref="StyleSheet"/> and body surface color to a <see cref="Window"/>.
    /// </summary>
    /// <param name="window">
    /// Target window.
    /// </param>
    /// <returns>
    /// The same <paramref name="window"/> instance for fluent chaining.
    /// </returns>
    public static Window UseNaiveTheme(this Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        NaiveTheme.ApplyTo(window);
        return window;
    }

    /// <summary>
    /// Applies a NaiveUI semantic button variant style to a <see cref="Button"/>.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <param name="type">
    /// Desired NaiveUI semantic variant.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveType(this Button button, NaiveButtonType type)
    {
        ArgumentNullException.ThrowIfNull(button);

        button.StyleName = type switch
        {
            NaiveButtonType.Tertiary => NaiveStyleNames.ButtonTertiary,
            NaiveButtonType.Primary => NaiveStyleNames.ButtonPrimary,
            NaiveButtonType.Info => NaiveStyleNames.ButtonInfo,
            NaiveButtonType.Success => NaiveStyleNames.ButtonSuccess,
            NaiveButtonType.Warning => NaiveStyleNames.ButtonWarning,
            NaiveButtonType.Error => NaiveStyleNames.ButtonError,
            _ => NaiveStyleNames.ButtonDefault,
        };

        return button;
    }

    /// <summary>
    /// Styles a <see cref="Button"/> as a solid NaiveUI Primary button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaivePrimary(this Button button) =>
        button.NaiveType(NaiveButtonType.Primary);

    /// <summary>
    /// Styles a <see cref="Button"/> as a solid NaiveUI Info button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveInfo(this Button button) => button.NaiveType(NaiveButtonType.Info);

    /// <summary>
    /// Styles a <see cref="Button"/> as a solid NaiveUI Success button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveSuccess(this Button button) =>
        button.NaiveType(NaiveButtonType.Success);

    /// <summary>
    /// Styles a <see cref="Button"/> as a solid NaiveUI Warning button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveWarning(this Button button) =>
        button.NaiveType(NaiveButtonType.Warning);

    /// <summary>
    /// Styles a <see cref="Button"/> as a solid NaiveUI Error button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveError(this Button button) => button.NaiveType(NaiveButtonType.Error);

    /// <summary>
    /// Styles a <see cref="Button"/> as a subtle NaiveUI Tertiary button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveTertiary(this Button button) =>
        button.NaiveType(NaiveButtonType.Tertiary);

    /// <summary>
    /// Styles a <see cref="Button"/> as a transparent outlined NaiveUI Ghost button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <param name="type">
    /// Semantic accent color for the ghost outline and label.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveGhost(
        this Button button,
        NaiveButtonType type = NaiveButtonType.Primary
    )
    {
        ArgumentNullException.ThrowIfNull(button);

        button.StyleName = type switch
        {
            NaiveButtonType.Info => NaiveStyleNames.ButtonInfoGhost,
            NaiveButtonType.Success => NaiveStyleNames.ButtonSuccessGhost,
            NaiveButtonType.Warning => NaiveStyleNames.ButtonWarningGhost,
            NaiveButtonType.Error => NaiveStyleNames.ButtonErrorGhost,
            NaiveButtonType.Default => NaiveStyleNames.ButtonDefault,
            NaiveButtonType.Tertiary => NaiveStyleNames.ButtonTertiary,
            _ => NaiveStyleNames.ButtonPrimaryGhost,
        };

        return button;
    }

    /// <summary>
    /// Styles a <see cref="Button"/> as a borderless NaiveUI Quaternary button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveQuaternary(this Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.StyleName = NaiveStyleNames.ButtonQuaternary;
        return button;
    }

    /// <summary>
    /// Styles a <see cref="Button"/> as an inline NaiveUI Text button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveText(this Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.StyleName = NaiveStyleNames.ButtonText;
        return button;
    }

    /// <summary>
    /// Applies NaiveUI Sketch-calibrated height, padding, and font size to a <see cref="Button"/>.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveSize(this Button button, NaiveSize size)
    {
        ArgumentNullException.ThrowIfNull(button);

        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        button.MinHeight = metrics.GetControlHeight(size);
        button.FontSize = metrics.GetFontSize(size);
        button.Padding = metrics.GetButtonPadding(size);
        return button;
    }

    /// <summary>
    /// Rounds a <see cref="Button"/> into a pill shape based on its configured size tier.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <param name="size">
    /// Size tier used to calculate half-height pill radius.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveRound(
        this Button button,
        NaiveSize size = MewUI.NaiveUI.NaiveSize.Medium
    )
    {
        ArgumentNullException.ThrowIfNull(button);
        button.CornerRadius = NaiveTheme.Metrics.GetControlHeight(size) / 2.0;
        return button;
    }

    /// <summary>
    /// Formats a <see cref="Button"/> as an equal-width circular icon button.
    /// </summary>
    /// <param name="button">
    /// Target button.
    /// </param>
    /// <param name="size">
    /// Size tier determining circle diameter.
    /// </param>
    /// <returns>
    /// The same <paramref name="button"/> instance for fluent chaining.
    /// </returns>
    public static Button NaiveCircle(
        this Button button,
        NaiveSize size = MewUI.NaiveUI.NaiveSize.Medium
    )
    {
        ArgumentNullException.ThrowIfNull(button);

        double diameter = NaiveTheme.Metrics.GetControlHeight(size);
        button.Width = diameter;
        button.Height = diameter;
        button.MinHeight = diameter;
        button.Padding = new Thickness(0);
        button.CornerRadius = diameter / 2.0;
        return button;
    }

    /// <summary>
    /// Applies NaiveUI height and font sizing to a <see cref="TextBox"/>.
    /// </summary>
    /// <param name="textBox">
    /// Target text box.
    /// </param>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The same <paramref name="textBox"/> instance for fluent chaining.
    /// </returns>
    public static TextBox NaiveSize(this TextBox textBox, NaiveSize size)
    {
        ArgumentNullException.ThrowIfNull(textBox);
        ApplyInputMetrics(textBox, size);
        return textBox;
    }

    /// <summary>
    /// Applies NaiveUI pill rounding to a <see cref="TextBox"/>.
    /// </summary>
    /// <param name="textBox">
    /// Target text box.
    /// </param>
    /// <param name="size">
    /// Size tier used to compute the pill corner radius.
    /// </param>
    /// <returns>
    /// The same <paramref name="textBox"/> instance for fluent chaining.
    /// </returns>
    public static TextBox NaiveRound(
        this TextBox textBox,
        NaiveSize size = MewUI.NaiveUI.NaiveSize.Medium
    )
    {
        ArgumentNullException.ThrowIfNull(textBox);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        textBox.CornerRadius = metrics.GetControlHeight(size) / 2.0;
        textBox.Padding = metrics.GetInputPadding(size, isRound: true);
        return textBox;
    }

    /// <summary>
    /// Applies NaiveUI validation status styling (default, warning, or error) to a <see cref="TextBox"/>.
    /// </summary>
    /// <param name="textBox">
    /// Target text box.
    /// </param>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The same <paramref name="textBox"/> instance for fluent chaining.
    /// </returns>
    public static TextBox NaiveStatus(this TextBox textBox, NaiveStatus status)
    {
        ArgumentNullException.ThrowIfNull(textBox);
        ApplyValidationStatus(textBox, status);
        return textBox;
    }

    /// <summary>
    /// Applies NaiveUI height and font sizing to a <see cref="PasswordBox"/>.
    /// </summary>
    /// <param name="passwordBox">
    /// Target password box.
    /// </param>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The same <paramref name="passwordBox"/> instance for fluent chaining.
    /// </returns>
    public static PasswordBox NaiveSize(this PasswordBox passwordBox, NaiveSize size)
    {
        ArgumentNullException.ThrowIfNull(passwordBox);
        ApplyInputMetrics(passwordBox, size);
        return passwordBox;
    }

    /// <summary>
    /// Applies NaiveUI validation status styling to a <see cref="PasswordBox"/>.
    /// </summary>
    /// <param name="passwordBox">
    /// Target password box.
    /// </param>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The same <paramref name="passwordBox"/> instance for fluent chaining.
    /// </returns>
    public static PasswordBox NaiveStatus(this PasswordBox passwordBox, NaiveStatus status)
    {
        ArgumentNullException.ThrowIfNull(passwordBox);
        ApplyValidationStatus(passwordBox, status);
        return passwordBox;
    }

    /// <summary>
    /// Applies NaiveUI height and font sizing to a <see cref="NumericUpDown"/>.
    /// </summary>
    /// <param name="numeric">
    /// Target numeric input control.
    /// </param>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The same <paramref name="numeric"/> instance for fluent chaining.
    /// </returns>
    public static NumericUpDown NaiveSize(this NumericUpDown numeric, NaiveSize size)
    {
        ArgumentNullException.ThrowIfNull(numeric);
        ApplyInputMetrics(numeric, size);
        return numeric;
    }

    /// <summary>
    /// Applies NaiveUI validation status styling to a <see cref="NumericUpDown"/>.
    /// </summary>
    /// <param name="numeric">
    /// Target numeric input control.
    /// </param>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The same <paramref name="numeric"/> instance for fluent chaining.
    /// </returns>
    public static NumericUpDown NaiveStatus(this NumericUpDown numeric, NaiveStatus status)
    {
        ArgumentNullException.ThrowIfNull(numeric);
        ApplyValidationStatus(numeric, status);
        return numeric;
    }

    /// <summary>
    /// Applies NaiveUI height and font sizing to a <see cref="ComboBox"/>.
    /// </summary>
    /// <param name="comboBox">
    /// Target combo box.
    /// </param>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The same <paramref name="comboBox"/> instance for fluent chaining.
    /// </returns>
    public static ComboBox NaiveSize(this ComboBox comboBox, NaiveSize size)
    {
        ArgumentNullException.ThrowIfNull(comboBox);
        ApplyInputMetrics(comboBox, size);
        return comboBox;
    }

    /// <summary>
    /// Applies NaiveUI validation status styling to a <see cref="ComboBox"/>.
    /// </summary>
    /// <param name="comboBox">
    /// Target combo box.
    /// </param>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The same <paramref name="comboBox"/> instance for fluent chaining.
    /// </returns>
    public static ComboBox NaiveStatus(this ComboBox comboBox, NaiveStatus status)
    {
        ArgumentNullException.ThrowIfNull(comboBox);
        ApplyValidationStatus(comboBox, status);
        return comboBox;
    }

    /// <summary>
    /// Applies NaiveUI font sizing to a <see cref="MultiLineTextBox"/>.
    /// </summary>
    /// <param name="textArea">
    /// Target multi-line text box.
    /// </param>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The same <paramref name="textArea"/> instance for fluent chaining.
    /// </returns>
    public static MultiLineTextBox NaiveSize(this MultiLineTextBox textArea, NaiveSize size)
    {
        ArgumentNullException.ThrowIfNull(textArea);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        textArea.FontSize = metrics.GetFontSize(size);
        textArea.Padding = metrics.GetMultiLineInputPadding(size);
        return textArea;
    }

    /// <summary>
    /// Applies NaiveUI validation status styling to a <see cref="MultiLineTextBox"/>.
    /// </summary>
    /// <param name="textArea">
    /// Target multi-line text box.
    /// </param>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The same <paramref name="textArea"/> instance for fluent chaining.
    /// </returns>
    public static MultiLineTextBox NaiveStatus(this MultiLineTextBox textArea, NaiveStatus status)
    {
        ArgumentNullException.ThrowIfNull(textArea);
        ApplyValidationStatus(textArea, status);
        return textArea;
    }

    /// <summary>
    /// Applies NaiveUI single-line input height and font sizing to a control.
    /// </summary>
    /// <param name="control">
    /// Target control.
    /// </param>
    /// <param name="size">
    /// Size tier.
    /// </param>
    private static void ApplyInputMetrics(Control control, NaiveSize size)
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double height = metrics.GetControlHeight(size);
        bool isRound = control.CornerRadius >= height * 0.4;
        control.MinHeight = height;
        control.FontSize = metrics.GetFontSize(size);
        control.Padding = metrics.GetInputPadding(size, isRound);
    }

    /// <summary>
    /// Applies warning or error style names to a control, clearing them for other status values.
    /// </summary>
    /// <param name="control">
    /// Target control.
    /// </param>
    /// <param name="status">
    /// Semantic validation status.
    /// </param>
    private static void ApplyValidationStatus(Control control, NaiveStatus status)
    {
        control.StyleName = status switch
        {
            MewUI.NaiveUI.NaiveStatus.Warning => NaiveStyleNames.InputWarning,
            MewUI.NaiveUI.NaiveStatus.Error => NaiveStyleNames.InputError,
            _ => null,
        };
    }
}
