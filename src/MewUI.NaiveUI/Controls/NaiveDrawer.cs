using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Configuration options for displaying a <see cref="NaiveDrawer"/> edge panel.
/// </summary>
public sealed record NaiveDrawerOptions
{
    /// <summary>
    /// Gets or sets the drawer header title.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the primary drawer body element.
    /// </summary>
    public Element? Content { get; init; }

    /// <summary>
    /// Gets or sets optional footer content docked at the bottom of the drawer.
    /// </summary>
    public Element? Footer { get; init; }

    /// <summary>
    /// Gets or sets the window edge where the drawer docks.
    /// </summary>
    public NaiveDrawerPlacement Placement { get; init; } = NaiveDrawerPlacement.Right;

    /// <summary>
    /// Gets or sets the drawer width (for Left/Right) or height (for Top/Bottom) in DIPs.
    /// </summary>
    public double Size { get; init; } = 380.0;

    /// <summary>
    /// Gets or sets a value indicating whether a header close button is displayed.
    /// </summary>
    public bool IsClosable { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether clicking the translucent backdrop closes the drawer.
    /// </summary>
    public bool MaskClosable { get; init; } = true;
}

/// <summary>
/// Handle representing an open <see cref="NaiveDrawer"/> overlay.
/// </summary>
public sealed class NaiveDrawerHandle
{
    /// <summary>
    /// Close callback removing the drawer from <see cref="OverlayLayer"/>.
    /// </summary>
    private readonly Action _close;

    /// <summary>
    /// Tracks whether the drawer has already been closed.
    /// </summary>
    private bool _isClosed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDrawerHandle"/> class.
    /// </summary>
    /// <param name="close">
    /// Close callback.
    /// </param>
    /// <param name="closedTask">
    /// Task completing once the drawer closes.
    /// </param>
    internal NaiveDrawerHandle(Action close, Task closedTask)
    {
        _close = close;
        ClosedTask = closedTask;
    }

    /// <summary>
    /// Gets a value indicating whether the drawer has closed.
    /// </summary>
    public bool IsClosed => _isClosed;

    /// <summary>
    /// Gets a task that completes when the drawer is dismissed.
    /// </summary>
    public Task ClosedTask { get; }

    /// <summary>
    /// Closes the drawer programmatically if still open.
    /// </summary>
    public void Close()
    {
        if (_isClosed)
        {
            return;
        }

        _isClosed = true;
        _close();
    }
}

/// <summary>
/// Docked edge panel surface rendered inside a <see cref="NaiveDrawerOverlayHost"/>.
/// </summary>
internal sealed class NaiveDrawerPanelSurface : UserControl
{
    /// <summary>
    /// Drawer header title block.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDrawerPanelSurface"/> class.
    /// </summary>
    /// <param name="options">
    /// Drawer visual options.
    /// </param>
    /// <param name="onClose">
    /// Close callback.
    /// </param>
    internal NaiveDrawerPanelSurface(NaiveDrawerOptions options, Action onClose)
    {
        switch (options.Placement)
        {
            case NaiveDrawerPlacement.Left:
                HorizontalAlignment = HorizontalAlignment.Left;
                VerticalAlignment = VerticalAlignment.Stretch;
                Width = options.Size;
                break;
            case NaiveDrawerPlacement.Top:
                HorizontalAlignment = HorizontalAlignment.Stretch;
                VerticalAlignment = VerticalAlignment.Top;
                Height = options.Size;
                break;
            case NaiveDrawerPlacement.Bottom:
                HorizontalAlignment = HorizontalAlignment.Stretch;
                VerticalAlignment = VerticalAlignment.Bottom;
                Height = options.Size;
                break;
            default:
                HorizontalAlignment = HorizontalAlignment.Right;
                VerticalAlignment = VerticalAlignment.Stretch;
                Width = options.Size;
                break;
        }

        DockPanel root = new() { LastChildFill = true };

        // Header bar.
        DockPanel headerBar = new()
        {
            LastChildFill = true,
            Padding = new Thickness(20, 16, 20, 16),
        };

        _titleBlock = new TextBlock
        {
            Text = options.Title,
            FontSize = 18.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (options.IsClosable)
        {
            NaiveButton closeBtn = new()
            {
                Icon = NaiveIconKind.Close,
                IsQuaternary = true,
                ButtonSize = NaiveSize.Tiny,
                VerticalAlignment = VerticalAlignment.Center,
            };
            closeBtn.Click += onClose;
            DockPanel.SetDock(closeBtn, Dock.Right);
            headerBar.Add(closeBtn);
        }

        headerBar.Add(_titleBlock);
        NaiveDivider headerDivider = new() { Height = 1.0, Margin = new Thickness(0) };

        DockPanel.SetDock(headerBar, Dock.Top);
        DockPanel.SetDock(headerDivider, Dock.Top);
        root.Add(headerBar);
        root.Add(headerDivider);

        if (options.Footer is not null)
        {
            ContentControl footerHost = new()
            {
                Content = options.Footer,
                Padding = new Thickness(20, 14, 20, 14),
            };
            NaiveDivider footerDivider = new() { Height = 1.0, Margin = new Thickness(0) };
            DockPanel.SetDock(footerHost, Dock.Bottom);
            DockPanel.SetDock(footerDivider, Dock.Bottom);
            root.Add(footerHost);
            root.Add(footerDivider);
        }

        ScrollViewer bodyScroll = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Padding = new Thickness(20, 16, 20, 16),
            Content = options.Content,
        };
        root.Add(bodyScroll);

        Content = root;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Prevents clicks inside the drawer panel from bubbling to the backdrop scrim.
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
    /// Refreshes title foreground color when the theme changes.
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
    /// Renders the elevated NaiveUI drawer background and drop shadow.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        context.DrawBoxShadow(Bounds, 0.0, 24.0, palette.ShadowColor, 0.0, 0.0);
        context.FillRectangle(Bounds, palette.ModalBackground);
    }

    /// <summary>
    /// Updates typography colors from the active palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        _titleBlock.Foreground = NaiveTheme.ResolvePalette(theme).Text1;
    }
}

/// <summary>
/// Full-window translucent backdrop hosting a docked <see cref="NaiveDrawerPanelSurface"/> with smooth
/// VSync edge slide-in/slide-out and backdrop fade animations.
/// </summary>
internal sealed class NaiveDrawerOverlayHost : UserControl
{
    /// <summary>
    /// NaiveUI enter easing curve matching CSS <c>cubic-bezier(0, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> EnterEasing = Easing.CubicBezier(
        0.0,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// NaiveUI leave easing curve matching CSS <c>cubic-bezier(0.4, 0, 1, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> LeaveEasing = Easing.CubicBezier(
        0.4,
        0.0,
        1.0,
        1.0
    );

    /// <summary>
    /// Hosted drawer panel sliding from its configured window edge.
    /// </summary>
    private readonly NaiveDrawerPanelSurface _panel;

    /// <summary>
    /// Docked edge controlling the slide-in/slide-out direction.
    /// </summary>
    private readonly NaiveDrawerPlacement _placement;

    /// <summary>
    /// Configured panel width (Left/Right) or height (Top/Bottom) in DIPs.
    /// </summary>
    private readonly double _panelSize;

    /// <summary>
    /// Whether clicking outside the drawer panel dismisses the drawer.
    /// </summary>
    private readonly bool _maskClosable;

    /// <summary>
    /// Dismissal callback.
    /// </summary>
    private readonly Action _onDismiss;

    /// <summary>
    /// Current animation progress in <c>[0, 1]</c>, where <c>0</c> is fully off-edge and <c>1</c> is fully open.
    /// </summary>
    private double _progress = 1.0;

    /// <summary>
    /// Indicates whether a close transition is already underway.
    /// </summary>
    private bool _isClosing;

    /// <summary>
    /// Active VSync animation clock driving open or close interpolation.
    /// </summary>
    private AnimationClock? _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDrawerOverlayHost"/> class.
    /// </summary>
    /// <param name="panel">
    /// Docked drawer panel.
    /// </param>
    /// <param name="placement">
    /// Window edge where the drawer slides from.
    /// </param>
    /// <param name="panelSize">
    /// Drawer panel width or height in DIPs.
    /// </param>
    /// <param name="maskClosable">
    /// Whether clicking the mask closes the drawer.
    /// </param>
    /// <param name="onDismiss">
    /// Close callback.
    /// </param>
    internal NaiveDrawerOverlayHost(
        NaiveDrawerPanelSurface panel,
        NaiveDrawerPlacement placement,
        double panelSize,
        bool maskClosable,
        Action onDismiss
    )
    {
        _panel = panel;
        _placement = placement;
        _panelSize = Math.Max(1.0, panelSize);
        _maskClosable = maskClosable;
        _onDismiss = onDismiss;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        Focusable = true;
        Content = panel;
    }

    /// <summary>
    /// Starts the smooth VSync slide-in and backdrop fade-in transition.
    /// </summary>
    internal void StartOpenAnimation()
    {
        StopClock();
        if (!Application.IsRunning)
        {
            _progress = 1.0;
            return;
        }

        _progress = 0.0;
        InvalidateArrange();
        InvalidateVisual();

        AnimationClock clock = new(TimeSpan.FromMilliseconds(260), EnterEasing)
        {
            TickCallback = p =>
            {
                _progress = Math.Clamp(p, 0.0, 1.0);
                InvalidateArrange();
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _progress = 1.0;
                _clock = null;
                InvalidateArrange();
                InvalidateVisual();
            },
        };
        _clock = clock;
        clock.Start();
    }

    /// <summary>
    /// Starts the smooth VSync slide-out and backdrop fade-out transition, invoking <paramref name="onCompleted"/> once hidden.
    /// </summary>
    /// <param name="onCompleted">
    /// Callback invoked when the drawer has finished sliding off-edge.
    /// </param>
    internal void StartCloseAnimation(Action onCompleted)
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        StopClock();

        if (!Application.IsRunning)
        {
            _progress = 0.0;
            onCompleted();
            return;
        }

        double startProgress = _progress;
        AnimationClock clock = new(TimeSpan.FromMilliseconds(220), LeaveEasing)
        {
            TickCallback = p =>
            {
                _progress = Math.Clamp(startProgress * (1.0 - p), 0.0, 1.0);
                InvalidateArrange();
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _progress = 0.0;
                _clock = null;
                onCompleted();
            },
        };
        _clock = clock;
        clock.Start();
    }

    /// <summary>
    /// Arranges the drawer panel offset outward from its docked window edge according to the active slide progress.
    /// </summary>
    /// <param name="bounds">
    /// Full overlay client bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        double hiddenFactor = 1.0 - _progress;
        double panelW = Math.Min(_panelSize, bounds.Width);
        double panelH = Math.Min(_panelSize, bounds.Height);

        Rect panelRect = _placement switch
        {
            NaiveDrawerPlacement.Left => new Rect(
                bounds.X - panelW * hiddenFactor,
                bounds.Y,
                panelW,
                bounds.Height
            ),
            NaiveDrawerPlacement.Top => new Rect(
                bounds.X,
                bounds.Y - panelH * hiddenFactor,
                bounds.Width,
                panelH
            ),
            NaiveDrawerPlacement.Bottom => new Rect(
                bounds.X,
                bounds.Bottom - panelH + panelH * hiddenFactor,
                bounds.Width,
                panelH
            ),
            _ => new Rect(
                bounds.Right - panelW + panelW * hiddenFactor,
                bounds.Y,
                panelW,
                bounds.Height
            ),
        };

        _panel.Arrange(panelRect);
    }

    /// <summary>
    /// Closes the drawer when the translucent backdrop is clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!e.Handled && !_isClosing && _maskClosable && e.Button == MouseButton.Left)
        {
            e.Handled = true;
            _onDismiss();
        }
    }

    /// <summary>
    /// Closes the drawer when pressing Escape.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!_isClosing && e.Key == Key.Escape)
        {
            e.Handled = true;
            _onDismiss();
        }
    }

    /// <summary>
    /// Draws the translucent backdrop scrim scaled by the active fade progress.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        Color maskColor = NaiveTheme.ResolvePalette(Theme).MaskBackground;
        byte alpha = (byte)Math.Round(maskColor.A * _progress);
        if (alpha > 0)
        {
            context.FillRectangle(Bounds, maskColor.WithAlpha(alpha));
        }
    }

    /// <summary>
    /// Stops any active drawer animation clock when detached from the visual tree.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <see langword="null"/> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is null)
        {
            StopClock();
        }
    }

    /// <summary>
    /// Stops any active drawer animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        StopClock();
        base.OnDispose();
    }

    /// <summary>
    /// Immediately halts any active slide animation without invoking completion callbacks.
    /// </summary>
    internal void CancelAnimation()
    {
        _isClosing = true;
        _progress = 0.0;
        StopClock();
    }

    /// <summary>
    /// Stops and clears the active <see cref="AnimationClock"/> if running.
    /// </summary>
    private void StopClock()
    {
        if (_clock is not null)
        {
            _clock.Stop();
            _clock = null;
        }
    }
}

/// <summary>
/// Static entry point for displaying NaiveUI slide-over drawers inside a <see cref="Window"/>'s <see cref="OverlayLayer"/>.
/// </summary>
public static class NaiveDrawer
{
    /// <summary>
    /// Opens a NaiveUI drawer panel docked to the requested window edge.
    /// </summary>
    /// <param name="owner">
    /// Owner window whose <see cref="OverlayLayer"/> hosts the drawer.
    /// </param>
    /// <param name="options">
    /// Drawer placement, dimensions, title, body, and footer options.
    /// </param>
    /// <returns>
    /// A <see cref="NaiveDrawerHandle"/> providing programmatic closing and completion awaiting.
    /// </returns>
    public static NaiveDrawerHandle Show(Window owner, NaiveDrawerOptions options)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(options);

        TaskCompletionSource tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        NaiveDrawerOverlayHost? host = null;

        void OnOwnerClosed()
        {
            host?.CancelAnimation();
            FinalizeClose();
        }

        void FinalizeClose()
        {
            owner.Closed -= OnOwnerClosed;
            if (host is not null && owner.OverlayLayer.Contains(host))
            {
                owner.OverlayLayer.Remove(host);
            }

            tcs.TrySetResult();
        }

        void Close()
        {
            if (host is not null)
            {
                host.StartCloseAnimation(FinalizeClose);
            }
            else
            {
                FinalizeClose();
            }
        }

        NaiveDrawerPanelSurface panel = new(options, Close);
        host = new NaiveDrawerOverlayHost(
            panel,
            options.Placement,
            options.Size,
            options.MaskClosable,
            Close
        );
        owner.Closed += OnOwnerClosed;
        owner.OverlayLayer.Add(host);
        host.StartOpenAnimation();
        host.Focus();

        return new NaiveDrawerHandle(Close, tcs.Task);
    }
}
