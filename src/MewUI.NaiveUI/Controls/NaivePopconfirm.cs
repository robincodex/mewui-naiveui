using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI inline confirmation popover wrapping a trigger element and presenting Confirm/Cancel actions before executing.
/// </summary>
/// <remarks>
/// Mirrors <c>n-popconfirm</c> from NaiveUI with exact post-layout anchor placement (<see cref="NaivePopconfirmPlacement"/>),
/// optional status icon and <c>#icon</c> slot, rich body content, nullable action buttons, custom <c>#action</c> footer slot,
/// and <see cref="BeforeConfirm"/> / <see cref="BeforeCancel"/> guards.
/// </remarks>
public class NaivePopconfirm : UserControl
{
    /// <summary>
    /// Gap in DIPs between the trigger element and the floating confirmation card.
    /// </summary>
    private const double AnchorGap = 8.0;

    /// <summary>
    /// Minimum margin in DIPs kept between the floating confirmation card and window edges.
    /// </summary>
    private const double WindowEdgeMargin = 12.0;

    /// <summary>
    /// Currently mounted overlay host while the confirmation bubble is visible.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Host window owning the active overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Single-slot host wrapping <see cref="IconContent"/> so it can be cleanly detached on close.
    /// </summary>
    private ContentControl? _iconHost;

    /// <summary>
    /// Single-slot host wrapping <see cref="CustomContent"/> so it can be cleanly detached on close.
    /// </summary>
    private ContentControl? _contentHost;

    /// <summary>
    /// Single-slot host wrapping <see cref="ActionContent"/> so it can be cleanly detached on close.
    /// </summary>
    private ContentControl? _actionHost;

    /// <summary>
    /// Occurs when the user clicks the positive confirmation button and <see cref="BeforeConfirm"/> allows it.
    /// </summary>
    public event Action? Confirmed;

    /// <summary>
    /// Occurs when the user clicks Cancel or dismisses the confirmation bubble.
    /// </summary>
    public event Action? Cancelled;

    /// <summary>
    /// Occurs whenever the confirmation bubble opens (<c>true</c>) or closes (<c>false</c>).
    /// </summary>
    public event Action<bool>? ShowChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopconfirm"/> class.
    /// </summary>
    public NaivePopconfirm()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopconfirm"/> class wrapping a trigger button or control.
    /// </summary>
    /// <param name="target">
    /// Trigger control (such as a <see cref="NaiveButton"/>).
    /// </param>
    /// <param name="message">
    /// Confirmation question text.
    /// </param>
    public NaivePopconfirm(Element target, string message)
        : this()
    {
        Message = message;
        Target = target;
    }

    /// <summary>
    /// Gets or sets the wrapped trigger element.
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
    /// Gets or sets the confirmation question text shown when <see cref="CustomContent"/> is <c>null</c>.
    /// </summary>
    public string Message { get; set; } = "Are you sure?";

    /// <summary>
    /// Gets or sets rich custom confirmation body content replacing <see cref="Message"/>.
    /// </summary>
    public Element? CustomContent { get; set; }

    /// <summary>
    /// Gets or sets the semantic status accent for the default icon and confirmation action (defaults to <see cref="NaiveStatus.Warning"/>).
    /// </summary>
    public NaiveStatus Status { get; set; } = NaiveStatus.Warning;

    /// <summary>
    /// Gets or sets a value indicating whether the leading icon is rendered.
    /// </summary>
    public bool ShowIcon { get; set; } = true;

    /// <summary>
    /// Gets or sets a custom leading icon element mirroring NaiveUI's <c>#icon</c> slot.
    /// </summary>
    public Element? IconContent { get; set; }

    /// <summary>
    /// Gets or sets an optional explicit color override for the default leading icon.
    /// </summary>
    public Color? IconColorOverride { get; set; }

    /// <summary>
    /// Gets or sets the confirm button label; set to <c>null</c> to hide the positive button.
    /// </summary>
    public string? PositiveText { get; set; } = "Confirm";

    /// <summary>
    /// Gets or sets the cancel button label; set to <c>null</c> to hide the negative button.
    /// </summary>
    public string? NegativeText { get; set; } = "Cancel";

    /// <summary>
    /// Gets or sets an optional explicit button type for the positive action button.
    /// </summary>
    public NaiveButtonType? PositiveButtonType { get; set; }

    /// <summary>
    /// Gets or sets the button type for the negative action button (defaults to <see cref="NaiveButtonType.Default"/>).
    /// </summary>
    public NaiveButtonType NegativeButtonType { get; set; } = NaiveButtonType.Default;

    /// <summary>
    /// Gets or sets a custom footer action element mirroring NaiveUI's <c>#action</c> slot.
    /// </summary>
    public Element? ActionContent { get; set; }

    /// <summary>
    /// Gets or sets the preferred anchor placement relative to the trigger control.
    /// </summary>
    public NaivePopconfirmPlacement Placement { get; set; } = NaivePopconfirmPlacement.Top;

    /// <summary>
    /// Gets or sets an optional guard invoked before confirming; returning <c>false</c> aborts dismissal.
    /// </summary>
    public Func<bool>? BeforeConfirm { get; set; }

    /// <summary>
    /// Gets or sets an optional guard invoked before cancelling via the Cancel button; returning <c>false</c> aborts dismissal.
    /// </summary>
    public Func<bool>? BeforeCancel { get; set; }

    /// <summary>
    /// Gets a value indicating whether the confirmation bubble is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Sets <see cref="Message"/> fluently.
    /// </summary>
    /// <param name="message">
    /// Confirmation question text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetMessage(string message)
    {
        Message = message;
        return this;
    }

    /// <summary>
    /// Sets <see cref="CustomContent"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Custom rich confirmation content.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetContent(Element? content)
    {
        CustomContent = content;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic status accent.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ShowIcon"/> fluently.
    /// </summary>
    /// <param name="showIcon">
    /// Whether to display the leading icon.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetShowIcon(bool showIcon)
    {
        ShowIcon = showIcon;
        return this;
    }

    /// <summary>
    /// Sets <see cref="IconContent"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Custom leading icon element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetIcon(Element? icon)
    {
        IconContent = icon;
        return this;
    }

    /// <summary>
    /// Sets <see cref="IconColorOverride"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Explicit icon color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetIconColor(Color? color)
    {
        IconColorOverride = color;
        return this;
    }

    /// <summary>
    /// Sets <see cref="PositiveText"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Confirm button label, or <c>null</c> to hide the button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetPositiveText(string? text)
    {
        PositiveText = text;
        return this;
    }

    /// <summary>
    /// Sets <see cref="NegativeText"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Cancel button label, or <c>null</c> to hide the button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetNegativeText(string? text)
    {
        NegativeText = text;
        return this;
    }

    /// <summary>
    /// Sets <see cref="PositiveButtonType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Semantic button type for the confirm button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetPositiveButtonType(NaiveButtonType? type)
    {
        PositiveButtonType = type;
        return this;
    }

    /// <summary>
    /// Sets <see cref="NegativeButtonType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Semantic button type for the cancel button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetNegativeButtonType(NaiveButtonType type)
    {
        NegativeButtonType = type;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ActionContent"/> fluently.
    /// </summary>
    /// <param name="action">
    /// Custom footer action slot element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetAction(Element? action)
    {
        ActionContent = action;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred anchor placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetPlacement(NaivePopconfirmPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Sets <see cref="BeforeConfirm"/> fluently.
    /// </summary>
    /// <param name="guard">
    /// Confirmation guard predicate.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopconfirm"/> instance.
    /// </returns>
    public NaivePopconfirm SetBeforeConfirm(Func<bool>? guard)
    {
        BeforeConfirm = guard;
        return this;
    }

    /// <summary>
    /// Opens the anchored confirmation bubble inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window for headless tests.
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

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);

        // Phase 1: Build prompt row with optional icon and text or custom body slot.
        StackPanel promptRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (ShowIcon)
        {
            if (IconContent is not null)
            {
                _iconHost = new ContentControl
                {
                    Content = IconContent,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                promptRow.Add(_iconHost);
            }
            else
            {
                Color iconColor = IconColorOverride ?? palette.GetSemanticColor(Status);
                promptRow.Add(
                    new NaiveIcon(NaiveIcons.FromStatus(Status), 18.0)
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                    }.SetColor(iconColor)
                );
            }
        }

        if (CustomContent is not null)
        {
            _contentHost = new ContentControl
            {
                Content = CustomContent,
                VerticalAlignment = VerticalAlignment.Center,
            };
            promptRow.Add(_contentHost);
        }
        else
        {
            promptRow.Add(
                new TextBlock
                {
                    Text = Message,
                    FontSize = 14.0,
                    Foreground = palette.Text1,
                    MaxWidth = 260.0,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            );
        }

        // Phase 2: Build footer action row (custom #action slot or built-in Cancel / Confirm buttons).
        Element? footerElement = BuildFooterElement();

        StackPanel body = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        body.Add(promptRow);
        if (footerElement is not null)
        {
            body.Add(footerElement);
        }

        // Phase 3: Mount at zero margin first so MewUI measures exact unconstrained popup bounds before anchoring.
        NaivePopoverSurface surface = new(body, isTooltipStyle: false)
        {
            Margin = new Thickness(0.0),
        };

        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, () =>
        {
            Close();
            Cancelled?.Invoke();
        });
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);

        PositionSurface(window, surface);
        ShowChanged?.Invoke(true);
    }

    /// <summary>
    /// Toggles the confirmation bubble open or closed.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window for headless tests.
    /// </param>
    public void Toggle(Window? explicitWindow = null)
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open(explicitWindow);
        }
    }

    /// <summary>
    /// Closes the confirmation bubble if currently open and detaches any reusable custom slot elements.
    /// </summary>
    public void Close()
    {
        if (_activeOverlay is null)
        {
            return;
        }

        // Detach reusable user slot elements so reopening does not encounter stale visual parents.
        if (_iconHost is not null)
        {
            _iconHost.Content = null;
            _iconHost = null;
        }

        if (_contentHost is not null)
        {
            _contentHost.Content = null;
            _contentHost = null;
        }

        if (_actionHost is not null)
        {
            _actionHost.Content = null;
            _actionHost = null;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
        ShowChanged?.Invoke(false);
    }

    /// <summary>
    /// Closes any active overlay when this control is detached from its visual tree.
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
    /// Ensures any active overlay is cleaned up during disposal.
    /// </summary>
    protected override void OnDispose()
    {
        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Opens the confirmation bubble when a non-button trigger control is clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Content is not Button && e.Button == MouseButton.Left)
        {
            HandleTriggerClick();
        }
    }

    /// <summary>
    /// Builds either the custom <see cref="ActionContent"/> slot or the default Cancel / Confirm button row.
    /// </summary>
    /// <returns>
    /// Footer element, or <c>null</c> if both button texts are <c>null</c> and no custom action is set.
    /// </returns>
    private Element? BuildFooterElement()
    {
        if (ActionContent is not null)
        {
            _actionHost = new ContentControl
            {
                Content = ActionContent,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            return _actionHost;
        }

        bool hasNegative = NegativeText is not null;
        bool hasPositive = PositiveText is not null;
        if (!hasNegative && !hasPositive)
        {
            return null;
        }

        StackPanel actionRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };

        if (hasNegative)
        {
            NaiveButton cancelBtn = new NaiveButton(NegativeText!)
                .Type(NegativeButtonType)
                .Size(NaiveSize.Tiny);
            cancelBtn.Click += () =>
            {
                if (BeforeCancel is not null && !BeforeCancel())
                {
                    return;
                }

                Close();
                Cancelled?.Invoke();
            };
            actionRow.Add(cancelBtn);
        }

        if (hasPositive)
        {
            NaiveButtonType confirmType = PositiveButtonType
                ?? Status switch
                {
                    NaiveStatus.Error => NaiveButtonType.Error,
                    NaiveStatus.Info => NaiveButtonType.Info,
                    NaiveStatus.Warning => NaiveButtonType.Primary,
                    _ => NaiveButtonType.Primary,
                };
            NaiveButton confirmBtn = new NaiveButton(PositiveText!)
                .Type(confirmType)
                .Size(NaiveSize.Tiny);
            confirmBtn.Click += () =>
            {
                if (BeforeConfirm is not null && !BeforeConfirm())
                {
                    return;
                }

                Close();
                Confirmed?.Invoke();
            };
            actionRow.Add(confirmBtn);
        }

        return actionRow;
    }

    /// <summary>
    /// Measures the mounted confirmation card at zero margin and positions it tightly relative to the trigger.
    /// </summary>
    /// <param name="window">
    /// Host window owning the overlay layer.
    /// </param>
    /// <param name="surface">
    /// Mounted floating surface card.
    /// </param>
    private void PositionSurface(Window window, NaivePopoverSurface surface)
    {
        double winW = window.ClientSize.Width > 0 ? window.ClientSize.Width : 1024.0;
        double winH = window.ClientSize.Height > 0 ? window.ClientSize.Height : 768.0;

        // Perform an initial layout pass at zero margin so DesiredSize reflects exact unconstrained card metrics.
        try
        {
            window.PerformLayout();
            surface.Measure(
                new Size(Math.Max(120.0, winW - WindowEdgeMargin * 2.0), double.PositiveInfinity)
            );
        }
        catch (InvalidOperationException)
        {
            // Headless unit test without an initialized graphics factory falls back to estimated dimensions.
        }

        double popupW =
            surface.DesiredSize.Width > 1.0
                ? surface.DesiredSize.Width
                : (surface.Bounds.Width > 1.0 ? surface.Bounds.Width : 240.0);
        double popupH =
            surface.DesiredSize.Height > 1.0
                ? surface.DesiredSize.Height
                : (surface.Bounds.Height > 1.0 ? surface.Bounds.Height : 88.0);

        Rect anchor = Bounds;
        double left;
        double top;

        switch (Placement)
        {
            case NaivePopconfirmPlacement.Bottom:
                left = anchor.X + (anchor.Width - popupW) * 0.5;
                top = anchor.Y + anchor.Height + AnchorGap;
                if (
                    top + popupH > winH - WindowEdgeMargin
                    && anchor.Y - popupH - AnchorGap >= WindowEdgeMargin
                )
                {
                    top = anchor.Y - popupH - AnchorGap;
                }

                break;

            case NaivePopconfirmPlacement.Left:
                left = anchor.X - popupW - AnchorGap;
                top = anchor.Y + (anchor.Height - popupH) * 0.5;
                if (
                    left < WindowEdgeMargin
                    && anchor.Right + AnchorGap + popupW <= winW - WindowEdgeMargin
                )
                {
                    left = anchor.Right + AnchorGap;
                }

                break;

            case NaivePopconfirmPlacement.Right:
                left = anchor.Right + AnchorGap;
                top = anchor.Y + (anchor.Height - popupH) * 0.5;
                if (
                    left + popupW > winW - WindowEdgeMargin
                    && anchor.X - popupW - AnchorGap >= WindowEdgeMargin
                )
                {
                    left = anchor.X - popupW - AnchorGap;
                }

                break;

            case NaivePopconfirmPlacement.Top:
            default:
                left = anchor.X + (anchor.Width - popupW) * 0.5;
                top = anchor.Y - popupH - AnchorGap;
                if (
                    top < WindowEdgeMargin
                    && anchor.Bottom + AnchorGap + popupH <= winH - WindowEdgeMargin
                )
                {
                    top = anchor.Bottom + AnchorGap;
                }

                break;
        }

        double clampedLeft = Math.Clamp(
            left,
            WindowEdgeMargin,
            Math.Max(WindowEdgeMargin, winW - popupW - WindowEdgeMargin)
        );
        double clampedTop = Math.Clamp(
            top,
            WindowEdgeMargin,
            Math.Max(WindowEdgeMargin, winH - popupH - WindowEdgeMargin)
        );

        surface.Margin = new Thickness(clampedLeft, clampedTop, 0.0, 0.0);
        _activeOverlay?.InvalidateArrange();
        surface.InvalidateArrange();
        try
        {
            window.PerformLayout();
        }
        catch (InvalidOperationException)
        {
            // Headless unit test without graphics backend.
        }
    }

    /// <summary>
    /// Opens or toggles the anchored confirmation bubble when the trigger activates.
    /// </summary>
    private void HandleTriggerClick() => Toggle();
}
