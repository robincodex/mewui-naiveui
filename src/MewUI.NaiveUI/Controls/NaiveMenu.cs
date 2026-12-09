using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a navigable entry or submenu group inside <see cref="NaiveMenu"/>.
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
    public NaiveMenuOption(
        string key,
        string label,
        NaiveIconKind icon = NaiveIconKind.None,
        bool disabled = false,
        IReadOnlyList<NaiveMenuOption>? children = null
    )
    {
        Key = key;
        Label = label;
        Icon = icon;
        Disabled = disabled;
        Children = children ?? [];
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
    /// Gets nested submenu options if this entry acts as a group.
    /// </summary>
    public IReadOnlyList<NaiveMenuOption> Children { get; }

    /// <summary>
    /// Gets a value indicating whether this entry contains nested submenu children.
    /// </summary>
    public bool HasChildren => Children.Count > 0;
}

/// <summary>
/// NaiveUI vertical navigation menu supporting hierarchical submenus, icons, soft primary active pills, and collapsed rail mode.
/// </summary>
/// <remarks>
/// Mirrors <c>导航组件/菜单</c> and <c>导航组件/侧边导航</c> from the Sketch design library with 42px row height,
/// 3px active item radius, and soft emerald selection highlight.
/// </remarks>
public class NaiveMenu : Control
{
    /// <summary>
    /// Standard NaiveUI menu row height in DIPs from Sketch (<c>42px</c>).
    /// </summary>
    private const double RowHeight = 42.0;

    /// <summary>
    /// Vertical gap between menu rows in DIPs.
    /// </summary>
    private const double RowGap = 4.0;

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
    /// Currently visible flattened rows recalculated during layout/render.
    /// </summary>
    private readonly List<FlattenedRow> _rows = [];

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
    /// Occurs when a leaf menu item is selected.
    /// </summary>
    public event Action<NaiveMenuOption>? Selected;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMenu"/> class.
    /// </summary>
    public NaiveMenu()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        FontSize = 14.0;
        Padding = new Thickness(8, 8, 8, 8);
    }

    /// <summary>
    /// Gets the read-only list of root menu options.
    /// </summary>
    public IReadOnlyList<NaiveMenuOption> Options => _options;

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
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the menu collapses to a compact 64px icon-only rail.
    /// </summary>
    public bool IsCollapsed
    {
        get => _isCollapsed;
        set
        {
            if (_isCollapsed != value)
            {
                _isCollapsed = value;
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
        _options.Clear();
        _options.AddRange(options);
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
        InvalidateVisual();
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
        _expandedKeys.Add(key);
        InvalidateVisual();
        return this;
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
    /// Toggles expansion of a submenu group by key.
    /// </summary>
    /// <param name="key">
    /// Submenu key to toggle.
    /// </param>
    public void ToggleExpanded(string key)
    {
        if (!_expandedKeys.Add(key))
        {
            _expandedKeys.Remove(key);
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Measures total height and collapsed/expanded width of the menu.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired menu size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        int visibleCount = CountVisibleRows(_options);
        double width =
            _isCollapsed ? 64.0
            : double.IsInfinity(availableSize.Width) ? 224.0
            : availableSize.Width;
        double height =
            Padding.Top
            + Padding.Bottom
            + visibleCount * RowHeight
            + Math.Max(0, visibleCount - 1) * RowGap;
        return new Size(width, height);
    }

    /// <summary>
    /// Renders flattened visible menu items, active highlight pills, icons, labels, and submenu chevrons.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _rows.Clear();
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double rowWidth = Math.Max(0, Bounds.Width - Padding.Left - Padding.Right);
        double cursorY = Padding.Top;

        BuildFlattenedRows(_options, 0, rowWidth, ref cursorY);

        for (int i = 0; i < _rows.Count; i++)
        {
            FlattenedRow row = _rows[i];
            NaiveMenuOption opt = row.Option;
            bool selected =
                !opt.HasChildren && string.Equals(_selectedKey, opt.Key, StringComparison.Ordinal);
            bool hasSelectedDescendant = opt.HasChildren && ContainsKey(opt.Children, _selectedKey);
            bool hovered = i == _hoveredRow && !opt.Disabled && IsEffectivelyEnabled;

            Rect drawRect = new(
                Bounds.X + row.LocalRect.X,
                Bounds.Y + row.LocalRect.Y,
                row.LocalRect.Width,
                row.LocalRect.Height
            );

            if (selected)
            {
                Color activeFill = palette.IsDark
                    ? palette.Primary.WithAlpha(38)
                    : palette.Primary.WithAlpha(26);
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, activeFill);
            }
            else if (hovered)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
            }

            Color fg =
                opt.Disabled || !IsEffectivelyEnabled ? palette.TextDisabled
                : selected || hasSelectedDescendant ? palette.Primary
                : palette.Text2;

            if (_isCollapsed)
            {
                NaiveIconKind icon = opt.Icon != NaiveIconKind.None ? opt.Icon : NaiveIconKind.Info;
                Rect iconRect = new(
                    drawRect.X + (drawRect.Width - 18.0) * 0.5,
                    drawRect.Y + (drawRect.Height - 18.0) * 0.5,
                    18.0,
                    18.0
                );
                NaiveIcons.Draw(context, icon, iconRect, fg);
                continue;
            }

            double contentX = drawRect.X + 14.0 + row.Depth * 20.0;
            if (opt.Icon != NaiveIconKind.None)
            {
                Rect iconRect = new(
                    contentX,
                    drawRect.Y + (drawRect.Height - 16.0) * 0.5,
                    16.0,
                    16.0
                );
                NaiveIcons.Draw(context, opt.Icon, iconRect, fg);
                contentX += 24.0;
            }

            double rightReserve = opt.HasChildren ? 28.0 : 12.0;
            Rect textRect = new(
                contentX,
                drawRect.Y,
                Math.Max(0, drawRect.X + drawRect.Width - contentX - rightReserve),
                drawRect.Height
            );

            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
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
            Cursor = hit >= 0 && !_rows[hit].Option.Disabled ? CursorType.Hand : null;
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
    /// Toggles submenu expansion or selects a leaf item on click.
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
        if (hit < 0 || _rows[hit].Option.Disabled)
        {
            return;
        }

        e.Handled = true;
        NaiveMenuOption opt = _rows[hit].Option;
        if (opt.HasChildren)
        {
            ToggleExpanded(opt.Key);
            return;
        }

        _selectedKey = opt.Key;
        InvalidateVisual();
        Selected?.Invoke(opt);
    }

    /// <summary>
    /// Counts currently visible menu rows considering expanded submenus and collapsed rail mode.
    /// </summary>
    /// <param name="options">
    /// Option collection to inspect.
    /// </param>
    /// <returns>
    /// Total visible row count.
    /// </returns>
    private int CountVisibleRows(IReadOnlyList<NaiveMenuOption> options)
    {
        int count = 0;
        foreach (NaiveMenuOption opt in options)
        {
            count++;
            if (!_isCollapsed && opt.HasChildren && _expandedKeys.Contains(opt.Key))
            {
                count += CountVisibleRows(opt.Children);
            }
        }

        return count;
    }

    /// <summary>
    /// Populates <see cref="_rows"/> recursively with local layout rectangles.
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
            _rows.Add(
                new FlattenedRow(opt, depth, new Rect(Padding.Left, cursorY, rowWidth, RowHeight))
            );
            cursorY += RowHeight + RowGap;

            if (!_isCollapsed && opt.HasChildren && _expandedKeys.Contains(opt.Key))
            {
                BuildFlattenedRows(opt.Children, depth + 1, rowWidth, ref cursorY);
            }
        }
    }

    /// <summary>
    /// Checks recursively whether any descendant option matches <paramref name="key"/>.
    /// </summary>
    /// <param name="options">
    /// Descendant options to inspect.
    /// </param>
    /// <param name="key">
    /// Selected key to look for.
    /// </param>
    /// <returns>
    /// <c>true</c> if a descendant matches <paramref name="key"/>.
    /// </returns>
    private static bool ContainsKey(IReadOnlyList<NaiveMenuOption> options, string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return false;
        }

        foreach (NaiveMenuOption opt in options)
        {
            if (string.Equals(opt.Key, key, StringComparison.Ordinal))
            {
                return true;
            }

            if (opt.HasChildren && ContainsKey(opt.Children, key))
            {
                return true;
            }
        }

        return false;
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
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].LocalRect.Contains(localPos))
            {
                return i;
            }
        }

        return -1;
    }
}
