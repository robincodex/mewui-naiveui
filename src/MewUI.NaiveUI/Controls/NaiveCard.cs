using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI card container featuring Sketch-accurate header, body, optional footer, close button, and hover elevation.
/// </summary>
/// <remarks>
/// Mirrors <c>通用/卡片</c> from the Sketch design library: 3px corner radius, 1px hairline border
/// (<c>#EFEFF5</c> Light / 24% white Dark), responsive padding per <see cref="NaiveSize"/>, and subtle hover shadow.
/// </remarks>
public class NaiveCard : UserControl
{
    /// <summary>
    /// Root vertical layout stacking the optional header, body content, and optional footer.
    /// </summary>
    private readonly StackPanel _rootStack;

    /// <summary>
    /// Header container row holding title, extra content, and optional close button.
    /// </summary>
    private readonly DockPanel _headerPanel;

    /// <summary>
    /// Title text block inside the card header.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Right-aligned slot inside the header for extra actions and the close button.
    /// </summary>
    private readonly StackPanel _headerRightStack;

    /// <summary>
    /// Optional close button rendered when <see cref="IsClosable"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveButton _closeButton;

    /// <summary>
    /// Host container for the user-supplied <see cref="HeaderExtra"/> element.
    /// </summary>
    private readonly ContentControl _headerExtraHost;

    /// <summary>
    /// Host container for the primary card body content.
    /// </summary>
    private readonly ContentControl _bodyHost;

    /// <summary>
    /// Optional divider separating body and footer sections.
    /// </summary>
    private readonly NaiveDivider _footerDivider;

    /// <summary>
    /// Host container for the optional card footer content.
    /// </summary>
    private readonly ContentControl _footerHost;

    /// <summary>
    /// Backing field for <see cref="CardSize"/>.
    /// </summary>
    private NaiveSize _cardSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="IsBordered"/>.
    /// </summary>
    private bool _isBordered = true;

    /// <summary>
    /// Backing field for <see cref="IsHoverable"/>.
    /// </summary>
    private bool _isHoverable;

    /// <summary>
    /// Backing field for <see cref="IsClosable"/>.
    /// </summary>
    private bool _isClosable;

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

        _titleBlock = new TextBlock
        {
            FontSize = 18.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _headerExtraHost = new ContentControl { VerticalAlignment = VerticalAlignment.Center };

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

        _headerPanel = new DockPanel { LastChildFill = true, IsVisible = false };
        DockPanel.SetDock(_headerRightStack, Dock.Right);
        _headerPanel.Add(_headerRightStack);
        _headerPanel.Add(_titleBlock);

        _bodyHost = new ContentControl();

        _footerDivider = new NaiveDivider
        {
            IsVisible = false,
            Margin = new Thickness(0, 12, 0, 12),
        };
        _footerHost = new ContentControl { IsVisible = false };

        _rootStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0 };
        _rootStack.Add(_headerPanel);
        _rootStack.Add(_bodyHost);
        _rootStack.Add(_footerDivider);
        _rootStack.Add(_footerHost);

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
    /// Gets or sets the card header title text.
    /// </summary>
    public string? Title
    {
        get => _titleBlock.Text;
        set
        {
            _titleBlock.Text = value ?? string.Empty;
            UpdateHeaderVisibility();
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
            UpdateHeaderVisibility();
        }
    }

    /// <summary>
    /// Gets or sets the main body content rendered inside the card.
    /// </summary>
    public Element? CardContent
    {
        get => _bodyHost.Content;
        set => _bodyHost.Content = value;
    }

    /// <summary>
    /// Gets or sets optional footer content displayed beneath a divider at the bottom of the card.
    /// </summary>
    public Element? Footer
    {
        get => _footerHost.Content;
        set
        {
            _footerHost.Content = value;
            bool hasFooter = value is not null;
            _footerDivider.IsVisible = hasFooter;
            _footerHost.IsVisible = hasFooter;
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
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the card elevates with a drop shadow when hovered.
    /// </summary>
    public bool IsHoverable
    {
        get => _isHoverable;
        set
        {
            _isHoverable = value;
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
            UpdateHeaderVisibility();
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
    /// Configures <see cref="IsHoverable"/> fluently.
    /// </summary>
    /// <param name="hoverable">
    /// Whether to draw a shadow on pointer hover.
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
    /// Repaints hover shadow when the pointer enters a hoverable card.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (_isHoverable)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover shadow when the pointer leaves a hoverable card.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_isHoverable)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Renders the card surface, optional hover box shadow, and hairline border.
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

        if (_isHoverable && IsMouseOver)
        {
            context.DrawBoxShadow(rect, radius, 16.0, palette.ShadowColor, 0.0, 4.0);
        }

        context.FillRoundedRectangle(rect, radius, radius, palette.CardBackground);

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
    /// Synchronizes header visibility based on title, extra content, and close button state.
    /// </summary>
    private void UpdateHeaderVisibility()
    {
        bool visible =
            !string.IsNullOrWhiteSpace(_titleBlock.Text)
            || _headerExtraHost.Content is not null
            || _isClosable;
        _headerPanel.IsVisible = visible;
    }

    /// <summary>
    /// Updates card padding, title typography, and theme-dependent text colors.
    /// </summary>
    /// <param name="theme">
    /// Active theme instance.
    /// </param>
    private void ApplyMetricsAndColors(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _titleBlock.Foreground = palette.Text1;

        (Thickness pad, double titleSize, double headerBottomGap) = _cardSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => (new Thickness(16, 12, 16, 12), 16.0, 10.0),
            NaiveSize.Large => (new Thickness(28, 22, 28, 22), 20.0, 16.0),
            _ => (new Thickness(24, 18, 24, 18), 18.0, 14.0),
        };

        Padding = pad;
        _titleBlock.FontSize = titleSize;
        _headerPanel.Margin = new Thickness(0, 0, 0, headerBottomGap);
        InvalidateVisual();
    }
}
