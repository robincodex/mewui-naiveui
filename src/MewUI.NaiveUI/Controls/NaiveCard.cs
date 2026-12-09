using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Configures independent divider segmentation modes for the content, footer, and action sections of a <see cref="NaiveCard"/>.
/// </summary>
/// <param name="Content">
/// Divider mode between the card header and main body content.
/// </param>
/// <param name="Footer">
/// Divider mode between the card body and footer section.
/// </param>
/// <param name="Action">
/// Divider mode above the bottom action bar.
/// </param>
public readonly record struct NaiveCardSegmented(
    NaiveCardSegmentMode Content = NaiveCardSegmentMode.None,
    NaiveCardSegmentMode Footer = NaiveCardSegmentMode.None,
    NaiveCardSegmentMode Action = NaiveCardSegmentMode.None
)
{
    /// <summary>
    /// Gets a preset with no section dividers.
    /// </summary>
    public static NaiveCardSegmented None { get; } = new();

    /// <summary>
    /// Gets a preset enabling full-bleed <see cref="NaiveCardSegmentMode.Hard"/> dividers on all sections.
    /// </summary>
    public static NaiveCardSegmented AllHard { get; } =
        new(NaiveCardSegmentMode.Hard, NaiveCardSegmentMode.Hard, NaiveCardSegmentMode.Hard);

    /// <summary>
    /// Gets a preset enabling padded <see cref="NaiveCardSegmentMode.Soft"/> dividers on all sections.
    /// </summary>
    public static NaiveCardSegmented AllSoft { get; } =
        new(NaiveCardSegmentMode.Soft, NaiveCardSegmentMode.Soft, NaiveCardSegmentMode.Soft);
}

/// <summary>
/// NaiveUI card container matching <c>n-card</c> with cover, custom header/header-extra, body, footer,
/// tinted action bar, hard/soft segmented dividers, embedded mode, closable header, and animated hover elevation.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>通用/卡片</c> and NaiveUI web <c>n-card</c>: 3px corner radius, 1px hairline border,
/// full-bleed cover and action surfaces seated cleanly inside the border, responsive padding per
/// <see cref="NaiveSize"/>, and VSync animated hover elevation shadow.
/// </remarks>
public class NaiveCard : UserControl
{
    /// <summary>
    /// NaiveUI standard transition curve matching CSS <c>cubic-bezier(0.4, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Root vertical layout stacking optional cover, header, body, footer, and action sections.
    /// </summary>
    private readonly StackPanel _rootStack;

    /// <summary>
    /// Full-bleed top cover host rendered flush against the top edge of the card.
    /// </summary>
    private readonly ContentControl _coverHost;

    /// <summary>
    /// Header container row holding title/custom header, extra content, and optional close button.
    /// </summary>
    private readonly DockPanel _headerPanel;

    /// <summary>
    /// Default title text block shown when <see cref="Header"/> is not overridden.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Host container for an optional custom <see cref="Header"/> element replacing <see cref="Title"/>.
    /// </summary>
    private readonly ContentControl _customHeaderHost;

    /// <summary>
    /// Right-aligned slot inside the header for extra actions and the close button.
    /// </summary>
    private readonly StackPanel _headerRightStack;

    /// <summary>
    /// Optional square close button rendered when <see cref="IsClosable"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveButton _closeButton;

    /// <summary>
    /// Host container for the user-supplied <see cref="HeaderExtra"/> element.
    /// </summary>
    private readonly ContentControl _headerExtraHost;

    /// <summary>
    /// Optional segmented divider between the header and body sections.
    /// </summary>
    private readonly NaiveDivider _contentDivider;

    /// <summary>
    /// Host container for the primary card body content.
    /// </summary>
    private readonly ContentControl _bodyHost;

    /// <summary>
    /// Optional segmented divider between the body and footer sections.
    /// </summary>
    private readonly NaiveDivider _footerDivider;

    /// <summary>
    /// Host container for the optional card footer content.
    /// </summary>
    private readonly ContentControl _footerHost;

    /// <summary>
    /// Optional segmented divider above the bottom action bar.
    /// </summary>
    private readonly NaiveDivider _actionDivider;

    /// <summary>
    /// Full-bleed bottom action surface with NaiveUI's subtle tinted footer bar background.
    /// </summary>
    private readonly NaiveCardActionSurface _actionSurface;

    /// <summary>
    /// Backing field for <see cref="CardSize"/>.
    /// </summary>
    private NaiveSize _cardSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="IsBordered"/>.
    /// </summary>
    private bool _isBordered = true;

    /// <summary>
    /// Backing field for <see cref="IsEmbedded"/>.
    /// </summary>
    private bool _isEmbedded;

    /// <summary>
    /// Backing field for <see cref="IsHoverable"/>.
    /// </summary>
    private bool _isHoverable;

    /// <summary>
    /// Backing field for <see cref="IsClosable"/>.
    /// </summary>
    private bool _isClosable;

    /// <summary>
    /// Backing field for <see cref="SegmentedOptions"/>.
    /// </summary>
    private NaiveCardSegmented _segmented = NaiveCardSegmented.None;

    /// <summary>
    /// Tracks whether this card is attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Current animated hover elevation progress in <c>[0, 1]</c>.
    /// </summary>
    private double _hoverProgress;

    /// <summary>
    /// Active VSync animation clock driving smooth hover shadow fade-in/out.
    /// </summary>
    private AnimationClock? _hoverClock;

    /// <summary>
    /// Occurs when the user clicks the card's close button.
    /// </summary>
    public event Action? Closed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCard"/> class.
    /// </summary>
    public NaiveCard()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _coverHost = new ContentControl { IsVisible = false };

        _titleBlock = new TextBlock
        {
            FontSize = 18.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _customHeaderHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _headerExtraHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _closeButton = new NaiveButton
        {
            Icon = NaiveIconKind.Close,
            IsQuaternary = true,
            ButtonSize = NaiveSize.Tiny,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _closeButton.Click += () => Closed?.Invoke();

        _headerRightStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _headerRightStack.Add(_headerExtraHost);
        _headerRightStack.Add(_closeButton);

        StackPanel headerLeftStack = new()
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        headerLeftStack.Add(_titleBlock);
        headerLeftStack.Add(_customHeaderHost);

        _headerPanel = new DockPanel { LastChildFill = true, IsVisible = false };
        DockPanel.SetDock(_headerRightStack, Dock.Right);
        _headerPanel.Add(_headerRightStack);
        _headerPanel.Add(headerLeftStack);

        _contentDivider = new NaiveDivider
        {
            IsVisible = false,
            Height = 1.0,
            Margin = new Thickness(0),
        };

        _bodyHost = new ContentControl { IsVisible = false };

        _footerDivider = new NaiveDivider
        {
            IsVisible = false,
            Height = 1.0,
            Margin = new Thickness(0),
        };

        _footerHost = new ContentControl { IsVisible = false };

        _actionDivider = new NaiveDivider
        {
            IsVisible = false,
            Height = 1.0,
            Margin = new Thickness(0),
        };

        _actionSurface = new NaiveCardActionSurface { IsVisible = false };

        _rootStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0 };
        _rootStack.Add(_coverHost);
        _rootStack.Add(_headerPanel);
        _rootStack.Add(_contentDivider);
        _rootStack.Add(_bodyHost);
        _rootStack.Add(_footerDivider);
        _rootStack.Add(_footerHost);
        _rootStack.Add(_actionDivider);
        _rootStack.Add(_actionSurface);

        Content = _rootStack;
        ApplyMetricsAndColors(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCard"/> class with an initial title.
    /// </summary>
    /// <param name="title">
    /// Card header title.
    /// </param>
    public NaiveCard(string title)
        : this()
    {
        Title = title;
    }

    /// <summary>
    /// Gets or sets the card header title text (displayed when <see cref="Header"/> is <c>null</c>).
    /// </summary>
    public string? Title
    {
        get => _titleBlock.Text;
        set
        {
            _titleBlock.Text = value ?? string.Empty;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom header element replacing the default <see cref="Title"/> text block.
    /// </summary>
    public Element? Header
    {
        get => _customHeaderHost.Content;
        set
        {
            _customHeaderHost.Content = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets an optional element placed at the trailing edge of the header.
    /// </summary>
    public Element? HeaderExtra
    {
        get => _headerExtraHost.Content;
        set
        {
            _headerExtraHost.Content = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets an optional full-bleed top cover element (such as an image or media banner).
    /// </summary>
    public Element? Cover
    {
        get => _coverHost.Content;
        set
        {
            _coverHost.Content = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets the main body content rendered inside the card.
    /// </summary>
    public Element? CardContent
    {
        get => _bodyHost.Content;
        set
        {
            _bodyHost.Content = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets optional footer content displayed beneath the card body.
    /// </summary>
    public Element? Footer
    {
        get => _footerHost.Content;
        set
        {
            _footerHost.Content = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets optional bottom action bar content rendered on NaiveUI's subtle tinted action strip.
    /// </summary>
    public Element? ActionContent
    {
        get => _actionSurface.ActionElement;
        set
        {
            _actionSurface.ActionElement = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets the card size tier controlling internal padding and header typography.
    /// </summary>
    public NaiveSize CardSize
    {
        get => _cardSize;
        set
        {
            _cardSize = value;
            ApplyMetricsAndColors(Theme);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the card draws a 1px hairline border.
    /// </summary>
    public bool IsBordered
    {
        get => _isBordered;
        set
        {
            _isBordered = value;
            ApplyMetricsAndColors(Theme);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the card uses NaiveUI's subtle embedded surface background.
    /// </summary>
    public bool IsEmbedded
    {
        get => _isEmbedded;
        set
        {
            _isEmbedded = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the card elevates with a smooth animated drop shadow on hover.
    /// </summary>
    public bool IsHoverable
    {
        get => _isHoverable;
        set
        {
            _isHoverable = value;
            if (!value)
            {
                StopHoverAnimation();
                _hoverProgress = 0.0;
            }

            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether a close button is shown in the header.
    /// </summary>
    public bool IsClosable
    {
        get => _isClosable;
        set
        {
            _isClosable = value;
            _closeButton.IsVisible = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Gets or sets the per-section hairline divider configuration (<see cref="NaiveCardSegmented"/>).
    /// </summary>
    public NaiveCardSegmented SegmentedOptions
    {
        get => _segmented;
        set
        {
            _segmented = value;
            UpdateSectionLayout();
        }
    }

    /// <summary>
    /// Configures <see cref="Title"/> fluently.
    /// </summary>
    /// <param name="title">
    /// Card header title.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetTitle(string title)
    {
        Title = title;
        return this;
    }

    /// <summary>
    /// Configures a custom <see cref="Header"/> element fluently.
    /// </summary>
    /// <param name="header">
    /// Custom header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetHeader(Element header)
    {
        Header = header;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderExtra"/> fluently.
    /// </summary>
    /// <param name="extra">
    /// Trailing header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetHeaderExtra(Element extra)
    {
        HeaderExtra = extra;
        return this;
    }

    /// <summary>
    /// Configures a full-bleed top <see cref="Cover"/> element fluently.
    /// </summary>
    /// <param name="cover">
    /// Top banner or image element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetCover(Element cover)
    {
        Cover = cover;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CardContent"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Card body element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Body(Element content)
    {
        CardContent = content;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Footer"/> fluently.
    /// </summary>
    /// <param name="footer">
    /// Card footer element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetFooter(Element footer)
    {
        Footer = footer;
        return this;
    }

    /// <summary>
    /// Configures the tinted bottom <see cref="ActionContent"/> bar fluently.
    /// </summary>
    /// <param name="action">
    /// Bottom action bar element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetAction(Element action)
    {
        ActionContent = action;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CardSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard SetSize(NaiveSize size)
    {
        CardSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsBordered"/> fluently.
    /// </summary>
    /// <param name="bordered">
    /// Whether to draw the card outline.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Bordered(bool bordered)
    {
        IsBordered = bordered;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsEmbedded"/> fluently for nested subtle-surface cards.
    /// </summary>
    /// <param name="embedded">
    /// Whether to use NaiveUI's embedded background fill.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Embedded(bool embedded = true)
    {
        IsEmbedded = embedded;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsHoverable"/> fluently.
    /// </summary>
    /// <param name="hoverable">
    /// Whether to animate an elevation shadow on pointer hover.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Hoverable(bool hoverable = true)
    {
        IsHoverable = hoverable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClosable"/> fluently.
    /// </summary>
    /// <param name="closable">
    /// Whether to display a close button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Closable(bool closable = true)
    {
        IsClosable = closable;
        return this;
    }

    /// <summary>
    /// Enables or disables full-bleed segmented dividers across all card sections fluently.
    /// </summary>
    /// <param name="segmented">
    /// <c>true</c> for <see cref="NaiveCardSegmented.AllHard"/>; <c>false</c> for <see cref="NaiveCardSegmented.None"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Segmented(bool segmented = true)
    {
        SegmentedOptions = segmented ? NaiveCardSegmented.AllHard : NaiveCardSegmented.None;
        return this;
    }

    /// <summary>
    /// Configures fine-grained per-section <see cref="NaiveCardSegmentMode"/> dividers fluently.
    /// </summary>
    /// <param name="content">
    /// Divider between header and body.
    /// </param>
    /// <param name="footer">
    /// Divider between body and footer.
    /// </param>
    /// <param name="action">
    /// Divider above the action bar.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCard"/> instance.
    /// </returns>
    public NaiveCard Segmented(
        NaiveCardSegmentMode content = NaiveCardSegmentMode.None,
        NaiveCardSegmentMode footer = NaiveCardSegmentMode.None,
        NaiveCardSegmentMode action = NaiveCardSegmentMode.None
    )
    {
        SegmentedOptions = new NaiveCardSegmented(content, footer, action);
        return this;
    }

    /// <summary>
    /// Tracks visual tree attachment and stops hover animations when detached.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        _isAttached = newRoot is not null;
        if (!_isAttached)
        {
            StopHoverAnimation();
            _hoverProgress = 0.0;
        }
    }

    /// <summary>
    /// Stops any active hover animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        StopHoverAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Refreshes card surface and title colors whenever the active MewUI theme changes.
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
        ApplyMetricsAndColors(newTheme);
    }

    /// <summary>
    /// Starts smooth hover shadow fade-in when the pointer enters a hoverable card.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (_isHoverable)
        {
            AnimateHover(1.0);
        }
    }

    /// <summary>
    /// Starts smooth hover shadow fade-out when the pointer leaves a hoverable card.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_isHoverable)
        {
            AnimateHover(0.0);
        }
    }

    /// <summary>
    /// Renders the card surface, animated hover box shadow, and optional 1px hairline border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = metrics.BorderRadius;

        if (_isHoverable && _hoverProgress > 0.005)
        {
            byte shadowAlpha = (byte)Math.Round(palette.ShadowColor.A * _hoverProgress);
            double blur = 10.0 + 8.0 * _hoverProgress;
            double offsetY = 1.0 + 3.0 * _hoverProgress;
            context.DrawBoxShadow(
                rect,
                radius,
                blur,
                palette.ShadowColor.WithAlpha(shadowAlpha),
                0.0,
                offsetY
            );
        }

        Color surfaceFill = _isEmbedded
            ? (palette.IsDark ? Color.FromHex("#141418") : Color.FromHex("#FAFAFC"))
            : palette.CardBackground;
        context.FillRoundedRectangle(rect, radius, radius, surfaceFill);

        if (_isBordered)
        {
            Color borderColor = palette.IsDark ? palette.Border : palette.Divider;
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                borderColor,
                metrics.BorderThickness,
                strokeInset: true
            );
        }
    }

    /// <summary>
    /// Animates <see cref="_hoverProgress"/> smoothly toward <paramref name="target"/> using NaiveUI's standard curve.
    /// </summary>
    /// <param name="target">
    /// Target progress (<c>1.0</c> hovered, <c>0.0</c> idle).
    /// </param>
    private void AnimateHover(double target)
    {
        StopHoverAnimation();
        if (!Application.IsRunning || !_isAttached)
        {
            _hoverProgress = target;
            InvalidateVisual();
            return;
        }

        double start = _hoverProgress;
        if (Math.Abs(target - start) < 0.001)
        {
            _hoverProgress = target;
            return;
        }

        AnimationClock clock = new(TimeSpan.FromMilliseconds(240), StandardEasing)
        {
            TickCallback = p =>
            {
                _hoverProgress = start + (target - start) * Math.Clamp(p, 0.0, 1.0);
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _hoverProgress = target;
                _hoverClock = null;
                InvalidateVisual();
            },
        };
        _hoverClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops and clears the active hover animation clock if running.
    /// </summary>
    private void StopHoverAnimation()
    {
        if (_hoverClock is not null)
        {
            _hoverClock.Stop();
            _hoverClock = null;
        }
    }

    /// <summary>
    /// Recomputes section visibilities, per-section paddings, and Hard/Soft divider margins.
    /// </summary>
    private void UpdateSectionLayout()
    {
        (double padX, double padY, double headerPadY, double titleSize) = ResolveCardMetrics();

        bool hasCover = _coverHost.Content is not null;
        bool hasCustomHeader = _customHeaderHost.Content is not null;
        bool hasTitle = !string.IsNullOrWhiteSpace(_titleBlock.Text);
        bool hasHeaderExtra = _headerExtraHost.Content is not null;
        bool hasHeader = hasCustomHeader || hasTitle || hasHeaderExtra || _isClosable;
        bool hasBody = _bodyHost.Content is not null;
        bool hasFooter = _footerHost.Content is not null;
        bool hasAction = _actionSurface.ActionElement is not null;

        _coverHost.IsVisible = hasCover;

        _titleBlock.IsVisible = hasTitle && !hasCustomHeader;
        _customHeaderHost.IsVisible = hasCustomHeader;
        _headerExtraHost.IsVisible = hasHeaderExtra;
        _headerPanel.IsVisible = hasHeader;

        bool showContentDivider =
            hasHeader && hasBody && _segmented.Content != NaiveCardSegmentMode.None;
        _contentDivider.IsVisible = showContentDivider;
        _contentDivider.Margin =
            _segmented.Content == NaiveCardSegmentMode.Soft
                ? new Thickness(padX, 0, padX, 0)
                : new Thickness(0);

        double headerBottom =
            showContentDivider ? headerPadY
            : (hasBody || hasFooter) ? Math.Round(headerPadY * 0.72)
            : headerPadY;
        _headerPanel.Padding = new Thickness(padX, headerPadY, padX, headerBottom);

        _bodyHost.IsVisible = hasBody;
        double bodyTop = !hasHeader || showContentDivider ? padY : 0.0;
        double bodyBottom =
            hasFooter && _segmented.Footer == NaiveCardSegmentMode.None
                ? Math.Round(padY * 0.72)
                : padY;
        _bodyHost.Padding = new Thickness(padX, bodyTop, padX, bodyBottom);

        bool showFooterDivider =
            hasFooter && (hasHeader || hasBody) && _segmented.Footer != NaiveCardSegmentMode.None;
        _footerDivider.IsVisible = showFooterDivider;
        _footerDivider.Margin =
            _segmented.Footer == NaiveCardSegmentMode.Soft
                ? new Thickness(padX, 0, padX, 0)
                : new Thickness(0);

        _footerHost.IsVisible = hasFooter;
        double footerTop = showFooterDivider ? padY : 0.0;
        _footerHost.Padding = new Thickness(padX, footerTop, padX, padY);

        bool showActionDivider =
            hasAction
            && (hasHeader || hasBody || hasFooter)
            && _segmented.Action != NaiveCardSegmentMode.None;
        _actionDivider.IsVisible = showActionDivider;
        _actionDivider.Margin =
            _segmented.Action == NaiveCardSegmentMode.Soft
                ? new Thickness(padX, 0, padX, 0)
                : new Thickness(0);

        _actionSurface.IsVisible = hasAction;
        _actionSurface.Padding = new Thickness(
            padX,
            Math.Round(padY * 0.75),
            padX,
            Math.Round(padY * 0.75)
        );

        _titleBlock.FontSize = titleSize;
    }

    /// <summary>
    /// Updates card padding, title typography, border inset, and theme-dependent text colors.
    /// </summary>
    /// <param name="theme">
    /// Active theme instance.
    /// </param>
    private void ApplyMetricsAndColors(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _titleBlock.Foreground = palette.Text1;

        // Inset inner sections by 1px when bordered so full-bleed Cover and Action fills stay inside the hairline outline.
        Padding = _isBordered ? new Thickness(1) : new Thickness(0);
        UpdateSectionLayout();
        InvalidateVisual();
    }

    /// <summary>
    /// Resolves NaiveUI web <c>n-card</c> spacing and title typography for the active <see cref="CardSize"/>.
    /// </summary>
    /// <returns>
    /// Tuple of horizontal padding, content vertical padding, header vertical padding, and title font size.
    /// </returns>
    private (double PadX, double PadY, double HeaderPadY, double TitleSize) ResolveCardMetrics() =>
        _cardSize switch
        {
            NaiveSize.Tiny => (14.0, 12.0, 10.0, 15.0),
            NaiveSize.Small => (16.0, 14.0, 12.0, 16.0),
            NaiveSize.Large => (32.0, 24.0, 22.0, 18.0),
            _ => (24.0, 20.0, 18.0, 18.0),
        };

    /// <summary>
    /// Full-bleed bottom action strip inside <see cref="NaiveCard"/> rendered with NaiveUI's subtle tinted action fill.
    /// </summary>
    private sealed class NaiveCardActionSurface : UserControl
    {
        /// <summary>
        /// Gets or sets the hosted bottom action element.
        /// </summary>
        public Element? ActionElement
        {
            get => Content;
            set => Content = value;
        }

        /// <summary>
        /// Draws NaiveUI's subtle action bar surface with bottom-only rounded corners flush inside the card border.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            Color actionFill = palette.IsDark
                ? Color.FromArgb(15, 255, 255, 255)
                : Color.FromHex("#FAFAFC");
            double r = Math.Max(0.0, NaiveTheme.Metrics.BorderRadius - 1.0);
            Rect rect = Bounds;

            if (r <= 0.5)
            {
                context.FillRectangle(rect, actionFill);
                return;
            }

            // Round only bottom-left and bottom-right corners so top edge joins flush with the card body.
            PathGeometry path = new();
            path.MoveTo(rect.X, rect.Y);
            path.LineTo(rect.Right, rect.Y);
            path.LineTo(rect.Right, rect.Bottom - r);
            path.Arc(rect.Right - r, rect.Bottom - r, r, r, 0.0, Math.PI * 0.5, false);
            path.LineTo(rect.X + r, rect.Bottom);
            path.Arc(rect.X + r, rect.Bottom - r, r, r, Math.PI * 0.5, Math.PI, false);
            path.Close();
            context.FillPath(path, actionFill);
        }
    }
}
