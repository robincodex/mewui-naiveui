using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a single collapsible section inside <see cref="NaiveCollapse"/>.
/// </summary>
public class NaiveCollapseItem : UserControl
{
    /// <summary>
    /// Clickable header toggle button displaying chevron and title.
    /// </summary>
    private readonly NaiveButton _headerButton;

    /// <summary>
    /// Body content wrapper toggled by <see cref="IsExpanded"/>.
    /// </summary>
    private readonly ContentControl _bodyHost;

    /// <summary>
    /// Trailing optional header extra host.
    /// </summary>
    private readonly ContentControl _extraHost;

    /// <summary>
    /// Backing field for <see cref="IsExpanded"/>.
    /// </summary>
    private bool _isExpanded;

    /// <summary>
    /// Occurs when the header is clicked requesting an expansion toggle.
    /// </summary>
    public event Action<NaiveCollapseItem>? HeaderClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapseItem"/> class.
    /// </summary>
    /// <param name="key">
    /// Unique panel key.
    /// </param>
    /// <param name="title">
    /// Header text.
    /// </param>
    /// <param name="content">
    /// Collapsible body element.
    /// </param>
    /// <param name="isExpanded">
    /// Initial expanded state.
    /// </param>
    public NaiveCollapseItem(
        string key,
        string title,
        Element? content = null,
        bool isExpanded = false
    )
    {
        Key = key;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _headerButton = new NaiveButton(title)
            .Quaternary()
            .Size(NaiveSize.Medium)
            .SetIcon(isExpanded ? NaiveIconKind.ChevronDown : NaiveIconKind.ChevronRight);
        _headerButton.HorizontalAlignment = HorizontalAlignment.Left;
        _headerButton.Click += () => HeaderClicked?.Invoke(this);

        _extraHost = new ContentControl { VerticalAlignment = VerticalAlignment.Center };

        DockPanel headerBar = new() { LastChildFill = true };
        DockPanel.SetDock(_extraHost, Dock.Right);
        headerBar.Add(_extraHost);
        headerBar.Add(_headerButton);

        _bodyHost = new ContentControl
        {
            Content = content,
            Padding = new Thickness(24, 6, 8, 12),
            IsVisible = isExpanded,
        };

        StackPanel stack = new() { Orientation = Orientation.Vertical, Spacing = 0 };
        stack.Add(headerBar);
        stack.Add(_bodyHost);
        stack.Add(new NaiveDivider { Margin = new Thickness(0, 4, 0, 4) });

        _isExpanded = isExpanded;
        Content = stack;
    }

    /// <summary>
    /// Gets the unique identifier of this panel.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets or sets the panel header title.
    /// </summary>
    public string Title
    {
        get => _headerButton.Text;
        set => _headerButton.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets an optional trailing element rendered on the right side of the header.
    /// </summary>
    public Element? HeaderExtra
    {
        get => _extraHost.Content;
        set => _extraHost.Content = value;
    }

    /// <summary>
    /// Gets or sets the collapsible body content.
    /// </summary>
    public Element? PanelContent
    {
        get => _bodyHost.Content;
        set => _bodyHost.Content = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the body content is currently expanded.
    /// </summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded != value)
            {
                _isExpanded = value;
                _bodyHost.IsVisible = value;
                _headerButton.Icon = value ? NaiveIconKind.ChevronDown : NaiveIconKind.ChevronRight;
            }
        }
    }
}

/// <summary>
/// NaiveUI collapsible panel container supporting multi-open and single-open accordion modes.
/// </summary>
/// <remarks>
/// Mirrors <c>通用/折叠面板</c> from the Sketch design library.
/// </remarks>
public class NaiveCollapse : UserControl
{
    /// <summary>
    /// Vertical stack hosting child <see cref="NaiveCollapseItem"/> sections.
    /// </summary>
    private readonly StackPanel _stack;

    /// <summary>
    /// Registered collapse items.
    /// </summary>
    private readonly List<NaiveCollapseItem> _items = [];

    /// <summary>
    /// Occurs whenever an item's expanded state changes.
    /// </summary>
    public event Action<string, bool>? ItemToggled;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapse"/> class.
    /// </summary>
    public NaiveCollapse()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0 };
        Content = _stack;
    }

    /// <summary>
    /// Gets or sets a value indicating whether only one panel may remain expanded at a time.
    /// </summary>
    public bool IsAccordion { get; set; }

    /// <summary>
    /// Gets the read-only list of collapse items.
    /// </summary>
    public IReadOnlyList<NaiveCollapseItem> Items => _items;

    /// <summary>
    /// Configures <see cref="IsAccordion"/> fluently.
    /// </summary>
    /// <param name="accordion">
    /// Whether to enforce single-item accordion behavior.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse Accordion(bool accordion = true)
    {
        IsAccordion = accordion;
        return this;
    }

    /// <summary>
    /// Appends a collapsible section fluently.
    /// </summary>
    /// <param name="key">
    /// Unique panel key.
    /// </param>
    /// <param name="title">
    /// Header title.
    /// </param>
    /// <param name="content">
    /// Body content.
    /// </param>
    /// <param name="isExpanded">
    /// Initial expanded state.
    /// </param>
    /// <param name="headerExtra">
    /// Optional trailing header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse AddItem(
        string key,
        string title,
        Element? content,
        bool isExpanded = false,
        Element? headerExtra = null
    )
    {
        NaiveCollapseItem item = new(key, title, content, isExpanded) { HeaderExtra = headerExtra };
        item.HeaderClicked += ToggleItem;
        _items.Add(item);
        _stack.Add(item);
        return this;
    }

    /// <summary>
    /// Toggles a panel by key, collapsing sibling panels when <see cref="IsAccordion"/> is enabled.
    /// </summary>
    /// <param name="key">
    /// Panel key to toggle.
    /// </param>
    public void Toggle(string key)
    {
        NaiveCollapseItem? item = _items.FirstOrDefault(i =>
            string.Equals(i.Key, key, StringComparison.Ordinal)
        );
        if (item is not null)
        {
            ToggleItem(item);
        }
    }

    /// <summary>
    /// Applies toggle semantics for a clicked collapse item.
    /// </summary>
    /// <param name="target">
    /// Clicked panel item.
    /// </param>
    private void ToggleItem(NaiveCollapseItem target)
    {
        bool nextState = !target.IsExpanded;
        if (IsAccordion && nextState)
        {
            foreach (NaiveCollapseItem other in _items)
            {
                if (!ReferenceEquals(other, target))
                {
                    other.IsExpanded = false;
                }
            }
        }

        target.IsExpanded = nextState;
        ItemToggled?.Invoke(target.Key, nextState);
    }
}
