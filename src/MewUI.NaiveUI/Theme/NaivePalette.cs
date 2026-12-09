using Aprillz.MewUI;

namespace MewUI.NaiveUI;

/// <summary>
/// Represents a color triplet for semantic tag surfaces.
/// </summary>
/// <param name="Background">
/// Background fill color of the tag.
/// </param>
/// <param name="Border">
/// Border stroke color of the tag.
/// </param>
/// <param name="Foreground">
/// Text and icon foreground color of the tag.
/// </param>
public readonly record struct NaiveTagColorSet(Color Background, Color Border, Color Foreground);

/// <summary>
/// Represents a color triplet for semantic alert banners.
/// </summary>
/// <param name="Background">
/// Background fill color of the alert container.
/// </param>
/// <param name="Border">
/// Border stroke color of the alert container.
/// </param>
/// <param name="Accent">
/// Accent color used for the leading status icon.
/// </param>
public readonly record struct NaiveAlertColorSet(Color Background, Color Border, Color Accent);

/// <summary>
/// Represents a two-stop color pair used by <c>NaiveGradientText</c>.
/// </summary>
/// <param name="Start">
/// Gradient start color.
/// </param>
/// <param name="End">
/// Gradient end color.
/// </param>
public readonly record struct NaiveGradientStops(Color Start, Color End);

/// <summary>
/// Immutable NaiveUI color palette extracted from <c>NaiveUI-Design-Library-zh-CN.sketch</c>.
/// </summary>
/// <remarks>
/// Provides complete Light and Dark color tokens covering brand semantics, elevation surfaces,
/// text hierarchy, borders, and component-specific color sets, with optional override derivation.
/// </remarks>
public sealed record NaivePalette
{
    /// <summary>
    /// Gets the standard NaiveUI Light mode palette.
    /// </summary>
    public static NaivePalette Light { get; } =
        new()
        {
            IsDark = false,
            Primary = Color.FromHex("#18A058"),
            PrimaryHover = Color.FromHex("#36AD6A"),
            PrimaryPressed = Color.FromHex("#0C7A43"),
            PrimaryText = Color.FromHex("#FFFFFF"),
            Info = Color.FromHex("#2080F0"),
            InfoHover = Color.FromHex("#4098FC"),
            InfoPressed = Color.FromHex("#1060C9"),
            InfoText = Color.FromHex("#FFFFFF"),
            Success = Color.FromHex("#18A058"),
            SuccessHover = Color.FromHex("#36AD6A"),
            SuccessPressed = Color.FromHex("#0C7A43"),
            SuccessText = Color.FromHex("#FFFFFF"),
            Warning = Color.FromHex("#F0A020"),
            WarningHover = Color.FromHex("#FCB040"),
            WarningPressed = Color.FromHex("#C97C10"),
            WarningText = Color.FromHex("#FFFFFF"),
            Error = Color.FromHex("#D03050"),
            ErrorHover = Color.FromHex("#DE576D"),
            ErrorPressed = Color.FromHex("#AB1F3F"),
            ErrorText = Color.FromHex("#FFFFFF"),
            BodyBackground = Color.FromHex("#FFFFFF"),
            CanvasBackground = Color.FromHex("#F5F6F7"),
            CardBackground = Color.FromHex("#FFFFFF"),
            ModalBackground = Color.FromHex("#FFFFFF"),
            PopoverBackground = Color.FromHex("#FFFFFF"),
            ActionBackground = Color.FromHex("#FAFAFC"),
            HoverBackground = Color.FromHex("#F3F3F5"),
            SelectedBackground = Color.FromHex("#F6F6F8"),
            InputBackground = Color.FromHex("#FFFFFF"),
            InputDisabledBackground = Color.FromHex("#FAFAFC"),
            MaskBackground = Color.FromArgb(102, 0, 0, 0),
            Text1 = Color.FromHex("#1F2225"),
            Text2 = Color.FromHex("#333639"),
            Text3 = Color.FromHex("#767C82"),
            TextDisabled = Color.FromHex("#C2C2C2"),
            Placeholder = Color.FromHex("#C2C2C2"),
            Border = Color.FromHex("#E0E0E6"),
            BorderHover = Color.FromHex("#36AD6A"),
            Divider = Color.FromHex("#EFEFF5"),
            SwitchOn = Color.FromHex("#18A058"),
            SwitchOff = Color.FromArgb(36, 0, 0, 0),
            SwitchThumb = Color.FromHex("#FFFFFF"),
            ProgressRail = Color.FromHex("#EBEDF0"),
            ShadowColor = Color.FromArgb(30, 0, 0, 0),
            AvatarBackground = Color.FromHex("#CCCCCC"),
            AvatarForeground = Color.FromHex("#FFFFFF"),
        };

    /// <summary>
    /// Gets the standard NaiveUI Dark mode palette.
    /// </summary>
    public static NaivePalette Dark { get; } =
        new()
        {
            IsDark = true,
            Primary = Color.FromHex("#63E2B7"),
            PrimaryHover = Color.FromHex("#7FE7C4"),
            PrimaryPressed = Color.FromHex("#5ACEA7"),
            PrimaryText = Color.FromHex("#000000"),
            Info = Color.FromHex("#70C0E8"),
            InfoHover = Color.FromHex("#8ACBEC"),
            InfoPressed = Color.FromHex("#66AFD3"),
            InfoText = Color.FromHex("#000000"),
            Success = Color.FromHex("#63E2B7"),
            SuccessHover = Color.FromHex("#7FE7C4"),
            SuccessPressed = Color.FromHex("#5ACEA7"),
            SuccessText = Color.FromHex("#000000"),
            Warning = Color.FromHex("#F2C97D"),
            WarningHover = Color.FromHex("#F5D599"),
            WarningPressed = Color.FromHex("#E6C260"),
            WarningText = Color.FromHex("#000000"),
            Error = Color.FromHex("#E88080"),
            ErrorHover = Color.FromHex("#E98B8B"),
            ErrorPressed = Color.FromHex("#E57272"),
            ErrorText = Color.FromHex("#000000"),
            BodyBackground = Color.FromHex("#101014"),
            CanvasBackground = Color.FromHex("#18181C"),
            CardBackground = Color.FromHex("#18181C"),
            ModalBackground = Color.FromHex("#2C2C32"),
            PopoverBackground = Color.FromHex("#48484E"),
            ActionBackground = Color.FromArgb(26, 255, 255, 255),
            HoverBackground = Color.FromArgb(23, 255, 255, 255),
            SelectedBackground = Color.FromArgb(23, 255, 255, 255),
            InputBackground = Color.FromArgb(26, 255, 255, 255),
            InputDisabledBackground = Color.FromArgb(15, 255, 255, 255),
            MaskBackground = Color.FromArgb(140, 0, 0, 0),
            Text1 = Color.FromArgb(230, 255, 255, 255),
            Text2 = Color.FromArgb(209, 255, 255, 255),
            Text3 = Color.FromArgb(133, 255, 255, 255),
            TextDisabled = Color.FromArgb(97, 255, 255, 255),
            Placeholder = Color.FromArgb(97, 255, 255, 255),
            Border = Color.FromArgb(61, 255, 255, 255),
            BorderHover = Color.FromHex("#7FE7C4"),
            Divider = Color.FromArgb(23, 255, 255, 255),
            SwitchOn = Color.FromHex("#2A947D"),
            SwitchOff = Color.FromArgb(51, 255, 255, 255),
            SwitchThumb = Color.FromHex("#FFFFFF"),
            ProgressRail = Color.FromArgb(31, 255, 255, 255),
            ShadowColor = Color.FromArgb(72, 0, 0, 0),
            AvatarBackground = Color.FromArgb(46, 255, 255, 255),
            AvatarForeground = Color.FromArgb(230, 255, 255, 255),
        };

    /// <summary>
    /// Gets a value indicating whether this palette targets Dark mode.
    /// </summary>
    public bool IsDark { get; init; }

    /// <summary>
    /// Gets the primary brand accent color.
    /// </summary>
    public Color Primary { get; init; }

    /// <summary>
    /// Gets the primary hover accent color.
    /// </summary>
    public Color PrimaryHover { get; init; }

    /// <summary>
    /// Gets the primary pressed accent color.
    /// </summary>
    public Color PrimaryPressed { get; init; }

    /// <summary>
    /// Gets the contrasting foreground color on top of <see cref="Primary"/>.
    /// </summary>
    public Color PrimaryText { get; init; }

    /// <summary>
    /// Gets the informational semantic color.
    /// </summary>
    public Color Info { get; init; }

    /// <summary>
    /// Gets the informational hover color.
    /// </summary>
    public Color InfoHover { get; init; }

    /// <summary>
    /// Gets the informational pressed color.
    /// </summary>
    public Color InfoPressed { get; init; }

    /// <summary>
    /// Gets the contrasting foreground color on top of <see cref="Info"/>.
    /// </summary>
    public Color InfoText { get; init; }

    /// <summary>
    /// Gets the success semantic color.
    /// </summary>
    public Color Success { get; init; }

    /// <summary>
    /// Gets the success hover color.
    /// </summary>
    public Color SuccessHover { get; init; }

    /// <summary>
    /// Gets the success pressed color.
    /// </summary>
    public Color SuccessPressed { get; init; }

    /// <summary>
    /// Gets the contrasting foreground color on top of <see cref="Success"/>.
    /// </summary>
    public Color SuccessText { get; init; }

    /// <summary>
    /// Gets the warning semantic color.
    /// </summary>
    public Color Warning { get; init; }

    /// <summary>
    /// Gets the warning hover color.
    /// </summary>
    public Color WarningHover { get; init; }

    /// <summary>
    /// Gets the warning pressed color.
    /// </summary>
    public Color WarningPressed { get; init; }

    /// <summary>
    /// Gets the contrasting foreground color on top of <see cref="Warning"/>.
    /// </summary>
    public Color WarningText { get; init; }

    /// <summary>
    /// Gets the error semantic color.
    /// </summary>
    public Color Error { get; init; }

    /// <summary>
    /// Gets the error hover color.
    /// </summary>
    public Color ErrorHover { get; init; }

    /// <summary>
    /// Gets the error pressed color.
    /// </summary>
    public Color ErrorPressed { get; init; }

    /// <summary>
    /// Gets the contrasting foreground color on top of <see cref="Error"/>.
    /// </summary>
    public Color ErrorText { get; init; }

    /// <summary>
    /// Gets the base window body surface color.
    /// </summary>
    public Color BodyBackground { get; init; }

    /// <summary>
    /// Gets the showcase or secondary canvas surface color.
    /// </summary>
    public Color CanvasBackground { get; init; }

    /// <summary>
    /// Gets the card container surface color.
    /// </summary>
    public Color CardBackground { get; init; }

    /// <summary>
    /// Gets the modal dialog surface color.
    /// </summary>
    public Color ModalBackground { get; init; }

    /// <summary>
    /// Gets the floating popover and toast message surface color.
    /// </summary>
    public Color PopoverBackground { get; init; }

    /// <summary>
    /// Gets the subtle action area background color (for example, card footer or default tag background).
    /// </summary>
    public Color ActionBackground { get; init; }

    /// <summary>
    /// Gets the subtle hover background color for interactive rows and quaternary buttons.
    /// </summary>
    public Color HoverBackground { get; init; }

    /// <summary>
    /// Gets the selected item background color.
    /// </summary>
    public Color SelectedBackground { get; init; }

    /// <summary>
    /// Gets the standard editable input background color.
    /// </summary>
    public Color InputBackground { get; init; }

    /// <summary>
    /// Gets the disabled input background color.
    /// </summary>
    public Color InputDisabledBackground { get; init; }

    /// <summary>
    /// Gets the translucent backdrop scrim color for modal overlays.
    /// </summary>
    public Color MaskBackground { get; init; }

    /// <summary>
    /// Gets the primary heading text color.
    /// </summary>
    public Color Text1 { get; init; }

    /// <summary>
    /// Gets the standard body text color.
    /// </summary>
    public Color Text2 { get; init; }

    /// <summary>
    /// Gets the secondary or muted caption text color.
    /// </summary>
    public Color Text3 { get; init; }

    /// <summary>
    /// Gets the disabled text color.
    /// </summary>
    public Color TextDisabled { get; init; }

    /// <summary>
    /// Gets the input placeholder text color.
    /// </summary>
    public Color Placeholder { get; init; }

    /// <summary>
    /// Gets the standard control border color.
    /// </summary>
    public Color Border { get; init; }

    /// <summary>
    /// Gets the hovered control border color.
    /// </summary>
    public Color BorderHover { get; init; }

    /// <summary>
    /// Gets the hairline divider color.
    /// </summary>
    public Color Divider { get; init; }

    /// <summary>
    /// Gets the active toggle switch rail color.
    /// </summary>
    public Color SwitchOn { get; init; }

    /// <summary>
    /// Gets the inactive toggle switch rail color.
    /// </summary>
    public Color SwitchOff { get; init; }

    /// <summary>
    /// Gets the toggle switch thumb fill color.
    /// </summary>
    public Color SwitchThumb { get; init; }

    /// <summary>
    /// Gets the unfilled progress track color.
    /// </summary>
    public Color ProgressRail { get; init; }

    /// <summary>
    /// Gets the drop shadow tint color for elevated overlays and hoverable cards.
    /// </summary>
    public Color ShadowColor { get; init; }

    /// <summary>
    /// Gets the default avatar background fill color.
    /// </summary>
    public Color AvatarBackground { get; init; }

    /// <summary>
    /// Gets the default avatar text and icon foreground color.
    /// </summary>
    public Color AvatarForeground { get; init; }

    /// <summary>
    /// Returns a derived palette with the supplied <paramref name="overrides"/> applied.
    /// </summary>
    /// <param name="overrides">
    /// Optional theme overrides; when <c>null</c>, returns the current palette unchanged.
    /// </param>
    /// <returns>
    /// A resolved <see cref="NaivePalette"/> reflecting any custom semantic colors.
    /// </returns>
    public NaivePalette WithOverrides(NaiveThemeOverrides? overrides)
    {
        if (overrides is null)
        {
            return this;
        }

        // Derive primary hover, pressed, and contrasting foreground tones when primary is customized.
        Color primary = overrides.PrimaryColor ?? Primary;
        Color primaryHover = overrides.PrimaryHoverColor
            ?? (
                overrides.PrimaryColor.HasValue
                    ? DeriveHover(overrides.PrimaryColor.Value, IsDark)
                    : PrimaryHover
            );
        Color primaryPressed = overrides.PrimaryPressedColor
            ?? (
                overrides.PrimaryColor.HasValue
                    ? DerivePressed(overrides.PrimaryColor.Value, IsDark)
                    : PrimaryPressed
            );
        Color primaryText = overrides.PrimaryColor.HasValue
            ? PickContrastingForeground(primary)
            : PrimaryText;

        // Derive secondary semantic colors when individually overridden.
        Color info = overrides.InfoColor ?? Info;
        Color infoHover = overrides.InfoColor.HasValue ? DeriveHover(info, IsDark) : InfoHover;
        Color infoPressed = overrides.InfoColor.HasValue
            ? DerivePressed(info, IsDark)
            : InfoPressed;
        Color infoText = overrides.InfoColor.HasValue ? PickContrastingForeground(info) : InfoText;

        Color success = overrides.SuccessColor ?? Success;
        Color successHover = overrides.SuccessColor.HasValue
            ? DeriveHover(success, IsDark)
            : SuccessHover;
        Color successPressed = overrides.SuccessColor.HasValue
            ? DerivePressed(success, IsDark)
            : SuccessPressed;
        Color successText = overrides.SuccessColor.HasValue
            ? PickContrastingForeground(success)
            : SuccessText;

        Color warning = overrides.WarningColor ?? Warning;
        Color warningHover = overrides.WarningColor.HasValue
            ? DeriveHover(warning, IsDark)
            : WarningHover;
        Color warningPressed = overrides.WarningColor.HasValue
            ? DerivePressed(warning, IsDark)
            : WarningPressed;
        Color warningText = overrides.WarningColor.HasValue
            ? PickContrastingForeground(warning)
            : WarningText;

        Color error = overrides.ErrorColor ?? Error;
        Color errorHover = overrides.ErrorColor.HasValue ? DeriveHover(error, IsDark) : ErrorHover;
        Color errorPressed = overrides.ErrorColor.HasValue
            ? DerivePressed(error, IsDark)
            : ErrorPressed;
        Color errorText = overrides.ErrorColor.HasValue
            ? PickContrastingForeground(error)
            : ErrorText;

        return this with
        {
            Primary = primary,
            PrimaryHover = primaryHover,
            PrimaryPressed = primaryPressed,
            PrimaryText = primaryText,
            BorderHover = primaryHover,
            SwitchOn = overrides.PrimaryColor.HasValue ? primary : SwitchOn,
            Info = info,
            InfoHover = infoHover,
            InfoPressed = infoPressed,
            InfoText = infoText,
            Success = success,
            SuccessHover = successHover,
            SuccessPressed = successPressed,
            SuccessText = successText,
            Warning = warning,
            WarningHover = warningHover,
            WarningPressed = warningPressed,
            WarningText = warningText,
            Error = error,
            ErrorHover = errorHover,
            ErrorPressed = errorPressed,
            ErrorText = errorText,
        };
    }

    /// <summary>
    /// Resolves the primary semantic color for a <see cref="NaiveStatus"/> value.
    /// </summary>
    /// <param name="status">
    /// The semantic status to resolve.
    /// </param>
    /// <returns>
    /// The matching semantic accent color.
    /// </returns>
    public Color GetSemanticColor(NaiveStatus status) =>
        status switch
        {
            NaiveStatus.Primary => Primary,
            NaiveStatus.Info => Info,
            NaiveStatus.Success => Success,
            NaiveStatus.Warning => Warning,
            NaiveStatus.Error => Error,
            _ => Primary,
        };

    /// <summary>
    /// Resolves the hover color for a <see cref="NaiveButtonType"/> value.
    /// </summary>
    /// <param name="type">
    /// The semantic button variant.
    /// </param>
    /// <returns>
    /// The matching hover color.
    /// </returns>
    public Color GetButtonColor(NaiveButtonType type) =>
        type switch
        {
            NaiveButtonType.Primary => Primary,
            NaiveButtonType.Info => Info,
            NaiveButtonType.Success => Success,
            NaiveButtonType.Warning => Warning,
            NaiveButtonType.Error => Error,
            NaiveButtonType.Tertiary => Text3,
            _ => Border,
        };

    /// <summary>
    /// Resolves the hover accent color for a <see cref="NaiveButtonType"/> value.
    /// </summary>
    /// <param name="type">
    /// The semantic button variant.
    /// </param>
    /// <returns>
    /// The matching hover accent color.
    /// </returns>
    public Color GetButtonHoverColor(NaiveButtonType type) =>
        type switch
        {
            NaiveButtonType.Primary => PrimaryHover,
            NaiveButtonType.Info => InfoHover,
            NaiveButtonType.Success => SuccessHover,
            NaiveButtonType.Warning => WarningHover,
            NaiveButtonType.Error => ErrorHover,
            _ => PrimaryHover,
        };

    /// <summary>
    /// Resolves the pressed accent color for a <see cref="NaiveButtonType"/> value.
    /// </summary>
    /// <param name="type">
    /// The semantic button variant.
    /// </param>
    /// <returns>
    /// The matching pressed accent color.
    /// </returns>
    public Color GetButtonPressedColor(NaiveButtonType type) =>
        type switch
        {
            NaiveButtonType.Primary => PrimaryPressed,
            NaiveButtonType.Info => InfoPressed,
            NaiveButtonType.Success => SuccessPressed,
            NaiveButtonType.Warning => WarningPressed,
            NaiveButtonType.Error => ErrorPressed,
            _ => PrimaryPressed,
        };

    /// <summary>
    /// Resolves the contrasting foreground color for a solid semantic button.
    /// </summary>
    /// <param name="type">
    /// The semantic button variant.
    /// </param>
    /// <returns>
    /// The contrasting foreground text color.
    /// </returns>
    public Color GetButtonForeground(NaiveButtonType type) =>
        type switch
        {
            NaiveButtonType.Primary => PrimaryText,
            NaiveButtonType.Info => InfoText,
            NaiveButtonType.Success => SuccessText,
            NaiveButtonType.Warning => WarningText,
            NaiveButtonType.Error => ErrorText,
            NaiveButtonType.Tertiary => Text3,
            _ => Text2,
        };

    /// <summary>
    /// Resolves the Sketch-calibrated background, border, and foreground colors for a tag.
    /// </summary>
    /// <param name="status">
    /// The semantic tag status.
    /// </param>
    /// <returns>
    /// A <see cref="NaiveTagColorSet"/> matching Light or Dark NaiveUI guidelines.
    /// </returns>
    public NaiveTagColorSet GetTagColors(NaiveStatus status)
    {
        if (status == NaiveStatus.Default)
        {
            return IsDark
                ? new NaiveTagColorSet(Color.FromArgb(20, 255, 255, 255), Border, Text2)
                : new NaiveTagColorSet(ActionBackground, Border, Text2);
        }

        Color accent = GetSemanticColor(status);
        if (IsDark)
        {
            return new NaiveTagColorSet(accent.WithAlpha(41), accent.WithAlpha(92), accent);
        }

        // Blend onto white for crisp pastel Light Mode surfaces matching Sketch tag fills.
        Color softFill = Color.FromHex("#FFFFFF").Lerp(accent, 0.10);
        Color softBorder = accent.WithAlpha(77);
        return new NaiveTagColorSet(softFill, softBorder, accent);
    }

    /// <summary>
    /// Resolves the Sketch-calibrated background, border, and icon accent colors for an alert banner.
    /// </summary>
    /// <param name="status">
    /// The semantic alert status.
    /// </param>
    /// <returns>
    /// A <see cref="NaiveAlertColorSet"/> matching Light or Dark NaiveUI guidelines.
    /// </returns>
    public NaiveAlertColorSet GetAlertColors(NaiveStatus status)
    {
        if (status == NaiveStatus.Default)
        {
            return IsDark
                ? new NaiveAlertColorSet(
                    Color.FromArgb(26, 255, 255, 255),
                    Color.FromArgb(43, 255, 255, 255),
                    Text2
                )
                : new NaiveAlertColorSet(ActionBackground, Divider, Text2);
        }

        Color accent = GetSemanticColor(status);
        if (IsDark)
        {
            return new NaiveAlertColorSet(accent.WithAlpha(51), accent.WithAlpha(89), accent);
        }

        Color softFill = Color.FromHex("#FFFFFF").Lerp(accent, 0.08);
        Color softBorder = Color.FromHex("#FFFFFF").Lerp(accent, 0.28);
        return new NaiveAlertColorSet(softFill, softBorder, accent);
    }

    /// <summary>
    /// Resolves the two-stop gradient colors for <c>NaiveGradientText</c>.
    /// </summary>
    /// <param name="status">
    /// The semantic gradient preset.
    /// </param>
    /// <returns>
    /// A <see cref="NaiveGradientStops"/> pair matching Sketch gradient text styles.
    /// </returns>
    public NaiveGradientStops GetGradientStops(NaiveStatus status)
    {
        Color accent = GetSemanticColor(status);
        if (IsDark)
        {
            Color deep = accent.Lerp(Color.FromHex("#101014"), 0.35);
            return new NaiveGradientStops(accent, deep);
        }

        Color bright = accent.Lerp(Color.FromHex("#FFFFFF"), 0.35);
        return new NaiveGradientStops(bright, accent);
    }

    /// <summary>
    /// Resolves the typography color corresponding to the requested hierarchy depth.
    /// </summary>
    /// <param name="depth">
    /// The typography depth level.
    /// </param>
    /// <returns>
    /// The matching text color.
    /// </returns>
    public Color GetTypographyColor(NaiveTypographyDepth depth) =>
        depth switch
        {
            NaiveTypographyDepth.Depth1 => Text1,
            NaiveTypographyDepth.Depth3 => Text3,
            _ => Text2,
        };

    /// <summary>
    /// Derives a lighter hover tint from a base semantic color.
    /// </summary>
    /// <param name="baseColor">
    /// Base semantic color.
    /// </param>
    /// <param name="isDark">
    /// Whether dark mode contrast adjustments apply.
    /// </param>
    /// <returns>
    /// Derived hover color.
    /// </returns>
    private static Color DeriveHover(Color baseColor, bool isDark) =>
        baseColor.Lerp(Color.FromHex("#FFFFFF"), isDark ? 0.18 : 0.15);

    /// <summary>
    /// Derives a darker pressed shade from a base semantic color.
    /// </summary>
    /// <param name="baseColor">
    /// Base semantic color.
    /// </param>
    /// <param name="isDark">
    /// Whether dark mode contrast adjustments apply.
    /// </param>
    /// <returns>
    /// Derived pressed color.
    /// </returns>
    private static Color DerivePressed(Color baseColor, bool isDark) =>
        baseColor.Lerp(Color.FromHex("#000000"), isDark ? 0.12 : 0.18);

    /// <summary>
    /// Picks black or white text to preserve legibility over an arbitrary solid background color.
    /// </summary>
    /// <param name="background">
    /// Solid background color.
    /// </param>
    /// <returns>
    /// Black for light backgrounds and white for dark backgrounds.
    /// </returns>
    private static Color PickContrastingForeground(Color background)
    {
        // Compute relative sRGB luminance approximation (ITU-R BT.601).
        double luminance =
            (0.299 * background.R + 0.587 * background.G + 0.114 * background.B) / 255.0;
        return luminance > 0.62 ? Color.FromHex("#000000") : Color.FromHex("#FFFFFF");
    }
}
