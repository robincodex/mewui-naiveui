using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI structured content item matching <c>n-thing</c> with optional avatar, header, header-extra,
/// description, main body, footer, and action slots.
/// </summary>
/// <remarks>
/// Designed both for standalone rich cards/rows and as the primary body element inside <see cref="NaiveListItem"/>.
/// </remarks>
public class NaiveThing : UserControl
{
    /// <summary>
    /// Leading avatar slot host.
    /// </summary>
    private readonly ContentControl _avatarHost;

    /// <summary>
    /// Header title or custom header slot host.
    /// </summary>
    private readonly ContentControl _headerHost;

    /// <summary>
    /// Trailing header-extra slot host.
    /// </summary>
    private readonly ContentControl _headerExtraHost;

    /// <summary>
    /// Subtitle / description slot host.
    /// </summary>
    private readonly ContentControl _descriptionHost;

    /// <summary>
    /// Primary content body slot host.
    /// </summary>
    private readonly ContentControl _bodyHost;

    /// <summary>
    /// Optional footer slot host.
    /// </summary>
    private readonly ContentControl _footerHost;

    /// <summary>
    /// Optional bottom action bar slot host.
    /// </summary>
    private readonly ContentControl _actionHost;

    /// <summary>
    /// Header + description container placed beside the avatar.
    /// </summary>
    private readonly StackPanel _headerColumn;

    /// <summary>
    /// Lower body + footer + action container that shifts right when <see cref="ContentIndented"/> is <c>true</c>.
    /// </summary>
    private readonly StackPanel _lowerColumn;

    /// <summary>
    /// Backing field for <see cref="Title"/>.
    /// </summary>
    private string? _title;

    /// <summary>
    /// Backing field for <see cref="Description"/>.
    /// </summary>
    private string? _description;

    /// <summary>
    /// Backing field for <see cref="ContentIndented"/>.
    /// </summary>
    private bool _contentIndented;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveThing"/> class.
    /// </summary>
    /// <param name="title">
    /// Optional header title text.
    /// </param>
    /// <param name="description">
    /// Optional muted description text.
    /// </param>
    /// <param name="body">
    /// Optional main body element.
    /// </param>
    public NaiveThing(string? title = null, string? description = null, Element? body = null)
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _avatarHost = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0.0, 2.0, 12.0, 0.0),
            IsVisible = false,
        };

        _headerHost = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        _headerExtraHost = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12.0, 0.0, 0.0, 0.0),
            IsVisible = false,
        };

        DockPanel headerRow = new() { LastChildFill = true };
        DockPanel.SetDock(_headerExtraHost, Dock.Right);
        headerRow.Add(_headerExtraHost);
        headerRow.Add(_headerHost);

        _descriptionHost = new ContentControl
        {
            Margin = new Thickness(0.0, 2.0, 0.0, 0.0),
            IsVisible = false,
        };

        _headerColumn = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2.0 };
        _headerColumn.Add(headerRow);
        _headerColumn.Add(_descriptionHost);

        _bodyHost = new ContentControl
        {
            Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
            IsVisible = false,
        };
        _footerHost = new ContentControl
        {
            Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
            IsVisible = false,
        };
        _actionHost = new ContentControl
        {
            Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
            IsVisible = false,
        };

        _lowerColumn = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0.0 };
        _lowerColumn.Add(_bodyHost);
        _lowerColumn.Add(_footerHost);
        _lowerColumn.Add(_actionHost);

        DockPanel topRow = new() { LastChildFill = true };
        DockPanel.SetDock(_avatarHost, Dock.Left);
        topRow.Add(_avatarHost);
        topRow.Add(_headerColumn);

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0.0 };
        root.Add(topRow);
        root.Add(_lowerColumn);
        Content = root;

        Title = title;
        Description = description;
        BodyContent = body;
    }

    /// <summary>
    /// Gets or sets the header title text.
    /// </summary>
    public string? Title
    {
        get => _title;
        set
        {
            _title = value;
            _headerHost.Content = string.IsNullOrEmpty(value)
                ? null
                : new NaiveText(value).Strong();
        }
    }

    /// <summary>
    /// Gets or sets a custom header element replacing <see cref="Title"/> (mirrors <c>#header</c>).
    /// </summary>
    public Element? HeaderContent
    {
        get => _headerHost.Content;
        set => _headerHost.Content = value;
    }

    /// <summary>
    /// Gets or sets a trailing element aligned to the right of the header (mirrors <c>#header-extra</c>).
    /// </summary>
    public Element? HeaderExtra
    {
        get => _headerExtraHost.Content;
        set
        {
            _headerExtraHost.Content = value;
            _headerExtraHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets a leading avatar element (mirrors <c>#avatar</c>).
    /// </summary>
    public Element? Avatar
    {
        get => _avatarHost.Content;
        set
        {
            _avatarHost.Content = value;
            _avatarHost.IsVisible = value is not null;
            SyncIndentation();
        }
    }

    /// <summary>
    /// Gets or sets the muted description subtitle text.
    /// </summary>
    public string? Description
    {
        get => _description;
        set
        {
            _description = value;
            _descriptionHost.Content = string.IsNullOrEmpty(value)
                ? null
                : new NaiveText(value).SetDepth(NaiveTypographyDepth.Depth3);
            _descriptionHost.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    /// <summary>
    /// Gets or sets a custom description element (mirrors <c>#description</c>).
    /// </summary>
    public Element? DescriptionContent
    {
        get => _descriptionHost.Content;
        set
        {
            _descriptionHost.Content = value;
            _descriptionHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets the main content body element.
    /// </summary>
    public Element? BodyContent
    {
        get => _bodyHost.Content;
        set
        {
            _bodyHost.Content = value;
            _bodyHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional footer element (mirrors <c>#footer</c>).
    /// </summary>
    public Element? Footer
    {
        get => _footerHost.Content;
        set
        {
            _footerHost.Content = value;
            _footerHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional bottom action bar element (mirrors <c>#action</c>).
    /// </summary>
    public Element? Action
    {
        get => _actionHost.Content;
        set
        {
            _actionHost.Content = value;
            _actionHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether body, footer, and action align past the leading <see cref="Avatar"/> (mirrors <c>content-indented</c>).
    /// </summary>
    public bool ContentIndented
    {
        get => _contentIndented;
        set
        {
            if (_contentIndented != value)
            {
                _contentIndented = value;
                SyncIndentation();
            }
        }
    }

    /// <summary>
    /// Configures <see cref="Avatar"/> fluently.
    /// </summary>
    /// <param name="avatar">
    /// Avatar element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveThing"/> instance.
    /// </returns>
    public NaiveThing SetAvatar(Element? avatar)
    {
        Avatar = avatar;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderExtra"/> fluently.
    /// </summary>
    /// <param name="extra">
    /// Trailing header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveThing"/> instance.
    /// </returns>
    public NaiveThing SetHeaderExtra(Element? extra)
    {
        HeaderExtra = extra;
        return this;
    }

    /// <summary>
    /// Configures <see cref="DescriptionContent"/> fluently.
    /// </summary>
    /// <param name="description">
    /// Custom description element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveThing"/> instance.
    /// </returns>
    public NaiveThing SetDescriptionContent(Element? description)
    {
        DescriptionContent = description;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Footer"/> fluently.
    /// </summary>
    /// <param name="footer">
    /// Footer element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveThing"/> instance.
    /// </returns>
    public NaiveThing SetFooter(Element? footer)
    {
        Footer = footer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Action"/> fluently.
    /// </summary>
    /// <param name="action">
    /// Action bar element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveThing"/> instance.
    /// </returns>
    public NaiveThing SetAction(Element? action)
    {
        Action = action;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ContentIndented"/> fluently.
    /// </summary>
    /// <param name="indented">
    /// Whether lower slots indent past the avatar.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveThing"/> instance.
    /// </returns>
    public NaiveThing SetContentIndented(bool indented = true)
    {
        ContentIndented = indented;
        return this;
    }

    /// <summary>
    /// Synchronizes left indentation of <see cref="_lowerColumn"/> based on <see cref="ContentIndented"/> and avatar presence.
    /// </summary>
    private void SyncIndentation()
    {
        double indent = _contentIndented && _avatarHost.Content is not null ? 48.0 : 0.0;
        _lowerColumn.Margin = new Thickness(indent, 0.0, 0.0, 0.0);
    }
}

/// <summary>
/// Represents a single row inside <see cref="NaiveList"/> with optional <c>#prefix</c> and <c>#suffix</c> slots,
/// hover highlight, click support, and automatic top hairline divider.
/// </summary>
public class NaiveListItem : UserControl
{
    /// <summary>
    /// Prefix slot host docked on the left.
    /// </summary>
    private readonly ContentControl _prefixHost;

    /// <summary>
    /// Suffix slot host docked on the right.
    /// </summary>
    private readonly ContentControl _suffixHost;

    /// <summary>
    /// Main item content slot host filling the center.
    /// </summary>
    private readonly ContentControl _mainHost;

    /// <summary>
    /// Parent <see cref="NaiveList"/> container supplying hoverable/clickable/divider configuration.
    /// </summary>
    private NaiveList? _ownerList;

    /// <summary>
    /// Indicates whether a 1px hairline divider is rendered along the top edge of this item.
    /// </summary>
    private bool _showTopDivider;

    /// <summary>
    /// Occurs when this list item is clicked while clickable.
    /// </summary>
    public event Action<NaiveListItem>? Clicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveListItem"/> class.
    /// </summary>
    /// <param name="content">
    /// Main row content (such as a <see cref="NaiveThing"/> or <see cref="NaiveText"/>).
    /// </param>
    /// <param name="prefix">
    /// Optional leading slot element.
    /// </param>
    /// <param name="suffix">
    /// Optional trailing slot element.
    /// </param>
    public NaiveListItem(Element? content = null, Element? prefix = null, Element? suffix = null)
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(16.0, 12.0, 16.0, 12.0);

        _prefixHost = new ContentControl
        {
            Content = prefix,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0.0, 0.0, 16.0, 0.0),
            IsVisible = prefix is not null,
        };

        _suffixHost = new ContentControl
        {
            Content = suffix,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16.0, 0.0, 0.0, 0.0),
            IsVisible = suffix is not null,
        };

        _mainHost = new ContentControl
        {
            Content = content,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        DockPanel row = new() { LastChildFill = true };
        DockPanel.SetDock(_prefixHost, Dock.Left);
        DockPanel.SetDock(_suffixHost, Dock.Right);
        row.Add(_prefixHost);
        row.Add(_suffixHost);
        row.Add(_mainHost);
        Content = row;
    }

    /// <summary>
    /// Gets or sets an optional leading prefix element (mirrors <c>#prefix</c>).
    /// </summary>
    public Element? Prefix
    {
        get => _prefixHost.Content;
        set
        {
            _prefixHost.Content = value;
            _prefixHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional trailing suffix element (mirrors <c>#suffix</c>).
    /// </summary>
    public Element? Suffix
    {
        get => _suffixHost.Content;
        set
        {
            _suffixHost.Content = value;
            _suffixHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets the main content hosted in the center of this list item.
    /// </summary>
    public Element? ItemContent
    {
        get => _mainHost.Content;
        set => _mainHost.Content = value;
    }

    /// <summary>
    /// Binds this item to its owning <see cref="NaiveList"/> and updates divider and padding styling.
    /// </summary>
    /// <param name="owner">
    /// Owning list container, or <c>null</c> when detached.
    /// </param>
    /// <param name="showTopDivider">
    /// Whether to draw a 1px top hairline separator.
    /// </param>
    /// <param name="bordered">
    /// Whether the parent list is bordered (adjusting horizontal padding).
    /// </param>
    internal void AttachToList(NaiveList? owner, bool showTopDivider, bool bordered)
    {
        _ownerList = owner;
        _showTopDivider = showTopDivider;
        Padding = bordered
            ? new Thickness(20.0, 12.0, 20.0, 12.0)
            : new Thickness(12.0, 12.0, 12.0, 12.0);
        Cursor = (owner?.Clickable ?? false) ? CursorType.Hand : CursorType.Arrow;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Renders hover highlight background (when <see cref="NaiveList.Hoverable"/> is enabled) and optional 1px top hairline divider.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        if ((_ownerList?.Hoverable ?? false) && IsMouseOver)
        {
            context.FillRectangle(Bounds, palette.HoverBackground);
        }

        if (_showTopDivider && Bounds.Width > 0.0)
        {
            context.FillRectangle(new Rect(Bounds.X, Bounds.Y, Bounds.Width, 1.0), palette.Divider);
        }
    }

    /// <summary>
    /// Ensures the full row receives hover and click events even over empty horizontal whitespace.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Hit visual element within this row, or <c>null</c>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !IsHitTestVisible || !Bounds.Contains(point))
        {
            return null;
        }

        return base.OnHitTest(point) ?? this;
    }

    /// <summary>
    /// Repaints hover highlight on pointer enter.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (_ownerList?.Hoverable ?? false)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover highlight on pointer leave.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_ownerList?.Hoverable ?? false)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Raises <see cref="Clicked"/> and notifies the parent list when <see cref="NaiveList.Clickable"/> is enabled.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if ((_ownerList?.Clickable ?? false) && e.Button == MouseButton.Left)
        {
            e.Handled = true;
            Clicked?.Invoke(this);
            _ownerList?.NotifyItemClicked(this);
        }
    }
}

/// <summary>
/// NaiveUI structured list container matching <c>n-list</c> with bordered card chrome,
/// optional header/footer slots, hoverable &amp; clickable rows, and 1px hairline item dividers.
/// </summary>
public class NaiveList : UserControl
{
    /// <summary>
    /// Optional header slot host.
    /// </summary>
    private readonly ContentControl _headerHost;

    /// <summary>
    /// Vertical stack containing child <see cref="NaiveListItem"/> rows.
    /// </summary>
    private readonly StackPanel _itemsStack;

    /// <summary>
    /// Optional footer slot host.
    /// </summary>
    private readonly ContentControl _footerHost;

    /// <summary>
    /// Structural 1px divider below the header slot.
    /// </summary>
    private readonly NaiveDivider _headerDivider;

    /// <summary>
    /// Structural 1px divider above the footer slot.
    /// </summary>
    private readonly NaiveDivider _footerDivider;

    /// <summary>
    /// Registered list items.
    /// </summary>
    private readonly List<NaiveListItem> _items = [];

    /// <summary>
    /// Backing field for <see cref="Bordered"/>.
    /// </summary>
    private bool _bordered;

    /// <summary>
    /// Backing field for <see cref="ShowDivider"/>.
    /// </summary>
    private bool _showDivider = true;

    /// <summary>
    /// Backing field for <see cref="Hoverable"/>.
    /// </summary>
    private bool _hoverable;

    /// <summary>
    /// Backing field for <see cref="Clickable"/>.
    /// </summary>
    private bool _clickable;

    /// <summary>
    /// Occurs when a list item is clicked while <see cref="Clickable"/> is <c>true</c>.
    /// </summary>
    public event Action<int, NaiveListItem>? ItemClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveList"/> class.
    /// </summary>
    public NaiveList()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _headerHost = new ContentControl
        {
            Padding = new Thickness(12.0, 12.0, 12.0, 12.0),
            IsVisible = false,
        };
        _headerDivider = new NaiveDivider
        {
            Height = 1.0,
            Margin = new Thickness(0.0),
            IsVisible = false,
        };

        _itemsStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0.0 };

        _footerDivider = new NaiveDivider
        {
            Height = 1.0,
            Margin = new Thickness(0.0),
            IsVisible = false,
        };
        _footerHost = new ContentControl
        {
            Padding = new Thickness(12.0, 12.0, 12.0, 12.0),
            IsVisible = false,
        };

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0.0 };
        root.Add(_headerHost);
        root.Add(_headerDivider);
        root.Add(_itemsStack);
        root.Add(_footerDivider);
        root.Add(_footerHost);
        Content = root;
    }

    /// <summary>
    /// Gets or sets a value indicating whether an outer 1px rounded border frame is drawn (mirrors <c>bordered</c>).
    /// </summary>
    public bool Bordered
    {
        get => _bordered;
        set
        {
            if (_bordered != value)
            {
                _bordered = value;
                SyncAppearance();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether 1px hairline dividers are drawn between items, header, and footer (mirrors <c>show-divider</c>).
    /// </summary>
    public bool ShowDivider
    {
        get => _showDivider;
        set
        {
            if (_showDivider != value)
            {
                _showDivider = value;
                SyncAppearance();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether rows highlight on pointer hover (mirrors <c>hoverable</c>).
    /// </summary>
    public bool Hoverable
    {
        get => _hoverable;
        set
        {
            if (_hoverable != value)
            {
                _hoverable = value;
                SyncAppearance();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether rows display a hand cursor and fire <see cref="ItemClicked"/> on click (mirrors <c>clickable</c>).
    /// </summary>
    public bool Clickable
    {
        get => _clickable;
        set
        {
            if (_clickable != value)
            {
                _clickable = value;
                SyncAppearance();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional list header element (mirrors <c>#header</c>).
    /// </summary>
    public Element? Header
    {
        get => _headerHost.Content;
        set
        {
            _headerHost.Content = value;
            _headerHost.IsVisible = value is not null;
            SyncAppearance();
        }
    }

    /// <summary>
    /// Gets or sets an optional list footer element (mirrors <c>#footer</c>).
    /// </summary>
    public Element? Footer
    {
        get => _footerHost.Content;
        set
        {
            _footerHost.Content = value;
            _footerHost.IsVisible = value is not null;
            SyncAppearance();
        }
    }

    /// <summary>
    /// Gets the read-only list of items.
    /// </summary>
    public IReadOnlyList<NaiveListItem> Items => _items;

    /// <summary>
    /// Configures <see cref="Bordered"/> fluently.
    /// </summary>
    /// <param name="bordered">
    /// Whether to draw the outer list border.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetBordered(bool bordered = true)
    {
        Bordered = bordered;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowDivider"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to render item dividers.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetShowDivider(bool show)
    {
        ShowDivider = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Hoverable"/> fluently.
    /// </summary>
    /// <param name="hoverable">
    /// Whether rows highlight on hover.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetHoverable(bool hoverable = true)
    {
        Hoverable = hoverable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Clickable"/> fluently.
    /// </summary>
    /// <param name="clickable">
    /// Whether rows are clickable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetClickable(bool clickable = true)
    {
        Clickable = clickable;
        return this;
    }

    /// <summary>
    /// Sets a text header fluently.
    /// </summary>
    /// <param name="title">
    /// Header title text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetHeader(string title)
    {
        Header = new NaiveText(title).Strong();
        return this;
    }

    /// <summary>
    /// Sets a custom header element fluently.
    /// </summary>
    /// <param name="header">
    /// Custom header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetHeader(Element? header)
    {
        Header = header;
        return this;
    }

    /// <summary>
    /// Sets a text footer fluently.
    /// </summary>
    /// <param name="text">
    /// Footer text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetFooter(string text)
    {
        Footer = new NaiveText(text).SetDepth(NaiveTypographyDepth.Depth3);
        return this;
    }

    /// <summary>
    /// Sets a custom footer element fluently.
    /// </summary>
    /// <param name="footer">
    /// Custom footer element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList SetFooter(Element? footer)
    {
        Footer = footer;
        return this;
    }

    /// <summary>
    /// Appends a <see cref="NaiveListItem"/> fluently.
    /// </summary>
    /// <param name="item">
    /// List item to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList AddItem(NaiveListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        _itemsStack.Add(item);
        SyncAppearance();
        return this;
    }

    /// <summary>
    /// Appends a new <see cref="NaiveListItem"/> wrapping <paramref name="content"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Main row content.
    /// </param>
    /// <param name="prefix">
    /// Optional leading prefix slot.
    /// </param>
    /// <param name="suffix">
    /// Optional trailing suffix slot.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveList"/> instance.
    /// </returns>
    public NaiveList AddItem(Element content, Element? prefix = null, Element? suffix = null) =>
        AddItem(new NaiveListItem(content, prefix, suffix));

    /// <summary>
    /// Removes all items from the list.
    /// </summary>
    public void ClearItems()
    {
        foreach (NaiveListItem item in _items)
        {
            item.AttachToList(null, showTopDivider: false, bordered: false);
        }

        _items.Clear();
        _itemsStack.Clear();
        SyncAppearance();
    }

    /// <summary>
    /// Raises <see cref="ItemClicked"/> for a clicked child item.
    /// </summary>
    /// <param name="item">
    /// Clicked list item.
    /// </param>
    internal void NotifyItemClicked(NaiveListItem item)
    {
        int index = _items.IndexOf(item);
        if (index >= 0)
        {
            ItemClicked?.Invoke(index, item);
        }
    }

    /// <summary>
    /// Renders the card background and 1px rounded outer border when <see cref="Bordered"/> is enabled.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (!_bordered)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        context.FillRoundedRectangle(Bounds, radius, radius, palette.CardBackground);
        context.DrawRoundedRectangle(
            Bounds,
            radius,
            radius,
            palette.Divider,
            1.0,
            strokeInset: true
        );
    }

    /// <summary>
    /// Synchronizes outer padding, header/footer dividers, and per-item divider/hover styling.
    /// </summary>
    private void SyncAppearance()
    {
        Padding = _bordered ? new Thickness(1.0) : new Thickness(0.0);
        Thickness slotPad = _bordered
            ? new Thickness(20.0, 12.0, 20.0, 12.0)
            : new Thickness(12.0, 12.0, 12.0, 12.0);
        _headerHost.Padding = slotPad;
        _footerHost.Padding = slotPad;

        _headerDivider.IsVisible = _showDivider && _headerHost.IsVisible && _items.Count > 0;
        _footerDivider.IsVisible = _showDivider && _footerHost.IsVisible && _items.Count > 0;

        for (int i = 0; i < _items.Count; i++)
        {
            _items[i]
                .AttachToList(this, showTopDivider: _showDivider && i > 0, bordered: _bordered);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }
}
