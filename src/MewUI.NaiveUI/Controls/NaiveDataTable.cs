using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Defines a strongly-typed column in a <see cref="NaiveDataTable{TItem}"/> without runtime reflection.
/// </summary>
/// <typeparam name="TItem">
/// Row item type.
/// </typeparam>
public sealed class NaiveTableColumn<TItem>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTableColumn{TItem}"/> class.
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
        Key = key;
        Title = title;
        TextSelector = textSelector ?? throw new ArgumentNullException(nameof(textSelector));
        Width = width;
        SortKeySelector = sortKeySelector;
        Alignment = alignment;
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
    /// Gets the optional fixed column width in DIPs.
    /// </summary>
    public double? Width { get; }

    /// <summary>
    /// Gets the optional sort key selector enabling column sorting.
    /// </summary>
    public Func<TItem, IComparable?>? SortKeySelector { get; }

    /// <summary>
    /// Gets the horizontal text alignment for this column.
    /// </summary>
    public TextAlignment Alignment { get; }

    /// <summary>
    /// Gets a value indicating whether clicking this column's header toggles sorting.
    /// </summary>
    public bool IsSortable => SortKeySelector is not null;
}

/// <summary>
/// NaiveUI data table control supporting AOT-safe typed columns, interactive column sorting, zebra striping, and row selection.
/// </summary>
/// <typeparam name="TItem">
/// Row data model type.
/// </typeparam>
/// <remarks>
/// Mirrors <c>数据展示/数据表格</c> from the Sketch design library with 36/44/45px header rows,
/// subtle header shading, 1px hairline dividers, hover highlights, and semantic selection tinting.
/// </remarks>
public class NaiveDataTable<TItem> : Control
{
    /// <summary>
    /// Column definitions.
    /// </summary>
    private readonly List<NaiveTableColumn<TItem>> _columns = [];

    /// <summary>
    /// Unsorted source items provided by the caller.
    /// </summary>
    private readonly List<TItem> _sourceItems = [];

    /// <summary>
    /// Materialized view of items reflecting the active sort order.
    /// </summary>
    private readonly List<TItem> _displayItems = [];

    /// <summary>
    /// Cached header column hit rectangles in local coordinates.
    /// </summary>
    private readonly List<Rect> _headerRects = [];

    /// <summary>
    /// Reusable column width buffer avoiding per-frame array allocations during rendering.
    /// </summary>
    private double[] _colWidths = [];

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
    /// Backing field for <see cref="ShowVerticalBorders"/>.
    /// </summary>
    private bool _showVerticalBorders;

    /// <summary>
    /// Backing field for <see cref="SelectedIndex"/>.
    /// </summary>
    private int _selectedIndex = -1;

    /// <summary>
    /// Currently hovered data row index, or <c>-1</c>.
    /// </summary>
    private int _hoveredRow = -1;

    /// <summary>
    /// Currently hovered header column index, or <c>-1</c>.
    /// </summary>
    private int _hoveredHeader = -1;

    /// <summary>
    /// Active sort column key, or <c>null</c> when unsorted.
    /// </summary>
    private string? _sortColumnKey;

    /// <summary>
    /// Active sort direction (<c>true</c> for ascending, <c>false</c> for descending).
    /// </summary>
    private bool _sortAscending = true;

    /// <summary>
    /// Occurs when a data row is clicked and selected.
    /// </summary>
    public event Action<TItem, int>? RowSelected;

    /// <summary>
    /// Occurs whenever sorting state changes.
    /// </summary>
    public event Action<string?, bool>? SortChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDataTable{TItem}"/> class.
    /// </summary>
    public NaiveDataTable()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        FontSize = 14.0;
    }

    /// <summary>
    /// Gets the read-only list of configured columns.
    /// </summary>
    public IReadOnlyList<NaiveTableColumn<TItem>> Columns => _columns;

    /// <summary>
    /// Gets the read-only list of currently displayed (potentially sorted) row items.
    /// </summary>
    public IReadOnlyList<TItem> DisplayItems => _displayItems;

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
                InvalidateMeasure();
                InvalidateVisual();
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
            _isStriped = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the outer table border is drawn.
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
    /// Gets or sets a value indicating whether vertical column separator lines are rendered.
    /// </summary>
    public bool ShowVerticalBorders
    {
        get => _showVerticalBorders;
        set
        {
            _showVerticalBorders = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the zero-based index of the selected row in <see cref="DisplayItems"/>, or <c>-1</c>.
    /// </summary>
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int next = value < 0 || value >= _displayItems.Count ? -1 : value;
            if (_selectedIndex != next)
            {
                _selectedIndex = next;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets the active sort column key, or <c>null</c> if unsorted.
    /// </summary>
    public string? SortColumnKey => _sortColumnKey;

    /// <summary>
    /// Gets a value indicating whether the active sort order is ascending.
    /// </summary>
    public bool SortAscending => _sortAscending;

    /// <summary>
    /// Gets or sets placeholder text rendered when <see cref="DisplayItems"/> is empty.
    /// </summary>
    public string EmptyText { get; set; } = "No Data";

    /// <summary>
    /// Adds a typed column definition fluently.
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
        InvalidateMeasure();
        InvalidateVisual();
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
        _sourceItems.Clear();
        _sourceItems.AddRange(items);
        _selectedIndex = -1;
        RebuildDisplayItems();
        InvalidateMeasure();
        InvalidateVisual();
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
    /// Cycles sorting on a sortable column: Unsorted -> Ascending -> Descending -> Unsorted.
    /// </summary>
    /// <param name="columnKey">
    /// Target column key.
    /// </param>
    public void ToggleSort(string columnKey)
    {
        NaiveTableColumn<TItem>? col = _columns.FirstOrDefault(c =>
            string.Equals(c.Key, columnKey, StringComparison.Ordinal)
        );
        if (col is null || !col.IsSortable)
        {
            return;
        }

        if (!string.Equals(_sortColumnKey, columnKey, StringComparison.Ordinal))
        {
            _sortColumnKey = columnKey;
            _sortAscending = true;
        }
        else if (_sortAscending)
        {
            _sortAscending = false;
        }
        else
        {
            _sortColumnKey = null;
            _sortAscending = true;
        }

        RebuildDisplayItems();
        InvalidateVisual();
        SortChanged?.Invoke(_sortColumnKey, _sortAscending);
    }

    /// <summary>
    /// Measures total table height based on header height and row count.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired table size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 640.0 : availableSize.Width;
        double headerH = GetHeaderHeight();
        double rowH = GetRowHeight();
        double bodyH = _displayItems.Count == 0 ? 72.0 : _displayItems.Count * rowH;
        return new Size(width, headerH + bodyH);
    }

    /// <summary>
    /// Renders the table container, sortable header cells, data rows, dividers, and empty state.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _headerRects.Clear();
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        // Outer card fill.
        context.FillRoundedRectangle(rect, radius, radius, palette.CardBackground);

        if (_columns.Count == 0)
        {
            return;
        }

        double[] colWidths = ComputeColumnWidths(rect.Width);
        double headerH = GetHeaderHeight();
        double rowH = GetRowHeight();
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = GetTextRunStyle();
        Rect? clipOpt = context.GetClipBoundsLocal();
        bool useClipCull = clipOpt is { Width: > 0.0, Height: > 0.0 };
        Rect clip = clipOpt ?? default;

        // Header background strip.
        Color headerBg = palette.IsDark
            ? Color.FromArgb(16, 255, 255, 255)
            : palette.ActionBackground;
        context.FillRoundedRectangle(
            new Rect(rect.X, rect.Y, rect.Width, headerH),
            radius,
            radius,
            headerBg
        );

        // Draw header cells.
        double colX = rect.X;
        for (int c = 0; c < _columns.Count; c++)
        {
            NaiveTableColumn<TItem> col = _columns[c];
            double cw = colWidths[c];
            Rect cellRect = new(colX, rect.Y, cw, headerH);
            _headerRects.Add(new Rect(colX - Bounds.X, 0, cw, headerH));

            if (c == _hoveredHeader && col.IsSortable)
            {
                context.FillRectangle(cellRect, palette.HoverBackground);
            }

            double sortReserve = col.IsSortable ? 18.0 : 0.0;
            Rect textRect = new(colX + 12.0, rect.Y, Math.Max(0, cw - 24.0 - sortReserve), headerH);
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
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (col.IsSortable)
            {
                bool active = string.Equals(_sortColumnKey, col.Key, StringComparison.Ordinal);
                NaiveIconKind arrow =
                    active && !_sortAscending ? NaiveIconKind.ChevronDown : NaiveIconKind.ChevronUp;
                Color arrowColor = active ? palette.Primary : palette.Text3;
                Rect arrowRect = new(colX + cw - 22.0, rect.Y + (headerH - 12.0) * 0.5, 12.0, 12.0);
                NaiveIcons.Draw(context, arrow, arrowRect, arrowColor);
            }

            if (_showVerticalBorders && c > 0)
            {
                context.DrawLine(
                    new Point(colX, rect.Y),
                    new Point(colX, rect.Y + rect.Height),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
            }

            colX += cw;
        }

        // Header bottom divider.
        context.DrawLine(
            new Point(rect.X, rect.Y + headerH),
            new Point(rect.X + rect.Width, rect.Y + headerH),
            palette.Divider,
            1.0,
            pixelSnap: true
        );

        // Render empty placeholder or viewport-culled data rows.
        if (_displayItems.Count == 0)
        {
            Rect emptyRect = new(
                rect.X,
                rect.Y + headerH,
                rect.Width,
                Math.Max(40.0, rect.Height - headerH)
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                EmptyText,
                emptyRect,
                palette.Text3,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }
        else
        {
            int firstRow = 0;
            int lastRow = _displayItems.Count - 1;
            if (useClipCull)
            {
                double bodyTop = rect.Y + headerH;
                firstRow = Math.Max(0, (int)Math.Floor((clip.Y - bodyTop) / rowH));
                lastRow = Math.Min(
                    _displayItems.Count - 1,
                    (int)Math.Floor((clip.Bottom - bodyTop) / rowH)
                );
            }

            Color selectedFill = palette.IsDark
                ? palette.Primary.WithAlpha(34)
                : palette.Primary.WithAlpha(22);
            Color stripeFill = palette.IsDark
                ? Color.FromArgb(10, 255, 255, 255)
                : palette.ActionBackground;

            for (int r = firstRow; r <= lastRow; r++)
            {
                double rowY = rect.Y + headerH + r * rowH;
                Rect rowRect = new(rect.X, rowY, rect.Width, rowH);

                if (r == _selectedIndex)
                {
                    context.FillRectangle(rowRect, selectedFill);
                }
                else if (r == _hoveredRow)
                {
                    context.FillRectangle(rowRect, palette.HoverBackground);
                }
                else if (_isStriped && r % 2 == 1)
                {
                    context.FillRectangle(rowRect, stripeFill);
                }

                TItem item = _displayItems[r];
                double cellX = rect.X;
                for (int c = 0; c < _columns.Count; c++)
                {
                    NaiveTableColumn<TItem> col = _columns[c];
                    double cw = colWidths[c];
                    string text = col.TextSelector(item) ?? string.Empty;
                    Rect textRect = new(cellX + 12.0, rowY, Math.Max(0, cw - 24.0), rowH);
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
                        trimming: TextTrimming.CharacterEllipsis,
                        owner: this,
                        transient: true
                    );
                    cellX += cw;
                }

                if (r < _displayItems.Count - 1)
                {
                    context.DrawLine(
                        new Point(rect.X, rowY + rowH),
                        new Point(rect.X + rect.Width, rowY + rowH),
                        palette.Divider,
                        1.0,
                        pixelSnap: true
                    );
                }
            }
        }

        if (_isBordered)
        {
            Color borderColor = palette.IsDark ? palette.Border : palette.Divider;
            context.DrawRoundedRectangle(rect, radius, radius, borderColor, 1.0, strokeInset: true);
        }
    }

    /// <summary>
    /// Updates hovered header column and data row highlights as the pointer moves over the table.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        double headerH = GetHeaderHeight();

        int nextHeader = -1;
        int nextRow = -1;

        if (pos.Y <= headerH)
        {
            for (int i = 0; i < _headerRects.Count; i++)
            {
                if (_headerRects[i].Contains(pos))
                {
                    nextHeader = i;
                    break;
                }
            }
        }
        else if (_displayItems.Count > 0)
        {
            int idx = (int)((pos.Y - headerH) / GetRowHeight());
            if (idx >= 0 && idx < _displayItems.Count)
            {
                nextRow = idx;
            }
        }

        if (nextHeader != _hoveredHeader || nextRow != _hoveredRow)
        {
            _hoveredHeader = nextHeader;
            _hoveredRow = nextRow;
            bool hand = (nextHeader >= 0 && _columns[nextHeader].IsSortable) || nextRow >= 0;
            CursorType? nextCursor = hand ? CursorType.Hand : null;
            if (Cursor != nextCursor)
            {
                Cursor = nextCursor;
            }

            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears header and row hover highlights when the pointer leaves the table.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredHeader != -1 || _hoveredRow != -1)
        {
            _hoveredHeader = -1;
            _hoveredRow = -1;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles sortable column header clicks and data row selection clicks.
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

        Point pos = e.GetPosition(this);
        double headerH = GetHeaderHeight();

        if (pos.Y <= headerH)
        {
            for (int i = 0; i < _headerRects.Count; i++)
            {
                if (_headerRects[i].Contains(pos) && _columns[i].IsSortable)
                {
                    e.Handled = true;
                    ToggleSort(_columns[i].Key);
                    return;
                }
            }

            return;
        }

        int rowIdx = (int)((pos.Y - headerH) / GetRowHeight());
        if (rowIdx >= 0 && rowIdx < _displayItems.Count)
        {
            e.Handled = true;
            _selectedIndex = rowIdx;
            InvalidateVisual();
            RowSelected?.Invoke(_displayItems[rowIdx], rowIdx);
        }
    }

    /// <summary>
    /// Resolves Sketch-calibrated header height for the active <see cref="TableSize"/>.
    /// </summary>
    /// <returns>
    /// Header height in DIPs.
    /// </returns>
    private double GetHeaderHeight() =>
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
    /// Row height in DIPs.
    /// </returns>
    private double GetRowHeight() =>
        _tableSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 36.0,
            NaiveSize.Large => 48.0,
            _ => 42.0,
        };

    /// <summary>
    /// Computes pixel widths across fixed-width and auto-expanding columns.
    /// </summary>
    /// <param name="totalWidth">
    /// Available table width in DIPs.
    /// </param>
    /// <returns>
    /// Array of column widths matching <see cref="_columns"/>.
    /// </returns>
    private double[] ComputeColumnWidths(double totalWidth)
    {
        if (_colWidths.Length != _columns.Count)
        {
            _colWidths = new double[_columns.Count];
        }

        double[] widths = _colWidths;
        double fixedSum = 0;
        int flexCount = 0;

        for (int i = 0; i < _columns.Count; i++)
        {
            if (_columns[i].Width.HasValue)
            {
                widths[i] = _columns[i].Width!.Value;
                fixedSum += widths[i];
            }
            else
            {
                flexCount++;
            }
        }

        double flexWidth = flexCount > 0 ? Math.Max(60.0, (totalWidth - fixedSum) / flexCount) : 0;
        for (int i = 0; i < _columns.Count; i++)
        {
            if (!_columns[i].Width.HasValue)
            {
                widths[i] = flexWidth;
            }
        }

        return widths;
    }

    /// <summary>
    /// Rebuilds <see cref="_displayItems"/> from <see cref="_sourceItems"/> applying the current sort column and direction.
    /// </summary>
    private void RebuildDisplayItems()
    {
        _displayItems.Clear();
        _displayItems.AddRange(_sourceItems);

        if (string.IsNullOrEmpty(_sortColumnKey))
        {
            return;
        }

        NaiveTableColumn<TItem>? sortCol = _columns.FirstOrDefault(c =>
            string.Equals(c.Key, _sortColumnKey, StringComparison.Ordinal)
        );
        if (sortCol?.SortKeySelector is null)
        {
            return;
        }

        Func<TItem, IComparable?> selector = sortCol.SortKeySelector;
        _displayItems.Sort(
            (a, b) =>
            {
                IComparable? ka = selector(a);
                IComparable? kb = selector(b);
                int cmp =
                    ka is null && kb is null ? 0
                    : ka is null ? -1
                    : kb is null ? 1
                    : ka.CompareTo(kb);
                return _sortAscending ? cmp : -cmp;
            }
        );
    }
}
