using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI alert banner matching <c>n-alert</c> with Default, Info, Success, Warning, and Error semantic styles,
/// custom <c>#header</c> / <c>#icon</c> / body slots, borderless mode, and VSync smooth dismiss animation.
/// </summary>
/// <remarks>
/// Mirrors <c>反馈/警示信息</c> in the Sketch design library with semantic pastel fills and borders in Light Mode
/// and translucent tinted surfaces in Dark Mode.
/// </remarks>
public class NaiveAlert : UserControl
{
    /// <summary>
    /// NaiveUI leave easing curve <c>cubic-bezier(0.4, 0, 1, 1)</c> for smooth dismiss fade-and-collapse.
    /// </summary>
    private static readonly Func<double, double> LeaveEasing = Easing.CubicBezier(
        0.4,
        0.0,
        1.0,
        1.0
    );

    /// <summary>
    /// Dismiss animation duration in milliseconds.
    /// </summary>
    private const double DismissDurationMs = 200.0;

    /// <summary>
    /// Root horizontal layout aligning the leading icon slot, text column, and optional close button.
    /// </summary>
    private readonly DockPanel _rootPanel;

    /// <summary>
    /// Leading icon host switching between the default semantic <see cref="_defaultIcon"/> and custom <see cref="IconContent"/>.
    /// </summary>
    private readonly ContentControl _iconHost;

    /// <summary>
    /// Default leading semantic vector icon displayed when <see cref="ShowIcon"/> is enabled and <see cref="IconContent"/> is <c>null</c>.
    /// </summary>
    private readonly NaiveIcon _defaultIcon;

    /// <summary>
    /// Vertical column holding the alert header/title, message, and custom content.
    /// </summary>
    private readonly StackPanel _textStack;

    /// <summary>
    /// Header host switching between <see cref="_titleBlock"/> and custom <see cref="HeaderContent"/>.
    /// </summary>
    private readonly ContentControl _headerHost;

    /// <summary>
    /// Title text block rendered in medium emphasis.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Description message text block.
    /// </summary>
    private readonly TextBlock _messageBlock;

    /// <summary>
    /// Optional custom body content container overriding or complementing <see cref="Message"/>.
    /// </summary>
    private readonly ContentControl _customContentHost;

    /// <summary>
    /// Optional close button rendered at the top-right corner when <see cref="IsClosable"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveButton _closeButton;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="ShowIcon"/>.
    /// </summary>
    private bool _showIcon = true;

    /// <summary>
    /// Backing field for <see cref="IsBordered"/>.
    /// </summary>
    private bool _isBordered = true;

    /// <summary>
    /// Backing field for <see cref="IsClosable"/>.
    /// </summary>
    private bool _isClosable;

    /// <summary>
    /// Backing field for <see cref="HeaderContent"/>.
    /// </summary>
    private Element? _headerContent;

    /// <summary>
    /// Backing field for <see cref="IconContent"/>.
    /// </summary>
    private Element? _iconContent;

    /// <summary>
    /// Active VSync dismiss animation clock, or <c>null</c> when idle.
    /// </summary>
    private AnimationClock? _dismissClock;

    /// <summary>
    /// Current vertical collapse scale in <c>[0, 1]</c> during close animation.
    /// </summary>
    private double _visibleScale = 1.0;

    /// <summary>
    /// Tracks whether this alert is attached to a live visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Occurs when the user initiates alert dismissal via the close button (mirrors <c>on-close</c>).
    /// </summary>
    public event Action? Closed;

    /// <summary>
    /// Occurs after the alert finishes its dismiss animation and becomes hidden (mirrors <c>on-after-leave</c>).
    /// </summary>
    public event Action? AfterLeave;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAlert"/> class.
    /// </summary>
    public NaiveAlert()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(16, 12, 16, 12);

        _defaultIcon = new NaiveIcon(NaiveIconKind.Info, 20.0);
        _iconHost = new ContentControl
        {
            Content = _defaultIcon,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 1, 12, 0),
        };

        _closeButton = new NaiveButton
        {
            Icon = NaiveIconKind.Close,
            IsQuaternary = true,
            ButtonSize = NaiveSize.Tiny,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(8, 0, 0, 0),
        };
        _closeButton.Click += HandleCloseClick;

        _titleBlock = new TextBlock
        {
            FontSize = 15.0,
            FontWeight = FontWeight.Medium,
            TextWrapping = TextWrapping.Wrap,
        };

        _headerHost = new ContentControl { Content = _titleBlock, IsVisible = false };

        _messageBlock = new TextBlock
        {
            FontSize = 14.0,
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false,
        };

        _customContentHost = new ContentControl { IsVisible = false };

        _textStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 4.0 };
        _textStack.Add(_headerHost);
        _textStack.Add(_messageBlock);
        _textStack.Add(_customContentHost);

        _rootPanel = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_iconHost, Dock.Left);
        DockPanel.SetDock(_closeButton, Dock.Right);
        _rootPanel.Add(_iconHost);
        _rootPanel.Add(_closeButton);
        _rootPanel.Add(_textStack);

        Content = _rootPanel;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAlert"/> class with title, message, and semantic status.
    /// </summary>
    /// <param name="title">
    /// Optional alert title.
    /// </param>
    /// <param name="message">
    /// Optional alert description message.
    /// </param>
    /// <param name="status">
    /// Semantic status color.
    /// </param>
    public NaiveAlert(
        string? title,
        string? message = null,
        NaiveStatus status = NaiveStatus.Default
    )
        : this()
    {
        Title = title;
        Message = message;
        Status = status;
    }

    /// <summary>
    /// Gets or sets the semantic status determining background fill, border, and icon.
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            ApplyThemeVisuals(Theme);
        }
    }

    /// <summary>
    /// Gets or sets the alert heading text.
    /// </summary>
    public string? Title
    {
        get => _titleBlock.Text;
        set
        {
            _titleBlock.Text = value ?? string.Empty;
            SyncHeaderVisibility();
        }
    }

    /// <summary>
    /// Gets or sets a custom header element overriding <see cref="Title"/> (mirrors NaiveUI <c>#header</c>).
    /// </summary>
    public Element? HeaderContent
    {
        get => _headerContent;
        set
        {
            if (!ReferenceEquals(_headerContent, value))
            {
                _headerContent = value;
                _headerHost.Content = value ?? _titleBlock;
                SyncHeaderVisibility();
            }
        }
    }

    /// <summary>
    /// Gets or sets a custom leading icon element overriding the default status icon (mirrors NaiveUI <c>#icon</c>).
    /// </summary>
    public Element? IconContent
    {
        get => _iconContent;
        set
        {
            if (!ReferenceEquals(_iconContent, value))
            {
                _iconContent = value;
                _iconHost.Content = value ?? _defaultIcon;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the descriptive message text.
    /// </summary>
    public string? Message
    {
        get => _messageBlock.Text;
        set
        {
            _messageBlock.Text = value ?? string.Empty;
            _messageBlock.IsVisible = !string.IsNullOrWhiteSpace(value);
            SyncIconAlignment();
        }
    }

    /// <summary>
    /// Gets or sets optional custom content rendered beneath the message text.
    /// </summary>
    public Element? AlertContent
    {
        get => _customContentHost.Content;
        set
        {
            _customContentHost.Content = value;
            _customContentHost.IsVisible = value is not null;
            SyncIconAlignment();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the leading semantic status icon is visible.
    /// </summary>
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            _showIcon = value;
            _iconHost.IsVisible = value;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the 1px alert border is drawn.
    /// </summary>
    public bool IsBordered
    {
        get => _isBordered;
        set
        {
            _isBordered = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether a dismissible close button is displayed.
    /// </summary>
    public bool IsClosable
    {
        get => _isClosable;
        set
        {
            _isClosable = value;
            _closeButton.IsVisible = value;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether closing animates smoothly via VSync <see cref="AnimationClock"/>.
    /// </summary>
    public bool AnimateClose { get; set; } = true;

    /// <summary>
    /// Gets or sets an optional guard invoked before closing; returning <c>false</c> cancels dismissal.
    /// </summary>
    public Func<bool>? BeforeClose { get; set; }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target semantic status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Title"/> fluently.
    /// </summary>
    /// <param name="title">
    /// Alert heading text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert SetTitle(string title)
    {
        Title = title;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderContent"/> fluently.
    /// </summary>
    /// <param name="header">
    /// Custom header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert SetHeader(Element? header)
    {
        HeaderContent = header;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IconContent"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Custom leading icon element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert SetIcon(Element? icon)
    {
        IconContent = icon;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Message"/> fluently.
    /// </summary>
    /// <param name="message">
    /// Alert body message.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert SetMessage(string message)
    {
        Message = message;
        return this;
    }

    /// <summary>
    /// Configures <see cref="AlertContent"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Custom body element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert SetContent(Element? content)
    {
        AlertContent = content;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowIcon"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the leading status icon.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert WithIcon(bool show)
    {
        ShowIcon = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsBordered"/> fluently.
    /// </summary>
    /// <param name="bordered">
    /// Whether to draw the 1px alert border.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert Bordered(bool bordered = true)
    {
        IsBordered = bordered;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClosable"/> fluently.
    /// </summary>
    /// <param name="closable">
    /// Whether the alert can be closed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAlert"/> instance.
    /// </returns>
    public NaiveAlert Closable(bool closable = true)
    {
        IsClosable = closable;
        return this;
    }

    /// <summary>
    /// Programmatically closes the alert (honoring <see cref="BeforeClose"/> and smooth close animation).
    /// </summary>
    public void Close() => HandleCloseClick();

    /// <summary>
    /// Restores a previously closed alert to visible full-opacity state.
    /// </summary>
    public void Restore()
    {
        StopDismissAnimation();
        _visibleScale = 1.0;
        Opacity = 1.0;
        IsVisible = true;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Scales alert height smoothly during the VSync dismiss transition.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Measured size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        Size natural = base.MeasureContent(availableSize);
        if (_visibleScale < 0.999)
        {
            return new Size(natural.Width, Math.Max(0.0, natural.Height * _visibleScale));
        }

        return natural;
    }

    /// <summary>
    /// Clips alert contents cleanly during the VSync close collapse transition.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        if (_visibleScale < 0.999)
        {
            context.Save();
            context.SetClip(Bounds);
            try
            {
                base.RenderSubtree(context);
            }
            finally
            {
                context.Restore();
            }

            return;
        }

        base.RenderSubtree(context);
    }

    /// <summary>
    /// Refreshes alert surface, text, and icon colors when the active MewUI theme changes.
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
    /// Renders the alert container's semantic fill and optional hairline border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        NaiveAlertColorSet colors = palette.GetAlertColors(_status);
        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = metrics.BorderRadius;

        context.FillRoundedRectangle(rect, radius, radius, colors.Background);

        if (_isBordered)
        {
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                colors.Border,
                metrics.BorderThickness,
                strokeInset: true
            );
        }
    }

    /// <summary>
    /// Tracks visual attachment and stops running dismiss animations on detach.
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
        _isAttached = newRoot is not null;
        if (!_isAttached)
        {
            StopDismissAnimation();
        }
    }

    /// <summary>
    /// Cleans up any active dismiss animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        StopDismissAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Evaluates <see cref="BeforeClose"/>, raises <see cref="Closed"/>, and animates or immediately hides the alert.
    /// </summary>
    private void HandleCloseClick()
    {
        if (!IsVisible || _dismissClock is not null)
        {
            return;
        }

        if (BeforeClose is not null && !BeforeClose())
        {
            return;
        }

        Closed?.Invoke();

        if (!AnimateClose || !Application.IsRunning || !_isAttached)
        {
            IsVisible = false;
            AfterLeave?.Invoke();
            return;
        }

        AnimationClock clock = new(TimeSpan.FromMilliseconds(DismissDurationMs), LeaveEasing)
        {
            TickCallback = p =>
            {
                double remain = Math.Clamp(1.0 - p, 0.0, 1.0);
                _visibleScale = remain;
                Opacity = remain;
                InvalidateMeasure();
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _dismissClock = null;
                _visibleScale = 1.0;
                Opacity = 1.0;
                IsVisible = false;
                InvalidateMeasure();
                AfterLeave?.Invoke();
            },
        };
        _dismissClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops any active dismiss clock.
    /// </summary>
    private void StopDismissAnimation()
    {
        if (_dismissClock is not null)
        {
            _dismissClock.Stop();
            _dismissClock = null;
        }
    }

    /// <summary>
    /// Updates header host visibility based on <see cref="HeaderContent"/> or <see cref="Title"/>.
    /// </summary>
    private void SyncHeaderVisibility()
    {
        _headerHost.IsVisible =
            _headerContent is not null || !string.IsNullOrWhiteSpace(_titleBlock.Text);
        SyncIconAlignment();
    }

    /// <summary>
    /// Centers the leading icon vertically for single-section alerts and top-aligns it for multi-section alerts.
    /// </summary>
    private void SyncIconAlignment()
    {
        int visibleParts =
            (_headerHost.IsVisible ? 1 : 0)
            + (_messageBlock.IsVisible ? 1 : 0)
            + (_customContentHost.IsVisible ? 1 : 0);
        bool singlePart = visibleParts <= 1;
        _iconHost.VerticalAlignment = singlePart ? VerticalAlignment.Center : VerticalAlignment.Top;
        _iconHost.Margin = singlePart ? new Thickness(0, 0, 12, 0) : new Thickness(0, 1, 12, 0);
    }

    /// <summary>
    /// Synchronizes icon kind, icon accent color, and typography colors with the active theme and status.
    /// </summary>
    /// <param name="theme">
    /// Active MewUI theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        NaiveAlertColorSet colors = palette.GetAlertColors(_status);

        _defaultIcon.Kind = NaiveIcons.FromStatus(_status);
        _defaultIcon.ColorOverride = colors.Accent;
        _titleBlock.Foreground = palette.Text1;
        _messageBlock.Foreground = palette.Text2;
        InvalidateVisual();
    }
}
