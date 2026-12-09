using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a selectable item managed by <see cref="NaiveTransfer"/>.
/// </summary>
/// <param name="Key">
/// Unique item identifier.
/// </param>
/// <param name="Label">
/// Display text.
/// </param>
/// <param name="Disabled">
/// Whether this item cannot be transferred.
/// </param>
public sealed record NaiveTransferItem(string Key, string Label, bool Disabled = false);

/// <summary>
/// NaiveUI dual-pane transfer control moving items between Source and Target lists with optional search filtering.
/// </summary>
/// <remarks>
/// Mirrors <c>数据录入/穿梭框</c> from the Sketch design library with bordered panels, select-all headers,
/// optional filter inputs, and directional transfer action buttons.
/// </remarks>
public class NaiveTransfer : UserControl
{
    /// <summary>
    /// All registered items across both panes.
    /// </summary>
    private readonly List<NaiveTransferItem> _items = [];

    /// <summary>
    /// Keys currently assigned to the Target (right) pane.
    /// </summary>
    private readonly HashSet<string> _targetKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Keys checked inside the Source (left) pane awaiting transfer.
    /// </summary>
    private readonly HashSet<string> _sourceChecked = new(StringComparer.Ordinal);

    /// <summary>
    /// Keys checked inside the Target (right) pane awaiting transfer.
    /// </summary>
    private readonly HashSet<string> _targetChecked = new(StringComparer.Ordinal);

    /// <summary>
    /// Source list header count text.
    /// </summary>
    private readonly TextBlock _sourceCountText;

    /// <summary>
    /// Target list header count text.
    /// </summary>
    private readonly TextBlock _targetCountText;

    /// <summary>
    /// Source list title text.
    /// </summary>
    private readonly TextBlock _sourceTitleText;

    /// <summary>
    /// Target list title text.
    /// </summary>
    private readonly TextBlock _targetTitleText;

    /// <summary>
    /// Source search input.
    /// </summary>
    private readonly TextBox _sourceFilterBox;

    /// <summary>
    /// Target search input.
    /// </summary>
    private readonly TextBox _targetFilterBox;

    /// <summary>
    /// Vertical item container for the Source list.
    /// </summary>
    private readonly StackPanel _sourceListStack;

    /// <summary>
    /// Vertical item container for the Target list.
    /// </summary>
    private readonly StackPanel _targetListStack;

    /// <summary>
    /// Button moving checked items from Source to Target.
    /// </summary>
    private readonly NaiveButton _moveRightBtn;

    /// <summary>
    /// Button moving checked items from Target to Source.
    /// </summary>
    private readonly NaiveButton _moveLeftBtn;

    /// <summary>
    /// Source pane bordered container.
    /// </summary>
    private readonly Border _sourceBorder;

    /// <summary>
    /// Target pane bordered container.
    /// </summary>
    private readonly Border _targetBorder;

    /// <summary>
    /// Backing field for <see cref="IsFilterable"/>.
    /// </summary>
    private bool _isFilterable;

    /// <summary>
    /// Occurs whenever the set of <see cref="TargetKeys"/> changes.
    /// </summary>
    public event Action<IReadOnlyCollection<string>>? TargetKeysChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTransfer"/> class.
    /// </summary>
    public NaiveTransfer()
    {
        HorizontalAlignment = HorizontalAlignment.Left;

        _sourceTitleText = new TextBlock
        {
            Text = "Source",
            FontSize = 14.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _sourceCountText = new TextBlock
        {
            FontSize = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _targetTitleText = new TextBlock
        {
            Text = "Target",
            FontSize = 14.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _targetCountText = new TextBlock
        {
            FontSize = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _sourceFilterBox = new TextBox
        {
            Placeholder = "Filter source...",
            IsVisible = false,
            Margin = new Thickness(8, 8, 8, 4),
        }.NaiveSize(NaiveSize.Small);
        _sourceFilterBox.TextChanged += _ => RebuildLists();

        _targetFilterBox = new TextBox
        {
            Placeholder = "Filter target...",
            IsVisible = false,
            Margin = new Thickness(8, 8, 8, 4),
        }.NaiveSize(NaiveSize.Small);
        _targetFilterBox.TextChanged += _ => RebuildLists();

        _sourceListStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 4.0,
            Padding = new Thickness(8, 6, 8, 6),
        };
        _targetListStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 4.0,
            Padding = new Thickness(8, 6, 8, 6),
        };

        _sourceBorder = BuildPane(
            _sourceTitleText,
            _sourceCountText,
            _sourceFilterBox,
            _sourceListStack,
            isTarget: false
        );
        _targetBorder = BuildPane(
            _targetTitleText,
            _targetCountText,
            _targetFilterBox,
            _targetListStack,
            isTarget: true
        );

        _moveRightBtn = new NaiveButton()
            .SetIcon(NaiveIconKind.ChevronRight)
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        _moveRightBtn.Click += () => MoveCheckedToTarget();

        _moveLeftBtn = new NaiveButton().SetIcon(NaiveIconKind.ChevronLeft).Size(NaiveSize.Small);
        _moveLeftBtn.Click += () => MoveCheckedToSource();

        StackPanel middleButtons = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 12, 0),
        };
        middleButtons.Add(_moveRightBtn);
        middleButtons.Add(_moveLeftBtn);

        StackPanel root = new()
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Top,
        };
        root.Add(_sourceBorder);
        root.Add(middleButtons);
        root.Add(_targetBorder);

        Content = root;
        ApplyThemeVisuals(Theme);
        RebuildLists();
    }

    /// <summary>
    /// Gets the read-only list of all configured items.
    /// </summary>
    public IReadOnlyList<NaiveTransferItem> Items => _items;

    /// <summary>
    /// Gets the read-only set of keys currently located in the Target pane.
    /// </summary>
    public IReadOnlyCollection<string> TargetKeys => _targetKeys;

    /// <summary>
    /// Gets or sets the Source pane header title.
    /// </summary>
    public string SourceTitle
    {
        get => _sourceTitleText.Text;
        set => _sourceTitleText.Text = value ?? "Source";
    }

    /// <summary>
    /// Gets or sets the Target pane header title.
    /// </summary>
    public string TargetTitle
    {
        get => _targetTitleText.Text;
        set => _targetTitleText.Text = value ?? "Target";
    }

    /// <summary>
    /// Gets or sets a value indicating whether search filter inputs are shown inside both panes.
    /// </summary>
    public bool IsFilterable
    {
        get => _isFilterable;
        set
        {
            _isFilterable = value;
            _sourceFilterBox.IsVisible = value;
            _targetFilterBox.IsVisible = value;
        }
    }

    /// <summary>
    /// Configures <see cref="IsFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether to display filter text boxes.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer Filterable(bool filterable = true)
    {
        IsFilterable = filterable;
        return this;
    }

    /// <summary>
    /// Replaces the item catalog and optional initial target keys fluently.
    /// </summary>
    /// <param name="items">
    /// Full catalog of transferable items.
    /// </param>
    /// <param name="initialTargetKeys">
    /// Optional keys initially placed in the Target pane.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetItems(
        IEnumerable<NaiveTransferItem> items,
        IEnumerable<string>? initialTargetKeys = null
    )
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        _targetKeys.Clear();
        _sourceChecked.Clear();
        _targetChecked.Clear();

        if (initialTargetKeys is not null)
        {
            foreach (string key in initialTargetKeys)
            {
                _targetKeys.Add(key);
            }
        }

        RebuildLists();
        return this;
    }

    /// <summary>
    /// Checks or unchecks an item in the Source pane programmatically.
    /// </summary>
    /// <param name="key">
    /// Item key.
    /// </param>
    /// <param name="isChecked">
    /// Desired selection state.
    /// </param>
    public void SetSourceChecked(string key, bool isChecked)
    {
        if (isChecked)
        {
            _sourceChecked.Add(key);
        }
        else
        {
            _sourceChecked.Remove(key);
        }

        RebuildLists();
    }

    /// <summary>
    /// Checks or unchecks an item in the Target pane programmatically.
    /// </summary>
    /// <param name="key">
    /// Item key.
    /// </param>
    /// <param name="isChecked">
    /// Desired selection state.
    /// </param>
    public void SetTargetChecked(string key, bool isChecked)
    {
        if (isChecked)
        {
            _targetChecked.Add(key);
        }
        else
        {
            _targetChecked.Remove(key);
        }

        RebuildLists();
    }

    /// <summary>
    /// Moves all checked Source items into the Target pane.
    /// </summary>
    public void MoveCheckedToTarget()
    {
        if (_sourceChecked.Count == 0)
        {
            return;
        }

        foreach (string key in _sourceChecked)
        {
            _targetKeys.Add(key);
        }

        _sourceChecked.Clear();
        RebuildLists();
        TargetKeysChanged?.Invoke(_targetKeys);
    }

    /// <summary>
    /// Moves all checked Target items back into the Source pane.
    /// </summary>
    public void MoveCheckedToSource()
    {
        if (_targetChecked.Count == 0)
        {
            return;
        }

        foreach (string key in _targetChecked)
        {
            _targetKeys.Remove(key);
        }

        _targetChecked.Clear();
        RebuildLists();
        TargetKeysChanged?.Invoke(_targetKeys);
    }

    /// <summary>
    /// Refreshes border and text colors when the active theme changes.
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
    /// Builds one bordered transfer pane (header + optional filter + scrollable checkbox list).
    /// </summary>
    /// <param name="titleBlock">
    /// Header title block.
    /// </param>
    /// <param name="countBlock">
    /// Header count readout.
    /// </param>
    /// <param name="filterBox">
    /// Optional search input.
    /// </param>
    /// <param name="listStack">
    /// Vertical item container.
    /// </param>
    /// <param name="isTarget">
    /// <c>true</c> for the Target pane; <c>false</c> for the Source pane.
    /// </param>
    /// <returns>
    /// Configured pane <see cref="Border"/>.
    /// </returns>
    private Border BuildPane(
        TextBlock titleBlock,
        TextBlock countBlock,
        TextBox filterBox,
        StackPanel listStack,
        bool isTarget
    )
    {
        NaiveButton selectAllBtn = new NaiveButton("All").Size(NaiveSize.Tiny).Quaternary();
        selectAllBtn.Click += () => ToggleSelectAll(isTarget);

        StackPanel headerRight = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        headerRight.Add(countBlock);
        headerRight.Add(selectAllBtn);

        DockPanel headerBar = new() { LastChildFill = true, Padding = new Thickness(12, 8, 8, 8) };
        DockPanel.SetDock(headerRight, Dock.Right);
        headerBar.Add(headerRight);
        headerBar.Add(titleBlock);

        NaiveDivider divider = new() { Height = 1.0, Margin = new Thickness(0) };

        ScrollViewer scroll = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Content = listStack,
        };

        DockPanel paneDock = new() { LastChildFill = true };
        DockPanel.SetDock(headerBar, Dock.Top);
        DockPanel.SetDock(divider, Dock.Top);
        DockPanel.SetDock(filterBox, Dock.Top);
        paneDock.Add(headerBar);
        paneDock.Add(divider);
        paneDock.Add(filterBox);
        paneDock.Add(scroll);

        return new Border
        {
            Width = 220.0,
            Height = 270.0,
            BorderThickness = 1.0,
            CornerRadius = NaiveTheme.Metrics.BorderRadius,
            Child = paneDock,
        };
    }

    /// <summary>
    /// Toggles selection of all enabled visible items inside either the Source or Target pane.
    /// </summary>
    /// <param name="isTarget">
    /// Which pane to select or clear.
    /// </param>
    private void ToggleSelectAll(bool isTarget)
    {
        HashSet<string> checkedSet = isTarget ? _targetChecked : _sourceChecked;
        string filter = (isTarget ? _targetFilterBox.Text : _sourceFilterBox.Text) ?? string.Empty;

        List<NaiveTransferItem> eligible = _items
            .Where(item =>
                !item.Disabled
                && _targetKeys.Contains(item.Key) == isTarget
                && (
                    string.IsNullOrWhiteSpace(filter)
                    || item.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)
                )
            )
            .ToList();

        bool allSelected = eligible.Count > 0 && eligible.All(i => checkedSet.Contains(i.Key));
        if (allSelected)
        {
            foreach (NaiveTransferItem item in eligible)
            {
                checkedSet.Remove(item.Key);
            }
        }
        else
        {
            foreach (NaiveTransferItem item in eligible)
            {
                checkedSet.Add(item.Key);
            }
        }

        RebuildLists();
    }

    /// <summary>
    /// Repopulates both Source and Target item stacks, counters, and transfer button enabled states.
    /// </summary>
    private void RebuildLists()
    {
        PopulatePane(
            _sourceListStack,
            _sourceCountText,
            _sourceChecked,
            _sourceFilterBox.Text,
            isTarget: false
        );
        PopulatePane(
            _targetListStack,
            _targetCountText,
            _targetChecked,
            _targetFilterBox.Text,
            isTarget: true
        );

        _moveRightBtn.IsEnabled = _sourceChecked.Count > 0;
        _moveLeftBtn.IsEnabled = _targetChecked.Count > 0;
    }

    /// <summary>
    /// Populates a single transfer pane's checkbox items and count indicator.
    /// </summary>
    /// <param name="stack">
    /// Target vertical stack.
    /// </param>
    /// <param name="countText">
    /// Header count label.
    /// </param>
    /// <param name="checkedSet">
    /// Checked key set for this pane.
    /// </param>
    /// <param name="filter">
    /// Active search query string.
    /// </param>
    /// <param name="isTarget">
    /// Whether populating the Target pane.
    /// </param>
    private void PopulatePane(
        StackPanel stack,
        TextBlock countText,
        HashSet<string> checkedSet,
        string? filter,
        bool isTarget
    )
    {
        stack.Clear();
        List<NaiveTransferItem> paneItems = _items
            .Where(i => _targetKeys.Contains(i.Key) == isTarget)
            .ToList();

        countText.Text = $"{checkedSet.Count}/{paneItems.Count}";

        foreach (NaiveTransferItem item in paneItems)
        {
            if (
                !string.IsNullOrWhiteSpace(filter)
                && !item.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)
            )
            {
                continue;
            }

            CheckBox cb = new()
            {
                Content = new TextBlock { Text = item.Label, FontSize = 13.0 },
                IsChecked = checkedSet.Contains(item.Key),
                IsEnabled = !item.Disabled,
            };
            cb.CheckedChanged += isChecked =>
            {
                if (isChecked == true)
                {
                    checkedSet.Add(item.Key);
                }
                else
                {
                    checkedSet.Remove(item.Key);
                }

                countText.Text = $"{checkedSet.Count}/{paneItems.Count}";
                _moveRightBtn.IsEnabled = _sourceChecked.Count > 0;
                _moveLeftBtn.IsEnabled = _targetChecked.Count > 0;
            };
            stack.Add(cb);
        }
    }

    /// <summary>
    /// Updates pane borders, surface fills, and header typography colors from the active palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        Color borderColor = palette.IsDark ? palette.Border : palette.Divider;

        _sourceBorder.Background = palette.CardBackground;
        _sourceBorder.BorderBrush = borderColor;
        _targetBorder.Background = palette.CardBackground;
        _targetBorder.BorderBrush = borderColor;

        _sourceTitleText.Foreground = palette.Text1;
        _targetTitleText.Foreground = palette.Text1;
        _sourceCountText.Foreground = palette.Text3;
        _targetCountText.Foreground = palette.Text3;
    }
}
