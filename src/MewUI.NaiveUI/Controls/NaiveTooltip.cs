using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI floating dark tooltip built on <see cref="NaivePopover"/> with 12-way anchor placement,
/// directional pointer arrow, hover delay/grace duration, keep-alive-on-hover, and Click / Hover / Focus / Manual triggers.
/// </summary>
/// <remarks>
/// Mirrors <c>n-tooltip</c> from NaiveUI (<see href="https://www.naiveui.com/zh-CN/components/tooltip"/>).
/// Defaults to <see cref="NaivePopoverTrigger.Hover"/>, <see cref="NaivePopoverPlacement.Top"/>,
/// <see cref="NaivePopover.ShowArrow"/> enabled, and dark inverted surface contrast in both Light and Dark themes.
/// </remarks>
public class NaiveTooltip : NaivePopover
{
    /// <summary>
    /// Occurs whenever the tooltip visibility changes (<c>true</c> when opened, <c>false</c> when closed).
    /// </summary>
    public event Action<bool>? ShowChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTooltip"/> class with NaiveUI tooltip defaults.
    /// </summary>
    public NaiveTooltip()
    {
        Trigger = NaivePopoverTrigger.Hover;
        Placement = NaivePopoverPlacement.Top;
        IsTooltipStyle = true;
        ShowArrow = true;
        KeepAliveOnHover = true;
        Delay = 100;
        Duration = 100;
        OpenChanged += isOpen => ShowChanged?.Invoke(isOpen);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTooltip"/> class wrapping a trigger element with tooltip text.
    /// </summary>
    /// <param name="target">
    /// Trigger control that opens the tooltip.
    /// </param>
    /// <param name="text">
    /// Plain tooltip message displayed when <see cref="TooltipContent"/> is <c>null</c>.
    /// </param>
    /// <param name="placement">
    /// Preferred 12-way placement relative to <paramref name="target"/> (defaults to <see cref="NaivePopoverPlacement.Top"/>).
    /// </param>
    /// <param name="trigger">
    /// Interaction mode opening the tooltip (defaults to <see cref="NaivePopoverTrigger.Hover"/>).
    /// </param>
    public NaiveTooltip(
        Element target,
        string text,
        NaivePopoverPlacement placement = NaivePopoverPlacement.Top,
        NaivePopoverTrigger trigger = NaivePopoverTrigger.Hover
    )
        : this()
    {
        Text = text;
        Placement = placement;
        Trigger = trigger;
        Target = target;
    }

    /// <summary>
    /// Gets or sets custom rich content rendered inside the tooltip instead of plain <see cref="NaivePopover.Text"/>.
    /// </summary>
    public Element? TooltipContent
    {
        get => PopoverContent;
        set => PopoverContent = value;
    }

    /// <summary>
    /// Sets plain tooltip text fluently.
    /// </summary>
    /// <param name="text">
    /// Tooltip message text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public NaiveTooltip SetText(string? text)
    {
        Text = text;
        return this;
    }

    /// <summary>
    /// Sets custom rich <see cref="TooltipContent"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Custom floating element rendered inside the dark tooltip surface.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public NaiveTooltip SetContent(Element? content)
    {
        TooltipContent = content;
        return this;
    }

    /// <summary>
    /// Sets the preferred 12-way anchor placement fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred placement relative to the trigger control.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public new NaiveTooltip SetPlacement(NaivePopoverPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Sets the interaction trigger mode fluently.
    /// </summary>
    /// <param name="trigger">
    /// Interaction trigger mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public new NaiveTooltip SetTrigger(NaivePopoverTrigger trigger)
    {
        Trigger = trigger;
        return this;
    }

    /// <summary>
    /// Sets whether the directional pointer arrow is rendered fluently.
    /// </summary>
    /// <param name="showArrow">
    /// Whether to display the arrow pointing at the trigger.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public new NaiveTooltip SetShowArrow(bool showArrow)
    {
        ShowArrow = showArrow;
        return this;
    }

    /// <summary>
    /// Sets whether the tooltip is disabled fluently.
    /// </summary>
    /// <param name="disabled">
    /// Whether opening the tooltip is suppressed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public new NaiveTooltip SetDisabled(bool disabled)
    {
        Disabled = disabled;
        return this;
    }

    /// <summary>
    /// Sets hover-enter delay and hover-leave grace duration in milliseconds fluently.
    /// </summary>
    /// <param name="delayMs">
    /// Delay before opening in milliseconds.
    /// </param>
    /// <param name="durationMs">
    /// Grace duration before closing in milliseconds.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public new NaiveTooltip SetHoverTiming(int delayMs, int durationMs = 100)
    {
        Delay = delayMs;
        Duration = durationMs;
        return this;
    }

    /// <summary>
    /// Sets whether hovering over the floating tooltip surface keeps it open fluently.
    /// </summary>
    /// <param name="keepAlive">
    /// Whether hovering the surface cancels leave dismissal.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public new NaiveTooltip SetKeepAliveOnHover(bool keepAlive)
    {
        KeepAliveOnHover = keepAlive;
        return this;
    }

    /// <summary>
    /// Sets the maximum width in DIPs for plain-text tooltip wrapping fluently.
    /// </summary>
    /// <param name="maxWidth">
    /// Maximum width in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTooltip"/> instance.
    /// </returns>
    public NaiveTooltip SetMaxWidth(double maxWidth)
    {
        MaxWidthOverride = maxWidth;
        return this;
    }
}
