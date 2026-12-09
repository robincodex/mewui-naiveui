using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI alert banner supporting Default, Info, Success, Warning, and Error semantic styles, optional icons, and dismissal.
/// </summary>
/// <remarks>
/// Mirrors <c>反馈/警示信息</c> in the Sketch design library with semantic pastel fills and borders in Light Mode
/// and translucent tinted surfaces in Dark Mode.
/// </remarks>
public class NaiveAlert : UserControl
{
    /// <summary>
    /// Root horizontal layout aligning the leading icon, text column, and optional close button.
    /// </summary>
    private readonly DockPanel _rootPanel;

    /// <summary>
    /// Leading semantic vector icon displayed when <see cref="ShowIcon"/> is enabled.
    /// </summary>
    private readonly NaiveIcon _icon;

    /// <summary>
    /// Vertical column holding the alert title and message/custom content.
    /// </summary>
    private readonly StackPanel _textStack;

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
    /// Occurs when the user dismisses the alert via its close button.
    /// </summary>
    public event Action? Closed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAlert"/> class.
    /// </summary>
    public NaiveAlert()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(16, 12, 16, 12);

        _icon = new NaiveIcon(NaiveIconKind.Info, 20.0)
        {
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
            IsVisible = false,
        };

        _messageBlock = new TextBlock
        {
            FontSize = 14.0,
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false,
        };

        _customContentHost = new ContentControl { IsVisible = false };

        _textStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 4.0 };
        _textStack.Add(_titleBlock);
        _textStack.Add(_messageBlock);
        _textStack.Add(_customContentHost);

        _rootPanel = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_icon, Dock.Left);
        DockPanel.SetDock(_closeButton, Dock.Right);
        _rootPanel.Add(_icon);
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
            _titleBlock.IsVisible = !string.IsNullOrWhiteSpace(value);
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
            _icon.IsVisible = value;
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
    /// Hides the alert and notifies subscribers when the close button is clicked.
    /// </summary>
    private void HandleCloseClick()
    {
        IsVisible = false;
        Closed?.Invoke();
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

        _icon.Kind = NaiveIcons.FromStatus(_status);
        _icon.ColorOverride = colors.Accent;
        _titleBlock.Foreground = palette.Text1;
        _messageBlock.Foreground = palette.Text2;
        InvalidateVisual();
    }
}
