using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Configuration options for displaying a NaiveUI modal card or confirmation dialog.
/// </summary>
public sealed record NaiveModalOptions
{
    /// <summary>
    /// Gets or sets the modal header title.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets plain text body content when <see cref="Content"/> is not supplied.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Gets or sets custom body content rendered inside the modal card.
    /// </summary>
    public Element? Content { get; init; }

    /// <summary>
    /// Gets or sets an optional semantic status displayed as a header icon and positive button color.
    /// </summary>
    public NaiveStatus Status { get; init; } = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="PositiveText"/> when explicitly specified by the caller.
    /// </summary>
    private string? _positiveText;

    /// <summary>
    /// Indicates whether <see cref="PositiveText"/> was explicitly set (preserving <see langword="null"/> to hide the button).
    /// </summary>
    private bool _hasCustomPositiveText;

    /// <summary>
    /// Backing field for <see cref="NegativeText"/> when explicitly specified by the caller.
    /// </summary>
    private string? _negativeText;

    /// <summary>
    /// Indicates whether <see cref="NegativeText"/> was explicitly set (preserving <see langword="null"/> to hide the button).
    /// </summary>
    private bool _hasCustomNegativeText;

    /// <summary>
    /// Gets or sets the positive confirmation button label; defaults to <see cref="NaiveLocale.Confirm"/> from <see cref="NaiveI18n.Current"/>.
    /// When explicitly set to <see langword="null"/> or empty, no positive button is shown.
    /// </summary>
    public string? PositiveText
    {
        get => _hasCustomPositiveText ? _positiveText : NaiveI18n.Current.Confirm;
        init
        {
            _positiveText = value;
            _hasCustomPositiveText = true;
        }
    }

    /// <summary>
    /// Gets or sets the negative/cancel button label; defaults to <see cref="NaiveLocale.Cancel"/> from <see cref="NaiveI18n.Current"/>.
    /// When explicitly set to <see langword="null"/> or empty, no negative button is shown.
    /// </summary>
    public string? NegativeText
    {
        get => _hasCustomNegativeText ? _negativeText : NaiveI18n.Current.Cancel;
        init
        {
            _negativeText = value;
            _hasCustomNegativeText = true;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether a top-right close button is visible.
    /// </summary>
    public bool IsClosable { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether clicking the translucent backdrop dismisses an overlay modal.
    /// </summary>
    public bool MaskClosable { get; init; } = true;

    /// <summary>
    /// Gets or sets the desired modal card width in DIPs (defaults to 600px for general modals or 446px for dialogs).
    /// </summary>
    public double? Width { get; init; }

    /// <summary>
    /// Gets or sets whether the modal renders in the owner's <see cref="OverlayLayer"/> or as a native OS modal <see cref="Window"/>.
    /// </summary>
    public NaiveModalMode Mode { get; init; } = NaiveModalMode.Overlay;
}

/// <summary>
/// Renders the elevated NaiveUI modal card matching Sketch <c>反馈/模态框</c> and <c>反馈/对话框</c>.
/// </summary>
internal sealed class NaiveModalCardSurface : UserControl
{
    /// <summary>
    /// Header title text block.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Optional plain-text body block.
    /// </summary>
    private readonly TextBlock? _messageBlock;

    /// <summary>
    /// Optional semantic icon displayed beside the title for dialog presets.
    /// </summary>
    private readonly NaiveIcon? _statusIcon;

    /// <summary>
    /// Configured semantic status for theme-reactive accent coloring.
    /// </summary>
    private readonly NaiveStatus _status;

    /// <summary>
    /// Indicates whether this surface fills a native OS dialog window rather than floating inside an overlay scrim.
    /// </summary>
    private readonly bool _isNativeDialog;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveModalCardSurface"/> class.
    /// </summary>
    /// <param name="options">
    /// Modal visual options.
    /// </param>
    /// <param name="onResult">
    /// Callback invoked with <c>true</c> for confirm or <c>false</c> for cancel/dismiss.
    /// </param>
    /// <param name="isNativeDialog">
    /// <c>true</c> when hosted as the full content of a native OS dialog window (suppresses inner card shadow and stretches to fill).
    /// </param>
    internal NaiveModalCardSurface(
        NaiveModalOptions options,
        Action<bool> onResult,
        bool isNativeDialog = false
    )
    {
        _status = options.Status;
        _isNativeDialog = isNativeDialog;

        if (isNativeDialog)
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
        }
        else
        {
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            Width = options.Width
                ?? (
                    options.Status == NaiveStatus.Default
                        ? NaiveTheme.Metrics.ModalWidth
                        : NaiveTheme.Metrics.DialogWidth
                );
        }

        Padding = new Thickness(24, 20, 24, 20);

        // Header row: optional semantic icon + title + optional close button.
        StackPanel titleRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (options.Status != NaiveStatus.Default)
        {
            _statusIcon = new NaiveIcon(NaiveIcons.FromStatus(options.Status), 22.0)
            {
                VerticalAlignment = VerticalAlignment.Center,
            };
            titleRow.Add(_statusIcon);
        }

        _titleBlock = new TextBlock
        {
            Text = options.Title,
            FontSize = 18.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };
        titleRow.Add(_titleBlock);

        DockPanel headerPanel = new() { LastChildFill = true, Margin = new Thickness(0, 0, 0, 14) };

        if (options.IsClosable)
        {
            NaiveButton closeButton = new()
            {
                Icon = NaiveIconKind.Close,
                IsQuaternary = true,
                ButtonSize = NaiveSize.Tiny,
                VerticalAlignment = VerticalAlignment.Center,
            };
            closeButton.Click += () => onResult(false);
            DockPanel.SetDock(closeButton, Dock.Right);
            headerPanel.Add(closeButton);
        }

        headerPanel.Add(titleRow);

        // Build layout: native OS dialogs dock header/footer to window edges; overlay cards stack naturally.
        Element? bodyElement = null;
        if (options.Content is not null)
        {
            bodyElement = options.Content;
        }
        else if (!string.IsNullOrWhiteSpace(options.Message))
        {
            _messageBlock = new TextBlock
            {
                Text = options.Message,
                FontSize = 14.0,
                TextWrapping = TextWrapping.Wrap,
            };
            bodyElement = _messageBlock;
        }

        // Footer action buttons aligned to the right edge.
        StackPanel? footerRow = null;
        bool hasNegative = !string.IsNullOrWhiteSpace(options.NegativeText);
        bool hasPositive = !string.IsNullOrWhiteSpace(options.PositiveText);
        if (hasNegative || hasPositive)
        {
            footerRow = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10.0,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0),
            };

            if (hasNegative)
            {
                NaiveButton cancelButton = new NaiveButton(options.NegativeText!)
                    .Type(NaiveButtonType.Default)
                    .Size(NaiveSize.Small);
                cancelButton.Click += () => onResult(false);
                footerRow.Add(cancelButton);
            }

            if (hasPositive)
            {
                NaiveButtonType confirmType = options.Status switch
                {
                    NaiveStatus.Info => NaiveButtonType.Info,
                    NaiveStatus.Success => NaiveButtonType.Success,
                    NaiveStatus.Warning => NaiveButtonType.Warning,
                    NaiveStatus.Error => NaiveButtonType.Error,
                    _ => NaiveButtonType.Primary,
                };

                NaiveButton okButton = new NaiveButton(options.PositiveText!)
                    .Type(confirmType)
                    .Size(NaiveSize.Small);
                okButton.Click += () => onResult(true);
                footerRow.Add(okButton);
            }
        }

        if (isNativeDialog)
        {
            DockPanel nativeRoot = new() { LastChildFill = true };
            DockPanel.SetDock(headerPanel, Dock.Top);
            nativeRoot.Add(headerPanel);
            if (footerRow is not null)
            {
                DockPanel.SetDock(footerRow, Dock.Bottom);
                nativeRoot.Add(footerRow);
            }

            if (bodyElement is not null)
            {
                nativeRoot.Add(bodyElement);
            }

            Content = nativeRoot;
        }
        else
        {
            StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0 };
            root.Add(headerPanel);
            if (bodyElement is not null)
            {
                root.Add(bodyElement);
            }

            if (footerRow is not null)
            {
                root.Add(footerRow);
            }

            Content = root;
        }

        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Prevents pointer clicks inside the modal card from bubbling to the backdrop scrim.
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
    /// Refreshes title, message, and icon colors on theme switch.
    /// </summary>
    /// <param name="oldTheme">
    /// Previous theme.
    /// </param>
    /// <param name="newTheme">
    /// New active theme.
    /// </param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        ApplyThemeVisuals(newTheme);
    }

    /// <summary>
    /// Renders the elevated NaiveUI modal surface with drop shadow and 3px rounded corners.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        if (_isNativeDialog)
        {
            // Native OS dialog windows already supply native frame shadows; fill client area flat to avoid inner-shadow artifacts.
            context.FillRectangle(Bounds, palette.ModalBackground);
            return;
        }

        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        context.DrawBoxShadow(rect, radius, 28.0, palette.ShadowColor, 0.0, 10.0);
        context.FillRoundedRectangle(rect, radius, radius, palette.ModalBackground);
    }

    /// <summary>
    /// Synchronizes typography and status icon colors with the active Light/Dark palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _titleBlock.Foreground = palette.Text1;
        if (_messageBlock is not null)
        {
            _messageBlock.Foreground = palette.Text2;
        }

        if (_statusIcon is not null)
        {
            _statusIcon.ColorOverride = palette.GetSemanticColor(_status);
        }
    }
}

/// <summary>
/// Full-window translucent scrim overlay hosting a centered <see cref="NaiveModalCardSurface"/>.
/// </summary>
internal sealed class NaiveModalOverlayHost : UserControl
{
    /// <summary>
    /// Whether clicking outside the modal card dismisses the modal.
    /// </summary>
    private readonly bool _maskClosable;

    /// <summary>
    /// Dismissal callback invoked on scrim click or Escape key press.
    /// </summary>
    private readonly Action _onDismiss;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveModalOverlayHost"/> class.
    /// </summary>
    /// <param name="card">
    /// Centered modal card surface.
    /// </param>
    /// <param name="maskClosable">
    /// Whether clicking the backdrop dismisses the modal.
    /// </param>
    /// <param name="onDismiss">
    /// Dismissal callback.
    /// </param>
    internal NaiveModalOverlayHost(NaiveModalCardSurface card, bool maskClosable, Action onDismiss)
    {
        _maskClosable = maskClosable;
        _onDismiss = onDismiss;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        Focusable = true;

        Content = card;
    }

    /// <summary>
    /// Dismisses the modal when clicking the translucent backdrop outside the card if <see cref="_maskClosable"/> is enabled.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!e.Handled && _maskClosable && e.Button == MouseButton.Left)
        {
            e.Handled = true;
            _onDismiss();
        }
    }

    /// <summary>
    /// Dismisses the modal when pressing the Escape key.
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

    /// <summary>
    /// Fills the entire window bounds with NaiveUI's translucent mask scrim.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        context.FillRectangle(Bounds, palette.MaskBackground);
    }
}

/// <summary>
/// Static entry point for showing NaiveUI modals and confirmation dialogs in either in-window <see cref="OverlayLayer"/>
/// mode or native OS <see cref="Window.ShowDialogAsync(Window)"/> mode.
/// </summary>
public static class NaiveModal
{
    /// <summary>
    /// Shows a NaiveUI modal configured by <paramref name="options"/> and resolves to <c>true</c> on confirm or <c>false</c> on cancel/dismiss.
    /// </summary>
    /// <param name="owner">
    /// Owner window whose <see cref="OverlayLayer"/> or dialog ownership hosts the modal.
    /// </param>
    /// <param name="options">
    /// Modal content, actions, status, and presentation mode.
    /// </param>
    /// <returns>
    /// A task completing with <c>true</c> when confirmed or <c>false</c> when cancelled/closed.
    /// </returns>
    public static Task<bool> ShowAsync(Window owner, NaiveModalOptions options)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(options);

        return options.Mode == NaiveModalMode.DialogWindow
            ? ShowDialogWindowAsync(owner, options)
            : ShowOverlayAsync(owner, options);
    }

    /// <summary>
    /// Convenience helper displaying a NaiveUI confirmation dialog with status styling.
    /// </summary>
    /// <param name="owner">
    /// Owner window.
    /// </param>
    /// <param name="title">
    /// Dialog title.
    /// </param>
    /// <param name="message">
    /// Dialog body message.
    /// </param>
    /// <param name="status">
    /// Semantic status icon and button accent.
    /// </param>
    /// <param name="positiveText">
    /// Confirm button text.
    /// </param>
    /// <param name="negativeText">
    /// Cancel button text.
    /// </param>
    /// <param name="mode">
    /// Presentation mode (defaults to in-window overlay).
    /// </param>
    /// <returns>
    /// A task completing with <c>true</c> when confirmed or <c>false</c> otherwise.
    /// </returns>
    public static Task<bool> ConfirmAsync(
        Window owner,
        string title,
        string message,
        NaiveStatus status = NaiveStatus.Warning,
        string? positiveText = null,
        string? negativeText = null,
        NaiveModalMode mode = NaiveModalMode.Overlay
    ) =>
        ShowAsync(
            owner,
            new NaiveModalOptions
            {
                Title = title,
                Message = message,
                Status = status,
                PositiveText = positiveText ?? NaiveI18n.Current.Confirm,
                NegativeText = negativeText ?? NaiveI18n.Current.Cancel,
                Mode = mode,
            }
        );

    /// <summary>
    /// Mounts the modal inside <paramref name="owner"/>'s <see cref="OverlayLayer"/> and resolves when closed.
    /// </summary>
    /// <param name="owner">
    /// Owner window.
    /// </param>
    /// <param name="options">
    /// Modal options.
    /// </param>
    /// <returns>
    /// Task resolving to the user's choice.
    /// </returns>
    private static Task<bool> ShowOverlayAsync(Window owner, NaiveModalOptions options)
    {
        TaskCompletionSource<bool> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        NaiveModalOverlayHost? overlayHost = null;

        void OnOwnerClosed() => Complete(false);

        void Complete(bool accepted)
        {
            owner.Closed -= OnOwnerClosed;
            if (overlayHost is not null && owner.OverlayLayer.Contains(overlayHost))
            {
                owner.OverlayLayer.Remove(overlayHost);
            }

            tcs.TrySetResult(accepted);
        }

        NaiveModalCardSurface card = new(options, Complete);
        overlayHost = new NaiveModalOverlayHost(card, options.MaskClosable, () => Complete(false));
        owner.Closed += OnOwnerClosed;
        owner.OverlayLayer.Add(overlayHost);
        overlayHost.Focus();

        return tcs.Task;
    }

    /// <summary>
    /// Opens a native OS modal dialog window styled with NaiveUI tokens via <see cref="Window.ShowDialogAsync(Window)"/>.
    /// </summary>
    /// <param name="owner">
    /// Owner window.
    /// </param>
    /// <param name="options">
    /// Modal options.
    /// </param>
    /// <returns>
    /// Task resolving to the user's choice.
    /// </returns>
    private static async Task<bool> ShowDialogWindowAsync(Window owner, NaiveModalOptions options)
    {
        bool result = false;
        double dialogWidth = options.Width
            ?? (
                options.Status == NaiveStatus.Default
                    ? NaiveTheme.Metrics.ModalWidth
                    : NaiveTheme.Metrics.DialogWidth
            );

        Window dialogWindow = new()
        {
            Title = options.Title,
            StartupLocation = WindowStartupLocation.CenterOwner,
            CanMinimize = false,
            CanMaximize = false,
            WindowSize = WindowSize.FitContentHeight(dialogWidth, 640.0),
        };
        NaiveTheme.ApplyTo(dialogWindow);
        dialogWindow.Background = NaiveTheme.CurrentPalette.ModalBackground;

        NaiveModalCardSurface surface = new(
            options with
            {
                IsClosable = false,
            },
            accepted =>
            {
                result = accepted;
                dialogWindow.Close();
            },
            isNativeDialog: true
        );
        dialogWindow.Content = surface;

        await dialogWindow.ShowDialogAsync(owner).ConfigureAwait(false);
        return result;
    }
}
