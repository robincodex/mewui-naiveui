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

    /// <summary>
    /// Brand primary accent status tracking the active theme primary color.
    /// </summary>
    Primary,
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
/// Defines icon placement relative to label text in <c>NaiveButton</c>.
/// </summary>
public enum NaiveIconPlacement
{
    /// <summary>
    /// Places the icon or loading spinner to the left of the label text.
    /// </summary>
    Left,

    /// <summary>
    /// Places the icon or loading spinner to the right of the label text.
    /// </summary>
    Right,
}

/// <summary>
/// Defines divider segmentation modes between sections of a <c>NaiveCard</c>.
/// </summary>
public enum NaiveCardSegmentMode
{
    /// <summary>
    /// Renders no divider between sections.
    /// </summary>
    None,

    /// <summary>
    /// Renders a full-bleed edge-to-edge hairline divider spanning the entire card width.
    /// </summary>
    Hard,

    /// <summary>
    /// Renders a horizontally inset hairline divider aligned with the card's inner content padding.
    /// </summary>
    Soft,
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

    /// <summary>
    /// Open-bottom dashboard gauge arc progress indicator.
    /// </summary>
    Dashboard,

    /// <summary>
    /// Concentric multi-ring circular progress indicator.
    /// </summary>
    MultipleCircle,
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

/// <summary>
/// Defines visual presentation styles for <c>NaiveTabs</c>.
/// </summary>
public enum NaiveTabType
{
    /// <summary>
    /// Underline active indicator bar over a hairline divider.
    /// </summary>
    Line,

    /// <summary>
    /// Floating underline active indicator bar without a full-width baseline divider (mirrors NaiveUI <c>bar</c>).
    /// </summary>
    Bar,

    /// <summary>
    /// Rounded pill segment track inspired by NaiveUI segment tabs.
    /// </summary>
    Segment,

    /// <summary>
    /// Bordered card-like tab headers.
    /// </summary>
    Card,
}

/// <summary>
/// Defines the visual completion state of an individual step in <c>NaiveSteps</c>.
/// </summary>
public enum NaiveStepStatus
{
    /// <summary>
    /// Step has not yet started.
    /// </summary>
    Wait,

    /// <summary>
    /// Step is currently active and in progress.
    /// </summary>
    Process,

    /// <summary>
    /// Step has completed successfully.
    /// </summary>
    Finish,

    /// <summary>
    /// Step encountered an error.
    /// </summary>
    Error,
}

/// <summary>
/// Defines semantic and HTTP preset statuses for <c>NaiveResult</c>.
/// </summary>
public enum NaiveResultStatus
{
    /// <summary>
    /// Informational result state.
    /// </summary>
    Info,

    /// <summary>
    /// Success result state.
    /// </summary>
    Success,

    /// <summary>
    /// Warning result state.
    /// </summary>
    Warning,

    /// <summary>
    /// Error result state.
    /// </summary>
    Error,

    /// <summary>
    /// HTTP 403 Forbidden preset.
    /// </summary>
    Http403,

    /// <summary>
    /// HTTP 404 Not Found preset.
    /// </summary>
    Http404,

    /// <summary>
    /// HTTP 500 Server Error preset.
    /// </summary>
    Http500,
}

/// <summary>
/// Defines corner anchor positions for <c>NaiveNotification</c> cards.
/// </summary>
public enum NaiveNotificationPlacement
{
    /// <summary>
    /// Stacks notifications in the top-right corner.
    /// </summary>
    TopRight,

    /// <summary>
    /// Stacks notifications in the top-left corner.
    /// </summary>
    TopLeft,

    /// <summary>
    /// Stacks notifications in the bottom-right corner.
    /// </summary>
    BottomRight,

    /// <summary>
    /// Stacks notifications in the bottom-left corner.
    /// </summary>
    BottomLeft,
}

/// <summary>
/// Defines edge docking placements for <c>NaiveDrawer</c> panels.
/// </summary>
public enum NaiveDrawerPlacement
{
    /// <summary>
    /// Slides in from the right edge of the owner window.
    /// </summary>
    Right,

    /// <summary>
    /// Slides in from the left edge of the owner window.
    /// </summary>
    Left,

    /// <summary>
    /// Slides in from the top edge of the owner window.
    /// </summary>
    Top,

    /// <summary>
    /// Slides in from the bottom edge of the owner window.
    /// </summary>
    Bottom,
}

/// <summary>
/// Defines pointer and focus interaction modes that open <c>NaivePopover</c>, <c>NaiveTooltip</c>, and <c>NaivePopselect</c>.
/// </summary>
public enum NaivePopoverTrigger
{
    /// <summary>
    /// Toggles the popup when clicking the trigger element.
    /// </summary>
    Click,

    /// <summary>
    /// Opens the popup while hovering over the trigger element (and optionally the floating surface).
    /// </summary>
    Hover,

    /// <summary>
    /// Opens the popup while the trigger element holds keyboard focus.
    /// </summary>
    Focus,

    /// <summary>
    /// Disables automatic pointer/focus triggers; visibility is controlled solely via <c>Open()</c>, <c>Close()</c>, or <c>Toggle()</c>.
    /// </summary>
    Manual,
}

/// <summary>
/// Defines 12-way anchor placements relative to a trigger element for <c>NaivePopover</c>, <c>NaiveTooltip</c>, and <c>NaivePopselect</c>.
/// </summary>
public enum NaivePopoverPlacement
{
    /// <summary>
    /// Centers the popup above the trigger, flipping below if clipped.
    /// </summary>
    Top,

    /// <summary>
    /// Places the popup above the trigger aligned to its left edge, flipping below if clipped.
    /// </summary>
    TopStart,

    /// <summary>
    /// Places the popup above the trigger aligned to its right edge, flipping below if clipped.
    /// </summary>
    TopEnd,

    /// <summary>
    /// Centers the popup below the trigger, flipping above if clipped.
    /// </summary>
    Bottom,

    /// <summary>
    /// Places the popup below the trigger aligned to its left edge, flipping above if clipped.
    /// </summary>
    BottomStart,

    /// <summary>
    /// Places the popup below the trigger aligned to its right edge, flipping above if clipped.
    /// </summary>
    BottomEnd,

    /// <summary>
    /// Centers the popup to the left of the trigger, flipping right if clipped.
    /// </summary>
    Left,

    /// <summary>
    /// Places the popup to the left of the trigger aligned to its top edge, flipping right if clipped.
    /// </summary>
    LeftStart,

    /// <summary>
    /// Places the popup to the left of the trigger aligned to its bottom edge, flipping right if clipped.
    /// </summary>
    LeftEnd,

    /// <summary>
    /// Centers the popup to the right of the trigger, flipping left if clipped.
    /// </summary>
    Right,

    /// <summary>
    /// Places the popup to the right of the trigger aligned to its top edge, flipping left if clipped.
    /// </summary>
    RightStart,

    /// <summary>
    /// Places the popup to the right of the trigger aligned to its bottom edge, flipping left if clipped.
    /// </summary>
    RightEnd,
}

/// <summary>
/// Defines preferred dropdown menu placement relative to a <c>NaiveAutoComplete</c> input field.
/// </summary>
public enum NaiveAutoCompletePlacement
{
    /// <summary>
    /// Anchors below the input aligned to its left edge (default).
    /// </summary>
    BottomStart,

    /// <summary>
    /// Anchors below the input aligned to its right edge.
    /// </summary>
    BottomEnd,

    /// <summary>
    /// Anchors above the input aligned to its left edge.
    /// </summary>
    TopStart,

    /// <summary>
    /// Anchors above the input aligned to its right edge.
    /// </summary>
    TopEnd,
}

/// <summary>
/// Defines pointer interaction modes that expand child columns in <c>NaiveCascader</c>.
/// </summary>
public enum NaiveCascaderExpandTrigger
{
    /// <summary>
    /// Expands child columns when clicking a parent option (default).
    /// </summary>
    Click,

    /// <summary>
    /// Expands child columns immediately when hovering over a parent option.
    /// </summary>
    Hover,
}

/// <summary>
/// Defines how selected nodes are collected and displayed in <c>NaiveCascader</c>.
/// </summary>
public enum NaiveCascaderCheckStrategy
{
    /// <summary>
    /// Includes all checked parent and child nodes (and allows selecting any intermediate parent in single mode).
    /// </summary>
    All,

    /// <summary>
    /// Collapses fully checked subtrees to their highest checked parent node.
    /// </summary>
    Parent,

    /// <summary>
    /// Selects and reports only leaf child nodes (default for single mode).
    /// </summary>
    Child,
}

/// <summary>
/// Defines selection modes supported by <c>NaiveDatePicker</c>, mirroring NaiveUI's <c>n-date-picker</c> <c>type</c> prop.
/// </summary>
public enum NaiveDatePickerType
{
    /// <summary>
    /// Single calendar date selector (<c>yyyy-MM-dd</c>).
    /// </summary>
    Date,

    /// <summary>
    /// Single date and time selector (<c>yyyy-MM-dd HH:mm:ss</c>).
    /// </summary>
    DateTime,

    /// <summary>
    /// Dual-calendar start/end date range selector.
    /// </summary>
    DateRange,

    /// <summary>
    /// Dual-calendar start/end date and time range selector.
    /// </summary>
    DateTimeRange,

    /// <summary>
    /// Month grid selector (<c>yyyy-MM</c>).
    /// </summary>
    Month,

    /// <summary>
    /// Decade year grid selector (<c>yyyy</c>).
    /// </summary>
    Year,

    /// <summary>
    /// Four-quarter selector (<c>yyyy-Q1..Q4</c>).
    /// </summary>
    Quarter,

    /// <summary>
    /// ISO week row selector (<c>yyyy-Www</c>).
    /// </summary>
    Week,
}

/// <summary>
/// Defines footer action buttons shown at the bottom of a <c>NaiveDatePicker</c> panel.
/// </summary>
[Flags]
public enum NaiveDatePickerActions
{
    /// <summary>
    /// Hides all footer action buttons.
    /// </summary>
    None = 0,

    /// <summary>
    /// Displays the Clear button resetting the active selection.
    /// </summary>
    Clear = 1 << 0,

    /// <summary>
    /// Displays the Today / Now quick-select button.
    /// </summary>
    Now = 1 << 1,

    /// <summary>
    /// Displays the primary Confirm button committing pending date-time or range edits.
    /// </summary>
    Confirm = 1 << 2,
}

/// <summary>
/// Defines footer action buttons shown at the bottom of a <c>NaiveTimePicker</c> popup panel.
/// </summary>
[Flags]
public enum NaiveTimePickerActions
{
    /// <summary>
    /// Hides all footer action buttons (column clicks commit immediately).
    /// </summary>
    None = 0,

    /// <summary>
    /// Displays the Clear button resetting the selected time.
    /// </summary>
    Clear = 1 << 0,

    /// <summary>
    /// Displays the Now button selecting the current local time.
    /// </summary>
    Now = 1 << 1,

    /// <summary>
    /// Displays the primary Confirm button committing pending column changes.
    /// </summary>
    Confirm = 1 << 2,
}

/// <summary>
/// Defines preferred tooltip placement sides relative to a <c>NaiveSlider</c> handle.
/// </summary>
public enum NaiveSliderTooltipPlacement
{
    /// <summary>
    /// Places the value tooltip above the handle (default for horizontal sliders).
    /// </summary>
    Top,

    /// <summary>
    /// Places the value tooltip below the handle.
    /// </summary>
    Bottom,

    /// <summary>
    /// Places the value tooltip to the left of the handle.
    /// </summary>
    Left,

    /// <summary>
    /// Places the value tooltip to the right of the handle (default for vertical sliders).
    /// </summary>
    Right,
}

/// <summary>
/// Defines preferred dropdown popup placement relative to a <c>NaiveTreeSelect</c> trigger.
/// </summary>
public enum NaiveTreeSelectPlacement
{
    /// <summary>
    /// Opens below the trigger aligned with its left edge, flipping upward if clipped.
    /// </summary>
    BottomStart,

    /// <summary>
    /// Opens below the trigger aligned with its right edge, flipping upward if clipped.
    /// </summary>
    BottomEnd,

    /// <summary>
    /// Opens above the trigger aligned with its left edge, flipping downward if clipped.
    /// </summary>
    TopStart,

    /// <summary>
    /// Opens above the trigger aligned with its right edge, flipping downward if clipped.
    /// </summary>
    TopEnd,
}

/// <summary>
/// Defines how checked nodes are collected and displayed in <c>NaiveTreeSelect</c>.
/// </summary>
public enum NaiveTreeSelectCheckStrategy
{
    /// <summary>
    /// Includes all checked parent and child nodes (default for <c>NaiveTreeSelect</c>).
    /// </summary>
    All,

    /// <summary>
    /// Collapses fully checked subtrees to their highest checked parent node.
    /// </summary>
    Parent,

    /// <summary>
    /// Collects and displays only checked leaf child nodes.
    /// </summary>
    Child,
}

/// <summary>
/// Defines the action executed when clicking a tree node row inside <c>NaiveTreeSelect</c>,
/// mirroring NaiveUI's <c>override-default-node-click-behavior</c>.
/// </summary>
public enum NaiveTreeSelectNodeClickAction
{
    /// <summary>
    /// Uses standard tree-select click behavior (toggle check when checkable, otherwise select node).
    /// </summary>
    Default,

    /// <summary>
    /// Expands or collapses the clicked branch node instead of selecting it.
    /// </summary>
    ToggleExpand,

    /// <summary>
    /// Selects or toggles selection of the clicked node.
    /// </summary>
    ToggleSelect,

    /// <summary>
    /// Toggles the checkbox of the clicked node when checkable mode is active.
    /// </summary>
    ToggleCheck,

    /// <summary>
    /// Performs no action when clicking the node row.
    /// </summary>
    None,
}

/// <summary>
/// Defines size tiers for <c>NaiveEmpty</c>, matching NaiveUI's <c>n-empty</c> icon and typography scale.
/// </summary>
public enum NaiveEmptySize
{
    /// <summary>
    /// Compact empty state (34px icon, 14px description).
    /// </summary>
    Small,

    /// <summary>
    /// Default medium empty state (40px icon, 14px description).
    /// </summary>
    Medium,

    /// <summary>
    /// Spacious large empty state (46px icon, 15px description).
    /// </summary>
    Large,

    /// <summary>
    /// Prominent huge empty state (52px icon, 16px description).
    /// </summary>
    Huge,
}

/// <summary>
/// Defines ISO/IEC 18004 error correction levels supported by <c>NaiveQrCode</c>.
/// </summary>
public enum NaiveQrCodeErrorCorrectionLevel
{
    /// <summary>
    /// Low error correction (~7% codeword recovery).
    /// </summary>
    L,

    /// <summary>
    /// Medium error correction (~15% codeword recovery, default).
    /// </summary>
    M,

    /// <summary>
    /// Quartile error correction (~25% codeword recovery).
    /// </summary>
    Q,

    /// <summary>
    /// High error correction (~30% codeword recovery, recommended when displaying a center icon).
    /// </summary>
    H,
}

/// <summary>
/// Defines preferred anchor placements for <c>NaivePopconfirm</c> relative to its trigger control.
/// </summary>
public enum NaivePopconfirmPlacement
{
    /// <summary>
    /// Places the confirmation bubble above the trigger, flipping below if space is insufficient.
    /// </summary>
    Top,

    /// <summary>
    /// Places the confirmation bubble below the trigger, flipping above if space is insufficient.
    /// </summary>
    Bottom,

    /// <summary>
    /// Places the confirmation bubble to the left of the trigger, flipping right if space is insufficient.
    /// </summary>
    Left,

    /// <summary>
    /// Places the confirmation bubble to the right of the trigger, flipping left if space is insufficient.
    /// </summary>
    Right,
}

/// <summary>
/// Defines horizontal scroll directions for <c>NaiveMarquee</c>.
/// </summary>
public enum NaiveMarqueeDirection
{
    /// <summary>
    /// Scrolls content continuously from right to left (default).
    /// </summary>
    Left,

    /// <summary>
    /// Scrolls content continuously from left to right.
    /// </summary>
    Right,
}

/// <summary>
/// Defines pane layout orientation for <c>NaiveSplit</c>.
/// </summary>
public enum NaiveSplitDirection
{
    /// <summary>
    /// Arranges two panes side by side with a vertical draggable divider.
    /// </summary>
    Horizontal,

    /// <summary>
    /// Arranges two panes stacked vertically with a horizontal draggable divider.
    /// </summary>
    Vertical,
}

/// <summary>
/// Defines measurement units for <c>NaiveSplit</c> pane sizing.
/// </summary>
public enum NaiveSplitSizeUnit
{
    /// <summary>
    /// Interprets pane size, minimum, and maximum as normalized ratios in <c>[0, 1]</c>.
    /// </summary>
    Ratio,

    /// <summary>
    /// Interprets pane size, minimum, and maximum as absolute DIP lengths.
    /// </summary>
    Pixel,
}

/// <summary>
/// Defines transition visual effects for <c>NaiveCarousel</c>, mirroring NaiveUI's <c>n-carousel</c> <c>effect</c> prop.
/// </summary>
public enum NaiveCarouselEffect
{
    /// <summary>
    /// Smoothly translates slides along the active axis (default).
    /// </summary>
    Slide,

    /// <summary>
    /// Smoothly cross-fades opacity between outgoing and incoming slides.
    /// </summary>
    Fade,

    /// <summary>
    /// Displays a centered active card flanked by scaled side preview cards with depth layering.
    /// </summary>
    Card,
}

/// <summary>
/// Defines slide layout and transition direction for <c>NaiveCarousel</c>.
/// </summary>
public enum NaiveCarouselDirection
{
    /// <summary>
    /// Slides transition horizontally left and right (default).
    /// </summary>
    Horizontal,

    /// <summary>
    /// Slides transition vertically up and down.
    /// </summary>
    Vertical,
}

/// <summary>
/// Defines pagination indicator shapes for <c>NaiveCarousel</c>.
/// </summary>
public enum NaiveCarouselDotType
{
    /// <summary>
    /// Circular dot indicators (default).
    /// </summary>
    Dot,

    /// <summary>
    /// Sleek pill-line indicators that expand when active.
    /// </summary>
    Line,
}

/// <summary>
/// Defines edge placement for <c>NaiveCarousel</c> pagination indicators.
/// </summary>
public enum NaiveCarouselDotPlacement
{
    /// <summary>
    /// Centers indicators along the bottom edge (default).
    /// </summary>
    Bottom,

    /// <summary>
    /// Centers indicators along the top edge.
    /// </summary>
    Top,

    /// <summary>
    /// Centers indicators vertically along the left edge.
    /// </summary>
    Left,

    /// <summary>
    /// Centers indicators vertically along the right edge.
    /// </summary>
    Right,
}

/// <summary>
/// Defines pointer interaction mode for <c>NaiveCarousel</c> pagination indicator dots.
/// </summary>
public enum NaiveCarouselTrigger
{
    /// <summary>
    /// Switches slides when clicking an indicator dot (default).
    /// </summary>
    Click,

    /// <summary>
    /// Switches slides immediately when hovering over an indicator dot.
    /// </summary>
    Hover,
}

/// <summary>
/// Defines sorting directions for columns in <c>NaiveDataTable&lt;TItem&gt;</c>.
/// </summary>
public enum NaiveDataTableSortOrder
{
    /// <summary>
    /// Column is not actively sorted.
    /// </summary>
    None,

    /// <summary>
    /// Column is sorted in ascending order.
    /// </summary>
    Ascend,

    /// <summary>
    /// Column is sorted in descending order.
    /// </summary>
    Descend,
}

/// <summary>
/// Defines horizontal column pinning sides for <c>NaiveDataTable&lt;TItem&gt;</c> when scrolling horizontally.
/// </summary>
public enum NaiveDataTableFixedSide
{
    /// <summary>
    /// Column scrolls normally with the table body.
    /// </summary>
    None,

    /// <summary>
    /// Column remains pinned to the left edge of the table viewport.
    /// </summary>
    Left,

    /// <summary>
    /// Column remains pinned to the right edge of the table viewport.
    /// </summary>
    Right,
}

/// <summary>
/// Defines row selection modes for <c>NaiveDataTable&lt;TItem&gt;</c>.
/// </summary>
public enum NaiveDataTableSelectionMode
{
    /// <summary>
    /// Disables the leading selection column (single-row click highlight still works).
    /// </summary>
    None,

    /// <summary>
    /// Renders checkboxes with a tri-state Select All header checkbox.
    /// </summary>
    Multiple,

    /// <summary>
    /// Renders single-choice radio indicators allowing at most one checked row at a time.
    /// </summary>
    Single,
}

/// <summary>
/// Defines vertical placement of the summary row in <c>NaiveDataTable&lt;TItem&gt;</c>.
/// </summary>
public enum NaiveDataTableSummaryPlacement
{
    /// <summary>
    /// Renders the summary row at the bottom of the table body (default).
    /// </summary>
    Bottom,

    /// <summary>
    /// Renders the summary row immediately beneath the table header.
    /// </summary>
    Top,
}
