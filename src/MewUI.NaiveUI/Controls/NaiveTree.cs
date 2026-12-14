using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a hierarchical node displayed inside <see cref="NaiveTree"/>.
/// </summary>
public sealed class NaiveTreeNode
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTreeNode"/> class.
    /// </summary>
    /// <param name="key">
    /// Unique node key.
    /// </param>
    /// <param name="label">
    /// Node display label.
    /// </param>
    /// <param name="children">
    /// Optional child nodes.
    /// </param>
    /// <param name="icon">
    /// Optional leading vector icon.
    /// </param>
    /// <param name="disabled">
    /// Whether this node rejects selection and checking.
    /// </param>
    public NaiveTreeNode(
        string key,
        string label,
        IEnumerable<NaiveTreeNode>? children = null,
        NaiveIconKind icon = NaiveIconKind.None,
        bool disabled = false
    )
    {
        Key = key;
        Label = label;
        Icon = icon;
        Disabled = disabled;
        Children = children is not null ? [.. children] : [];
    }

    /// <summary>
    /// Gets the unique identifier for this node.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets or sets the display text of this node.
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Gets or sets an optional leading vector icon.
    /// </summary>
    public NaiveIconKind Icon { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the node is disabled.
    /// </summary>
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets the mutable list of child nodes.
    /// </summary>
    public List<NaiveTreeNode> Children { get; }

    /// <summary>
    /// Gets a value indicating whether this node has nested children.
    /// </summary>
    public bool HasChildren => Children.Count > 0;
}

/// <summary>
/// NaiveUI hierarchical tree view supporting expand/collapse chevrons, selection highlights, and optional cascading checkboxes.
/// </summary>
/// <remarks>
/// Mirrors <c>数据展示/树</c> from the Sketch design library with crisp 28px rows, subtle selection tints,
/// and emerald checked boxes.
/// </remarks>
public class NaiveTree : Control
{
    /// <summary>
    /// Standard tree node row height in DIPs.
    /// </summary>
    private const double RowHeight = 28.0;

    /// <summary>
    /// Horizontal indentation per nesting depth in DIPs.
    /// </summary>
    private const double IndentStep = 20.0;

    /// <summary>
    /// Flattened visible node row geometry cached for rendering and hit testing.
    /// </summary>
    /// <param name="Node">
    /// Tree node instance.
    /// </param>
    /// <param name="Depth">
    /// Zero-based tree nesting depth.
    /// </param>
    /// <param name="RowRect">
    /// Full local row hit rectangle.
    /// </param>
    /// <param name="ChevronRect">
    /// Local hit rectangle for the expand/collapse chevron.
    /// </param>
    /// <param name="CheckboxRect">
    /// Local hit rectangle for the optional checkbox.
    /// </param>
    private readonly record struct FlattenedNode(
        NaiveTreeNode Node,
        int Depth,
        Rect RowRect,
        Rect ChevronRect,
        Rect CheckboxRect
    );

    /// <summary>
    /// Root-level tree nodes.
    /// </summary>
    private readonly List<NaiveTreeNode> _nodes = [];

    /// <summary>
    /// Keys of currently expanded parent nodes.
    /// </summary>
    private readonly HashSet<string> _expandedKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Keys of currently checked nodes when <see cref="IsCheckable"/> is enabled.
    /// </summary>
    private readonly HashSet<string> _checkedKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Flattened visible rows cached across frames and rebuilt only when tree structure or width changes.
    /// </summary>
    private readonly List<FlattenedNode> _rows = [];

    /// <summary>
    /// Indicates whether <see cref="_rows"/> must be rebuilt before rendering or hit testing.
    /// </summary>
    private bool _rowsDirty = true;

    /// <summary>
    /// Last width used to populate <see cref="_rows"/>.
    /// </summary>
    private double _rowsBuiltWidth = -1.0;

    /// <summary>
    /// Last <see cref="IsCheckable"/> value used to populate <see cref="_rows"/>.
    /// </summary>
    private bool _rowsBuiltCheckable;

    /// <summary>
    /// Hovered row index, or <c>-1</c>.
    /// </summary>
    private int _hoveredRow = -1;

    /// <summary>
    /// Backing field for <see cref="SelectedKey"/>.
    /// </summary>
    private string? _selectedKey;

    /// <summary>
    /// Backing field for <see cref="IsCheckable"/>.
    /// </summary>
    private bool _isCheckable;

    /// <summary>
    /// Occurs when a node is selected.
    /// </summary>
    public event Action<NaiveTreeNode>? NodeSelected;

    /// <summary>
    /// Occurs when the set of checked node keys changes.
    /// </summary>
    public event Action<IReadOnlyCollection<string>>? CheckedKeysChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTree"/> class.
    /// </summary>
    public NaiveTree()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        FontSize = 14.0;
    }

    /// <summary>
    /// Gets the read-only list of root nodes.
    /// </summary>
    public IReadOnlyList<NaiveTreeNode> Nodes => _nodes;

    /// <summary>
    /// Gets the read-only set of currently checked node keys.
    /// </summary>
    public IReadOnlyCollection<string> CheckedKeys => _checkedKeys;

    /// <summary>
    /// Gets or sets the currently selected node key.
    /// </summary>
    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (!string.Equals(_selectedKey, value, StringComparison.Ordinal))
            {
                _selectedKey = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether checkboxes appear beside every node.
    /// </summary>
    public bool IsCheckable
    {
        get => _isCheckable;
        set
        {
            if (_isCheckable != value)
            {
                _isCheckable = value;
                _rowsDirty = true;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Replaces root tree nodes fluently.
    /// </summary>
    /// <param name="nodes">
    /// Root nodes.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTree"/> instance.
    /// </returns>
    public NaiveTree SetNodes(IEnumerable<NaiveTreeNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        List<NaiveTreeNode> nextNodes = [.. nodes];
        _nodes.Clear();
        _nodes.AddRange(nextNodes);
        _rowsDirty = true;
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsCheckable"/> fluently.
    /// </summary>
    /// <param name="checkable">
    /// Whether checkboxes are displayed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTree"/> instance.
    /// </returns>
    public NaiveTree Checkable(bool checkable = true)
    {
        IsCheckable = checkable;
        return this;
    }

    /// <summary>
    /// Expands all parent nodes recursively.
    /// </summary>
    /// <returns>
    /// The current <see cref="NaiveTree"/> instance.
    /// </returns>
    public NaiveTree ExpandAll()
    {
        CollectParentKeys(_nodes, _expandedKeys);
        _rowsDirty = true;
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Collapses all parent nodes.
    /// </summary>
    /// <returns>
    /// The current <see cref="NaiveTree"/> instance.
    /// </returns>
    public NaiveTree CollapseAll()
    {
        _expandedKeys.Clear();
        _rowsDirty = true;
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Checks whether a node key is currently expanded.
    /// </summary>
    /// <param name="key">
    /// Node key.
    /// </param>
    /// <returns>
    /// <c>true</c> if expanded; otherwise <c>false</c>.
    /// </returns>
    public bool IsExpanded(string key) => _expandedKeys.Contains(key);

    /// <summary>
    /// Toggles the expanded state of a parent node.
    /// </summary>
    /// <param name="key">
    /// Parent node key.
    /// </param>
    public void ToggleExpanded(string key)
    {
        if (!_expandedKeys.Add(key))
        {
            _expandedKeys.Remove(key);
        }

        _rowsDirty = true;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Toggles the checked state of <paramref name="node"/> and cascades to all non-disabled descendants.
    /// </summary>
    /// <param name="node">
    /// Node to toggle.
    /// </param>
    public void ToggleChecked(NaiveTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.Disabled)
        {
            return;
        }

        bool targetChecked = !_checkedKeys.Contains(node.Key);
        SetCheckedRecursive(node, targetChecked);
        InvalidateVisual();
        CheckedKeysChanged?.Invoke(_checkedKeys);
    }

    /// <summary>
    /// Measures total tree height across all currently expanded visible rows.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired tree size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        int visibleCount = CountVisible(_nodes);
        double width = double.IsInfinity(availableSize.Width) ? 280.0 : availableSize.Width;
        return new Size(width, Math.Max(RowHeight, visibleCount * RowHeight));
    }

    /// <summary>
    /// Renders all visible tree rows, chevrons, optional checkboxes, icons, and labels.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        EnsureRows(Bounds.Width);
        if (_rows.Count == 0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = GetTextRunStyle();
        Color activeBg = palette.IsDark
            ? palette.Primary.WithAlpha(36)
            : palette.Primary.WithAlpha(24);
        bool effectivelyEnabled = IsEffectivelyEnabled;

        // O(1) viewport culling for fixed-height tree rows inside ScrollViewer.
        int firstRow = 0;
        int lastRow = _rows.Count - 1;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
        {
            firstRow = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / RowHeight));
            lastRow = Math.Min(
                _rows.Count - 1,
                (int)Math.Floor((clip.Bottom - Bounds.Y) / RowHeight)
            );
        }

        for (int i = firstRow; i <= lastRow; i++)
        {
            FlattenedNode row = _rows[i];
            NaiveTreeNode node = row.Node;
            bool selected = string.Equals(_selectedKey, node.Key, StringComparison.Ordinal);
            bool hovered = i == _hoveredRow && !node.Disabled && effectivelyEnabled;

            Rect drawRow = new(
                Bounds.X + row.RowRect.X,
                Bounds.Y + row.RowRect.Y,
                row.RowRect.Width,
                row.RowRect.Height
            );

            if (selected)
            {
                context.FillRoundedRectangle(drawRow, 3.0, 3.0, activeBg);
            }
            else if (hovered)
            {
                context.FillRoundedRectangle(drawRow, 3.0, 3.0, palette.HoverBackground);
            }

            // Expand/collapse chevron for parent nodes.
            if (node.HasChildren)
            {
                Rect chevronDraw = new(
                    Bounds.X + row.ChevronRect.X + 3.0,
                    Bounds.Y + row.ChevronRect.Y + 3.0,
                    row.ChevronRect.Width - 6.0,
                    row.ChevronRect.Height - 6.0
                );
                NaiveIconKind arrow = IsExpanded(node.Key)
                    ? NaiveIconKind.ChevronDown
                    : NaiveIconKind.ChevronRight;
                NaiveIcons.Draw(context, arrow, chevronDraw, palette.Text3);
            }

            double contentX = Bounds.X + row.Depth * IndentStep + 24.0;

            // Optional checkbox.
            if (_isCheckable)
            {
                Rect boxRect = new(
                    Bounds.X + row.CheckboxRect.X,
                    Bounds.Y + row.CheckboxRect.Y,
                    row.CheckboxRect.Width,
                    row.CheckboxRect.Height
                );
                bool isChecked = _checkedKeys.Contains(node.Key);
                if (isChecked)
                {
                    context.FillRoundedRectangle(boxRect, 2.0, 2.0, palette.Primary);
                    Rect checkIcon = new(
                        boxRect.X + 2.0,
                        boxRect.Y + 2.0,
                        boxRect.Width - 4.0,
                        boxRect.Height - 4.0
                    );
                    NaiveIcons.Draw(context, NaiveIconKind.Check, checkIcon, palette.PrimaryText);
                }
                else
                {
                    context.FillRoundedRectangle(boxRect, 2.0, 2.0, palette.InputBackground);
                    context.DrawRoundedRectangle(
                        boxRect,
                        2.0,
                        2.0,
                        palette.Border,
                        1.0,
                        strokeInset: true
                    );
                }

                contentX += 22.0;
            }

            // Optional node icon.
            Color fg =
                node.Disabled ? palette.TextDisabled
                : selected ? palette.Primary
                : palette.Text2;

            if (node.Icon != NaiveIconKind.None)
            {
                Rect iconRect = new(contentX, drawRow.Y + (RowHeight - 15.0) * 0.5, 15.0, 15.0);
                NaiveIcons.Draw(context, node.Icon, iconRect, fg);
                contentX += 20.0;
            }

            Rect textRect = new(
                contentX,
                drawRow.Y,
                Math.Max(0, drawRow.X + drawRow.Width - contentX - 8.0),
                RowHeight
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                node.Label,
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
        }
    }

    /// <summary>
    /// Updates hovered row feedback on pointer movement.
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
            CursorType? nextCursor = hit >= 0 && !_rows[hit].Node.Disabled ? CursorType.Hand : null;
            if (Cursor != nextCursor)
            {
                Cursor = nextCursor;
            }

            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover highlight when the pointer leaves the tree.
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
    /// Handles chevron expand/collapse, checkbox toggles, and node selection clicks.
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
        int hit = HitTestRow(pos);
        if (hit < 0)
        {
            return;
        }

        FlattenedNode row = _rows[hit];
        if (row.Node.HasChildren && row.ChevronRect.Contains(pos))
        {
            e.Handled = true;
            ToggleExpanded(row.Node.Key);
            return;
        }

        if (row.Node.Disabled)
        {
            return;
        }

        if (_isCheckable && row.CheckboxRect.Contains(pos))
        {
            e.Handled = true;
            ToggleChecked(row.Node);
            return;
        }

        e.Handled = true;
        _selectedKey = row.Node.Key;
        InvalidateVisual();
        NodeSelected?.Invoke(row.Node);
    }

    /// <summary>
    /// Counts visible tree nodes recursively.
    /// </summary>
    /// <param name="nodes">
    /// Sibling nodes at the current level.
    /// </param>
    /// <returns>
    /// Total visible node count.
    /// </returns>
    private int CountVisible(IReadOnlyList<NaiveTreeNode> nodes)
    {
        int count = 0;
        foreach (NaiveTreeNode node in nodes)
        {
            count++;
            if (node.HasChildren && _expandedKeys.Contains(node.Key))
            {
                count += CountVisible(node.Children);
            }
        }

        return count;
    }

    /// <summary>
    /// Builds flattened row hit rectangles recursively for currently visible nodes.
    /// </summary>
    /// <param name="nodes">
    /// Current level nodes.
    /// </param>
    /// <param name="depth">
    /// Indentation depth.
    /// </param>
    /// <param name="width">
    /// Available tree width.
    /// </param>
    /// <param name="cursorY">
    /// Running Y coordinate.
    /// </param>
    private void BuildRows(
        IReadOnlyList<NaiveTreeNode> nodes,
        int depth,
        double width,
        ref double cursorY
    )
    {
        foreach (NaiveTreeNode node in nodes)
        {
            double indent = depth * IndentStep + 4.0;
            Rect rowRect = new(0, cursorY, width, RowHeight);
            Rect chevronRect = new(indent, cursorY + (RowHeight - 18.0) * 0.5, 18.0, 18.0);
            Rect checkboxRect = _isCheckable
                ? new Rect(indent + 20.0, cursorY + (RowHeight - 16.0) * 0.5, 16.0, 16.0)
                : default;

            _rows.Add(new FlattenedNode(node, depth, rowRect, chevronRect, checkboxRect));
            cursorY += RowHeight;

            if (node.HasChildren && _expandedKeys.Contains(node.Key))
            {
                BuildRows(node.Children, depth + 1, width, ref cursorY);
            }
        }
    }

    /// <summary>
    /// Collects all parent node keys recursively for <see cref="ExpandAll"/>.
    /// </summary>
    /// <param name="nodes">
    /// Nodes to scan.
    /// </param>
    /// <param name="target">
    /// Destination key set.
    /// </param>
    private static void CollectParentKeys(
        IReadOnlyList<NaiveTreeNode> nodes,
        HashSet<string> target
    )
    {
        foreach (NaiveTreeNode node in nodes)
        {
            if (node.HasChildren)
            {
                target.Add(node.Key);
                CollectParentKeys(node.Children, target);
            }
        }
    }

    /// <summary>
    /// Applies a checked state recursively to a node and its enabled descendants.
    /// </summary>
    /// <param name="node">
    /// Target subtree root.
    /// </param>
    /// <param name="isChecked">
    /// Desired checked state.
    /// </param>
    private void SetCheckedRecursive(NaiveTreeNode node, bool isChecked)
    {
        if (node.Disabled)
        {
            return;
        }

        if (isChecked)
        {
            _checkedKeys.Add(node.Key);
        }
        else
        {
            _checkedKeys.Remove(node.Key);
        }

        foreach (NaiveTreeNode child in node.Children)
        {
            SetCheckedRecursive(child, isChecked);
        }
    }

    /// <summary>
    /// Rebuilds the cached flattened <see cref="_rows"/> list only when structure, width, or checkable state changed.
    /// </summary>
    /// <param name="width">
    /// Current tree width in DIPs.
    /// </param>
    private void EnsureRows(double width)
    {
        if (
            !_rowsDirty
            && Math.Abs(_rowsBuiltWidth - width) <= 0.01
            && _rowsBuiltCheckable == _isCheckable
        )
        {
            return;
        }

        _rows.Clear();
        double cursorY = 0.0;
        BuildRows(_nodes, 0, width, ref cursorY);
        _rowsBuiltWidth = width;
        _rowsBuiltCheckable = _isCheckable;
        _rowsDirty = false;
    }

    /// <summary>
    /// Finds the visible row index containing <paramref name="localPos"/> in O(1) time, or <c>-1</c>.
    /// </summary>
    /// <param name="localPos">
    /// Local pointer position.
    /// </param>
    /// <returns>
    /// Matching row index or <c>-1</c>.
    /// </returns>
    private int HitTestRow(Point localPos)
    {
        EnsureRows(Bounds.Width);
        if (localPos.Y < 0.0 || _rows.Count == 0)
        {
            return -1;
        }

        int idx = (int)(localPos.Y / RowHeight);
        if (idx >= 0 && idx < _rows.Count && _rows[idx].RowRect.Contains(localPos))
        {
            return idx;
        }

        return -1;
    }
}
