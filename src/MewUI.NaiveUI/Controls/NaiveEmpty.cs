using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI empty state placeholder matching <c>n-empty</c> with four size tiers, minimalist vector tray icon,
/// customizable description, and <c>#icon</c>, <c>#description</c>, and <c>#extra</c> content slots.
/// </summary>
/// <remarks>
/// Mirrors <c>https://www.naiveui.com/zh-CN/components/empty</c>: centered vertical layout with a crisp
/// 28×28 normalized empty-tray outline icon, muted description text, and optional footer action content.
/// </remarks>
public class NaiveEmpty : UserControl
{
    /// <summary>
    /// Root vertical layout container centering icon, description, and extra footer content.
    /// </summary>
    private readonly StackPanel _rootStack;

    /// <summary>
    /// Host container holding either the default vector tray icon, a built-in <see cref="NaiveIcon"/>, or custom <see cref="IconContent"/>.
    /// </summary>
    private readonly ContentControl _iconHost;

    /// <summary>
    /// Default minimalist NaiveUI empty-tray vector icon control.
    /// </summary>
    private readonly NaiveEmptyTrayIcon _defaultIcon;

    /// <summary>
    /// Host container holding either the default description <see cref="TextBlock"/> or custom <see cref="DescriptionContent"/>.
    /// </summary>
    private readonly ContentControl _descriptionHost;

    /// <summary>
    /// Default description text block.
    /// </summary>
    private readonly TextBlock _descriptionText;

    /// <summary>
    /// Host container holding optional <see cref="ExtraContent"/> below the description.
    /// </summary>
    private readonly ContentControl _extraHost;

    /// <summary>
    /// Explicit custom description override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customDescription;

    /// <summary>
    /// Tracks whether this control is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="ShowDescription"/>.
    /// </summary>
    private bool _showDescription = true;

    /// <summary>
    /// Backing field for <see cref="ShowIcon"/>.
    /// </summary>
    private bool _showIcon = true;

    /// <summary>
    /// Backing field for <see cref="EmptySize"/>.
    /// </summary>
    private NaiveEmptySize _emptySize = NaiveEmptySize.Medium;

    /// <summary>
    /// Backing field for <see cref="Icon"/>.
    /// </summary>
    private NaiveIconKind _icon = NaiveIconKind.None;

    /// <summary>
    /// Backing field for <see cref="IconContent"/>.
    /// </summary>
    private Element? _iconContent;

    /// <summary>
    /// Backing field for <see cref="DescriptionContent"/>.
    /// </summary>
    private Element? _descriptionContent;

    /// <summary>
    /// Backing field for <see cref="ExtraContent"/>.
    /// </summary>
    private Element? _extraContent;

    /// <summary>
    /// Backing field for <see cref="IconColor"/>.
    /// </summary>
    private Color? _iconColor;

    /// <summary>
    /// Backing field for <see cref="DescriptionColor"/>.
    /// </summary>
    private Color? _descriptionColor;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveEmpty"/> class.
    /// </summary>
    public NaiveEmpty()
    {
        MinWidth = 0.0;
        MinHeight = 0.0;
        Padding = new Thickness(0);
        BorderThickness = 0.0;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        _defaultIcon = new NaiveEmptyTrayIcon();
        _iconHost = new ContentControl
        {
            Padding = new Thickness(0),
            BorderThickness = 0.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Content = _defaultIcon,
        };

        _descriptionText = new TextBlock
        {
            Text = Description,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
        };

        _descriptionHost = new ContentControl
        {
            Padding = new Thickness(0),
            BorderThickness = 0.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
            Content = _descriptionText,
        };

        _extraHost = new ContentControl
        {
            Padding = new Thickness(0),
            BorderThickness = 0.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 0),
            IsVisible = false,
        };

        _rootStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 0.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _rootStack.Add(_iconHost);
        _rootStack.Add(_descriptionHost);
        _rootStack.Add(_extraHost);

        Content = _rootStack;
        ApplyMetricsAndTheme(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveEmpty"/> class with custom description text.
    /// </summary>
    /// <param name="description">
    /// Empty state description text.
    /// </param>
    public NaiveEmpty(string description)
        : this()
    {
        Description = description;
    }

    /// <summary>
    /// Gets or sets the empty state description text (defaults to <see cref="NaiveLocale.NoData"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Description
    {
        get => _customDescription ?? NaiveI18n.Current.NoData;
        set
        {
            _customDescription = value ?? string.Empty;
            _descriptionText.Text = _customDescription;
            SyncDescriptionSlot();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the description section is displayed (defaults to <c>true</c>).
    /// </summary>
    public bool ShowDescription
    {
        get => _showDescription;
        set
        {
            if (_showDescription != value)
            {
                _showDescription = value;
                SyncDescriptionSlot();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the icon section is displayed (defaults to <c>true</c>).
    /// </summary>
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            if (_showIcon != value)
            {
                _showIcon = value;
                SyncIconSlot();
                SyncDescriptionSlot();
            }
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI empty state size tier (<c>Small</c>, <c>Medium</c>, <c>Large</c>, or <c>Huge</c>).
    /// </summary>
    public NaiveEmptySize EmptySize
    {
        get => _emptySize;
        set
        {
            if (_emptySize != value)
            {
                _emptySize = value;
                ApplyMetricsAndTheme(Theme);
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional built-in <see cref="NaiveIconKind"/> overriding the default empty-tray glyph.
    /// </summary>
    public NaiveIconKind Icon
    {
        get => _icon;
        set
        {
            if (_icon != value)
            {
                _icon = value;
                SyncIconSlot();
            }
        }
    }

    /// <summary>
    /// Gets or sets custom icon content replacing the default icon (<c>#icon</c> slot).
    /// </summary>
    public Element? IconContent
    {
        get => _iconContent;
        set
        {
            _iconContent = value;
            SyncIconSlot();
        }
    }

    /// <summary>
    /// Gets or sets custom description content replacing plain <see cref="Description"/> text (<c>#description</c> slot).
    /// </summary>
    public Element? DescriptionContent
    {
        get => _descriptionContent;
        set
        {
            _descriptionContent = value;
            SyncDescriptionSlot();
        }
    }

    /// <summary>
    /// Gets or sets optional footer action content rendered below the description (<c>#extra</c> slot).
    /// </summary>
    public Element? ExtraContent
    {
        get => _extraContent;
        set
        {
            _extraContent = value;
            _extraHost.Content = value;
            _extraHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit tint color for the empty state icon.
    /// </summary>
    public Color? IconColor
    {
        get => _iconColor;
        set
        {
            _iconColor = value;
            ApplyMetricsAndTheme(Theme);
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit text color for the default description label.
    /// </summary>
    public Color? DescriptionColor
    {
        get => _descriptionColor;
        set
        {
            _descriptionColor = value;
            ApplyMetricsAndTheme(Theme);
        }
    }

    /// <summary>
    /// Configures <see cref="Description"/> fluently.
    /// </summary>
    /// <param name="description">
    /// Empty state description text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty SetDescription(string description)
    {
        Description = description;
        return this;
    }

    /// <summary>
    /// Configures <see cref="DescriptionContent"/> (<c>#description</c> slot) fluently.
    /// </summary>
    /// <param name="content">
    /// Custom description element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty SetDescription(Element? content)
    {
        DescriptionContent = content;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EmptySize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target empty state size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty SetSize(NaiveEmptySize size)
    {
        EmptySize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowDescription"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether description text is visible.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty WithDescription(bool show = true)
    {
        ShowDescription = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowIcon"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether the icon is visible.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty WithIcon(bool show = true)
    {
        ShowIcon = show;
        return this;
    }

    /// <summary>
    /// Configures a built-in <see cref="NaiveIconKind"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Vector icon kind.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty SetIcon(NaiveIconKind icon)
    {
        Icon = icon;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IconContent"/> (<c>#icon</c> slot) fluently.
    /// </summary>
    /// <param name="content">
    /// Custom icon element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty SetIcon(Element? content)
    {
        IconContent = content;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ExtraContent"/> (<c>#extra</c> slot) fluently.
    /// </summary>
    /// <param name="extra">
    /// Footer action element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveEmpty"/> instance.
    /// </returns>
    public NaiveEmpty SetExtra(Element? extra)
    {
        ExtraContent = extra;
        return this;
    }

    /// <summary>
    /// Resolves the icon square dimension in DIPs for <see cref="EmptySize"/>.
    /// </summary>
    /// <returns>
    /// Icon dimension in DIPs.
    /// </returns>
    internal double ResolveIconSize() =>
        _emptySize switch
        {
            NaiveEmptySize.Small => 34.0,
            NaiveEmptySize.Large => 46.0,
            NaiveEmptySize.Huge => 52.0,
            _ => 40.0,
        };

    /// <summary>
    /// Resolves the description font size in DIPs for <see cref="EmptySize"/>.
    /// </summary>
    /// <returns>
    /// Font size in DIPs.
    /// </returns>
    internal double ResolveFontSize() =>
        _emptySize switch
        {
            NaiveEmptySize.Small => 14.0,
            NaiveEmptySize.Large => 15.0,
            NaiveEmptySize.Huge => 16.0,
            _ => 14.0,
        };

    /// <summary>
    /// Updates icon and description colors when the active Light/Dark theme changes.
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
        ApplyMetricsAndTheme(newTheme);
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached to a visual root so default empty text updates live.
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
        if (newRoot is not null)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            ApplyLocale();
        }
        else if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }
    }

    /// <summary>
    /// Unsubscribes from <see cref="NaiveI18n.Changed"/> on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        base.OnDispose();
    }

    /// <summary>
    /// Handles runtime locale changes by refreshing default empty text when not explicitly overridden.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => ApplyLocale();

    /// <summary>
    /// Synchronizes the internal description label with the active locale when no custom description is set.
    /// </summary>
    private void ApplyLocale()
    {
        if (_customDescription is null)
        {
            _descriptionText.Text = Description;
            SyncDescriptionSlot();
        }
    }

    /// <summary>
    /// Applies size metrics and resolved theme colors to internal icon and description visuals.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyMetricsAndTheme(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        double iconSide = ResolveIconSize();
        double fontSize = ResolveFontSize();
        Color iconTint = _iconColor ?? palette.TextDisabled;

        _defaultIcon.IconSize = iconSide;
        _defaultIcon.StrokeColor = iconTint;
        _descriptionText.FontSize = fontSize;
        _descriptionText.Foreground = _descriptionColor ?? palette.Text3;

        SyncIconSlot();
        SyncDescriptionSlot();
    }

    /// <summary>
    /// Synchronizes <see cref="_iconHost"/> with custom <see cref="IconContent"/>, <see cref="Icon"/>, or <see cref="_defaultIcon"/>.
    /// </summary>
    private void SyncIconSlot()
    {
        _iconHost.IsVisible = _showIcon;
        if (!_showIcon)
        {
            return;
        }

        if (_iconContent is not null)
        {
            _iconHost.Content = _iconContent;
            return;
        }

        if (_icon != NaiveIconKind.None)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            _iconHost.Content = new NaiveIcon(_icon, ResolveIconSize())
            {
                ColorOverride = _iconColor ?? palette.TextDisabled,
            };
            return;
        }

        _iconHost.Content = _defaultIcon;
    }

    /// <summary>
    /// Synchronizes <see cref="_descriptionHost"/> visibility, margin, and content.
    /// </summary>
    private void SyncDescriptionSlot()
    {
        bool visible =
            _showDescription
            && (_descriptionContent is not null || !string.IsNullOrEmpty(Description));
        _descriptionHost.IsVisible = visible;
        _descriptionHost.Margin = _showIcon ? new Thickness(0, 8, 0, 0) : new Thickness(0);
        if (visible)
        {
            _descriptionHost.Content = _descriptionContent ?? _descriptionText;
        }
    }

    /// <summary>
    /// Pure-vector minimalist NaiveUI empty-tray icon rendered via <see cref="PathGeometry"/>.
    /// </summary>
    private sealed class NaiveEmptyTrayIcon : Control
    {
        /// <summary>
        /// Backing field for <see cref="IconSize"/>.
        /// </summary>
        private double _iconSize = 40.0;

        /// <summary>
        /// Backing field for <see cref="StrokeColor"/>.
        /// </summary>
        private Color _strokeColor = Color.FromHex("#C2C2C2");

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveEmptyTrayIcon"/> class.
        /// </summary>
        internal NaiveEmptyTrayIcon()
        {
            MinWidth = 0.0;
            MinHeight = 0.0;
            Padding = new Thickness(0);
            BorderThickness = 0.0;
        }

        /// <summary>
        /// Gets or sets the square icon dimension in DIPs.
        /// </summary>
        internal double IconSize
        {
            get => _iconSize;
            set
            {
                if (Math.Abs(_iconSize - value) > 0.01)
                {
                    _iconSize = Math.Max(16.0, value);
                    InvalidateMeasure();
                    InvalidateVisual();
                }
            }
        }

        /// <summary>
        /// Gets or sets the vector outline stroke color.
        /// </summary>
        internal Color StrokeColor
        {
            get => _strokeColor;
            set
            {
                if (_strokeColor != value)
                {
                    _strokeColor = value;
                    InvalidateVisual();
                }
            }
        }

        /// <summary>
        /// Measures the square icon bounds.
        /// </summary>
        /// <param name="availableSize">
        /// Available layout space.
        /// </param>
        /// <returns>
        /// Square icon size in DIPs.
        /// </returns>
        protected override Size MeasureContent(Size availableSize) => new(_iconSize, _iconSize);

        /// <summary>
        /// Renders the normalized 28×28 NaiveUI open empty-tray box outline.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            double side = Math.Min(Bounds.Width, Bounds.Height);
            if (side <= 0.0)
            {
                return;
            }

            double ox = Bounds.X + (Bounds.Width - side) * 0.5;
            double oy = Bounds.Y + (Bounds.Height - side) * 0.5;
            double s = side / 28.0;
            double stroke = Math.Max(1.4, 1.55 * s);

            // Outer rounded tray container box.
            Rect outerBox = new(ox + 2.5 * s, oy + 4.5 * s, 23.0 * s, 19.0 * s);
            context.DrawRoundedRectangle(outerBox, 3.0 * s, 3.0 * s, _strokeColor, stroke);

            // Inner recessed tray shelf path matching NaiveUI's minimalist empty icon.
            PathGeometry shelf = new();
            shelf.MoveTo(ox + 2.5 * s, oy + 15.8 * s);
            shelf.LineTo(ox + 9.4 * s, oy + 15.8 * s);
            shelf.LineTo(ox + 11.2 * s, oy + 19.0 * s);
            shelf.LineTo(ox + 16.8 * s, oy + 19.0 * s);
            shelf.LineTo(ox + 18.6 * s, oy + 15.8 * s);
            shelf.LineTo(ox + 25.5 * s, oy + 15.8 * s);
            context.DrawPath(shelf, _strokeColor, stroke);
        }
    }
}
