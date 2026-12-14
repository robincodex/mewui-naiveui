using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a filter menu option displayed inside a <see cref="NaiveDataTable{TItem}"/> column filter popover.
/// </summary>
/// <param name="Label">
/// Human-readable option label displayed in the filter popover.
/// </param>
/// <param name="Value">
/// Logical filter value passed to <see cref="NaiveTableColumn{TItem}.FilterPredicate"/>.
/// </param>
public sealed record NaiveDataTableFilterOption(string Label, string Value);

/// <summary>
/// Defines a strongly-typed column (or grouped parent column header) in a <see cref="NaiveDataTable{TItem}"/> without runtime reflection.
/// </summary>
/// <typeparam name="TItem">
/// Row item type.
/// </typeparam>
public sealed class NaiveTableColumn<TItem>
{
    /// <summary>
    /// Backing list of child columns when this column represents a grouped multi-level header.
    /// </summary>
    private readonly List<NaiveTableColumn<TItem>> _children = [];

    /// <summary>
    /// Backing list of filter dropdown options for this column.
    /// </summary>
    private readonly List<NaiveDataTableFilterOption> _filterOptions = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTableColumn{TItem}"/> class with a text selector.
    /// </summary>
    /// <param name="key">
    /// Unique column key.
    /// </param>
    /// <param name="title">
    /// Header text.
    /// </param>
    /// <param name="textSelector">
    /// Delegate extracting display text for each row item.
    /// </param>
    /// <param name="width">
    /// Optional fixed column width in DIPs; when <c>null</c>, shares remaining table width evenly.
    /// </param>
    /// <param name="sortKeySelector">
    /// Optional delegate returning a comparable sort key to enable click-to-sort on the header.
    /// </param>
    /// <param name="alignment">
    /// Horizontal text alignment within cells.
    /// </param>
    public NaiveTableColumn(
        string key,
        string title,
        Func<TItem, string> textSelector,
        double? width = null,
        Func<TItem, IComparable?>? sortKeySelector = null,
        TextAlignment alignment = TextAlignment.Left
    )
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Title = title ?? string.Empty;
        TextSelector = textSelector ?? throw new ArgumentNullException(nameof(textSelector));
        Width = width;
        SortKeySelector = sortKeySelector;
        Alignment = alignment;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTableColumn{TItem}"/> class with a custom <see cref="Element"/> cell renderer.
    /// </summary>
    /// <param name="key">
    /// Unique column key.
    /// </param>
    /// <param name="title">
    /// Header text.
    /// </param>
    /// <param name="renderCell">
    /// Delegate creating a custom MewUI element for each visible row cell.
    /// </param>
    /// <param name="width">
    /// Optional fixed column width in DIPs.
    /// </param>
    /// <param name="sortKeySelector">
    /// Optional sort key selector.
    /// </param>
    /// <param name="alignment">
    /// Horizontal alignment within the header and cell.
    /// </param>
    public NaiveTableColumn(
        string key,
        string title,
        Func<TItem, int, Element> renderCell,
        double? width = null,
        Func<TItem, IComparable?>? sortKeySelector = null,
        TextAlignment alignment = TextAlignment.Left
    )
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Title = title ?? string.Empty;
        TextSelector = _ => string.Empty;
        RenderCell = renderCell ?? throw new ArgumentNullException(nameof(renderCell));
        Width = width;
        SortKeySelector = sortKeySelector;
        Alignment = alignment;
    }

    /// <summary>
    /// Initializes a new grouped parent header <see cref="NaiveTableColumn{TItem}"/> spanning multiple child columns.
    /// </summary>
    /// <param name="key">
    /// Unique group column key.
    /// </param>
    /// <param name="title">
    /// Group header title.
    /// </param>
    /// <param name="children">
    /// Child leaf columns rendered beneath this grouped header.
    /// </param>
    /// <param name="alignment">
    /// Horizontal alignment of the group header title (defaults to <see cref="TextAlignment.Center"/>).
    /// </param>
    public NaiveTableColumn(
        string key,
        string title,
        IEnumerable<NaiveTableColumn<TItem>> children,
        TextAlignment alignment = TextAlignment.Center
    )
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Title = title ?? string.Empty;
        TextSelector = _ => string.Empty;
        Alignment = alignment;
        if (children is not null)
        {
            _children.AddRange(children);
        }
    }

    /// <summary>
    /// Gets the unique column key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets the header label.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets the cell text formatter delegate.
    /// </summary>
    public Func<TItem, string> TextSelector { get; }

    /// <summary>
    /// Gets or sets an optional custom cell <see cref="Element"/> factory mirroring NaiveUI's <c>render(row, index)</c>.
    /// </summary>
    public Func<TItem, int, Element>? RenderCell { get; set; }

    /// <summary>
    /// Gets or sets the optional fixed column width in DIPs (updated interactively when <see cref="Resizable"/> is enabled).
    /// </summary>
    public double? Width { get; set; }

    /// <summary>
    /// Gets or sets the minimum column width in DIPs (defaults to <c>60</c>).
    /// </summary>
    public double MinWidth { get; set; } = 60.0;

    /// <summary>
    /// Gets or sets the optional sort key selector enabling column sorting.
    /// </summary>
    public Func<TItem, IComparable?>? SortKeySelector { get; set; }

    /// <summary>
    /// Gets or sets an optional custom comparator delegate taking precedence over <see cref="SortKeySelector"/>.
    /// </summary>
    public Func<TItem, TItem, int>? CustomSorter { get; set; }

    /// <summary>
    /// Gets or sets the multi-column sort priority (<c>&gt; 0</c> enables simultaneous multi-column sorting; higher runs first).
    /// </summary>
    public int SortPriority { get; set; }

    /// <summary>
    /// Gets or sets the initial sort order applied when the column is added to a table.
    /// </summary>
    public NaiveDataTableSortOrder DefaultSortOrder { get; set; } = NaiveDataTableSortOrder.None;

    /// <summary>
    /// Gets the horizontal text alignment for this column.
    /// </summary>
    public TextAlignment Alignment { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the column can be dragged wider or narrower from its header edge.
    /// </summary>
    public bool Resizable { get; set; }

    /// <summary>
    /// Gets or sets the horizontal pinning side when the table scrolls horizontally via <see cref="NaiveDataTable{TItem}.ScrollX"/>.
    /// </summary>
    public NaiveDataTableFixedSide Fixed { get; set; } = NaiveDataTableFixedSide.None;

    /// <summary>
    /// Gets or sets the filter predicate evaluated for each active filter value (<c>filter(value, row)</c>).
    /// </summary>
    public Func<string, TItem, bool>? FilterPredicate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multiple filter options can be selected simultaneously (defaults to <c>true</c>).
    /// </summary>
    public bool FilterMultiple { get; set; } = true;

    /// <summary>
    /// Gets or sets an optional summary cell text factory invoked with the currently displayed items.
    /// </summary>
    public Func<IReadOnlyList<TItem>, string>? SummarySelector { get; set; }

    /// <summary>
    /// Gets or sets an optional horizontal cell-span selector (<c>colSpan(row, rowIndex)</c>) for merging adjacent cells.
    /// </summary>
    public Func<TItem, int, int>? ColSpanSelector { get; set; }

    /// <summary>
    /// Gets child columns if this column is a grouped header.
    /// </summary>
    public IReadOnlyList<NaiveTableColumn<TItem>> Children => _children;

    /// <summary>
    /// Gets configured filter options for this column.
    /// </summary>
    public IReadOnlyList<NaiveDataTableFilterOption> FilterOptions => _filterOptions;

    /// <summary>
    /// Gets a value indicating whether this column represents a grouped header with child columns.
    /// </summary>
    public bool IsGroup => _children.Count > 0;

    /// <summary>
    /// Gets a value indicating whether clicking this column's header toggles sorting.
    /// </summary>
    public bool IsSortable => SortKeySelector is not null || CustomSorter is not null;

    /// <summary>
    /// Gets a value indicating whether this column displays an interactive filter button in its header.
    /// </summary>
    public bool IsFilterable => _filterOptions.Count > 0 && FilterPredicate is not null;

    /// <summary>
    /// Assigns a custom cell renderer fluently.
    /// </summary>
    /// <param name="renderCell">
    /// Cell element factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetRenderCell(Func<TItem, int, Element>? renderCell)
    {
        RenderCell = renderCell;
        return this;
    }

    /// <summary>
    /// Configures key-based sorting and optional multi-column priority fluently.
    /// </summary>
    /// <param name="sortKeySelector">
    /// Comparable key extractor.
    /// </param>
    /// <param name="priority">
    /// Multi-column sort priority (<c>&gt; 0</c> enables multi-sort).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetSorter(
        Func<TItem, IComparable?>? sortKeySelector,
        int priority = 0
    )
    {
        SortKeySelector = sortKeySelector;
        SortPriority = Math.Max(0, priority);
        return this;
    }

    /// <summary>
    /// Configures a custom comparison delegate and optional multi-column priority fluently.
    /// </summary>
    /// <param name="comparer">
    /// Custom row comparator.
    /// </param>
    /// <param name="priority">
    /// Multi-column sort priority (<c>&gt; 0</c> enables multi-sort).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetCustomSorter(
        Func<TItem, TItem, int>? comparer,
        int priority = 0
    )
    {
        CustomSorter = comparer;
        SortPriority = Math.Max(0, priority);
        return this;
    }

    /// <summary>
    /// Sets <see cref="DefaultSortOrder"/> fluently.
    /// </summary>
    /// <param name="order">
    /// Initial sort direction.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetDefaultSortOrder(NaiveDataTableSortOrder order)
    {
        DefaultSortOrder = order;
        return this;
    }

    /// <summary>
    /// Configures dropdown column filtering fluently.
    /// </summary>
    /// <param name="options">
    /// Filter choices shown in the column filter popover.
    /// </param>
    /// <param name="predicate">
    /// Predicate evaluating whether a row matches a chosen filter value.
    /// </param>
    /// <param name="multiple">
    /// Whether multiple filter values may be active simultaneously.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetFilters(
        IEnumerable<NaiveDataTableFilterOption> options,
        Func<string, TItem, bool> predicate,
        bool multiple = true
    )
    {
        _filterOptions.Clear();
        if (options is not null)
        {
            _filterOptions.AddRange(options);
        }

        FilterPredicate = predicate;
        FilterMultiple = multiple;
        return this;
    }

    /// <summary>
    /// Configures horizontal column pinning fluently.
    /// </summary>
    /// <param name="side">
    /// Pinned side (<see cref="NaiveDataTableFixedSide.Left"/> or <see cref="NaiveDataTableFixedSide.Right"/>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetFixed(NaiveDataTableFixedSide side)
    {
        Fixed = side;
        return this;
    }

    /// <summary>
    /// Sets <see cref="MinWidth"/> fluently.
    /// </summary>
    /// <param name="minWidth">
    /// Minimum column width in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetMinWidth(double minWidth)
    {
        MinWidth = Math.Max(32.0, minWidth);
        return this;
    }

    /// <summary>
    /// Sets <see cref="Resizable"/> fluently.
    /// </summary>
    /// <param name="resizable">
    /// Whether the column supports interactive header edge dragging.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetResizable(bool resizable = true)
    {
        Resizable = resizable;
        return this;
    }

    /// <summary>
    /// Configures a summary row cell value generator fluently.
    /// </summary>
    /// <param name="summarySelector">
    /// Delegate producing summary text from the displayed rows.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetSummary(Func<IReadOnlyList<TItem>, string>? summarySelector)
    {
        SummarySelector = summarySelector;
        return this;
    }

    /// <summary>
    /// Configures horizontal cell merging via <see cref="ColSpanSelector"/> fluently.
    /// </summary>
    /// <param name="colSpanSelector">
    /// Delegate returning how many columns a cell spans (<c>&gt;= 1</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTableColumn{TItem}"/> instance.
    /// </returns>
    public NaiveTableColumn<TItem> SetColSpan(Func<TItem, int, int>? colSpanSelector)
    {
        ColSpanSelector = colSpanSelector;
        return this;
    }
}

/// <summary>
/// Full-featured NativeAOT-safe NaiveUI data table mirroring <c>n-data-table</c> with multi-column sorting,
/// column filter popovers, checkbox/radio row selection, custom cell renderers, expandable detail rows, tree data,
/// grouped column headers, interactive column resizing, sticky headers and fixed left/right columns with horizontal
/// and vertical scrolling, summary rows, loading spinner overlay, and integrated <see cref="NaivePagination"/>.
/// </summary>
/// <typeparam name="TItem">
/// Row data model type.
/// </typeparam>
/// <remarks>
/// Mirrors <see href="https://www.naiveui.com/zh-CN/components/data-table"/> while preserving full backward
/// compatibility with earlier <see cref="NaiveDataTable{TItem}"/> APIs. Text-only cells draw with zero-allocation
/// viewport-culled <see cref="NaiveTextDrawing"/> while custom <see cref="NaiveTableColumn{TItem}.RenderCell"/> and
/// <see cref="RenderExpand"/> slots mount live interactive MewUI controls cleanly inside the grid.
/// </remarks>
public class NaiveDataTable<TItem> : UserControl
{
    /// <summary>
    /// Flattened visible row entry combining data item, row key, tree depth, and expand state.
    /// </summary>
    /// <param name="Item">
    /// Backing row data item.
    /// </param>
    /// <param name="Key">
    /// Stable string key identifying this row.
    /// </param>
    /// <param name="Depth">
    /// Tree nesting depth (<c>0</c> for root rows).
    /// </param>
    /// <param name="HasTreeChildren">
    /// Whether this item has hierarchical child rows via <see cref="ChildrenSelector"/>.
    /// </param>
    /// <param name="CanExpandDetail">
    /// Whether this row supports expandable detail content via <see cref="RenderExpand"/>.
    /// </param>
    /// <param name="IsExpanded">
    /// Whether this row is currently expanded.
    /// </param>
    /// <param name="DisplayIndex">
    /// Zero-based index within the current flattened display list.
    /// </param>
    internal sealed record FlattenedRow(
        TItem Item,
        string Key,
        int Depth,
        bool HasTreeChildren,
        bool CanExpandDetail,
        bool IsExpanded,
        int DisplayIndex
    );

    /// <summary>
    /// Vertical root layout stacking the spin-wrapped table grid and optional bottom pagination bar.
    /// </summary>
    private readonly StackPanel _rootStack;

    /// <summary>
    /// Loading spinner overlay wrapping <see cref="_gridSurface"/> when <see cref="Loading"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveSpin _spinWrapper;

    /// <summary>
    /// Core interactive table surface rendering headers, rows, custom cells, pinned columns, and scrollbars.
    /// </summary>
    private readonly NaiveDataTableGridSurface<TItem> _gridSurface;

    /// <summary>
    /// Footer bar hosting optional total label, page-size selector, and <see cref="NaivePagination"/>.
    /// </summary>
    private readonly StackPanel _paginationHost;

    /// <summary>
    /// Integrated NaiveUI pagination widget.
    /// </summary>
    private readonly NaivePagination _pagination;

    /// <summary>
    /// Text showing total item count next to pagination when <see cref="ShowTotalCount"/> is enabled.
    /// </summary>
    private readonly TextBlock _paginationTotalText;

    /// <summary>
    /// Optional page-size dropdown button shown when <see cref="ShowSizePicker"/> is enabled.
    /// </summary>
    private readonly NaivePopselect _pageSizePicker;

    /// <summary>
    /// Trigger button for <see cref="_pageSizePicker"/>.
    /// </summary>
    private readonly NaiveButton _pageSizeButton;

    /// <summary>
    /// Configured top-level columns (may contain grouped parent columns).
    /// </summary>
    private readonly List<NaiveTableColumn<TItem>> _columns = [];

    /// <summary>
    /// Flattened leaf data columns in display order.
    /// </summary>
    private readonly List<NaiveTableColumn<TItem>> _leafColumns = [];

    /// <summary>
    /// Unsorted, unfiltered source items supplied by the caller.
    /// </summary>
    private readonly List<TItem> _sourceItems = [];

    /// <summary>
    /// Materialized view of filtered and sorted items (flattened across expanded tree branches).
    /// </summary>
    private readonly List<TItem> _displayItems = [];

    /// <summary>
    /// Current page slice of <see cref="_flattenedRows"/> rendered in the table body.
    /// </summary>
    private readonly List<FlattenedRow> _pageRows = [];

    /// <summary>
    /// Current page slice of items exposed via <see cref="CurrentPageItems"/>.
    /// </summary>
    private readonly List<TItem> _pageItems = [];

    /// <summary>
    /// Full flattened rows prior to pagination slicing.
    /// </summary>
    private readonly List<FlattenedRow> _flattenedRows = [];

    /// <summary>
    /// Active sort directions keyed by column key.
    /// </summary>
    private readonly Dictionary<string, NaiveDataTableSortOrder> _sortOrders = new(
        StringComparer.Ordinal
    );

    /// <summary>
    /// Active filter values keyed by column key.
    /// </summary>
    private readonly Dictionary<string, HashSet<string>> _activeFilters = new(
        StringComparer.Ordinal
    );

    /// <summary>
    /// Ordered checked row keys for <see cref="SelectionMode"/>.
    /// </summary>
    private readonly List<string> _checkedKeys = [];

    /// <summary>
    /// Fast lookup set mirroring <see cref="_checkedKeys"/>.
    /// </summary>
    private readonly HashSet<string> _checkedKeySet = new(StringComparer.Ordinal);

    /// <summary>
    /// Expanded row keys for <see cref="RenderExpand"/> and <see cref="ChildrenSelector"/> tree nodes.
    /// </summary>
    private readonly HashSet<string> _expandedKeySet = new(StringComparer.Ordinal);

    /// <summary>
    /// Collision-free synthetic row keys assigned per distinct non-null item when <see cref="RowKeySelector"/> is unset.
    /// </summary>
    private Dictionary<object, string> _defaultRowKeys = [];

    /// <summary>
    /// Monotonic counter generating unique synthetic row keys when <see cref="RowKeySelector"/> is unset.
    /// </summary>
    private long _nextDefaultRowKeyId;

    /// <summary>
    /// Cached set of selectable row keys on the current page used by <see cref="GetHeaderCheckState"/> and <see cref="ToggleAllChecked"/>.
    /// </summary>
    private readonly HashSet<string> _cachedPageSelectableKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Ordered list of distinct selectable row keys on the current page matching <see cref="_cachedPageSelectableKeys"/>.
    /// </summary>
    private readonly List<string> _cachedPageSelectableKeyList = [];

    /// <summary>
    /// Whether the cached header checkbox selection statistics match the current page and selection state.
    /// </summary>
    private bool _headerCheckCacheValid;

    /// <summary>
    /// Cached number of selectable rows on the current page.
    /// </summary>
    private int _cachedPageSelectableCount;

    /// <summary>
    /// Cached number of checked selectable rows on the current page.
    /// </summary>
    private int _cachedPageCheckedCount;

    /// <summary>
    /// Configured page-size choices for <see cref="_pageSizePicker"/>.
    /// </summary>
    private readonly List<int> _pageSizes = [10, 20, 50];

    /// <summary>
    /// Currently open column filter popover overlay backdrop.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeFilterOverlay;

    /// <summary>
    /// Currently open column filter surface.
    /// </summary>
    private NaivePopoverSurface? _activeFilterSurface;

    /// <summary>
    /// Host window owning <see cref="_activeFilterOverlay"/>.
    /// </summary>
    private Window? _filterHostWindow;

    /// <summary>
    /// Backing field for <see cref="TableSize"/>.
    /// </summary>
    private NaiveSize _tableSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="IsStriped"/>.
    /// </summary>
    private bool _isStriped;

    /// <summary>
    /// Backing field for <see cref="IsBordered"/>.
    /// </summary>
    private bool _isBordered = true;

    /// <summary>
    /// Backing field for <see cref="BottomBordered"/>.
    /// </summary>
    private bool _bottomBordered = true;

    /// <summary>
    /// Backing field for <see cref="ShowVerticalBorders"/>.
    /// </summary>
    private bool _showVerticalBorders;

    /// <summary>
    /// Backing field for <see cref="SingleColumn"/>.
    /// </summary>
    private bool _singleColumn;

    /// <summary>
    /// Backing field for <see cref="SelectionMode"/>.
    /// </summary>
    private NaiveDataTableSelectionMode _selectionMode = NaiveDataTableSelectionMode.None;

    /// <summary>
    /// Backing field for <see cref="SummaryPlacement"/>.
    /// </summary>
    private NaiveDataTableSummaryPlacement _summaryPlacement =
        NaiveDataTableSummaryPlacement.Bottom;

    /// <summary>
    /// Backing field for <see cref="SelectedIndex"/>.
    /// </summary>
    private int _selectedIndex = -1;

    /// <summary>
    /// Primary active sort column key for legacy <see cref="SortColumnKey"/> compatibility.
    /// </summary>
    private string? _sortColumnKey;

    /// <summary>
    /// Primary active sort direction for legacy <see cref="SortAscending"/> compatibility.
    /// </summary>
    private bool _sortAscending = true;

    /// <summary>
    /// Backing field for <see cref="MaxHeightOverride"/>.
    /// </summary>
    private double? _maxHeightOverride;

    /// <summary>
    /// Backing field for <see cref="ScrollX"/>.
    /// </summary>
    private double? _scrollX;

    /// <summary>
    /// Backing field for <see cref="PaginationEnabled"/>.
    /// </summary>
    private bool _paginationEnabled;

    /// <summary>
    /// Backing field for <see cref="Page"/>.
    /// </summary>
    private int _page = 1;

    /// <summary>
    /// Backing field for <see cref="PageSize"/>.
    /// </summary>
    private int _pageSize = 10;

    /// <summary>
    /// Backing field for <see cref="PaginateSinglePage"/>.
    /// </summary>
    private bool _paginateSinglePage = true;

    /// <summary>
    /// Backing field for <see cref="ShowSizePicker"/>.
    /// </summary>
    private bool _showSizePicker;

    /// <summary>
    /// Backing field for <see cref="ShowTotalCount"/>.
    /// </summary>
    private bool _showTotalCount = true;

    /// <summary>
    /// Backing field for <see cref="Remote"/>.
    /// </summary>
    private bool _remote;

    /// <summary>
    /// Backing field for <see cref="RemoteItemCount"/>.
    /// </summary>
    private int _remoteItemCount;

    /// <summary>
    /// Backing field for <see cref="PaginationPlacement"/>.
    /// </summary>
    private NaiveTitlePlacement _paginationPlacement = NaiveTitlePlacement.Right;

    /// <summary>
    /// Backing field for <see cref="TreeIndent"/>.
    /// </summary>
    private double _treeIndent = 16.0;

    /// <summary>
    /// Backing field for <see cref="RowKeySelector"/>.
    /// </summary>
    private Func<TItem, string>? _rowKeySelector;

    /// <summary>
    /// Backing field for <see cref="RowCheckDisabled"/>.
    /// </summary>
    private Func<TItem, bool>? _rowCheckDisabled;

    /// <summary>
    /// Backing field for <see cref="RenderExpand"/>.
    /// </summary>
    private Func<TItem, Element>? _renderExpand;

    /// <summary>
    /// Backing field for <see cref="RowExpandable"/>.
    /// </summary>
    private Func<TItem, bool>? _rowExpandable;

    /// <summary>
    /// Backing field for <see cref="ChildrenSelector"/>.
    /// </summary>
    private Func<TItem, IEnumerable<TItem>?>? _childrenSelector;

    /// <summary>
    /// Backing field for <see cref="RowBackgroundSelector"/>.
    /// </summary>
    private Func<TItem, int, Color?>? _rowBackgroundSelector;

    /// <summary>
    /// Backing field for <see cref="EmptyContent"/>.
    /// </summary>
    private Element? _emptyContent;

    /// <summary>
    /// Re-entrancy guard preventing programmatic pagination sync from triggering duplicate user events.
    /// </summary>
    private bool _syncingPagination;

    /// <summary>
    /// Explicit custom empty-state text, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customEmptyText;

    /// <summary>
    /// Tracks whether this table is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Occurs when a data row is clicked and selected.
    /// </summary>
    public event Action<TItem, int>? RowSelected;

    /// <summary>
    /// Occurs whenever primary sorting state changes (<c>(columnKey, isAscending)</c>).
    /// </summary>
    public event Action<string?, bool>? SortChanged;

    /// <summary>
    /// Occurs whenever any column sort order changes (supports multi-column sorting).
    /// </summary>
    public event Action<IReadOnlyDictionary<string, NaiveDataTableSortOrder>>? SortStatesChanged;

    /// <summary>
    /// Occurs whenever column filter values change.
    /// </summary>
    public event Action<string, IReadOnlyCollection<string>>? FilterChanged;

    /// <summary>
    /// Occurs whenever checked row keys change in <see cref="NaiveDataTableSelectionMode.Multiple"/> or <see cref="NaiveDataTableSelectionMode.Single"/> mode.
    /// </summary>
    public event Action<IReadOnlyList<string>>? CheckedRowKeysChanged;

    /// <summary>
    /// Occurs whenever expanded row keys change (for expandable details or tree data).
    /// </summary>
    public event Action<IReadOnlyList<string>>? ExpandedRowKeysChanged;

    /// <summary>
    /// Occurs when the active page number changes.
    /// </summary>
    public event Action<int>? PageChanged;

    /// <summary>
    /// Occurs when the page size changes via <see cref="ShowSizePicker"/> or <see cref="PageSize"/>.
    /// </summary>
    public event Action<int>? PageSizeChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDataTable{TItem}"/> class.
    /// </summary>
    public NaiveDataTable()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        BorderThickness = 0.0;
        Padding = new Thickness(0.0);
        FontSize = 14.0;

        _gridSurface = new NaiveDataTableGridSurface<TItem>(this);
        _spinWrapper = new NaiveSpin(_gridSurface, show: false)
        {
            BorderThickness = 0.0,
            Padding = new Thickness(0.0),
        };

        _paginationTotalText = new TextBlock
        {
            FontSize = 13.0,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
        };

        _pageSizeButton = new NaiveButton(NaiveI18n.Current.FormatPageSize(_pageSize)).Size(
            NaiveSize.Small
        );
        _pageSizePicker = new NaivePopselect(_pageSizeButton, BuildPageSizeOptions())
            .SetSize(NaiveSize.Small)
            .SetValue("10")
            .SetPlacement(NaivePopoverPlacement.TopEnd);
        _pageSizePicker.ValueChanged += (val, _) =>
        {
            if (
                !_syncingPagination
                && !Loading
                && int.TryParse(val, out int nextSize)
                && nextSize > 0
            )
            {
                SetPageSizeInternal(nextSize, notify: true);
            }
        };
        _pageSizePicker.IsVisible = false;

        _pagination = new NaivePagination(1, 1);
        _pagination.PageChanged += nextPage =>
        {
            if (!_syncingPagination && !Loading)
            {
                SetPageInternal(nextPage, notify: true);
            }
        };

        _paginationHost = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
        };
        _paginationHost.Add(_paginationTotalText);
        _paginationHost.Add(_pageSizePicker);
        _paginationHost.Add(_pagination);

        _rootStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0.0 };
        _rootStack.Add(_spinWrapper);

        Content = _rootStack;
    }

    /// <summary>
    /// Gets the read-only list of configured top-level columns.
    /// </summary>
    public IReadOnlyList<NaiveTableColumn<TItem>> Columns => _columns;

    /// <summary>
    /// Gets the read-only list of flattened leaf data columns.
    /// </summary>
    public IReadOnlyList<NaiveTableColumn<TItem>> LeafColumns => _leafColumns;

    /// <summary>
    /// Gets the read-only list of all currently filtered and sorted row items.
    /// </summary>
    public IReadOnlyList<TItem> DisplayItems => _displayItems;

    /// <summary>
    /// Gets the read-only list of items displayed on the current page (equals <see cref="DisplayItems"/> when pagination is disabled).
    /// </summary>
    public IReadOnlyList<TItem> CurrentPageItems => _pageItems;

    /// <summary>
    /// Gets the read-only list of currently checked row keys.
    /// </summary>
    public IReadOnlyList<string> CheckedRowKeys => _checkedKeys;

    /// <summary>
    /// Gets the read-only list of currently expanded row keys.
    /// </summary>
    public IReadOnlyList<string> ExpandedRowKeys => [.. _expandedKeySet];

    /// <summary>
    /// Gets active column sort directions keyed by column key.
    /// </summary>
    public IReadOnlyDictionary<string, NaiveDataTableSortOrder> SortOrders => _sortOrders;

    /// <summary>
    /// Gets or sets the table density tier controlling row and header heights.
    /// </summary>
    public NaiveSize TableSize
    {
        get => _tableSize;
        set
        {
            if (_tableSize != value)
            {
                _tableSize = value;
                _gridSurface.InvalidateLayoutAndVisual();
                InvalidateMeasure();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether alternating rows show subtle zebra striping.
    /// </summary>
    public bool IsStriped
    {
        get => _isStriped;
        set
        {
            if (_isStriped != value)
            {
                _isStriped = value;
                _gridSurface.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the outer table border is drawn (defaults to <c>true</c>).
    /// </summary>
    public bool IsBordered
    {
        get => _isBordered;
        set
        {
            if (_isBordered != value)
            {
                _isBordered = value;
                _gridSurface.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the last row draws a bottom divider when <see cref="IsBordered"/> is <c>false</c>.
    /// </summary>
    public bool BottomBordered
    {
        get => _bottomBordered;
        set
        {
            if (_bottomBordered != value)
            {
                _bottomBordered = value;
                _gridSurface.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether vertical column separator lines are rendered.
    /// </summary>
    public bool ShowVerticalBorders
    {
        get => _showVerticalBorders;
        set
        {
            if (_showVerticalBorders != value)
            {
                _showVerticalBorders = value;
                _gridSurface.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether columns are NOT separated by vertical lines (NaiveUI <c>single-line</c>, inverse of <see cref="ShowVerticalBorders"/>).
    /// </summary>
    public bool SingleLine
    {
        get => !_showVerticalBorders;
        set => ShowVerticalBorders = !value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether horizontal row dividers are hidden (NaiveUI <c>single-column</c>, defaults to <c>false</c>).
    /// </summary>
    public bool SingleColumn
    {
        get => _singleColumn;
        set
        {
            if (_singleColumn != value)
            {
                _singleColumn = value;
                _gridSurface.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the row selection mode (<see cref="NaiveDataTableSelectionMode.None"/>, <see cref="NaiveDataTableSelectionMode.Multiple"/>, or <see cref="NaiveDataTableSelectionMode.Single"/>).
    /// </summary>
    public NaiveDataTableSelectionMode SelectionMode
    {
        get => _selectionMode;
        set
        {
            if (_selectionMode != value)
            {
                _selectionMode = value;
                if (value == NaiveDataTableSelectionMode.Single && _checkedKeys.Count > 1)
                {
                    string keep = _checkedKeys[0];
                    _checkedKeys.Clear();
                    _checkedKeySet.Clear();
                    _checkedKeys.Add(keep);
                    _checkedKeySet.Add(keep);
                }

                _headerCheckCacheValid = false;
                _gridSurface.InvalidateLayoutAndVisual();
                InvalidateMeasure();
            }
        }
    }

    /// <summary>
    /// Gets or sets where the summary row is rendered when any column defines <see cref="NaiveTableColumn{TItem}.SummarySelector"/>.
    /// </summary>
    public NaiveDataTableSummaryPlacement SummaryPlacement
    {
        get => _summaryPlacement;
        set
        {
            if (_summaryPlacement != value)
            {
                _summaryPlacement = value;
                _gridSurface.InvalidateLayoutAndVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the zero-based index of the clicked/selected row in <see cref="CurrentPageItems"/>, or <c>-1</c>.
    /// </summary>
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int next = value < 0 || value >= _pageItems.Count ? -1 : value;
            if (_selectedIndex != next)
            {
                _selectedIndex = next;
                _gridSurface.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets the primary active sort column key, or <c>null</c> if unsorted.
    /// </summary>
    public string? SortColumnKey => _sortColumnKey;

    /// <summary>
    /// Gets a value indicating whether the primary active sort order is ascending.
    /// </summary>
    public bool SortAscending => _sortAscending;

    /// <summary>
    /// Gets or sets an optional maximum table height in DIPs enabling sticky-header vertical scrolling.
    /// </summary>
    public double? MaxHeightOverride
    {
        get => _maxHeightOverride;
        set
        {
            double? next = value is > 0.0 ? value : null;
            bool virtualizationToggled = _maxHeightOverride.HasValue != next.HasValue;
            _maxHeightOverride = next;
            if (virtualizationToggled)
            {
                _gridSurface.RebuildMountedElements();
            }

            _gridSurface.InvalidateLayoutAndVisual();
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets an optional minimum horizontal scroll width in DIPs enabling horizontal scrolling and fixed columns.
    /// </summary>
    public double? ScrollX
    {
        get => _scrollX;
        set
        {
            _scrollX = value is > 0.0 ? value : null;
            _gridSurface.InvalidateLayoutAndVisual();
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the loading spinner overlay is displayed and pagination/table interactions are locked.
    /// </summary>
    public bool Loading
    {
        get => _spinWrapper.Show;
        set
        {
            _spinWrapper.Show = value;
            if (value)
            {
                CloseFilterPopover();
            }

            SyncPaginationEnabledState();
            _gridSurface.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets optional description text displayed below the loading spinner when <see cref="Loading"/> is <c>true</c>.
    /// </summary>
    public string? LoadingDescription
    {
        get => _spinWrapper.Description;
        set => _spinWrapper.Description = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether built-in pagination is enabled.
    /// </summary>
    public bool PaginationEnabled
    {
        get => _paginationEnabled;
        set
        {
            if (_paginationEnabled != value)
            {
                _paginationEnabled = value;
                RebuildPageSliceAndChrome();
            }
        }
    }

    /// <summary>
    /// Gets or sets the 1-based active page number when <see cref="PaginationEnabled"/> is <c>true</c>.
    /// </summary>
    public int Page
    {
        get => _page;
        set => SetPageInternal(value, notify: false);
    }

    /// <summary>
    /// Gets or sets the number of rows per page when <see cref="PaginationEnabled"/> is <c>true</c> (defaults to <c>10</c>).
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        set => SetPageSizeInternal(value, notify: false);
    }

    /// <summary>
    /// Gets or sets a value indicating whether pagination remains visible when all items fit on a single page.
    /// </summary>
    public bool PaginateSinglePage
    {
        get => _paginateSinglePage;
        set
        {
            if (_paginateSinglePage != value)
            {
                _paginateSinglePage = value;
                SyncPaginationControls();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the page-size dropdown selector is shown beside <see cref="NaivePagination"/>.
    /// </summary>
    public bool ShowSizePicker
    {
        get => _showSizePicker;
        set
        {
            if (_showSizePicker != value)
            {
                _showSizePicker = value;
                SyncPaginationControls();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether a total row count caption appears beside pagination.
    /// </summary>
    public bool ShowTotalCount
    {
        get => _showTotalCount;
        set
        {
            if (_showTotalCount != value)
            {
                _showTotalCount = value;
                SyncPaginationControls();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether sorting, filtering, and pagination are handled remotely by the caller.
    /// </summary>
    public bool Remote
    {
        get => _remote;
        set
        {
            if (_remote != value)
            {
                _remote = value;
                RebuildDisplayItems();
            }
        }
    }

    /// <summary>
    /// Gets or sets the total item count used to compute total pages when <see cref="Remote"/> is <c>true</c>.
    /// </summary>
    public int RemoteItemCount
    {
        get => _remoteItemCount;
        set
        {
            int clamped = Math.Max(0, value);
            if (_remoteItemCount != clamped)
            {
                _remoteItemCount = clamped;
                SyncPaginationControls();
            }
        }
    }

    /// <summary>
    /// Gets or sets horizontal alignment of the pagination bar (defaults to <see cref="NaiveTitlePlacement.Right"/>).
    /// </summary>
    public NaiveTitlePlacement PaginationPlacement
    {
        get => _paginationPlacement;
        set
        {
            if (_paginationPlacement != value)
            {
                _paginationPlacement = value;
                _paginationHost.HorizontalAlignment = value switch
                {
                    NaiveTitlePlacement.Left => HorizontalAlignment.Left,
                    NaiveTitlePlacement.Center => HorizontalAlignment.Center,
                    _ => HorizontalAlignment.Right,
                };
            }
        }
    }

    /// <summary>
    /// Gets or sets the horizontal indent per nesting level in DIPs for tree data (defaults to <c>16</c>).
    /// </summary>
    public double TreeIndent
    {
        get => _treeIndent;
        set
        {
            _treeIndent = Math.Max(8.0, value);
            _gridSurface.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a key selector uniquely identifying each row for checkbox selection and row expansion.
    /// </summary>
    public Func<TItem, string>? RowKeySelector
    {
        get => _rowKeySelector;
        set
        {
            _rowKeySelector = value;
            RebuildDisplayItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional predicate returning <c>true</c> to disable selection checkboxes/radios for specific rows.
    /// </summary>
    public Func<TItem, bool>? RowCheckDisabled
    {
        get => _rowCheckDisabled;
        set
        {
            _rowCheckDisabled = value;
            _headerCheckCacheValid = false;
            _gridSurface.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an expandable detail row content factory mirroring NaiveUI's <c>type: 'expand'</c> column.
    /// </summary>
    public Func<TItem, Element>? RenderExpand
    {
        get => _renderExpand;
        set
        {
            _renderExpand = value;
            RebuildDisplayItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional predicate controlling whether individual rows can be expanded when <see cref="RenderExpand"/> is set.
    /// </summary>
    public Func<TItem, bool>? RowExpandable
    {
        get => _rowExpandable;
        set
        {
            _rowExpandable = value;
            RebuildDisplayItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional child selector enabling hierarchical tree rows inside the data table.
    /// </summary>
    public Func<TItem, IEnumerable<TItem>?>? ChildrenSelector
    {
        get => _childrenSelector;
        set
        {
            _childrenSelector = value;
            RebuildDisplayItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom row background tint selector (<c>row, index =&gt; Color?</c>).
    /// </summary>
    public Func<TItem, int, Color?>? RowBackgroundSelector
    {
        get => _rowBackgroundSelector;
        set
        {
            _rowBackgroundSelector = value;
            _gridSurface.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets placeholder text rendered when no rows match (defaults to <see cref="NaiveLocale.NoData"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string EmptyText
    {
        get => _customEmptyText ?? NaiveI18n.Current.NoData;
        set
        {
            _customEmptyText = value ?? string.Empty;
            _gridSurface.RebuildMountedElements();
            _gridSurface.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom empty-state element mirroring NaiveUI's <c>#empty</c> slot.
    /// </summary>
    public Element? EmptyContent
    {
        get => _emptyContent;
        set
        {
            _emptyContent = value;
            _gridSurface.RebuildMountedElements();
            _gridSurface.InvalidateLayoutAndVisual();
        }
    }

    /// <summary>
    /// Gets internal flattened rows for the current page.
    /// </summary>
    internal IReadOnlyList<FlattenedRow> PageRows => _pageRows;

    /// <summary>
    /// Gets a value indicating whether the table renders a leading expand-chevron column for <see cref="RenderExpand"/>.
    /// </summary>
    internal bool HasExpandColumn => _renderExpand is not null;

    /// <summary>
    /// Gets a value indicating whether any leaf column defines a summary cell generator.
    /// </summary>
    internal bool HasSummaryRow
    {
        get
        {
            for (int i = 0; i < _leafColumns.Count; i++)
            {
                if (_leafColumns[i].SummarySelector is not null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Gets a value indicating whether any top-level column is a grouped header spanning child columns.
    /// </summary>
    internal bool HasGroupedHeaders
    {
        get
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsGroup)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Adds a typed column (or grouped parent column) fluently.
    /// </summary>
    /// <param name="column">
    /// Column definition.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> AddColumn(NaiveTableColumn<TItem> column)
    {
        ArgumentNullException.ThrowIfNull(column);
        _columns.Add(column);
        RebuildLeafColumns();

        if (column.DefaultSortOrder != NaiveDataTableSortOrder.None && column.IsSortable)
        {
            _sortOrders[column.Key] = column.DefaultSortOrder;
            SyncPrimarySortFields();
        }

        if (column.IsGroup)
        {
            for (int i = 0; i < column.Children.Count; i++)
            {
                NaiveTableColumn<TItem> child = column.Children[i];
                if (child.DefaultSortOrder != NaiveDataTableSortOrder.None && child.IsSortable)
                {
                    _sortOrders[child.Key] = child.DefaultSortOrder;
                    SyncPrimarySortFields();
                }
            }
        }

        RebuildDisplayItems();
        return this;
    }

    /// <summary>
    /// Replaces all configured columns fluently.
    /// </summary>
    /// <param name="columns">
    /// New column definitions.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetColumns(IEnumerable<NaiveTableColumn<TItem>> columns)
    {
        // Materialize incoming columns before clearing internal state so self-writeback or enumeration failures stay safe.
        List<NaiveTableColumn<TItem>> nextColumns = columns is not null ? [.. columns] : [];

        _columns.Clear();
        _leafColumns.Clear();
        _sortOrders.Clear();
        _activeFilters.Clear();
        _sortColumnKey = null;
        _sortAscending = true;
        CloseFilterPopover();

        _columns.AddRange(nextColumns);

        RebuildLeafColumns();
        for (int i = 0; i < _leafColumns.Count; i++)
        {
            NaiveTableColumn<TItem> col = _leafColumns[i];
            if (col.DefaultSortOrder != NaiveDataTableSortOrder.None && col.IsSortable)
            {
                _sortOrders[col.Key] = col.DefaultSortOrder;
            }
        }

        SyncPrimarySortFields();
        RebuildDisplayItems();
        return this;
    }

    /// <summary>
    /// Replaces the table's row items fluently.
    /// </summary>
    /// <param name="items">
    /// Source data items.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetItems(IEnumerable<TItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        // Materialize incoming items first so deferred queries referencing table views or mid-enumeration exceptions preserve state.
        List<TItem> nextItems = [.. items];

        if (_defaultRowKeys.Count > 0)
        {
            PruneDefaultRowKeys(nextItems);
        }

        _sourceItems.Clear();
        _sourceItems.AddRange(nextItems);
        _selectedIndex = -1;
        RebuildDisplayItems();
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsStriped"/> fluently.
    /// </summary>
    /// <param name="striped">
    /// Whether to enable zebra striping.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> Striped(bool striped = true)
    {
        IsStriped = striped;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TableSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Table density tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetSize(NaiveSize size)
    {
        TableSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsBordered"/>, <see cref="SingleLine"/>, and <see cref="SingleColumn"/> fluently.
    /// </summary>
    /// <param name="bordered">
    /// Whether the outer border is drawn.
    /// </param>
    /// <param name="singleLine">
    /// Whether vertical column dividers are hidden.
    /// </param>
    /// <param name="singleColumn">
    /// Whether horizontal row dividers are hidden.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetBorders(
        bool bordered = true,
        bool singleLine = true,
        bool singleColumn = false
    )
    {
        IsBordered = bordered;
        SingleLine = singleLine;
        SingleColumn = singleColumn;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SelectionMode"/> and optional <see cref="RowKeySelector"/> fluently.
    /// </summary>
    /// <param name="mode">
    /// Row selection mode.
    /// </param>
    /// <param name="rowKeySelector">
    /// Optional stable row key selector.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetSelectionMode(
        NaiveDataTableSelectionMode mode,
        Func<TItem, string>? rowKeySelector = null
    )
    {
        if (rowKeySelector is not null)
        {
            _rowKeySelector = rowKeySelector;
        }

        SelectionMode = mode;
        RebuildDisplayItems();
        return this;
    }

    /// <summary>
    /// Configures <see cref="RowKeySelector"/> fluently.
    /// </summary>
    /// <param name="selector">
    /// Row key selector delegate.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetRowKey(Func<TItem, string>? selector)
    {
        RowKeySelector = selector;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RowCheckDisabled"/> fluently.
    /// </summary>
    /// <param name="predicate">
    /// Predicate disabling selection for matching rows.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetRowCheckDisabled(Func<TItem, bool>? predicate)
    {
        RowCheckDisabled = predicate;
        return this;
    }

    /// <summary>
    /// Replaces checked row keys programmatically fluently.
    /// </summary>
    /// <param name="keys">
    /// Row keys to mark checked.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetCheckedRowKeys(IEnumerable<string> keys)
    {
        // Materialize and deduplicate incoming keys before mutating backing state so self-writeback (e.g. CheckedRowKeys) preserves data.
        List<string> nextKeys = [];
        HashSet<string> nextSet = new(StringComparer.Ordinal);
        if (keys is not null)
        {
            foreach (string key in keys)
            {
                if (nextSet.Add(key))
                {
                    nextKeys.Add(key);
                    if (_selectionMode == NaiveDataTableSelectionMode.Single)
                    {
                        break;
                    }
                }
            }
        }

        _checkedKeys.Clear();
        _checkedKeySet.Clear();
        for (int i = 0; i < nextKeys.Count; i++)
        {
            string key = nextKeys[i];
            _checkedKeys.Add(key);
            _checkedKeySet.Add(key);
        }

        _headerCheckCacheValid = false;
        _gridSurface.InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Invalidates cached row-check selection statistics so callers whose <see cref="RowCheckDisabled"/>
    /// predicate depends on external mutable state can refresh the header checkbox immediately.
    /// </summary>
    public void RefreshSelectionState()
    {
        _headerCheckCacheValid = false;
        _gridSurface.InvalidateVisual();
    }

    /// <summary>
    /// Configures expandable detail rows fluently.
    /// </summary>
    /// <param name="renderExpand">
    /// Delegate returning expanded detail content for a row.
    /// </param>
    /// <param name="rowExpandable">
    /// Optional predicate restricting which rows may expand.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetExpandable(
        Func<TItem, Element>? renderExpand,
        Func<TItem, bool>? rowExpandable = null
    )
    {
        _rowExpandable = rowExpandable;
        RenderExpand = renderExpand;
        return this;
    }

    /// <summary>
    /// Configures hierarchical tree data expansion fluently.
    /// </summary>
    /// <param name="childrenSelector">
    /// Delegate returning child items for a parent row.
    /// </param>
    /// <param name="indent">
    /// Indent per nesting level in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetTreeData(
        Func<TItem, IEnumerable<TItem>?>? childrenSelector,
        double indent = 16.0
    )
    {
        _treeIndent = Math.Max(8.0, indent);
        ChildrenSelector = childrenSelector;
        return this;
    }

    /// <summary>
    /// Configures integrated <see cref="NaivePagination"/> fluently.
    /// </summary>
    /// <param name="pageSize">
    /// Rows per page.
    /// </param>
    /// <param name="showSizePicker">
    /// Whether to display the page-size dropdown.
    /// </param>
    /// <param name="paginateSinglePage">
    /// Whether to show pagination even when only one page exists.
    /// </param>
    /// <param name="pageSizes">
    /// Optional custom page-size presets.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetPagination(
        int pageSize = 10,
        bool showSizePicker = false,
        bool paginateSinglePage = true,
        IEnumerable<int>? pageSizes = null
    )
    {
        _pageSize = Math.Max(1, pageSize);
        _showSizePicker = showSizePicker;
        _paginateSinglePage = paginateSinglePage;
        if (pageSizes is not null)
        {
            List<int> nextSizes = [];
            foreach (int size in pageSizes)
            {
                if (size > 0 && !nextSizes.Contains(size))
                {
                    nextSizes.Add(size);
                }
            }

            _pageSizes.Clear();
            _pageSizes.AddRange(nextSizes);

            if (_pageSizes.Count == 0)
            {
                _pageSizes.Add(_pageSize);
            }

            _pageSizePicker.SetOptions(BuildPageSizeOptions());
        }

        _pageSizeButton.Text = NaiveI18n.Current.FormatPageSize(_pageSize);
        _pageSizePicker.SetValue(_pageSize.ToString());
        _paginationEnabled = true;
        _page = 1;
        RebuildPageSliceAndChrome();
        return this;
    }

    /// <summary>
    /// Configures <see cref="MaxHeightOverride"/> and optional <see cref="ScrollX"/> fluently.
    /// </summary>
    /// <param name="maxHeight">
    /// Maximum vertical table height in DIPs (enables sticky-header scrolling).
    /// </param>
    /// <param name="scrollX">
    /// Optional horizontal scroll width in DIPs (enables pinned columns).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetScroll(double? maxHeight = null, double? scrollX = null)
    {
        _maxHeightOverride = maxHeight is > 0.0 ? maxHeight : null;
        _scrollX = scrollX is > 0.0 ? scrollX : null;
        _gridSurface.InvalidateLayoutAndVisual();
        InvalidateMeasure();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Loading"/> state fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether the loading spinner overlay is shown.
    /// </param>
    /// <param name="description">
    /// Optional spinner caption.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetLoading(bool loading, string? description = null)
    {
        Loading = loading;
        if (description is not null)
        {
            LoadingDescription = description;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="SummaryPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Top or bottom placement of the summary row.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetSummaryPlacement(NaiveDataTableSummaryPlacement placement)
    {
        SummaryPlacement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RowBackgroundSelector"/> fluently.
    /// </summary>
    /// <param name="selector">
    /// Row background tint selector.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetRowBackground(Func<TItem, int, Color?>? selector)
    {
        RowBackgroundSelector = selector;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EmptyContent"/> fluently.
    /// </summary>
    /// <param name="empty">
    /// Custom empty-state element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetEmpty(Element? empty)
    {
        EmptyContent = empty;
        return this;
    }

    /// <summary>
    /// Cycles sorting on a sortable column: None -> Ascend -> Descend -> None.
    /// </summary>
    /// <param name="columnKey">
    /// Target column key.
    /// </param>
    public void ToggleSort(string columnKey)
    {
        NaiveTableColumn<TItem>? col = FindLeafColumn(columnKey);
        if (col is null || !col.IsSortable)
        {
            return;
        }

        NaiveDataTableSortOrder current = GetSortOrder(columnKey);
        NaiveDataTableSortOrder next = current switch
        {
            NaiveDataTableSortOrder.None => NaiveDataTableSortOrder.Ascend,
            NaiveDataTableSortOrder.Ascend => NaiveDataTableSortOrder.Descend,
            _ => NaiveDataTableSortOrder.None,
        };

        SetSortOrder(columnKey, next);
    }

    /// <summary>
    /// Explicitly assigns a column's sort direction, preserving other columns when multi-column sort priority is configured.
    /// </summary>
    /// <param name="columnKey">
    /// Target column key.
    /// </param>
    /// <param name="order">
    /// Desired sort order.
    /// </param>
    public void SetSortOrder(string columnKey, NaiveDataTableSortOrder order)
    {
        NaiveTableColumn<TItem>? col = FindLeafColumn(columnKey);
        if (col is null || !col.IsSortable)
        {
            return;
        }

        // Single-sort columns clear other sort columns; multi-sort columns (SortPriority > 0) keep peer multi-sorters.
        if (col.SortPriority <= 0)
        {
            _sortOrders.Clear();
        }
        else
        {
            List<string>? toRemove = null;
            foreach (string key in _sortOrders.Keys)
            {
                if (string.Equals(key, columnKey, StringComparison.Ordinal))
                {
                    continue;
                }

                NaiveTableColumn<TItem>? other = FindLeafColumn(key);
                if (other is null || other.SortPriority <= 0)
                {
                    toRemove ??= [];
                    toRemove.Add(key);
                }
            }

            if (toRemove is not null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    _sortOrders.Remove(toRemove[i]);
                }
            }
        }

        if (order == NaiveDataTableSortOrder.None)
        {
            _sortOrders.Remove(columnKey);
        }
        else
        {
            _sortOrders[columnKey] = order;
        }

        SyncPrimarySortFields();
        RebuildDisplayItems();
        SortChanged?.Invoke(_sortColumnKey, _sortAscending);
        SortStatesChanged?.Invoke(
            new Dictionary<string, NaiveDataTableSortOrder>(_sortOrders, StringComparer.Ordinal)
        );
    }

    /// <summary>
    /// Clears all active column sorters and restores source ordering.
    /// </summary>
    public void ClearSorters()
    {
        if (_sortOrders.Count == 0)
        {
            return;
        }

        _sortOrders.Clear();
        SyncPrimarySortFields();
        RebuildDisplayItems();
        SortChanged?.Invoke(null, true);
        SortStatesChanged?.Invoke(
            new Dictionary<string, NaiveDataTableSortOrder>(StringComparer.Ordinal)
        );
    }

    /// <summary>
    /// Returns the active sort order for <paramref name="columnKey"/>.
    /// </summary>
    /// <param name="columnKey">
    /// Column key.
    /// </param>
    /// <returns>
    /// Current <see cref="NaiveDataTableSortOrder"/>.
    /// </returns>
    public NaiveDataTableSortOrder GetSortOrder(string columnKey) =>
        _sortOrders.TryGetValue(columnKey, out NaiveDataTableSortOrder order)
            ? order
            : NaiveDataTableSortOrder.None;

    /// <summary>
    /// Applies or clears filter values on a filterable column.
    /// </summary>
    /// <param name="columnKey">
    /// Target column key.
    /// </param>
    /// <param name="values">
    /// Active filter values, or empty/null to clear the filter.
    /// </param>
    public void SetColumnFilter(string columnKey, IEnumerable<string>? values)
    {
        NaiveTableColumn<TItem>? col = FindLeafColumn(columnKey);
        if (col is null || !col.IsFilterable)
        {
            return;
        }

        HashSet<string> next = new(StringComparer.Ordinal);
        if (values is not null)
        {
            foreach (string v in values)
            {
                next.Add(v);
                if (!col.FilterMultiple)
                {
                    break;
                }
            }
        }

        if (next.Count == 0)
        {
            _activeFilters.Remove(columnKey);
        }
        else
        {
            _activeFilters[columnKey] = next;
        }

        _page = 1;
        RebuildDisplayItems();
        FilterChanged?.Invoke(columnKey, [.. next]);
    }

    /// <summary>
    /// Clears all active column filters.
    /// </summary>
    public void ClearFilters()
    {
        if (_activeFilters.Count == 0)
        {
            return;
        }

        List<string> keys = [.. _activeFilters.Keys];
        _activeFilters.Clear();
        _page = 1;
        RebuildDisplayItems();
        for (int i = 0; i < keys.Count; i++)
        {
            FilterChanged?.Invoke(keys[i], []);
        }
    }

    /// <summary>
    /// Returns active filter values for <paramref name="columnKey"/>.
    /// </summary>
    /// <param name="columnKey">
    /// Column key.
    /// </param>
    /// <returns>
    /// Active filter values, or an empty collection.
    /// </returns>
    public IReadOnlyCollection<string> GetColumnFilterValues(string columnKey) =>
        _activeFilters.TryGetValue(columnKey, out HashSet<string>? set) ? [.. set] : [];

    /// <summary>
    /// Toggles selection state for <paramref name="item"/> in checkbox or radio selection mode.
    /// </summary>
    /// <param name="item">
    /// Row item to toggle.
    /// </param>
    public void ToggleRowChecked(TItem item)
    {
        if (_selectionMode == NaiveDataTableSelectionMode.None)
        {
            return;
        }

        if (_rowCheckDisabled is not null && _rowCheckDisabled(item))
        {
            return;
        }

        string key = ResolveRowKey(item, -1);
        ToggleRowKeyChecked(key);
    }

    /// <summary>
    /// Toggles selection state for all enabled rows currently visible on the active page in <see cref="NaiveDataTableSelectionMode.Multiple"/> mode.
    /// </summary>
    public void ToggleAllChecked()
    {
        if (_selectionMode != NaiveDataTableSelectionMode.Multiple)
        {
            return;
        }

        EnsureHeaderCheckCache();
        if (_cachedPageSelectableCount == 0)
        {
            return;
        }

        bool allChecked = _cachedPageCheckedCount == _cachedPageSelectableCount;
        if (allChecked)
        {
            bool removedAny = false;
            for (int i = 0; i < _cachedPageSelectableKeyList.Count; i++)
            {
                if (_checkedKeySet.Remove(_cachedPageSelectableKeyList[i]))
                {
                    removedAny = true;
                }
            }

            if (removedAny)
            {
                // Compact the ordered list in a single O(N) pass instead of O(N^2) per-key removals.
                _checkedKeys.RemoveAll(key => !_checkedKeySet.Contains(key));
            }

            _cachedPageCheckedCount = 0;
        }
        else
        {
            for (int i = 0; i < _cachedPageSelectableKeyList.Count; i++)
            {
                string key = _cachedPageSelectableKeyList[i];
                if (_checkedKeySet.Add(key))
                {
                    _checkedKeys.Add(key);
                }
            }

            _cachedPageCheckedCount = _cachedPageSelectableCount;
        }

        _gridSurface.InvalidateVisual();
        CheckedRowKeysChanged?.Invoke([.. _checkedKeys]);
    }

    /// <summary>
    /// Toggles expansion for the row identified by <paramref name="rowKey"/> (detail panel or tree children).
    /// </summary>
    /// <param name="rowKey">
    /// Stable row key.
    /// </param>
    public void ToggleRowExpand(string rowKey)
    {
        if (string.IsNullOrEmpty(rowKey))
        {
            return;
        }

        if (!_expandedKeySet.Add(rowKey))
        {
            _expandedKeySet.Remove(rowKey);
        }

        RebuildDisplayItems();
        ExpandedRowKeysChanged?.Invoke([.. _expandedKeySet]);
    }

    /// <summary>
    /// Replaces expanded row keys programmatically.
    /// </summary>
    /// <param name="keys">
    /// Row keys to expand.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDataTable{TItem}"/> instance.
    /// </returns>
    public NaiveDataTable<TItem> SetExpandedRowKeys(IEnumerable<string> keys)
    {
        HashSet<string> nextExpanded = new(StringComparer.Ordinal);
        if (keys is not null)
        {
            foreach (string key in keys)
            {
                nextExpanded.Add(key);
            }
        }

        _expandedKeySet.Clear();
        foreach (string key in nextExpanded)
        {
            _expandedKeySet.Add(key);
        }

        RebuildDisplayItems();
        return this;
    }

    /// <summary>
    /// Expands all expandable rows or tree parent nodes.
    /// </summary>
    public void ExpandAll()
    {
        _expandedKeySet.Clear();
        CollectExpandableKeys(_sourceItems, 0);
        RebuildDisplayItems();
        ExpandedRowKeysChanged?.Invoke([.. _expandedKeySet]);
    }

    /// <summary>
    /// Collapses all expanded rows and tree parent nodes.
    /// </summary>
    public void CollapseAll()
    {
        if (_expandedKeySet.Count == 0)
        {
            return;
        }

        _expandedKeySet.Clear();
        RebuildDisplayItems();
        ExpandedRowKeysChanged?.Invoke([]);
    }

    /// <summary>
    /// Closes any open column filter popover when detached from the visual tree.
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
        if (newRoot is not null)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            ApplyLocale();
        }
        else
        {
            if (_localeSubscribed)
            {
                NaiveI18n.Changed -= HandleLocaleChanged;
                _localeSubscribed = false;
            }

            CloseFilterPopover();
            _gridSurface.ReleaseCaptures();
        }
    }

    /// <summary>
    /// Cleans up active overlays, captures, locale subscription, and reusable empty-state content on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        CloseFilterPopover();
        _gridSurface.ReleaseCaptures();
        _gridSurface.DetachEmptyContent();
        base.OnDispose();
    }

    /// <summary>
    /// Handles runtime locale changes by refreshing pagination labels and default empty-state visuals.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => ApplyLocale();

    /// <summary>
    /// Refreshes localized page-size options, total count summary, and default empty state.
    /// </summary>
    private void ApplyLocale()
    {
        _pageSizePicker.SetOptions(BuildPageSizeOptions());
        SyncPaginationControls();
        _gridSurface.InvalidateVisual();
    }

    /// <summary>
    /// Returns whether <paramref name="rowKey"/> is currently checked.
    /// </summary>
    /// <param name="rowKey">
    /// Row key.
    /// </param>
    /// <returns>
    /// <c>true</c> if checked; otherwise <c>false</c>.
    /// </returns>
    internal bool IsRowKeyChecked(string rowKey) => _checkedKeySet.Contains(rowKey);

    /// <summary>
    /// Returns whether <paramref name="item"/> has its selection control disabled.
    /// </summary>
    /// <param name="item">
    /// Row item.
    /// </param>
    /// <returns>
    /// <c>true</c> if disabled; otherwise <c>false</c>.
    /// </returns>
    internal bool IsRowSelectionDisabled(TItem item) =>
        _rowCheckDisabled is not null && _rowCheckDisabled(item);

    /// <summary>
    /// Gets a value indicating whether at least one row key is currently expanded.
    /// </summary>
    internal bool HasAnyExpandedRows => _expandedKeySet.Count > 0;

    /// <summary>
    /// Computes tri-state header checkbox state for the active page (<c>true</c> = all, <c>false</c> = none, <c>null</c> = indeterminate).
    /// </summary>
    /// <returns>
    /// Tri-state selection value.
    /// </returns>
    internal bool? GetHeaderCheckState()
    {
        EnsureHeaderCheckCache();
        if (_cachedPageSelectableCount == 0 || _cachedPageCheckedCount == 0)
        {
            return false;
        }

        return _cachedPageCheckedCount == _cachedPageSelectableCount ? true : null;
    }

    /// <summary>
    /// Recomputes cached selectable and checked row counts for the current page when invalidated.
    /// </summary>
    private void EnsureHeaderCheckCache()
    {
        if (_headerCheckCacheValid)
        {
            return;
        }

        _cachedPageSelectableKeys.Clear();
        _cachedPageSelectableKeyList.Clear();
        int checkedCount = 0;

        for (int i = 0; i < _pageRows.Count; i++)
        {
            FlattenedRow row = _pageRows[i];
            if (_rowCheckDisabled is not null && _rowCheckDisabled(row.Item))
            {
                continue;
            }

            if (_cachedPageSelectableKeys.Add(row.Key))
            {
                _cachedPageSelectableKeyList.Add(row.Key);
                if (_checkedKeySet.Contains(row.Key))
                {
                    checkedCount++;
                }
            }
        }

        _cachedPageSelectableCount = _cachedPageSelectableKeyList.Count;
        _cachedPageCheckedCount = checkedCount;
        _headerCheckCacheValid = true;
    }

    /// <summary>
    /// Returns whether <paramref name="columnKey"/> has at least one active filter value.
    /// </summary>
    /// <param name="columnKey">
    /// Column key.
    /// </param>
    /// <returns>
    /// <c>true</c> if filtered; otherwise <c>false</c>.
    /// </returns>
    internal bool HasActiveFilter(string columnKey) =>
        _activeFilters.TryGetValue(columnKey, out HashSet<string>? set) && set.Count > 0;

    /// <summary>
    /// Toggles selection for a specific row key and raises <see cref="CheckedRowKeysChanged"/>.
    /// </summary>
    /// <param name="rowKey">
    /// Row key to toggle.
    /// </param>
    internal void ToggleRowKeyChecked(string rowKey)
    {
        if (_selectionMode == NaiveDataTableSelectionMode.Single)
        {
            bool wasOnly = _checkedKeys.Count == 1 && _checkedKeySet.Contains(rowKey);
            _checkedKeys.Clear();
            _checkedKeySet.Clear();
            if (!wasOnly)
            {
                _checkedKeys.Add(rowKey);
                _checkedKeySet.Add(rowKey);
            }

            _headerCheckCacheValid = false;
        }
        else if (_selectionMode == NaiveDataTableSelectionMode.Multiple)
        {
            if (_checkedKeySet.Contains(rowKey))
            {
                _checkedKeySet.Remove(rowKey);
                _checkedKeys.Remove(rowKey);
                if (_headerCheckCacheValid && _cachedPageSelectableKeys.Contains(rowKey))
                {
                    _cachedPageCheckedCount = Math.Max(0, _cachedPageCheckedCount - 1);
                }
            }
            else
            {
                _checkedKeySet.Add(rowKey);
                _checkedKeys.Add(rowKey);
                if (_headerCheckCacheValid && _cachedPageSelectableKeys.Contains(rowKey))
                {
                    _cachedPageCheckedCount = Math.Min(
                        _cachedPageSelectableCount,
                        _cachedPageCheckedCount + 1
                    );
                }
            }
        }

        _gridSurface.InvalidateVisual();
        CheckedRowKeysChanged?.Invoke([.. _checkedKeys]);
    }

    /// <summary>
    /// Selects a clicked row index and raises <see cref="RowSelected"/>.
    /// </summary>
    /// <param name="pageRowIndex">
    /// Zero-based index inside <see cref="_pageRows"/>.
    /// </param>
    internal void HandleRowClicked(int pageRowIndex)
    {
        if (pageRowIndex < 0 || pageRowIndex >= _pageRows.Count)
        {
            return;
        }

        _selectedIndex = pageRowIndex;
        _gridSurface.InvalidateVisual();
        RowSelected?.Invoke(_pageRows[pageRowIndex].Item, pageRowIndex);
    }

    /// <summary>
    /// Opens an anchored column filter popover beneath <paramref name="anchorWindowRect"/> for <paramref name="column"/>.
    /// </summary>
    /// <param name="column">
    /// Filterable column definition.
    /// </param>
    /// <param name="anchorWindowRect">
    /// Filter icon bounds in window coordinates.
    /// </param>
    internal void OpenFilterPopover(NaiveTableColumn<TItem> column, Rect anchorWindowRect)
    {
        CloseFilterPopover();

        Window? window = NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null || !column.IsFilterable)
        {
            return;
        }

        HashSet<string> pending = _activeFilters.TryGetValue(column.Key, out HashSet<string>? cur)
            ? new HashSet<string>(cur, StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        StackPanel body = new() { Orientation = Orientation.Vertical, Spacing = 6.0 };

        StackPanel optionStack = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 4.0,
            MinWidth = 148.0,
        };

        List<CheckBox> checkboxes = [];
        for (int i = 0; i < column.FilterOptions.Count; i++)
        {
            NaiveDataTableFilterOption opt = column.FilterOptions[i];
            CheckBox cb = new()
            {
                IsChecked = pending.Contains(opt.Value),
                Content = new TextBlock
                {
                    Text = opt.Label,
                    FontSize = 13.0,
                    Foreground = palette.Text2,
                },
            };
            checkboxes.Add(cb);
            string capturedVal = opt.Value;
            cb.CheckedChanged += isChecked =>
            {
                if (isChecked == true)
                {
                    if (!column.FilterMultiple)
                    {
                        pending.Clear();
                        for (int k = 0; k < checkboxes.Count; k++)
                        {
                            if (!ReferenceEquals(checkboxes[k], cb))
                            {
                                checkboxes[k].IsChecked = false;
                            }
                        }
                    }

                    pending.Add(capturedVal);
                }
                else
                {
                    pending.Remove(capturedVal);
                }
            };
            optionStack.Add(cb);
        }

        ScrollViewer optScroll = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            MaxHeight = 200.0,
            Content = optionStack,
        };
        body.Add(optScroll);
        body.Add(new NaiveDivider { Height = 1.0 });

        StackPanel footer = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        NaiveButton resetBtn = new NaiveButton(NaiveI18n.Current.Reset).Size(NaiveSize.Tiny);
        resetBtn.Click += () =>
        {
            CloseFilterPopover();
            SetColumnFilter(column.Key, []);
        };
        NaiveButton confirmBtn = new NaiveButton(NaiveI18n.Current.Confirm)
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Tiny);
        confirmBtn.Click += () =>
        {
            List<string> committed = [.. pending];
            CloseFilterPopover();
            SetColumnFilter(column.Key, committed);
        };
        footer.Add(resetBtn);
        footer.Add(confirmBtn);
        body.Add(footer);

        NaivePopoverSurface surface = new(
            body,
            isTooltipStyle: false,
            contentPadding: new Thickness(10, 8, 10, 8)
        )
        {
            Margin = new Thickness(0.0),
        };
        NaiveAnchoredOverlayBackdrop backdrop = new(surface, CloseFilterPopover, true);

        _activeFilterSurface = surface;
        _activeFilterOverlay = backdrop;
        _filterHostWindow = window;
        window.OverlayLayer.Add(backdrop);

        NaiveOverlayAnchorHelper.PositionSurface(
            window,
            backdrop,
            surface,
            anchorWindowRect,
            NaivePopoverPlacement.BottomEnd,
            showArrow: true,
            fallbackWidth: 180.0,
            fallbackHeight: 140.0
        );
    }

    /// <summary>
    /// Closes any currently open column filter popover.
    /// </summary>
    internal void CloseFilterPopover()
    {
        if (_activeFilterOverlay is null)
        {
            return;
        }

        if (_activeFilterSurface is not null)
        {
            _activeFilterSurface.Content = null;
            _activeFilterSurface = null;
        }

        _filterHostWindow?.OverlayLayer.Remove(_activeFilterOverlay);
        _activeFilterOverlay = null;
        _filterHostWindow = null;
    }

    /// <summary>
    /// Exposes the owning control's immutable <see cref="TextRunStyle"/> for stateless text drawing inside the grid panel.
    /// </summary>
    /// <returns>
    /// Base text run style.
    /// </returns>
    internal TextRunStyle ResolveTextRunStyle() => GetTextRunStyle();

    /// <summary>
    /// Resolves Sketch-calibrated single header row height for the active <see cref="TableSize"/>.
    /// </summary>
    /// <returns>
    /// Single header row height in DIPs.
    /// </returns>
    internal double GetSingleHeaderRowHeight() =>
        _tableSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 36.0,
            NaiveSize.Large => 46.0,
            _ => 44.0,
        };

    /// <summary>
    /// Resolves Sketch-calibrated data row height for the active <see cref="TableSize"/>.
    /// </summary>
    /// <returns>
    /// Data row height in DIPs.
    /// </returns>
    internal double GetRowHeight() =>
        _tableSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 36.0,
            NaiveSize.Large => 48.0,
            _ => 42.0,
        };

    /// <summary>
    /// Rebuilds <see cref="_leafColumns"/> by flattening grouped header definitions.
    /// </summary>
    private void RebuildLeafColumns()
    {
        _leafColumns.Clear();
        for (int i = 0; i < _columns.Count; i++)
        {
            NaiveTableColumn<TItem> col = _columns[i];
            if (col.IsGroup)
            {
                for (int c = 0; c < col.Children.Count; c++)
                {
                    _leafColumns.Add(col.Children[c]);
                }
            }
            else
            {
                _leafColumns.Add(col);
            }
        }
    }

    /// <summary>
    /// Finds a leaf column by key.
    /// </summary>
    /// <param name="columnKey">
    /// Target column key.
    /// </param>
    /// <returns>
    /// Matching leaf column, or <c>null</c>.
    /// </returns>
    private NaiveTableColumn<TItem>? FindLeafColumn(string columnKey)
    {
        for (int i = 0; i < _leafColumns.Count; i++)
        {
            if (string.Equals(_leafColumns[i].Key, columnKey, StringComparison.Ordinal))
            {
                return _leafColumns[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Synchronizes legacy single-column <see cref="_sortColumnKey"/> and <see cref="_sortAscending"/> from <see cref="_sortOrders"/>.
    /// </summary>
    private void SyncPrimarySortFields()
    {
        _sortColumnKey = null;
        _sortAscending = true;

        int bestPriority = int.MinValue;
        foreach (KeyValuePair<string, NaiveDataTableSortOrder> kvp in _sortOrders)
        {
            if (kvp.Value == NaiveDataTableSortOrder.None)
            {
                continue;
            }

            NaiveTableColumn<TItem>? col = FindLeafColumn(kvp.Key);
            int priority = col?.SortPriority ?? 0;
            if (_sortColumnKey is null || priority > bestPriority)
            {
                bestPriority = priority;
                _sortColumnKey = kvp.Key;
                _sortAscending = kvp.Value == NaiveDataTableSortOrder.Ascend;
            }
        }
    }

    /// <summary>
    /// Rebuilds filtered, sorted, and tree-flattened rows, then refreshes the current page slice and mounted cells.
    /// </summary>
    private void RebuildDisplayItems()
    {
        _displayItems.Clear();
        _flattenedRows.Clear();

        List<TItem> working = new(_sourceItems.Count);
        if (_remote || _activeFilters.Count == 0)
        {
            working.AddRange(_sourceItems);
        }
        else
        {
            for (int i = 0; i < _sourceItems.Count; i++)
            {
                if (PassesAllFilters(_sourceItems[i]))
                {
                    working.Add(_sourceItems[i]);
                }
            }
        }

        if (!_remote && _sortOrders.Count > 0)
        {
            ApplySorters(working);
        }

        // Flatten root items (and expanded tree descendants if ChildrenSelector is set).
        int runningIndex = 0;
        Dictionary<string, int>? seenDefaultKeyCounts = _rowKeySelector is null
            ? new Dictionary<string, int>(StringComparer.Ordinal)
            : null;
        FlattenTreeRows(working, depth: 0, ref runningIndex, seenDefaultKeyCounts);

        RebuildPageSliceAndChrome();
    }

    /// <summary>
    /// Recursively flattens hierarchical rows honoring <see cref="_expandedKeySet"/>.
    /// </summary>
    /// <param name="items">
    /// Sibling items at <paramref name="depth"/>.
    /// </param>
    /// <param name="depth">
    /// Current nesting level.
    /// </param>
    /// <param name="runningIndex">
    /// Running flat row counter.
    /// </param>
    /// <param name="seenDefaultKeyCounts">
    /// Optional per-pass occurrence counter disambiguating duplicate equal items when <see cref="RowKeySelector"/> is unset.
    /// </param>
    private void FlattenTreeRows(
        IEnumerable<TItem> items,
        int depth,
        ref int runningIndex,
        Dictionary<string, int>? seenDefaultKeyCounts
    )
    {
        foreach (TItem item in items)
        {
            string key = ResolveRowKey(item, runningIndex);
            if (seenDefaultKeyCounts is not null)
            {
                if (seenDefaultKeyCounts.TryGetValue(key, out int count))
                {
                    seenDefaultKeyCounts[key] = count + 1;
                    key = $"{key}#{count.ToString(CultureInfo.InvariantCulture)}";
                }
                else
                {
                    seenDefaultKeyCounts[key] = 1;
                }
            }

            List<TItem>? treeChildren = null;
            if (_childrenSelector is not null)
            {
                IEnumerable<TItem>? rawChildren = _childrenSelector(item);
                if (rawChildren is not null)
                {
                    foreach (TItem child in rawChildren)
                    {
                        treeChildren ??= [];
                        treeChildren.Add(child);
                    }
                }
            }

            bool hasTreeChildren = treeChildren is { Count: > 0 };
            bool canExpandDetail =
                _renderExpand is not null && (_rowExpandable is null || _rowExpandable(item));
            bool isExpanded = (hasTreeChildren || canExpandDetail) && _expandedKeySet.Contains(key);

            _displayItems.Add(item);
            _flattenedRows.Add(
                new FlattenedRow(
                    item,
                    key,
                    depth,
                    hasTreeChildren,
                    canExpandDetail,
                    isExpanded,
                    runningIndex
                )
            );
            runningIndex++;

            if (hasTreeChildren && isExpanded && treeChildren is not null)
            {
                if (!_remote && _sortOrders.Count > 0)
                {
                    ApplySorters(treeChildren);
                }

                FlattenTreeRows(treeChildren, depth + 1, ref runningIndex, seenDefaultKeyCounts);
            }
        }
    }

    /// <summary>
    /// Evaluates whether <paramref name="item"/> satisfies all active column filters.
    /// </summary>
    /// <param name="item">
    /// Candidate row item.
    /// </param>
    /// <returns>
    /// <c>true</c> if the row passes every active column filter; otherwise <c>false</c>.
    /// </returns>
    private bool PassesAllFilters(TItem item)
    {
        foreach (KeyValuePair<string, HashSet<string>> kvp in _activeFilters)
        {
            if (kvp.Value.Count == 0)
            {
                continue;
            }

            NaiveTableColumn<TItem>? col = FindLeafColumn(kvp.Key);
            if (col?.FilterPredicate is null)
            {
                continue;
            }

            bool anyMatch = false;
            foreach (string filterVal in kvp.Value)
            {
                if (col.FilterPredicate(filterVal, item))
                {
                    anyMatch = true;
                    break;
                }
            }

            if (!anyMatch)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Applies active single or prioritized multi-column sorters to <paramref name="items"/>.
    /// </summary>
    /// <param name="items">
    /// Mutable list to sort in place.
    /// </param>
    private void ApplySorters(List<TItem> items)
    {
        List<(NaiveTableColumn<TItem> Column, NaiveDataTableSortOrder Order)> activeSorters = [];
        foreach (KeyValuePair<string, NaiveDataTableSortOrder> kvp in _sortOrders)
        {
            if (kvp.Value == NaiveDataTableSortOrder.None)
            {
                continue;
            }

            NaiveTableColumn<TItem>? col = FindLeafColumn(kvp.Key);
            if (col is not null && col.IsSortable)
            {
                activeSorters.Add((col, kvp.Value));
            }
        }

        if (activeSorters.Count == 0)
        {
            return;
        }

        activeSorters.Sort((a, b) => b.Column.SortPriority.CompareTo(a.Column.SortPriority));

        items.Sort(
            (a, b) =>
            {
                for (int i = 0; i < activeSorters.Count; i++)
                {
                    (NaiveTableColumn<TItem> col, NaiveDataTableSortOrder order) = activeSorters[i];
                    int cmp;
                    if (col.CustomSorter is not null)
                    {
                        cmp = col.CustomSorter(a, b);
                    }
                    else
                    {
                        IComparable? ka = col.SortKeySelector!(a);
                        IComparable? kb = col.SortKeySelector!(b);
                        cmp =
                            ka is null && kb is null ? 0
                            : ka is null ? -1
                            : kb is null ? 1
                            : ka.CompareTo(kb);
                    }

                    if (cmp != 0)
                    {
                        return order == NaiveDataTableSortOrder.Ascend ? cmp : -cmp;
                    }
                }

                return 0;
            }
        );
    }

    /// <summary>
    /// Computes the active page slice, updates pagination controls, and refreshes mounted child elements.
    /// </summary>
    private void RebuildPageSliceAndChrome()
    {
        _pageRows.Clear();
        _pageItems.Clear();

        if (!_paginationEnabled || _remote)
        {
            _pageRows.AddRange(_flattenedRows);
            _pageItems.AddRange(_displayItems);
        }
        else
        {
            int totalPages = Math.Max(
                1,
                (int)Math.Ceiling(_flattenedRows.Count / (double)_pageSize)
            );
            _page = Math.Clamp(_page, 1, totalPages);
            int start = (_page - 1) * _pageSize;
            int end = Math.Min(_flattenedRows.Count, start + _pageSize);
            for (int i = start; i < end; i++)
            {
                _pageRows.Add(_flattenedRows[i]);
                _pageItems.Add(_flattenedRows[i].Item);
            }
        }

        if (_selectedIndex >= _pageRows.Count)
        {
            _selectedIndex = -1;
        }

        _headerCheckCacheValid = false;
        SyncPaginationControls();
        _gridSurface.RebuildMountedElements();
        _gridSurface.InvalidateLayoutAndVisual();
        InvalidateMeasure();
    }

    /// <summary>
    /// Gets the current vertical body scroll offset in DIPs for internal diagnostics and unit tests.
    /// </summary>
    internal double ScrollOffsetY => _gridSurface.ScrollY;

    /// <summary>
    /// Gets the current horizontal content scroll offset in DIPs for internal diagnostics and unit tests.
    /// </summary>
    internal double ScrollOffsetX => _gridSurface.ScrollXOffset;

    /// <summary>
    /// Gets the embedded vertical <see cref="ScrollBar"/> for internal diagnostics and unit tests.
    /// </summary>
    internal ScrollBar VerticalScrollBar => _gridSurface.VerticalScrollBar;

    /// <summary>
    /// Gets the embedded horizontal <see cref="ScrollBar"/> for internal diagnostics and unit tests.
    /// </summary>
    internal ScrollBar HorizontalScrollBar => _gridSurface.HorizontalScrollBar;

    /// <summary>
    /// Simulates clicking a local track position on the embedded vertical or horizontal <see cref="ScrollBar"/>
    /// for unit-test verification of direct jump-to-position behavior.
    /// </summary>
    /// <param name="vertical">
    /// <c>true</c> to target the vertical scrollbar; <c>false</c> to target the horizontal scrollbar.
    /// </param>
    /// <param name="localPosition">
    /// Click offset along the bar's main axis in scrollbar-local DIPs.
    /// </param>
    /// <returns>
    /// <c>true</c> when the click jumped the scroll offset to a new position; <c>false</c> when it landed on the existing thumb or was ignored.
    /// </returns>
    internal bool TryClickScrollBarTrack(bool vertical, double localPosition) =>
        _gridSurface.TryJumpScrollBarToLocalPosition(
            vertical ? _gridSurface.VerticalScrollBar : _gridSurface.HorizontalScrollBar,
            localPosition
        );

    /// <summary>
    /// Gets a value indicating whether the integrated pagination controls are currently interactive (disabled while <see cref="Loading"/> is <c>true</c>).
    /// </summary>
    internal bool IsPaginationInteractive =>
        _pagination.IsEnabled && !_pageSizePicker.Disabled && _pageSizeButton.IsEnabled;

    /// <summary>
    /// Synchronizes visibility, enabled state, total count text, and page count on <see cref="_paginationHost"/>.
    /// </summary>
    private void SyncPaginationControls()
    {
        int totalItems = _remote ? _remoteItemCount : _flattenedRows.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)_pageSize));
        _page = Math.Clamp(_page, 1, totalPages);

        bool showBar = _paginationEnabled && (_paginateSinglePage || totalPages > 1);
        _paginationHost.IsVisible = showBar;
        _rootStack.Spacing = showBar ? 12.0 : 0.0;
        if (showBar)
        {
            if (_paginationHost.Parent is null)
            {
                _rootStack.Add(_paginationHost);
            }
        }
        else
        {
            if (_paginationHost.Parent is not null)
            {
                _rootStack.Remove(_paginationHost);
            }

            return;
        }

        _syncingPagination = true;
        try
        {
            _pagination.PageCount = totalPages;
            _pagination.Page = _page;
            _pageSizePicker.IsVisible = _showSizePicker;
            _pageSizeButton.Text = NaiveI18n.Current.FormatPageSize(_pageSize);
            _pageSizePicker.SetValue(_pageSize.ToString());
        }
        finally
        {
            _syncingPagination = false;
        }

        SyncPaginationEnabledState();

        _paginationTotalText.IsVisible = _showTotalCount;
        if (_showTotalCount)
        {
            _paginationTotalText.Text = NaiveI18n.Current.FormatTotalItems(totalItems);
            _paginationTotalText.Foreground = NaiveTheme.ResolvePalette(Theme).Text3;
        }
    }

    /// <summary>
    /// Locks pagination buttons and page-size selector whenever <see cref="Loading"/> is <c>true</c>.
    /// </summary>
    private void SyncPaginationEnabledState()
    {
        bool enabled = !Loading;
        _pagination.IsEnabled = enabled;
        _pageSizeButton.IsEnabled = enabled;
        _pageSizePicker.Disabled = !enabled;
        _gridSurface.SetScrollBarsEnabled(enabled);
    }

    /// <summary>
    /// Updates active page number internally and optionally fires <see cref="PageChanged"/>.
    /// </summary>
    /// <param name="nextPage">
    /// Requested 1-based page number.
    /// </param>
    /// <param name="notify">
    /// Whether to raise <see cref="PageChanged"/>.
    /// </param>
    private void SetPageInternal(int nextPage, bool notify)
    {
        int totalItems = _remote ? _remoteItemCount : _flattenedRows.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)_pageSize));
        int clamped = Math.Clamp(nextPage, 1, totalPages);
        if (_page == clamped)
        {
            return;
        }

        _page = clamped;
        _gridSurface.ResetVerticalScroll();
        RebuildPageSliceAndChrome();
        if (notify)
        {
            PageChanged?.Invoke(_page);
        }
    }

    /// <summary>
    /// Updates page size internally and optionally fires <see cref="PageSizeChanged"/>.
    /// </summary>
    /// <param name="nextSize">
    /// Requested page size.
    /// </param>
    /// <param name="notify">
    /// Whether to raise <see cref="PageSizeChanged"/>.
    /// </param>
    private void SetPageSizeInternal(int nextSize, bool notify)
    {
        int clamped = Math.Max(1, nextSize);
        if (_pageSize == clamped)
        {
            return;
        }

        _pageSize = clamped;
        _page = 1;
        _gridSurface.ResetVerticalScroll();
        RebuildPageSliceAndChrome();
        if (notify)
        {
            PageSizeChanged?.Invoke(_pageSize);
        }
    }

    /// <summary>
    /// Resolves a stable string key for <paramref name="item"/>.
    /// </summary>
    /// <param name="item">
    /// Row item.
    /// </param>
    /// <param name="fallbackIndex">
    /// Fallback index when <see cref="RowKeySelector"/> is unset.
    /// </param>
    /// <returns>
    /// Stable row key string.
    /// </returns>
    private string ResolveRowKey(TItem item, int fallbackIndex)
    {
        if (_rowKeySelector is not null)
        {
            return _rowKeySelector(item) ?? string.Empty;
        }

        if (item is not null)
        {
            if (!_defaultRowKeys.TryGetValue(item, out string? existingKey))
            {
                existingKey =
                    $"__row_{_nextDefaultRowKeyId++.ToString(CultureInfo.InvariantCulture)}";
                _defaultRowKeys[item] = existingKey;
            }

            return existingKey;
        }

        return $"__null_{fallbackIndex.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Retains synthetic default row keys for items still present in <paramref name="nextItems"/> and drops removed entries.
    /// </summary>
    /// <param name="nextItems">
    /// Replacement root data items.
    /// </param>
    private void PruneDefaultRowKeys(List<TItem> nextItems)
    {
        Dictionary<object, string> retained = [];
        RetainDefaultKeysRecursive(nextItems, retained);
        _defaultRowKeys = retained;
    }

    /// <summary>
    /// Recursively copies surviving synthetic default keys from <see cref="_defaultRowKeys"/> into <paramref name="retained"/>.
    /// </summary>
    /// <param name="items">
    /// Sibling items to inspect.
    /// </param>
    /// <param name="retained">
    /// Target dictionary receiving surviving keys.
    /// </param>
    private void RetainDefaultKeysRecursive(
        IEnumerable<TItem> items,
        Dictionary<object, string> retained
    )
    {
        foreach (TItem item in items)
        {
            if (item is not null && _defaultRowKeys.TryGetValue(item, out string? existingKey))
            {
                retained[item] = existingKey;
            }

            if (_childrenSelector is not null)
            {
                IEnumerable<TItem>? children = _childrenSelector(item);
                if (children is not null)
                {
                    RetainDefaultKeysRecursive(children, retained);
                }
            }
        }
    }

    /// <summary>
    /// Recursively collects all expandable row keys for <see cref="ExpandAll"/>.
    /// </summary>
    /// <param name="items">
    /// Items to inspect.
    /// </param>
    /// <param name="indexSeed">
    /// Starting fallback index.
    /// </param>
    private void CollectExpandableKeys(IEnumerable<TItem> items, int indexSeed)
    {
        int idx = indexSeed;
        foreach (TItem item in items)
        {
            string key = ResolveRowKey(item, idx++);
            bool hasChildren = false;
            if (_childrenSelector is not null)
            {
                IEnumerable<TItem>? children = _childrenSelector(item);
                if (children is not null)
                {
                    foreach (TItem _ in children)
                    {
                        hasChildren = true;
                        break;
                    }

                    if (hasChildren)
                    {
                        _expandedKeySet.Add(key);
                        CollectExpandableKeys(children, idx * 100);
                    }
                }
            }

            if (_renderExpand is not null && (_rowExpandable is null || _rowExpandable(item)))
            {
                _expandedKeySet.Add(key);
            }
        }
    }

    /// <summary>
    /// Builds option items for <see cref="_pageSizePicker"/>.
    /// </summary>
    /// <returns>
    /// Page-size options.
    /// </returns>
    private List<NaiveSelectOption> BuildPageSizeOptions()
    {
        NaiveLocale locale = NaiveI18n.Current;
        List<NaiveSelectOption> opts = new(_pageSizes.Count);
        for (int i = 0; i < _pageSizes.Count; i++)
        {
            int sz = _pageSizes[i];
            opts.Add(new NaiveSelectOption(locale.FormatPageSize(sz), sz.ToString()));
        }

        return opts;
    }
}

/// <summary>
/// Core grid surface panel hosting headers, viewport-culled rows, custom cell/expand children, pinned columns,
/// summary row, column resizers, and synchronized vertical/horizontal scrolling for <see cref="NaiveDataTable{TItem}"/>.
/// </summary>
/// <typeparam name="TItem">
/// Row item type.
/// </typeparam>
internal sealed class NaiveDataTableGridSurface<TItem> : Panel
{
    /// <summary>
    /// Fixed width in DIPs of the leading checkbox/radio selection column.
    /// </summary>
    private const double SelectionColumnWidth = 44.0;

    /// <summary>
    /// Fixed width in DIPs of the leading expand-detail chevron column.
    /// </summary>
    private const double ExpandColumnWidth = 38.0;

    /// <summary>
    /// Hit half-width in DIPs on column header right dividers when resizing is enabled.
    /// </summary>
    private const double ResizeHitHalfWidth = 4.0;

    /// <summary>
    /// Mounted custom cell element bound to a specific page row and leaf column.
    /// </summary>
    /// <param name="RowIndex">
    /// Zero-based page row index.
    /// </param>
    /// <param name="ColumnIndex">
    /// Zero-based leaf column index.
    /// </param>
    /// <param name="Element">
    /// Mounted MewUI element.
    /// </param>
    private readonly record struct MountedCell(int RowIndex, int ColumnIndex, Element Element);

    /// <summary>
    /// Mounted expanded detail panel bound to a specific page row.
    /// </summary>
    /// <param name="RowIndex">
    /// Zero-based page row index.
    /// </param>
    /// <param name="Element">
    /// Mounted expanded detail element.
    /// </param>
    private readonly record struct MountedExpand(int RowIndex, Element Element);

    /// <summary>
    /// Owning <see cref="NaiveDataTable{TItem}"/> instance.
    /// </summary>
    private readonly NaiveDataTable<TItem> _owner;

    /// <summary>
    /// Built-in MewUI vertical scrollbar matching <see cref="ScrollViewer"/> appearance and interaction.
    /// </summary>
    private readonly ScrollBar _vScrollBar;

    /// <summary>
    /// Built-in MewUI horizontal scrollbar matching <see cref="ScrollViewer"/> appearance and interaction.
    /// </summary>
    private readonly ScrollBar _hScrollBar;

    /// <summary>
    /// Re-entrancy guard preventing programmatic <see cref="ScrollBar"/> synchronization from re-entering <see cref="SetScrollOffsets"/>.
    /// </summary>
    private bool _syncingScrollBars;

    /// <summary>
    /// Minimum page row count above which <see cref="NaiveTableColumn{TItem}.RenderCell"/> mounting virtualizes to the visible viewport when <see cref="NaiveDataTable{TItem}.MaxHeightOverride"/> is set.
    /// </summary>
    private const int VirtualizedCustomCellThreshold = 64;

    /// <summary>
    /// Extra overscan rows mounted above and below the visible viewport during custom cell virtualization.
    /// </summary>
    private const int VirtualizedCustomCellOverscan = 4;

    /// <summary>
    /// Mounted custom cell elements for the active window or full page.
    /// </summary>
    private readonly List<MountedCell> _mountedCells = [];

    /// <summary>
    /// O(1) lookup index mapping <c>(RowIndex, ColumnIndex)</c> to mounted custom cell elements.
    /// </summary>
    private readonly Dictionary<(int RowIndex, int ColumnIndex), Element> _mountedCellMap = [];

    /// <summary>
    /// Mounted expanded detail elements for the current page.
    /// </summary>
    private readonly List<MountedExpand> _mountedExpands = [];

    /// <summary>
    /// O(1) lookup index mapping page row index to its mounted expanded detail element.
    /// </summary>
    private readonly Dictionary<int, Element> _mountedExpandByRow = [];

    /// <summary>
    /// Whether any configured leaf column defines a custom <see cref="NaiveTableColumn{TItem}.RenderCell"/> factory.
    /// </summary>
    private bool _hasAnyRenderCell;

    /// <summary>
    /// Inclusive starting row index of the currently mounted custom-cell window (<c>-1</c> when none).
    /// </summary>
    private int _mountedCellStartRow = -1;

    /// <summary>
    /// Inclusive ending row index of the currently mounted custom-cell window (<c>-1</c> when none).
    /// </summary>
    private int _mountedCellEndRow = -1;

    /// <summary>
    /// Per-row vertical offsets relative to body origin (accounting for variable expanded detail heights).
    /// </summary>
    private readonly List<double> _rowTops = [];

    /// <summary>
    /// Per-row expanded detail heights in DIPs (<c>0</c> when collapsed).
    /// </summary>
    private readonly List<double> _expandHeights = [];

    /// <summary>
    /// Reusable leaf column width buffer avoiding per-frame heap allocations.
    /// </summary>
    private double[] _colWidths = [];

    /// <summary>
    /// Reusable leaf column X-offset buffer in content coordinates.
    /// </summary>
    private double[] _colOffsets = [];

    /// <summary>
    /// Mounted empty-state element when the table has zero rows.
    /// </summary>
    private Element? _mountedEmpty;

    /// <summary>
    /// Single-slot host wrapping user-supplied <see cref="NaiveDataTable{TItem}.EmptyContent"/> so it can be detached cleanly.
    /// </summary>
    private ContentControl? _emptyHost;

    /// <summary>
    /// Current horizontal scroll offset in DIPs.
    /// </summary>
    private double _scrollX;

    /// <summary>
    /// Current vertical body scroll offset in DIPs.
    /// </summary>
    private double _scrollY;

    /// <summary>
    /// Computed total horizontal content width in DIPs.
    /// </summary>
    private double _totalContentWidth;

    /// <summary>
    /// Computed total body content height in DIPs.
    /// </summary>
    private double _totalBodyHeight;

    /// <summary>
    /// Computed visible body viewport height in DIPs.
    /// </summary>
    private double _bodyViewportHeight;

    /// <summary>
    /// Computed header total height in DIPs (1 row or 2 rows for grouped headers).
    /// </summary>
    private double _headerTotalHeight;

    /// <summary>
    /// Computed summary row height in DIPs (<c>0</c> when absent).
    /// </summary>
    private double _summaryHeight;

    /// <summary>
    /// Currently hovered leaf header index (<c>-1</c> when none).
    /// </summary>
    private int _hoveredHeader = -1;

    /// <summary>
    /// Currently hovered filter icon column index (<c>-1</c> when none).
    /// </summary>
    private int _hoveredFilterCol = -1;

    /// <summary>
    /// Currently hovered data row index (<c>-1</c> when none).
    /// </summary>
    private int _hoveredRow = -1;

    /// <summary>
    /// Active column resize leaf index (<c>-1</c> when not resizing).
    /// </summary>
    private int _resizingColumnIndex = -1;

    /// <summary>
    /// Starting pointer X in local coordinates for column resizing.
    /// </summary>
    private double _resizeStartX;

    /// <summary>
    /// Starting column width when resize drag began.
    /// </summary>
    private double _resizeStartWidth;

    /// <summary>
    /// Window currently holding mouse capture during column resize dragging.
    /// </summary>
    private Window? _captureWindow;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDataTableGridSurface{TItem}"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning data table.
    /// </param>
    internal NaiveDataTableGridSurface(NaiveDataTable<TItem> owner)
    {
        _owner = owner;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _vScrollBar = new ScrollBar { Orientation = Orientation.Vertical, IsVisible = false };
        _vScrollBar.ValueChanged += val =>
        {
            if (!_syncingScrollBars && !_owner.Loading)
            {
                SetScrollOffsets(_scrollX, val);
            }
        };
        _vScrollBar.MouseDown += e => HandleScrollBarTrackJump(_vScrollBar, e);

        _hScrollBar = new ScrollBar { Orientation = Orientation.Horizontal, IsVisible = false };
        _hScrollBar.ValueChanged += val =>
        {
            if (!_syncingScrollBars && !_owner.Loading)
            {
                SetScrollOffsets(val, _scrollY);
            }
        };
        _hScrollBar.MouseDown += e => HandleScrollBarTrackJump(_hScrollBar, e);

        Add(_vScrollBar);
        Add(_hScrollBar);
    }

    /// <summary>
    /// Gets the current vertical body scroll offset in DIPs for internal diagnostics and tests.
    /// </summary>
    internal double ScrollY => _scrollY;

    /// <summary>
    /// Gets the current horizontal content scroll offset in DIPs for internal diagnostics and tests.
    /// </summary>
    internal double ScrollXOffset => _scrollX;

    /// <summary>
    /// Gets the embedded MewUI vertical <see cref="ScrollBar"/>.
    /// </summary>
    internal ScrollBar VerticalScrollBar => _vScrollBar;

    /// <summary>
    /// Gets the embedded MewUI horizontal <see cref="ScrollBar"/>.
    /// </summary>
    internal ScrollBar HorizontalScrollBar => _hScrollBar;

    /// <summary>
    /// Enables or disables both embedded scrollbars (locked when <see cref="NaiveDataTable{TItem}.Loading"/> is <c>true</c>).
    /// </summary>
    /// <param name="enabled">
    /// Whether scrollbars accept user input.
    /// </param>
    internal void SetScrollBarsEnabled(bool enabled)
    {
        _vScrollBar.IsEnabled = enabled;
        _hScrollBar.IsEnabled = enabled;
    }

    /// <summary>
    /// Resets vertical body scroll offset to the top (for example, on page navigation).
    /// </summary>
    internal void ResetVerticalScroll()
    {
        _scrollY = 0.0;
        SyncScrollBars(GetContentViewportWidth(Bounds.Width));
    }

    /// <summary>
    /// Invalidates measure, arrange, and visual state of the grid surface.
    /// </summary>
    internal void InvalidateLayoutAndVisual()
    {
        InvalidateMeasure();
        InvalidateArrange();
        InvalidateVisual();
    }

    /// <summary>
    /// Releases any active mouse capture for column resizing.
    /// </summary>
    internal void ReleaseCaptures()
    {
        if (_captureWindow is not null)
        {
            _captureWindow.ReleaseMouseCapture();
            _captureWindow = null;
        }

        _resizingColumnIndex = -1;
    }

    /// <summary>
    /// Detaches user-supplied <see cref="NaiveDataTable{TItem}.EmptyContent"/> so it can be reused safely.
    /// </summary>
    internal void DetachEmptyContent()
    {
        if (_emptyHost is not null)
        {
            _emptyHost.Content = null;
            _emptyHost = null;
        }
    }

    /// <summary>
    /// Rebuilds mounted child <see cref="Element"/>s for custom <see cref="NaiveTableColumn{TItem}.RenderCell"/> cells,
    /// expanded detail panels, and empty states.
    /// </summary>
    internal void RebuildMountedElements()
    {
        DetachEmptyContent();
        Clear();
        _mountedCells.Clear();
        _mountedCellMap.Clear();
        _mountedExpands.Clear();
        _mountedExpandByRow.Clear();
        _mountedEmpty = null;
        _mountedCellStartRow = -1;
        _mountedCellEndRow = -1;
        _hasAnyRenderCell = false;

        IReadOnlyList<NaiveDataTable<TItem>.FlattenedRow> rows = _owner.PageRows;
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;

        if (rows.Count == 0)
        {
            if (_owner.EmptyContent is not null)
            {
                _emptyHost = new ContentControl
                {
                    Content = _owner.EmptyContent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                _mountedEmpty = _emptyHost;
                Add(_emptyHost);
            }
            else
            {
                NaiveEmpty empty = new NaiveEmpty(_owner.EmptyText).SetSize(NaiveEmptySize.Small);
                empty.Padding = new Thickness(12, 18, 12, 18);
                _mountedEmpty = empty;
                Add(empty);
            }

            Add(_vScrollBar);
            Add(_hScrollBar);
            return;
        }

        // O(1) fast path for large pure-text datasets without RenderCell or actively expanded detail rows.
        bool hasAnyRenderCell = false;
        for (int c = 0; c < cols.Count; c++)
        {
            if (cols[c].RenderCell is not null)
            {
                hasAnyRenderCell = true;
                break;
            }
        }

        _hasAnyRenderCell = hasAnyRenderCell;
        bool hasExpandedDetails =
            _owner.HasExpandColumn && _owner.HasAnyExpandedRows && _owner.RenderExpand is not null;

        if (!hasAnyRenderCell && !hasExpandedDetails)
        {
            Add(_vScrollBar);
            Add(_hScrollBar);
            return;
        }

        if (hasAnyRenderCell)
        {
            (int startRow, int endRow) = ComputeCustomCellMountRange(rows.Count);
            MountCustomCellRange(rows, cols, startRow, endRow);
        }

        if (hasExpandedDetails)
        {
            for (int r = 0; r < rows.Count; r++)
            {
                NaiveDataTable<TItem>.FlattenedRow row = rows[r];
                if (row.CanExpandDetail && row.IsExpanded)
                {
                    Element detail = _owner.RenderExpand!(row.Item);
                    _mountedExpands.Add(new MountedExpand(r, detail));
                    _mountedExpandByRow[r] = detail;
                    Add(detail);
                }
            }
        }

        Add(_vScrollBar);
        Add(_hScrollBar);
    }

    /// <summary>
    /// Computes the inclusive page row window whose custom <see cref="NaiveTableColumn{TItem}.RenderCell"/> children should be mounted.
    /// </summary>
    /// <param name="rowCount">
    /// Total rows on the current page.
    /// </param>
    /// <returns>
    /// Inclusive <c>(StartRow, EndRow)</c> bounds.
    /// </returns>
    private (int StartRow, int EndRow) ComputeCustomCellMountRange(int rowCount)
    {
        if (rowCount <= 0)
        {
            return (0, -1);
        }

        if (!_owner.MaxHeightOverride.HasValue || rowCount <= VirtualizedCustomCellThreshold)
        {
            return (0, rowCount - 1);
        }

        double rowH = Math.Max(1.0, _owner.GetRowHeight());
        double viewportH =
            _bodyViewportHeight > 0.5 ? _bodyViewportHeight : _owner.MaxHeightOverride.Value;

        int firstVisible =
            _rowTops.Count == rowCount
                ? FindFirstVisibleRow(_scrollY)
                : Math.Clamp((int)Math.Floor(_scrollY / rowH), 0, rowCount - 1);
        int visibleSpan = Math.Max(1, (int)Math.Ceiling(viewportH / rowH) + 1);
        int start = Math.Max(0, firstVisible - VirtualizedCustomCellOverscan);
        int end = Math.Min(
            rowCount - 1,
            firstVisible + visibleSpan + VirtualizedCustomCellOverscan
        );
        return (start, end);
    }

    /// <summary>
    /// Mounts custom cell elements for the inclusive row range <paramref name="startRow"/>..<paramref name="endRow"/>.
    /// </summary>
    /// <param name="rows">
    /// Current page rows.
    /// </param>
    /// <param name="cols">
    /// Current leaf columns.
    /// </param>
    /// <param name="startRow">
    /// Inclusive starting page row index.
    /// </param>
    /// <param name="endRow">
    /// Inclusive ending page row index.
    /// </param>
    private void MountCustomCellRange(
        IReadOnlyList<NaiveDataTable<TItem>.FlattenedRow> rows,
        IReadOnlyList<NaiveTableColumn<TItem>> cols,
        int startRow,
        int endRow
    )
    {
        _mountedCellStartRow = startRow;
        _mountedCellEndRow = endRow;

        for (int r = startRow; r <= endRow; r++)
        {
            NaiveDataTable<TItem>.FlattenedRow row = rows[r];
            for (int c = 0; c < cols.Count; c++)
            {
                if (cols[c].RenderCell is not null)
                {
                    Element cellEl = cols[c].RenderCell!(row.Item, r);
                    _mountedCells.Add(new MountedCell(r, c, cellEl));
                    _mountedCellMap[(r, c)] = cellEl;
                    Add(cellEl);
                }
            }
        }
    }

    /// <summary>
    /// Updates the virtualized window of mounted custom cells when vertical scrolling moves outside the active overscan buffer.
    /// </summary>
    /// <returns>
    /// <c>true</c> if mounted custom cells were updated and require re-measure; otherwise <c>false</c>.
    /// </returns>
    private bool SyncVirtualizedCustomCellsForScroll()
    {
        if (!_hasAnyRenderCell || !_owner.MaxHeightOverride.HasValue)
        {
            return false;
        }

        IReadOnlyList<NaiveDataTable<TItem>.FlattenedRow> rows = _owner.PageRows;
        if (rows.Count <= VirtualizedCustomCellThreshold)
        {
            return false;
        }

        double rowH = Math.Max(1.0, _owner.GetRowHeight());
        double viewportH =
            _bodyViewportHeight > 0.5 ? _bodyViewportHeight : _owner.MaxHeightOverride.Value;
        int firstVisible =
            _rowTops.Count == rows.Count
                ? FindFirstVisibleRow(_scrollY)
                : Math.Clamp((int)Math.Floor(_scrollY / rowH), 0, rows.Count - 1);
        int lastVisible = Math.Min(
            rows.Count - 1,
            firstVisible + Math.Max(1, (int)Math.Ceiling(viewportH / rowH) + 1)
        );

        if (
            _mountedCellStartRow >= 0
            && firstVisible >= _mountedCellStartRow
            && lastVisible <= _mountedCellEndRow
        )
        {
            return false;
        }

        // Remove only previously mounted custom cells while keeping expanded details and scrollbars intact.
        for (int i = 0; i < _mountedCells.Count; i++)
        {
            Remove(_mountedCells[i].Element);
        }

        _mountedCells.Clear();
        _mountedCellMap.Clear();

        (int nextStart, int nextEnd) = ComputeCustomCellMountRange(rows.Count);
        MountCustomCellRange(rows, _owner.LeafColumns, nextStart, nextEnd);
        return true;
    }

    /// <summary>
    /// Measures header, summary, rows, mounted custom cells, expanded detail panels, and empty state.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired table grid dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double viewportW =
            double.IsInfinity(availableSize.Width) || availableSize.Width <= 0.0
                ? 640.0
                : availableSize.Width;

        ComputeColumnLayout(viewportW);

        double singleHeaderH = _owner.GetSingleHeaderRowHeight();
        _headerTotalHeight = _owner.HasGroupedHeaders ? singleHeaderH * 2.0 : singleHeaderH;
        _summaryHeight = _owner.HasSummaryRow ? _owner.GetRowHeight() : 0.0;

        IReadOnlyList<NaiveDataTable<TItem>.FlattenedRow> rows = _owner.PageRows;
        double rowH = _owner.GetRowHeight();

        _rowTops.Clear();
        _expandHeights.Clear();

        if (rows.Count == 0)
        {
            double emptyH = 92.0;
            if (_mountedEmpty is not null)
            {
                try
                {
                    _mountedEmpty.Measure(new Size(viewportW, double.PositiveInfinity));
                    if (_mountedEmpty.DesiredSize.Height > 1.0)
                    {
                        emptyH = Math.Max(72.0, _mountedEmpty.DesiredSize.Height);
                    }
                }
                catch (InvalidOperationException)
                {
                    // Headless unit test without graphics backend.
                }
            }

            _totalBodyHeight = emptyH;
        }
        else
        {
            // Measure mounted custom cells inside their exact column widths.
            for (int i = 0; i < _mountedCells.Count; i++)
            {
                MountedCell cell = _mountedCells[i];
                double cw =
                    cell.ColumnIndex < _colWidths.Length ? _colWidths[cell.ColumnIndex] : 100.0;
                try
                {
                    cell.Element.Measure(
                        new Size(Math.Max(0.0, cw - 20.0), Math.Max(0.0, rowH - 4.0))
                    );
                }
                catch (InvalidOperationException)
                {
                    // Headless test safety.
                }
            }

            // Build per-row offsets and measure expanded detail elements.
            double y = 0.0;
            for (int r = 0; r < rows.Count; r++)
            {
                _rowTops.Add(y);
                double expH = 0.0;
                Element? expEl = FindMountedExpand(r);
                if (expEl is not null)
                {
                    try
                    {
                        expEl.Measure(
                            new Size(Math.Max(60.0, viewportW - 32.0), double.PositiveInfinity)
                        );
                        expH = Math.Max(40.0, expEl.DesiredSize.Height + 20.0);
                    }
                    catch (InvalidOperationException)
                    {
                        expH = 48.0;
                    }
                }

                _expandHeights.Add(expH);
                y += rowH + expH;
            }

            _totalBodyHeight = y;
        }

        // Determine whether built-in MewUI ScrollBars are required.
        double barHit = GetScrollBarHitThickness();
        bool needsVScroll =
            _owner.MaxHeightOverride.HasValue
            && (_headerTotalHeight + _summaryHeight + _totalBodyHeight)
                > _owner.MaxHeightOverride.Value + 0.5;
        double contentW = Math.Max(0.0, viewportW - (needsVScroll ? barHit : 0.0));
        ComputeColumnLayout(contentW);

        double hScrollReserve = _totalContentWidth > contentW + 0.5 ? barHit : 0.0;
        if (!needsVScroll && hScrollReserve > 0.0 && _owner.MaxHeightOverride.HasValue)
        {
            needsVScroll =
                (_headerTotalHeight + _summaryHeight + _totalBodyHeight + hScrollReserve)
                > _owner.MaxHeightOverride.Value + 0.5;
            if (needsVScroll)
            {
                contentW = Math.Max(0.0, viewportW - barHit);
                ComputeColumnLayout(contentW);
            }
        }

        double naturalHeight =
            _headerTotalHeight + _summaryHeight + _totalBodyHeight + hScrollReserve;
        double finalHeight = _owner.MaxHeightOverride.HasValue
            ? Math.Min(naturalHeight, _owner.MaxHeightOverride.Value)
            : naturalHeight;

        _bodyViewportHeight = Math.Max(
            0.0,
            finalHeight - _headerTotalHeight - _summaryHeight - hScrollReserve
        );

        _vScrollBar.Measure(new Size(barHit, _bodyViewportHeight));
        _hScrollBar.Measure(new Size(contentW, barHit));

        return new Size(viewportW, finalHeight);
    }

    /// <summary>
    /// Arranges mounted custom cells, expanded detail panels, empty placeholders, and built-in MewUI scrollbars.
    /// </summary>
    /// <param name="bounds">
    /// Arranged grid surface bounds in window coordinates.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        double barHit = GetScrollBarHitThickness();
        double contentW = GetContentViewportWidth(bounds.Width);
        ComputeColumnLayout(contentW);
        ClampScrollOffsets(contentW);
        SyncScrollBars(contentW);

        double bodyTopY = bounds.Y + GetBodyTopLocal();

        // Arrange built-in MewUI ScrollBars cleanly without any extra background track box.
        if (_vScrollBar.IsVisible)
        {
            _vScrollBar.Arrange(
                new Rect(bounds.Right - barHit, bodyTopY, barHit, _bodyViewportHeight)
            );
        }

        if (_hScrollBar.IsVisible)
        {
            _hScrollBar.Arrange(new Rect(bounds.X, bounds.Bottom - barHit, contentW, barHit));
        }

        if (_mountedEmpty is not null)
        {
            double emptyH = Math.Max(48.0, _bodyViewportHeight);
            _mountedEmpty.Arrange(new Rect(bounds.X, bodyTopY, contentW, emptyH));
            return;
        }

        double rowH = _owner.GetRowHeight();
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;

        for (int i = 0; i < _mountedCells.Count; i++)
        {
            MountedCell cell = _mountedCells[i];
            if (cell.RowIndex >= _rowTops.Count || cell.ColumnIndex >= _colWidths.Length)
            {
                continue;
            }

            double cellX = GetRenderedColumnX(bounds.X, contentW, cell.ColumnIndex);
            double cw = _colWidths[cell.ColumnIndex];
            double cellY = bodyTopY + _rowTops[cell.RowIndex] - _scrollY;
            double treePad =
                cell.ColumnIndex == 0 && _owner.ChildrenSelector is not null
                    ? (_owner.PageRows[cell.RowIndex].Depth * _owner.TreeIndent + 20.0)
                    : 0.0;

            double padLeft = 12.0 + treePad;
            double availW = Math.Max(0.0, cw - padLeft - 12.0);
            double desiredW = Math.Min(availW, cell.Element.DesiredSize.Width);
            double desiredH = Math.Min(rowH - 4.0, cell.Element.DesiredSize.Height);

            double alignedX = cols[cell.ColumnIndex].Alignment switch
            {
                TextAlignment.Center => cellX + padLeft + Math.Max(0.0, (availW - desiredW) * 0.5),
                TextAlignment.Right => cellX + cw - 12.0 - desiredW,
                _ => cellX + padLeft,
            };
            double alignedY = cellY + Math.Max(0.0, (rowH - desiredH) * 0.5);

            cell.Element.Arrange(
                new Rect(
                    alignedX,
                    alignedY,
                    desiredW > 0.5 ? desiredW : availW,
                    desiredH > 0.5 ? desiredH : Math.Max(0.0, rowH - 8.0)
                )
            );
        }

        for (int i = 0; i < _mountedExpands.Count; i++)
        {
            MountedExpand exp = _mountedExpands[i];
            if (exp.RowIndex >= _rowTops.Count)
            {
                continue;
            }

            double expY = bodyTopY + _rowTops[exp.RowIndex] + rowH - _scrollY;
            double expH = _expandHeights[exp.RowIndex];
            exp.Element.Arrange(
                new Rect(
                    bounds.X + 16.0,
                    expY + 10.0,
                    Math.Max(0.0, bounds.Width - 32.0),
                    Math.Max(0.0, expH - 20.0)
                )
            );
        }
    }

    /// <summary>
    /// Renders the complete table surface: rounded background, sticky header (with pinned columns), viewport-culled
    /// body rows &amp; custom children, summary row, subtle scrollbars, and outer border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        if (Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = new(
            Math.Floor(Bounds.X),
            Math.Floor(Bounds.Y),
            Math.Ceiling(Bounds.Width),
            Math.Ceiling(Bounds.Height)
        );

        double contentW = GetContentViewportWidth(rect.Width);
        Rect contentRect = new(rect.X, rect.Y, contentW, rect.Height);
        ComputeColumnLayout(contentW);
        ClampScrollOffsets(contentW);

        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = _owner.ResolveTextRunStyle();

        context.Save();
        try
        {
            context.SetClipRoundedRect(rect, radius, radius);
            context.FillRectangle(rect, palette.CardBackground);

            if (_owner.LeafColumns.Count == 0)
            {
                return;
            }

            double bodyTopY = rect.Y + GetBodyTopLocal();
            Rect bodyClip = new(rect.X, bodyTopY, contentW, _bodyViewportHeight);
            Rect fullBodyClip = new(rect.X, bodyTopY, rect.Width, _bodyViewportHeight);

            // Phase 1: Render body rows (empty state or viewport-culled rows + custom children + fixed columns).
            if (_owner.PageRows.Count == 0)
            {
                context.Save();
                context.SetClip(bodyClip);
                _mountedEmpty?.Render(context);
                context.Restore();
            }
            else
            {
                RenderBody(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    contentRect,
                    fullBodyClip,
                    rect.Width
                );
            }

            // Phase 2: Render summary row (Top or Bottom).
            if (_owner.HasSummaryRow)
            {
                double sumY =
                    _owner.SummaryPlacement == NaiveDataTableSummaryPlacement.Top
                        ? rect.Y + _headerTotalHeight
                        : bodyTopY + _bodyViewportHeight;
                RenderSummaryRow(context, palette, factory, dpi, in baseStyle, contentRect, sumY);
            }

            // Phase 3: Render sticky header (single or grouped 2-level, with sort/filter icons and pinned columns).
            RenderHeader(context, palette, factory, dpi, in baseStyle, contentRect);

            // Fill vertical header/summary gutter above/below the vertical scrollbar track so header bar extends flush.
            if (contentW < rect.Width - 0.5)
            {
                Color headerBg = palette.IsDark
                    ? Color.FromHex("#242429")
                    : palette.ActionBackground;
                context.FillRectangle(
                    new Rect(contentRect.Right, rect.Y, rect.Width - contentW, _headerTotalHeight),
                    headerBg
                );
                context.DrawLine(
                    new Point(contentRect.Right, rect.Y + _headerTotalHeight),
                    new Point(rect.Right, rect.Y + _headerTotalHeight),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
                if (_owner.HasSummaryRow)
                {
                    Color sumBg = palette.IsDark
                        ? Color.FromHex("#222227")
                        : palette.ActionBackground;
                    double sumY =
                        _owner.SummaryPlacement == NaiveDataTableSummaryPlacement.Top
                            ? rect.Y + _headerTotalHeight
                            : bodyTopY + _bodyViewportHeight;
                    context.FillRectangle(
                        new Rect(contentRect.Right, sumY, rect.Width - contentW, _summaryHeight),
                        sumBg
                    );
                    double sepY =
                        _owner.SummaryPlacement == NaiveDataTableSummaryPlacement.Top
                            ? sumY + _summaryHeight
                            : sumY;
                    context.DrawLine(
                        new Point(contentRect.Right, sepY),
                        new Point(rect.Right, sepY),
                        palette.Divider,
                        1.0,
                        pixelSnap: true
                    );
                }
            }

            // Phase 4: Render built-in MewUI ScrollBars cleanly on top (transparent track matching ScrollViewer).
            if (_vScrollBar.IsVisible)
            {
                _vScrollBar.Render(context);
            }

            if (_hScrollBar.IsVisible)
            {
                _hScrollBar.Render(context);
            }
        }
        finally
        {
            context.Restore();
        }

        // Phase 5: Crisp outer table border or bottom hairline.
        Color borderColor = palette.IsDark ? palette.Border : palette.Divider;
        if (_owner.IsBordered)
        {
            context.DrawRoundedRectangle(rect, radius, radius, borderColor, 1.0, strokeInset: true);
        }
        else if (_owner.BottomBordered)
        {
            context.DrawLine(
                new Point(rect.X, rect.Bottom - 0.5),
                new Point(rect.Right, rect.Bottom - 0.5),
                borderColor,
                1.0,
                pixelSnap: true
            );
        }
    }

    /// <summary>
    /// Routes pointer hit-testing to header controls, scrollbars, custom cells, expanded detail panels, or the grid itself.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Matched visual element, or <c>null</c> outside <see cref="Element.Bounds"/>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !Bounds.Contains(point))
        {
            return null;
        }

        // Route pointer hits over built-in MewUI ScrollBars directly to them when inside the inner track;
        // route the outer 3px end-caps to this grid surface so clamping never triggers ScrollBar's +/-LargeChange bounce.
        if (_vScrollBar.IsVisible && _vScrollBar.Bounds.Contains(point))
        {
            return IsWithinScrollBarInnerTrack(_vScrollBar, point.Y - _vScrollBar.Bounds.Y)
                ? (_vScrollBar.HitTest(point) ?? _vScrollBar)
                : this;
        }

        if (_hScrollBar.IsVisible && _hScrollBar.Bounds.Contains(point))
        {
            return IsWithinScrollBarInnerTrack(_hScrollBar, point.X - _hScrollBar.Bounds.X)
                ? (_hScrollBar.HitTest(point) ?? _hScrollBar)
                : this;
        }

        double localX = point.X - Bounds.X;
        double localY = point.Y - Bounds.Y;
        double bodyTopLocal = GetBodyTopLocal();
        double contentW = GetContentViewportWidth(Bounds.Width);

        // Header and summary areas always route directly to the grid surface.
        if (
            localY <= _headerTotalHeight
            || localY >= bodyTopLocal + _bodyViewportHeight
            || localX >= contentW
        )
        {
            return this;
        }

        if (_mountedEmpty is UIElement emptyUi)
        {
            return emptyUi.HitTest(point) ?? this;
        }

        // Check mounted custom cells honoring pinned column layering so scrolled-under center cells never hijack pinned-column clicks.
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        double leftPinnedW = GetLeftPinnedWidth();
        double rightPinnedW = GetRightPinnedWidth();
        double centerLeft = Bounds.X + leftPinnedW;
        double centerRight = Bounds.X + contentW - rightPinnedW;
        bool inCenterRegion = point.X >= centerLeft && point.X <= centerRight;

        // Pass 1: Left/right pinned custom cells (painted above scrollable center columns).
        for (int i = _mountedCells.Count - 1; i >= 0; i--)
        {
            MountedCell cell = _mountedCells[i];
            if (
                cell.ColumnIndex < cols.Count
                && cols[cell.ColumnIndex].Fixed != NaiveDataTableFixedSide.None
                && cell.Element is UIElement cellUi
                && cellUi.Bounds.Contains(point)
            )
            {
                UIElement? hit = cellUi.HitTest(point);
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        // Pass 2: Scrollable center custom cells only when the pointer lies inside the unoccluded center clip region.
        if (inCenterRegion)
        {
            for (int i = _mountedCells.Count - 1; i >= 0; i--)
            {
                MountedCell cell = _mountedCells[i];
                if (
                    cell.ColumnIndex < cols.Count
                    && cols[cell.ColumnIndex].Fixed == NaiveDataTableFixedSide.None
                    && cell.Element is UIElement cellUi
                    && cellUi.Bounds.Contains(point)
                )
                {
                    UIElement? hit = cellUi.HitTest(point);
                    if (hit is not null)
                    {
                        return hit;
                    }
                }
            }
        }

        for (int i = _mountedExpands.Count - 1; i >= 0; i--)
        {
            if (_mountedExpands[i].Element is UIElement expUi && expUi.Bounds.Contains(point))
            {
                UIElement? hit = expUi.HitTest(point);
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        return this;
    }

    /// <summary>
    /// Handles column resizing drag, scrollbar thumb drag, and hover feedback across headers, filters, and rows.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (NaiveOverlayAnchorHelper.FindWindow(this) is null)
        {
            return;
        }

        Point local = e.GetPosition(this);

        // Active column resize drag.
        if (_resizingColumnIndex >= 0 && _resizingColumnIndex < _owner.LeafColumns.Count)
        {
            NaiveTableColumn<TItem> col = _owner.LeafColumns[_resizingColumnIndex];
            double nextW = Math.Max(col.MinWidth, _resizeStartWidth + (local.X - _resizeStartX));
            col.Width = nextW;
            InvalidateLayoutAndVisual();
            return;
        }

        int nextHeader = -1;
        int nextFilter = -1;
        int nextRow = -1;
        bool overResizer = false;

        if (local.Y <= _headerTotalHeight)
        {
            int resizeCol = HitTestHeaderResizer(local);
            if (resizeCol >= 0)
            {
                overResizer = true;
            }
            else
            {
                nextHeader = HitTestHeaderLeafColumn(local, out nextFilter);
            }
        }
        else
        {
            nextRow = HitTestBodyRow(local.Y);
        }

        bool hand =
            nextFilter >= 0
            || (nextHeader >= 0 && _owner.LeafColumns[nextHeader].IsSortable)
            || (local.Y <= _headerTotalHeight && IsOverHeaderCheckbox(local))
            || nextRow >= 0;

        CursorType? nextCursor = overResizer ? CursorType.SizeWE : (hand ? CursorType.Hand : null);
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (
            nextHeader != _hoveredHeader
            || nextFilter != _hoveredFilterCol
            || nextRow != _hoveredRow
        )
        {
            _hoveredHeader = nextHeader;
            _hoveredFilterCol = nextFilter;
            _hoveredRow = nextRow;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears header and row hover highlights when the pointer exits.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredHeader != -1 || _hoveredFilterCol != -1 || _hoveredRow != -1)
        {
            _hoveredHeader = -1;
            _hoveredFilterCol = -1;
            _hoveredRow = -1;
            if (_resizingColumnIndex < 0 && Cursor is not null)
            {
                Cursor = null;
            }

            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles header checkbox, column resize start, filter popover open, sorting clicks, scrollbar dragging,
    /// row checkbox/radio toggles, expand chevrons, and row selection clicks.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!_owner.IsEffectivelyEnabled || _owner.Loading || e.Button != MouseButton.Left)
        {
            return;
        }

        Window? window = NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        Point local = e.GetPosition(this);
        Point winPos = new(Bounds.X + local.X, Bounds.Y + local.Y);

        // 0. Scrollbar outer end-caps (routed here by OnHitTest to jump directly to 0 / Max without LargeChange bounce).
        if (_vScrollBar.IsVisible && _vScrollBar.Bounds.Contains(winPos))
        {
            TryJumpScrollBarToLocalPosition(_vScrollBar, winPos.Y - _vScrollBar.Bounds.Y);
            e.Handled = true;
            return;
        }

        if (_hScrollBar.IsVisible && _hScrollBar.Bounds.Contains(winPos))
        {
            TryJumpScrollBarToLocalPosition(_hScrollBar, winPos.X - _hScrollBar.Bounds.X);
            e.Handled = true;
            return;
        }

        // 1. Header interactions (select-all checkbox, column resizer, filter button, sort toggle).
        if (local.Y <= _headerTotalHeight)
        {
            if (IsOverHeaderCheckbox(local))
            {
                e.Handled = true;
                _owner.ToggleAllChecked();
                return;
            }

            int resizeCol = HitTestHeaderResizer(local);
            if (resizeCol >= 0)
            {
                e.Handled = true;
                _resizingColumnIndex = resizeCol;
                _resizeStartX = local.X;
                _resizeStartWidth = _colWidths[resizeCol];
                _captureWindow = window;
                window.CaptureMouse(this);
                return;
            }

            int colIdx = HitTestHeaderLeafColumn(local, out int filterCol);
            if (filterCol >= 0)
            {
                e.Handled = true;
                NaiveTableColumn<TItem> col = _owner.LeafColumns[filterCol];
                double colWinX = GetRenderedColumnX(
                    Bounds.X,
                    GetContentViewportWidth(Bounds.Width),
                    filterCol
                );
                Rect filterAnchor = new(
                    colWinX + _colWidths[filterCol] - 26.0,
                    Bounds.Y,
                    22.0,
                    _headerTotalHeight
                );
                _owner.OpenFilterPopover(col, filterAnchor);
                return;
            }

            if (colIdx >= 0 && _owner.LeafColumns[colIdx].IsSortable)
            {
                e.Handled = true;
                _owner.ToggleSort(_owner.LeafColumns[colIdx].Key);
                return;
            }

            return;
        }

        // 3. Body row interactions (selection checkbox/radio, expand chevron, tree chevron, row click).
        int rowIdx = HitTestBodyRow(local.Y);
        if (rowIdx < 0 || rowIdx >= _owner.PageRows.Count)
        {
            return;
        }

        NaiveDataTable<TItem>.FlattenedRow row = _owner.PageRows[rowIdx];
        double leadingX = 0.0;

        if (_owner.SelectionMode != NaiveDataTableSelectionMode.None)
        {
            if (local.X >= leadingX && local.X < leadingX + SelectionColumnWidth)
            {
                e.Handled = true;
                if (!_owner.IsRowSelectionDisabled(row.Item))
                {
                    _owner.ToggleRowKeyChecked(row.Key);
                }

                return;
            }

            leadingX += SelectionColumnWidth;
        }

        if (_owner.HasExpandColumn)
        {
            if (local.X >= leadingX && local.X < leadingX + ExpandColumnWidth)
            {
                e.Handled = true;
                if (row.CanExpandDetail)
                {
                    _owner.ToggleRowExpand(row.Key);
                }

                return;
            }

            leadingX += ExpandColumnWidth;
        }

        // Check tree expand chevron inside the first leaf column.
        if (row.HasTreeChildren && _colWidths.Length > 0)
        {
            double col0LocalX = GetRenderedColumnX(0.0, GetContentViewportWidth(Bounds.Width), 0);
            double chevronStart = col0LocalX + 10.0 + row.Depth * _owner.TreeIndent;
            if (local.X >= chevronStart - 4.0 && local.X <= chevronStart + 20.0)
            {
                e.Handled = true;
                _owner.ToggleRowExpand(row.Key);
                return;
            }
        }

        e.Handled = true;
        _owner.HandleRowClicked(rowIdx);
    }

    /// <summary>
    /// Completes active column resize or scrollbar drag and releases mouse capture.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_resizingColumnIndex >= 0)
        {
            ReleaseCaptures();
        }
    }

    /// <summary>
    /// Scrolls the table body vertically (when <see cref="NaiveDataTable{TItem}.MaxHeightOverride"/> overflows)
    /// or horizontally (when Shift is held or only horizontal overflow exists).
    /// </summary>
    /// <param name="e">
    /// Mouse wheel event arguments.
    /// </param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_owner.Loading)
        {
            return;
        }
        double contentW = GetContentViewportWidth(Bounds.Width);
        double maxY = GetMaxScrollY();
        double maxX = GetMaxScrollX(contentW);

        if (maxY <= 0.5 && maxX <= 0.5)
        {
            return;
        }

        double step = -e.Delta.Y * 42.0;
        if (maxY > 0.5)
        {
            double nextY = Math.Clamp(_scrollY + step, 0.0, maxY);
            if (Math.Abs(nextY - _scrollY) > 0.01)
            {
                SetScrollOffsets(_scrollX, nextY);
                e.Handled = true;
            }
        }
        else if (maxX > 0.5)
        {
            double nextX = Math.Clamp(_scrollX + step, 0.0, maxX);
            if (Math.Abs(nextX - _scrollX) > 0.01)
            {
                SetScrollOffsets(nextX, _scrollY);
                e.Handled = true;
            }
        }
    }

    /// <summary>
    /// Updates scroll offsets, re-arranges mounted children, and repaints.
    /// </summary>
    /// <param name="x">
    /// Target horizontal scroll offset.
    /// </param>
    /// <param name="y">
    /// Target vertical scroll offset.
    /// </param>
    private void SetScrollOffsets(double x, double y)
    {
        double contentW = GetContentViewportWidth(
            Bounds.Width > 0.0 ? Bounds.Width : _totalContentWidth
        );
        double clampedX = Math.Clamp(x, 0.0, GetMaxScrollX(contentW));
        double clampedY = Math.Clamp(y, 0.0, GetMaxScrollY());
        if (Math.Abs(clampedX - _scrollX) > 0.01 || Math.Abs(clampedY - _scrollY) > 0.01)
        {
            _scrollX = clampedX;
            _scrollY = clampedY;
            SyncScrollBars(contentW);
            bool remounted = SyncVirtualizedCustomCellsForScroll();
            if (remounted)
            {
                InvalidateMeasure();
                InvalidateArrange();
            }
            else if (_mountedCells.Count > 0 || _mountedExpands.Count > 0)
            {
                InvalidateArrange();
            }

            InvalidateVisual();
        }
    }

    /// <summary>
    /// Renders the sticky table header supporting single-level or 2-level grouped headers, selection checkbox,
    /// dual-triangle sort indicators, filter icons, and pinned left/right columns.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Snapped grid bounds.
    /// </param>
    private void RenderHeader(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect
    )
    {
        Color headerBg = palette.IsDark ? Color.FromHex("#242429") : palette.ActionBackground;
        Rect headerRect = new(rect.X, rect.Y, rect.Width, _headerTotalHeight);
        context.FillRectangle(headerRect, headerBg);

        double singleH = _owner.GetSingleHeaderRowHeight();
        bool grouped = _owner.HasGroupedHeaders;
        double leftPinnedW = GetLeftPinnedWidth();
        double rightPinnedW = GetRightPinnedWidth();

        // Pass 1: Scrollable center header columns.
        Rect centerClip = new(
            rect.X + leftPinnedW,
            rect.Y,
            Math.Max(0.0, rect.Width - leftPinnedW - rightPinnedW),
            _headerTotalHeight
        );
        context.Save();
        context.SetClip(centerClip);
        if (grouped)
        {
            RenderGroupedHeaderPass(
                context,
                palette,
                factory,
                dpi,
                in baseStyle,
                rect,
                singleH,
                headerBg,
                NaiveDataTableFixedSide.None
            );
        }
        else
        {
            RenderLeafHeaderPass(
                context,
                palette,
                factory,
                dpi,
                in baseStyle,
                rect,
                rect.Y,
                _headerTotalHeight,
                headerBg,
                NaiveDataTableFixedSide.None
            );
        }

        context.Restore();

        // Pass 2: Left pinned header columns (including leading selection & expand columns).
        if (leftPinnedW > 0.0)
        {
            Rect leftBg = new(rect.X, rect.Y, leftPinnedW, _headerTotalHeight);
            context.FillRectangle(leftBg, headerBg);
            RenderLeadingHeaderCells(context, palette, rect, _headerTotalHeight);
            if (grouped)
            {
                RenderGroupedHeaderPass(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    rect,
                    singleH,
                    headerBg,
                    NaiveDataTableFixedSide.Left
                );
            }
            else
            {
                RenderLeafHeaderPass(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    rect,
                    rect.Y,
                    _headerTotalHeight,
                    headerBg,
                    NaiveDataTableFixedSide.Left
                );
            }

            if (_scrollX > 0.5)
            {
                DrawPinnedEdgeShadow(
                    context,
                    rect.X + leftPinnedW,
                    rect.Y,
                    _headerTotalHeight,
                    isLeft: true,
                    palette
                );
            }
        }

        // Pass 3: Right pinned header columns.
        if (rightPinnedW > 0.0)
        {
            double rightX = rect.Right - rightPinnedW;
            context.FillRectangle(
                new Rect(rightX, rect.Y, rightPinnedW, _headerTotalHeight),
                headerBg
            );
            if (grouped)
            {
                RenderGroupedHeaderPass(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    rect,
                    singleH,
                    headerBg,
                    NaiveDataTableFixedSide.Right
                );
            }
            else
            {
                RenderLeafHeaderPass(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    rect,
                    rect.Y,
                    _headerTotalHeight,
                    headerBg,
                    NaiveDataTableFixedSide.Right
                );
            }

            if (_scrollX < GetMaxScrollX(rect.Width) - 0.5)
            {
                DrawPinnedEdgeShadow(
                    context,
                    rightX,
                    rect.Y,
                    _headerTotalHeight,
                    isLeft: false,
                    palette
                );
            }
        }

        // Bottom hairline separating header from body.
        context.DrawLine(
            new Point(rect.X, rect.Y + _headerTotalHeight),
            new Point(rect.Right, rect.Y + _headerTotalHeight),
            palette.Divider,
            1.0,
            pixelSnap: true
        );
    }

    /// <summary>
    /// Renders 2-level grouped header rows for the requested <paramref name="fixedSide"/>.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Snapped grid bounds.
    /// </param>
    /// <param name="singleH">
    /// Single header tier height.
    /// </param>
    /// <param name="headerBg">
    /// Opaque header fill color.
    /// </param>
    /// <param name="fixedSide">
    /// Which pinning pass is executing.
    /// </param>
    private void RenderGroupedHeaderPass(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect,
        double singleH,
        Color headerBg,
        NaiveDataTableFixedSide fixedSide
    )
    {
        int leafCursor = 0;
        for (int i = 0; i < _owner.Columns.Count; i++)
        {
            NaiveTableColumn<TItem> topCol = _owner.Columns[i];
            if (topCol.IsGroup)
            {
                int childCount = topCol.Children.Count;
                NaiveDataTableFixedSide groupFixed = topCol.Children[0].Fixed;
                if (groupFixed == fixedSide)
                {
                    double groupX = GetRenderedColumnX(rect.X, rect.Width, leafCursor);
                    double groupW = 0.0;
                    for (int k = 0; k < childCount; k++)
                    {
                        groupW += _colWidths[leafCursor + k];
                    }

                    // Draw group title across top tier.
                    Rect groupTitleRect = new(
                        groupX + 12.0,
                        rect.Y,
                        Math.Max(0.0, groupW - 24.0),
                        singleH
                    );
                    NaiveTextDrawing.Draw(
                        context,
                        factory,
                        dpi,
                        in baseStyle,
                        topCol.Title,
                        groupTitleRect,
                        palette.Text1,
                        fontWeight: FontWeight.Medium,
                        horizontalAlignment: topCol.Alignment,
                        verticalAlignment: TextAlignment.Center,
                        wrapping: TextWrapping.NoWrap,
                        trimming: TextTrimming.CharacterEllipsis
                    );

                    // Divider between top group header and child headers.
                    context.DrawLine(
                        new Point(groupX, rect.Y + singleH),
                        new Point(groupX + groupW, rect.Y + singleH),
                        palette.Divider,
                        1.0,
                        pixelSnap: true
                    );

                    if (_owner.ShowVerticalBorders && leafCursor > 0)
                    {
                        context.DrawLine(
                            new Point(groupX, rect.Y),
                            new Point(groupX, rect.Y + singleH),
                            palette.Divider,
                            1.0,
                            pixelSnap: true
                        );
                    }

                    for (int k = 0; k < childCount; k++)
                    {
                        DrawSingleHeaderCell(
                            context,
                            palette,
                            factory,
                            dpi,
                            in baseStyle,
                            rect,
                            leafCursor + k,
                            rect.Y + singleH,
                            singleH,
                            headerBg
                        );
                    }
                }

                leafCursor += childCount;
            }
            else
            {
                if (topCol.Fixed == fixedSide)
                {
                    DrawSingleHeaderCell(
                        context,
                        palette,
                        factory,
                        dpi,
                        in baseStyle,
                        rect,
                        leafCursor,
                        rect.Y,
                        singleH * 2.0,
                        headerBg
                    );
                }

                leafCursor++;
            }
        }
    }

    /// <summary>
    /// Renders single-tier leaf header cells matching <paramref name="fixedSide"/>.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="cellY">
    /// Header cell Y origin.
    /// </param>
    /// <param name="cellH">
    /// Header cell height.
    /// </param>
    /// <param name="headerBg">
    /// Header fill color.
    /// </param>
    /// <param name="fixedSide">
    /// Pinning pass.
    /// </param>
    private void RenderLeafHeaderPass(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect,
        double cellY,
        double cellH,
        Color headerBg,
        NaiveDataTableFixedSide fixedSide
    )
    {
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        for (int c = 0; c < cols.Count; c++)
        {
            if (cols[c].Fixed != fixedSide)
            {
                continue;
            }

            DrawSingleHeaderCell(
                context,
                palette,
                factory,
                dpi,
                in baseStyle,
                rect,
                c,
                cellY,
                cellH,
                headerBg
            );
        }
    }

    /// <summary>
    /// Draws a single leaf column header with label, dual-triangle sort indicator, filter icon, and optional resize divider.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="colIndex">
    /// Leaf column index.
    /// </param>
    /// <param name="cellY">
    /// Cell top Y coordinate.
    /// </param>
    /// <param name="cellH">
    /// Cell height.
    /// </param>
    /// <param name="headerBg">
    /// Header background color.
    /// </param>
    private void DrawSingleHeaderCell(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect,
        int colIndex,
        double cellY,
        double cellH,
        Color headerBg
    )
    {
        NaiveTableColumn<TItem> col = _owner.LeafColumns[colIndex];
        double colX = GetRenderedColumnX(rect.X, rect.Width, colIndex);
        double cw = _colWidths[colIndex];
        Rect cellRect = new(colX, cellY, cw, cellH);

        if (colIndex == _hoveredHeader && col.IsSortable)
        {
            context.FillRectangle(cellRect, palette.HoverBackground);
        }
        else if (col.Fixed != NaiveDataTableFixedSide.None)
        {
            context.FillRectangle(cellRect, headerBg);
        }

        double trailingIconsW = 0.0;
        if (col.IsFilterable)
        {
            trailingIconsW += 20.0;
        }

        if (col.IsSortable)
        {
            trailingIconsW += 16.0;
        }

        double rightPad = trailingIconsW > 0.0 ? trailingIconsW + 8.0 : 12.0;
        Rect textRect = new(colX + 12.0, cellY, Math.Max(0.0, cw - 12.0 - rightPad), cellH);
        NaiveTextDrawing.Draw(
            context,
            factory,
            dpi,
            in baseStyle,
            col.Title,
            textRect,
            palette.Text1,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: col.Alignment,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.CharacterEllipsis
        );

        double iconRight = colX + cw - 8.0;

        // Filter funnel icon (right-most when filterable).
        if (col.IsFilterable)
        {
            bool activeFilter = _owner.HasActiveFilter(col.Key);
            bool hoveredFilter = colIndex == _hoveredFilterCol;
            Color filterColor = activeFilter
                ? palette.Primary
                : (hoveredFilter ? palette.Text1 : palette.Text3);
            Rect filterRect = new(iconRight - 16.0, cellY + (cellH - 14.0) * 0.5, 14.0, 14.0);
            DrawFilterFunnel(context, filterRect, filterColor, activeFilter);
            iconRight -= 22.0;
        }

        // Dual-triangle NaiveUI sorter icon.
        if (col.IsSortable)
        {
            NaiveDataTableSortOrder order = _owner.GetSortOrder(col.Key);
            Color upColor =
                order == NaiveDataTableSortOrder.Ascend
                    ? palette.Primary
                    : palette.Text3.WithAlpha(150);
            Color downColor =
                order == NaiveDataTableSortOrder.Descend
                    ? palette.Primary
                    : palette.Text3.WithAlpha(150);
            double cx = iconRight - 6.0;
            double midY = cellY + cellH * 0.5;
            DrawSortTriangles(context, cx, midY, upColor, downColor);
        }

        if (_owner.ShowVerticalBorders && (colIndex > 0 || GetLeadingSystemWidth() > 0.0))
        {
            context.DrawLine(
                new Point(colX, cellY),
                new Point(colX, cellY + cellH),
                palette.Divider,
                1.0,
                pixelSnap: true
            );
        }

        if (col.Resizable)
        {
            double handleX = colX + cw - 1.0;
            Color handleColor =
                _resizingColumnIndex == colIndex ? palette.Primary : palette.Divider;
            context.DrawLine(
                new Point(handleX, cellY + 8.0),
                new Point(handleX, cellY + cellH - 8.0),
                handleColor,
                _resizingColumnIndex == colIndex ? 2.0 : 1.0,
                pixelSnap: true
            );
        }
    }

    /// <summary>
    /// Renders leading header system cells (tri-state Select All checkbox and expand header cell).
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Active palette.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="headerH">
    /// Header height.
    /// </param>
    private void RenderLeadingHeaderCells(
        IGraphicsContext context,
        NaivePalette palette,
        Rect rect,
        double headerH
    )
    {
        double x = rect.X;
        if (_owner.SelectionMode != NaiveDataTableSelectionMode.None)
        {
            if (_owner.SelectionMode == NaiveDataTableSelectionMode.Multiple)
            {
                bool? state = _owner.GetHeaderCheckState();
                DrawCheckbox(
                    context,
                    palette,
                    x + (SelectionColumnWidth - 16.0) * 0.5,
                    rect.Y + (headerH - 16.0) * 0.5,
                    state,
                    disabled: false
                );
            }

            x += SelectionColumnWidth;
        }

        if (_owner.HasExpandColumn)
        {
            if (
                _owner.ShowVerticalBorders
                && _owner.SelectionMode != NaiveDataTableSelectionMode.None
            )
            {
                context.DrawLine(
                    new Point(x, rect.Y),
                    new Point(x, rect.Y + headerH),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
            }
        }
    }

    /// <summary>
    /// Renders viewport-culled data rows, expanded detail panels, custom cell children, and pinned columns.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="bodyClip">
    /// Body viewport clip rectangle spanning full surface width so row fills and dividers extend cleanly behind overlay scrollbars.
    /// </param>
    /// <param name="fullWidth">
    /// Full outer surface width in DIPs for edge-to-edge row backgrounds and horizontal dividers.
    /// </param>
    private void RenderBody(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect,
        Rect bodyClip,
        double fullWidth
    )
    {
        IReadOnlyList<NaiveDataTable<TItem>.FlattenedRow> rows = _owner.PageRows;
        if (rows.Count == 0 || bodyClip.Height <= 0.0)
        {
            return;
        }

        // Intersect bodyClip with any outer ScrollViewer clip bounds so tall tables remain viewport-culled.
        Rect? outerClip = context.GetClipBoundsLocal();
        double visTop = bodyClip.Y;
        double visBottom = bodyClip.Bottom;
        if (outerClip is { Width: > 0.0, Height: > 0.0 } oc)
        {
            visTop = Math.Max(visTop, oc.Y);
            visBottom = Math.Min(visBottom, oc.Bottom);
        }

        if (visBottom <= visTop)
        {
            return;
        }

        double rowH = _owner.GetRowHeight();
        double leftPinnedW = GetLeftPinnedWidth();
        double rightPinnedW = GetRightPinnedWidth();

        Color selectedFill = palette.IsDark
            ? palette.Primary.WithAlpha(34)
            : palette.Primary.WithAlpha(22);
        Color stripeFill = palette.IsDark ? Color.FromHex("#1F1F24") : palette.ActionBackground;
        Color expandBg = palette.IsDark ? Color.FromHex("#1C1C21") : palette.ActionBackground;

        // Binary-search first visible row in O(log N).
        double localVisTop = visTop - bodyClip.Y + _scrollY;
        double localVisBottom = visBottom - bodyClip.Y + _scrollY;
        int firstRow = FindFirstVisibleRow(localVisTop);

        context.Save();
        context.SetClip(bodyClip);

        for (int r = firstRow; r < rows.Count; r++)
        {
            double rowLocalTop = _rowTops[r];
            if (rowLocalTop > localVisBottom)
            {
                break;
            }

            NaiveDataTable<TItem>.FlattenedRow row = rows[r];
            double rowY = bodyClip.Y + rowLocalTop - _scrollY;
            double expH = _expandHeights[r];
            Rect rowRect = new(rect.X, rowY, fullWidth, rowH);

            Color rowBg = ResolveRowBackground(row, r, palette, selectedFill, stripeFill);
            if (rowBg != palette.CardBackground)
            {
                context.FillRectangle(rowRect, rowBg);
            }

            // Pass 1: Scrollable center columns.
            Rect centerRowClip = new(
                rect.X + leftPinnedW,
                rowY,
                Math.Max(0.0, rect.Width - leftPinnedW - rightPinnedW),
                rowH
            );
            context.Save();
            context.SetClip(centerRowClip);
            RenderRowColumnsPass(
                context,
                palette,
                factory,
                dpi,
                in baseStyle,
                rect,
                row,
                r,
                rowY,
                rowH,
                rowBg,
                NaiveDataTableFixedSide.None
            );
            context.Restore();

            // Pass 2: Left pinned columns (including selection checkbox/radio & expand chevron).
            if (leftPinnedW > 0.0)
            {
                context.FillRectangle(new Rect(rect.X, rowY, leftPinnedW, rowH), rowBg);
                RenderLeadingRowCells(context, palette, rect, row, rowY, rowH);
                RenderRowColumnsPass(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    rect,
                    row,
                    r,
                    rowY,
                    rowH,
                    rowBg,
                    NaiveDataTableFixedSide.Left
                );
                if (_scrollX > 0.5)
                {
                    DrawPinnedEdgeShadow(
                        context,
                        rect.X + leftPinnedW,
                        rowY,
                        rowH,
                        isLeft: true,
                        palette
                    );
                }
            }

            // Pass 3: Right pinned columns.
            if (rightPinnedW > 0.0)
            {
                double rightX = rect.Right - rightPinnedW;
                context.FillRectangle(new Rect(rightX, rowY, rightPinnedW, rowH), rowBg);
                RenderRowColumnsPass(
                    context,
                    palette,
                    factory,
                    dpi,
                    in baseStyle,
                    rect,
                    row,
                    r,
                    rowY,
                    rowH,
                    rowBg,
                    NaiveDataTableFixedSide.Right
                );
                if (_scrollX < GetMaxScrollX(rect.Width) - 0.5)
                {
                    DrawPinnedEdgeShadow(context, rightX, rowY, rowH, isLeft: false, palette);
                }
            }

            // Expanded detail area beneath the row.
            if (expH > 0.0)
            {
                Rect expRect = new(rect.X, rowY + rowH, fullWidth, expH);
                context.FillRectangle(expRect, expandBg);
                context.DrawLine(
                    new Point(rect.X, rowY + rowH),
                    new Point(rect.X + fullWidth, rowY + rowH),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );

                Element? expEl = FindMountedExpand(r);
                expEl?.Render(context);
            }

            // Horizontal row divider (hidden when SingleColumn == true). Inset 0.5 DIP inside the row's own
            // band so the next row's pinned-column background fill never overpaints the hairline.
            if (!_owner.SingleColumn && r < rows.Count - 1)
            {
                double dividerY = rowY + rowH + expH - 0.5;
                context.DrawLine(
                    new Point(rect.X, dividerY),
                    new Point(rect.X + fullWidth, dividerY),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
            }
        }

        context.Restore();
    }

    /// <summary>
    /// Renders all leaf cells belonging to <paramref name="fixedSide"/> for a single data row, honoring <c>ColSpan</c>
    /// and custom <see cref="NaiveTableColumn{TItem}.RenderCell"/> children.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="row">
    /// Flattened row entry.
    /// </param>
    /// <param name="rowIndex">
    /// Page row index.
    /// </param>
    /// <param name="rowY">
    /// Row top Y coordinate.
    /// </param>
    /// <param name="rowH">
    /// Row height.
    /// </param>
    /// <param name="rowBg">
    /// Resolved opaque row fill.
    /// </param>
    /// <param name="fixedSide">
    /// Pinning pass.
    /// </param>
    private void RenderRowColumnsPass(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect,
        NaiveDataTable<TItem>.FlattenedRow row,
        int rowIndex,
        double rowY,
        double rowH,
        Color rowBg,
        NaiveDataTableFixedSide fixedSide
    )
    {
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        int c = 0;
        while (c < cols.Count)
        {
            NaiveTableColumn<TItem> col = cols[c];
            int span = col.ColSpanSelector is not null
                ? Math.Clamp(col.ColSpanSelector(row.Item, rowIndex), 1, cols.Count - c)
                : 1;

            if (col.Fixed != fixedSide)
            {
                c += span;
                continue;
            }

            double cellX = GetRenderedColumnX(rect.X, rect.Width, c);
            double cw = 0.0;
            for (int s = 0; s < span; s++)
            {
                cw += _colWidths[c + s];
            }

            if (_owner.ShowVerticalBorders && (c > 0 || GetLeadingSystemWidth() > 0.0))
            {
                context.DrawLine(
                    new Point(cellX, rowY),
                    new Point(cellX, rowY + rowH),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
            }

            double treePad = 0.0;
            if (c == 0 && _owner.ChildrenSelector is not null)
            {
                double indent = row.Depth * _owner.TreeIndent;
                if (row.HasTreeChildren)
                {
                    Rect chevRect = new(
                        cellX + 10.0 + indent,
                        rowY + (rowH - 12.0) * 0.5,
                        12.0,
                        12.0
                    );
                    NaiveIcons.Draw(
                        context,
                        row.IsExpanded ? NaiveIconKind.ChevronDown : NaiveIconKind.ChevronRight,
                        chevRect,
                        palette.Text2
                    );
                }

                treePad = indent + 18.0;
            }

            if (col.RenderCell is not null)
            {
                Element? cellEl = FindMountedCell(rowIndex, c);
                cellEl?.Render(context);
            }
            else
            {
                string text = col.TextSelector(row.Item) ?? string.Empty;
                Rect textRect = new(
                    cellX + 12.0 + treePad,
                    rowY,
                    Math.Max(0.0, cw - 24.0 - treePad),
                    rowH
                );
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in baseStyle,
                    text,
                    textRect,
                    palette.Text2,
                    horizontalAlignment: col.Alignment,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis
                );
            }

            c += span;
        }
    }

    /// <summary>
    /// Renders leading checkbox/radio selection and expand chevron cells for a data row.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="row">
    /// Flattened row entry.
    /// </param>
    /// <param name="rowY">
    /// Row top Y.
    /// </param>
    /// <param name="rowH">
    /// Row height.
    /// </param>
    private void RenderLeadingRowCells(
        IGraphicsContext context,
        NaivePalette palette,
        Rect rect,
        NaiveDataTable<TItem>.FlattenedRow row,
        double rowY,
        double rowH
    )
    {
        double x = rect.X;

        if (_owner.SelectionMode != NaiveDataTableSelectionMode.None)
        {
            bool isChecked = _owner.IsRowKeyChecked(row.Key);
            bool disabled = _owner.IsRowSelectionDisabled(row.Item);

            if (_owner.SelectionMode == NaiveDataTableSelectionMode.Multiple)
            {
                DrawCheckbox(
                    context,
                    palette,
                    x + (SelectionColumnWidth - 16.0) * 0.5,
                    rowY + (rowH - 16.0) * 0.5,
                    isChecked,
                    disabled
                );
            }
            else
            {
                DrawRadio(
                    context,
                    palette,
                    x + (SelectionColumnWidth - 16.0) * 0.5,
                    rowY + (rowH - 16.0) * 0.5,
                    isChecked,
                    disabled
                );
            }

            x += SelectionColumnWidth;
        }

        if (_owner.HasExpandColumn)
        {
            if (
                _owner.ShowVerticalBorders
                && _owner.SelectionMode != NaiveDataTableSelectionMode.None
            )
            {
                context.DrawLine(
                    new Point(x, rowY),
                    new Point(x, rowY + rowH),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
            }

            if (row.CanExpandDetail)
            {
                Rect chevRect = new(
                    x + (ExpandColumnWidth - 14.0) * 0.5,
                    rowY + (rowH - 14.0) * 0.5,
                    14.0,
                    14.0
                );
                NaiveIcons.Draw(
                    context,
                    row.IsExpanded ? NaiveIconKind.ChevronDown : NaiveIconKind.ChevronRight,
                    chevRect,
                    row.IsExpanded ? palette.Primary : palette.Text2
                );
            }
        }
    }

    /// <summary>
    /// Renders the summary row at <paramref name="sumY"/> (Top or Bottom) honoring pinned columns.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="factory">
    /// Graphics factory.
    /// </param>
    /// <param name="dpi">
    /// DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Base text run style.
    /// </param>
    /// <param name="rect">
    /// Grid bounds.
    /// </param>
    /// <param name="sumY">
    /// Summary row Y coordinate.
    /// </param>
    private void RenderSummaryRow(
        IGraphicsContext context,
        NaivePalette palette,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        Rect rect,
        double sumY
    )
    {
        Color sumBg = palette.IsDark ? Color.FromHex("#222227") : palette.ActionBackground;
        context.FillRectangle(new Rect(rect.X, sumY, rect.Width, _summaryHeight), sumBg);

        double leftPinnedW = GetLeftPinnedWidth();
        double rightPinnedW = GetRightPinnedWidth();
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;

        void DrawSide(NaiveDataTableFixedSide side, in TextRunStyle style)
        {
            for (int c = 0; c < cols.Count; c++)
            {
                if (cols[c].Fixed != side)
                {
                    continue;
                }

                double cellX = GetRenderedColumnX(rect.X, rect.Width, c);
                double cw = _colWidths[c];
                if (_owner.ShowVerticalBorders && (c > 0 || GetLeadingSystemWidth() > 0.0))
                {
                    context.DrawLine(
                        new Point(cellX, sumY),
                        new Point(cellX, sumY + _summaryHeight),
                        palette.Divider,
                        1.0,
                        pixelSnap: true
                    );
                }

                if (cols[c].SummarySelector is null)
                {
                    continue;
                }

                string text = cols[c].SummarySelector!(_owner.DisplayItems) ?? string.Empty;
                Rect textRect = new(cellX + 12.0, sumY, Math.Max(0.0, cw - 24.0), _summaryHeight);
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in style,
                    text,
                    textRect,
                    palette.Text1,
                    fontWeight: FontWeight.Medium,
                    horizontalAlignment: cols[c].Alignment,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis
                );
            }
        }

        Rect centerClip = new(
            rect.X + leftPinnedW,
            sumY,
            Math.Max(0.0, rect.Width - leftPinnedW - rightPinnedW),
            _summaryHeight
        );
        context.Save();
        context.SetClip(centerClip);
        DrawSide(NaiveDataTableFixedSide.None, in baseStyle);
        context.Restore();

        if (leftPinnedW > 0.0)
        {
            context.FillRectangle(new Rect(rect.X, sumY, leftPinnedW, _summaryHeight), sumBg);
            DrawSide(NaiveDataTableFixedSide.Left, in baseStyle);
        }

        if (rightPinnedW > 0.0)
        {
            double rightX = rect.Right - rightPinnedW;
            context.FillRectangle(new Rect(rightX, sumY, rightPinnedW, _summaryHeight), sumBg);
            DrawSide(NaiveDataTableFixedSide.Right, in baseStyle);
        }

        double sepY =
            _owner.SummaryPlacement == NaiveDataTableSummaryPlacement.Top
                ? sumY + _summaryHeight
                : sumY;
        context.DrawLine(
            new Point(rect.X, sepY),
            new Point(rect.Right, sepY),
            palette.Divider,
            1.0,
            pixelSnap: true
        );
    }

    /// <summary>
    /// Resolves the opaque background color of a single data row.
    /// </summary>
    /// <param name="row">
    /// Row entry.
    /// </param>
    /// <param name="rowIndex">
    /// Page row index.
    /// </param>
    /// <param name="palette">
    /// Active palette.
    /// </param>
    /// <param name="selectedFill">
    /// Selected row tint.
    /// </param>
    /// <param name="stripeFill">
    /// Zebra stripe tint.
    /// </param>
    /// <returns>
    /// Opaque row fill color.
    /// </returns>
    private Color ResolveRowBackground(
        NaiveDataTable<TItem>.FlattenedRow row,
        int rowIndex,
        NaivePalette palette,
        Color selectedFill,
        Color stripeFill
    )
    {
        if (rowIndex == _owner.SelectedIndex)
        {
            return BlendOver(palette.CardBackground, selectedFill);
        }

        if (rowIndex == _hoveredRow)
        {
            return BlendOver(palette.CardBackground, palette.HoverBackground);
        }

        if (_owner.RowBackgroundSelector is not null)
        {
            Color? custom = _owner.RowBackgroundSelector(row.Item, rowIndex);
            if (custom.HasValue)
            {
                return BlendOver(palette.CardBackground, custom.Value);
            }
        }

        if (_owner.IsStriped && rowIndex % 2 == 1)
        {
            return stripeFill;
        }

        return palette.CardBackground;
    }

    /// <summary>
    /// Alpha-blends a translucent overlay color over an opaque base color so pinned columns stay 100% opaque.
    /// </summary>
    /// <param name="baseColor">
    /// Opaque background base color.
    /// </param>
    /// <param name="overlay">
    /// Foreground tint color.
    /// </param>
    /// <returns>
    /// Opaque blended color.
    /// </returns>
    private static Color BlendOver(Color baseColor, Color overlay)
    {
        if (overlay.A == 255)
        {
            return overlay;
        }

        double a = overlay.A / 255.0;
        double inv = 1.0 - a;
        return Color.FromRgb(
            (byte)Math.Round(overlay.R * a + baseColor.R * inv),
            (byte)Math.Round(overlay.G * a + baseColor.G * inv),
            (byte)Math.Round(overlay.B * a + baseColor.B * inv)
        );
    }

    /// <summary>
    /// Draws a crisp NaiveUI checkbox (unchecked, checked with checkmark, or indeterminate dash).
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="x">
    /// Box left X.
    /// </param>
    /// <param name="y">
    /// Box top Y.
    /// </param>
    /// <param name="state">
    /// Checkbox state (<c>true</c> = checked, <c>false</c> = unchecked, <c>null</c> = indeterminate).
    /// </param>
    /// <param name="disabled">
    /// Whether rendered disabled.
    /// </param>
    private static void DrawCheckbox(
        IGraphicsContext context,
        NaivePalette palette,
        double x,
        double y,
        bool? state,
        bool disabled
    )
    {
        Rect box = new(x, y, 16.0, 16.0);
        bool active = state != false;
        Color fill = disabled
            ? palette.InputDisabledBackground
            : (active ? palette.Primary : palette.CardBackground);
        Color border = disabled ? palette.Border : (active ? palette.Primary : palette.Border);

        context.FillRoundedRectangle(box, 2.0, 2.0, fill);
        context.DrawRoundedRectangle(box, 2.0, 2.0, border, 1.0, strokeInset: true);

        if (state == true)
        {
            Color markColor = disabled ? palette.TextDisabled : palette.PrimaryText;
            NaiveIcons.Draw(
                context,
                NaiveIconKind.Check,
                new Rect(x + 2.0, y + 2.0, 12.0, 12.0),
                markColor
            );
        }
        else if (state is null)
        {
            Color dashColor = disabled ? palette.TextDisabled : palette.PrimaryText;
            context.FillRoundedRectangle(new Rect(x + 3.5, y + 7.0, 9.0, 2.0), 1.0, 1.0, dashColor);
        }
    }

    /// <summary>
    /// Draws a crisp NaiveUI single-selection radio circle.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="palette">
    /// Palette.
    /// </param>
    /// <param name="x">
    /// Circle left X.
    /// </param>
    /// <param name="y">
    /// Circle top Y.
    /// </param>
    /// <param name="isChecked">
    /// Whether selected.
    /// </param>
    /// <param name="disabled">
    /// Whether disabled.
    /// </param>
    private static void DrawRadio(
        IGraphicsContext context,
        NaivePalette palette,
        double x,
        double y,
        bool isChecked,
        bool disabled
    )
    {
        Rect outer = new(x, y, 16.0, 16.0);
        Color border = disabled ? palette.Border : (isChecked ? palette.Primary : palette.Border);
        Color fill = disabled ? palette.InputDisabledBackground : palette.CardBackground;
        context.FillEllipse(outer, fill);
        context.DrawEllipse(outer, border, 1.25);

        if (isChecked)
        {
            Color dot = disabled ? palette.TextDisabled : palette.Primary;
            context.FillEllipse(new Rect(x + 4.0, y + 4.0, 8.0, 8.0), dot);
        }
    }

    /// <summary>
    /// Draws NaiveUI's dual up/down sort triangles centered at <c>(cx, midY)</c>.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="cx">
    /// Horizontal center.
    /// </param>
    /// <param name="midY">
    /// Vertical center.
    /// </param>
    /// <param name="upColor">
    /// Ascending triangle fill color.
    /// </param>
    /// <param name="downColor">
    /// Descending triangle fill color.
    /// </param>
    private static void DrawSortTriangles(
        IGraphicsContext context,
        double cx,
        double midY,
        Color upColor,
        Color downColor
    )
    {
        PathGeometry up = new();
        up.MoveTo(cx, midY - 5.5);
        up.LineTo(cx - 3.5, midY - 1.5);
        up.LineTo(cx + 3.5, midY - 1.5);
        up.Close();
        context.FillPath(up, upColor);

        PathGeometry down = new();
        down.MoveTo(cx, midY + 5.5);
        down.LineTo(cx - 3.5, midY + 1.5);
        down.LineTo(cx + 3.5, midY + 1.5);
        down.Close();
        context.FillPath(down, downColor);
    }

    /// <summary>
    /// Draws a crisp vector filter funnel icon inside <paramref name="rect"/>.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="rect">
    /// Target icon bounds.
    /// </param>
    /// <param name="color">
    /// Funnel color.
    /// </param>
    /// <param name="filled">
    /// Whether to render filled (active filter) or outlined.
    /// </param>
    private static void DrawFilterFunnel(
        IGraphicsContext context,
        Rect rect,
        Color color,
        bool filled
    )
    {
        double l = rect.X + 1.5;
        double r = rect.Right - 1.5;
        double t = rect.Y + 2.0;
        double b = rect.Bottom - 1.5;
        double cx = rect.X + rect.Width * 0.5;
        double neckY = rect.Y + rect.Height * 0.52;

        PathGeometry funnel = new();
        funnel.MoveTo(l, t);
        funnel.LineTo(r, t);
        funnel.LineTo(cx + 1.5, neckY);
        funnel.LineTo(cx + 1.5, b - 1.0);
        funnel.LineTo(cx - 1.5, b);
        funnel.LineTo(cx - 1.5, neckY);
        funnel.Close();

        if (filled)
        {
            context.FillPath(funnel, color);
        }
        else
        {
            context.DrawPath(funnel, color, 1.2);
        }
    }

    /// <summary>
    /// Draws a soft layered drop-shadow strip along the inner edge of a pinned left or right column.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="edgeX">
    /// Boundary X coordinate of the pinned region.
    /// </param>
    /// <param name="y">
    /// Strip top Y.
    /// </param>
    /// <param name="height">
    /// Strip height.
    /// </param>
    /// <param name="isLeft">
    /// <c>true</c> for left-pinned right edge shadow; <c>false</c> for right-pinned left edge shadow.
    /// </param>
    /// <param name="palette">
    /// Active palette.
    /// </param>
    private static void DrawPinnedEdgeShadow(
        IGraphicsContext context,
        double edgeX,
        double y,
        double height,
        bool isLeft,
        NaivePalette palette
    )
    {
        byte baseAlpha = palette.IsDark ? (byte)48 : (byte)22;
        for (int step = 0; step < 5; step++)
        {
            byte a = (byte)(baseAlpha * (5 - step) / 5);
            double x = isLeft ? edgeX + step : edgeX - step - 1.0;
            context.FillRectangle(new Rect(x, y, 1.0, height), Color.FromArgb(a, 0, 0, 0));
        }
    }

    /// <summary>
    /// Computes widths and horizontal content offsets for all leaf columns honoring <see cref="NaiveDataTable{TItem}.ScrollX"/>.
    /// </summary>
    /// <param name="viewportWidth">
    /// Available viewport width in DIPs.
    /// </param>
    private void ComputeColumnLayout(double viewportWidth)
    {
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        int count = cols.Count;

        if (_colWidths.Length != count)
        {
            _colWidths = new double[count];
            _colOffsets = new double[count];
        }

        double leadingW = GetLeadingSystemWidth();
        double targetTotalW = Math.Max(viewportWidth, _owner.ScrollX ?? viewportWidth);
        double availForLeaf = Math.Max(0.0, targetTotalW - leadingW);

        double fixedSum = 0.0;
        int flexCount = 0;
        for (int i = 0; i < count; i++)
        {
            if (cols[i].Width.HasValue)
            {
                _colWidths[i] = Math.Max(cols[i].MinWidth, cols[i].Width!.Value);
                fixedSum += _colWidths[i];
            }
            else
            {
                flexCount++;
            }
        }

        double flexWidth =
            flexCount > 0 ? Math.Max(80.0, (availForLeaf - fixedSum) / flexCount) : 0.0;
        double runningX = leadingW;
        for (int i = 0; i < count; i++)
        {
            if (!cols[i].Width.HasValue)
            {
                _colWidths[i] = Math.Max(cols[i].MinWidth, flexWidth);
            }

            _colOffsets[i] = runningX;
            runningX += _colWidths[i];
        }

        _totalContentWidth = Math.Max(viewportWidth, runningX);
    }

    /// <summary>
    /// Returns the window/surface X coordinate of leaf column <paramref name="colIndex"/> accounting for left/right pinning and horizontal scroll.
    /// </summary>
    /// <param name="originX">
    /// Surface origin X (<c>Bounds.X</c> for window space or <c>0</c> for local space).
    /// </param>
    /// <param name="viewportWidth">
    /// Surface viewport width.
    /// </param>
    /// <param name="colIndex">
    /// Leaf column index.
    /// </param>
    /// <returns>
    /// Rendered X coordinate.
    /// </returns>
    private double GetRenderedColumnX(double originX, double viewportWidth, int colIndex)
    {
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        NaiveDataTableFixedSide side = cols[colIndex].Fixed;

        if (side == NaiveDataTableFixedSide.Left)
        {
            double x = originX + GetLeadingSystemWidth();
            for (int i = 0; i < colIndex; i++)
            {
                if (cols[i].Fixed == NaiveDataTableFixedSide.Left)
                {
                    x += _colWidths[i];
                }
            }

            return x;
        }

        if (side == NaiveDataTableFixedSide.Right)
        {
            double rightW = 0.0;
            for (int i = colIndex; i < cols.Count; i++)
            {
                if (cols[i].Fixed == NaiveDataTableFixedSide.Right)
                {
                    rightW += _colWidths[i];
                }
            }

            return originX + viewportWidth - rightW;
        }

        return originX + _colOffsets[colIndex] - _scrollX;
    }

    /// <summary>
    /// Returns combined width of leading selection and expand system columns.
    /// </summary>
    /// <returns>
    /// Leading system width in DIPs.
    /// </returns>
    private double GetLeadingSystemWidth() =>
        (_owner.SelectionMode != NaiveDataTableSelectionMode.None ? SelectionColumnWidth : 0.0)
        + (_owner.HasExpandColumn ? ExpandColumnWidth : 0.0);

    /// <summary>
    /// Returns total width pinned to the left edge (leading system columns + <see cref="NaiveDataTableFixedSide.Left"/> columns).
    /// </summary>
    /// <returns>
    /// Left pinned width in DIPs.
    /// </returns>
    private double GetLeftPinnedWidth()
    {
        double w = GetLeadingSystemWidth();
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        for (int i = 0; i < cols.Count && i < _colWidths.Length; i++)
        {
            if (cols[i].Fixed == NaiveDataTableFixedSide.Left)
            {
                w += _colWidths[i];
            }
        }

        return w;
    }

    /// <summary>
    /// Returns total width pinned to the right edge (<see cref="NaiveDataTableFixedSide.Right"/> columns).
    /// </summary>
    /// <returns>
    /// Right pinned width in DIPs.
    /// </returns>
    private double GetRightPinnedWidth()
    {
        double w = 0.0;
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        for (int i = 0; i < cols.Count && i < _colWidths.Length; i++)
        {
            if (cols[i].Fixed == NaiveDataTableFixedSide.Right)
            {
                w += _colWidths[i];
            }
        }

        return w;
    }

    /// <summary>
    /// Computes maximum horizontal scroll offset for <paramref name="viewportWidth"/>.
    /// </summary>
    /// <param name="viewportWidth">
    /// Viewport width in DIPs.
    /// </param>
    /// <returns>
    /// Maximum horizontal scroll offset.
    /// </returns>
    private double GetMaxScrollX(double viewportWidth) =>
        Math.Max(0.0, _totalContentWidth - viewportWidth);

    /// <summary>
    /// Computes maximum vertical body scroll offset.
    /// </summary>
    /// <returns>
    /// Maximum vertical scroll offset.
    /// </returns>
    private double GetMaxScrollY() => Math.Max(0.0, _totalBodyHeight - _bodyViewportHeight);

    /// <summary>
    /// Clamps current scroll offsets cleanly within valid bounds.
    /// </summary>
    /// <param name="viewportWidth">
    /// Viewport width in DIPs.
    /// </param>
    private void ClampScrollOffsets(double viewportWidth)
    {
        _scrollX = Math.Clamp(_scrollX, 0.0, GetMaxScrollX(viewportWidth));
        _scrollY = Math.Clamp(_scrollY, 0.0, GetMaxScrollY());
    }

    /// <summary>
    /// Binary-searches the first visible row intersecting <paramref name="localY"/>.
    /// </summary>
    /// <param name="localY">
    /// Top coordinate in body content space.
    /// </param>
    /// <returns>
    /// First visible row index.
    /// </returns>
    private int FindFirstVisibleRow(double localY)
    {
        int lo = 0;
        int hi = _rowTops.Count - 1;
        double rowH = _owner.GetRowHeight();
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            double bottom = _rowTops[mid] + rowH + _expandHeights[mid];
            if (bottom < localY)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return Math.Clamp(lo, 0, Math.Max(0, _rowTops.Count - 1));
    }

    /// <summary>
    /// Hit-tests which page row contains local Y coordinate <paramref name="localY"/>, or <c>-1</c>.
    /// </summary>
    /// <param name="localY">
    /// Pointer Y relative to grid top.
    /// </param>
    /// <returns>
    /// Page row index, or <c>-1</c>.
    /// </returns>
    private int HitTestBodyRow(double localY)
    {
        double bodyTopLocal =
            _headerTotalHeight
            + (
                _owner.HasSummaryRow
                && _owner.SummaryPlacement == NaiveDataTableSummaryPlacement.Top
                    ? _summaryHeight
                    : 0.0
            );
        if (localY < bodyTopLocal || localY > bodyTopLocal + _bodyViewportHeight)
        {
            return -1;
        }

        double contentY = localY - bodyTopLocal + _scrollY;
        double rowH = _owner.GetRowHeight();
        int idx = FindFirstVisibleRow(contentY);
        if (idx >= 0 && idx < _rowTops.Count)
        {
            double top = _rowTops[idx];
            if (contentY >= top && contentY <= top + rowH)
            {
                return idx;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns whether <paramref name="local"/> hits the Select All checkbox in the header.
    /// </summary>
    /// <param name="local">
    /// Local pointer coordinates.
    /// </param>
    /// <returns>
    /// <c>true</c> when over the header Select All checkbox.
    /// </returns>
    private bool IsOverHeaderCheckbox(Point local) =>
        _owner.SelectionMode == NaiveDataTableSelectionMode.Multiple
        && local.X >= 0.0
        && local.X < SelectionColumnWidth
        && local.Y >= 0.0
        && local.Y <= _headerTotalHeight;

    /// <summary>
    /// Hit-tests whether <paramref name="local"/> lies on the right resize handle of a resizable column header.
    /// </summary>
    /// <param name="local">
    /// Local pointer coordinates.
    /// </param>
    /// <returns>
    /// Resizable leaf column index, or <c>-1</c>.
    /// </returns>
    private int HitTestHeaderResizer(Point local)
    {
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;
        for (int c = 0; c < cols.Count && c < _colWidths.Length; c++)
        {
            if (!cols[c].Resizable)
            {
                continue;
            }

            double edgeX =
                GetRenderedColumnX(0.0, GetContentViewportWidth(Bounds.Width), c) + _colWidths[c];
            if (Math.Abs(local.X - edgeX) <= ResizeHitHalfWidth)
            {
                return c;
            }
        }

        return -1;
    }

    /// <summary>
    /// Hit-tests which leaf column header (and optional filter icon) contains <paramref name="local"/>.
    /// </summary>
    /// <param name="local">
    /// Local pointer coordinates.
    /// </param>
    /// <param name="filterColIndex">
    /// Receives the column index if the pointer specifically hit its filter funnel icon; otherwise <c>-1</c>.
    /// </param>
    /// <returns>
    /// Matched leaf column index, or <c>-1</c>.
    /// </returns>
    private int HitTestHeaderLeafColumn(Point local, out int filterColIndex)
    {
        filterColIndex = -1;
        IReadOnlyList<NaiveTableColumn<TItem>> cols = _owner.LeafColumns;

        // Check pinned left & right columns first so they take priority over scrolled center columns.
        NaiveDataTableFixedSide[] order =
        [
            NaiveDataTableFixedSide.Left,
            NaiveDataTableFixedSide.Right,
            NaiveDataTableFixedSide.None,
        ];

        for (int p = 0; p < order.Length; p++)
        {
            NaiveDataTableFixedSide side = order[p];
            for (int c = 0; c < cols.Count && c < _colWidths.Length; c++)
            {
                if (cols[c].Fixed != side)
                {
                    continue;
                }

                double x = GetRenderedColumnX(0.0, GetContentViewportWidth(Bounds.Width), c);
                double w = _colWidths[c];
                if (local.X >= x && local.X < x + w)
                {
                    if (cols[c].IsFilterable && local.X >= x + w - 26.0)
                    {
                        filterColIndex = c;
                    }

                    return c;
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the body viewport top offset relative to the grid surface top.
    /// </summary>
    /// <returns>
    /// Local Y coordinate where body rows begin.
    /// </returns>
    private double GetBodyTopLocal() =>
        _headerTotalHeight
        + (
            _owner.HasSummaryRow && _owner.SummaryPlacement == NaiveDataTableSummaryPlacement.Top
                ? _summaryHeight
                : 0.0
        );

    /// <summary>
    /// Returns the hit-target thickness in DIPs for built-in MewUI <see cref="ScrollBar"/> controls.
    /// </summary>
    /// <returns>
    /// Scrollbar hit thickness matching <see cref="ScrollViewer"/>.
    /// </returns>
    private double GetScrollBarHitThickness() =>
        Theme.Metrics.ScrollBarHitThickness > 0.0 ? Theme.Metrics.ScrollBarHitThickness : 10.0;

    /// <summary>
    /// Returns reserved width in DIPs for the vertical <see cref="ScrollBar"/> (<c>0</c> when no vertical overflow exists).
    /// </summary>
    /// <returns>
    /// Vertical scrollbar hit width.
    /// </returns>
    private double GetVerticalScrollbarWidth() =>
        GetMaxScrollY() > 0.5 ? GetScrollBarHitThickness() : 0.0;

    /// <summary>
    /// Returns horizontal content viewport width excluding any active vertical <see cref="ScrollBar"/>.
    /// </summary>
    /// <param name="surfaceWidth">
    /// Total grid surface width in DIPs.
    /// </param>
    /// <returns>
    /// Available column content width in DIPs.
    /// </returns>
    private double GetContentViewportWidth(double surfaceWidth) =>
        Math.Max(0.0, surfaceWidth - GetVerticalScrollbarWidth());

    /// <summary>
    /// Synchronizes visibility, range, viewport size, step increments, and current offset on both embedded MewUI <see cref="ScrollBar"/> controls.
    /// </summary>
    /// <param name="contentWidth">
    /// Horizontal content viewport width in DIPs.
    /// </param>
    private void SyncScrollBars(double contentWidth)
    {
        _syncingScrollBars = true;
        try
        {
            double maxY = GetMaxScrollY();
            bool showV = maxY > 0.5 && _totalBodyHeight > 1.0 && _bodyViewportHeight > 1.0;
            _vScrollBar.IsVisible = showV;
            if (showV)
            {
                _vScrollBar.Minimum = 0.0;
                _vScrollBar.Maximum = maxY;
                _vScrollBar.ViewportSize = _bodyViewportHeight;
                _vScrollBar.SmallChange = _owner.GetRowHeight();
                _vScrollBar.LargeChange = _bodyViewportHeight;
                _vScrollBar.Value = _scrollY;
            }

            double maxX = GetMaxScrollX(contentWidth);
            bool showH = maxX > 0.5 && _totalContentWidth > 1.0 && contentWidth > 1.0;
            _hScrollBar.IsVisible = showH;
            if (showH)
            {
                _hScrollBar.Minimum = 0.0;
                _hScrollBar.Maximum = maxX;
                _hScrollBar.ViewportSize = contentWidth;
                _hScrollBar.SmallChange = 40.0;
                _hScrollBar.LargeChange = contentWidth;
                _hScrollBar.Value = _scrollX;
            }
        }
        finally
        {
            _syncingScrollBars = false;
        }
    }

    /// <summary>
    /// Computes the exact inset track geometry matching MewUI's built-in <see cref="ScrollBar"/> layout metrics.
    /// </summary>
    /// <param name="bar">
    /// Target vertical or horizontal scrollbar.
    /// </param>
    /// <param name="inset">
    /// Symmetrical end inset in DIPs separating the track from <see cref="Element.Bounds"/>.
    /// </param>
    /// <param name="trackLength">
    /// Usable track length in DIPs along the main axis.
    /// </param>
    /// <param name="thumbLength">
    /// Rendered thumb length in DIPs along the main axis.
    /// </param>
    /// <param name="usableTravel">
    /// Travel span in DIPs available to the thumb (<c>trackLength - thumbLength</c>).
    /// </param>
    private void ComputeScrollBarTrackMetrics(
        ScrollBar bar,
        out double inset,
        out double trackLength,
        out double thumbLength,
        out double usableTravel
    )
    {
        bool isVertical = bar.Orientation == Orientation.Vertical;
        double crossLen = isVertical ? bar.Bounds.Width : bar.Bounds.Height;
        double mainLen = isVertical ? bar.Bounds.Height : bar.Bounds.Width;
        double thickness =
            Theme.Metrics.ScrollBarThickness > 0.0 ? Theme.Metrics.ScrollBarThickness : 4.0;
        double minThumbMetric =
            Theme.Metrics.ScrollBarMinThumbLength > 0.0
                ? Theme.Metrics.ScrollBarMinThumbLength
                : 14.0;

        inset = Math.Max(0.0, (crossLen - thickness) * 0.5);
        trackLength = Math.Max(1.0, mainLen - inset * 2.0);

        double range = Math.Max(0.0, bar.Maximum - bar.Minimum);
        double viewport = Math.Max(0.0, bar.ViewportSize);
        double total = range + viewport;
        double minThumb = Math.Min(trackLength, minThumbMetric);
        thumbLength =
            total > 0.0
                ? Math.Clamp(trackLength * (viewport / total), minThumb, trackLength)
                : minThumb;
        usableTravel = Math.Max(0.0, trackLength - thumbLength);
    }

    /// <summary>
    /// Determines whether <paramref name="localPosition"/> falls inside <paramref name="bar"/>'s inner track
    /// (excluding the symmetrical outer end-cap insets).
    /// </summary>
    /// <param name="bar">
    /// Target vertical or horizontal scrollbar.
    /// </param>
    /// <param name="localPosition">
    /// Main-axis pointer coordinate in scrollbar-local DIPs.
    /// </param>
    /// <returns>
    /// <c>true</c> when inside the inner track; <c>false</c> when inside the outer end-caps.
    /// </returns>
    private bool IsWithinScrollBarInnerTrack(ScrollBar bar, double localPosition)
    {
        ComputeScrollBarTrackMetrics(bar, out double inset, out double trackLength, out _, out _);
        return localPosition >= inset && localPosition <= inset + trackLength;
    }

    /// <summary>
    /// Handles <see cref="UIElement.MouseDown"/> on an embedded <see cref="ScrollBar"/> before
    /// <see cref="ScrollBar"/> executes its own page-step fallback, immediately jumping the thumb to the
    /// clicked empty track position so large datasets jump in one click and seamlessly hand off to native thumb drag.
    /// </summary>
    /// <param name="bar">
    /// Target vertical or horizontal scrollbar.
    /// </param>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    private void HandleScrollBarTrackJump(ScrollBar bar, MouseEventArgs e)
    {
        if (
            !_owner.IsEffectivelyEnabled
            || _owner.Loading
            || e.Button != MouseButton.Left
            || e.Handled
        )
        {
            return;
        }

        Point local = e.GetPosition(bar);
        double localPos = bar.Orientation == Orientation.Vertical ? local.Y : local.X;
        TryJumpScrollBarToLocalPosition(bar, localPos);
    }

    /// <summary>
    /// Immediately moves <paramref name="bar"/>'s <see cref="RangeBase.Value"/> so its thumb centers on
    /// <paramref name="localPosition"/> whenever the click falls outside the current thumb bounds.
    /// </summary>
    /// <param name="bar">
    /// Target vertical or horizontal scrollbar.
    /// </param>
    /// <param name="localPosition">
    /// Click coordinate along the bar's main axis in scrollbar-local DIPs.
    /// </param>
    /// <returns>
    /// <c>true</c> when the click landed on empty track space and updated <see cref="RangeBase.Value"/>;
    /// <c>false</c> when the click landed on the existing thumb or scrolling is unavailable.
    /// </returns>
    internal bool TryJumpScrollBarToLocalPosition(ScrollBar bar, double localPosition)
    {
        if (!bar.IsVisible || !_owner.IsEffectivelyEnabled || _owner.Loading)
        {
            return false;
        }

        double range = bar.Maximum - bar.Minimum;
        if (range <= 0.0)
        {
            return false;
        }

        ComputeScrollBarTrackMetrics(
            bar,
            out double inset,
            out _,
            out double thumbLen,
            out double usable
        );
        double currentRatio = Math.Clamp((bar.Value - bar.Minimum) / range, 0.0, 1.0);
        double thumbStart = inset + usable * currentRatio;

        // Preserve exact grab offset when clicking directly on the thumb itself.
        if (localPosition >= thumbStart && localPosition <= thumbStart + thumbLen)
        {
            return false;
        }

        double targetRatio =
            usable > 0.0
                ? Math.Clamp((localPosition - inset - thumbLen * 0.5) / usable, 0.0, 1.0)
                : 0.0;
        bar.Value = bar.Minimum + targetRatio * range;
        return true;
    }

    /// <summary>
    /// Locates the mounted custom cell element for <paramref name="rowIndex"/> and <paramref name="columnIndex"/>.
    /// </summary>
    /// <param name="rowIndex">
    /// Page row index.
    /// </param>
    /// <param name="columnIndex">
    /// Leaf column index.
    /// </param>
    /// <returns>
    /// Mounted element, or <c>null</c>.
    /// </returns>
    private Element? FindMountedCell(int rowIndex, int columnIndex) =>
        _mountedCellMap.TryGetValue((rowIndex, columnIndex), out Element? element) ? element : null;

    /// <summary>
    /// Locates the mounted expanded detail element for <paramref name="rowIndex"/> in O(1) time.
    /// </summary>
    /// <param name="rowIndex">
    /// Page row index.
    /// </param>
    /// <returns>
    /// Mounted detail element, or <c>null</c>.
    /// </returns>
    private Element? FindMountedExpand(int rowIndex) =>
        _mountedExpandByRow.TryGetValue(rowIndex, out Element? element) ? element : null;
}
