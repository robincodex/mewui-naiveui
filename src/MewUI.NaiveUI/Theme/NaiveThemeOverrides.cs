using Aprillz.MewUI;

namespace MewUI.NaiveUI;

/// <summary>
/// Holds optional global theme token overrides analogous to NaiveUI's <c>GlobalThemeOverrides</c>.
/// </summary>
/// <remarks>
/// Any non-null property replaces the corresponding Light or Dark base token when resolving active palettes and metrics.
/// Hover and pressed variants for semantic colors are automatically derived when only the base color is overridden.
/// </remarks>
public sealed record NaiveThemeOverrides
{
    /// <summary>
    /// Gets or sets the override for the primary brand color.
    /// </summary>
    public Color? PrimaryColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the primary hover color.
    /// </summary>
    public Color? PrimaryHoverColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the primary pressed color.
    /// </summary>
    public Color? PrimaryPressedColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the informational semantic color.
    /// </summary>
    public Color? InfoColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the success semantic color.
    /// </summary>
    public Color? SuccessColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the warning semantic color.
    /// </summary>
    public Color? WarningColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the error semantic color.
    /// </summary>
    public Color? ErrorColor { get; init; }

    /// <summary>
    /// Gets or sets the override for the standard control corner radius in DIPs.
    /// </summary>
    public double? BorderRadius { get; init; }

    /// <summary>
    /// Gets or sets the override for the default UI font family name.
    /// </summary>
    public string? FontFamily { get; init; }

    /// <summary>
    /// Gets or sets the override for the base medium font size in DIPs.
    /// </summary>
    public double? FontSize { get; init; }
}
