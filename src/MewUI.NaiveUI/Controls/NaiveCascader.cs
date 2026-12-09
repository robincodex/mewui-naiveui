using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a node option inside a hierarchical <see cref="NaiveCascader"/> menu.
/// </summary>
public sealed class NaiveCascaderOption
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascaderOption"/> class.
    /// </summary>
    /// <param name="value">
    /// Logical option value.
    /// </param>
    /// <param name="label">
    /// Display text.
    /// </param>
    /// <param name="children">
    /// Optional child options for the next cascade column.
    /// </param>
    /// <param name="disabled">
    /// Whether this option rejects selection.
    /// </param>
    public NaiveCascaderOption(
        string value,
        string label,
        IReadOnlyList<NaiveCascaderOption>? children = null,
        bool disabled = false
    )
    {
        Value = value;
        Label = label;
        Children = children ?? [];
        Disabled = disabled;
    }

    /// <summary>
    /// Gets the logical value of this node.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets the display label of this node.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// Gets child options rendered in the adjacent cascade column.
    /// </summary>
    public IReadOnlyList<NaiveCascaderOption> Children { get; }

    /// <summary>
    /// Gets a value indicating whether this option is disabled.
    /// </summary>
    public bool Disabled { get; }

    /// <summary>
    /// Gets a value indicating whether this option has nested children.
    /// </summary>
    public bool HasChildren => Children.Count > 0;
}

/// <summary>
/// Multi-column cascading option panel hosted inside <see cref="NaiveCascader"/>'s anchored overlay.
/// </summary>
internal sealed class NaiveCascaderPanel : UserControl
{
    /// <summary>
    /// Root option list.
    /// </summary>
    private readonly IReadOnlyList<NaiveCascaderOption> _rootOptions;

    /// <summary>
    /// Currently expanded path across visible columns.
    /// </summary>
    private readonly List<NaiveCascaderOption> _activePath = [];

    /// <summary>
    /// Callback invoked when a leaf option is selected.
    /// </summary>
    private readonly Action<IReadOnlyList<NaiveCascaderOption>> _onPicked;

    /// <summary>
    /// Horizontal stack hosting dynamic cascade columns separated by vertical dividers.
    /// </summary>
    private readonly StackPanel _columnsStack;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascaderPanel"/> class.
    /// </summary>
    /// <param name="rootOptions">
    /// Root cascade options.
    /// </param>
    /// <param name="initialPath">
    /// Previously selected option path to pre-expand.
    /// </param>
    /// <param name="onPicked">
    /// Leaf selection callback.
    /// </param>
    internal NaiveCascaderPanel(
        IReadOnlyList<NaiveCascaderOption> rootOptions,
        IReadOnlyList<NaiveCascaderOption> initialPath,
        Action<IReadOnlyList<NaiveCascaderOption>> onPicked
    )
    {
        _rootOptions = rootOptions;
        _onPicked = onPicked;
        _activePath.AddRange(initialPath);

        _columnsStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
        Content = _columnsStack;
        RebuildColumns();
    }

    /// <summary>
    /// Reconstructs all active cascade columns matching <see cref="_activePath"/>.
    /// </summary>
    private void RebuildColumns()
    {
        _columnsStack.Clear();

        IReadOnlyList<NaiveCascaderOption> currentOptions = _rootOptions;
        int depth = 0;

        while (currentOptions.Count > 0)
        {
            if (depth > 0)
            {
                _columnsStack.Add(new NaiveDivider().Vertical());
            }

            NaiveCascaderOption? selectedAtDepth =
                depth < _activePath.Count ? _activePath[depth] : null;
            int capturedDepth = depth;

            StackPanel colStack = new()
            {
                Orientation = Orientation.Vertical,
                Spacing = 2.0,
                Padding = new Thickness(4),
            };

            foreach (NaiveCascaderOption option in currentOptions)
            {
                bool active =
                    selectedAtDepth is not null
                    && string.Equals(selectedAtDepth.Value, option.Value, StringComparison.Ordinal);

                NaiveButton rowBtn = new NaiveButton(option.Label)
                    .Size(NaiveSize.Small)
                    .Secondary(active)
                    .Quaternary(!active)
                    .Type(active ? NaiveButtonType.Primary : NaiveButtonType.Default);
                rowBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
                rowBtn.IsEnabled = !option.Disabled;
                if (option.HasChildren)
                {
                    rowBtn.Icon = NaiveIconKind.ChevronRight;
                }

                rowBtn.Click += () => HandleOptionClick(capturedDepth, option);
                colStack.Add(rowBtn);
            }

            ScrollViewer colScroll = new()
            {
                Width = 156.0,
                Height = 200.0,
                VerticalScroll = ScrollMode.Auto,
                HorizontalScroll = ScrollMode.Disabled,
                Content = colStack,
            };
            _columnsStack.Add(colScroll);

            if (selectedAtDepth is not null && selectedAtDepth.HasChildren)
            {
                currentOptions = selectedAtDepth.Children;
                depth++;
            }
            else
            {
                break;
            }
        }
    }

    /// <summary>
    /// Expands child columns when clicking a parent node or commits selection when clicking a leaf.
    /// </summary>
    /// <param name="depth">
    /// Zero-based column depth.
    /// </param>
    /// <param name="option">
    /// Clicked option.
    /// </param>
    private void HandleOptionClick(int depth, NaiveCascaderOption option)
    {
        while (_activePath.Count > depth)
        {
            _activePath.RemoveAt(_activePath.Count - 1);
        }

        _activePath.Add(option);

        if (option.HasChildren)
        {
            RebuildColumns();
        }
        else
        {
            _onPicked([.. _activePath]);
        }
    }
}

/// <summary>
/// NaiveUI multi-level cascading selector control matching Sketch <c>数据录入/级联选择</c>.
/// </summary>
public class NaiveCascader : Control
{
    /// <summary>
    /// Root cascade options.
    /// </summary>
    private readonly List<NaiveCascaderOption> _options = [];

    /// <summary>
    /// Currently selected option path from root to leaf.
    /// </summary>
    private List<NaiveCascaderOption> _selectedPath = [];

    /// <summary>
    /// Active anchored overlay backdrop while open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Host window owning the overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Cached local hit rectangle for the clear button.
    /// </summary>
    private Rect _clearRect;

    /// <summary>
    /// Occurs whenever the selected cascading path changes.
    /// </summary>
    public event Action<IReadOnlyList<NaiveCascaderOption>>? SelectionChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascader"/> class.
    /// </summary>
    public NaiveCascader()
    {
        Width = 260.0;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Gets the read-only list of root options.
    /// </summary>
    public IReadOnlyList<NaiveCascaderOption> Options => _options;

    /// <summary>
    /// Gets the currently selected option path from root to leaf.
    /// </summary>
    public IReadOnlyList<NaiveCascaderOption> SelectedPath => _selectedPath;

    /// <summary>
    /// Gets the leaf value of the active selection, or <c>null</c> when nothing is selected.
    /// </summary>
    public string? SelectedValue => _selectedPath.Count > 0 ? _selectedPath[^1].Value : null;

    /// <summary>
    /// Gets or sets placeholder text shown when no selection is active.
    /// </summary>
    public string Placeholder { get; set; } = "Please select...";

    /// <summary>
    /// Gets or sets the separator inserted between path labels (defaults to <c>" / "</c>).
    /// </summary>
    public string Separator { get; set; } = " / ";

    /// <summary>
    /// Gets or sets a value indicating whether hovering a populated selection reveals a clear button.
    /// </summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets a value indicating whether the cascading menu popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Replaces the root cascade options fluently.
    /// </summary>
    /// <param name="options">
    /// Hierarchical options.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetOptions(IEnumerable<NaiveCascaderOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options.Clear();
        _options.AddRange(options);
        _selectedPath.Clear();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Selects a leaf value programmatically by locating its path in <see cref="Options"/>.
    /// </summary>
    /// <param name="leafValue">
    /// Target leaf option value, or <c>null</c> to clear.
    /// </param>
    /// <returns>
    /// <c>true</c> if the value was found and selected (or cleared); otherwise <c>false</c>.
    /// </returns>
    public bool SelectByValue(string? leafValue)
    {
        if (string.IsNullOrEmpty(leafValue))
        {
            _selectedPath.Clear();
            InvalidateVisual();
            SelectionChanged?.Invoke(_selectedPath);
            return true;
        }

        List<NaiveCascaderOption> path = [];
        if (TryFindPath(_options, leafValue, path))
        {
            _selectedPath = path;
            InvalidateVisual();
            SelectionChanged?.Invoke(_selectedPath);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Formats the selected path labels joined by <see cref="Separator"/>.
    /// </summary>
    /// <returns>
    /// Formatted display path or empty string when unset.
    /// </returns>
    public string GetDisplayText() =>
        _selectedPath.Count == 0
            ? string.Empty
            : string.Join(Separator, _selectedPath.Select(o => o.Label));

    /// <summary>
    /// Opens the anchored cascading column popup inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window for headless tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen || !IsEffectivelyEnabled || _options.Count == 0)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        NaiveCascaderPanel panel = new(_options, _selectedPath, pickedPath =>
        {
            Close();
            _selectedPath = [.. pickedPath];
            InvalidateVisual();
            SelectionChanged?.Invoke(_selectedPath);
        });

        NaivePopoverSurface surface = new(panel, isTooltipStyle: false)
        {
            Padding = new Thickness(4),
            Margin = NaiveOverlayAnchorHelper.ComputeBelowMargin(window, this, 340.0, 220.0),
        };

        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the cascading popup if open.
    /// </summary>
    public void Close()
    {
        if (_activeOverlay is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
        InvalidateVisual();
    }

    /// <summary>
    /// Measures the cascader input trigger to NaiveUI's 34px medium height.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired input size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double w = double.IsNaN(Width) ? 260.0 : Width;
        return new Size(w, NaiveTheme.Metrics.HeightMedium);
    }

    /// <summary>
    /// Renders the input frame, formatted selected path or placeholder, and trailing chevron/clear icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        Color bg = IsEffectivelyEnabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border =
            !IsEffectivelyEnabled ? palette.Divider
            : IsOpen ? palette.Primary
            : IsMouseOver ? palette.PrimaryHover
            : palette.Border;

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(rect, radius, radius, border, 1.0, strokeInset: true);

        string display = _selectedPath.Count > 0 ? GetDisplayText() : Placeholder;
        Color fg =
            !IsEffectivelyEnabled ? palette.TextDisabled
            : _selectedPath.Count > 0 ? palette.Text2
            : palette.Placeholder;

        Rect textRect = new(rect.X + 12.0, rect.Y, Math.Max(0, rect.Width - 40.0), rect.Height);
        DrawEngineText(
            context,
            display.AsSpan(),
            textRect,
            fg,
            TextAlignment.Left,
            TextAlignment.Center,
            TextWrapping.NoWrap,
            TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );

        const double iconSize = 14.0;
        double iconX = rect.X + rect.Width - 10.0 - iconSize;
        double iconY = rect.Y + (rect.Height - iconSize) * 0.5;
        Rect iconRect = new(iconX, iconY, iconSize, iconSize);

        bool showClear =
            IsClearable && _selectedPath.Count > 0 && IsMouseOver && IsEffectivelyEnabled;
        if (showClear)
        {
            _clearRect = new Rect(
                iconX - Bounds.X - 4.0,
                iconY - Bounds.Y - 4.0,
                iconSize + 8.0,
                iconSize + 8.0
            );
            NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, palette.Text3);
        }
        else
        {
            _clearRect = default;
            NaiveIcons.Draw(
                context,
                IsOpen ? NaiveIconKind.ChevronUp : NaiveIconKind.ChevronDown,
                iconRect,
                palette.Text3
            );
        }
    }

    /// <summary>
    /// Repaints hover state when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores default visual state when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Clears selection on clear icon click or toggles the cascading overlay popup.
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

        e.Handled = true;
        Point pos = e.GetPosition(this);
        if (_clearRect.Width > 0 && _clearRect.Contains(pos))
        {
            SelectByValue(null);
            return;
        }

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// Searches recursively for an option matching <paramref name="targetValue"/> and populates its ancestor path.
    /// </summary>
    /// <param name="options">
    /// Candidate sibling options.
    /// </param>
    /// <param name="targetValue">
    /// Value to locate.
    /// </param>
    /// <param name="path">
    /// Accumulating path list.
    /// </param>
    /// <returns>
    /// <c>true</c> if located; otherwise <c>false</c>.
    /// </returns>
    private static bool TryFindPath(
        IReadOnlyList<NaiveCascaderOption> options,
        string targetValue,
        List<NaiveCascaderOption> path
    )
    {
        foreach (NaiveCascaderOption opt in options)
        {
            path.Add(opt);
            if (string.Equals(opt.Value, targetValue, StringComparison.Ordinal))
            {
                return true;
            }

            if (opt.HasChildren && TryFindPath(opt.Children, targetValue, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }
}
