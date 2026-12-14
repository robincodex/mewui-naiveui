using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specifies the layout orientation of <see cref="NaiveMenu"/>.
/// </summary>
public enum NaiveMenuMode
{
    /// <summary>
    /// Vertical sidebar navigation menu (default).
    /// </summary>
    Vertical,

    /// <summary>
    /// Horizontal top navigation bar with floating dropdown submenus.
    /// </summary>
    Horizontal,
}

/// <summary>
/// Specifies the structural role of a <see cref="NaiveMenuOption"/>.
/// </summary>
public enum NaiveMenuOptionType
{
    /// <summary>
    /// Standard selectable leaf item or expandable submenu parent.
    /// </summary>
    Item,

    /// <summary>
    /// Non-selectable section group header whose children are rendered inline beneath it (mirrors <c>type: 'group'</c>).
    /// </summary>
    Group,

    /// <summary>
    /// Horizontal 1px separator hairline between menu entries (mirrors <c>type: 'divider'</c>).
    /// </summary>
    Divider,
}

/// <summary>
/// Represents a navigable entry, submenu parent, item group, or divider inside <see cref="NaiveMenu"/>.
/// </summary>
public sealed class NaiveMenuOption
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMenuOption"/> class.
    /// </summary>
    /// <param name="key">
    /// Unique menu item key.
    /// </param>
    /// <param name="label">
    /// Display label.
    /// </param>
    /// <param name="icon">
    /// Optional leading vector icon.
    /// </param>
    /// <param name="disabled">
    /// Whether this item is disabled.
    /// </param>
    /// <param name="children">
    /// Optional nested submenu options.
    /// </param>
    /// <param name="type">
    /// Option structural type (<see cref="NaiveMenuOptionType.Item"/>, <see cref="NaiveMenuOptionType.Group"/>, or <see cref="NaiveMenuOptionType.Divider"/>).
    /// </param>
    /// <param name="extra">
    /// Optional trailing badge or shortcut text.
    /// </param>
    public NaiveMenuOption(
        string key,
        string label,
        NaiveIconKind icon = NaiveIconKind.None,
        bool disabled = false,
        IReadOnlyList<NaiveMenuOption>? children = null,
        NaiveMenuOptionType type = NaiveMenuOptionType.Item,
        string? extra = null
    )
    {
        Key = key;
        Label = label;
        Icon = icon;
        Disabled = disabled;
        Children = children ?? [];
        Type = type;
        Extra = extra;
    }

    /// <summary>
    /// Gets the unique option key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets the display label.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// Gets the optional leading icon.
    /// </summary>
    public NaiveIconKind Icon { get; }

    /// <summary>
    /// Gets a value indicating whether the item rejects selection.
    /// </summary>
    public bool Disabled { get; }

    /// <summary>
    /// Gets nested submenu or group children.
    /// </summary>
    public IReadOnlyList<NaiveMenuOption> Children { get; }

    /// <summary>
    /// Gets the structural option role.
    /// </summary>
    public NaiveMenuOptionType Type { get; }

    /// <summary>
    /// Gets optional trailing caption or shortcut text displayed on the right side of the row.
    /// </summary>
    public string? Extra { get; }

    /// <summary>
    /// Gets a value indicating whether this entry acts as an expandable submenu with child entries.
    /// </summary>
    public bool HasChildren => Type == NaiveMenuOptionType.Item && Children.Count > 0;

    /// <summary>
    /// Creates a non-selectable <see cref="NaiveMenuOptionType.Group"/> section header containing <paramref name="children"/>.
    /// </summary>
    /// <param name="key">
    /// Unique group key.
    /// </param>
    /// <param name="label">
    /// Section group title.
    /// </param>
    /// <param name="children">
    /// Group child entries.
    /// </param>
    /// <returns>
    /// Configured group option.
    /// </returns>
    public static NaiveMenuOption Group(
        string key,
        string label,
        IReadOnlyList<NaiveMenuOption> children
    ) => new(key, label, children: children, type: NaiveMenuOptionType.Group);

    /// <summary>
    /// Creates a horizontal 1px <see cref="NaiveMenuOptionType.Divider"/> menu separator.
    /// </summary>
    /// <param name="key">
    /// Unique divider key.
    /// </param>
    /// <returns>
    /// Configured divider option.
    /// </returns>
    public static NaiveMenuOption Divider(string key) =>
        new(key, string.Empty, type: NaiveMenuOptionType.Divider);
}

/// <summary>
/// NaiveUI navigation menu matching <c>n-menu</c> with Vertical &amp; Horizontal modes, Inverted dark surface,
/// accordion submenu expansion, item groups &amp; dividers, collapsed icon rail with floating popup submenus,
/// keyboard navigation, and ancestor auto-expansion (<see cref="ShowOption"/>).
/// </summary>
/// <remarks>
/// Mirrors <c>n-menu</c> from NaiveUI and <c>导航组件/菜单</c> / <c>导航组件/侧边导航</c> from the Sketch design library
/// with 42px row height, 3px active item radius, and soft emerald selection highlight.
/// </remarks>
public class NaiveMenu : Control
{
    /// <summary>
    /// Standard NaiveUI menu row height in DIPs from Sketch (<c>42px</c>).
    /// </summary>
    private const double RowHeight = 42.0;

    /// <summary>
    /// Group header row height in DIPs.
    /// </summary>
    private const double GroupRowHeight = 32.0;

    /// <summary>
    /// Divider row height in DIPs.
    /// </summary>
    private const double DividerRowHeight = 13.0;

    /// <summary>
    /// Vertical gap between menu rows in DIPs.
    /// </summary>
    private const double RowGap = 4.0;

    /// <summary>
    /// Horizontal gap between top-level horizontal menu items in DIPs.
    /// </summary>
    private const double HorizontalItemGap = 8.0;

    /// <summary>
    /// Inverted dark navy background matching NaiveUI's <c>inverted</c> menu surface (<c>#001428</c>).
    /// </summary>
    private static readonly Color InvertedBackground = Color.FromHex("#001428");

    /// <summary>
    /// Inverted resting foreground ink.
    /// </summary>
    private static readonly Color InvertedText = Color.FromArgb(204, 255, 255, 255);

    /// <summary>
    /// Inverted muted group/extra foreground ink.
    /// </summary>
    private static readonly Color InvertedMutedText = Color.FromArgb(128, 255, 255, 255);

    /// <summary>
    /// Inverted hover background pill.
    /// </summary>
    private static readonly Color InvertedHover = Color.FromArgb(28, 255, 255, 255);

    /// <summary>
    /// Internal flattened row metadata used for layout, rendering, and hit testing.
    /// </summary>
    /// <param name="Option">
    /// Backing menu option.
    /// </param>
    /// <param name="Depth">
    /// Nesting indentation level (0 for root items).
    /// </param>
    /// <param name="LocalRect">
    /// Local bounding rectangle for hit testing.
    /// </param>
    private readonly record struct FlattenedRow(NaiveMenuOption Option, int Depth, Rect LocalRect);

    /// <summary>
    /// Top-level menu options.
    /// </summary>
    private readonly List<NaiveMenuOption> _options = [];

    /// <summary>
    /// Expanded submenu keys.
    /// </summary>
    private readonly HashSet<string> _expandedKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Currently visible flattened rows cached across frames and rebuilt only when structure or width changes.
    /// </summary>
    private readonly List<FlattenedRow> _rows = [];

    /// <summary>
    /// Cached ancestor submenu keys of <see cref="_selectedKey"/> for O(1) active-branch highlighting.
    /// </summary>
    private readonly HashSet<string> _selectedAncestorKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Cached horizontal divider X offsets aligned with <see cref="_rows"/> when rendering in Horizontal mode.
    /// </summary>
    private readonly List<double> _horizontalDividers = [];

    /// <summary>
    /// Indicates whether <see cref="_rows"/> must be rebuilt before the next render or hit test.
    /// </summary>
    private bool _rowsDirty = true;

    /// <summary>
    /// Menu layout mode for which <see cref="_rows"/> was most recently built.
    /// </summary>
    private NaiveMenuMode _rowsBuiltMode = NaiveMenuMode.Vertical;

    /// <summary>
    /// Last row width used to populate vertical <see cref="_rows"/>.
    /// </summary>
    private double _rowsBuiltWidth = -1.0;

    /// <summary>
    /// Last <see cref="Control.Padding"/> used to populate <see cref="_rows"/>.
    /// </summary>
    private Thickness _rowsBuiltPadding;

    /// <summary>
    /// Currently hovered row index, or <c>-1</c>.
    /// </summary>
    private int _hoveredRow = -1;

    /// <summary>
    /// Backing field for <see cref="SelectedKey"/>.
    /// </summary>
    private string? _selectedKey;

    /// <summary>
    /// Backing field for <see cref="IsCollapsed"/>.
    /// </summary>
    private bool _isCollapsed;

    /// <summary>
    /// Backing field for <see cref="Mode"/>.
    /// </summary>
    private NaiveMenuMode _mode = NaiveMenuMode.Vertical;

    /// <summary>
    /// Backing field for <see cref="Inverted"/>.
    /// </summary>
    private bool _inverted;

    /// <summary>
    /// Backing field for <see cref="Accordion"/>.
    /// </summary>
    private bool _accordion;

    /// <summary>
    /// Backing field for <see cref="Indent"/>.
    /// </summary>
    private double _indent = 20.0;

    /// <summary>
    /// Backing field for <see cref="RootIndent"/>.
    /// </summary>
    private double _rootIndent = 14.0;

    /// <summary>
    /// Backing field for <see cref="CollapsedWidth"/>.
    /// </summary>
    private double _collapsedWidth = 64.0;

    /// <summary>
    /// Backing field for <see cref="IconSize"/>.
    /// </summary>
    private double _iconSize = 16.0;

    /// <summary>
    /// Backing field for <see cref="CollapsedIconSize"/>.
    /// </summary>
    private double _collapsedIconSize = 18.0;

    /// <summary>
    /// Active floating submenu overlay for Horizontal mode or Collapsed rail mode.
    /// </summary>
    private NaiveMenuSubmenuBackdrop? _activeSubmenuOverlay;

    /// <summary>
    /// Window currently hosting <see cref="_activeSubmenuOverlay"/>.
    /// </summary>
    private Window? _submenuWindow;

    /// <summary>
    /// Key of the root option whose floating submenu popup is currently open.
    /// </summary>
    private string? _openPopupKey;

    /// <summary>
    /// Occurs when a leaf menu item is selected.
    /// </summary>
    public event Action<NaiveMenuOption>? Selected;

    /// <summary>
    /// Occurs whenever the set of expanded submenu keys changes.
    /// </summary>
    public event Action<IReadOnlyList<string>>? ExpandedKeysChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMenu"/> class.
    /// </summary>
    public NaiveMenu()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        FontSize = 14.0;
        Padding = new Thickness(8, 8, 8, 8);
        Focusable = true;
    }

    /// <summary>
    /// Gets the read-only list of root menu options.
    /// </summary>
    public IReadOnlyList<NaiveMenuOption> Options => _options;

    /// <summary>
    /// Gets the read-only snapshot of currently expanded submenu keys.
    /// </summary>
    public IReadOnlyList<string> ExpandedKeys => [.. _expandedKeys];

    /// <summary>
    /// Gets or sets the currently selected leaf item key.
    /// </summary>
    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (!string.Equals(_selectedKey, value, StringComparison.Ordinal))
            {
                _selectedKey = value;
                RebuildSelectedAncestors();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the vertical menu collapses to a compact icon-only rail.
    /// </summary>
    public bool IsCollapsed
    {
        get => _isCollapsed;
        set
        {
            if (_isCollapsed != value)
            {
                _isCollapsed = value;
                _rowsDirty = true;
                CloseFloatingSubmenu();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the menu orientation (<see cref="NaiveMenuMode.Vertical"/> or <see cref="NaiveMenuMode.Horizontal"/>; mirrors <c>mode</c>).
    /// </summary>
    public NaiveMenuMode Mode
    {
        get => _mode;
        set
        {
            if (_mode != value)
            {
                _mode = value;
                _rowsDirty = true;
                CloseFloatingSubmenu();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether NaiveUI's dark navy inverted styling is applied (mirrors <c>inverted</c>).
    /// </summary>
    public bool Inverted
    {
        get => _inverted;
        set
        {
            if (_inverted != value)
            {
                _inverted = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether only one sibling submenu at each hierarchy level may remain expanded at a time (mirrors <c>accordion</c>).
    /// </summary>
    public bool Accordion
    {
        get => _accordion;
        set => _accordion = value;
    }

    /// <summary>
    /// Gets or sets per-level indentation in DIPs for nested submenu items (mirrors <c>indent</c>).
    /// </summary>
    public double Indent
    {
        get => _indent;
        set
        {
            double clamped = Math.Max(8.0, value);
            if (Math.Abs(_indent - clamped) > 0.001)
            {
                _indent = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the root-level left content inset in DIPs (mirrors <c>root-indent</c>).
    /// </summary>
    public double RootIndent
    {
        get => _rootIndent;
        set
        {
            double clamped = Math.Max(4.0, value);
            if (Math.Abs(_rootIndent - clamped) > 0.001)
            {
                _rootIndent = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the width in DIPs when <see cref="IsCollapsed"/> is <c>true</c> (mirrors <c>collapsed-width</c>).
    /// </summary>
    public double CollapsedWidth
    {
        get => _collapsedWidth;
        set
        {
            double clamped = Math.Max(44.0, value);
            if (Math.Abs(_collapsedWidth - clamped) > 0.001)
            {
                _collapsedWidth = clamped;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the icon size in DIPs for standard expanded menu items (mirrors <c>icon-size</c>).
    /// </summary>
    public double IconSize
    {
        get => _iconSize;
        set
        {
            double clamped = Math.Max(12.0, value);
            if (Math.Abs(_iconSize - clamped) > 0.001)
            {
                _iconSize = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the icon size in DIPs for collapsed rail icons (mirrors <c>collapsed-icon-size</c>).
    /// </summary>
    public double CollapsedIconSize
    {
        get => _collapsedIconSize;
        set
        {
            double clamped = Math.Max(12.0, value);
            if (Math.Abs(_collapsedIconSize - clamped) > 0.001)
            {
                _collapsedIconSize = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Replaces all root options fluently.
    /// </summary>
    /// <param name="options">
    /// Menu option hierarchy.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu SetOptions(IEnumerable<NaiveMenuOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<NaiveMenuOption> nextOptions = [.. options];
        _options.Clear();
        _options.AddRange(nextOptions);
        _rowsDirty = true;
        RebuildSelectedAncestors();
        CloseFloatingSubmenu();
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Appends a single option fluently.
    /// </summary>
    /// <param name="option">
    /// Option to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu AddOption(NaiveMenuOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        _options.Add(option);
        _rowsDirty = true;
        RebuildSelectedAncestors();
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Mode"/> fluently.
    /// </summary>
    /// <param name="mode">
    /// Vertical or Horizontal menu mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu SetMode(NaiveMenuMode mode)
    {
        Mode = mode;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Inverted"/> fluently.
    /// </summary>
    /// <param name="inverted">
    /// Whether to apply NaiveUI's inverted dark navy theme.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu SetInverted(bool inverted = true)
    {
        Inverted = inverted;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Accordion"/> fluently.
    /// </summary>
    /// <param name="accordion">
    /// Whether expanding a submenu collapses sibling submenus.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu SetAccordion(bool accordion = true)
    {
        Accordion = accordion;
        return this;
    }

    /// <summary>
    /// Expands a submenu group by key fluently.
    /// </summary>
    /// <param name="key">
    /// Submenu key to expand.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu Expand(string key)
    {
        if (_accordion)
        {
            CollapseSiblingsOf(key);
        }

        if (_expandedKeys.Add(key))
        {
            _rowsDirty = true;
            InvalidateMeasure();
            InvalidateVisual();
            ExpandedKeysChanged?.Invoke(ExpandedKeys);
        }

        return this;
    }

    /// <summary>
    /// Collapses a submenu group by key fluently.
    /// </summary>
    /// <param name="key">
    /// Submenu key to collapse.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu Collapse(string key)
    {
        if (_expandedKeys.Remove(key))
        {
            _rowsDirty = true;
            InvalidateMeasure();
            InvalidateVisual();
            ExpandedKeysChanged?.Invoke(ExpandedKeys);
        }

        return this;
    }

    /// <summary>
    /// Replaces all expanded submenu keys fluently.
    /// </summary>
    /// <param name="keys">
    /// Submenu keys to expand.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMenu"/> instance.
    /// </returns>
    public NaiveMenu SetExpandedKeys(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        HashSet<string> nextKeys = new(StringComparer.Ordinal);
        foreach (string key in keys)
        {
            nextKeys.Add(key);
        }

        _expandedKeys.Clear();
        foreach (string key in nextKeys)
        {
            _expandedKeys.Add(key);
        }

        _rowsDirty = true;
        InvalidateMeasure();
        InvalidateVisual();
        ExpandedKeysChanged?.Invoke(ExpandedKeys);
        return this;
    }

    /// <summary>
    /// Expands all ancestor submenus required to reveal the option matching <paramref name="key"/> (mirrors NaiveUI <c>showOption(key)</c>).
    /// </summary>
    /// <param name="key">
    /// Target option key to reveal.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="key"/> was found; otherwise <c>false</c>.
    /// </returns>
    public bool ShowOption(string key)
    {
        List<string> path = [];
        if (!FindAncestorPath(_options, key, path))
        {
            return false;
        }

        bool changed = false;
        foreach (string ancestorKey in path)
        {
            if (_accordion)
            {
                CollapseSiblingsOf(ancestorKey);
            }

            if (_expandedKeys.Add(ancestorKey))
            {
                changed = true;
            }
        }

        if (changed)
        {
            _rowsDirty = true;
            InvalidateMeasure();
            InvalidateVisual();
            ExpandedKeysChanged?.Invoke(ExpandedKeys);
        }

        return true;
    }

    /// <summary>
    /// Returns whether a submenu key is currently expanded.
    /// </summary>
    /// <param name="key">
    /// Submenu key.
    /// </param>
    /// <returns>
    /// <c>true</c> if expanded; otherwise <c>false</c>.
    /// </returns>
    public bool IsExpanded(string key) => _expandedKeys.Contains(key);

    /// <summary>
    /// Toggles expansion of a submenu group by key, enforcing <see cref="Accordion"/> when enabled.
    /// </summary>
    /// <param name="key">
    /// Submenu key to toggle.
    /// </param>
    public void ToggleExpanded(string key)
    {
        if (_expandedKeys.Contains(key))
        {
            _expandedKeys.Remove(key);
        }
        else
        {
            if (_accordion)
            {
                CollapseSiblingsOf(key);
            }

            _expandedKeys.Add(key);
        }

        _rowsDirty = true;
        InvalidateMeasure();
        InvalidateVisual();
        ExpandedKeysChanged?.Invoke(ExpandedKeys);
    }

    /// <summary>
    /// Closes any active floating submenu popup opened from Horizontal or Collapsed rail mode.
    /// </summary>
    public void CloseFloatingSubmenu()
    {
        if (_activeSubmenuOverlay is not null && _submenuWindow is not null)
        {
            if (_submenuWindow.OverlayLayer.Contains(_activeSubmenuOverlay))
            {
                _submenuWindow.OverlayLayer.Remove(_activeSubmenuOverlay);
            }
        }

        _activeSubmenuOverlay = null;
        _submenuWindow = null;
        if (_openPopupKey is not null)
        {
            _openPopupKey = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Measures total height and width for Vertical, Collapsed rail, or Horizontal mode.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired menu size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (_mode == NaiveMenuMode.Horizontal)
        {
            double totalW = Padding.Left + Padding.Right;
            int count = 0;
            foreach (NaiveMenuOption opt in _options)
            {
                if (opt.Type == NaiveMenuOptionType.Divider)
                {
                    totalW += 12.0;
                    continue;
                }

                if (count > 0)
                {
                    totalW += HorizontalItemGap;
                }

                totalW += MeasureHorizontalItemWidth(opt);
                count++;
            }

            double finalW = double.IsInfinity(availableSize.Width)
                ? totalW
                : Math.Max(totalW, availableSize.Width);
            return new Size(finalW, Padding.Top + Padding.Bottom + RowHeight);
        }

        double totalH = MeasureVerticalHeight(_options);
        double width =
            _isCollapsed ? _collapsedWidth
            : double.IsInfinity(availableSize.Width) ? 224.0
            : availableSize.Width;
        return new Size(width, Padding.Top + Padding.Bottom + totalH);
    }

    /// <summary>
    /// Renders Vertical, Collapsed rail, or Horizontal menu entries with optional Inverted dark styling.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);

        if (_inverted)
        {
            context.FillRectangle(Bounds, InvertedBackground);
        }

        if (_mode == NaiveMenuMode.Horizontal)
        {
            RenderHorizontal(context, palette);
            return;
        }

        RenderVertical(context, palette);
    }

    /// <summary>
    /// Tracks hovered row index and hand cursor feedback.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitTestRow(e.GetPosition(this));
        if (hit != _hoveredRow)
        {
            _hoveredRow = hit;
            bool interactive =
                hit >= 0
                && _rows[hit].Option.Type == NaiveMenuOptionType.Item
                && !_rows[hit].Option.Disabled;
            CursorType? nextCursor = interactive ? CursorType.Hand : null;
            if (Cursor != nextCursor)
            {
                Cursor = nextCursor;
            }

            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover state when the pointer leaves the menu.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredRow != -1)
        {
            _hoveredRow = -1;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Toggles submenu expansion, opens floating submenus in Horizontal/Collapsed modes, or selects a leaf item on click.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!IsEffectivelyEnabled || e.Button != MouseButton.Left)
        {
            return;
        }

        int hit = HitTestRow(e.GetPosition(this));
        if (hit < 0)
        {
            return;
        }

        FlattenedRow row = _rows[hit];
        NaiveMenuOption opt = row.Option;
        if (opt.Type != NaiveMenuOptionType.Item || opt.Disabled)
        {
            return;
        }

        e.Handled = true;
        Focus();

        if (opt.HasChildren)
        {
            if (_mode == NaiveMenuMode.Horizontal || _isCollapsed)
            {
                if (string.Equals(_openPopupKey, opt.Key, StringComparison.Ordinal))
                {
                    CloseFloatingSubmenu();
                }
                else
                {
                    OpenFloatingSubmenu(opt, row.LocalRect);
                }

                return;
            }

            ToggleExpanded(opt.Key);
            return;
        }

        CloseFloatingSubmenu();
        SelectLeafOption(opt);
    }

    /// <summary>
    /// Supports keyboard navigation (Up/Down/Left/Right/Enter/Space/Escape) when focused.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEffectivelyEnabled || _rows.Count == 0)
        {
            return;
        }

        if (e.Key == Key.Escape && _activeSubmenuOverlay is not null)
        {
            e.Handled = true;
            CloseFloatingSubmenu();
            return;
        }

        int delta = e.Key switch
        {
            Key.Down when _mode == NaiveMenuMode.Vertical => 1,
            Key.Up when _mode == NaiveMenuMode.Vertical => -1,
            Key.Right when _mode == NaiveMenuMode.Horizontal => 1,
            Key.Left when _mode == NaiveMenuMode.Horizontal => -1,
            _ => 0,
        };

        if (delta != 0)
        {
            e.Handled = true;
            MoveKeyboardSelection(delta);
        }
    }

    /// <summary>
    /// Closes any open floating submenu when detached from the visual tree.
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
            CloseFloatingSubmenu();
        }
    }

    /// <summary>
    /// Cleans up any active floating submenu on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        CloseFloatingSubmenu();
        base.OnDispose();
    }

    /// <summary>
    /// Selects a leaf option, updates <see cref="SelectedKey"/>, and invokes <see cref="Selected"/>.
    /// </summary>
    /// <param name="opt">
    /// Selected leaf option.
    /// </param>
    internal void SelectLeafOption(NaiveMenuOption opt)
    {
        _selectedKey = opt.Key;
        RebuildSelectedAncestors();
        InvalidateVisual();
        Selected?.Invoke(opt);
    }

    /// <summary>
    /// Renders Vertical &amp; Collapsed rail menu rows, culling off-screen entries against the active clip bounds.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    private void RenderVertical(IGraphicsContext context, NaivePalette palette)
    {
        double rowWidth = Math.Max(0.0, Bounds.Width - Padding.Left - Padding.Right);
        EnsureVerticalRows(rowWidth);

        if (_rows.Count == 0)
        {
            return;
        }

        // Cull off-screen rows using the active scroll viewport clip rect so tall menus render in O(visible) time.
        Rect? clipOpt = context.GetClipBoundsLocal();
        bool useClipCull = clipOpt is { Width: > 0.0, Height: > 0.0 };
        Rect clip = clipOpt ?? default;
        double visTop = useClipCull ? clip.Y - Bounds.Y : double.NegativeInfinity;
        double visBottom = useClipCull ? clip.Bottom - Bounds.Y : double.PositiveInfinity;

        int startIdx = useClipCull ? FindFirstVisibleVerticalRow(visTop) : 0;

        // Hoist per-frame invariants outside the row loop to avoid repeated lookups and allocations.
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = GetTextRunStyle();
        Color divColor = _inverted ? Color.FromArgb(38, 255, 255, 255) : palette.Divider;
        Color grpColor = _inverted ? InvertedMutedText : palette.Text3;
        Color activeFill = _inverted
            ? palette.Primary
            : (palette.IsDark ? palette.Primary.WithAlpha(38) : palette.Primary.WithAlpha(26));
        Color hoverFill = _inverted ? InvertedHover : palette.HoverBackground;
        Color disabledFg = _inverted ? Color.FromArgb(72, 255, 255, 255) : palette.TextDisabled;
        Color extraFg = _inverted ? InvertedMutedText : palette.Text3;
        bool effectivelyEnabled = IsEffectivelyEnabled;

        for (int i = startIdx; i < _rows.Count; i++)
        {
            FlattenedRow row = _rows[i];
            if (useClipCull && row.LocalRect.Y > visBottom)
            {
                break;
            }

            NaiveMenuOption opt = row.Option;
            Rect drawRect = new(
                Bounds.X + row.LocalRect.X,
                Bounds.Y + row.LocalRect.Y,
                row.LocalRect.Width,
                row.LocalRect.Height
            );

            if (opt.Type == NaiveMenuOptionType.Divider)
            {
                double lineY = Math.Floor(drawRect.Y + drawRect.Height * 0.5);
                context.FillRectangle(
                    new Rect(drawRect.X + 8.0, lineY, Math.Max(0.0, drawRect.Width - 16.0), 1.0),
                    divColor
                );
                continue;
            }

            if (opt.Type == NaiveMenuOptionType.Group)
            {
                if (_isCollapsed)
                {
                    continue;
                }

                Rect grpRect = new(
                    drawRect.X + _rootIndent + row.Depth * _indent,
                    drawRect.Y,
                    Math.Max(0.0, drawRect.Width - (_rootIndent + row.Depth * _indent) - 10.0),
                    drawRect.Height
                );
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in baseStyle,
                    opt.Label,
                    grpRect,
                    grpColor,
                    fontSize: 12.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis,
                    owner: this,
                    transient: true
                );
                continue;
            }

            bool selected =
                !opt.HasChildren && string.Equals(_selectedKey, opt.Key, StringComparison.Ordinal);
            bool hasSelectedDescendant = opt.HasChildren && _selectedAncestorKeys.Contains(opt.Key);
            bool hovered = i == _hoveredRow && !opt.Disabled && effectivelyEnabled;

            if (selected)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, activeFill);
            }
            else if (hovered)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, hoverFill);
            }

            Color fg;
            if (opt.Disabled || !effectivelyEnabled)
            {
                fg = disabledFg;
            }
            else if (selected || hasSelectedDescendant)
            {
                fg = _inverted ? Color.FromRgb(255, 255, 255) : palette.Primary;
            }
            else
            {
                fg = _inverted
                    ? (hovered ? Color.FromRgb(255, 255, 255) : InvertedText)
                    : palette.Text2;
            }

            if (_isCollapsed)
            {
                NaiveIconKind icon = opt.Icon != NaiveIconKind.None ? opt.Icon : NaiveIconKind.Info;
                Rect iconRect = new(
                    drawRect.X + (drawRect.Width - _collapsedIconSize) * 0.5,
                    drawRect.Y + (drawRect.Height - _collapsedIconSize) * 0.5,
                    _collapsedIconSize,
                    _collapsedIconSize
                );
                NaiveIcons.Draw(context, icon, iconRect, fg);
                continue;
            }

            double contentX = drawRect.X + _rootIndent + row.Depth * _indent;
            if (opt.Icon != NaiveIconKind.None)
            {
                Rect iconRect = new(
                    contentX,
                    drawRect.Y + (drawRect.Height - _iconSize) * 0.5,
                    _iconSize,
                    _iconSize
                );
                NaiveIcons.Draw(context, opt.Icon, iconRect, fg);
                contentX += _iconSize + 8.0;
            }

            double rightReserve = opt.HasChildren ? 28.0 : 12.0;
            if (!string.IsNullOrEmpty(opt.Extra))
            {
                double extraW = Math.Min(72.0, opt.Extra.Length * 7.5 + 8.0);
                Rect extraRect = new(
                    drawRect.Right - rightReserve - extraW,
                    drawRect.Y,
                    extraW,
                    drawRect.Height
                );
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in baseStyle,
                    opt.Extra,
                    extraRect,
                    extraFg,
                    fontSize: 12.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Right,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis,
                    owner: this,
                    transient: true
                );
                rightReserve += extraW + 6.0;
            }

            Rect textRect = new(
                contentX,
                drawRect.Y,
                Math.Max(0.0, drawRect.X + drawRect.Width - contentX - rightReserve),
                drawRect.Height
            );

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                opt.Label,
                textRect,
                fg,
                fontWeight: selected ? FontWeight.Medium : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (opt.HasChildren)
            {
                NaiveIconKind chevron = IsExpanded(opt.Key)
                    ? NaiveIconKind.ChevronUp
                    : NaiveIconKind.ChevronDown;
                Rect chevronRect = new(
                    drawRect.X + drawRect.Width - 24.0,
                    drawRect.Y + (drawRect.Height - 14.0) * 0.5,
                    14.0,
                    14.0
                );
                NaiveIcons.Draw(context, chevron, chevronRect, fg);
            }
        }
    }

    /// <summary>
    /// Renders Horizontal top-bar menu entries with active bottom underline indicators and dropdown chevrons.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    private void RenderHorizontal(IGraphicsContext context, NaivePalette palette)
    {
        EnsureHorizontalRows();
        double y = Padding.Top;
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = GetTextRunStyle();

        Color divColor = _inverted ? Color.FromArgb(46, 255, 255, 255) : palette.Divider;
        for (int d = 0; d < _horizontalDividers.Count; d++)
        {
            context.FillRectangle(
                new Rect(
                    Bounds.X + _horizontalDividers[d],
                    Bounds.Y + y + 10.0,
                    1.0,
                    RowHeight - 20.0
                ),
                divColor
            );
        }

        for (int rowIdx = 0; rowIdx < _rows.Count; rowIdx++)
        {
            FlattenedRow row = _rows[rowIdx];
            NaiveMenuOption opt = row.Option;
            Rect localRect = row.LocalRect;

            Rect drawRect = new(
                Bounds.X + localRect.X,
                Bounds.Y + localRect.Y,
                localRect.Width,
                localRect.Height
            );

            bool selected =
                !opt.HasChildren && string.Equals(_selectedKey, opt.Key, StringComparison.Ordinal);
            bool hasSelectedDescendant = opt.HasChildren && _selectedAncestorKeys.Contains(opt.Key);
            bool isPopupOpen = string.Equals(_openPopupKey, opt.Key, StringComparison.Ordinal);
            bool hovered = rowIdx == _hoveredRow && !opt.Disabled && IsEffectivelyEnabled;

            if (_inverted && selected)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.Primary);
            }
            else if (hovered || isPopupOpen)
            {
                context.FillRoundedRectangle(
                    drawRect,
                    3.0,
                    3.0,
                    _inverted ? InvertedHover : palette.HoverBackground
                );
            }

            Color fg;
            if (opt.Disabled || !IsEffectivelyEnabled)
            {
                fg = _inverted ? Color.FromArgb(72, 255, 255, 255) : palette.TextDisabled;
            }
            else if (selected || hasSelectedDescendant || isPopupOpen)
            {
                fg = _inverted ? Color.FromRgb(255, 255, 255) : palette.Primary;
            }
            else
            {
                fg = _inverted
                    ? (hovered ? Color.FromRgb(255, 255, 255) : InvertedText)
                    : palette.Text2;
            }

            double cx = drawRect.X + 12.0;
            if (opt.Icon != NaiveIconKind.None)
            {
                NaiveIcons.Draw(
                    context,
                    opt.Icon,
                    new Rect(
                        cx,
                        drawRect.Y + (drawRect.Height - _iconSize) * 0.5,
                        _iconSize,
                        _iconSize
                    ),
                    fg
                );
                cx += _iconSize + 6.0;
            }

            double rightReserve = opt.HasChildren ? 24.0 : 12.0;
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                opt.Label,
                new Rect(
                    cx,
                    drawRect.Y,
                    Math.Max(0.0, drawRect.Right - cx - rightReserve),
                    drawRect.Height
                ),
                fg,
                fontWeight: selected || hasSelectedDescendant
                    ? FontWeight.Medium
                    : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (opt.HasChildren)
            {
                NaiveIcons.Draw(
                    context,
                    isPopupOpen ? NaiveIconKind.ChevronUp : NaiveIconKind.ChevronDown,
                    new Rect(
                        drawRect.Right - 20.0,
                        drawRect.Y + (drawRect.Height - 12.0) * 0.5,
                        12.0,
                        12.0
                    ),
                    fg
                );
            }

            // Crisp 2px bottom indicator bar in non-inverted horizontal mode.
            if (!_inverted && (selected || hasSelectedDescendant))
            {
                context.FillRectangle(
                    new Rect(
                        drawRect.X + 10.0,
                        drawRect.Bottom - 2.0,
                        Math.Max(0.0, drawRect.Width - 20.0),
                        2.0
                    ),
                    palette.Primary
                );
            }
        }
    }

    /// <summary>
    /// Opens an elevated floating submenu popup in <see cref="Window.OverlayLayer"/> for Horizontal or Collapsed rail mode.
    /// </summary>
    /// <param name="parent">
    /// Parent menu option containing child entries.
    /// </param>
    /// <param name="anchorLocalRect">
    /// Local bounds of the clicked parent item.
    /// </param>
    private void OpenFloatingSubmenu(NaiveMenuOption parent, Rect anchorLocalRect)
    {
        CloseFloatingSubmenu();
        Window? window = NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        NaiveMenu popupMenu = new NaiveMenu()
            .SetOptions(parent.Children)
            .SetInverted(_inverted)
            .SetAccordion(_accordion);
        popupMenu.SelectedKey = _selectedKey;
        popupMenu.Width = 200.0;
        popupMenu.Selected += child =>
        {
            CloseFloatingSubmenu();
            SelectLeafOption(child);
        };

        // Expand all sub-branches inside popup for quick selection.
        foreach (NaiveMenuOption child in parent.Children)
        {
            if (child.HasChildren)
            {
                popupMenu.Expand(child.Key);
            }
        }

        NaiveMenuPopupCard card = new(popupMenu, _inverted);
        double anchorX = Bounds.X + anchorLocalRect.X;
        double anchorY = Bounds.Y + anchorLocalRect.Y;
        double left =
            _mode == NaiveMenuMode.Horizontal
                ? Math.Clamp(anchorX, 8.0, Math.Max(8.0, window.ClientSize.Width - 216.0))
                : Math.Clamp(
                    Bounds.Right + 6.0,
                    8.0,
                    Math.Max(8.0, window.ClientSize.Width - 216.0)
                );
        double top =
            _mode == NaiveMenuMode.Horizontal
                ? Math.Clamp(
                    Bounds.Bottom + 4.0,
                    8.0,
                    Math.Max(8.0, window.ClientSize.Height - 200.0)
                )
                : Math.Clamp(anchorY, 8.0, Math.Max(8.0, window.ClientSize.Height - 200.0));

        card.HorizontalAlignment = HorizontalAlignment.Left;
        card.VerticalAlignment = VerticalAlignment.Top;
        card.Margin = new Thickness(left, top, 0.0, 0.0);

        NaiveMenuSubmenuBackdrop backdrop = new(card, CloseFloatingSubmenu);
        _submenuWindow = window;
        _activeSubmenuOverlay = backdrop;
        _openPopupKey = parent.Key;
        window.OverlayLayer.Add(backdrop);
        InvalidateVisual();
    }

    /// <summary>
    /// Moves selection to the previous or next selectable leaf item via keyboard arrows.
    /// </summary>
    /// <param name="delta">
    /// Step direction (<c>-1</c> or <c>+1</c>).
    /// </param>
    private void MoveKeyboardSelection(int delta)
    {
        List<NaiveMenuOption> leaves = _rows
            .Where(r =>
                r.Option.Type == NaiveMenuOptionType.Item
                && !r.Option.Disabled
                && !r.Option.HasChildren
            )
            .Select(r => r.Option)
            .ToList();
        if (leaves.Count == 0)
        {
            return;
        }

        int currentIdx = leaves.FindIndex(o =>
            string.Equals(o.Key, _selectedKey, StringComparison.Ordinal)
        );
        int nextIdx = currentIdx < 0 ? 0 : (currentIdx + delta + leaves.Count) % leaves.Count;
        SelectLeafOption(leaves[nextIdx]);
    }

    /// <summary>
    /// Measures a single horizontal menu item width including icon, label, and optional dropdown chevron.
    /// </summary>
    /// <param name="opt">
    /// Menu option to measure.
    /// </param>
    /// <returns>
    /// Width in DIPs.
    /// </returns>
    private double MeasureHorizontalItemWidth(NaiveMenuOption opt)
    {
        double labelW;
        try
        {
            Size s = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                opt.Label,
                double.PositiveInfinity,
                fontWeight: FontWeight.Medium,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            labelW = Math.Ceiling(s.Width);
        }
        catch (InvalidOperationException)
        {
            labelW = opt.Label.Length * 8.5;
        }

        double w = 24.0 + labelW;
        if (opt.Icon != NaiveIconKind.None)
        {
            w += _iconSize + 6.0;
        }

        if (opt.HasChildren)
        {
            w += 18.0;
        }

        return Math.Max(64.0, w);
    }

    /// <summary>
    /// Computes total vertical menu content height recursively considering expanded submenus, groups, and dividers.
    /// </summary>
    /// <param name="options">
    /// Option collection to measure.
    /// </param>
    /// <returns>
    /// Total height in DIPs.
    /// </returns>
    private double MeasureVerticalHeight(IReadOnlyList<NaiveMenuOption> options)
    {
        double height = 0.0;
        int rowCount = 0;

        void Accumulate(IReadOnlyList<NaiveMenuOption> list)
        {
            foreach (NaiveMenuOption opt in list)
            {
                if (opt.Type == NaiveMenuOptionType.Group)
                {
                    if (!_isCollapsed)
                    {
                        if (rowCount > 0)
                        {
                            height += RowGap;
                        }

                        height += GroupRowHeight;
                        rowCount++;
                        Accumulate(opt.Children);
                    }
                    else
                    {
                        Accumulate(opt.Children);
                    }

                    continue;
                }

                if (rowCount > 0)
                {
                    height += RowGap;
                }

                height += opt.Type == NaiveMenuOptionType.Divider ? DividerRowHeight : RowHeight;
                rowCount++;

                if (!_isCollapsed && opt.HasChildren && _expandedKeys.Contains(opt.Key))
                {
                    Accumulate(opt.Children);
                }
            }
        }

        Accumulate(options);
        return height;
    }

    /// <summary>
    /// Populates <see cref="_rows"/> recursively with local layout rectangles for vertical rendering and hit testing.
    /// </summary>
    /// <param name="options">
    /// Current level options.
    /// </param>
    /// <param name="depth">
    /// Indentation depth.
    /// </param>
    /// <param name="rowWidth">
    /// Available row width.
    /// </param>
    /// <param name="cursorY">
    /// Running Y offset updated as rows are added.
    /// </param>
    private void BuildFlattenedRows(
        IReadOnlyList<NaiveMenuOption> options,
        int depth,
        double rowWidth,
        ref double cursorY
    )
    {
        foreach (NaiveMenuOption opt in options)
        {
            if (opt.Type == NaiveMenuOptionType.Group)
            {
                if (!_isCollapsed)
                {
                    _rows.Add(
                        new FlattenedRow(
                            opt,
                            depth,
                            new Rect(Padding.Left, cursorY, rowWidth, GroupRowHeight)
                        )
                    );
                    cursorY += GroupRowHeight + RowGap;
                }

                BuildFlattenedRows(opt.Children, depth, rowWidth, ref cursorY);
                continue;
            }

            double h = opt.Type == NaiveMenuOptionType.Divider ? DividerRowHeight : RowHeight;
            _rows.Add(new FlattenedRow(opt, depth, new Rect(Padding.Left, cursorY, rowWidth, h)));
            cursorY += h + RowGap;

            if (!_isCollapsed && opt.HasChildren && _expandedKeys.Contains(opt.Key))
            {
                BuildFlattenedRows(opt.Children, depth + 1, rowWidth, ref cursorY);
            }
        }
    }

    /// <summary>
    /// Collapses sibling submenu keys at the same tree level as <paramref name="targetKey"/> when <see cref="Accordion"/> is enabled.
    /// </summary>
    /// <param name="targetKey">
    /// Submenu key being expanded.
    /// </param>
    private void CollapseSiblingsOf(string targetKey)
    {
        IReadOnlyList<NaiveMenuOption>? siblings = FindSiblingList(_options, targetKey);
        if (siblings is null)
        {
            return;
        }

        foreach (NaiveMenuOption sib in siblings)
        {
            if (!string.Equals(sib.Key, targetKey, StringComparison.Ordinal))
            {
                _expandedKeys.Remove(sib.Key);
            }
        }
    }

    /// <summary>
    /// Locates the sibling list containing <paramref name="key"/> in the menu option tree.
    /// </summary>
    /// <param name="list">
    /// Current branch list.
    /// </param>
    /// <param name="key">
    /// Key to locate.
    /// </param>
    /// <returns>
    /// Sibling option list, or <c>null</c> if not found in this branch.
    /// </returns>
    private static IReadOnlyList<NaiveMenuOption>? FindSiblingList(
        IReadOnlyList<NaiveMenuOption> list,
        string key
    )
    {
        foreach (NaiveMenuOption opt in list)
        {
            if (string.Equals(opt.Key, key, StringComparison.Ordinal))
            {
                return list;
            }

            if (opt.Children.Count > 0)
            {
                IReadOnlyList<NaiveMenuOption>? found = FindSiblingList(opt.Children, key);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Collects ancestor submenu keys leading to <paramref name="targetKey"/>.
    /// </summary>
    /// <param name="list">
    /// Current branch list.
    /// </param>
    /// <param name="targetKey">
    /// Target option key.
    /// </param>
    /// <param name="ancestors">
    /// Output list receiving expandable ancestor keys in top-down order.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="targetKey"/> exists within <paramref name="list"/>.
    /// </returns>
    private static bool FindAncestorPath(
        IReadOnlyList<NaiveMenuOption> list,
        string targetKey,
        List<string> ancestors
    )
    {
        foreach (NaiveMenuOption opt in list)
        {
            if (string.Equals(opt.Key, targetKey, StringComparison.Ordinal))
            {
                return true;
            }

            if (opt.Children.Count > 0)
            {
                int mark = ancestors.Count;
                if (opt.HasChildren)
                {
                    ancestors.Add(opt.Key);
                }

                if (FindAncestorPath(opt.Children, targetKey, ancestors))
                {
                    return true;
                }

                if (ancestors.Count > mark)
                {
                    ancestors.RemoveRange(mark, ancestors.Count - mark);
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Rebuilds the cached vertical <see cref="_rows"/> layout list only when options, expansion state, width, or padding changed.
    /// </summary>
    /// <param name="rowWidth">
    /// Available horizontal row width in DIPs.
    /// </param>
    private void EnsureVerticalRows(double rowWidth)
    {
        if (
            !_rowsDirty
            && _rowsBuiltMode == NaiveMenuMode.Vertical
            && Math.Abs(_rowsBuiltWidth - rowWidth) <= 0.01
            && _rowsBuiltPadding == Padding
        )
        {
            return;
        }

        _rows.Clear();
        _horizontalDividers.Clear();
        double cursorY = Padding.Top;
        BuildFlattenedRows(_options, 0, rowWidth, ref cursorY);
        _rowsBuiltMode = NaiveMenuMode.Vertical;
        _rowsBuiltWidth = rowWidth;
        _rowsBuiltPadding = Padding;
        _rowsDirty = false;
    }

    /// <summary>
    /// Rebuilds the cached horizontal <see cref="_rows"/> and divider positions only when options, mode, or padding changed.
    /// </summary>
    private void EnsureHorizontalRows()
    {
        if (
            !_rowsDirty
            && _rowsBuiltMode == NaiveMenuMode.Horizontal
            && _rowsBuiltPadding == Padding
        )
        {
            return;
        }

        _rows.Clear();
        _horizontalDividers.Clear();
        double cursorX = Padding.Left;
        double y = Padding.Top;
        for (int i = 0; i < _options.Count; i++)
        {
            NaiveMenuOption opt = _options[i];
            if (opt.Type == NaiveMenuOptionType.Divider)
            {
                _horizontalDividers.Add(cursorX + 5.0);
                cursorX += 12.0;
                continue;
            }

            double itemW = MeasureHorizontalItemWidth(opt);
            Rect localRect = new(cursorX, y, itemW, RowHeight);
            _rows.Add(new FlattenedRow(opt, 0, localRect));
            cursorX += itemW + HorizontalItemGap;
        }

        _rowsBuiltMode = NaiveMenuMode.Horizontal;
        _rowsBuiltPadding = Padding;
        _rowsDirty = false;
    }

    /// <summary>
    /// Refreshes <see cref="_selectedAncestorKeys"/> for O(1) active-branch highlight lookups during rendering.
    /// </summary>
    private void RebuildSelectedAncestors()
    {
        _selectedAncestorKeys.Clear();
        if (string.IsNullOrEmpty(_selectedKey))
        {
            return;
        }

        List<string> path = [];
        if (FindAncestorPath(_options, _selectedKey, path))
        {
            for (int i = 0; i < path.Count; i++)
            {
                _selectedAncestorKeys.Add(path[i]);
            }
        }
    }

    /// <summary>
    /// Binary-searches sorted vertical rows for the first row whose bottom edge is at or below <paramref name="visTop"/>.
    /// </summary>
    /// <param name="visTop">
    /// Top Y coordinate of the visible clip range in menu-local DIPs.
    /// </param>
    /// <returns>
    /// First potentially visible row index.
    /// </returns>
    private int FindFirstVisibleVerticalRow(double visTop)
    {
        int lo = 0;
        int hi = _rows.Count;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (_rows[mid].LocalRect.Bottom < visTop)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        return lo;
    }

    /// <summary>
    /// Locates the flattened row index containing <paramref name="localPos"/>, or <c>-1</c>.
    /// </summary>
    /// <param name="localPos">
    /// Pointer coordinates relative to this menu.
    /// </param>
    /// <returns>
    /// Matching row index or <c>-1</c>.
    /// </returns>
    private int HitTestRow(Point localPos)
    {
        if (_mode == NaiveMenuMode.Vertical)
        {
            double rowWidth = Math.Max(0.0, Bounds.Width - Padding.Left - Padding.Right);
            EnsureVerticalRows(rowWidth);

            // Binary-search monotonically ordered vertical rows for O(log N) hover/click hit testing.
            int lo = 0;
            int hi = _rows.Count - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                Rect rect = _rows[mid].LocalRect;
                if (localPos.Y < rect.Y)
                {
                    hi = mid - 1;
                }
                else if (localPos.Y > rect.Bottom)
                {
                    lo = mid + 1;
                }
                else
                {
                    return rect.Contains(localPos) ? mid : -1;
                }
            }

            return -1;
        }

        EnsureHorizontalRows();
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].LocalRect.Contains(localPos))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Elevated popover card hosting floating submenu entries in Horizontal and Collapsed rail modes.
    /// </summary>
    private sealed class NaiveMenuPopupCard : UserControl
    {
        /// <summary>
        /// Indicates whether inverted dark navy chrome is painted.
        /// </summary>
        private readonly bool _inverted;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveMenuPopupCard"/> class.
        /// </summary>
        /// <param name="content">
        /// Inner submenu control.
        /// </param>
        /// <param name="inverted">
        /// Whether inverted dark theme is active.
        /// </param>
        public NaiveMenuPopupCard(Element content, bool inverted)
        {
            _inverted = inverted;
            Content = content;
        }

        /// <summary>
        /// Renders the elevated popup background, drop shadow, and border.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            double radius = NaiveTheme.Metrics.BorderRadius;
            context.DrawBoxShadow(Bounds, radius, 14.0, palette.ShadowColor, 0.0, 4.0);
            context.FillRoundedRectangle(
                Bounds,
                radius,
                radius,
                _inverted ? InvertedBackground : palette.PopoverBackground
            );
            context.DrawRoundedRectangle(
                Bounds,
                radius,
                radius,
                _inverted ? Color.FromArgb(40, 255, 255, 255) : palette.Divider,
                1.0,
                strokeInset: true
            );
        }
    }

    /// <summary>
    /// Click-away backdrop dismissing the floating menu submenu popup when clicking outside.
    /// </summary>
    private sealed class NaiveMenuSubmenuBackdrop : UserControl
    {
        /// <summary>
        /// Hosted popup card.
        /// </summary>
        private readonly Element _card;

        /// <summary>
        /// Dismiss callback.
        /// </summary>
        private readonly Action _onDismiss;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveMenuSubmenuBackdrop"/> class.
        /// </summary>
        /// <param name="card">
        /// Floating submenu card.
        /// </param>
        /// <param name="onDismiss">
        /// Callback invoked when clicking outside <paramref name="card"/>.
        /// </param>
        public NaiveMenuSubmenuBackdrop(Element card, Action onDismiss)
        {
            _card = card;
            _onDismiss = onDismiss;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            Content = card;
        }

        /// <summary>
        /// Captures outside clicks to close the popup while routing inner clicks to the submenu.
        /// </summary>
        /// <param name="point">
        /// Pointer coordinates in window space.
        /// </param>
        /// <returns>
        /// Hit element inside the card, or this backdrop.
        /// </returns>
        protected override UIElement? OnHitTest(Point point)
        {
            if (!Bounds.Contains(point))
            {
                return null;
            }

            return base.OnHitTest(point) ?? this;
        }

        /// <summary>
        /// Dismisses the popup when clicking outside the card bounds.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (NaiveOverlayAnchorHelper.FindWindow(this) is null)
            {
                return;
            }

            Point local = e.GetPosition(this);
            Point pt = new(Bounds.X + local.X, Bounds.Y + local.Y);
            if (!_card.Bounds.Contains(pt))
            {
                e.Handled = true;
                _onDismiss();
            }
        }
    }
}
