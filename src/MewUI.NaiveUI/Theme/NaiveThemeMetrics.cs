using System.Runtime.InteropServices;
using Aprillz.MewUI;

namespace MewUI.NaiveUI;

/// <summary>
/// Holds structural metrics and typography sizing extracted from <c>NaiveUI-Design-Library-zh-CN.sketch</c>.
/// </summary>
/// <remarks>
/// Platform-appropriate CJK-capable sans-serif fonts are selected automatically when no custom font override is provided.
/// </remarks>
public sealed record NaiveThemeMetrics
{
    /// <summary>
    /// Gets the default NaiveUI structural metrics.
    /// </summary>
    public static NaiveThemeMetrics Default { get; } = new();

    /// <summary>
    /// Gets the standard NaiveUI control corner radius in DIPs.
    /// </summary>
    public double BorderRadius { get; init; } = 3.0;

    /// <summary>
    /// Gets the tag corner radius in DIPs.
    /// </summary>
    public double TagBorderRadius { get; init; } = 2.0;

    /// <summary>
    /// Gets the standard hairline border thickness in DIPs.
    /// </summary>
    public double BorderThickness { get; init; } = 1.0;

    /// <summary>
    /// Gets the default font family resolved for the current operating system.
    /// </summary>
    public string FontFamily { get; init; } = ResolveDefaultFontFamily();

    /// <summary>
    /// Gets the font size for <see cref="NaiveSize.Tiny"/> controls.
    /// </summary>
    public double FontSizeTiny { get; init; } = 12.0;

    /// <summary>
    /// Gets the font size for <see cref="NaiveSize.Small"/> controls.
    /// </summary>
    public double FontSizeSmall { get; init; } = 14.0;

    /// <summary>
    /// Gets the font size for <see cref="NaiveSize.Medium"/> controls.
    /// </summary>
    public double FontSizeMedium { get; init; } = 14.0;

    /// <summary>
    /// Gets the font size for <see cref="NaiveSize.Large"/> controls.
    /// </summary>
    public double FontSizeLarge { get; init; } = 15.0;

    /// <summary>
    /// Gets the height for <see cref="NaiveSize.Tiny"/> controls.
    /// </summary>
    public double HeightTiny { get; init; } = 22.0;

    /// <summary>
    /// Gets the height for <see cref="NaiveSize.Small"/> controls.
    /// </summary>
    public double HeightSmall { get; init; } = 28.0;

    /// <summary>
    /// Gets the height for <see cref="NaiveSize.Medium"/> controls.
    /// </summary>
    public double HeightMedium { get; init; } = 34.0;

    /// <summary>
    /// Gets the height for <see cref="NaiveSize.Large"/> controls.
    /// </summary>
    public double HeightLarge { get; init; } = 40.0;

    /// <summary>
    /// Gets the height for small tags.
    /// </summary>
    public double TagHeightSmall { get; init; } = 22.0;

    /// <summary>
    /// Gets the height for medium tags.
    /// </summary>
    public double TagHeightMedium { get; init; } = 28.0;

    /// <summary>
    /// Gets the height for large tags.
    /// </summary>
    public double TagHeightLarge { get; init; } = 34.0;

    /// <summary>
    /// Gets the default modal card width in DIPs.
    /// </summary>
    public double ModalWidth { get; init; } = 600.0;

    /// <summary>
    /// Gets the default confirmation dialog width in DIPs.
    /// </summary>
    public double DialogWidth { get; init; } = 446.0;

    /// <summary>
    /// Gets the standard single-line toast message height in DIPs.
    /// </summary>
    public double MessageHeight { get; init; } = 44.0;

    /// <summary>
    /// Gets the default circular progress diameter in DIPs.
    /// </summary>
    public double ProgressCircleDiameter { get; init; } = 120.0;

    /// <summary>
    /// Gets the default linear progress bar track thickness in DIPs.
    /// </summary>
    public double ProgressLineHeight { get; init; } = 8.0;

    /// <summary>
    /// Gets the standard divider thickness in DIPs.
    /// </summary>
    public double DividerThickness { get; init; } = 1.0;

    /// <summary>
    /// Returns a derived metrics record with the supplied <paramref name="overrides"/> applied.
    /// </summary>
    /// <param name="overrides">
    /// Optional theme overrides; when <c>null</c>, returns the current metrics unchanged.
    /// </param>
    /// <returns>
    /// A resolved <see cref="NaiveThemeMetrics"/> instance.
    /// </returns>
    public NaiveThemeMetrics WithOverrides(NaiveThemeOverrides? overrides)
    {
        if (overrides is null)
        {
            return this;
        }

        return this with
        {
            BorderRadius = overrides.BorderRadius ?? BorderRadius,
            FontFamily = !string.IsNullOrWhiteSpace(overrides.FontFamily)
                ? overrides.FontFamily
                : FontFamily,
            FontSizeMedium = overrides.FontSize ?? FontSizeMedium,
        };
    }

    /// <summary>
    /// Resolves the control height for a <see cref="NaiveSize"/> tier.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// Control height in DIPs.
    /// </returns>
    public double GetControlHeight(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => HeightTiny,
            NaiveSize.Small => HeightSmall,
            NaiveSize.Large => HeightLarge,
            _ => HeightMedium,
        };

    /// <summary>
    /// Resolves the font size for a <see cref="NaiveSize"/> tier.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// Font size in DIPs.
    /// </returns>
    public double GetFontSize(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => FontSizeTiny,
            NaiveSize.Small => FontSizeSmall,
            NaiveSize.Large => FontSizeLarge,
            _ => FontSizeMedium,
        };

    /// <summary>
    /// Resolves horizontal and vertical padding for buttons at a given <see cref="NaiveSize"/> tier.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// Recommended button padding.
    /// </returns>
    public Thickness GetButtonPadding(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => new Thickness(6, 0, 6, 0),
            NaiveSize.Small => new Thickness(10, 0, 10, 0),
            NaiveSize.Large => new Thickness(18, 0, 18, 0),
            _ => new Thickness(14, 0, 14, 0),
        };

    /// <summary>
    /// Resolves inner padding for single-line NaiveUI inputs (<see cref="Aprillz.MewUI.Controls.TextBox"/>,
    /// <see cref="Aprillz.MewUI.Controls.PasswordBox"/>, <see cref="Aprillz.MewUI.Controls.NumericUpDown"/>,
    /// and <see cref="Aprillz.MewUI.Controls.ComboBox"/>).
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <param name="isRound">
    /// When <c>true</c>, increases horizontal padding so the caret and text clear pill-rounded corner arcs.
    /// </param>
    /// <returns>
    /// Recommended single-line input padding.
    /// </returns>
    public Thickness GetInputPadding(NaiveSize size, bool isRound = false)
    {
        if (isRound)
        {
            return size switch
            {
                NaiveSize.Tiny => new Thickness(12, 2, 12, 2),
                NaiveSize.Small => new Thickness(15, 3, 15, 3),
                NaiveSize.Large => new Thickness(20, 5, 20, 5),
                _ => new Thickness(18, 4, 18, 4),
            };
        }

        return size switch
        {
            NaiveSize.Tiny => new Thickness(8, 2, 8, 2),
            NaiveSize.Small => new Thickness(10, 3, 10, 3),
            NaiveSize.Large => new Thickness(14, 5, 14, 5),
            _ => new Thickness(12, 4, 12, 4),
        };
    }

    /// <summary>
    /// Resolves inner padding for multi-line NaiveUI textarea inputs.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// Recommended multi-line input padding.
    /// </returns>
    public Thickness GetMultiLineInputPadding(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => new Thickness(8, 5, 8, 5),
            NaiveSize.Small => new Thickness(10, 6, 10, 6),
            NaiveSize.Large => new Thickness(14, 10, 14, 10),
            _ => new Thickness(12, 8, 12, 8),
        };

    /// <summary>
    /// Resolves the height of a <c>NaiveTag</c> for a given <see cref="NaiveSize"/> tier.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// Tag height in DIPs.
    /// </returns>
    public double GetTagHeight(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => TagHeightSmall,
            NaiveSize.Small => TagHeightSmall,
            NaiveSize.Large => TagHeightLarge,
            _ => TagHeightMedium,
        };

    /// <summary>
    /// Resolves the avatar square or circular diameter for a given <see cref="NaiveSize"/> tier.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// Avatar diameter in DIPs.
    /// </returns>
    public double GetAvatarDiameter(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => 24.0,
            NaiveSize.Small => 28.0,
            NaiveSize.Large => 40.0,
            _ => 34.0,
        };

    /// <summary>
    /// Converts these metrics into a <see cref="ThemeMetrics"/> instance compatible with <see cref="ThemeManager"/>.
    /// </summary>
    /// <returns>
    /// A populated MewUI <see cref="ThemeMetrics"/> record.
    /// </returns>
    public ThemeMetrics ToMewUIMetrics() =>
        ThemeMetrics.Default with
        {
            BaseControlHeight = HeightMedium,
            ControlCornerRadius = BorderRadius,
            ControlBorderThickness = BorderThickness,
            FontFamily = FontFamily,
            FontSize = FontSizeMedium,
            FontSizeSmall = FontSizeTiny,
            FontSizeMedium = FontSizeMedium,
            FontSizeLarge = 18.0,
            FontSizeExtraLarge = 22.0,
            ContainerPadding = new Thickness(16),
            ItemPadding = new Thickness(12, 6, 12, 6),
        };

    /// <summary>
    /// Selects a platform-appropriate UI font family with crisp Latin and CJK glyph coverage.
    /// </summary>
    /// <returns>
    /// A font family name suitable for the host operating system.
    /// </returns>
    private static string ResolveDefaultFontFamily()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return "Microsoft YaHei UI";
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return "PingFang SC";
        }

        return ThemeMetrics.SystemFontFamily;
    }
}
