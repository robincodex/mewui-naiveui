using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a hierarchical node option inside <see cref="NaiveTreeSelect"/>, supporting nested children,
/// disabled states, checkbox-only disabling, prefix/suffix vector icons, user metadata, and async lazy loading.
/// </summary>
public sealed class NaiveTreeSelectOption
{
    /// <summary>
    /// Mutable backing list for child options so asynchronous <see cref="NaiveTreeSelect.OnLoad"/> handlers
    /// can populate children dynamically.
    /// </summary>
    private readonly List<NaiveTreeSelectOption> _children;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTreeSelectOption"/> class.
    /// </summary>
    /// <param name="key">
    /// Unique identifier for this node.
    /// </param>
    /// <param name="label">
    /// Display text rendered in the tree dropdown and trigger.
    /// </param>
    /// <param name="children">
    /// Optional nested child nodes.
    /// </param>
    /// <param name="disabled">
    /// When <c>true</c>, prevents selection and checking of this node.
    /// </param>
    /// <param name="isLeaf">
    /// Optional explicit leaf marker (<c>false</c> enables async lazy loading via <see cref="NaiveTreeSelect.OnLoad"/>).
    /// </param>
    /// <param name="checkboxDisabled">
    /// When <c>true</c>, disables only checkbox toggling while keeping expansion active.
    /// </param>
    /// <param name="prefixIcon">
    /// Optional leading vector icon rendered beside the node label.
    /// </param>
    /// <param name="suffixIcon">
    /// Optional trailing vector icon rendered at the end of the node row.
    /// </param>
    /// <param name="tag">
    /// Optional user-defined payload attached to this option.
    /// </param>
    public NaiveTreeSelectOption(
        string key,
        string label,
        IEnumerable<NaiveTreeSelectOption>? children = null,
        bool disabled = false,
        bool? isLeaf = null,
        bool checkboxDisabled = false,
        NaiveIconKind prefixIcon = NaiveIconKind.None,
        NaiveIconKind suffixIcon = NaiveIconKind.None,
        object? tag = null
    )
    {
        Key = key;
        Label = label;
        _children = children is not null ? [.. children] : [];
        Disabled = disabled;
        IsLeaf = isLeaf;
        CheckboxDisabled = checkboxDisabled;
        PrefixIcon = prefixIcon;
        SuffixIcon = suffixIcon;
        Tag = tag;
    }

    /// <summary>
    /// Gets the unique logical key of this node.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets or sets the display text of this node.
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Gets the child options nested beneath this node.
    /// </summary>
    public IReadOnlyList<NaiveTreeSelectOption> Children => _children;

    /// <summary>
    /// Gets or sets a value indicating whether this node is disabled.
    /// </summary>
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only this node's checkbox is disabled.
    /// </summary>
    public bool CheckboxDisabled { get; set; }

    /// <summary>
    /// Gets or sets an optional explicit leaf marker (<c>false</c> indicates lazy-loadable children).
    /// </summary>
    public bool? IsLeaf { get; set; }

    /// <summary>
    /// Gets or sets an optional leading vector icon.
    /// </summary>
    public NaiveIconKind PrefixIcon { get; set; }

    /// <summary>
    /// Gets or sets an optional trailing vector icon.
    /// </summary>
    public NaiveIconKind SuffixIcon { get; set; }

    /// <summary>
    /// Gets or sets an optional user-defined metadata payload.
    /// </summary>
    public object? Tag { get; set; }

    /// <summary>
    /// Gets a value indicating whether this node currently contains populated child options.
    /// </summary>
    public bool HasChildren => _children.Count > 0;

    /// <summary>
    /// Gets a value indicating whether this node can expand (either has children or is marked non-leaf for lazy loading).
    /// </summary>
    public bool CanExpand => _children.Count > 0 || IsLeaf == false;

    /// <summary>
    /// Replaces this node's child options (typically invoked from an asynchronous <see cref="NaiveTreeSelect.OnLoad"/> handler).
    /// </summary>
    /// <param name="children">
    /// Loaded child options.
    /// </param>
    public void SetChildren(IEnumerable<NaiveTreeSelectOption> children)
    {
        ArgumentNullException.ThrowIfNull(children);
        _children.Clear();
        _children.AddRange(children);
        if (_children.Count == 0 && IsLeaf == false)
        {
            IsLeaf = true;
        }
    }
}

/// <summary>
/// NaiveUI hierarchical tree selector matching <c>n-tree-select</c> with single and multiple selection,
/// tri-state checkboxes, parent-child cascading, <c>all</c>/<c>parent</c>/<c>child</c> check strategies,
/// full ancestor path display, inline filtering with automatic branch expansion, async lazy loading (<c>on-load</c>),
/// <c>override-default-node-click-behavior</c>, <c>max-tag-count</c> (numeric and responsive), custom
/// <c>#header</c>/<c>#action</c>/<c>#empty</c> slots, keyboard navigation, sizes, validation statuses,
/// and <see cref="NaiveInputGroup"/> joining.
/// </summary>
/// <remarks>
/// Combines NaiveUI's trigger input frame (<see cref="NaiveSelect"/>) with a stateless hierarchical tree
/// list rendered via <see cref="NaiveTextDrawing"/> inside an opaque elevated <see cref="OverlayLayer"/> popup
/// with VSync <see cref="AnimationClock"/> reveal and zero layout mutations during <see cref="OnRender"/>.
/// </remarks>
public class NaiveTreeSelect : UserControl
{
    /// <summary>
    /// NaiveUI enter transition curve matching CSS <c>cubic-bezier(0.0, 0.0, 0.2, 1.0)</c>.
    /// </summary>
    private static readonly Func<double, double> EnterEasing = Easing.CubicBezier(
        0.0,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Root dock panel pairing trigger selection content with trailing status/arrow controls.
    /// </summary>
    private readonly DockPanel _triggerDock;

    /// <summary>
    /// Host switching cleanly between single display text, inline filter box, and multiple tag chips.
    /// </summary>
    private readonly ContentControl _triggerContentHost;

    /// <summary>
    /// Trailing icon host cycling among loading spinner, hover clear button, and directional arrow.
    /// </summary>
    private readonly ContentControl _trailingHost;

    /// <summary>
    /// Compact non-focusable inline clear button (<c>×</c>) shown on hover when <see cref="IsClearable"/> is enabled.
    /// </summary>
    private readonly NaiveInputIconTrigger _clearButton;

    /// <summary>
    /// VSync-animated spinner displayed in the trigger when <see cref="IsLoading"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveIcon _loadingIcon;

    /// <summary>
    /// Trailing directional chevron or search indicator icon.
    /// </summary>
    private readonly NaiveIcon _arrowIcon;

    /// <summary>
    /// Chromeless inline filter input shown inside the trigger when <see cref="IsFilterable"/> is enabled.
    /// </summary>
    private readonly TextBox _filterInput;

    /// <summary>
    /// Root hierarchical options configured on this tree selector.
    /// </summary>
    private readonly List<NaiveTreeSelectOption> _options = [];

    /// <summary>
    /// Ordinal key-to-option lookup table rebuilt whenever options or async-loaded subtrees change,
    /// keeping key lookups O(1) instead of recursively scanning the tree.
    /// </summary>
    private readonly Dictionary<string, NaiveTreeSelectOption> _optionIndex = new(
        StringComparer.Ordinal
    );

    /// <summary>
    /// Cached keys of unchecked ancestor nodes that currently have at least one checked descendant
    /// in cascade mode, keeping per-row <see cref="ComputeNodeCheckState"/> O(1) during rendering.
    /// </summary>
    private readonly HashSet<string> _indeterminateKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Indicates whether <see cref="_indeterminateKeys"/> must be recomputed before the next cascade check-state lookup.
    /// </summary>
    private bool _indeterminateDirty = true;

    /// <summary>
    /// Keys of currently expanded branch nodes.
    /// </summary>
    private readonly HashSet<string> _expandedKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Transiently auto-expanded ancestor keys while a filter query is active.
    /// </summary>
    private readonly HashSet<string> _filterAutoExpandedKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Keys of nodes currently visible under the active filter query (empty when unfiltered).
    /// </summary>
    private readonly HashSet<string> _filteredVisibleKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Keys of nodes currently awaiting asynchronous <see cref="OnLoad"/> child fetches.
    /// </summary>
    private readonly HashSet<string> _loadingKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Backing set of checked/selected node keys in multiple mode.
    /// </summary>
    private readonly HashSet<string> _checkedKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Ordered flattened visible tree rows for rendering and keyboard navigation.
    /// </summary>
    private readonly List<FlattenedTreeRow> _visibleRows = [];

    /// <summary>
    /// Reusable slot host wrapping <see cref="HeaderContent"/> inside the open dropdown popup.
    /// </summary>
    private readonly ContentControl _activeHeaderHost = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    /// <summary>
    /// Reusable slot host wrapping <see cref="ActionContent"/> inside the open dropdown popup.
    /// </summary>
    private readonly ContentControl _activeActionHost = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    /// <summary>
    /// Reusable slot host wrapping <see cref="EmptyContent"/> inside the open dropdown popup.
    /// </summary>
    private readonly ContentControl _activeEmptyHost = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    /// <summary>
    /// Window currently hosting the open dropdown overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Active trigger-pass-through backdrop mounted in <see cref="_hostWindow"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    private NaiveTreeSelectOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active popup surface card inside <see cref="_activeOverlay"/>.
    /// </summary>
    private NaiveTreeSelectPopupSurface? _activePopupSurface;

    /// <summary>
    /// Active vertical stack arranging header, scrollable tree list, and action footer.
    /// </summary>
    private StackPanel? _activePopupRootStack;

    /// <summary>
    /// Active scroll viewer containing the flattened tree list.
    /// </summary>
    private ScrollViewer? _activeScrollViewer;

    /// <summary>
    /// Active stateless tree list canvas inside the popup.
    /// </summary>
    private NaiveTreeSelectTreeList? _activeTreeList;

    /// <summary>
    /// Active VSync animation clock driving the popup reveal slide.
    /// </summary>
    private AnimationClock? _openClock;

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Tracks whether this tree selector is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="Value"/> in single-selection mode.
    /// </summary>
    private string? _value;

    /// <summary>
    /// Backing field for <see cref="IsMultiple"/>.
    /// </summary>
    private bool _isMultiple;

    /// <summary>
    /// Backing field for <see cref="IsCheckable"/>.
    /// </summary>
    private bool _isCheckable;

    /// <summary>
    /// Backing field for <see cref="IsCascade"/>.
    /// </summary>
    private bool _isCascade;

    /// <summary>
    /// Backing field for <see cref="CheckStrategy"/>.
    /// </summary>
    private NaiveTreeSelectCheckStrategy _checkStrategy = NaiveTreeSelectCheckStrategy.All;

    /// <summary>
    /// Backing field for <see cref="AllowCheckingNotLoaded"/>.
    /// </summary>
    private bool _allowCheckingNotLoaded;

    /// <summary>
    /// Backing field for <see cref="IsFilterable"/>.
    /// </summary>
    private bool _isFilterable;

    /// <summary>
    /// Backing field for <see cref="ShowPath"/>.
    /// </summary>
    private bool _showPath;

    /// <summary>
    /// Backing field for <see cref="Separator"/>.
    /// </summary>
    private string _separator = " / ";

    /// <summary>
    /// Backing field for <see cref="DefaultExpandAll"/>.
    /// </summary>
    private bool _defaultExpandAll;

    /// <summary>
    /// Backing field for <see cref="ShowLine"/>.
    /// </summary>
    private bool _showLine;

    /// <summary>
    /// Backing field for <see cref="Indent"/>.
    /// </summary>
    private double _indent = 20.0;

    /// <summary>
    /// Backing field for <see cref="IsClearable"/>.
    /// </summary>
    private bool _isClearable;

    /// <summary>
    /// Backing field for <see cref="IsLoading"/>.
    /// </summary>
    private bool _isLoading;

    /// <summary>
    /// Backing field for <see cref="ClearFilterAfterSelect"/>.
    /// </summary>
    private bool _clearFilterAfterSelect = true;

    /// <summary>
    /// Backing field for <see cref="TreeSelectSize"/>.
    /// </summary>
    private NaiveSize _treeSelectSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="Placement"/>.
    /// </summary>
    private NaiveTreeSelectPlacement _placement = NaiveTreeSelectPlacement.BottomStart;

    /// <summary>
    /// Backing field for <see cref="MaxPopupHeight"/>.
    /// </summary>
    private double _maxPopupHeight = 300.0;

    /// <summary>
    /// Backing field for <see cref="PopupWidth"/>.
    /// </summary>
    private double? _popupWidth;

    /// <summary>
    /// Backing field for <see cref="MaxTagCount"/>.
    /// </summary>
    private int? _maxTagCount;

    /// <summary>
    /// Backing field for <see cref="IsMaxTagCountResponsive"/>.
    /// </summary>
    private bool _isMaxTagCountResponsive;

    /// <summary>
    /// Backing field for <see cref="Filter"/>.
    /// </summary>
    private Func<string, NaiveTreeSelectOption, bool>? _filter;

    /// <summary>
    /// Backing field for <see cref="OnLoad"/>.
    /// </summary>
    private Func<NaiveTreeSelectOption, Task>? _onLoad;

    /// <summary>
    /// Backing field for <see cref="OverrideNodeClickBehavior"/>.
    /// </summary>
    private Func<NaiveTreeSelectOption, NaiveTreeSelectNodeClickAction>? _overrideNodeClickBehavior;

    /// <summary>
    /// Backing field for <see cref="FormatLabel"/>.
    /// </summary>
    private Func<NaiveTreeSelectOption, string>? _formatLabel;

    /// <summary>
    /// Backing field for <see cref="RenderTag"/>.
    /// </summary>
    private Func<NaiveTreeSelectOption, Action, Element>? _renderTag;

    /// <summary>
    /// Backing field for <see cref="HeaderContent"/>.
    /// </summary>
    private Element? _headerContent;

    /// <summary>
    /// Backing field for <see cref="ActionContent"/>.
    /// </summary>
    private Element? _actionContent;

    /// <summary>
    /// Backing field for <see cref="EmptyContent"/>.
    /// </summary>
    private Element? _emptyContent;

    /// <summary>
    /// Corner bitmask configured by an enclosing <see cref="NaiveInputGroup"/>.
    /// </summary>
    private NaiveButton.ButtonCornerMask _groupCornerMask = NaiveButton.ButtonCornerMask.All;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Tracks whether the inline filter box currently owns keyboard focus.
    /// </summary>
    private bool _isFilterFocused;

    /// <summary>
    /// Suppresses recursive filter-text change handlers during programmatic resets.
    /// </summary>
    private bool _suppressFilterTextChanged;

    /// <summary>
    /// Currently keyboard-highlighted index within <see cref="_visibleRows"/>, or <c>-1</c>.
    /// </summary>
    private int _highlightedIndex = -1;

    /// <summary>
    /// Last computed responsive visible tag capacity.
    /// </summary>
    private int _responsiveVisibleTagLimit = int.MaxValue;

    /// <summary>
    /// Last arranged width tracked to coalesce responsive tag rebuilds cleanly.
    /// </summary>
    private double _lastArrangedWidth = -1.0;

    /// <summary>
    /// Guards against duplicate queued responsive tag rebuilds.
    /// </summary>
    private bool _responsiveRebuildQueued;

    /// <summary>
    /// Occurs whenever the selected key changes in single-selection mode.
    /// </summary>
    public event Action<string?, NaiveTreeSelectOption?>? ValueChanged;

    /// <summary>
    /// Occurs whenever the effective selected keys change in multiple-selection mode.
    /// </summary>
    public event Action<IReadOnlyList<string>, IReadOnlyList<NaiveTreeSelectOption>>? ValuesChanged;

    /// <summary>
    /// Occurs whenever the set of expanded branch keys changes.
    /// </summary>
    public event Action<IReadOnlyCollection<string>>? ExpandedKeysChanged;

    /// <summary>
    /// Occurs whenever the dropdown opens or closes.
    /// </summary>
    public event Action<bool>? ShowChanged;

    /// <summary>
    /// Occurs whenever the inline filter query text changes.
    /// </summary>
    public event Action<string>? SearchChanged;

    /// <summary>
    /// Occurs when the user clicks the inline clear button or invokes <see cref="Clear"/>.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTreeSelect"/> class.
    /// </summary>
    public NaiveTreeSelect()
    {
        Width = 260.0;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = true;
        Cursor = CursorType.Hand;

        _filterInput = new TextBox
        {
            StyleName = NaiveStyleNames.InputBare,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 14.0,
        };
        _filterInput.TextChanged += HandleFilterTextChanged;
        _filterInput.GotFocus += HandleFilterGotFocus;
        _filterInput.LostFocus += HandleFilterLostFocus;
        _filterInput.KeyDown += HandleFilterKeyDown;

        _clearButton = new NaiveInputIconTrigger(NaiveIconKind.Close, 10.0, isCircularBadge: true);
        _clearButton.Clicked += Clear;

        _loadingIcon = new NaiveIcon(NaiveIconKind.Loading, 14.0);
        _arrowIcon = new NaiveIcon(NaiveIconKind.ChevronDown, 13.0);

        _trailingHost = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0),
            Content = _arrowIcon,
        };

        _triggerContentHost = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _triggerDock = new DockPanel
        {
            LastChildFill = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(_trailingHost, Dock.Right);
        _triggerDock.Add(_trailingHost);
        _triggerDock.Add(_triggerContentHost);

        Content = _triggerDock;

        ApplySizeMetrics();
        ApplyThemeVisuals(Theme);
        RebuildTriggerContent();
        UpdateTrailingIndicator();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTreeSelect"/> class with an initial placeholder.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder text displayed when no selection is active.
    /// </param>
    public NaiveTreeSelect(string placeholder)
        : this()
    {
        Placeholder = placeholder;
    }

    /// <summary>
    /// Gets the read-only list of root tree options.
    /// </summary>
    public IReadOnlyList<NaiveTreeSelectOption> Options => _options;

    /// <summary>
    /// Gets the read-only set of currently expanded branch keys.
    /// </summary>
    public IReadOnlyCollection<string> ExpandedKeys => _expandedKeys;

    /// <summary>
    /// Gets a value indicating whether the dropdown tree popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Gets or sets placeholder text displayed when no node is selected
    /// (defaults to <see cref="NaiveLocale.SelectPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.SelectPlaceholder;
        set
        {
            _customPlaceholder = value ?? string.Empty;
            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Gets or sets the selected node key in single-selection mode (or the first effective key in multiple mode).
    /// </summary>
    public string? Value
    {
        get => _isMultiple ? Values.FirstOrDefault() : _value;
        set
        {
            if (_isMultiple)
            {
                Values = value is null ? [] : [value];
                return;
            }

            if (string.Equals(_value, value, StringComparison.Ordinal))
            {
                return;
            }

            _value = value;
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            RefreshOpenPopup(reposition: false);
            InvalidateVisual();
            ValueChanged?.Invoke(_value, SelectedOption);
        }
    }

    /// <summary>
    /// Gets or sets the effective selected node keys in multiple-selection mode (computed according to <see cref="CheckStrategy"/>).
    /// </summary>
    public IReadOnlyList<string> Values
    {
        get => _isMultiple ? ComputeEffectiveSelectedKeys() : (_value is null ? [] : [_value]);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!_isMultiple)
            {
                Value = value.Count > 0 ? value[0] : null;
                return;
            }

            ApplyMultipleKeysInternal(value, notify: true);
        }
    }

    /// <summary>
    /// Gets the resolved <see cref="NaiveTreeSelectOption"/> corresponding to <see cref="Value"/>, or <c>null</c>.
    /// </summary>
    public NaiveTreeSelectOption? SelectedOption => _value is null ? null : FindOptionByKey(_value);

    /// <summary>
    /// Gets the resolved list of selected <see cref="NaiveTreeSelectOption"/> instances in effective display order.
    /// </summary>
    public IReadOnlyList<NaiveTreeSelectOption> SelectedOptions
    {
        get
        {
            IReadOnlyList<string> keys = Values;
            if (keys.Count == 0)
            {
                return [];
            }

            List<NaiveTreeSelectOption> result = new(keys.Count);
            for (int i = 0; i < keys.Count; i++)
            {
                NaiveTreeSelectOption? opt = FindOptionByKey(keys[i]);
                if (opt is not null)
                {
                    result.Add(opt);
                }
            }

            return result;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether multiple selection with removable tags is enabled.
    /// </summary>
    public bool IsMultiple
    {
        get => _isMultiple;
        set
        {
            if (_isMultiple == value)
            {
                return;
            }

            _isMultiple = value;
            if (_isMultiple && _value is not null && _checkedKeys.Count == 0)
            {
                ApplyMultipleKeysInternal([_value], notify: false);
            }
            else if (!_isMultiple && _checkedKeys.Count > 0)
            {
                _value = ComputeEffectiveSelectedKeys().FirstOrDefault();
            }

            ApplySizeMetrics();
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            RefreshOpenPopup(reposition: true);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether checkboxes appear beside tree nodes (mirrors NaiveUI <c>checkable</c>).
    /// </summary>
    public bool IsCheckable
    {
        get => _isCheckable;
        set
        {
            if (_isCheckable == value)
            {
                return;
            }

            _isCheckable = value;
            RefreshOpenPopup(reposition: false);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether parent and child checkboxes cascade automatically (mirrors NaiveUI <c>cascade</c>).
    /// </summary>
    public bool IsCascade
    {
        get => _isCascade;
        set
        {
            if (_isCascade == value)
            {
                return;
            }

            _isCascade = value;
            _indeterminateDirty = true;
            if (_isCascade && _checkedKeys.Count > 0)
            {
                NormalizeCascadeState();
            }
            else if (!_isCascade)
            {
                _indeterminateKeys.Clear();
                _indeterminateDirty = false;
            }

            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            RefreshOpenPopup(reposition: false);
        }
    }

    /// <summary>
    /// Gets or sets how checked nodes are collected into <see cref="Values"/> (defaults to <see cref="NaiveTreeSelectCheckStrategy.All"/>).
    /// </summary>
    public NaiveTreeSelectCheckStrategy CheckStrategy
    {
        get => _checkStrategy;
        set
        {
            if (_checkStrategy == value)
            {
                return;
            }

            _checkStrategy = value;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            RefreshOpenPopup(reposition: false);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether checking an unloaded async parent node is permitted before children load.
    /// </summary>
    public bool AllowCheckingNotLoaded
    {
        get => _allowCheckingNotLoaded;
        set => _allowCheckingNotLoaded = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether inline tree filtering is enabled.
    /// </summary>
    public bool IsFilterable
    {
        get => _isFilterable;
        set
        {
            if (_isFilterable == value)
            {
                return;
            }

            _isFilterable = value;
            RebuildTriggerContent();
            UpdateTrailingIndicator();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether selected labels display their full ancestor path joined by <see cref="Separator"/>.
    /// </summary>
    public bool ShowPath
    {
        get => _showPath;
        set
        {
            if (_showPath == value)
            {
                return;
            }

            _showPath = value;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Gets or sets the path delimiter inserted between ancestor labels when <see cref="ShowPath"/> is <c>true</c>.
    /// </summary>
    public string Separator
    {
        get => _separator;
        set
        {
            _separator = value ?? " / ";
            if (_showPath)
            {
                RecomputeResponsiveTagLimit();
                RebuildTriggerContent();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether all expandable tree branches start expanded.
    /// </summary>
    public bool DefaultExpandAll
    {
        get => _defaultExpandAll;
        set
        {
            _defaultExpandAll = value;
            if (value)
            {
                ExpandAllNodes(notify: false);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether subtle vertical tree guide lines render along nested levels.
    /// </summary>
    public bool ShowLine
    {
        get => _showLine;
        set
        {
            if (_showLine != value)
            {
                _showLine = value;
                _activeTreeList?.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets horizontal indentation per tree depth in DIPs (defaults to <c>20px</c>).
    /// </summary>
    public double Indent
    {
        get => _indent;
        set
        {
            _indent = Math.Clamp(value, 10.0, 48.0);
            RefreshOpenPopup(reposition: false);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hovering a non-empty selection reveals an inline clear button.
    /// </summary>
    public bool IsClearable
    {
        get => _isClearable;
        set
        {
            _isClearable = value;
            UpdateTrailingIndicator();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the trigger displays an inline VSync loading spinner.
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading != value)
            {
                _isLoading = value;
                UpdateTrailingIndicator();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether selecting a node in multiple filterable mode clears the filter query.
    /// </summary>
    public bool ClearFilterAfterSelect
    {
        get => _clearFilterAfterSelect;
        set => _clearFilterAfterSelect = value;
    }

    /// <summary>
    /// Gets or sets the NaiveUI control size tier (<c>Tiny</c>, <c>Small</c>, <c>Medium</c>, <c>Large</c>).
    /// </summary>
    public NaiveSize TreeSelectSize
    {
        get => _treeSelectSize;
        set
        {
            if (_treeSelectSize != value)
            {
                _treeSelectSize = value;
                ApplySizeMetrics();
                RecomputeResponsiveTagLimit();
                RebuildTriggerContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the semantic validation status border color (<see cref="NaiveStatus.Warning"/> / <see cref="NaiveStatus.Error"/>).
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets preferred popup placement relative to the trigger.
    /// </summary>
    public NaiveTreeSelectPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>
    /// Gets or sets the maximum scrollable height of the dropdown tree list in DIPs (defaults to <c>300px</c>).
    /// </summary>
    public double MaxPopupHeight
    {
        get => _maxPopupHeight;
        set => _maxPopupHeight = Math.Max(100.0, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit dropdown width overriding trigger-matched width.
    /// </summary>
    public double? PopupWidth
    {
        get => _popupWidth;
        set => _popupWidth = value;
    }

    /// <summary>
    /// Gets or sets a numeric cap on visible tag chips in multiple mode before collapsing overflow into <c>+N</c>.
    /// </summary>
    public int? MaxTagCount
    {
        get => _maxTagCount;
        set
        {
            _maxTagCount = value.HasValue ? Math.Max(0, value.Value) : null;
            if (_maxTagCount.HasValue)
            {
                _isMaxTagCountResponsive = false;
                ApplySizeMetrics();
            }

            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether multiple-mode tags collapse responsively into a single row with a <c>+N</c> overflow badge.
    /// </summary>
    public bool IsMaxTagCountResponsive
    {
        get => _isMaxTagCountResponsive;
        set
        {
            if (_isMaxTagCountResponsive == value)
            {
                return;
            }

            _isMaxTagCountResponsive = value;
            if (value)
            {
                _maxTagCount = null;
            }

            ApplySizeMetrics();
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom filter predicate evaluated when <see cref="IsFilterable"/> is enabled.
    /// </summary>
    public Func<string, NaiveTreeSelectOption, bool>? Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            RefreshOpenPopup(reposition: false);
        }
    }

    /// <summary>
    /// Gets or sets an optional asynchronous child loader invoked when expanding a node with <see cref="NaiveTreeSelectOption.IsLeaf"/> set to <c>false</c>.
    /// </summary>
    public Func<NaiveTreeSelectOption, Task>? OnLoad
    {
        get => _onLoad;
        set => _onLoad = value;
    }

    /// <summary>
    /// Gets or sets a callback overriding what happens when clicking a node row (mirrors NaiveUI <c>override-default-node-click-behavior</c>).
    /// </summary>
    public Func<NaiveTreeSelectOption, NaiveTreeSelectNodeClickAction>? OverrideNodeClickBehavior
    {
        get => _overrideNodeClickBehavior;
        set => _overrideNodeClickBehavior = value;
    }

    /// <summary>
    /// Gets or sets an optional custom display text formatter for tree rows and trigger display labels.
    /// </summary>
    public Func<NaiveTreeSelectOption, string>? FormatLabel
    {
        get => _formatLabel;
        set
        {
            _formatLabel = value;
            RebuildTriggerContent();
            RefreshOpenPopup(reposition: false);
        }
    }

    /// <summary>
    /// Gets or sets an optional custom tag element factory for multiple-selection mode, receiving the option and a close callback.
    /// </summary>
    public Func<NaiveTreeSelectOption, Action, Element>? RenderTag
    {
        get => _renderTag;
        set
        {
            _renderTag = value;
            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Gets or sets optional custom content rendered at the top of the dropdown menu (<c>#header</c> slot).
    /// </summary>
    public Element? HeaderContent
    {
        get => _headerContent;
        set
        {
            _headerContent = value;
            RefreshOpenPopup(reposition: true);
        }
    }

    /// <summary>
    /// Gets or sets optional custom content rendered at the bottom of the dropdown menu (<c>#action</c> slot).
    /// </summary>
    public Element? ActionContent
    {
        get => _actionContent;
        set
        {
            _actionContent = value;
            RefreshOpenPopup(reposition: true);
        }
    }

    /// <summary>
    /// Gets or sets optional custom content rendered when no tree options match (<c>#empty</c> slot).
    /// </summary>
    public Element? EmptyContent
    {
        get => _emptyContent;
        set
        {
            _emptyContent = value;
            RefreshOpenPopup(reposition: true);
        }
    }

    /// <summary>
    /// Replaces root tree options fluently.
    /// </summary>
    /// <param name="options">
    /// Root tree options.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetOptions(IEnumerable<NaiveTreeSelectOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<NaiveTreeSelectOption> nextOptions = [.. options];
        _options.Clear();
        _options.AddRange(nextOptions);
        RebuildOptionIndex();
        _indeterminateDirty = true;
        if (_defaultExpandAll)
        {
            ExpandAllNodes(notify: false);
        }

        if (_isCascade && _checkedKeys.Count > 0)
        {
            NormalizeCascadeState();
        }
        else if (_checkedKeys.Count == 0)
        {
            _indeterminateKeys.Clear();
            _indeterminateDirty = false;
        }

        RecomputeResponsiveTagLimit();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        RefreshOpenPopup(reposition: true);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures single-selection <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Node key to select, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetValue(string? value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Enables multiple mode and sets selected keys fluently.
    /// </summary>
    /// <param name="values">
    /// Node keys to select.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetValues(IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        _isMultiple = true;
        ApplySizeMetrics();
        ApplyMultipleKeysInternal([.. values], notify: true);
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsMultiple"/> fluently.
    /// </summary>
    /// <param name="multiple">
    /// Whether multiple selection is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Multiple(bool multiple = true)
    {
        IsMultiple = multiple;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsCheckable"/> fluently.
    /// </summary>
    /// <param name="checkable">
    /// Whether checkboxes render beside tree nodes.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Checkable(bool checkable = true)
    {
        IsCheckable = checkable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsCascade"/> fluently.
    /// </summary>
    /// <param name="cascade">
    /// Whether parent and child checkboxes cascade.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Cascade(bool cascade = true)
    {
        IsCascade = cascade;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CheckStrategy"/> fluently.
    /// </summary>
    /// <param name="strategy">
    /// Checked node collection strategy.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetCheckStrategy(NaiveTreeSelectCheckStrategy strategy)
    {
        CheckStrategy = strategy;
        return this;
    }

    /// <summary>
    /// Configures <see cref="AllowCheckingNotLoaded"/> fluently.
    /// </summary>
    /// <param name="allow">
    /// Whether unloaded lazy parents may be checked.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect WithAllowCheckingNotLoaded(bool allow = true)
    {
        AllowCheckingNotLoaded = allow;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether inline filtering is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Filterable(bool filterable = true)
    {
        IsFilterable = filterable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Filter"/> fluently and enables <see cref="IsFilterable"/>.
    /// </summary>
    /// <param name="filter">
    /// Custom node matching predicate.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetFilter(Func<string, NaiveTreeSelectOption, bool>? filter)
    {
        Filter = filter;
        if (filter is not null)
        {
            IsFilterable = true;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowPath"/> fluently.
    /// </summary>
    /// <param name="showPath">
    /// Whether to display full ancestor paths.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect WithShowPath(bool showPath = true)
    {
        ShowPath = showPath;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Separator"/> fluently.
    /// </summary>
    /// <param name="separator">
    /// Path separator string.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetSeparator(string separator)
    {
        Separator = separator;
        return this;
    }

    /// <summary>
    /// Configures <see cref="DefaultExpandAll"/> fluently.
    /// </summary>
    /// <param name="expandAll">
    /// Whether all branches start expanded.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect ExpandAll(bool expandAll = true)
    {
        DefaultExpandAll = expandAll;
        return this;
    }

    /// <summary>
    /// Replaces the currently expanded branch keys fluently.
    /// </summary>
    /// <param name="keys">
    /// Branch node keys to expand.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetExpandedKeys(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        HashSet<string> nextKeys = new(StringComparer.Ordinal);
        foreach (string key in keys)
        {
            if (!string.IsNullOrEmpty(key))
            {
                nextKeys.Add(key);
            }
        }

        _expandedKeys.Clear();
        foreach (string key in nextKeys)
        {
            _expandedKeys.Add(key);
        }

        RefreshOpenPopup(reposition: true);
        ExpandedKeysChanged?.Invoke([.. _expandedKeys]);
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowLine"/> fluently.
    /// </summary>
    /// <param name="showLine">
    /// Whether vertical tree guide lines render.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect WithShowLine(bool showLine = true)
    {
        ShowLine = showLine;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Indent"/> fluently.
    /// </summary>
    /// <param name="indent">
    /// Indentation per depth level in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetIndent(double indent)
    {
        Indent = indent;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether hover clear button is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsLoading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether trigger loading spinner is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Loading(bool loading = true)
    {
        IsLoading = loading;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TreeSelectSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetSize(NaiveSize size)
    {
        TreeSelectSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred dropdown placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetPlacement(NaiveTreeSelectPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="MaxTagCount"/> fluently.
    /// </summary>
    /// <param name="maxTagCount">
    /// Maximum visible tag chips before collapsing to <c>+N</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetMaxTagCount(int? maxTagCount)
    {
        MaxTagCount = maxTagCount;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsMaxTagCountResponsive"/> fluently.
    /// </summary>
    /// <param name="responsive">
    /// Whether tags collapse responsively into one line.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect ResponsiveMaxTagCount(bool responsive = true)
    {
        IsMaxTagCountResponsive = responsive;
        return this;
    }

    /// <summary>
    /// Configures <see cref="OnLoad"/> fluently for asynchronous lazy-loading branches.
    /// </summary>
    /// <param name="onLoad">
    /// Async child loader callback.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetOnLoad(Func<NaiveTreeSelectOption, Task>? onLoad)
    {
        OnLoad = onLoad;
        return this;
    }

    /// <summary>
    /// Configures <see cref="OverrideNodeClickBehavior"/> fluently.
    /// </summary>
    /// <param name="overrideBehavior">
    /// Custom row click action selector.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetOverrideNodeClickBehavior(
        Func<NaiveTreeSelectOption, NaiveTreeSelectNodeClickAction>? overrideBehavior
    )
    {
        OverrideNodeClickBehavior = overrideBehavior;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FormatLabel"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Label formatting delegate.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetFormatLabel(Func<NaiveTreeSelectOption, string>? formatter)
    {
        FormatLabel = formatter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderTag"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom tag element factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetRenderTag(Func<NaiveTreeSelectOption, Action, Element>? renderer)
    {
        RenderTag = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderContent"/> (<c>#header</c> slot) fluently.
    /// </summary>
    /// <param name="header">
    /// Header element rendered above the tree list.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetHeader(Element? header)
    {
        HeaderContent = header;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ActionContent"/> (<c>#action</c> slot) fluently.
    /// </summary>
    /// <param name="action">
    /// Footer action element rendered below the tree list.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetAction(Element? action)
    {
        ActionContent = action;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EmptyContent"/> (<c>#empty</c> slot) fluently.
    /// </summary>
    /// <param name="empty">
    /// Empty state element rendered when no tree nodes are visible.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect SetEmpty(Element? empty)
    {
        EmptyContent = empty;
        return this;
    }

    /// <summary>
    /// Configures disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable interaction; <c>false</c> to re-enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTreeSelect"/> instance.
    /// </returns>
    public NaiveTreeSelect Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        _filterInput.IsEnabled = !disabled;
        if (disabled && IsOpen)
        {
            Close();
        }

        Cursor = disabled ? null : CursorType.Hand;
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Expands all expandable nodes in <see cref="Options"/>.
    /// </summary>
    /// <param name="notify">
    /// Whether to raise <see cref="ExpandedKeysChanged"/>.
    /// </param>
    public void ExpandAllNodes(bool notify = true)
    {
        bool changed = false;
        CollectExpandableKeys(_options, ref changed);
        if (changed)
        {
            RefreshOpenPopup(reposition: true);
            if (notify)
            {
                ExpandedKeysChanged?.Invoke([.. _expandedKeys]);
            }
        }
    }

    /// <summary>
    /// Collapses all currently expanded nodes.
    /// </summary>
    /// <param name="notify">
    /// Whether to raise <see cref="ExpandedKeysChanged"/>.
    /// </param>
    public void CollapseAllNodes(bool notify = true)
    {
        if (_expandedKeys.Count == 0)
        {
            return;
        }

        _expandedKeys.Clear();
        RefreshOpenPopup(reposition: true);
        if (notify)
        {
            ExpandedKeysChanged?.Invoke([]);
        }
    }

    /// <summary>
    /// Evaluates the currently visible flattened tree options for the supplied filter <paramref name="query"/>.
    /// </summary>
    /// <param name="query">
    /// Filter query text (empty string returns currently expanded visible rows).
    /// </param>
    /// <returns>
    /// Ordered matching visible options.
    /// </returns>
    public IReadOnlyList<NaiveTreeSelectOption> GetVisibleOptions(string query = "")
    {
        List<FlattenedTreeRow> rows = BuildFlattenedRows(query ?? string.Empty, out _, out _);
        List<NaiveTreeSelectOption> result = new(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            result.Add(rows[i].Option);
        }

        return result;
    }

    /// <summary>
    /// Formats the trigger display text for <paramref name="option"/>, respecting <see cref="ShowPath"/> and <see cref="FormatLabel"/>.
    /// </summary>
    /// <param name="option">
    /// Target option.
    /// </param>
    /// <returns>
    /// Display string rendered in the trigger or tag chip.
    /// </returns>
    public string GetDisplayLabel(NaiveTreeSelectOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (!_showPath)
        {
            return FormatNodeLabel(option);
        }

        List<NaiveTreeSelectOption> path = [];
        if (FindPathByKey(_options, option.Key, path))
        {
            return string.Join(_separator, path.Select(FormatNodeLabel));
        }

        return FormatNodeLabel(option);
    }

    /// <summary>
    /// Opens the dropdown tree popup anchored to this trigger inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window override useful in headless unit tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen || !IsEffectivelyEnabled)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        RebuildVisibleRows();
        SyncInitialHighlight();

        NaiveTreeSelectPopupSurface surface = new() { Focusable = false };
        StackPanel rootStack = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 0.0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        ScrollViewer scrollViewer = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Padding = new Thickness(4),
        };
        surface.Content = rootStack;

        NaiveTreeSelectOverlayBackdrop overlay = new(surface, () => Bounds, Close);

        _activePopupSurface = surface;
        _activePopupRootStack = rootStack;
        _activeScrollViewer = scrollViewer;
        _activeOverlay = overlay;
        _hostWindow = window;

        RebuildTriggerContent();
        UpdateTrailingIndicator();
        RebuildPopupStructure(window);

        window.OverlayLayer.Add(overlay);

        if (Application.IsRunning && _isAttached)
        {
            window.PerformLayout();
        }

        ScrollHighlightedIntoView(window);

        Thickness finalMargin = surface.Margin;
        bool opensUpward = ComputePopupOpensUpward(window);
        AnimatePopupReveal(surface, finalMargin, opensUpward);

        if (_isFilterable && Application.IsRunning && _isAttached)
        {
            _filterInput.Focus();
            _filterInput.MoveCaret(_filterInput.Text.Length, false);
        }

        InvalidateVisual();
        ShowChanged?.Invoke(true);
    }

    /// <summary>
    /// Closes the dropdown popup if open, detaches reusable slot content safely, and resets transient filter text.
    /// </summary>
    public void Close()
    {
        StopOpenAnimation();
        if (_activeOverlay is null)
        {
            return;
        }

        if (_activeTreeList is not null)
        {
            NaiveSpinClock.Unsubscribe(_activeTreeList);
        }

        // Detach reusable user slot elements so reopening never throws due to stale parents.
        _activeHeaderHost.Content = null;
        _activeActionHost.Content = null;
        _activeEmptyHost.Content = null;
        _activePopupRootStack?.Clear();
        if (_activeScrollViewer is not null)
        {
            _activeScrollViewer.Content = null;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _activePopupSurface = null;
        _activePopupRootStack = null;
        _activeScrollViewer = null;
        _activeTreeList = null;
        _hostWindow = null;

        ResetFilterQuery(notifySearch: !string.IsNullOrEmpty(_filterInput.Text));
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        InvalidateVisual();
        ShowChanged?.Invoke(false);
    }

    /// <summary>
    /// Clears all selected or checked values and raises change and <see cref="Cleared"/> events.
    /// </summary>
    public void Clear()
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        bool hadSelection = HasSelection();
        if (_isMultiple)
        {
            _checkedKeys.Clear();
            _indeterminateKeys.Clear();
            _indeterminateDirty = false;
            _value = null;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            RefreshOpenPopup(reposition: false);
            InvalidateVisual();
            if (hadSelection)
            {
                ValuesChanged?.Invoke([], []);
            }
        }
        else
        {
            _value = null;
            _checkedKeys.Clear();
            _indeterminateKeys.Clear();
            _indeterminateDirty = false;
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            RefreshOpenPopup(reposition: false);
            InvalidateVisual();
            if (hadSelection)
            {
                ValueChanged?.Invoke(null, null);
            }
        }

        Cleared?.Invoke();
    }

    /// <summary>
    /// Removes a specific selected key (typically triggered by clicking a multiple-mode tag chip close icon).
    /// </summary>
    /// <param name="key">
    /// Key to remove from selection.
    /// </param>
    public void RemoveValue(string key)
    {
        if (!IsEffectivelyEnabled || string.IsNullOrEmpty(key))
        {
            return;
        }

        if (!_isMultiple)
        {
            if (string.Equals(_value, key, StringComparison.Ordinal))
            {
                Clear();
            }

            return;
        }

        NaiveTreeSelectOption? node = FindOptionByKey(key);
        if (_isCascade && node is not null)
        {
            SetSubtreeChecked(node, isChecked: false);
            UpdateAncestorCascadeStates();
        }
        else if (!_checkedKeys.Remove(key))
        {
            return;
        }
        else
        {
            _indeterminateDirty = true;
        }

        IReadOnlyList<string> effective = ComputeEffectiveSelectedKeys();
        _value = effective.Count > 0 ? effective[0] : null;
        RecomputeResponsiveTagLimit();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        RefreshOpenPopup(reposition: true);
        InvalidateVisual();
        ValuesChanged?.Invoke(effective, SelectedOptions);
    }

    /// <summary>
    /// Toggles expansion of <paramref name="option"/>, triggering asynchronous <see cref="OnLoad"/> when appropriate.
    /// </summary>
    /// <param name="option">
    /// Branch option to expand or collapse.
    /// </param>
    public void ToggleExpand(NaiveTreeSelectOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (!option.CanExpand)
        {
            return;
        }

        bool isExpanded = IsNodeEffectivelyExpanded(option.Key);
        if (isExpanded)
        {
            _expandedKeys.Remove(option.Key);
            _filterAutoExpandedKeys.Remove(option.Key);
            RefreshOpenPopup(reposition: true);
            ExpandedKeysChanged?.Invoke([.. _expandedKeys]);
            return;
        }

        // Trigger async lazy loading when marked non-leaf with no populated children yet.
        if (!option.HasChildren && option.IsLeaf == false && _onLoad is not null)
        {
            BeginAsyncLoad(option);
            return;
        }

        _expandedKeys.Add(option.Key);
        RefreshOpenPopup(reposition: true);
        ExpandedKeysChanged?.Invoke([.. _expandedKeys]);
    }

    /// <summary>
    /// Executes a checkbox toggle on <paramref name="option"/> respecting <see cref="IsCascade"/> and <see cref="CheckStrategy"/>.
    /// </summary>
    /// <param name="option">
    /// Target tree option.
    /// </param>
    public void ToggleCheck(NaiveTreeSelectOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (!IsEffectivelyEnabled || option.Disabled || option.CheckboxDisabled)
        {
            return;
        }

        if (!_allowCheckingNotLoaded && option.IsLeaf == false && !option.HasChildren)
        {
            return;
        }

        if (!_isMultiple)
        {
            SelectNode(option);
            return;
        }

        bool currentlyChecked = ComputeNodeCheckState(option) == TreeCheckState.Checked;
        bool nextChecked = !currentlyChecked;

        if (_isCascade)
        {
            SetSubtreeChecked(option, nextChecked);
            UpdateAncestorCascadeStates();
        }
        else
        {
            if (nextChecked)
            {
                _checkedKeys.Add(option.Key);
            }
            else
            {
                _checkedKeys.Remove(option.Key);
            }

            _indeterminateDirty = true;
        }

        CommitMultipleChange();
    }

    /// <summary>
    /// Selects or toggles selection of <paramref name="option"/> in single or multiple mode.
    /// </summary>
    /// <param name="option">
    /// Target tree option.
    /// </param>
    public void SelectNode(NaiveTreeSelectOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (!IsEffectivelyEnabled || option.Disabled)
        {
            return;
        }

        if (_isMultiple)
        {
            if (_isCheckable)
            {
                ToggleCheck(option);
                return;
            }

            if (!_checkedKeys.Add(option.Key))
            {
                _checkedKeys.Remove(option.Key);
            }

            _indeterminateDirty = true;
            CommitMultipleChange();
            return;
        }

        bool changed = !string.Equals(_value, option.Key, StringComparison.Ordinal);
        _value = option.Key;
        Close();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        InvalidateVisual();
        if (changed)
        {
            ValueChanged?.Invoke(_value, option);
        }
    }

    /// <summary>
    /// Configures joined corner rounding when this tree selector participates inside a <see cref="NaiveInputGroup"/>.
    /// </summary>
    /// <param name="mask">
    /// Corner bitmask specifying which outer corners remain rounded.
    /// </param>
    internal void SetGroupCornerMask(NaiveButton.ButtonCornerMask mask)
    {
        if (_groupCornerMask != mask)
        {
            _groupCornerMask = mask;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles a row body click by dispatching <see cref="OverrideNodeClickBehavior"/> or default behavior.
    /// </summary>
    /// <param name="option">
    /// Clicked tree option.
    /// </param>
    internal void HandleNodeRowClick(NaiveTreeSelectOption option)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        NaiveTreeSelectNodeClickAction action = _overrideNodeClickBehavior?.Invoke(option)
            ?? NaiveTreeSelectNodeClickAction.Default;

        switch (action)
        {
            case NaiveTreeSelectNodeClickAction.None:
                return;
            case NaiveTreeSelectNodeClickAction.ToggleExpand:
                ToggleExpand(option);
                return;
            case NaiveTreeSelectNodeClickAction.ToggleCheck:
                if (_isCheckable)
                {
                    ToggleCheck(option);
                }
                else
                {
                    SelectNode(option);
                }

                return;
            case NaiveTreeSelectNodeClickAction.ToggleSelect:
                SelectNode(option);
                return;
            default:
                if (option.Disabled)
                {
                    return;
                }

                if (_isCheckable && _isMultiple)
                {
                    ToggleCheck(option);
                }
                else
                {
                    SelectNode(option);
                }

                return;
        }
    }

    /// <summary>
    /// Observes arranged width changes to keep responsive single-row <c>+N</c> tag counts synchronized.
    /// </summary>
    /// <param name="bounds">
    /// Final arranged bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        base.ArrangeContent(bounds);
        if (
            _isMultiple
            && _isMaxTagCountResponsive
            && bounds.Width > 0.0
            && Math.Abs(bounds.Width - _lastArrangedWidth) > 0.5
        )
        {
            _lastArrangedWidth = bounds.Width;
            QueueResponsiveTagRebuild();
        }
    }

    /// <summary>
    /// Closes any active dropdown overlay when detached from the visual tree.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        _isAttached = newRoot is not null;
        if (_isAttached)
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

            Close();
        }
    }

    /// <summary>
    /// Releases active dropdown overlays, locale subscription, and animation clocks on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Refreshes trigger placeholder and open popup empty text when the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => ApplyLocale();

    /// <summary>
    /// Synchronizes localized placeholder and popup labels on the trigger and any open dropdown.
    /// </summary>
    private void ApplyLocale()
    {
        RebuildTriggerContent();
        RefreshOpenPopup(reposition: false);
        InvalidateVisual();
    }

    /// <summary>
    /// Updates icon and text colors when the active theme switches between Light and Dark modes.
    /// </summary>
    /// <param name="oldTheme">
    /// Previous theme.
    /// </param>
    /// <param name="newTheme">
    /// New theme.
    /// </param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        ApplyThemeVisuals(newTheme);
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        _activePopupSurface?.InvalidateVisual();
        _activeTreeList?.InvalidateVisual();
        InvalidateVisual();
    }

    /// <summary>
    /// Reveals the hover clear button and hover border accent when the pointer enters the trigger.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        UpdateTrailingIndicator();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores the trailing chevron when the pointer leaves the trigger.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        UpdateTrailingIndicator();
        InvalidateVisual();
    }

    /// <summary>
    /// Toggles the dropdown popup when clicking the trigger frame.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!IsEffectivelyEnabled || e.Button != MouseButton.Left || e.Handled)
        {
            return;
        }

        Focus();
        if (IsOpen)
        {
            if (!_isFilterable)
            {
                Close();
            }
            else if (Application.IsRunning && _isAttached)
            {
                _filterInput.Focus();
            }
        }
        else
        {
            Open();
        }

        e.Handled = true;
    }

    /// <summary>
    /// Supports keyboard navigation (Up/Down, Left/Right expand/collapse, Enter/Space select, Escape close).
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEffectivelyEnabled || e.Handled)
        {
            return;
        }

        if (HandleNavigationKey(e.Key))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Repaints the focus border and halo when keyboard focus enters the trigger.
    /// </summary>
    protected override void OnGotFocus()
    {
        base.OnGotFocus();
        InvalidateVisual();
    }

    /// <summary>
    /// Repaints the resting border when keyboard focus leaves the trigger.
    /// </summary>
    protected override void OnLostFocus()
    {
        base.OnLostFocus();
        InvalidateVisual();
    }

    /// <summary>
    /// Renders the unified NaiveUI trigger surface, hover/focus/status border, and translucent focus halo.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = metrics.BorderRadius;
        bool enabled = IsEffectivelyEnabled;
        bool isFocused = IsOpen || _isFilterFocused || IsFocused;

        Color accent = ResolveAccentColor(palette);
        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border =
            !enabled ? palette.Divider
            : isFocused ? accent
            : IsMouseOver ? ResolveHoverColor(palette)
            : _status is NaiveStatus.Warning or NaiveStatus.Error ? accent
            : palette.Border;

        if (enabled && isFocused)
        {
            Rect focusRing = new(rect.X - 1.5, rect.Y - 1.5, rect.Width + 3.0, rect.Height + 3.0);
            NaiveInputShapeHelper.DrawOutline(
                context,
                focusRing,
                radius + 1.5,
                new Pen(accent.WithAlpha(51), 2.0),
                _groupCornerMask
            );
        }

        NaiveInputShapeHelper.Fill(context, rect, radius, bg, _groupCornerMask);
        NaiveInputShapeHelper.DrawOutline(
            context,
            rect,
            radius,
            new Pen(border, metrics.BorderThickness),
            _groupCornerMask
        );
    }

    /// <summary>
    /// Handles shared navigation keys from either the trigger control or the inline filter <see cref="TextBox"/>.
    /// </summary>
    /// <param name="key">
    /// Pressed key.
    /// </param>
    /// <returns>
    /// <c>true</c> if the key was handled; otherwise <c>false</c>.
    /// </returns>
    private bool HandleNavigationKey(Key key)
    {
        switch (key)
        {
            case Key.Escape:
                if (IsOpen)
                {
                    Close();
                    return true;
                }

                return false;

            case Key.Down:
                if (!IsOpen)
                {
                    Open();
                    return true;
                }

                MoveHighlight(+1);
                return true;

            case Key.Up:
                if (!IsOpen)
                {
                    Open();
                    return true;
                }

                MoveHighlight(-1);
                return true;

            case Key.Right:
                if (
                    IsOpen
                    && _highlightedIndex >= 0
                    && _highlightedIndex < _visibleRows.Count
                    && (!_isFilterFocused || string.IsNullOrEmpty(_filterInput.Text))
                )
                {
                    FlattenedTreeRow row = _visibleRows[_highlightedIndex];
                    if (row.Option.CanExpand)
                    {
                        if (!IsNodeEffectivelyExpanded(row.Option.Key))
                        {
                            ToggleExpand(row.Option);
                        }
                        else if (_highlightedIndex + 1 < _visibleRows.Count)
                        {
                            MoveHighlight(+1);
                        }

                        return true;
                    }
                }

                return false;

            case Key.Left:
                if (
                    IsOpen
                    && _highlightedIndex >= 0
                    && _highlightedIndex < _visibleRows.Count
                    && (!_isFilterFocused || string.IsNullOrEmpty(_filterInput.Text))
                )
                {
                    FlattenedTreeRow row = _visibleRows[_highlightedIndex];
                    if (row.Option.CanExpand && IsNodeEffectivelyExpanded(row.Option.Key))
                    {
                        ToggleExpand(row.Option);
                        return true;
                    }

                    if (row.ParentKey is not null)
                    {
                        int parentIdx = _visibleRows.FindIndex(r =>
                            string.Equals(r.Option.Key, row.ParentKey, StringComparison.Ordinal)
                        );
                        if (parentIdx >= 0)
                        {
                            _highlightedIndex = parentIdx;
                            _activeTreeList?.InvalidateVisual();
                            if (_hostWindow is not null)
                            {
                                ScrollHighlightedIntoView(_hostWindow);
                            }

                            return true;
                        }
                    }
                }

                return false;

            case Key.Enter:
                if (!IsOpen)
                {
                    Open();
                    return true;
                }

                if (_highlightedIndex >= 0 && _highlightedIndex < _visibleRows.Count)
                {
                    HandleNodeRowClick(_visibleRows[_highlightedIndex].Option);
                    return true;
                }

                return false;

            case Key.Space:
                if (_isFilterFocused)
                {
                    return false;
                }

                if (!IsOpen)
                {
                    Open();
                }
                else if (_highlightedIndex >= 0 && _highlightedIndex < _visibleRows.Count)
                {
                    HandleNodeRowClick(_visibleRows[_highlightedIndex].Option);
                }

                return true;

            case Key.Backspace:
                if (_isMultiple && _isFilterable && string.IsNullOrEmpty(_filterInput.Text))
                {
                    IReadOnlyList<string> effective = Values;
                    if (effective.Count > 0)
                    {
                        RemoveValue(effective[^1]);
                        return true;
                    }
                }

                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// Moves the keyboard highlight index across visible flattened tree rows.
    /// </summary>
    /// <param name="delta">
    /// Direction step (<c>+1</c> or <c>-1</c>).
    /// </param>
    private void MoveHighlight(int delta)
    {
        if (_visibleRows.Count == 0)
        {
            _highlightedIndex = -1;
            return;
        }

        int next =
            _highlightedIndex < 0
                ? (delta > 0 ? 0 : _visibleRows.Count - 1)
                : (_highlightedIndex + delta + _visibleRows.Count) % _visibleRows.Count;
        _highlightedIndex = next;
        _activeTreeList?.InvalidateVisual();
        if (_hostWindow is not null)
        {
            ScrollHighlightedIntoView(_hostWindow);
        }
    }

    /// <summary>
    /// Initiates an asynchronous <see cref="OnLoad"/> child fetch for <paramref name="option"/> and marshals completion back to the UI dispatcher.
    /// </summary>
    /// <param name="option">
    /// Lazy parent option.
    /// </param>
    private void BeginAsyncLoad(NaiveTreeSelectOption option)
    {
        if (_onLoad is null || !_loadingKeys.Add(option.Key))
        {
            return;
        }

        if (_activeTreeList is not null)
        {
            NaiveSpinClock.Subscribe(_activeTreeList);
            _activeTreeList.InvalidateVisual();
        }

        Task loadTask;
        try
        {
            loadTask = _onLoad(option);
        }
        catch
        {
            CompleteAsyncLoad(option, succeeded: false);
            return;
        }

        if (loadTask.IsCompleted)
        {
            CompleteAsyncLoad(option, succeeded: loadTask.IsCompletedSuccessfully);
            return;
        }

        _ = loadTask.ContinueWith(
            t =>
            {
                bool ok = t.IsCompletedSuccessfully;
                if (Application.IsRunning)
                {
                    Application.Current.Dispatcher?.BeginInvoke(() =>
                        CompleteAsyncLoad(option, ok)
                    );
                }
                else
                {
                    CompleteAsyncLoad(option, ok);
                }
            },
            TaskScheduler.Default
        );
    }

    /// <summary>
    /// Finalizes an asynchronous <see cref="OnLoad"/> operation, expands the loaded node, propagates cascade check state, and refreshes the tree popup.
    /// </summary>
    /// <param name="option">
    /// Loaded option.
    /// </param>
    /// <param name="succeeded">
    /// Whether the async task succeeded.
    /// </param>
    private void CompleteAsyncLoad(NaiveTreeSelectOption option, bool succeeded)
    {
        _loadingKeys.Remove(option.Key);
        if (_loadingKeys.Count == 0 && _activeTreeList is not null)
        {
            NaiveSpinClock.Unsubscribe(_activeTreeList);
        }

        if (succeeded)
        {
            if (option.HasChildren)
            {
                RebuildOptionIndex();
                _expandedKeys.Add(option.Key);
                if (_isCascade && _checkedKeys.Contains(option.Key))
                {
                    SetSubtreeChecked(option, isChecked: true);
                    UpdateAncestorCascadeStates();
                    RecomputeResponsiveTagLimit();
                    RebuildTriggerContent();
                }
                else
                {
                    _indeterminateDirty = true;
                }

                ExpandedKeysChanged?.Invoke([.. _expandedKeys]);
            }
            else
            {
                option.IsLeaf = true;
            }
        }

        RefreshOpenPopup(reposition: true);
    }

    /// <summary>
    /// Commits a multiple-selection or checkbox state change, refreshes trigger tags and popup rows, and raises <see cref="ValuesChanged"/>.
    /// </summary>
    private void CommitMultipleChange()
    {
        IReadOnlyList<string> effective = ComputeEffectiveSelectedKeys();
        _value = effective.Count > 0 ? effective[0] : null;

        if (_clearFilterAfterSelect && !string.IsNullOrEmpty(_filterInput.Text))
        {
            ResetFilterQuery(notifySearch: true);
        }

        RecomputeResponsiveTagLimit();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        RefreshOpenPopup(reposition: true);

        if (_isFilterable && IsOpen && Application.IsRunning && _isAttached)
        {
            _filterInput.Focus();
            _filterInput.MoveCaret(_filterInput.Text.Length, false);
        }

        InvalidateVisual();
        ValuesChanged?.Invoke(effective, SelectedOptions);
    }

    /// <summary>
    /// Replaces <see cref="_checkedKeys"/> from <paramref name="keys"/> cleanly, normalizing cascade state if enabled.
    /// </summary>
    /// <param name="keys">
    /// Candidate selected keys.
    /// </param>
    /// <param name="notify">
    /// Whether to invoke <see cref="ValuesChanged"/>.
    /// </param>
    private void ApplyMultipleKeysInternal(IReadOnlyList<string> keys, bool notify)
    {
        _checkedKeys.Clear();
        for (int i = 0; i < keys.Count; i++)
        {
            string key = keys[i];
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            if (_isCascade)
            {
                NaiveTreeSelectOption? node = FindOptionByKey(key);
                if (node is not null)
                {
                    SetSubtreeChecked(node, isChecked: true);
                }
                else
                {
                    _checkedKeys.Add(key);
                }
            }
            else
            {
                _checkedKeys.Add(key);
            }
        }

        if (_isCascade)
        {
            UpdateAncestorCascadeStates();
        }
        else
        {
            _indeterminateKeys.Clear();
            _indeterminateDirty = false;
        }

        IReadOnlyList<string> effective = ComputeEffectiveSelectedKeys();
        _value = effective.Count > 0 ? effective[0] : null;
        RecomputeResponsiveTagLimit();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        RefreshOpenPopup(reposition: true);
        InvalidateVisual();

        if (notify)
        {
            ValuesChanged?.Invoke(effective, SelectedOptions);
        }
    }

    /// <summary>
    /// Normalizes <see cref="_checkedKeys"/> to satisfy parent-child cascading invariants.
    /// </summary>
    private void NormalizeCascadeState()
    {
        List<string> snapshot = [.. _checkedKeys];
        _checkedKeys.Clear();
        for (int i = 0; i < snapshot.Count; i++)
        {
            NaiveTreeSelectOption? node = FindOptionByKey(snapshot[i]);
            if (node is not null)
            {
                SetSubtreeChecked(node, isChecked: true);
            }
            else
            {
                _checkedKeys.Add(snapshot[i]);
            }
        }

        UpdateAncestorCascadeStates();
    }

    /// <summary>
    /// Recursively checks or unchecks <paramref name="node"/> and all enabled descendants.
    /// </summary>
    /// <param name="node">
    /// Subtree root node.
    /// </param>
    /// <param name="isChecked">
    /// Target check state.
    /// </param>
    private void SetSubtreeChecked(NaiveTreeSelectOption node, bool isChecked)
    {
        if (!node.Disabled && !node.CheckboxDisabled)
        {
            if (isChecked)
            {
                _checkedKeys.Add(node.Key);
            }
            else
            {
                _checkedKeys.Remove(node.Key);
            }
        }

        for (int i = 0; i < node.Children.Count; i++)
        {
            SetSubtreeChecked(node.Children[i], isChecked);
        }
    }

    /// <summary>
    /// Recomputes parent checked keys and <see cref="_indeterminateKeys"/> in a single bottom-up pass so a parent
    /// is checked iff all of its checkable children are checked, and indeterminate iff unchecked with any checked descendant.
    /// </summary>
    private void UpdateAncestorCascadeStates()
    {
        _indeterminateKeys.Clear();
        for (int i = 0; i < _options.Count; i++)
        {
            UpdateNodeCascadeStateRecursive(_options[i]);
        }

        _indeterminateDirty = false;
    }

    /// <summary>
    /// Recursively updates a single subtree's parent check and indeterminate status bottom-up.
    /// </summary>
    /// <param name="node">
    /// Node to evaluate.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="node"/> or any of its descendants is checked.
    /// </returns>
    private bool UpdateNodeCascadeStateRecursive(NaiveTreeSelectOption node)
    {
        if (!node.HasChildren)
        {
            return _checkedKeys.Contains(node.Key);
        }

        bool hasCheckableChild = false;
        bool allCheckableChildrenChecked = true;
        bool hasAnyCheckedDescendant = false;
        for (int i = 0; i < node.Children.Count; i++)
        {
            NaiveTreeSelectOption child = node.Children[i];
            if (UpdateNodeCascadeStateRecursive(child))
            {
                hasAnyCheckedDescendant = true;
            }

            if (child.Disabled || child.CheckboxDisabled)
            {
                continue;
            }

            hasCheckableChild = true;
            if (!_checkedKeys.Contains(child.Key))
            {
                allCheckableChildrenChecked = false;
            }
        }

        if (hasCheckableChild && !node.Disabled && !node.CheckboxDisabled)
        {
            if (allCheckableChildrenChecked)
            {
                _checkedKeys.Add(node.Key);
            }
            else
            {
                _checkedKeys.Remove(node.Key);
            }
        }

        bool isSelfChecked = _checkedKeys.Contains(node.Key);
        if (!isSelfChecked && hasAnyCheckedDescendant)
        {
            _indeterminateKeys.Add(node.Key);
        }

        return isSelfChecked || hasAnyCheckedDescendant;
    }

    /// <summary>
    /// Rebuilds <see cref="_indeterminateKeys"/> lazily in O(N) whenever <see cref="_indeterminateDirty"/> is set.
    /// </summary>
    private void EnsureIndeterminateStates()
    {
        if (!_indeterminateDirty)
        {
            return;
        }

        _indeterminateKeys.Clear();
        if (_isMultiple && _isCascade && _checkedKeys.Count > 0)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                ComputeIndeterminateRecursive(_options[i]);
            }
        }

        _indeterminateDirty = false;
    }

    /// <summary>
    /// Populates <see cref="_indeterminateKeys"/> for unchecked ancestors with at least one checked descendant.
    /// </summary>
    /// <param name="node">
    /// Subtree root to inspect.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="node"/> or any descendant is checked.
    /// </returns>
    private bool ComputeIndeterminateRecursive(NaiveTreeSelectOption node)
    {
        bool hasAnyCheckedDescendant = false;
        for (int i = 0; i < node.Children.Count; i++)
        {
            if (ComputeIndeterminateRecursive(node.Children[i]))
            {
                hasAnyCheckedDescendant = true;
            }
        }

        bool isSelfChecked = _checkedKeys.Contains(node.Key);
        if (!isSelfChecked && hasAnyCheckedDescendant)
        {
            _indeterminateKeys.Add(node.Key);
        }

        return isSelfChecked || hasAnyCheckedDescendant;
    }

    /// <summary>
    /// Computes the tri-state checkbox visual state for <paramref name="node"/> in O(1) using cached indeterminate keys.
    /// </summary>
    /// <param name="node">
    /// Target tree node.
    /// </param>
    /// <returns>
    /// <see cref="TreeCheckState.Checked"/>, <see cref="TreeCheckState.Indeterminate"/>, or <see cref="TreeCheckState.Unchecked"/>.
    /// </returns>
    internal TreeCheckState ComputeNodeCheckState(NaiveTreeSelectOption node)
    {
        if (!_isMultiple)
        {
            return string.Equals(_value, node.Key, StringComparison.Ordinal)
                ? TreeCheckState.Checked
                : TreeCheckState.Unchecked;
        }

        if (!_isCascade)
        {
            return _checkedKeys.Contains(node.Key)
                ? TreeCheckState.Checked
                : TreeCheckState.Unchecked;
        }

        if (_checkedKeys.Contains(node.Key))
        {
            return TreeCheckState.Checked;
        }

        EnsureIndeterminateStates();
        return _indeterminateKeys.Contains(node.Key)
            ? TreeCheckState.Indeterminate
            : TreeCheckState.Unchecked;
    }

    /// <summary>
    /// Collects the effective selected keys in tree pre-order according to <see cref="CheckStrategy"/>.
    /// </summary>
    /// <returns>
    /// Ordered list of effective selected keys.
    /// </returns>
    private List<string> ComputeEffectiveSelectedKeys()
    {
        List<string> result = [];
        if (_checkedKeys.Count == 0)
        {
            return result;
        }

        HashSet<string> visited = new(StringComparer.Ordinal);
        CollectEffectiveKeysRecursive(_options, result, visited);

        // Preserve any keys not currently found in Options (e.g. unloaded remote nodes).
        foreach (string key in _checkedKeys)
        {
            if (!visited.Contains(key))
            {
                result.Add(key);
            }
        }

        return result;
    }

    /// <summary>
    /// Recursively collects effective selected keys from <paramref name="nodes"/> honoring <see cref="CheckStrategy"/>.
    /// </summary>
    /// <param name="nodes">
    /// Sibling node list.
    /// </param>
    /// <param name="output">
    /// Accumulated effective key list.
    /// </param>
    /// <param name="visited">
    /// Tracks all known tree keys encountered during traversal.
    /// </param>
    private void CollectEffectiveKeysRecursive(
        IReadOnlyList<NaiveTreeSelectOption> nodes,
        List<string> output,
        HashSet<string> visited
    )
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            NaiveTreeSelectOption node = nodes[i];
            visited.Add(node.Key);
            bool isChecked = _checkedKeys.Contains(node.Key);

            switch (_checkStrategy)
            {
                case NaiveTreeSelectCheckStrategy.Parent:
                    if (isChecked)
                    {
                        output.Add(node.Key);
                        MarkSubtreeVisited(node.Children, visited);
                    }
                    else if (node.HasChildren)
                    {
                        CollectEffectiveKeysRecursive(node.Children, output, visited);
                    }

                    break;

                case NaiveTreeSelectCheckStrategy.Child:
                    if (!node.HasChildren)
                    {
                        if (isChecked)
                        {
                            output.Add(node.Key);
                        }
                    }
                    else
                    {
                        CollectEffectiveKeysRecursive(node.Children, output, visited);
                    }

                    break;

                default:
                    if (isChecked)
                    {
                        output.Add(node.Key);
                    }

                    if (node.HasChildren)
                    {
                        CollectEffectiveKeysRecursive(node.Children, output, visited);
                    }

                    break;
            }
        }
    }

    /// <summary>
    /// Marks all keys inside <paramref name="nodes"/> as visited so collapsed parent selections are not re-emitted as orphans.
    /// </summary>
    /// <param name="nodes">
    /// Descendant node list.
    /// </param>
    /// <param name="visited">
    /// Visited key set.
    /// </param>
    private static void MarkSubtreeVisited(
        IReadOnlyList<NaiveTreeSelectOption> nodes,
        HashSet<string> visited
    )
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            visited.Add(nodes[i].Key);
            if (nodes[i].HasChildren)
            {
                MarkSubtreeVisited(nodes[i].Children, visited);
            }
        }
    }

    /// <summary>
    /// Rebuilds <see cref="_visibleRows"/> from the current tree options, expansion sets, and active filter text.
    /// </summary>
    private void RebuildVisibleRows()
    {
        string query = _isFilterable ? (_filterInput.Text ?? string.Empty).Trim() : string.Empty;
        List<FlattenedTreeRow> rows = BuildFlattenedRows(
            query,
            out HashSet<string> visibleKeys,
            out HashSet<string> autoExpanded
        );

        _filteredVisibleKeys.Clear();
        foreach (string key in visibleKeys)
        {
            _filteredVisibleKeys.Add(key);
        }

        _filterAutoExpandedKeys.Clear();
        foreach (string key in autoExpanded)
        {
            _filterAutoExpandedKeys.Add(key);
        }

        _visibleRows.Clear();
        _visibleRows.AddRange(rows);
    }

    /// <summary>
    /// Builds flattened visible tree rows for <paramref name="query"/> without mutating control state.
    /// </summary>
    /// <param name="query">
    /// Trimmed filter text.
    /// </param>
    /// <param name="visibleKeys">
    /// Outputs visible node keys when filtering is active.
    /// </param>
    /// <param name="autoExpandedKeys">
    /// Outputs ancestor branch keys auto-expanded by matching descendants.
    /// </param>
    /// <returns>
    /// Flattened visible tree rows.
    /// </returns>
    private List<FlattenedTreeRow> BuildFlattenedRows(
        string query,
        out HashSet<string> visibleKeys,
        out HashSet<string> autoExpandedKeys
    )
    {
        visibleKeys = new HashSet<string>(StringComparer.Ordinal);
        autoExpandedKeys = new HashSet<string>(StringComparer.Ordinal);
        bool filtering = !string.IsNullOrEmpty(query);

        if (filtering)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                CollectFilterMatches(_options[i], query, visibleKeys, autoExpandedKeys);
            }
        }

        List<FlattenedTreeRow> rows = [];
        FlattenRecursive(
            _options,
            depth: 0,
            parentKey: null,
            filtering,
            visibleKeys,
            autoExpandedKeys,
            rows
        );
        return rows;
    }

    /// <summary>
    /// Evaluates whether <paramref name="node"/> or any descendant matches <paramref name="query"/>.
    /// </summary>
    /// <param name="node">
    /// Candidate node.
    /// </param>
    /// <param name="query">
    /// Non-empty filter string.
    /// </param>
    /// <param name="visibleKeys">
    /// Set receiving keys of visible nodes.
    /// </param>
    /// <param name="autoExpandedKeys">
    /// Set receiving keys of ancestors with matching descendants.
    /// </param>
    /// <returns>
    /// <c>true</c> if this node or any descendant matched.
    /// </returns>
    private bool CollectFilterMatches(
        NaiveTreeSelectOption node,
        string query,
        HashSet<string> visibleKeys,
        HashSet<string> autoExpandedKeys
    )
    {
        bool selfMatch = _filter is not null
            ? _filter(query, node)
            : FormatNodeLabel(node).Contains(query, StringComparison.OrdinalIgnoreCase);

        bool childMatched = false;
        for (int i = 0; i < node.Children.Count; i++)
        {
            if (CollectFilterMatches(node.Children[i], query, visibleKeys, autoExpandedKeys))
            {
                childMatched = true;
            }
        }

        if (selfMatch || childMatched)
        {
            visibleKeys.Add(node.Key);
            if (childMatched)
            {
                autoExpandedKeys.Add(node.Key);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Flattens expanded visible tree branches into an ordered row list.
    /// </summary>
    /// <param name="nodes">
    /// Current sibling node list.
    /// </param>
    /// <param name="depth">
    /// Zero-based indentation depth.
    /// </param>
    /// <param name="parentKey">
    /// Enclosing parent key, or <c>null</c> at root.
    /// </param>
    /// <param name="filtering">
    /// Whether filter matching is active.
    /// </param>
    /// <param name="visibleKeys">
    /// Filtered visible key set.
    /// </param>
    /// <param name="autoExpandedKeys">
    /// Auto-expanded ancestor key set during filtering.
    /// </param>
    /// <param name="rows">
    /// Destination flattened row list.
    /// </param>
    private void FlattenRecursive(
        IReadOnlyList<NaiveTreeSelectOption> nodes,
        int depth,
        string? parentKey,
        bool filtering,
        HashSet<string> visibleKeys,
        HashSet<string> autoExpandedKeys,
        List<FlattenedTreeRow> rows
    )
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            NaiveTreeSelectOption node = nodes[i];
            if (filtering && !visibleKeys.Contains(node.Key))
            {
                continue;
            }

            bool isExpanded =
                _expandedKeys.Contains(node.Key)
                || (filtering && autoExpandedKeys.Contains(node.Key));
            rows.Add(new FlattenedTreeRow(node, depth, parentKey, isExpanded));

            if (isExpanded && node.HasChildren)
            {
                FlattenRecursive(
                    node.Children,
                    depth + 1,
                    node.Key,
                    filtering,
                    visibleKeys,
                    autoExpandedKeys,
                    rows
                );
            }
        }
    }

    /// <summary>
    /// Rebuilds the dropdown popup layout (header, scrollable tree or empty state, and footer action bar) and anchors it cleanly.
    /// </summary>
    /// <param name="window">
    /// Hosting window.
    /// </param>
    private void RebuildPopupStructure(Window window)
    {
        if (
            _activePopupSurface is null
            || _activePopupRootStack is null
            || _activeScrollViewer is null
        )
        {
            return;
        }

        _activeHeaderHost.Content = null;
        _activeActionHost.Content = null;
        _activeEmptyHost.Content = null;
        _activePopupRootStack.Clear();
        _activeScrollViewer.Content = null;

        if (_activeTreeList is not null)
        {
            NaiveSpinClock.Unsubscribe(_activeTreeList);
            _activeTreeList = null;
        }

        double triggerWidth =
            Bounds.Width > 0.0 ? Bounds.Width : (double.IsNaN(Width) ? 260.0 : Width);
        double popupWidth = _popupWidth ?? Math.Max(triggerWidth, 240.0);

        if (_headerContent is not null)
        {
            _activeHeaderHost.Content = _headerContent;
            _activePopupRootStack.Add(_activeHeaderHost);
            _activePopupRootStack.Add(
                new NaiveDivider
                {
                    Height = 1.0,
                    Margin = new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                }
            );
        }

        double headerEst = _headerContent is not null ? 38.0 : 0.0;
        double actionEst = _actionContent is not null ? 42.0 : 0.0;
        double availableVertical = ComputeAvailablePopupHeight(window) - headerEst - actionEst;
        double listMaxHeight = Math.Clamp(availableVertical, 88.0, _maxPopupHeight);

        if (_visibleRows.Count == 0)
        {
            Element emptyVisual = _emptyContent
                ?? new TextBlock
                {
                    Text = NaiveI18n.Current.NoData,
                    FontSize = 13.0,
                    Foreground = NaiveTheme.ResolvePalette(Theme).Text3,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 20, 12, 20),
                };
            _activeEmptyHost.Content = emptyVisual;
            _activeScrollViewer.MaxHeight = listMaxHeight;
            _activeScrollViewer.Content = _activeEmptyHost;
        }
        else
        {
            NaiveTreeSelectTreeList treeList = new(this);
            _activeTreeList = treeList;
            if (_loadingKeys.Count > 0)
            {
                NaiveSpinClock.Subscribe(treeList);
            }

            _activeScrollViewer.MaxHeight = listMaxHeight;
            _activeScrollViewer.Content = treeList;
        }

        _activePopupRootStack.Add(_activeScrollViewer);

        if (_actionContent is not null)
        {
            _activePopupRootStack.Add(
                new NaiveDivider
                {
                    Height = 1.0,
                    Margin = new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                }
            );
            _activeActionHost.Content = _actionContent;
            _activePopupRootStack.Add(_activeActionHost);
        }

        _activePopupSurface.Width = popupWidth;
        double estimatedHeight = EstimatePopupHeight(
            popupWidth,
            listMaxHeight,
            headerEst,
            actionEst
        );
        _activePopupSurface.Margin = ComputePopupMargin(window, popupWidth, estimatedHeight);
    }

    /// <summary>
    /// Refreshes the open popup's visible rows and optional anchor position without closing it.
    /// </summary>
    /// <param name="reposition">
    /// Whether to recalculate popup geometry and placement.
    /// </param>
    private void RefreshOpenPopup(bool reposition)
    {
        if (!IsOpen || _hostWindow is null)
        {
            return;
        }

        RebuildVisibleRows();
        if (_highlightedIndex >= _visibleRows.Count)
        {
            _highlightedIndex = _visibleRows.Count - 1;
        }

        if (reposition || _activeTreeList is null || _visibleRows.Count == 0)
        {
            RebuildPopupStructure(_hostWindow);
        }
        else
        {
            _activeTreeList.InvalidateMeasure();
            _activeTreeList.InvalidateVisual();
        }
    }

    /// <summary>
    /// Rebuilds the trigger display content (single label, inline filter box, or multiple removable tags).
    /// </summary>
    private void RebuildTriggerContent()
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double fontSize = metrics.GetFontSize(_treeSelectSize);
        bool enabled = IsEffectivelyEnabled;

        if (!_isMultiple)
        {
            string? selectedText = SelectedOption is { } opt ? GetDisplayLabel(opt) : null;

            if (_isFilterable && IsOpen)
            {
                _filterInput.Placeholder = selectedText ?? Placeholder;
                _filterInput.FontSize = fontSize;
                _triggerContentHost.Content = _filterInput;
                return;
            }

            TextBlock textBlock = new()
            {
                Text = selectedText ?? Placeholder,
                FontSize = fontSize,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground =
                    !enabled ? palette.TextDisabled
                    : selectedText is not null ? palette.Text2
                    : palette.Placeholder,
            };
            _triggerContentHost.Content = textBlock;
            return;
        }

        // Multiple-selection mode with removable tags and optional inline filter input.
        IReadOnlyList<NaiveTreeSelectOption> selected = SelectedOptions;
        if (selected.Count == 0 && !(_isFilterable && IsOpen))
        {
            TextBlock placeholderBlock = new()
            {
                Text = Placeholder,
                FontSize = fontSize,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = enabled ? palette.Placeholder : palette.TextDisabled,
            };
            _triggerContentHost.Content = placeholderBlock;
            return;
        }

        int cap = ResolveEffectiveTagCap(selected.Count);
        int visibleCount = Math.Min(selected.Count, cap);
        int hiddenCount = selected.Count - visibleCount;

        Panel container = _isMaxTagCountResponsive
            ? new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4.0,
                VerticalAlignment = VerticalAlignment.Center,
            }
            : new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4.0,
                VerticalAlignment = VerticalAlignment.Center,
            };

        for (int i = 0; i < visibleCount; i++)
        {
            NaiveTreeSelectOption opt = selected[i];
            if (_renderTag is not null)
            {
                string keyCopy = opt.Key;
                container.Add(_renderTag(opt, () => RemoveValue(keyCopy)));
            }
            else
            {
                container.Add(CreateSelectionTagChip(opt, enabled));
            }
        }

        if (hiddenCount > 0)
        {
            container.Add(CreateOverflowTagChip(hiddenCount, enabled));
        }

        if (_isFilterable && IsOpen)
        {
            _filterInput.Placeholder = selected.Count == 0 ? Placeholder : string.Empty;
            _filterInput.FontSize = fontSize;
            _filterInput.MinWidth = 48.0;
            _filterInput.Width = 72.0;
            container.Add(_filterInput);
        }

        _triggerContentHost.Content = container;
    }

    /// <summary>
    /// Creates a calibrated removable tag chip for a selected tree node in multiple mode.
    /// </summary>
    /// <param name="option">
    /// Selected node option.
    /// </param>
    /// <param name="enabled">
    /// Whether the tree selector is enabled.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveTag"/> element.
    /// </returns>
    private NaiveTag CreateSelectionTagChip(NaiveTreeSelectOption option, bool enabled)
    {
        NaiveSize tagSize = MapControlSizeToTagSize(_treeSelectSize);
        NaiveTag chip = new NaiveTag(GetDisplayLabel(option), NaiveStatus.Default)
            .SetSize(tagSize)
            .Closable(enabled)
            .Disabled(!enabled);
        chip.Height = GetCalibratedChipHeight(_treeSelectSize);
        chip.MaxWidth = 170.0;
        string keyCopy = option.Key;
        chip.Closed += () => RemoveValue(keyCopy);
        return chip;
    }

    /// <summary>
    /// Creates a compact <c>+N</c> overflow badge representing collapsed tags.
    /// </summary>
    /// <param name="hiddenCount">
    /// Number of collapsed tags.
    /// </param>
    /// <param name="enabled">
    /// Whether the tree selector is enabled.
    /// </param>
    /// <returns>
    /// Configured overflow <see cref="NaiveTag"/>.
    /// </returns>
    private NaiveTag CreateOverflowTagChip(int hiddenCount, bool enabled)
    {
        NaiveSize tagSize = MapControlSizeToTagSize(_treeSelectSize);
        NaiveTag chip = new NaiveTag($"+{hiddenCount}", NaiveStatus.Default)
            .SetSize(tagSize)
            .Disabled(!enabled);
        chip.Height = GetCalibratedChipHeight(_treeSelectSize);
        return chip;
    }

    /// <summary>
    /// Synchronizes trailing slot content among loading spinner, hover clear button, search icon, and chevron.
    /// </summary>
    private void UpdateTrailingIndicator()
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        bool enabled = IsEffectivelyEnabled;

        if (_isLoading)
        {
            _loadingIcon.ColorOverride = palette.Primary;
            _trailingHost.Content = _loadingIcon;
            _trailingHost.IsVisible = true;
            return;
        }

        if (_isClearable && enabled && IsMouseOver && HasSelection())
        {
            _trailingHost.Content = _clearButton;
            _trailingHost.IsVisible = true;
            return;
        }

        _arrowIcon.Kind =
            IsOpen && _isFilterable ? NaiveIconKind.Search
            : IsOpen ? NaiveIconKind.ChevronUp
            : NaiveIconKind.ChevronDown;
        _arrowIcon.ColorOverride = enabled ? palette.Text3 : palette.TextDisabled;
        _trailingHost.Content = _arrowIcon;
        _trailingHost.IsVisible = true;
    }

    /// <summary>
    /// Applies NaiveUI calibrated height/min-height, padding, and typography sizing for <see cref="TreeSelectSize"/>.
    /// </summary>
    private void ApplySizeMetrics()
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double h = metrics.GetControlHeight(_treeSelectSize);
        double fontSize = metrics.GetFontSize(_treeSelectSize);
        _filterInput.FontSize = fontSize;

        if (_isMultiple && !_isMaxTagCountResponsive)
        {
            double vPad = _treeSelectSize switch
            {
                NaiveSize.Tiny => 2.0,
                NaiveSize.Small => 3.0,
                NaiveSize.Large => 6.0,
                _ => 5.0,
            };
            MinHeight = h;
            Height = double.NaN;
            Padding = new Thickness(10.0, vPad, 8.0, vPad);
        }
        else
        {
            MinHeight = 0.0;
            Height = h;
            Padding = new Thickness(10.0, 0.0, 8.0, 0.0);
        }
    }

    /// <summary>
    /// Synchronizes palette-dependent icon tints with the active theme.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _loadingIcon.ColorOverride = palette.Primary;
        _arrowIcon.ColorOverride = IsEffectivelyEnabled ? palette.Text3 : palette.TextDisabled;
    }

    /// <summary>
    /// Recomputes single-row responsive tag capacity based on arranged control width.
    /// </summary>
    private void RecomputeResponsiveTagLimit()
    {
        if (!_isMultiple || !_isMaxTagCountResponsive)
        {
            _responsiveVisibleTagLimit = int.MaxValue;
            return;
        }

        IReadOnlyList<NaiveTreeSelectOption> selected = SelectedOptions;
        if (selected.Count == 0)
        {
            _responsiveVisibleTagLimit = int.MaxValue;
            return;
        }

        double totalWidth =
            Bounds.Width > 0.0 ? Bounds.Width : (double.IsNaN(Width) ? 260.0 : Width);
        double available = Math.Max(
            40.0,
            totalWidth - 46.0 - (_isFilterable && IsOpen ? 76.0 : 0.0)
        );
        double used = 0.0;
        int fitCount = 0;

        for (int i = 0; i < selected.Count; i++)
        {
            string label = GetDisplayLabel(selected[i]);
            double chipW = Math.Min(170.0, MeasureTextWidthSafe(label, 12.0) + 34.0);
            double overflowReserve = i < selected.Count - 1 ? 42.0 : 0.0;
            double gap = fitCount > 0 ? 4.0 : 0.0;

            if (used + gap + chipW + overflowReserve <= available || fitCount == 0)
            {
                used += gap + chipW;
                fitCount++;
            }
            else
            {
                break;
            }
        }

        _responsiveVisibleTagLimit = Math.Max(1, fitCount);
    }

    /// <summary>
    /// Coalesces a deferred responsive tag rebuild outside the layout arrange pass.
    /// </summary>
    private void QueueResponsiveTagRebuild()
    {
        if (_responsiveRebuildQueued)
        {
            return;
        }

        _responsiveRebuildQueued = true;
        if (Application.IsRunning)
        {
            Application.Current.Dispatcher?.BeginInvoke(() =>
            {
                _responsiveRebuildQueued = false;
                RecomputeResponsiveTagLimit();
                RebuildTriggerContent();
            });
        }
        else
        {
            _responsiveRebuildQueued = false;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Resolves the maximum number of tag chips shown before collapsing remaining selections to <c>+N</c>.
    /// </summary>
    /// <param name="totalCount">
    /// Total number of selected items.
    /// </param>
    /// <returns>
    /// Visible tag limit.
    /// </returns>
    private int ResolveEffectiveTagCap(int totalCount)
    {
        if (_isMaxTagCountResponsive)
        {
            return Math.Min(totalCount, _responsiveVisibleTagLimit);
        }

        if (_maxTagCount.HasValue)
        {
            return Math.Min(totalCount, _maxTagCount.Value);
        }

        return totalCount;
    }

    /// <summary>
    /// Handles inline filter box text edits by updating visible filtered tree rows and raising <see cref="SearchChanged"/>.
    /// </summary>
    /// <param name="text">
    /// Updated query string.
    /// </param>
    private void HandleFilterTextChanged(string text)
    {
        if (_suppressFilterTextChanged)
        {
            return;
        }

        SearchChanged?.Invoke(text ?? string.Empty);
        if (!IsOpen && _isFilterable && IsEffectivelyEnabled)
        {
            Open();
            return;
        }

        RefreshOpenPopup(reposition: true);
    }

    /// <summary>
    /// Tracks inline filter focus entry and refreshes focus border styling.
    /// </summary>
    private void HandleFilterGotFocus()
    {
        _isFilterFocused = true;
        InvalidateVisual();
    }

    /// <summary>
    /// Tracks inline filter focus exit and refreshes focus border styling.
    /// </summary>
    private void HandleFilterLostFocus()
    {
        _isFilterFocused = false;
        InvalidateVisual();
    }

    /// <summary>
    /// Routes keyboard navigation keys pressed inside the inline filter <see cref="TextBox"/> to the tree popup.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    private void HandleFilterKeyDown(KeyEventArgs e)
    {
        if (HandleNavigationKey(e.Key))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Clears the inline filter query without re-triggering open behavior.
    /// </summary>
    /// <param name="notifySearch">
    /// Whether to notify <see cref="SearchChanged"/> with an empty string.
    /// </param>
    private void ResetFilterQuery(bool notifySearch)
    {
        _suppressFilterTextChanged = true;
        try
        {
            _filterInput.Text = string.Empty;
        }
        finally
        {
            _suppressFilterTextChanged = false;
        }

        _filterAutoExpandedKeys.Clear();
        _filteredVisibleKeys.Clear();
        if (notifySearch)
        {
            SearchChanged?.Invoke(string.Empty);
        }
    }

    /// <summary>
    /// Initializes <see cref="_highlightedIndex"/> to the currently selected node if visible.
    /// </summary>
    private void SyncInitialHighlight()
    {
        if (_visibleRows.Count == 0)
        {
            _highlightedIndex = -1;
            return;
        }

        string? targetKey = _isMultiple ? Values.FirstOrDefault() : _value;
        if (targetKey is not null)
        {
            int idx = _visibleRows.FindIndex(r =>
                string.Equals(r.Option.Key, targetKey, StringComparison.Ordinal)
            );
            if (idx >= 0)
            {
                _highlightedIndex = idx;
                return;
            }
        }

        _highlightedIndex = 0;
    }

    /// <summary>
    /// Ensures the keyboard-highlighted tree row is scrolled into view inside the popup <see cref="ScrollViewer"/>.
    /// </summary>
    /// <param name="window">
    /// Hosting window.
    /// </param>
    private void ScrollHighlightedIntoView(Window window)
    {
        if (
            _activeScrollViewer is null
            || _highlightedIndex < 0
            || _highlightedIndex >= _visibleRows.Count
        )
        {
            return;
        }

        if (Application.IsRunning && _isAttached)
        {
            window.PerformLayout();
        }

        double rowTop = _highlightedIndex * NaiveTreeSelectTreeList.RowHeight;
        double rowBottom = rowTop + NaiveTreeSelectTreeList.RowHeight;
        double currentOffset = _activeScrollViewer.VerticalOffset;
        double viewportH = _activeScrollViewer.ViewportHeight;
        if (viewportH <= 0.0)
        {
            return;
        }

        if (rowTop < currentOffset)
        {
            _activeScrollViewer.SetScrollOffsets(0.0, rowTop);
        }
        else if (rowBottom > currentOffset + viewportH)
        {
            _activeScrollViewer.SetScrollOffsets(0.0, Math.Max(0.0, rowBottom - viewportH));
        }
    }

    /// <summary>
    /// Starts the smooth NaiveUI VSync dropdown reveal slide animation.
    /// </summary>
    /// <param name="surface">
    /// Popup surface to animate.
    /// </param>
    /// <param name="finalMargin">
    /// Final anchored margin.
    /// </param>
    /// <param name="opensUpward">
    /// Whether the popup opens above the trigger.
    /// </param>
    private void AnimatePopupReveal(
        NaiveTreeSelectPopupSurface surface,
        Thickness finalMargin,
        bool opensUpward
    )
    {
        StopOpenAnimation();
        if (!Application.IsRunning || !_isAttached)
        {
            surface.Margin = finalMargin;
            return;
        }

        double startDy = opensUpward ? 6.0 : -6.0;
        AnimationClock clock = new(TimeSpan.FromMilliseconds(150), EnterEasing)
        {
            TickCallback = p =>
            {
                double t = Math.Clamp(p, 0.0, 1.0);
                double dy = startDy * (1.0 - t);
                surface.Margin = new Thickness(
                    finalMargin.Left,
                    finalMargin.Top + dy,
                    finalMargin.Right,
                    finalMargin.Bottom
                );
            },
            CompletedCallback = () =>
            {
                surface.Margin = finalMargin;
                _openClock = null;
            },
        };
        _openClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops any active popup reveal animation clock.
    /// </summary>
    private void StopOpenAnimation()
    {
        if (_openClock is not null)
        {
            _openClock.Stop();
            _openClock = null;
        }
    }

    /// <summary>
    /// Computes available vertical window clearance on the preferred popup side.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <returns>
    /// Available vertical height in DIPs.
    /// </returns>
    private double ComputeAvailablePopupHeight(Window window)
    {
        double winH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;
        double below = Math.Max(0.0, winH - Bounds.Bottom - 16.0);
        double above = Math.Max(0.0, Bounds.Y - 16.0);
        return Math.Max(below, above);
    }

    /// <summary>
    /// Estimates total popup height combining header, scrollable tree list, and footer action bar.
    /// </summary>
    /// <param name="popupWidth">
    /// Popup width in DIPs.
    /// </param>
    /// <param name="listMaxHeight">
    /// Clamped list max height.
    /// </param>
    /// <param name="headerEst">
    /// Estimated header height.
    /// </param>
    /// <param name="actionEst">
    /// Estimated action footer height.
    /// </param>
    /// <returns>
    /// Estimated total popup height in DIPs.
    /// </returns>
    private double EstimatePopupHeight(
        double popupWidth,
        double listMaxHeight,
        double headerEst,
        double actionEst
    )
    {
        double contentH =
            _visibleRows.Count == 0
                ? 68.0
                : Math.Min(
                    listMaxHeight,
                    _visibleRows.Count * NaiveTreeSelectTreeList.RowHeight + 8.0
                );

        if (_activePopupRootStack is not null)
        {
            try
            {
                _activePopupRootStack.Measure(new Size(popupWidth, double.PositiveInfinity));
                if (_activePopupRootStack.DesiredSize.Height > 0.0)
                {
                    return Math.Min(
                        _activePopupRootStack.DesiredSize.Height + 2.0,
                        listMaxHeight + headerEst + actionEst + 12.0
                    );
                }
            }
            catch (InvalidOperationException)
            {
                // Headless test fallback when no graphics backend is registered.
            }
        }

        return contentH + headerEst + actionEst + 4.0;
    }

    /// <summary>
    /// Determines whether the dropdown popup should open above the trigger given current window clearance.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <returns>
    /// <c>true</c> if the popup opens above the trigger; <c>false</c> if below.
    /// </returns>
    private bool ComputePopupOpensUpward(Window window)
    {
        double winH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;
        double below = winH - Bounds.Bottom - 12.0;
        double above = Bounds.Y - 12.0;
        bool preferTop =
            _placement is NaiveTreeSelectPlacement.TopStart or NaiveTreeSelectPlacement.TopEnd;

        if (preferTop)
        {
            return above >= 140.0 || above >= below;
        }

        return below < 140.0 && above > below;
    }

    /// <summary>
    /// Computes clamped top-left <see cref="Thickness"/> margin positioning the popup cleanly inside <paramref name="window"/>.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <param name="popupWidth">
    /// Popup width in DIPs.
    /// </param>
    /// <param name="estimatedHeight">
    /// Estimated popup height in DIPs.
    /// </param>
    /// <returns>
    /// Anchored margin inside <see cref="OverlayLayer"/>.
    /// </returns>
    private Thickness ComputePopupMargin(Window window, double popupWidth, double estimatedHeight)
    {
        double winW = window.ClientSize.Width > 0.0 ? window.ClientSize.Width : 1024.0;
        double winH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;

        bool alignEnd =
            _placement is NaiveTreeSelectPlacement.BottomEnd or NaiveTreeSelectPlacement.TopEnd;
        double rawLeft = alignEnd ? Bounds.Right - popupWidth : Bounds.X;
        double left = Math.Clamp(rawLeft, 8.0, Math.Max(8.0, winW - popupWidth - 8.0));

        bool opensUpward = ComputePopupOpensUpward(window);
        double rawTop = opensUpward ? Bounds.Y - estimatedHeight - 4.0 : Bounds.Bottom + 4.0;
        double top = Math.Clamp(rawTop, 8.0, Math.Max(8.0, winH - estimatedHeight - 8.0));

        return new Thickness(left, top, 0.0, 0.0);
    }

    /// <summary>
    /// Returns whether any node is currently selected.
    /// </summary>
    /// <returns>
    /// <c>true</c> if at least one selection is active.
    /// </returns>
    private bool HasSelection() => _isMultiple ? _checkedKeys.Count > 0 : _value is not null;

    /// <summary>
    /// Returns whether <paramref name="key"/> is currently expanded (explicitly or transiently via filtering).
    /// </summary>
    /// <param name="key">
    /// Branch node key.
    /// </param>
    /// <returns>
    /// <c>true</c> if expanded.
    /// </returns>
    private bool IsNodeEffectivelyExpanded(string key) =>
        _expandedKeys.Contains(key) || _filterAutoExpandedKeys.Contains(key);

    /// <summary>
    /// Formats a single node's own label using <see cref="FormatLabel"/> or <see cref="NaiveTreeSelectOption.Label"/>.
    /// </summary>
    /// <param name="option">
    /// Target option.
    /// </param>
    /// <returns>
    /// Node label text.
    /// </returns>
    internal string FormatNodeLabel(NaiveTreeSelectOption option) =>
        _formatLabel is not null ? (_formatLabel(option) ?? string.Empty) : option.Label;

    /// <summary>
    /// Rebuilds <see cref="_optionIndex"/> in pre-order across <see cref="_options"/> so key lookups run in O(1).
    /// </summary>
    private void RebuildOptionIndex()
    {
        _optionIndex.Clear();
        IndexOptionsRecursive(_options);
    }

    /// <summary>
    /// Recursively inserts nodes from <paramref name="nodes"/> into <see cref="_optionIndex"/>, preserving first-match-wins precedence.
    /// </summary>
    /// <param name="nodes">
    /// Sibling node list to index.
    /// </param>
    private void IndexOptionsRecursive(IReadOnlyList<NaiveTreeSelectOption> nodes)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            NaiveTreeSelectOption node = nodes[i];
            _optionIndex.TryAdd(node.Key, node);
            if (node.HasChildren)
            {
                IndexOptionsRecursive(node.Children);
            }
        }
    }

    /// <summary>
    /// Locates an option by key across <see cref="_options"/> in O(1) via <see cref="_optionIndex"/>.
    /// </summary>
    /// <param name="key">
    /// Node key to search for.
    /// </param>
    /// <returns>
    /// Matching <see cref="NaiveTreeSelectOption"/>, or <c>null</c>.
    /// </returns>
    private NaiveTreeSelectOption? FindOptionByKey(string key) =>
        _optionIndex.TryGetValue(key, out NaiveTreeSelectOption? node) ? node : null;

    /// <summary>
    /// Recursively builds the root-to-node option path for <paramref name="key"/>.
    /// </summary>
    /// <param name="nodes">
    /// Sibling node list.
    /// </param>
    /// <param name="key">
    /// Target node key.
    /// </param>
    /// <param name="path">
    /// Output list populated with ancestor options followed by the target node.
    /// </param>
    /// <returns>
    /// <c>true</c> if the key was located.
    /// </returns>
    private static bool FindPathByKey(
        IReadOnlyList<NaiveTreeSelectOption> nodes,
        string key,
        List<NaiveTreeSelectOption> path
    )
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            NaiveTreeSelectOption node = nodes[i];
            path.Add(node);
            if (string.Equals(node.Key, key, StringComparison.Ordinal))
            {
                return true;
            }

            if (node.HasChildren && FindPathByKey(node.Children, key, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    /// <summary>
    /// Recursively adds every expandable node key to <see cref="_expandedKeys"/>.
    /// </summary>
    /// <param name="nodes">
    /// Sibling node list.
    /// </param>
    /// <param name="changed">
    /// Set to <c>true</c> if any new key was added.
    /// </param>
    private void CollectExpandableKeys(IReadOnlyList<NaiveTreeSelectOption> nodes, ref bool changed)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            NaiveTreeSelectOption node = nodes[i];
            if (node.HasChildren)
            {
                if (_expandedKeys.Add(node.Key))
                {
                    changed = true;
                }

                CollectExpandableKeys(node.Children, ref changed);
            }
        }
    }

    /// <summary>
    /// Resolves the border/halo accent color for the current <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Semantic accent color.
    /// </returns>
    private Color ResolveAccentColor(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            NaiveStatus.Info => palette.Info,
            _ => palette.Primary,
        };

    /// <summary>
    /// Resolves the hovered border accent color for the current <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Semantic hover border color.
    /// </returns>
    private Color ResolveHoverColor(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.WarningHover,
            NaiveStatus.Error => palette.ErrorHover,
            NaiveStatus.Success => palette.SuccessHover,
            NaiveStatus.Info => palette.InfoHover,
            _ => palette.BorderHover,
        };

    /// <summary>
    /// Maps a selector size tier to the calibrated <see cref="NaiveTag"/> size tier.
    /// </summary>
    /// <param name="size">
    /// Selector size tier.
    /// </param>
    /// <returns>
    /// Matching tag size tier.
    /// </returns>
    private static NaiveSize MapControlSizeToTagSize(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => NaiveSize.Small,
            NaiveSize.Small => NaiveSize.Small,
            NaiveSize.Large => NaiveSize.Medium,
            _ => NaiveSize.Small,
        };

    /// <summary>
    /// Returns the calibrated tag chip height matching NaiveUI select heights cleanly without row jump.
    /// </summary>
    /// <param name="size">
    /// Selector size tier.
    /// </param>
    /// <returns>
    /// Tag chip height in DIPs.
    /// </returns>
    private static double GetCalibratedChipHeight(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => 18.0,
            NaiveSize.Small => 22.0,
            NaiveSize.Large => 28.0,
            _ => 24.0,
        };

    /// <summary>
    /// Measures single-line text width safely with a headless fallback when no graphics factory is registered.
    /// </summary>
    /// <param name="text">
    /// Text string to measure.
    /// </param>
    /// <param name="fontSize">
    /// Font size in DIPs.
    /// </param>
    /// <returns>
    /// Measured or estimated width in DIPs.
    /// </returns>
    private double MeasureTextWidthSafe(string text, double fontSize)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }

        try
        {
            return NaiveTextDrawing
                .Measure(
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    text,
                    double.PositiveInfinity,
                    fontSize: fontSize,
                    fontWeight: FontWeight.Normal,
                    wrapping: TextWrapping.NoWrap,
                    transient: true
                )
                .Width;
        }
        catch (InvalidOperationException)
        {
            return text.Length * fontSize * 0.65;
        }
    }

    /// <summary>
    /// Represents the tri-state checkbox visual state of a tree node.
    /// </summary>
    internal enum TreeCheckState
    {
        /// <summary>
        /// Node is not checked.
        /// </summary>
        Unchecked,

        /// <summary>
        /// Some but not all checkable descendants are checked.
        /// </summary>
        Indeterminate,

        /// <summary>
        /// Node is checked.
        /// </summary>
        Checked,
    }

    /// <summary>
    /// Flattened visible tree row metadata used by <see cref="NaiveTreeSelectTreeList"/> and keyboard navigation.
    /// </summary>
    /// <param name="Option">
    /// Tree node option.
    /// </param>
    /// <param name="Depth">
    /// Zero-based indentation level.
    /// </param>
    /// <param name="ParentKey">
    /// Key of the enclosing parent node, or <c>null</c> for root nodes.
    /// </param>
    /// <param name="IsExpanded">
    /// Whether this branch is currently expanded.
    /// </param>
    private readonly record struct FlattenedTreeRow(
        NaiveTreeSelectOption Option,
        int Depth,
        string? ParentKey,
        bool IsExpanded
    );

    /// <summary>
    /// Elevated opaque dropdown card surface rendered inside <see cref="OverlayLayer"/>.
    /// </summary>
    private sealed class NaiveTreeSelectPopupSurface : UserControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveTreeSelectPopupSurface"/> class.
        /// </summary>
        internal NaiveTreeSelectPopupSurface()
        {
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Top;
            Padding = new Thickness(1.0);
        }

        /// <summary>
        /// Prevents clicks inside the popup card from bubbling to the dismiss backdrop.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            e.Handled = true;
        }

        /// <summary>
        /// Renders the opaque NaiveUI dropdown surface, elevation drop shadow, and subtle border.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            double radius = NaiveTheme.Metrics.BorderRadius;
            Rect rect = GetSnappedBorderBounds(Bounds);

            context.DrawBoxShadow(rect, radius, 16.0, palette.ShadowColor, 0.0, 4.0);
            context.FillRoundedRectangle(rect, radius, radius, palette.PopoverBackground);
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                palette.IsDark ? Color.FromArgb(24, 255, 255, 255) : palette.Divider,
                1.0,
                strokeInset: true
            );
        }
    }

    /// <summary>
    /// Transparent overlay backdrop that dismisses on outside clicks while allowing clicks inside the trigger bounds to pass through.
    /// </summary>
    private sealed class NaiveTreeSelectOverlayBackdrop : UserControl
    {
        /// <summary>
        /// Returns the trigger control's current window-space bounds.
        /// </summary>
        private readonly Func<Rect> _triggerBoundsProvider;

        /// <summary>
        /// Callback invoked when clicking outside both the popup surface and trigger.
        /// </summary>
        private readonly Action _onDismiss;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveTreeSelectOverlayBackdrop"/> class.
        /// </summary>
        /// <param name="surface">
        /// Positioned popup surface.
        /// </param>
        /// <param name="triggerBoundsProvider">
        /// Delegate returning current trigger bounds.
        /// </param>
        /// <param name="onDismiss">
        /// Dismissal callback.
        /// </param>
        internal NaiveTreeSelectOverlayBackdrop(
            NaiveTreeSelectPopupSurface surface,
            Func<Rect> triggerBoundsProvider,
            Action onDismiss
        )
        {
            _triggerBoundsProvider = triggerBoundsProvider;
            _onDismiss = onDismiss;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            Focusable = false;
            Content = surface;
        }

        /// <summary>
        /// Passes hits inside the trigger bounds straight through so trigger clicks, clear buttons, and inline filtering stay interactive while open.
        /// </summary>
        /// <param name="point">
        /// Window-space hit-test point.
        /// </param>
        /// <returns>
        /// Hit element inside the popup, <c>null</c> inside the trigger, or <c>this</c> elsewhere.
        /// </returns>
        protected override UIElement? OnHitTest(Point point)
        {
            UIElement? inner = base.OnHitTest(point);
            if (inner is not null && !ReferenceEquals(inner, this))
            {
                return inner;
            }

            if (_triggerBoundsProvider().Contains(point))
            {
                return null;
            }

            return this;
        }

        /// <summary>
        /// Dismisses the popup when clicking outside the dropdown and trigger.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!e.Handled)
            {
                e.Handled = true;
                _onDismiss();
            }
        }
    }

    /// <summary>
    /// Stateless focus-free tree list canvas rendering flattened NaiveUI tree rows with expand chevrons,
    /// async spinners, tri-state checkboxes, guide lines, prefix/suffix icons, and selection highlights.
    /// </summary>
    private sealed class NaiveTreeSelectTreeList : Control
    {
        /// <summary>
        /// Standard tree row height in DIPs.
        /// </summary>
        internal const double RowHeight = 32.0;

        /// <summary>
        /// Width of the expand/collapse chevron slot in DIPs.
        /// </summary>
        private const double ChevronSlotWidth = 22.0;

        /// <summary>
        /// Checkbox square dimension in DIPs.
        /// </summary>
        private const double CheckboxSize = 16.0;

        /// <summary>
        /// Owning <see cref="NaiveTreeSelect"/> instance.
        /// </summary>
        private readonly NaiveTreeSelect _owner;

        /// <summary>
        /// Index of the currently hovered tree row, or <c>-1</c>.
        /// </summary>
        private int _hoveredRow = -1;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveTreeSelectTreeList"/> class.
        /// </summary>
        /// <param name="owner">
        /// Owning tree selector.
        /// </param>
        internal NaiveTreeSelectTreeList(NaiveTreeSelect owner)
        {
            _owner = owner;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            Focusable = false;
            Cursor = CursorType.Hand;
        }

        /// <summary>
        /// Measures total height for all visible flattened tree rows.
        /// </summary>
        /// <param name="availableSize">
        /// Available layout space.
        /// </param>
        /// <returns>
        /// Desired size covering all visible rows.
        /// </returns>
        protected override Size MeasureContent(Size availableSize)
        {
            double width = !double.IsInfinity(availableSize.Width) ? availableSize.Width : 240.0;
            double height = _owner._visibleRows.Count * RowHeight;
            return new Size(Math.Max(120.0, width), Math.Max(RowHeight, height));
        }

        /// <summary>
        /// Tracks hovered row index smoothly without mutating layout state.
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

            Point pos = e.GetPosition(this);
            int idx = (int)Math.Floor(pos.Y / RowHeight);
            if (idx < 0 || idx >= _owner._visibleRows.Count)
            {
                idx = -1;
            }

            if (idx != _hoveredRow)
            {
                _hoveredRow = idx;
                if (idx >= 0)
                {
                    _owner._highlightedIndex = idx;
                }

                InvalidateVisual();
            }
        }

        /// <summary>
        /// Clears hover highlight when the pointer exits the tree list.
        /// </summary>
        protected override void OnMouseLeave()
        {
            base.OnMouseLeave();
            if (_hoveredRow >= 0)
            {
                _hoveredRow = -1;
                InvalidateVisual();
            }
        }

        /// <summary>
        /// Routes clicks to the chevron toggle, checkbox toggle, or node row action.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButton.Left || NaiveOverlayAnchorHelper.FindWindow(this) is null)
            {
                return;
            }

            Point localPos = e.GetPosition(this);
            int idx = (int)Math.Floor(localPos.Y / RowHeight);
            if (idx < 0 || idx >= _owner._visibleRows.Count)
            {
                return;
            }

            FlattenedTreeRow row = _owner._visibleRows[idx];
            e.Handled = true;

            double rowLeft = 4.0 + row.Depth * _owner._indent;
            Rect chevronRect = new(rowLeft, idx * RowHeight, ChevronSlotWidth, RowHeight);
            if (row.Option.CanExpand && chevronRect.Contains(localPos))
            {
                _owner.ToggleExpand(row.Option);
                return;
            }

            double contentX = rowLeft + ChevronSlotWidth + 2.0;
            if (_owner._isCheckable)
            {
                Rect checkboxHit = new(
                    contentX - 2.0,
                    idx * RowHeight,
                    CheckboxSize + 6.0,
                    RowHeight
                );
                if (checkboxHit.Contains(localPos))
                {
                    _owner.ToggleCheck(row.Option);
                    return;
                }
            }

            _owner.HandleNodeRowClick(row.Option);
        }

        /// <summary>
        /// Renders all visible flattened tree rows using stateless <see cref="NaiveTextDrawing"/> and <see cref="NaiveIcons"/>.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            double radius = NaiveTheme.Metrics.BorderRadius;
            IReadOnlyList<FlattenedTreeRow> rows = _owner._visibleRows;
            if (rows.Count == 0)
            {
                return;
            }

            double indent = _owner._indent;
            int firstRow = 0;
            int lastRow = rows.Count - 1;
            Rect? clipOpt = context.GetClipBoundsLocal();
            if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
            {
                firstRow = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / RowHeight));
                lastRow = Math.Min(
                    rows.Count - 1,
                    (int)Math.Floor((clip.Bottom - Bounds.Y) / RowHeight)
                );
            }

            IGraphicsFactory factory = GetGraphicsFactory();
            uint dpi = GetDpi();
            TextRunStyle textRunStyle = GetTextRunStyle();

            for (int i = firstRow; i <= lastRow; i++)
            {
                FlattenedTreeRow row = rows[i];
                NaiveTreeSelectOption opt = row.Option;
                double y = Bounds.Y + i * RowHeight;
                Rect rowRect = new(
                    Bounds.X + 2.0,
                    y + 1.0,
                    Math.Max(0.0, Bounds.Width - 4.0),
                    RowHeight - 2.0
                );

                TreeCheckState checkState = _owner.ComputeNodeCheckState(opt);
                bool isSelected =
                    !_owner._isCheckable
                    && (
                        _owner._isMultiple
                            ? checkState == TreeCheckState.Checked
                            : string.Equals(_owner._value, opt.Key, StringComparison.Ordinal)
                    );
                bool isHighlighted = i == _hoveredRow || i == _owner._highlightedIndex;

                // Row background pill for selected / hovered state.
                if (!opt.Disabled)
                {
                    if (isSelected)
                    {
                        Color selectedBg = palette.IsDark
                            ? palette.Primary.WithAlpha(34)
                            : palette.Primary.WithAlpha(22);
                        context.FillRoundedRectangle(rowRect, radius, radius, selectedBg);
                    }
                    else if (isHighlighted)
                    {
                        context.FillRoundedRectangle(
                            rowRect,
                            radius,
                            radius,
                            palette.HoverBackground
                        );
                    }
                }

                // Optional subtle vertical tree guide lines for nested levels.
                if (_owner._showLine && row.Depth > 0)
                {
                    for (int d = 0; d < row.Depth; d++)
                    {
                        double lineX = Bounds.X + 4.0 + d * indent + ChevronSlotWidth * 0.5;
                        context.DrawLine(
                            new Point(lineX, y),
                            new Point(lineX, y + RowHeight),
                            palette.Divider,
                            1.0
                        );
                    }
                }

                double x = Bounds.X + 4.0 + row.Depth * indent;

                // Expand/collapse chevron or live VSync async loading spinner.
                if (_owner._loadingKeys.Contains(opt.Key))
                {
                    Rect spinRect = new(
                        x + (ChevronSlotWidth - 13.0) * 0.5,
                        y + (RowHeight - 13.0) * 0.5,
                        13.0,
                        13.0
                    );
                    NaiveSpinClock.DrawNaiveSpinner(
                        context,
                        spinRect,
                        palette.Primary,
                        strokeWidthDip: 1.8,
                        animate: true
                    );
                }
                else if (opt.CanExpand)
                {
                    NaiveIconKind chevron = row.IsExpanded
                        ? NaiveIconKind.ChevronDown
                        : NaiveIconKind.ChevronRight;
                    Rect iconRect = new(
                        x + (ChevronSlotWidth - 12.0) * 0.5,
                        y + (RowHeight - 12.0) * 0.5,
                        12.0,
                        12.0
                    );
                    Color chevronColor = opt.Disabled ? palette.TextDisabled : palette.Text3;
                    NaiveIcons.Draw(context, chevron, iconRect, chevronColor);
                }

                x += ChevronSlotWidth + 2.0;

                // Optional tri-state NaiveUI checkbox.
                if (_owner._isCheckable)
                {
                    Rect boxRect = new(
                        x,
                        y + (RowHeight - CheckboxSize) * 0.5,
                        CheckboxSize,
                        CheckboxSize
                    );
                    DrawCheckbox(
                        context,
                        boxRect,
                        checkState,
                        opt.Disabled || opt.CheckboxDisabled,
                        palette
                    );
                    x += CheckboxSize + 8.0;
                }

                // Optional leading prefix icon.
                if (opt.PrefixIcon != NaiveIconKind.None)
                {
                    Rect prefixRect = new(x, y + (RowHeight - 15.0) * 0.5, 15.0, 15.0);
                    Color iconColor =
                        opt.Disabled ? palette.TextDisabled
                        : isSelected ? palette.Primary
                        : palette.Text3;
                    NaiveIcons.Draw(context, opt.PrefixIcon, prefixRect, iconColor);
                    x += 20.0;
                }

                // Reserve right-side space for optional suffix icon and/or multiple checkmark.
                double rightCursor = Bounds.Right - 8.0;
                bool showTrailingCheck = isSelected && _owner._isMultiple && !_owner._isCheckable;
                if (showTrailingCheck)
                {
                    Rect checkRect = new(
                        rightCursor - 14.0,
                        y + (RowHeight - 14.0) * 0.5,
                        14.0,
                        14.0
                    );
                    NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, palette.Primary);
                    rightCursor -= 20.0;
                }

                if (opt.SuffixIcon != NaiveIconKind.None)
                {
                    Rect suffixRect = new(
                        rightCursor - 14.0,
                        y + (RowHeight - 14.0) * 0.5,
                        14.0,
                        14.0
                    );
                    Color suffixColor = opt.Disabled ? palette.TextDisabled : palette.Text3;
                    NaiveIcons.Draw(context, opt.SuffixIcon, suffixRect, suffixColor);
                    rightCursor -= 20.0;
                }

                // Node display text via stateless NaiveTextDrawing (zero layout invalidation).
                Rect labelRect = new(x, y, Math.Max(0.0, rightCursor - x), RowHeight);
                Color textColor =
                    opt.Disabled ? palette.TextDisabled
                    : isSelected ? palette.Primary
                    : palette.Text2;
                FontWeight weight = isSelected ? FontWeight.Medium : FontWeight.Normal;

                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    textRunStyle,
                    _owner.FormatNodeLabel(opt),
                    labelRect,
                    textColor,
                    fontSize: 13.5,
                    fontWeight: weight,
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
        /// Draws a NaiveUI tri-state checkbox box (<c>Unchecked</c>, <c>Indeterminate</c>, or <c>Checked</c>).
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        /// <param name="boxRect">
        /// Checkbox square bounds.
        /// </param>
        /// <param name="state">
        /// Current tri-state check status.
        /// </param>
        /// <param name="disabled">
        /// Whether this checkbox is disabled.
        /// </param>
        /// <param name="palette">
        /// Active NaiveUI color palette.
        /// </param>
        private static void DrawCheckbox(
            IGraphicsContext context,
            Rect boxRect,
            TreeCheckState state,
            bool disabled,
            NaivePalette palette
        )
        {
            const double boxRadius = 2.0;

            if (state is TreeCheckState.Checked or TreeCheckState.Indeterminate)
            {
                Color fill = disabled ? palette.Border : palette.Primary;
                context.FillRoundedRectangle(boxRect, boxRadius, boxRadius, fill);

                Color glyphColor =
                    disabled ? palette.TextDisabled
                    : palette.IsDark ? Color.FromHex("#101014")
                    : Color.FromHex("#FFFFFF");

                if (state == TreeCheckState.Checked)
                {
                    Rect checkRect = new(
                        boxRect.X + 2.5,
                        boxRect.Y + 2.5,
                        boxRect.Width - 5.0,
                        boxRect.Height - 5.0
                    );
                    NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, glyphColor);
                }
                else
                {
                    Rect dashRect = new(
                        boxRect.X + 3.5,
                        boxRect.Y + boxRect.Height * 0.5 - 1.0,
                        boxRect.Width - 7.0,
                        2.0
                    );
                    context.FillRoundedRectangle(dashRect, 1.0, 1.0, glyphColor);
                }

                return;
            }

            Color bg = disabled ? palette.InputDisabledBackground : palette.InputBackground;
            Color border = disabled ? palette.Divider : palette.Border;
            context.FillRoundedRectangle(boxRect, boxRadius, boxRadius, bg);
            context.DrawRoundedRectangle(
                boxRect,
                boxRadius,
                boxRadius,
                border,
                1.0,
                strokeInset: true
            );
        }
    }
}
