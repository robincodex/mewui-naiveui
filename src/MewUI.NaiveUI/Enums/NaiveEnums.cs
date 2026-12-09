namespace MewUI.NaiveUI;

/// <summary>
/// Defines semantic button visual variants matching the NaiveUI design library.
/// </summary>
public enum NaiveButtonType
{
    /// <summary>
    /// Standard neutral outlined button.
    /// </summary>
    Default,

    /// <summary>
    /// Subtle low-emphasis tertiary button.
    /// </summary>
    Tertiary,

    /// <summary>
    /// Primary brand accent button.
    /// </summary>
    Primary,

    /// <summary>
    /// Informational blue semantic button.
    /// </summary>
    Info,

    /// <summary>
    /// Positive success semantic button.
    /// </summary>
    Success,

    /// <summary>
    /// Cautionary warning semantic button.
    /// </summary>
    Warning,

    /// <summary>
    /// Destructive or error semantic button.
    /// </summary>
    Error,
}

/// <summary>
/// Defines standard NaiveUI component size tiers.
/// </summary>
public enum NaiveSize
{
    /// <summary>
    /// Compact 22px control tier.
    /// </summary>
    Tiny,

    /// <summary>
    /// Small 28px control tier.
    /// </summary>
    Small,

    /// <summary>
    /// Default medium 34px control tier.
    /// </summary>
    Medium,

    /// <summary>
    /// Large 40px control tier.
    /// </summary>
    Large,
}

/// <summary>
/// Defines semantic feedback and status states shared across tags, alerts, inputs, progress indicators, and messages.
/// </summary>
public enum NaiveStatus
{
    /// <summary>
    /// Neutral default state without semantic emphasis.
    /// </summary>
    Default,

    /// <summary>
    /// Informational status.
    /// </summary>
    Info,

    /// <summary>
    /// Positive success status.
    /// </summary>
    Success,

    /// <summary>
    /// Warning or caution status.
    /// </summary>
    Warning,

    /// <summary>
    /// Error or failure status.
    /// </summary>
    Error,
}

/// <summary>
/// Defines horizontal title alignment for dividers and section headers.
/// </summary>
public enum NaiveTitlePlacement
{
    /// <summary>
    /// Aligns the title near the start edge.
    /// </summary>
    Left,

    /// <summary>
    /// Centers the title horizontally.
    /// </summary>
    Center,

    /// <summary>
    /// Aligns the title near the end edge.
    /// </summary>
    Right,
}

/// <summary>
/// Defines visual geometry modes for <c>NaiveProgress</c>.
/// </summary>
public enum NaiveProgressType
{
    /// <summary>
    /// Horizontal linear progress bar.
    /// </summary>
    Line,

    /// <summary>
    /// Circular ring progress indicator.
    /// </summary>
    Circle,
}

/// <summary>
/// Defines where percentage or status indicators appear relative to a linear progress bar.
/// </summary>
public enum NaiveProgressIndicatorPlacement
{
    /// <summary>
    /// Renders the indicator to the right of the progress track.
    /// </summary>
    Outside,

    /// <summary>
    /// Renders the indicator inside the filled progress bar segment.
    /// </summary>
    Inside,

    /// <summary>
    /// Hides the indicator text and icon completely.
    /// </summary>
    None,
}

/// <summary>
/// Defines visual hierarchy depths for NaiveUI typography elements.
/// </summary>
public enum NaiveTypographyDepth
{
    /// <summary>
    /// Highest-contrast primary heading and title text.
    /// </summary>
    Depth1,

    /// <summary>
    /// Standard body copy text.
    /// </summary>
    Depth2,

    /// <summary>
    /// Muted secondary or caption text.
    /// </summary>
    Depth3,
}

/// <summary>
/// Defines corner geometry for <c>NaiveAvatar</c>.
/// </summary>
public enum NaiveAvatarShape
{
    /// <summary>
    /// Rounded square avatar using NaiveUI standard corner radius.
    /// </summary>
    Rounded,

    /// <summary>
    /// Fully circular avatar.
    /// </summary>
    Circle,
}

/// <summary>
/// Defines presentation modes for <c>NaiveModal</c>.
/// </summary>
public enum NaiveModalMode
{
    /// <summary>
    /// Renders inside the owner window's <see cref="Aprillz.MewUI.Controls.OverlayLayer"/> with a translucent backdrop.
    /// </summary>
    Overlay,

    /// <summary>
    /// Opens a native OS modal dialog window via <see cref="Aprillz.MewUI.Window.ShowDialogAsync(Aprillz.MewUI.Window)"/>.
    /// </summary>
    DialogWindow,
}
