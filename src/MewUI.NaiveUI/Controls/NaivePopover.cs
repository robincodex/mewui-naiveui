using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Shared helper locating the ancestor <see cref="Window"/> for anchored overlay components.
/// </summary>
internal static class NaiveOverlayAnchorHelper
{
    /// <summary>
    /// Walks the element parent chain upward to locate the hosting <see cref="Window"/>.
    /// </summary>
    /// <param name="element">
    /// Descendant element.
    /// </param>
    /// <returns>
    /// Hosting <see cref="Window"/>, or <c>null</c> if detached.
    /// </returns>
    internal static Window? FindWindow(Element? element)
    {
        Element? current = element;
        while (current is not null)
        {
            if (current is Window window)
            {
                return window;
            }

            current = current.Parent ?? current.LogicalParent;
        }

        return null;
    }

    /// <summary>
    /// Computes clamped top-left overlay placement right below <paramref name="anchor"/> within <paramref name="window"/>.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <param name="anchor">
    /// Trigger control.
    /// </param>
    /// <param name="estimatedWidth">
    /// Estimated popup width in DIPs.
    /// </param>
    /// <param name="estimatedHeight">
    /// Estimated popup height in DIPs.
    /// </param>
    /// <returns>
    /// Margin positioning the popup cleanly within window bounds.
    /// </returns>
    internal static Thickness ComputeBelowMargin(
        Window window,
        Element anchor,
        double estimatedWidth,
        double estimatedHeight
    )
    {
        Rect a = anchor.Bounds;
        double maxW = window.ClientSize.Width > 0 ? window.ClientSize.Width : 1024.0;
        double maxH = window.ClientSize.Height > 0 ? window.ClientSize.Height : 768.0;

        double left = Math.Clamp(a.X, 12.0, Math.Max(12.0, maxW - estimatedWidth - 12.0));
        double top = a.Y + a.Height + 6.0;
        if (top + estimatedHeight > maxH - 12.0 && a.Y - estimatedHeight - 6.0 >= 12.0)
        {
            top = a.Y - estimatedHeight - 6.0;
        }

        return new Thickness(left, Math.Max(12.0, top), 0, 0);
    }
}

/// <summary>
/// Floating popover card surface rendered inside <see cref="OverlayLayer"/>.
/// </summary>
internal sealed class NaivePopoverSurface : UserControl
{
    /// <summary>
    /// Whether dark tooltip invert styling is applied.
    /// </summary>
    private readonly bool _isTooltipStyle;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopoverSurface"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner popover content.
    /// </param>
    /// <param name="isTooltipStyle">
    /// Whether to render as a compact dark tooltip pill.
    /// </param>
    internal NaivePopoverSurface(Element content, bool isTooltipStyle)
    {
        _isTooltipStyle = isTooltipStyle;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = isTooltipStyle ? new Thickness(12, 8, 12, 8) : new Thickness(14, 10, 14, 10);
        Content = content;
    }

    /// <summary>
    /// Prevents clicks inside the popover surface from dismissing the overlay backdrop.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        e.Handled = true;
    }

    /// <summary>
    /// Renders the elevated popover or tooltip background with NaiveUI drop shadow.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        Color fill = _isTooltipStyle
            ? (palette.IsDark ? Color.FromHex("#48484E") : Color.FromHex("#262626"))
            : palette.PopoverBackground;

        context.DrawBoxShadow(rect, radius, 16.0, palette.ShadowColor, 0.0, 5.0);
        context.FillRoundedRectangle(rect, radius, radius, fill);
    }
}

/// <summary>
/// Transparent click-away overlay wrapper anchoring a floating popover surface inside a window's <see cref="OverlayLayer"/>.
/// </summary>
internal sealed class NaiveAnchoredOverlayBackdrop : UserControl
{
    /// <summary>
    /// Dismissal callback invoked when clicking outside or pressing Escape.
    /// </summary>
    private readonly Action _onDismiss;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAnchoredOverlayBackdrop"/> class.
    /// </summary>
    /// <param name="popupSurface">
    /// Positioned floating surface.
    /// </param>
    /// <param name="onDismiss">
    /// Dismissal callback.
    /// </param>
    /// <param name="captureBackdropClicks">
    /// Whether clicking the transparent backdrop dismisses the overlay.
    /// </param>
    internal NaiveAnchoredOverlayBackdrop(
        Element popupSurface,
        Action onDismiss,
        bool captureBackdropClicks = true
    )
    {
        _onDismiss = onDismiss;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        BorderThickness = 0.0;
        Padding = new Thickness(0.0);
        IsHitTestVisible = captureBackdropClicks;
        Focusable = captureBackdropClicks;
        Content = popupSurface;
    }

    /// <summary>
    /// Explicitly arranges the hosted popup surface honoring updated <see cref="FrameworkElement.Margin"/> offsets
    /// even when the full-window backdrop bounds do not change between layout passes.
    /// </summary>
    /// <param name="bounds">
    /// Full overlay layer bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        if (Content is null)
        {
            return;
        }

        Content.Arrange(bounds);
    }

    /// <summary>
    /// Dismisses the floating overlay when the user clicks outside the surface.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!e.Handled)
        {
            e.Handled = true;
            _onDismiss();
        }
    }

    /// <summary>
    /// Dismisses the floating overlay when Escape is pressed.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _onDismiss();
        }
    }
}

/// <summary>
/// NaiveUI floating popover / tooltip wrapper anchoring rich content relative to a trigger element via <see cref="OverlayLayer"/>.
/// </summary>
/// <remarks>
/// Mirrors <c>反馈/弹出信息</c> and <c>反馈/弹出提示</c> from the Sketch design library with Click and Hover trigger modes.
/// </remarks>
public class NaivePopover : UserControl
{
    /// <summary>
    /// Currently mounted overlay host when the popover is open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active popover surface wrapping <see cref="PopoverContent"/> so reusable content can be detached cleanly on close.
    /// </summary>
    private NaivePopoverSurface? _activeSurface;

    /// <summary>
    /// Window currently hosting <see cref="_activeOverlay"/>.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Backing field for <see cref="Trigger"/>.
    /// </summary>
    private NaivePopoverTrigger _trigger = NaivePopoverTrigger.Click;

    /// <summary>
    /// Backing field for <see cref="IsTooltipStyle"/>.
    /// </summary>
    private bool _isTooltipStyle;

    /// <summary>
    /// Backing field for <see cref="PopoverContent"/>.
    /// </summary>
    private Element? _popoverContent;

    /// <summary>
    /// Backing field for <see cref="Text"/>.
    /// </summary>
    private string? _text;

    /// <summary>
    /// Occurs whenever the popover opens or closes.
    /// </summary>
    public event Action<bool>? OpenChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopover"/> class.
    /// </summary>
    public NaivePopover()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopover"/> class wrapping a trigger element with text content.
    /// </summary>
    /// <param name="target">
    /// Trigger control.
    /// </param>
    /// <param name="text">
    /// Popover message text.
    /// </param>
    /// <param name="trigger">
    /// Interaction trigger mode.
    /// </param>
    public NaivePopover(
        Element target,
        string text,
        NaivePopoverTrigger trigger = NaivePopoverTrigger.Click
    )
        : this()
    {
        _text = text;
        _trigger = trigger;
        Target = target;
    }

    /// <summary>
    /// Gets or sets the trigger element that opens the popover.
    /// </summary>
    public Element? Target
    {
        get => Content;
        set
        {
            if (Content is Button oldBtn)
            {
                oldBtn.Click -= HandleTriggerClick;
            }

            Content = value;

            if (value is Button newBtn)
            {
                newBtn.Click += HandleTriggerClick;
            }
        }
    }

    /// <summary>
    /// Gets or sets the interaction mode that opens the popover.
    /// </summary>
    public NaivePopoverTrigger Trigger
    {
        get => _trigger;
        set => _trigger = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render using NaiveUI's compact dark tooltip surface.
    /// </summary>
    public bool IsTooltipStyle
    {
        get => _isTooltipStyle;
        set => _isTooltipStyle = value;
    }

    /// <summary>
    /// Gets or sets plain text displayed inside the popover when <see cref="PopoverContent"/> is not set.
    /// </summary>
    public string? Text
    {
        get => _text;
        set => _text = value;
    }

    /// <summary>
    /// Gets or sets custom floating content displayed when the popover opens.
    /// </summary>
    public Element? PopoverContent
    {
        get => _popoverContent;
        set => _popoverContent = value;
    }

    /// <summary>
    /// Gets a value indicating whether the popover is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Configures tooltip visual styling fluently.
    /// </summary>
    /// <param name="tooltip">
    /// Whether to use dark tooltip styling.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopover"/> instance.
    /// </returns>
    public NaivePopover TooltipStyle(bool tooltip = true)
    {
        IsTooltipStyle = tooltip;
        return this;
    }

    /// <summary>
    /// Opens the popover anchored below this control inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window override useful in unit tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        Element body = _popoverContent
            ?? new TextBlock
            {
                Text = _text ?? string.Empty,
                FontSize = 13.0,
                MaxWidth = 280.0,
                TextWrapping = TextWrapping.Wrap,
                Foreground = _isTooltipStyle
                    ? Color.FromHex("#FFFFFF")
                    : NaiveTheme.ResolvePalette(Theme).Text2,
            };

        NaivePopoverSurface surface = new(body, _isTooltipStyle)
        {
            Margin = NaiveOverlayAnchorHelper.ComputeBelowMargin(window, this, 260.0, 64.0),
        };

        bool captureClicks = _trigger == NaivePopoverTrigger.Click;
        _activeSurface = surface;
        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close, captureClicks);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);
        OpenChanged?.Invoke(true);
    }

    /// <summary>
    /// Closes the popover if currently open and detaches any reusable custom <see cref="PopoverContent"/>.
    /// </summary>
    public void Close()
    {
        if (_activeOverlay is null)
        {
            return;
        }

        // Detach custom PopoverContent so reopening never encounters a stale parent reference.
        if (_activeSurface is not null)
        {
            _activeSurface.Content = null;
            _activeSurface = null;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
        OpenChanged?.Invoke(false);
    }

    /// <summary>
    /// Closes any active overlay when this popover trigger is detached from its visual tree.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <c>null</c> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is null)
        {
            Close();
        }
    }

    /// <summary>
    /// Ensures any active popover overlay is removed on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Opens the popover on pointer hover when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Hover"/>.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            Open();
        }
    }

    /// <summary>
    /// Closes the popover on pointer exit when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Hover"/>.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            Close();
        }
    }

    /// <summary>
    /// Toggles the popover on left-click when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Click"/>.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (
            Content is not Button
            && _trigger == NaivePopoverTrigger.Click
            && e.Button == MouseButton.Left
        )
        {
            HandleTriggerClick();
        }
    }

    /// <summary>
    /// Toggles open/close state when a click trigger activates.
    /// </summary>
    private void HandleTriggerClick()
    {
        if (_trigger != NaivePopoverTrigger.Click)
        {
            return;
        }

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }
}
