using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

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
/// Whether this item cannot be checked or removed.
/// </param>
public sealed record NaiveTransferItem(string Key, string Label, bool Disabled = false)
{
    /// <summary>
    /// Gets or initializes optional custom payload data consumed by <see cref="NaiveTransfer.RenderSourceLabel"/>
    /// or <see cref="NaiveTransfer.RenderTargetLabel"/>.
    /// </summary>
    public object? Data { get; init; }
}

/// <summary>
/// Context passed to <see cref="NaiveTransfer.RenderSourceList"/> for building custom source pane content
/// (such as a tree transfer using <see cref="NaiveTree"/>).
/// </summary>
/// <param name="CheckedKeys">
/// Current read-only set of selected target keys.
/// </param>
/// <param name="Pattern">
/// Active source search filter text.
/// </param>
/// <param name="OnCheck">
/// Callback replacing the active target key selection when custom source items are toggled.
/// </param>
public sealed record NaiveTransferSourceListContext(
    IReadOnlyCollection<string> CheckedKeys,
    string Pattern,
    Action<IReadOnlyCollection<string>> OnCheck
);

/// <summary>
/// NaiveUI modern dual-pane transfer control matching web <c>n-transfer</c> with a unified bordered split layout,
/// instant source-checkbox to target-list synchronization, per-item target remove (<c>×</c>) buttons,
/// <c>Select all</c> / <c>Unselect all</c> and <c>Clear</c> header actions, independent source and target search filters,
/// custom label and source-list renderers, sizes, disabled state, and form validation status.
/// </summary>
/// <remarks>
/// Replaces the legacy middle-arrow transfer pattern with NaiveUI's modern web <c>n-transfer</c> interaction model:
/// checking any item in the left Source pane immediately adds it to the right Target pane; unchecking it or clicking
/// its trailing close button in the Target pane immediately removes it. Existing programmatic methods
/// (<see cref="SetSourceChecked"/>, <see cref="MoveCheckedToTarget"/>, <see cref="SetTargetChecked"/>,
/// <see cref="MoveCheckedToSource"/>) remain supported for backward compatibility.
/// </remarks>
public class NaiveTransfer : UserControl
{
    /// <summary>
    /// All registered items in declaration order.
    /// </summary>
    private readonly List<NaiveTransferItem> _items = [];

    /// <summary>
    /// Ordinal key index mapping item keys to their first declared <see cref="NaiveTransferItem"/> for O(1) lookup.
    /// </summary>
    private readonly Dictionary<string, NaiveTransferItem> _itemByKey = new(StringComparer.Ordinal);

    /// <summary>
    /// Keys currently selected in the Target (right) pane.
    /// </summary>
    private readonly HashSet<string> _targetKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Ordered list of target keys preserving selection order when items are checked.
    /// </summary>
    private readonly List<string> _targetKeyOrder = [];

    /// <summary>
    /// Legacy marked target keys used only when callers invoke <see cref="SetTargetChecked"/> followed by
    /// <see cref="MoveCheckedToSource"/>.
    /// </summary>
    private readonly HashSet<string> _legacyTargetMarked = new(StringComparer.Ordinal);

    /// <summary>
    /// Live source row elements keyed by item key so toggling selection updates checkboxes in place
    /// without resetting the source <see cref="ScrollViewer"/> offset.
    /// </summary>
    private readonly Dictionary<string, NaiveTransferRow> _sourceRows = new(StringComparer.Ordinal);

    /// <summary>
    /// Source header bar surface.
    /// </summary>
    private readonly NaiveTransferHeaderBar _sourceHeaderBar;

    /// <summary>
    /// Target header bar surface.
    /// </summary>
    private readonly NaiveTransferHeaderBar _targetHeaderBar;

    /// <summary>
    /// Optional Source header title text block.
    /// </summary>
    private readonly TextBlock _sourceTitleText;

    /// <summary>
    /// Optional Target header title text block.
    /// </summary>
    private readonly TextBlock _targetTitleText;

    /// <summary>
    /// Source header <c>Select all</c> / <c>Unselect all</c> button.
    /// </summary>
    private readonly NaiveButton _sourceSelectAllBtn;

    /// <summary>
    /// Target header <c>Clear</c> button.
    /// </summary>
    private readonly NaiveButton _targetClearBtn;

    /// <summary>
    /// Source header count text block.
    /// </summary>
    private readonly TextBlock _sourceCountText;

    /// <summary>
    /// Target header count text block.
    /// </summary>
    private readonly TextBlock _targetCountText;

    /// <summary>
    /// Padded container hosting the Source search input when <see cref="SourceFilterable"/> is enabled.
    /// </summary>
    private readonly ContentControl _sourceFilterHost;

    /// <summary>
    /// Padded container hosting the Target search input when <see cref="TargetFilterable"/> is enabled.
    /// </summary>
    private readonly ContentControl _targetFilterHost;

    /// <summary>
    /// Source search input control.
    /// </summary>
    private readonly NaiveTransferSearchBox _sourceSearchBox;

    /// <summary>
    /// Target search input control.
    /// </summary>
    private readonly NaiveTransferSearchBox _targetSearchBox;

    /// <summary>
    /// Host container switching between the default Source <see cref="ScrollViewer"/> and custom <see cref="RenderSourceList"/>.
    /// </summary>
    private readonly ContentControl _sourceBodyHost;

    /// <summary>
    /// Default scrollable container for Source rows.
    /// </summary>
    private readonly ScrollViewer _sourceScroll;

    /// <summary>
    /// Vertical item container for the Source list.
    /// </summary>
    private readonly StackPanel _sourceListStack;

    /// <summary>
    /// Scrollable container for Target rows.
    /// </summary>
    private readonly ScrollViewer _targetScroll;

    /// <summary>
    /// Vertical item container for the Target list.
    /// </summary>
    private readonly StackPanel _targetListStack;

    /// <summary>
    /// Centered empty-state label rendered inside the Source pane when no items match.
    /// </summary>
    private readonly TextBlock _sourceEmptyText;

    /// <summary>
    /// Centered empty-state label rendered inside the Target pane when empty or filtered to zero matches.
    /// </summary>
    private readonly TextBlock _targetEmptyText;

    /// <summary>
    /// Backing field for <see cref="SourceTitle"/>.
    /// </summary>
    private string? _sourceTitle;

    /// <summary>
    /// Backing field for <see cref="TargetTitle"/>.
    /// </summary>
    private string? _targetTitle;

    /// <summary>
    /// Backing field for <see cref="SourceFilterable"/>.
    /// </summary>
    private bool _sourceFilterable;

    /// <summary>
    /// Backing field for <see cref="TargetFilterable"/>.
    /// </summary>
    private bool _targetFilterable;

    /// <summary>
    /// Backing field for <see cref="Filter"/>.
    /// </summary>
    private Func<string, NaiveTransferItem, bool>? _filter;

    /// <summary>
    /// Explicit custom Select All label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customSelectAllText;

    /// <summary>
    /// Explicit custom Unselect All label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customUnselectAllText;

    /// <summary>
    /// Explicit custom Clear label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customClearText;

    /// <summary>
    /// Explicit custom Empty label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customEmptyText;

    /// <summary>
    /// Explicit custom Source search placeholder, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customSourceFilterPlaceholder;

    /// <summary>
    /// Explicit custom Target search placeholder, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customTargetFilterPlaceholder;

    /// <summary>
    /// Tracks whether this transfer control is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="FormatCount"/>.
    /// </summary>
    private Func<int, string>? _formatCount;

    /// <summary>
    /// Backing field for <see cref="TransferSize"/>.
    /// </summary>
    private NaiveSize _transferSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="RenderSourceLabel"/>.
    /// </summary>
    private Func<NaiveTransferItem, Element>? _renderSourceLabel;

    /// <summary>
    /// Backing field for <see cref="RenderTargetLabel"/>.
    /// </summary>
    private Func<NaiveTransferItem, Element>? _renderTargetLabel;

    /// <summary>
    /// Backing field for <see cref="RenderSourceList"/>.
    /// </summary>
    private Func<NaiveTransferSourceListContext, Element>? _renderSourceList;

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
        VerticalAlignment = VerticalAlignment.Top;
        Width = 480.0;
        Height = 320.0;
        Padding = new Thickness(1);

        _sourceTitleText = new TextBlock
        {
            FontSize = 14.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
            Margin = new Thickness(0, 0, 6, 0),
        };
        _targetTitleText = new TextBlock
        {
            FontSize = 14.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
            Margin = new Thickness(0, 0, 6, 0),
        };

        _sourceSelectAllBtn = new NaiveButton(SelectAllText).Size(NaiveSize.Small).Secondary();
        _sourceSelectAllBtn.Click += ToggleSelectAll;

        _targetClearBtn = new NaiveButton(ClearText).Size(NaiveSize.Small).Secondary();
        _targetClearBtn.Click += ClearTarget;

        _sourceCountText = new TextBlock
        {
            FontSize = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _targetCountText = new TextBlock
        {
            FontSize = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _sourceHeaderBar = BuildHeaderBar(_sourceTitleText, _sourceSelectAllBtn, _sourceCountText);
        _targetHeaderBar = BuildHeaderBar(_targetTitleText, _targetClearBtn, _targetCountText);

        _sourceSearchBox = new NaiveTransferSearchBox(SourceFilterPlaceholder);
        _sourceSearchBox.TextChanged += _ => RebuildSourceList();
        _sourceFilterHost = new ContentControl
        {
            IsVisible = false,
            Padding = new Thickness(12, 8, 12, 4),
            Content = _sourceSearchBox,
        };

        _targetSearchBox = new NaiveTransferSearchBox(TargetFilterPlaceholder);
        _targetSearchBox.TextChanged += _ => RebuildTargetList();
        _targetFilterHost = new ContentControl
        {
            IsVisible = false,
            Padding = new Thickness(12, 8, 12, 4),
            Content = _targetSearchBox,
        };

        string initialEmpty = EmptyText;
        _sourceEmptyText = new TextBlock
        {
            Text = initialEmpty,
            FontSize = 13.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 32, 0, 32),
        };
        _targetEmptyText = new TextBlock
        {
            Text = initialEmpty,
            FontSize = 13.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 32, 0, 32),
        };

        _sourceListStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 2.0,
            Padding = new Thickness(0, 4, 0, 4),
        };
        _sourceScroll = new ScrollViewer
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Content = _sourceListStack,
        };
        _sourceBodyHost = new ContentControl { Content = _sourceScroll };

        _targetListStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 2.0,
            Padding = new Thickness(0, 4, 0, 4),
        };
        _targetScroll = new ScrollViewer
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Content = _targetListStack,
        };

        DockPanel sourcePane = BuildPaneDock(_sourceHeaderBar, _sourceFilterHost, _sourceBodyHost);
        DockPanel targetPane = BuildPaneDock(_targetHeaderBar, _targetFilterHost, _targetScroll);
        NaiveDivider centerDivider = new()
        {
            Orientation = Orientation.Vertical,
            Width = 1.0,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0),
        };

        NaiveTransferSplitPanel split = new(sourcePane, centerDivider, targetPane);
        Content = split;

        ApplySizeMetrics();
        ApplyThemeVisuals(Theme);
        RebuildAll();
    }

    /// <summary>
    /// Gets the read-only list of all configured items.
    /// </summary>
    public IReadOnlyList<NaiveTransferItem> Items => _items;

    /// <summary>
    /// Gets the read-only collection of keys currently selected in the Target pane.
    /// </summary>
    public IReadOnlyCollection<string> TargetKeys => _targetKeyOrder;

    /// <summary>
    /// Gets or sets the optional Source pane header title (matches NaiveUI <c>source-title</c>).
    /// </summary>
    public string? SourceTitle
    {
        get => _sourceTitle;
        set
        {
            _sourceTitle = string.IsNullOrWhiteSpace(value) ? null : value;
            _sourceTitleText.Text = _sourceTitle ?? string.Empty;
            _sourceTitleText.IsVisible = _sourceTitle is not null;
        }
    }

    /// <summary>
    /// Gets or sets the optional Target pane header title (matches NaiveUI <c>target-title</c>).
    /// </summary>
    public string? TargetTitle
    {
        get => _targetTitle;
        set
        {
            _targetTitle = string.IsNullOrWhiteSpace(value) ? null : value;
            _targetTitleText.Text = _targetTitle ?? string.Empty;
            _targetTitleText.IsVisible = _targetTitle is not null;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the Source pane shows a search filter box
    /// (matches NaiveUI <c>source-filterable</c>).
    /// </summary>
    public bool SourceFilterable
    {
        get => _sourceFilterable;
        set
        {
            if (_sourceFilterable == value)
            {
                return;
            }

            _sourceFilterable = value;
            _sourceFilterHost.IsVisible = value;
            if (!value && !string.IsNullOrEmpty(_sourceSearchBox.Text))
            {
                _sourceSearchBox.Text = string.Empty;
            }

            RebuildSourceList();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the Target pane shows a search filter box
    /// (matches NaiveUI <c>target-filterable</c>).
    /// </summary>
    public bool TargetFilterable
    {
        get => _targetFilterable;
        set
        {
            if (_targetFilterable == value)
            {
                return;
            }

            _targetFilterable = value;
            _targetFilterHost.IsVisible = value;
            if (!value && !string.IsNullOrEmpty(_targetSearchBox.Text))
            {
                _targetSearchBox.Text = string.Empty;
            }

            RebuildTargetList();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether search filter inputs are shown inside both panes.
    /// </summary>
    public bool IsFilterable
    {
        get => _sourceFilterable || _targetFilterable;
        set
        {
            SourceFilterable = value;
            TargetFilterable = value;
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text for the Source search filter (matches NaiveUI <c>source-filter-placeholder</c>,
    /// defaulting to <see cref="NaiveLocale.Search"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string SourceFilterPlaceholder
    {
        get => _customSourceFilterPlaceholder ?? NaiveI18n.Current.Search;
        set
        {
            _customSourceFilterPlaceholder = value;
            _sourceSearchBox.Placeholder = SourceFilterPlaceholder;
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text for the Target search filter (matches NaiveUI <c>target-filter-placeholder</c>,
    /// defaulting to <see cref="NaiveLocale.Search"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string TargetFilterPlaceholder
    {
        get => _customTargetFilterPlaceholder ?? NaiveI18n.Current.Search;
        set
        {
            _customTargetFilterPlaceholder = value;
            _targetSearchBox.Placeholder = TargetFilterPlaceholder;
        }
    }

    /// <summary>
    /// Gets or sets an optional custom filter predicate receiving <c>(pattern, item)</c> (matches NaiveUI <c>filter</c>).
    /// </summary>
    public Func<string, NaiveTransferItem, bool>? Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            RebuildAll();
        }
    }

    /// <summary>
    /// Gets or sets the label displayed on the Source header Select All button (matches NaiveUI <c>select-all-text</c>,
    /// defaulting to <see cref="NaiveLocale.SelectAll"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string SelectAllText
    {
        get => _customSelectAllText ?? NaiveI18n.Current.SelectAll;
        set
        {
            _customSelectAllText = string.IsNullOrEmpty(value) ? null : value;
            UpdateHeaders();
        }
    }

    /// <summary>
    /// Gets or sets the label displayed when all eligible Source items are already selected
    /// (defaulting to <see cref="NaiveLocale.UnselectAll"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string UnselectAllText
    {
        get => _customUnselectAllText ?? NaiveI18n.Current.UnselectAll;
        set
        {
            _customUnselectAllText = string.IsNullOrEmpty(value) ? null : value;
            UpdateHeaders();
        }
    }

    /// <summary>
    /// Gets or sets the label displayed on the Target header Clear button (matches NaiveUI <c>clear-text</c>,
    /// defaulting to <see cref="NaiveLocale.Clear"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string ClearText
    {
        get => _customClearText ?? NaiveI18n.Current.Clear;
        set
        {
            _customClearText = string.IsNullOrEmpty(value) ? null : value;
            _targetClearBtn.SetText(ClearText);
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text shown when a pane contains no items
    /// (defaulting to <see cref="NaiveLocale.NoData"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string EmptyText
    {
        get => _customEmptyText ?? NaiveI18n.Current.NoData;
        set
        {
            _customEmptyText = value;
            string resolved = EmptyText;
            _sourceEmptyText.Text = resolved;
            _targetEmptyText.Text = resolved;
        }
    }

    /// <summary>
    /// Gets or sets an optional formatter for header item counts (defaults to <c>"N items"</c>).
    /// </summary>
    public Func<int, string>? FormatCount
    {
        get => _formatCount;
        set
        {
            _formatCount = value;
            UpdateHeaders();
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier (<c>Small</c>, <c>Medium</c>, or <c>Large</c>) controlling header height,
    /// row height, and typography.
    /// </summary>
    public NaiveSize TransferSize
    {
        get => _transferSize;
        set
        {
            if (_transferSize == value)
            {
                return;
            }

            _transferSize = value;
            ApplySizeMetrics();
            RebuildAll();
        }
    }

    /// <summary>
    /// Gets or sets the validation status border color (<c>Default</c>, <c>Success</c>, <c>Warning</c>, or <c>Error</c>).
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a custom element renderer for individual Source item labels (matches NaiveUI <c>render-source-label</c>).
    /// </summary>
    public Func<NaiveTransferItem, Element>? RenderSourceLabel
    {
        get => _renderSourceLabel;
        set
        {
            _renderSourceLabel = value;
            RebuildSourceList();
        }
    }

    /// <summary>
    /// Gets or sets a custom element renderer for individual Target item labels (matches NaiveUI <c>render-target-label</c>).
    /// </summary>
    public Func<NaiveTransferItem, Element>? RenderTargetLabel
    {
        get => _renderTargetLabel;
        set
        {
            _renderTargetLabel = value;
            RebuildTargetList();
        }
    }

    /// <summary>
    /// Gets or sets a custom renderer replacing the entire Source list body (matches NaiveUI <c>render-source-list</c>).
    /// </summary>
    public Func<NaiveTransferSourceListContext, Element>? RenderSourceList
    {
        get => _renderSourceList;
        set
        {
            _renderSourceList = value;
            RebuildSourceList();
        }
    }

    /// <summary>
    /// Configures both <see cref="SourceFilterable"/> and <see cref="TargetFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether to display search inputs in both panes.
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
    /// Configures <see cref="SourceFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether to display a search filter inside the Source pane.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetSourceFilterable(bool filterable = true)
    {
        SourceFilterable = filterable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TargetFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether to display a search filter inside the Target pane.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetTargetFilterable(bool filterable = true)
    {
        TargetFilterable = filterable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SourceTitle"/> and <see cref="TargetTitle"/> fluently.
    /// </summary>
    /// <param name="sourceTitle">
    /// Optional Source pane title.
    /// </param>
    /// <param name="targetTitle">
    /// Optional Target pane title.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetTitles(string? sourceTitle, string? targetTitle = null)
    {
        SourceTitle = sourceTitle;
        TargetTitle = targetTitle;
        return this;
    }

    /// <summary>
    /// Configures Source and Target search filter placeholders fluently.
    /// </summary>
    /// <param name="sourcePlaceholder">
    /// Source search input placeholder.
    /// </param>
    /// <param name="targetPlaceholder">
    /// Target search input placeholder.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetFilterPlaceholders(
        string sourcePlaceholder,
        string? targetPlaceholder = null
    )
    {
        SourceFilterPlaceholder = sourcePlaceholder;
        if (targetPlaceholder is not null)
        {
            TargetFilterPlaceholder = targetPlaceholder;
        }

        return this;
    }

    /// <summary>
    /// Configures the custom <see cref="Filter"/> predicate fluently.
    /// </summary>
    /// <param name="filter">
    /// Predicate receiving <c>(pattern, item)</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetFilter(Func<string, NaiveTransferItem, bool>? filter)
    {
        Filter = filter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SelectAllText"/>, <see cref="UnselectAllText"/>, and <see cref="ClearText"/> fluently.
    /// </summary>
    /// <param name="selectAll">
    /// Text for the Select All action.
    /// </param>
    /// <param name="unselectAll">
    /// Optional text for the Unselect All action.
    /// </param>
    /// <param name="clear">
    /// Optional text for the Clear action.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetHeaderActionTexts(
        string selectAll,
        string? unselectAll = null,
        string? clear = null
    )
    {
        SelectAllText = selectAll;
        if (unselectAll is not null)
        {
            UnselectAllText = unselectAll;
        }

        if (clear is not null)
        {
            ClearText = clear;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="TransferSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetSize(NaiveSize size)
    {
        TransferSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Desired validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable all interactions; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        _sourceSearchBox.IsEnabled = !disabled;
        _targetSearchBox.IsEnabled = !disabled;
        RebuildAll();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderSourceLabel"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Element factory invoked per Source item.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetRenderSourceLabel(Func<NaiveTransferItem, Element>? renderer)
    {
        RenderSourceLabel = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderTargetLabel"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Element factory invoked per Target item.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetRenderTargetLabel(Func<NaiveTransferItem, Element>? renderer)
    {
        RenderTargetLabel = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderSourceList"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom Source pane body factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetRenderSourceList(
        Func<NaiveTransferSourceListContext, Element>? renderer
    )
    {
        RenderSourceList = renderer;
        return this;
    }

    /// <summary>
    /// Replaces the item catalog and optional initial target keys fluently.
    /// </summary>
    /// <param name="items">
    /// Full catalog of transferable items.
    /// </param>
    /// <param name="initialTargetKeys">
    /// Optional keys initially selected in the Target pane.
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

        // Materialize both inputs before mutating internal collections so self-writeback (Items/TargetKeys) stays intact.
        List<NaiveTransferItem> nextItems = [.. items];
        List<string> nextTargetOrder = [];
        HashSet<string> nextTargetSet = new(StringComparer.Ordinal);
        if (initialTargetKeys is not null)
        {
            foreach (string key in initialTargetKeys)
            {
                if (nextTargetSet.Add(key))
                {
                    nextTargetOrder.Add(key);
                }
            }
        }

        _items.Clear();
        _items.AddRange(nextItems);
        _itemByKey.Clear();
        for (int i = 0; i < nextItems.Count; i++)
        {
            _itemByKey.TryAdd(nextItems[i].Key, nextItems[i]);
        }

        _targetKeys.Clear();
        _targetKeyOrder.Clear();
        _legacyTargetMarked.Clear();

        for (int i = 0; i < nextTargetOrder.Count; i++)
        {
            string key = nextTargetOrder[i];
            _targetKeys.Add(key);
            _targetKeyOrder.Add(key);
        }

        RebuildAll();
        return this;
    }

    /// <summary>
    /// Replaces <see cref="TargetKeys"/> programmatically and raises <see cref="TargetKeysChanged"/> if changed.
    /// </summary>
    /// <param name="keys">
    /// New selected target keys.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTransfer"/> instance.
    /// </returns>
    public NaiveTransfer SetTargetKeys(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        List<string> nextOrdered = [];
        HashSet<string> nextSet = new(StringComparer.Ordinal);

        foreach (string key in keys)
        {
            if (nextSet.Add(key))
            {
                nextOrdered.Add(key);
            }
        }

        // Compare deduplicated sequences in order so reordering target keys updates display order and notifies listeners.
        bool changed = nextOrdered.Count != _targetKeyOrder.Count;
        if (!changed)
        {
            for (int i = 0; i < nextOrdered.Count; i++)
            {
                if (!string.Equals(nextOrdered[i], _targetKeyOrder[i], StringComparison.Ordinal))
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed)
        {
            return this;
        }

        _targetKeys.Clear();
        _targetKeyOrder.Clear();
        _legacyTargetMarked.Clear();
        foreach (string key in nextOrdered)
        {
            _targetKeys.Add(key);
            _targetKeyOrder.Add(key);
        }

        SyncSelectionVisuals();
        TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
        return this;
    }

    /// <summary>
    /// Toggles whether an enabled item is selected in the Target pane (matching NaiveUI web source row click).
    /// </summary>
    /// <param name="key">
    /// Item key to toggle.
    /// </param>
    public void ToggleItem(string key)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        NaiveTransferItem? item = FindItem(key);
        if (item is null || item.Disabled)
        {
            return;
        }

        if (_targetKeys.Contains(key))
        {
            _targetKeys.Remove(key);
            _targetKeyOrder.Remove(key);
            _legacyTargetMarked.Remove(key);
        }
        else
        {
            _targetKeys.Add(key);
            _targetKeyOrder.Add(key);
        }

        SyncSelectionVisuals();
        TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
    }

    /// <summary>
    /// Removes an enabled item from the Target pane (matching NaiveUI web target close button click).
    /// </summary>
    /// <param name="key">
    /// Item key to remove.
    /// </param>
    public void RemoveTargetItem(string key)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        NaiveTransferItem? item = FindItem(key);
        if (item is not null && item.Disabled)
        {
            return;
        }

        if (!_targetKeys.Remove(key))
        {
            return;
        }

        _targetKeyOrder.Remove(key);
        _legacyTargetMarked.Remove(key);
        SyncSelectionVisuals();
        TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
    }

    /// <summary>
    /// Selects all enabled items currently visible in the Source pane.
    /// </summary>
    public void SelectAll()
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        bool changed = false;
        foreach (NaiveTransferItem item in GetFilteredSourceItems())
        {
            if (!item.Disabled && _targetKeys.Add(item.Key))
            {
                _targetKeyOrder.Add(item.Key);
                changed = true;
            }
        }

        if (changed)
        {
            SyncSelectionVisuals();
            TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
        }
    }

    /// <summary>
    /// Unselects all enabled items currently visible in the Source pane.
    /// </summary>
    public void UnselectAll()
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        bool changed = false;
        foreach (NaiveTransferItem item in GetFilteredSourceItems())
        {
            if (!item.Disabled && _targetKeys.Remove(item.Key))
            {
                _targetKeyOrder.Remove(item.Key);
                _legacyTargetMarked.Remove(item.Key);
                changed = true;
            }
        }

        if (changed)
        {
            SyncSelectionVisuals();
            TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
        }
    }

    /// <summary>
    /// Toggles between <see cref="SelectAll"/> and <see cref="UnselectAll"/> for visible enabled Source items.
    /// </summary>
    public void ToggleSelectAll()
    {
        if (AreAllVisibleSourceItemsSelected())
        {
            UnselectAll();
        }
        else
        {
            SelectAll();
        }
    }

    /// <summary>
    /// Clears all removable (non-disabled) items currently visible in the Target pane.
    /// </summary>
    public void ClearTarget()
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        List<NaiveTransferItem> visibleTargets = GetFilteredTargetItems();
        bool changed = false;
        foreach (NaiveTransferItem item in visibleTargets)
        {
            if (!item.Disabled && _targetKeys.Remove(item.Key))
            {
                _targetKeyOrder.Remove(item.Key);
                _legacyTargetMarked.Remove(item.Key);
                changed = true;
            }
        }

        if (changed)
        {
            SyncSelectionVisuals();
            TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
        }
    }

    /// <summary>
    /// Checks or unchecks an item in the Source pane programmatically.
    /// In modern NaiveUI mode, checking immediately adds the item to <see cref="TargetKeys"/> and unchecking removes it.
    /// </summary>
    /// <param name="key">
    /// Item key.
    /// </param>
    /// <param name="isChecked">
    /// Desired selection state.
    /// </param>
    public void SetSourceChecked(string key, bool isChecked)
    {
        NaiveTransferItem? item = FindItem(key);
        if (item is not null && item.Disabled)
        {
            return;
        }

        bool changed;
        if (isChecked)
        {
            changed = _targetKeys.Add(key);
            if (changed)
            {
                _targetKeyOrder.Add(key);
            }
        }
        else
        {
            changed = _targetKeys.Remove(key);
            if (changed)
            {
                _targetKeyOrder.Remove(key);
                _legacyTargetMarked.Remove(key);
            }
        }

        if (changed)
        {
            SyncSelectionVisuals();
            TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
        }
    }

    /// <summary>
    /// Marks or unmarks an item in the Target pane for removal via <see cref="MoveCheckedToSource"/>.
    /// Retained for compatibility with legacy transfer workflows.
    /// </summary>
    /// <param name="key">
    /// Item key.
    /// </param>
    /// <param name="isChecked">
    /// Whether the key should be removed on the next <see cref="MoveCheckedToSource"/> call.
    /// </param>
    public void SetTargetChecked(string key, bool isChecked)
    {
        if (isChecked)
        {
            _legacyTargetMarked.Add(key);
        }
        else
        {
            _legacyTargetMarked.Remove(key);
        }
    }

    /// <summary>
    /// Kept for backward compatibility; in modern NaiveUI mode, checking source items transfers them immediately.
    /// </summary>
    public void MoveCheckedToTarget()
    {
        // Source checkboxes synchronize immediately with TargetKeys in modern NaiveUI n-transfer.
    }

    /// <summary>
    /// Removes any target keys previously marked via <see cref="SetTargetChecked"/>.
    /// Retained for compatibility with legacy transfer workflows.
    /// </summary>
    public void MoveCheckedToSource()
    {
        if (_legacyTargetMarked.Count == 0)
        {
            return;
        }

        bool changed = false;
        foreach (string key in _legacyTargetMarked)
        {
            NaiveTransferItem? item = FindItem(key);
            if (item is not null && item.Disabled)
            {
                continue;
            }

            if (_targetKeys.Remove(key))
            {
                _targetKeyOrder.Remove(key);
                changed = true;
            }
        }

        _legacyTargetMarked.Clear();
        if (changed)
        {
            SyncSelectionVisuals();
            TargetKeysChanged?.Invoke([.. _targetKeyOrder]);
        }
    }

    /// <summary>
    /// Renders the unified rounded NaiveUI transfer surface and outer border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        Color bg = IsEffectivelyEnabled ? palette.CardBackground : palette.InputDisabledBackground;
        Color borderColor = ResolveBorderColor(palette);

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(rect, radius, radius, borderColor, 1.0, strokeInset: true);
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so header actions, counts, and placeholders update live.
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
    /// Refreshes transfer labels, placeholders, and item counts whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => ApplyLocale();

    /// <summary>
    /// Synchronizes localized button captions, search placeholders, empty text, and item counts.
    /// </summary>
    private void ApplyLocale()
    {
        _sourceSearchBox.Placeholder = SourceFilterPlaceholder;
        _targetSearchBox.Placeholder = TargetFilterPlaceholder;
        _targetClearBtn.SetText(ClearText);
        string empty = EmptyText;
        _sourceEmptyText.Text = empty;
        _targetEmptyText.Text = empty;
        UpdateHeaders();
    }

    /// <summary>
    /// Refreshes header surfaces and label typography colors when the active theme changes.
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
    /// Builds one pane header bar with optional title, left action button, and right item counter.
    /// </summary>
    /// <param name="titleBlock">
    /// Optional title text block.
    /// </param>
    /// <param name="actionBtn">
    /// Left action button (<c>Select all</c> or <c>Clear</c>).
    /// </param>
    /// <param name="countBlock">
    /// Right-aligned item counter.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveTransferHeaderBar"/>.
    /// </returns>
    private static NaiveTransferHeaderBar BuildHeaderBar(
        TextBlock titleBlock,
        NaiveButton actionBtn,
        TextBlock countBlock
    )
    {
        StackPanel leftGroup = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        leftGroup.Add(titleBlock);
        leftGroup.Add(actionBtn);

        DockPanel layout = new() { LastChildFill = true, Padding = new Thickness(12, 0, 12, 0) };
        DockPanel.SetDock(countBlock, Dock.Right);
        layout.Add(countBlock);
        layout.Add(leftGroup);

        return new NaiveTransferHeaderBar(layout);
    }

    /// <summary>
    /// Builds one vertical pane dock (header + flush divider + optional search filter + scrollable body).
    /// </summary>
    /// <param name="headerBar">
    /// Top header bar.
    /// </param>
    /// <param name="filterHost">
    /// Collapsible search box container.
    /// </param>
    /// <param name="bodyHost">
    /// Scrollable list or custom body container.
    /// </param>
    /// <returns>
    /// Configured <see cref="DockPanel"/>.
    /// </returns>
    private static DockPanel BuildPaneDock(Element headerBar, Element filterHost, Element bodyHost)
    {
        NaiveDivider divider = new() { Height = 1.0, Margin = new Thickness(0) };
        DockPanel dock = new() { LastChildFill = true };
        DockPanel.SetDock(headerBar, Dock.Top);
        DockPanel.SetDock(divider, Dock.Top);
        DockPanel.SetDock(filterHost, Dock.Top);
        dock.Add(headerBar);
        dock.Add(divider);
        dock.Add(filterHost);
        dock.Add(bodyHost);
        return dock;
    }

    /// <summary>
    /// Rebuilds both Source and Target lists and synchronizes header actions and counts.
    /// </summary>
    private void RebuildAll()
    {
        List<NaiveTransferItem>? visibleSource = RebuildSourceListCore();
        List<NaiveTransferItem> visibleTarget = RebuildTargetListCore();
        UpdateHeaders(visibleSource, visibleTarget);
    }

    /// <summary>
    /// Updates Source selection visuals in place (preserving scroll position), rebuilds Target rows, and refreshes headers.
    /// </summary>
    private void SyncSelectionVisuals()
    {
        List<NaiveTransferItem>? visibleSource = null;
        if (_renderSourceList is not null)
        {
            visibleSource = RebuildSourceListCore();
        }
        else
        {
            foreach ((string key, NaiveTransferRow row) in _sourceRows)
            {
                row.IsChecked = _targetKeys.Contains(key);
            }
        }

        List<NaiveTransferItem> visibleTarget = RebuildTargetListCore();
        UpdateHeaders(visibleSource, visibleTarget);
    }

    /// <summary>
    /// Rebuilds the Source list body (either custom <see cref="RenderSourceList"/> or default checkbox rows) and refreshes headers.
    /// </summary>
    private void RebuildSourceList()
    {
        List<NaiveTransferItem>? visibleSource = RebuildSourceListCore();
        UpdateHeaders(visibleSource: visibleSource);
    }

    /// <summary>
    /// Rebuilds the Source list body and returns the filtered visible source items when the default list is rendered.
    /// </summary>
    /// <returns>
    /// Filtered Source items, or <c>null</c> when a custom <see cref="RenderSourceList"/> renderer is active.
    /// </returns>
    private List<NaiveTransferItem>? RebuildSourceListCore()
    {
        _sourceRows.Clear();

        if (_renderSourceList is not null)
        {
            NaiveTransferSourceListContext ctx = new(
                [.. _targetKeyOrder],
                _sourceSearchBox.Text,
                keys => SetTargetKeys(keys)
            );
            Element customBody = _renderSourceList(ctx);
            _sourceBodyHost.Content = new ScrollViewer
            {
                VerticalScroll = ScrollMode.Auto,
                HorizontalScroll = ScrollMode.Disabled,
                Content = new ContentControl
                {
                    Padding = new Thickness(8, 6, 8, 6),
                    Content = customBody,
                },
            };
            return null;
        }

        _sourceBodyHost.Content = _sourceScroll;
        _sourceListStack.Clear();

        List<NaiveTransferItem> filtered = GetFilteredSourceItems();
        if (filtered.Count == 0)
        {
            _sourceListStack.Add(_sourceEmptyText);
            return filtered;
        }

        double rowHeight = GetRowHeight();
        double fontSize = GetItemFontSize();
        bool transferEnabled = IsEffectivelyEnabled;

        foreach (NaiveTransferItem item in filtered)
        {
            bool rowDisabled = !transferEnabled || item.Disabled;
            Element? customLabel = _renderSourceLabel?.Invoke(item);
            NaiveTransferRow row = new(
                item.Label,
                isTargetRow: false,
                isChecked: _targetKeys.Contains(item.Key),
                isRowDisabled: rowDisabled,
                rowHeight: rowHeight,
                fontSize: fontSize,
                customLabel: customLabel,
                onActivate: () => ToggleItem(item.Key)
            );
            _sourceRows[item.Key] = row;
            _sourceListStack.Add(row);
        }

        return filtered;
    }

    /// <summary>
    /// Rebuilds the Target list rows (label + trailing remove button) and refreshes headers.
    /// </summary>
    private void RebuildTargetList()
    {
        List<NaiveTransferItem> visibleTarget = RebuildTargetListCore();
        UpdateHeaders(visibleTarget: visibleTarget);
    }

    /// <summary>
    /// Rebuilds the Target list rows for all currently selected visible items and returns the filtered target items.
    /// </summary>
    /// <returns>
    /// Filtered Target items in selection order.
    /// </returns>
    private List<NaiveTransferItem> RebuildTargetListCore()
    {
        _targetListStack.Clear();

        List<NaiveTransferItem> filteredTargets = GetFilteredTargetItems();
        if (filteredTargets.Count == 0)
        {
            _targetListStack.Add(_targetEmptyText);
            return filteredTargets;
        }

        double rowHeight = GetRowHeight();
        double fontSize = GetItemFontSize();
        bool transferEnabled = IsEffectivelyEnabled;

        foreach (NaiveTransferItem item in filteredTargets)
        {
            bool rowDisabled = !transferEnabled || item.Disabled;
            Element? customLabel = _renderTargetLabel?.Invoke(item);
            NaiveTransferRow row = new(
                item.Label,
                isTargetRow: true,
                isChecked: true,
                isRowDisabled: rowDisabled,
                rowHeight: rowHeight,
                fontSize: fontSize,
                customLabel: customLabel,
                onActivate: () => RemoveTargetItem(item.Key)
            );
            _targetListStack.Add(row);
        }

        return filteredTargets;
    }

    /// <summary>
    /// Synchronizes Source and Target header counters and <c>Select all</c>/<c>Unselect all</c>/<c>Clear</c> button states.
    /// </summary>
    /// <param name="visibleSource">
    /// Optional pre-filtered Source items avoiding duplicate filter scans.
    /// </param>
    /// <param name="visibleTarget">
    /// Optional pre-filtered Target items avoiding duplicate filter scans.
    /// </param>
    private void UpdateHeaders(
        List<NaiveTransferItem>? visibleSource = null,
        List<NaiveTransferItem>? visibleTarget = null
    )
    {
        bool enabled = IsEffectivelyEnabled;
        List<NaiveTransferItem> source = visibleSource ?? GetFilteredSourceItems();
        List<NaiveTransferItem> target = visibleTarget ?? GetFilteredTargetItems();

        int eligibleSourceCount = 0;
        bool allSelected = true;
        for (int i = 0; i < source.Count; i++)
        {
            NaiveTransferItem item = source[i];
            if (item.Disabled)
            {
                continue;
            }

            eligibleSourceCount++;
            if (!_targetKeys.Contains(item.Key))
            {
                allSelected = false;
            }
        }

        bool hasEligibleSource = eligibleSourceCount > 0;
        _sourceSelectAllBtn.SetText(
            hasEligibleSource && allSelected ? UnselectAllText : SelectAllText
        );
        _sourceSelectAllBtn.IsEnabled = enabled && hasEligibleSource;

        bool hasRemovableTarget = false;
        for (int i = 0; i < target.Count; i++)
        {
            if (!target[i].Disabled)
            {
                hasRemovableTarget = true;
                break;
            }
        }

        _targetClearBtn.IsEnabled = enabled && hasRemovableTarget;

        _sourceCountText.Text = FormatItemCount(source.Count);
        _targetCountText.Text = FormatItemCount(target.Count);
    }

    /// <summary>
    /// Returns all Source items matching the active Source filter query.
    /// </summary>
    /// <returns>
    /// Filtered Source items in declaration order.
    /// </returns>
    private List<NaiveTransferItem> GetFilteredSourceItems()
    {
        string pattern = _sourceFilterable ? _sourceSearchBox.Text : string.Empty;
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return [.. _items];
        }

        List<NaiveTransferItem> results = [];
        foreach (NaiveTransferItem item in _items)
        {
            if (MatchesFilter(pattern, item))
            {
                results.Add(item);
            }
        }

        return results;
    }

    /// <summary>
    /// Returns all selected Target items matching the active Target filter query in selection order.
    /// </summary>
    /// <returns>
    /// Filtered Target items.
    /// </returns>
    private List<NaiveTransferItem> GetFilteredTargetItems()
    {
        string pattern = _targetFilterable ? _targetSearchBox.Text : string.Empty;
        List<NaiveTransferItem> results = [];

        foreach (string key in _targetKeyOrder)
        {
            NaiveTransferItem? item = FindItem(key);
            if (item is null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(pattern) || MatchesFilter(pattern, item))
            {
                results.Add(item);
            }
        }

        return results;
    }

    /// <summary>
    /// Evaluates whether <paramref name="item"/> satisfies the active search <paramref name="pattern"/>.
    /// </summary>
    /// <param name="pattern">
    /// Search text.
    /// </param>
    /// <param name="item">
    /// Candidate item.
    /// </param>
    /// <returns>
    /// <c>true</c> if the item matches; otherwise <c>false</c>.
    /// </returns>
    private bool MatchesFilter(string pattern, NaiveTransferItem item) =>
        _filter is not null
            ? _filter(pattern, item)
            : item.Label.Contains(pattern, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Determines whether every enabled item currently visible in the Source pane is selected in <see cref="_targetKeys"/>.
    /// </summary>
    /// <returns>
    /// <c>true</c> if at least one enabled item is visible and all such items are selected.
    /// </returns>
    private bool AreAllVisibleSourceItemsSelected()
    {
        int eligibleCount = 0;
        foreach (NaiveTransferItem item in GetFilteredSourceItems())
        {
            if (item.Disabled)
            {
                continue;
            }

            eligibleCount++;
            if (!_targetKeys.Contains(item.Key))
            {
                return false;
            }
        }

        return eligibleCount > 0;
    }

    /// <summary>
    /// Finds a registered <see cref="NaiveTransferItem"/> by key in O(1) time (retaining first-item-wins semantics for duplicate keys).
    /// </summary>
    /// <param name="key">
    /// Item key to search.
    /// </param>
    /// <returns>
    /// Matching item or <c>null</c>.
    /// </returns>
    private NaiveTransferItem? FindItem(string key) =>
        _itemByKey.TryGetValue(key, out NaiveTransferItem? item) ? item : null;

    /// <summary>
    /// Formats a pane header item count using <see cref="FormatCount"/> or NaiveUI's default English pluralization.
    /// </summary>
    /// <param name="count">
    /// Visible item count.
    /// </param>
    /// <returns>
    /// Formatted count string.
    /// </returns>
    private string FormatItemCount(int count) =>
        _formatCount is not null
            ? _formatCount(count)
            : NaiveI18n.Current.FormatTransferCount(count);

    /// <summary>
    /// Applies header heights, button sizes, and typography according to <see cref="TransferSize"/>.
    /// </summary>
    private void ApplySizeMetrics()
    {
        double headerH = _transferSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 40.0,
            NaiveSize.Large => 48.0,
            _ => 44.0,
        };
        NaiveSize btnSize = _transferSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => NaiveSize.Tiny,
            _ => NaiveSize.Small,
        };
        double titleFont = _transferSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 13.0,
            NaiveSize.Large => 15.0,
            _ => 14.0,
        };

        _sourceHeaderBar.Height = headerH;
        _targetHeaderBar.Height = headerH;
        _sourceSelectAllBtn.Size(btnSize);
        _targetClearBtn.Size(btnSize);
        _sourceTitleText.FontSize = titleFont;
        _targetTitleText.FontSize = titleFont;
        _sourceSearchBox.SetSize(
            _transferSize == NaiveSize.Large ? NaiveSize.Medium : NaiveSize.Small
        );
        _targetSearchBox.SetSize(
            _transferSize == NaiveSize.Large ? NaiveSize.Medium : NaiveSize.Small
        );
    }

    /// <summary>
    /// Resolves individual item row height in DIPs for <see cref="TransferSize"/>.
    /// </summary>
    /// <returns>
    /// Row height in DIPs.
    /// </returns>
    private double GetRowHeight() =>
        _transferSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 30.0,
            NaiveSize.Large => 38.0,
            _ => 34.0,
        };

    /// <summary>
    /// Resolves item label font size in DIPs for <see cref="TransferSize"/>.
    /// </summary>
    /// <returns>
    /// Font size in DIPs.
    /// </returns>
    private double GetItemFontSize() =>
        _transferSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 12.0,
            NaiveSize.Large => 15.0,
            _ => 14.0,
        };

    /// <summary>
    /// Resolves the outer container border color accounting for validation <see cref="Status"/> and disabled state.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Outer border color.
    /// </returns>
    private Color ResolveBorderColor(NaivePalette palette)
    {
        if (!IsEffectivelyEnabled)
        {
            return palette.Divider;
        }

        return _status switch
        {
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Success => palette.Success,
            _ => palette.Border,
        };
    }

    /// <summary>
    /// Updates header typography and empty-state colors from the active palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _sourceTitleText.Foreground = palette.Text1;
        _targetTitleText.Foreground = palette.Text1;
        _sourceCountText.Foreground = palette.Text3;
        _targetCountText.Foreground = palette.Text3;
        _sourceEmptyText.Foreground = palette.Text3;
        _targetEmptyText.Foreground = palette.Text3;
        InvalidateVisual();
    }
}

/// <summary>
/// Two-column split panel dividing <see cref="NaiveTransfer"/> into equal 50% Source and Target panes separated
/// by a flush 1px vertical <see cref="NaiveDivider"/>.
/// </summary>
internal sealed class NaiveTransferSplitPanel : Panel
{
    /// <summary>
    /// Left Source pane element.
    /// </summary>
    private readonly Element _left;

    /// <summary>
    /// Center 1px vertical divider element.
    /// </summary>
    private readonly Element _divider;

    /// <summary>
    /// Right Target pane element.
    /// </summary>
    private readonly Element _right;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTransferSplitPanel"/> class.
    /// </summary>
    /// <param name="left">
    /// Source pane element.
    /// </param>
    /// <param name="divider">
    /// Center vertical divider element.
    /// </param>
    /// <param name="right">
    /// Target pane element.
    /// </param>
    internal NaiveTransferSplitPanel(Element left, Element divider, Element right)
    {
        _left = left;
        _divider = divider;
        _right = right;
        Add(left);
        Add(divider);
        Add(right);
    }

    /// <summary>
    /// Measures left pane, 1px divider, and right pane evenly across <paramref name="availableSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired split dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double totalW = double.IsInfinity(availableSize.Width) ? 478.0 : availableSize.Width;
        double totalH = double.IsInfinity(availableSize.Height) ? 318.0 : availableSize.Height;
        double halfW = Math.Max(0.0, Math.Floor((totalW - 1.0) * 0.5));
        double rightW = Math.Max(0.0, totalW - 1.0 - halfW);

        _left.Measure(new Size(halfW, totalH));
        _divider.Measure(new Size(1.0, totalH));
        _right.Measure(new Size(rightW, totalH));
        return new Size(totalW, totalH);
    }

    /// <summary>
    /// Arranges the Source pane, flush 1px vertical divider, and Target pane edge-to-edge.
    /// </summary>
    /// <param name="bounds">
    /// Assigned content rectangle.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        double leftW = Math.Max(0.0, Math.Floor((bounds.Width - 1.0) * 0.5));
        double rightW = Math.Max(0.0, bounds.Width - 1.0 - leftW);

        _left.Arrange(new Rect(bounds.X, bounds.Y, leftW, bounds.Height));
        _divider.Arrange(new Rect(bounds.X + leftW, bounds.Y, 1.0, bounds.Height));
        _right.Arrange(new Rect(bounds.X + leftW + 1.0, bounds.Y, rightW, bounds.Height));
    }
}

/// <summary>
/// Opaque subtle header surface matching NaiveUI <c>.n-transfer-list-header</c> tint across Light and Dark modes.
/// </summary>
internal sealed class NaiveTransferHeaderBar : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTransferHeaderBar"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner header layout element.
    /// </param>
    internal NaiveTransferHeaderBar(Element content)
    {
        Content = content;
    }

    /// <summary>
    /// Fills the opaque header surface tint (<c>#FAFAFC</c> in Light, <c>#222226</c> in Dark).
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color headerBg = palette.IsDark ? Color.FromHex("#222226") : Color.FromHex("#FAFAFC");
        context.FillRectangle(Bounds, headerBg);
    }
}

/// <summary>
/// Compact NaiveUI bordered search input with trailing search icon and quick clear button hosted inside transfer panes.
/// </summary>
internal sealed class NaiveTransferSearchBox : UserControl
{
    /// <summary>
    /// Embedded borderless <see cref="TextBox"/> capturing keyboard search queries.
    /// </summary>
    private readonly TextBox _input;

    /// <summary>
    /// Trailing icon toggling between <see cref="NaiveIconKind.Search"/> and <see cref="NaiveIconKind.Close"/>.
    /// </summary>
    private readonly NaiveIcon _trailingIcon;

    /// <summary>
    /// Clickable container around <see cref="_trailingIcon"/> for one-click query clearing.
    /// </summary>
    private readonly ContentControl _trailingHost;

    /// <summary>
    /// Tracks whether the inner <see cref="TextBox"/> currently holds keyboard focus.
    /// </summary>
    private bool _isFocused;

    /// <summary>
    /// Occurs whenever the search query text changes.
    /// </summary>
    internal event Action<string>? TextChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTransferSearchBox"/> class.
    /// </summary>
    /// <param name="placeholder">
    /// Initial search placeholder text.
    /// </param>
    internal NaiveTransferSearchBox(string placeholder)
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        Padding = new Thickness(10, 0, 8, 0);

        _input = new TextBox
        {
            StyleName = NaiveStyleNames.InputBare,
            Placeholder = placeholder,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            FontSize = 12.0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _input.TextChanged += text =>
        {
            UpdateTrailingIcon();
            TextChanged?.Invoke(text ?? string.Empty);
        };
        _input.GotFocus += () =>
        {
            _isFocused = true;
            InvalidateVisual();
        };
        _input.LostFocus += () =>
        {
            _isFocused = false;
            InvalidateVisual();
        };

        _trailingIcon = new NaiveIcon(NaiveIconKind.Search, 14.0)
        {
            VerticalAlignment = VerticalAlignment.Center,
        };
        _trailingHost = new ContentControl
        {
            Content = _trailingIcon,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
        };
        _trailingHost.MouseDown += e =>
        {
            if (!string.IsNullOrEmpty(_input.Text) && IsEffectivelyEnabled)
            {
                e.Handled = true;
                _input.Text = string.Empty;
            }
        };

        DockPanel layout = new() { LastChildFill = true };
        DockPanel.SetDock(_trailingHost, Dock.Right);
        layout.Add(_trailingHost);
        layout.Add(_input);
        Content = layout;

        SetSize(NaiveSize.Small);
        UpdateTrailingIconColor(Theme);
    }

    /// <summary>
    /// Gets or sets the search query text.
    /// </summary>
    internal string Text
    {
        get => _input.Text ?? string.Empty;
        set
        {
            if (!string.Equals(_input.Text, value, StringComparison.Ordinal))
            {
                _input.Text = value ?? string.Empty;
                UpdateTrailingIcon();
            }
        }
    }

    /// <summary>
    /// Gets or sets the search placeholder text.
    /// </summary>
    internal string Placeholder
    {
        get => _input.Placeholder;
        set => _input.Placeholder = value ?? string.Empty;
    }

    /// <summary>
    /// Updates input height and font size to match <paramref name="size"/>.
    /// </summary>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    internal void SetSize(NaiveSize size)
    {
        Height = NaiveTheme.Metrics.GetControlHeight(size);
        _input.FontSize = NaiveTheme.Metrics.GetFontSize(size);
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Renders the NaiveUI rounded input box, hover/focus border, and focus ring.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);
        bool enabled = IsEffectivelyEnabled;

        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border =
            !enabled ? palette.Divider
            : _isFocused ? palette.Primary
            : IsMouseOver ? palette.PrimaryHover
            : palette.Border;

        if (enabled && _isFocused)
        {
            Rect ring = new(rect.X - 1.5, rect.Y - 1.5, rect.Width + 3.0, rect.Height + 3.0);
            context.DrawRoundedRectangle(
                ring,
                radius + 1.5,
                radius + 1.5,
                palette.Primary.WithAlpha(51),
                2.0,
                strokeInset: false
            );
        }

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(rect, radius, radius, border, 1.0, strokeInset: true);
    }

    /// <summary>
    /// Repaints hover border when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Repaints resting border when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Refreshes the subtle trailing icon tint when the active theme changes.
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
        UpdateTrailingIconColor(newTheme);
    }

    /// <summary>
    /// Switches the trailing icon between Search and Clear depending on whether query text is present.
    /// </summary>
    private void UpdateTrailingIcon()
    {
        bool hasText = !string.IsNullOrEmpty(_input.Text);
        _trailingIcon.Kind = hasText ? NaiveIconKind.Close : NaiveIconKind.Search;
        _trailingIcon.IconSize = hasText ? 12.0 : 14.0;
        _trailingHost.Cursor = hasText ? CursorType.Hand : null;
    }

    /// <summary>
    /// Applies NaiveUI's muted placeholder tint to the trailing search/clear icon.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void UpdateTrailingIconColor(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _trailingIcon.ColorOverride = palette.Text3;
    }
}

/// <summary>
/// Interactive Source or Target row inside <see cref="NaiveTransfer"/> rendering full-row hover highlight,
/// either a NaiveUI checkbox (Source) or trailing remove <c>×</c> button (Target), and optional custom label content.
/// </summary>
internal sealed class NaiveTransferRow : UserControl
{
    /// <summary>
    /// Item label text drawn directly when no custom label element is supplied.
    /// </summary>
    private readonly string _label;

    /// <summary>
    /// Whether this row belongs to the Target pane (<c>true</c>) or Source pane (<c>false</c>).
    /// </summary>
    private readonly bool _isTargetRow;

    /// <summary>
    /// Whether this row is disabled.
    /// </summary>
    private readonly bool _isRowDisabled;

    /// <summary>
    /// Label font size in DIPs.
    /// </summary>
    private readonly double _fontSize;

    /// <summary>
    /// Whether custom child content was supplied via <see cref="NaiveTransfer.RenderSourceLabel"/> or
    /// <see cref="NaiveTransfer.RenderTargetLabel"/>.
    /// </summary>
    private readonly bool _hasCustomLabel;

    /// <summary>
    /// Action invoked when the Source row is clicked or the Target row's close button is clicked.
    /// </summary>
    private readonly Action _onActivate;

    /// <summary>
    /// Backing field for <see cref="IsChecked"/>.
    /// </summary>
    private bool _isChecked;

    /// <summary>
    /// Tracks whether the pointer is currently hovering the trailing Target close button.
    /// </summary>
    private bool _isCloseHovered;

    /// <summary>
    /// Cached local hit rectangle for the trailing Target close button.
    /// </summary>
    private Rect _closeLocalRect;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTransferRow"/> class.
    /// </summary>
    /// <param name="label">
    /// Item display text.
    /// </param>
    /// <param name="isTargetRow">
    /// <c>true</c> for a Target row with a trailing close button; <c>false</c> for a Source checkbox row.
    /// </param>
    /// <param name="isChecked">
    /// Initial checked state (Source rows).
    /// </param>
    /// <param name="isRowDisabled">
    /// Whether the row is disabled.
    /// </param>
    /// <param name="rowHeight">
    /// Minimum row height in DIPs.
    /// </param>
    /// <param name="fontSize">
    /// Default label font size in DIPs.
    /// </param>
    /// <param name="customLabel">
    /// Optional custom label element.
    /// </param>
    /// <param name="onActivate">
    /// Callback invoked on toggle (Source) or remove (Target).
    /// </param>
    internal NaiveTransferRow(
        string label,
        bool isTargetRow,
        bool isChecked,
        bool isRowDisabled,
        double rowHeight,
        double fontSize,
        Element? customLabel,
        Action onActivate
    )
    {
        _label = label;
        _isTargetRow = isTargetRow;
        _isChecked = isChecked;
        _isRowDisabled = isRowDisabled;
        _fontSize = fontSize;
        _hasCustomLabel = customLabel is not null;
        _onActivate = onActivate;

        HorizontalAlignment = HorizontalAlignment.Stretch;
        MinHeight = rowHeight;
        Cursor = !isRowDisabled && !isTargetRow ? CursorType.Hand : null;

        if (customLabel is not null)
        {
            Padding = isTargetRow ? new Thickness(12, 4, 34, 4) : new Thickness(36, 4, 12, 4);
            Content = customLabel;
        }
    }

    /// <summary>
    /// Gets or sets whether this Source row is currently checked.
    /// </summary>
    internal bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked != value)
            {
                _isChecked = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Ensures the full row bounds participate in pointer hit-testing even when no custom child <see cref="ContentControl.Content"/> is hosted.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Hit visual element within this row, or <c>null</c> when outside <see cref="Element.Bounds"/>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !IsHitTestVisible || !Bounds.Contains(point))
        {
            return null;
        }

        if (_hasCustomLabel)
        {
            return base.OnHitTest(point) ?? this;
        }

        return this;
    }

    /// <summary>
    /// Measures the row to at least <see cref="FrameworkElement.MinHeight"/> while expanding cleanly for custom labels.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired row size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (_hasCustomLabel)
        {
            Size childSize = base.MeasureContent(availableSize);
            return new Size(childSize.Width, Math.Max(MinHeight, childSize.Height));
        }

        double w = double.IsInfinity(availableSize.Width) ? 200.0 : availableSize.Width;
        return new Size(w, MinHeight);
    }

    /// <summary>
    /// Renders the row hover pill, Source checkbox or Target trailing close button, and stateless label text.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Rect rect = Bounds;

        // Subtle NaiveUI inset row hover highlight.
        if (!_isRowDisabled && IsMouseOver)
        {
            Rect hoverRect = new(
                rect.X + 4.0,
                rect.Y + 1.0,
                Math.Max(0.0, rect.Width - 8.0),
                Math.Max(0.0, rect.Height - 2.0)
            );
            context.FillRoundedRectangle(hoverRect, 3.0, 3.0, palette.HoverBackground);
        }

        if (_isTargetRow)
        {
            RenderTargetTrailingClose(context, palette, rect);
        }
        else
        {
            RenderSourceCheckbox(context, palette, rect);
        }

        if (!_hasCustomLabel)
        {
            double textLeft = _isTargetRow ? rect.X + 12.0 : rect.X + 36.0;
            double textRight = _isTargetRow ? rect.Right - 34.0 : rect.Right - 12.0;
            Rect textRect = new(textLeft, rect.Y, Math.Max(0.0, textRight - textLeft), rect.Height);

            TextRunStyle style = new()
            {
                FontFamily = FontFamily,
                FontSize = _fontSize,
                Weight = FontWeight.Normal,
            };
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                in style,
                _label,
                textRect,
                _isRowDisabled ? palette.TextDisabled : palette.Text2,
                fontSize: _fontSize,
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
    /// Tracks pointer hover over the Target trailing close button.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isTargetRow || _isRowDisabled)
        {
            return;
        }

        bool overClose = _closeLocalRect.Contains(e.GetPosition(this));
        if (overClose != _isCloseHovered)
        {
            _isCloseHovered = overClose;
            Cursor = overClose ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Repaints hover highlight when pointer enters the row.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Clears hover highlight and close button hover when pointer leaves the row.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isCloseHovered = false;
        if (_isTargetRow)
        {
            Cursor = null;
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Activates Source row toggle or Target trailing close removal safely before any visual tree detachment.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left || _isRowDisabled)
        {
            return;
        }

        // Capture pointer position before invoking callback because Target removal detaches this row.
        Point pos = e.GetPosition(this);
        if (_isTargetRow)
        {
            if (_closeLocalRect.Contains(pos))
            {
                e.Handled = true;
                _onActivate();
            }

            return;
        }

        e.Handled = true;
        _onActivate();
    }

    /// <summary>
    /// Draws NaiveUI's 16×16 checkbox on the left edge of a Source row.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="rect">
    /// Row bounds.
    /// </param>
    private void RenderSourceCheckbox(IGraphicsContext context, NaivePalette palette, Rect rect)
    {
        const double boxSize = 16.0;
        double bx = Math.Round(rect.X + 12.0);
        double by = Math.Round(rect.Y + (rect.Height - boxSize) * 0.5);
        Rect box = new(bx, by, boxSize, boxSize);

        if (_isChecked)
        {
            Color fill = _isRowDisabled ? palette.Primary.WithAlpha(128) : palette.Primary;
            context.FillRoundedRectangle(box, 2.0, 2.0, fill);

            const double checkSize = 11.0;
            Rect checkRect = new(
                bx + (boxSize - checkSize) * 0.5,
                by + (boxSize - checkSize) * 0.5,
                checkSize,
                checkSize
            );
            NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, palette.PrimaryText);
        }
        else
        {
            Color fill = _isRowDisabled ? palette.InputDisabledBackground : palette.InputBackground;
            Color border =
                _isRowDisabled ? palette.Divider
                : IsMouseOver ? palette.Primary
                : palette.Border;
            context.FillRoundedRectangle(box, 2.0, 2.0, fill);
            context.DrawRoundedRectangle(box, 2.0, 2.0, border, 1.0, strokeInset: true);
        }
    }

    /// <summary>
    /// Draws the trailing NaiveUI remove (<c>×</c>) button on an enabled Target row.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="rect">
    /// Row bounds.
    /// </param>
    private void RenderTargetTrailingClose(
        IGraphicsContext context,
        NaivePalette palette,
        Rect rect
    )
    {
        if (_isRowDisabled)
        {
            _closeLocalRect = default;
            return;
        }

        const double btnSize = 22.0;
        double bx = Math.Round(rect.Right - 8.0 - btnSize);
        double by = Math.Round(rect.Y + (rect.Height - btnSize) * 0.5);
        Rect btnRect = new(bx, by, btnSize, btnSize);
        _closeLocalRect = new Rect(bx - rect.X, by - rect.Y, btnSize, btnSize);

        if (_isCloseHovered)
        {
            Color closeHoverBg = palette.IsDark
                ? Color.FromHex("#3A3A40")
                : Color.FromHex("#E6E6EC");
            context.FillRoundedRectangle(btnRect, 3.0, 3.0, closeHoverBg);
        }

        const double iconSize = 12.0;
        Rect iconRect = new(
            bx + (btnSize - iconSize) * 0.5,
            by + (btnSize - iconSize) * 0.5,
            iconSize,
            iconSize
        );
        Color iconColor = _isCloseHovered ? palette.Text1 : palette.Text3;
        NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, iconColor);
    }
}
