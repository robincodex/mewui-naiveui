using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a node option inside a hierarchical <see cref="NaiveCascader"/> menu,
/// supporting static children, disabled states, optional metadata payloads, and remote lazy-loading flags.
/// </summary>
public sealed class NaiveCascaderOption
{
    /// <summary>
    /// Mutable backing list for child options so remote <c>OnLoad</c> callbacks can populate children dynamically.
    /// </summary>
    private readonly List<NaiveCascaderOption> _children;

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
    /// Whether this option rejects selection and expansion.
    /// </param>
    /// <param name="isLeaf">
    /// Optional explicit leaf marker (<c>false</c> indicates remote lazy-loadable children).
    /// </param>
    /// <param name="tag">
    /// Optional user-defined payload associated with this option.
    /// </param>
    public NaiveCascaderOption(
        string value,
        string label,
        IReadOnlyList<NaiveCascaderOption>? children = null,
        bool disabled = false,
        bool? isLeaf = null,
        object? tag = null
    )
    {
        Value = value;
        Label = label;
        _children = children is not null ? [.. children] : [];
        Disabled = disabled;
        IsLeaf = isLeaf;
        Tag = tag;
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
    public IReadOnlyList<NaiveCascaderOption> Children => _children;

    /// <summary>
    /// Gets a value indicating whether this option is disabled.
    /// </summary>
    public bool Disabled { get; }

    /// <summary>
    /// Gets or sets an optional explicit leaf flag (<c>false</c> enables remote lazy loading before children arrive).
    /// </summary>
    public bool? IsLeaf { get; set; }

    /// <summary>
    /// Gets or sets an optional user-defined payload.
    /// </summary>
    public object? Tag { get; set; }

    /// <summary>
    /// Gets a value indicating whether this option currently contains populated child options.
    /// </summary>
    public bool HasChildren => _children.Count > 0;

    /// <summary>
    /// Gets a value indicating whether this option can expand into a child column (either has children or
    /// is explicitly marked non-leaf for remote loading).
    /// </summary>
    public bool CanExpand => _children.Count > 0 || IsLeaf == false;

    /// <summary>
    /// Replaces this node's child options (typically invoked by an asynchronous <see cref="NaiveCascader.OnLoad"/> handler).
    /// </summary>
    /// <param name="children">
    /// Newly loaded child options.
    /// </param>
    public void SetChildren(IEnumerable<NaiveCascaderOption> children)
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
/// NaiveUI multi-level cascading selector matching <c>n-cascader</c> with single/multiple selection,
/// cascade checkboxes with indeterminate state, <c>all</c>/<c>parent</c>/<c>child</c> check strategies,
/// click/hover expansion, path filtering, remote async lazy loading, custom <c>#action</c> footers,
/// <c>show-path</c>, <c>max-tag-count</c>, sizes, and validation statuses.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>数据录入/级联选择</c> and NaiveUI web <c>n-cascader</c>. Uses stateless
/// <see cref="NaiveTextDrawing"/> inside custom column and filter lists so rendering never invalidates layout,
/// and mounts an opaque elevated overlay with VSync reveal animation inside the owning <see cref="Window"/>'s
/// <see cref="OverlayLayer"/>.
/// </remarks>
public class NaiveCascader : Control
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
    /// Root cascade options.
    /// </summary>
    private readonly List<NaiveCascaderOption> _options = [];

    /// <summary>
    /// Backing set of checked node values used in multiple selection mode.
    /// </summary>
    private readonly HashSet<string> _checkedValues = new(StringComparer.Ordinal);

    /// <summary>
    /// Cached local hit rectangles mapping each rendered tag chip's close button to its option value.
    /// </summary>
    private readonly List<(Rect HitRect, string Value)> _chipCloseHits = [];

    /// <summary>
    /// Currently selected option path from root to node in single selection mode.
    /// </summary>
    private List<NaiveCascaderOption> _selectedPath = [];

    /// <summary>
    /// Active anchored overlay backdrop while open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active cascader popup surface while open.
    /// </summary>
    private NaiveCascaderPopupSurface? _activeSurface;

    /// <summary>
    /// Active cascader content panel while open.
    /// </summary>
    private NaiveCascaderPanel? _activePanel;

    /// <summary>
    /// Host window owning the active overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Active VSync animation clock driving the popup reveal slide.
    /// </summary>
    private AnimationClock? _openClock;

    /// <summary>
    /// Cached local hit rectangle for the trailing clear button.
    /// </summary>
    private Rect _clearRect;

    /// <summary>
    /// Tracks whether this control is attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Backing field for <see cref="CascaderSize"/>.
    /// </summary>
    private NaiveSize _cascaderSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="ShowPath"/>.
    /// </summary>
    private bool _showPath = true;

    /// <summary>
    /// Backing field for <see cref="IsMultiple"/>.
    /// </summary>
    private bool _isMultiple;

    /// <summary>
    /// Backing field for <see cref="Cascade"/>.
    /// </summary>
    private bool _cascade = true;

    /// <summary>
    /// Backing field for <see cref="CheckStrategy"/>.
    /// </summary>
    private NaiveCascaderCheckStrategy _checkStrategy = NaiveCascaderCheckStrategy.Child;

    /// <summary>
    /// Backing field for <see cref="ExpandTrigger"/>.
    /// </summary>
    private NaiveCascaderExpandTrigger _expandTrigger = NaiveCascaderExpandTrigger.Click;

    /// <summary>
    /// Backing field for <see cref="IsFilterable"/>.
    /// </summary>
    private bool _isFilterable;

    /// <summary>
    /// Backing field for <see cref="IsRemote"/>.
    /// </summary>
    private bool _isRemote;

    /// <summary>
    /// Backing field for <see cref="MaxTagCount"/>.
    /// </summary>
    private int? _maxTagCount;

    /// <summary>
    /// Backing field for <see cref="ActionContent"/>.
    /// </summary>
    private Element? _actionContent;

    /// <summary>
    /// Backing field for <see cref="OnLoad"/>.
    /// </summary>
    private Func<NaiveCascaderOption, Task>? _onLoad;

    /// <summary>
    /// Occurs whenever the selected cascading path changes in single selection mode.
    /// </summary>
    public event Action<IReadOnlyList<NaiveCascaderOption>>? SelectionChanged;

    /// <summary>
    /// Occurs whenever the effective selected values change in multiple selection mode.
    /// </summary>
    public event Action<IReadOnlyList<string>>? MultipleSelectionChanged;

    /// <summary>
    /// Occurs when the user clicks the inline clear button.
    /// </summary>
    public event Action? Cleared;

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
    /// Gets the currently selected option path from root to node (single selection mode).
    /// </summary>
    public IReadOnlyList<NaiveCascaderOption> SelectedPath => _selectedPath;

    /// <summary>
    /// Gets the selected node value in single mode, or <c>null</c> when nothing is selected.
    /// </summary>
    public string? SelectedValue => _selectedPath.Count > 0 ? _selectedPath[^1].Value : null;

    /// <summary>
    /// Gets the effective selected option values in multiple mode computed according to <see cref="CheckStrategy"/>.
    /// </summary>
    public IReadOnlyList<string> SelectedValues => ComputeEffectiveSelectedValues();

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Explicit custom filter placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customFilterPlaceholder;

    /// <summary>
    /// Tracks whether this cascader is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Gets or sets placeholder text shown when no selection is active
    /// (defaults to <see cref="NaiveLocale.CascaderPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.CascaderPlaceholder;
        set
        {
            _customPlaceholder = value ?? string.Empty;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text used in the popup filter search box when <see cref="IsFilterable"/> is enabled
    /// (defaults to <see cref="NaiveLocale.CascaderFilterPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string FilterPlaceholder
    {
        get => _customFilterPlaceholder ?? NaiveI18n.Current.CascaderFilterPlaceholder;
        set => _customFilterPlaceholder = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the separator inserted between path labels (defaults to <c>" / "</c>).
    /// </summary>
    public string Separator { get; set; } = " / ";

    /// <summary>
    /// Gets or sets a value indicating whether hovering a populated selection reveals a clear button.
    /// </summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether full ancestor paths are displayed in the input trigger.
    /// </summary>
    public bool ShowPath
    {
        get => _showPath;
        set
        {
            _showPath = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI height and typography size tier.
    /// </summary>
    public NaiveSize CascaderSize
    {
        get => _cascaderSize;
        set
        {
            _cascaderSize = value;
            InvalidateMeasure();
            InvalidateVisual();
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
    /// Gets or sets a value indicating whether multiple selection with checkboxes and tag chips is enabled.
    /// </summary>
    public bool IsMultiple
    {
        get => _isMultiple;
        set
        {
            _isMultiple = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether checking a parent cascades to all enabled descendants in multiple mode.
    /// </summary>
    public bool Cascade
    {
        get => _cascade;
        set
        {
            _cascade = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets how checked/selected nodes are reported (<c>All</c>, <c>Parent</c>, or <c>Child</c>).
    /// </summary>
    public NaiveCascaderCheckStrategy CheckStrategy
    {
        get => _checkStrategy;
        set
        {
            _checkStrategy = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets whether child columns expand on pointer <see cref="NaiveCascaderExpandTrigger.Click"/> or
    /// <see cref="NaiveCascaderExpandTrigger.Hover"/>.
    /// </summary>
    public NaiveCascaderExpandTrigger ExpandTrigger
    {
        get => _expandTrigger;
        set => _expandTrigger = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the cascader popup includes an inline path filter search input.
    /// </summary>
    public bool IsFilterable
    {
        get => _isFilterable;
        set => _isFilterable = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether remote asynchronous child loading via <see cref="OnLoad"/> is enabled.
    /// </summary>
    public bool IsRemote
    {
        get => _isRemote;
        set => _isRemote = value;
    }

    /// <summary>
    /// Gets or sets the asynchronous callback invoked when expanding a non-leaf node with no loaded children.
    /// </summary>
    public Func<NaiveCascaderOption, Task>? OnLoad
    {
        get => _onLoad;
        set => _onLoad = value;
    }

    /// <summary>
    /// Gets or sets the maximum number of tag chips displayed in multiple mode before folding remaining items into <c>+N</c>.
    /// </summary>
    public int? MaxTagCount
    {
        get => _maxTagCount;
        set
        {
            _maxTagCount = value.HasValue ? Math.Max(1, value.Value) : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional footer element rendered at the bottom of the cascader popup (NaiveUI <c>#action</c> slot).
    /// </summary>
    public Element? ActionContent
    {
        get => _actionContent;
        set => _actionContent = value;
    }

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
        List<NaiveCascaderOption> nextOptions = [.. options];
        _options.Clear();
        _options.AddRange(nextOptions);
        _selectedPath.Clear();
        _checkedValues.Clear();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder prompt text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder ?? string.Empty;
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Separator"/> fluently.
    /// </summary>
    /// <param name="separator">
    /// Path label separator.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetSeparator(string separator)
    {
        Separator = separator ?? " / ";
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowPath"/> fluently.
    /// </summary>
    /// <param name="showPath">
    /// Whether to display full ancestor path labels.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetShowPath(bool showPath)
    {
        ShowPath = showPath;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CascaderSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetSize(NaiveSize size)
    {
        CascaderSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether the selection can be cleared via the inline button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsMultiple"/> fluently.
    /// </summary>
    /// <param name="multiple">
    /// Whether to enable multi-select checkboxes and tag chips.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader Multiple(bool multiple = true)
    {
        IsMultiple = multiple;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Cascade"/> fluently.
    /// </summary>
    /// <param name="cascade">
    /// Whether parent/child checks cascade in multiple mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetCascade(bool cascade)
    {
        Cascade = cascade;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CheckStrategy"/> fluently.
    /// </summary>
    /// <param name="strategy">
    /// Selection reporting strategy (<c>All</c>, <c>Parent</c>, or <c>Child</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetCheckStrategy(NaiveCascaderCheckStrategy strategy)
    {
        CheckStrategy = strategy;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ExpandTrigger"/> fluently.
    /// </summary>
    /// <param name="trigger">
    /// Column expansion trigger (<c>Click</c> or <c>Hover</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetExpandTrigger(NaiveCascaderExpandTrigger trigger)
    {
        ExpandTrigger = trigger;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether to show an inline path search filter inside the popup.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader Filterable(bool filterable = true)
    {
        IsFilterable = filterable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="MaxTagCount"/> fluently.
    /// </summary>
    /// <param name="maxTagCount">
    /// Maximum visible tag chips before collapsing overflow into <c>+N</c>, or <c>null</c> for automatic fit.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetMaxTagCount(int? maxTagCount)
    {
        MaxTagCount = maxTagCount;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ActionContent"/> fluently.
    /// </summary>
    /// <param name="action">
    /// Footer action element shown at the bottom of the popup.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SetAction(Element? action)
    {
        ActionContent = action;
        return this;
    }

    /// <summary>
    /// Configures asynchronous remote lazy loading via <see cref="IsRemote"/> and <see cref="OnLoad"/> fluently.
    /// </summary>
    /// <param name="onLoad">
    /// Asynchronous loader populating child options on the expanded node.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader Remote(Func<NaiveCascaderOption, Task> onLoad)
    {
        ArgumentNullException.ThrowIfNull(onLoad);
        IsRemote = true;
        OnLoad = onLoad;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable the cascader; <c>false</c> to enable it.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        Cursor = disabled ? null : CursorType.Hand;
        if (disabled)
        {
            Close();
        }

        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Selects a node programmatically by locating its path in <see cref="Options"/> (single mode)
    /// or clears all selections when <paramref name="value"/> is <c>null</c> or empty.
    /// </summary>
    /// <param name="value">
    /// Target option value, or <c>null</c> to clear.
    /// </param>
    /// <returns>
    /// <c>true</c> if the value was found and selected (or cleared); otherwise <c>false</c>.
    /// </returns>
    public bool SelectByValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            ClearSelection(raiseClearedEvent: false);
            return true;
        }

        List<NaiveCascaderOption> path = [];
        if (TryFindPath(_options, value, path))
        {
            if (_isMultiple)
            {
                SetOptionChecked(path[^1], true);
                NotifyMultipleChanged();
                return true;
            }

            _selectedPath = path;
            InvalidateVisual();
            SelectionChanged?.Invoke(_selectedPath);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Replaces the active multiple-mode selection with <paramref name="values"/>.
    /// </summary>
    /// <param name="values">
    /// Option values to check.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCascader"/> instance.
    /// </returns>
    public NaiveCascader SelectValues(IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        List<string> nextValues = [.. values];
        _checkedValues.Clear();
        foreach (string val in nextValues)
        {
            List<NaiveCascaderOption> path = [];
            if (TryFindPath(_options, val, path) && !path[^1].Disabled)
            {
                SetOptionChecked(path[^1], true);
            }
        }

        InvalidateVisual();
        MultipleSelectionChanged?.Invoke(SelectedValues);
        return this;
    }

    /// <summary>
    /// Formats the active selection label respecting <see cref="ShowPath"/> and <see cref="Separator"/>.
    /// </summary>
    /// <returns>
    /// Formatted display text or empty string when unset.
    /// </returns>
    public string GetDisplayText()
    {
        if (_isMultiple)
        {
            IReadOnlyList<string> values = SelectedValues;
            if (values.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(", ", values.Select(FormatValueLabel));
        }

        if (_selectedPath.Count == 0)
        {
            return string.Empty;
        }

        return _showPath
            ? string.Join(Separator, _selectedPath.Select(o => o.Label))
            : _selectedPath[^1].Label;
    }

    /// <summary>
    /// Searches all selectable option paths matching <paramref name="query"/> case-insensitively.
    /// </summary>
    /// <param name="query">
    /// Search keyword.
    /// </param>
    /// <returns>
    /// Matching option paths from root to selectable node.
    /// </returns>
    public IReadOnlyList<IReadOnlyList<NaiveCascaderOption>> FilterOptionPaths(string query)
    {
        List<IReadOnlyList<NaiveCascaderOption>> results = [];
        List<NaiveCascaderOption> stack = [];
        CollectFilteredPaths(_options, query ?? string.Empty, stack, results);
        return results;
    }

    /// <summary>
    /// Opens the anchored cascading popup inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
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

        NaiveCascaderPanel panel = new(this);
        double estimatedWidth = Math.Max(Bounds.Width > 0 ? Bounds.Width : 260.0, 340.0);
        double estimatedHeight =
            NaiveCascaderPanel.ColumnHeight
            + (_isFilterable ? 40.0 : 0.0)
            + (_actionContent is not null ? 44.0 : 0.0)
            + 12.0;

        Thickness finalMargin = NaiveOverlayAnchorHelper.ComputeBelowMargin(
            window,
            this,
            estimatedWidth,
            estimatedHeight
        );

        NaiveCascaderPopupSurface surface = new(panel) { Margin = finalMargin };

        _activePanel = panel;
        _activeSurface = surface;
        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);

        AnimatePopupReveal(surface, finalMargin);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the cascading popup if open.
    /// </summary>
    public void Close()
    {
        StopOpenAnimation();
        if (_activeOverlay is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _activeSurface = null;
        _activePanel = null;
        _hostWindow = null;
        InvalidateVisual();
    }

    /// <summary>
    /// Tracks visual tree attachment and closes open popups when detached.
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

            InvalidateVisual();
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
    /// Stops any active popup animations, removes overlays, and detaches locale subscription on disposal.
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
    /// Repaints the cascader trigger whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => InvalidateVisual();

    /// <summary>
    /// Measures the cascader input trigger to the height of <see cref="CascaderSize"/>.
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
        double h = NaiveTheme.Metrics.GetControlHeight(_cascaderSize);
        return new Size(w, h);
    }

    /// <summary>
    /// Renders the input frame, focus ring, single-mode path or multiple-mode removable tag chips, and trailing icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double radius = metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);
        bool enabled = IsEffectivelyEnabled;

        // Phase 1: Resolve frame background, border, and focus ring colors.
        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color accentBorder = ResolveAccentBorder(palette);
        Color border =
            !enabled ? palette.Divider
            : IsOpen ? accentBorder
            : IsMouseOver ? ResolveHoverBorder(palette)
            : _status is NaiveStatus.Warning or NaiveStatus.Error ? accentBorder
            : palette.Border;

        if (enabled && IsOpen)
        {
            Rect focusRing = new(rect.X - 1.5, rect.Y - 1.5, rect.Width + 3.0, rect.Height + 3.0);
            context.DrawRoundedRectangle(
                focusRing,
                radius + 1.5,
                radius + 1.5,
                accentBorder.WithAlpha(51),
                2.0,
                strokeInset: false
            );
        }

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(rect, radius, radius, border, 1.0, strokeInset: true);

        // Phase 2: Render single-select display text or multiple-select tag chips.
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        double fontSize = metrics.GetFontSize(_cascaderSize);
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = fontSize,
            Weight = FontWeight.Normal,
        };

        _chipCloseHits.Clear();
        double padLeft = 10.0;
        double rightReserve = 30.0;
        double contentWidth = Math.Max(0.0, rect.Width - padLeft - rightReserve);

        bool hasSelection = HasActiveSelection();
        if (_isMultiple && hasSelection)
        {
            RenderMultipleTagChips(
                context,
                factory,
                dpi,
                in baseStyle,
                palette,
                new Rect(rect.X + padLeft, rect.Y, contentWidth, rect.Height),
                enabled
            );
        }
        else
        {
            string display = hasSelection ? GetDisplayText() : Placeholder;
            Color fg =
                !enabled ? palette.TextDisabled
                : hasSelection ? palette.Text2
                : palette.Placeholder;
            Rect textRect = new(rect.X + padLeft, rect.Y, contentWidth, rect.Height);
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                display,
                textRect,
                fg,
                fontSize: fontSize,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }

        // Phase 3: Render circular clear icon on hover when populated, otherwise chevron indicator.
        bool showClear = IsClearable && hasSelection && IsMouseOver && enabled;
        if (showClear)
        {
            const double btnSize = 16.0;
            double btnX = rect.Right - 9.0 - btnSize;
            double btnY = rect.Y + (rect.Height - btnSize) * 0.5;
            Rect btnRect = new(btnX, btnY, btnSize, btnSize);
            _clearRect = new Rect(
                btnX - Bounds.X - 3.0,
                btnY - Bounds.Y - 3.0,
                btnSize + 6.0,
                btnSize + 6.0
            );

            context.FillRoundedRectangle(
                btnRect,
                btnSize * 0.5,
                btnSize * 0.5,
                palette.Text3.WithAlpha(165)
            );
            const double glyphSize = 10.0;
            Rect glyphRect = new(
                btnX + (btnSize - glyphSize) * 0.5,
                btnY + (btnSize - glyphSize) * 0.5,
                glyphSize,
                glyphSize
            );
            Color glyphColor = palette.IsDark ? Color.FromHex("#18181C") : Color.FromHex("#FFFFFF");
            NaiveIcons.Draw(context, NaiveIconKind.Close, glyphRect, glyphColor);
        }
        else
        {
            _clearRect = default;
            const double iconSize = 14.0;
            double iconX = rect.Right - 10.0 - iconSize;
            double iconY = rect.Y + (rect.Height - iconSize) * 0.5;
            Rect iconRect = new(iconX, iconY, iconSize, iconSize);
            Color chevronColor = enabled ? palette.Text3 : palette.TextDisabled;
            NaiveIcons.Draw(
                context,
                IsOpen ? NaiveIconKind.ChevronUp : NaiveIconKind.ChevronDown,
                iconRect,
                chevronColor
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
    /// Handles clicks on tag chip close icons, the inline clear button, or toggles the cascading overlay popup.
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

        // Check tag chip close buttons first in multiple mode.
        foreach ((Rect hitRect, string value) in _chipCloseHits)
        {
            if (hitRect.Contains(pos))
            {
                UncheckValueFromChip(value);
                return;
            }
        }

        if (_clearRect.Width > 0 && _clearRect.Contains(pos))
        {
            ClearSelection(raiseClearedEvent: true);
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
    /// Evaluates the tri-state checkbox state of <paramref name="option"/> in multiple selection mode.
    /// </summary>
    /// <param name="option">
    /// Candidate node.
    /// </param>
    /// <returns>
    /// <c>true</c> if checked, <c>false</c> if unchecked, or <c>null</c> if partially checked (indeterminate).
    /// </returns>
    internal bool? GetOptionCheckState(NaiveCascaderOption option)
    {
        if (!_cascade || !option.HasChildren)
        {
            return _checkedValues.Contains(option.Value);
        }

        int totalEnabled = 0;
        int checkedEnabled = 0;
        CountEnabledDescendants(option.Children, ref totalEnabled, ref checkedEnabled);

        if (totalEnabled == 0)
        {
            return _checkedValues.Contains(option.Value);
        }

        if (checkedEnabled == 0)
        {
            return false;
        }

        if (checkedEnabled == totalEnabled)
        {
            return true;
        }

        return null;
    }

    /// <summary>
    /// Toggles the checked state of <paramref name="option"/> in multiple mode and raises <see cref="MultipleSelectionChanged"/>.
    /// </summary>
    /// <param name="option">
    /// Node to toggle.
    /// </param>
    internal void ToggleOptionChecked(NaiveCascaderOption option)
    {
        if (option.Disabled)
        {
            return;
        }

        bool? current = GetOptionCheckState(option);
        bool targetChecked = current != true;
        SetOptionChecked(option, targetChecked);
        NotifyMultipleChanged();
    }

    /// <summary>
    /// Commits a single-mode selection path and closes the popup when appropriate.
    /// </summary>
    /// <param name="path">
    /// Selected option path from root to target node.
    /// </param>
    /// <param name="closePopup">
    /// Whether to close the popup immediately after selection.
    /// </param>
    internal void CommitSingleSelection(IReadOnlyList<NaiveCascaderOption> path, bool closePopup)
    {
        _selectedPath = [.. path];
        if (closePopup)
        {
            Close();
        }

        InvalidateVisual();
        SelectionChanged?.Invoke(_selectedPath);
    }

    /// <summary>
    /// Invokes <see cref="OnLoad"/> for a remote lazy-loadable node so its children are populated asynchronously.
    /// </summary>
    /// <param name="option">
    /// Node whose children should be loaded.
    /// </param>
    /// <returns>
    /// Task completing once loading finishes.
    /// </returns>
    public async Task LoadNodeAsync(NaiveCascaderOption option)
    {
        if (_onLoad is null)
        {
            return;
        }

        await _onLoad(option);
    }

    /// <summary>
    /// Resolves the ancestor path to <paramref name="value"/> inside <see cref="Options"/>.
    /// </summary>
    /// <param name="value">
    /// Target option value.
    /// </param>
    /// <param name="path">
    /// Destination path list populated when found.
    /// </param>
    /// <returns>
    /// <c>true</c> if found; otherwise <c>false</c>.
    /// </returns>
    internal bool TryResolvePath(string value, List<NaiveCascaderOption> path) =>
        TryFindPath(_options, value, path);

    /// <summary>
    /// Formats a value string into its display label using <see cref="ShowPath"/> and <see cref="Separator"/>.
    /// </summary>
    /// <param name="value">
    /// Option value.
    /// </param>
    /// <returns>
    /// Formatted display string.
    /// </returns>
    internal string FormatValueLabel(string value)
    {
        List<NaiveCascaderOption> path = [];
        if (!TryFindPath(_options, value, path))
        {
            return value;
        }

        return _showPath ? string.Join(Separator, path.Select(o => o.Label)) : path[^1].Label;
    }

    /// <summary>
    /// Renders compact removable tag chips and optional <c>+N</c> overflow badge inside the trigger input.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <param name="dpi">
    /// Current monitor DPI.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text style.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="area">
    /// Available horizontal interior area for chips.
    /// </param>
    /// <param name="enabled">
    /// Whether the control is enabled.
    /// </param>
    private void RenderMultipleTagChips(
        IGraphicsContext context,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        NaivePalette palette,
        Rect area,
        bool enabled
    )
    {
        IReadOnlyList<string> values = SelectedValues;
        double chipHeight = Math.Max(18.0, Math.Min(area.Height - 8.0, 22.0));
        double chipY = area.Y + (area.Height - chipHeight) * 0.5;
        double chipFontSize = 12.0;
        double cursorX = area.X;
        const double chipGap = 4.0;
        const double overflowReserve = 34.0;

        Color chipBg = palette.IsDark
            ? Color.FromArgb(28, 255, 255, 255)
            : Color.FromHex("#F3F3F5");
        Color chipFg = enabled ? palette.Text2 : palette.TextDisabled;
        Color chipBorder = palette.Border;

        int maxVisible = _maxTagCount ?? values.Count;
        int rendered = 0;

        for (int i = 0; i < values.Count; i++)
        {
            if (rendered >= maxVisible)
            {
                break;
            }

            string val = values[i];
            string label = FormatValueLabel(val);
            Size measured = NaiveTextDrawing.Measure(
                factory,
                dpi,
                in baseStyle,
                label,
                fontSize: chipFontSize
            );
            double naturalChipW = Math.Ceiling(measured.Width) + 28.0;
            bool hasMoreAfter = i < values.Count - 1;
            double remainingSpace = area.Right - cursorX - (hasMoreAfter ? overflowReserve : 0.0);

            if (rendered > 0 && naturalChipW > remainingSpace)
            {
                break;
            }

            double chipW = Math.Min(naturalChipW, Math.Max(48.0, area.Right - cursorX));
            Rect chipRect = new(cursorX, chipY, chipW, chipHeight);
            context.FillRoundedRectangle(chipRect, 2.0, 2.0, chipBg);
            context.DrawRoundedRectangle(chipRect, 2.0, 2.0, chipBorder, 1.0, strokeInset: true);

            Rect labelRect = new(
                chipRect.X + 6.0,
                chipRect.Y,
                Math.Max(0.0, chipRect.Width - 22.0),
                chipRect.Height
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                label,
                labelRect,
                chipFg,
                fontSize: chipFontSize,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            const double closeSize = 9.0;
            double closeX = chipRect.Right - 5.0 - closeSize;
            double closeY = chipRect.Y + (chipRect.Height - closeSize) * 0.5;
            Rect closeRect = new(closeX, closeY, closeSize, closeSize);
            NaiveIcons.Draw(context, NaiveIconKind.Close, closeRect, chipFg.WithAlpha(190));

            if (enabled)
            {
                _chipCloseHits.Add(
                    (
                        new Rect(
                            closeX - Bounds.X - 3.0,
                            closeY - Bounds.Y - 3.0,
                            closeSize + 6.0,
                            closeSize + 6.0
                        ),
                        val
                    )
                );
            }

            cursorX += chipW + chipGap;
            rendered++;
        }

        int hiddenCount = values.Count - rendered;
        if (hiddenCount > 0 && cursorX < area.Right - 18.0)
        {
            string badgeText = $"+{hiddenCount}";
            Size badgeSize = NaiveTextDrawing.Measure(
                factory,
                dpi,
                in baseStyle,
                badgeText,
                fontSize: chipFontSize
            );
            double badgeW = Math.Min(Math.Ceiling(badgeSize.Width) + 12.0, area.Right - cursorX);
            Rect badgeRect = new(cursorX, chipY, badgeW, chipHeight);
            context.FillRoundedRectangle(badgeRect, 2.0, 2.0, chipBg);
            context.DrawRoundedRectangle(badgeRect, 2.0, 2.0, chipBorder, 1.0, strokeInset: true);
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                badgeText,
                badgeRect,
                chipFg,
                fontSize: chipFontSize,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Clears all active selections in single or multiple mode.
    /// </summary>
    /// <param name="raiseClearedEvent">
    /// Whether to invoke <see cref="Cleared"/>.
    /// </param>
    private void ClearSelection(bool raiseClearedEvent)
    {
        _selectedPath.Clear();
        _checkedValues.Clear();
        InvalidateVisual();
        _activePanel?.RefreshView();

        if (_isMultiple)
        {
            MultipleSelectionChanged?.Invoke(SelectedValues);
        }
        else
        {
            SelectionChanged?.Invoke(_selectedPath);
        }

        if (raiseClearedEvent)
        {
            Cleared?.Invoke();
        }
    }

    /// <summary>
    /// Removes a checked value when the user clicks the close icon on its inline tag chip.
    /// </summary>
    /// <param name="value">
    /// Option value represented by the clicked chip.
    /// </param>
    private void UncheckValueFromChip(string value)
    {
        List<NaiveCascaderOption> path = [];
        if (TryFindPath(_options, value, path))
        {
            SetOptionChecked(path[^1], false);
        }
        else
        {
            _checkedValues.Remove(value);
        }

        NotifyMultipleChanged();
    }

    /// <summary>
    /// Updates <see cref="_checkedValues"/> for <paramref name="option"/> respecting <see cref="Cascade"/>.
    /// </summary>
    /// <param name="option">
    /// Target option node.
    /// </param>
    /// <param name="isChecked">
    /// Desired checked state.
    /// </param>
    private void SetOptionChecked(NaiveCascaderOption option, bool isChecked)
    {
        if (!_cascade)
        {
            if (isChecked)
            {
                _checkedValues.Add(option.Value);
            }
            else
            {
                _checkedValues.Remove(option.Value);
            }

            return;
        }

        ApplyCascadeDown(option, isChecked);
        SyncAncestorCheckedStates(_options);
    }

    /// <summary>
    /// Recursively applies a checked state to <paramref name="node"/> and all enabled descendants.
    /// </summary>
    /// <param name="node">
    /// Root node of the subtree.
    /// </param>
    /// <param name="isChecked">
    /// Target checked state.
    /// </param>
    private void ApplyCascadeDown(NaiveCascaderOption node, bool isChecked)
    {
        if (node.Disabled)
        {
            return;
        }

        if (isChecked)
        {
            _checkedValues.Add(node.Value);
        }
        else
        {
            _checkedValues.Remove(node.Value);
        }

        foreach (NaiveCascaderOption child in node.Children)
        {
            ApplyCascadeDown(child, isChecked);
        }
    }

    /// <summary>
    /// Recomputes ancestor checked membership after a cascading toggle so fully checked parents are tracked cleanly.
    /// </summary>
    /// <param name="nodes">
    /// Sibling node list.
    /// </param>
    private void SyncAncestorCheckedStates(IReadOnlyList<NaiveCascaderOption> nodes)
    {
        foreach (NaiveCascaderOption node in nodes)
        {
            if (!node.HasChildren)
            {
                continue;
            }

            SyncAncestorCheckedStates(node.Children);

            int total = 0;
            int checkedCount = 0;
            CountEnabledDescendants(node.Children, ref total, ref checkedCount);
            if (total > 0)
            {
                if (checkedCount == total)
                {
                    _checkedValues.Add(node.Value);
                }
                else
                {
                    _checkedValues.Remove(node.Value);
                }
            }
        }
    }

    /// <summary>
    /// Counts enabled leaf descendants and how many of them are currently checked.
    /// </summary>
    /// <param name="nodes">
    /// Child node sequence.
    /// </param>
    /// <param name="total">
    /// Accumulator for enabled leaf count.
    /// </param>
    /// <param name="checkedCount">
    /// Accumulator for checked enabled leaf count.
    /// </param>
    private void CountEnabledDescendants(
        IReadOnlyList<NaiveCascaderOption> nodes,
        ref int total,
        ref int checkedCount
    )
    {
        foreach (NaiveCascaderOption node in nodes)
        {
            if (node.Disabled)
            {
                continue;
            }

            if (node.HasChildren)
            {
                CountEnabledDescendants(node.Children, ref total, ref checkedCount);
            }
            else
            {
                total++;
                if (_checkedValues.Contains(node.Value))
                {
                    checkedCount++;
                }
            }
        }
    }

    /// <summary>
    /// Computes effective selected values in multiple mode respecting <see cref="CheckStrategy"/> and <see cref="Cascade"/>.
    /// </summary>
    /// <returns>
    /// Ordered list of selected option values.
    /// </returns>
    private IReadOnlyList<string> ComputeEffectiveSelectedValues()
    {
        if (_checkedValues.Count == 0)
        {
            return [];
        }

        List<string> result = [];
        CollectEffectiveValues(_options, result);
        return result;
    }

    /// <summary>
    /// Traverses <paramref name="nodes"/> collecting checked values according to <see cref="CheckStrategy"/>.
    /// </summary>
    /// <param name="nodes">
    /// Current tree level.
    /// </param>
    /// <param name="output">
    /// Accumulating value list.
    /// </param>
    private void CollectEffectiveValues(
        IReadOnlyList<NaiveCascaderOption> nodes,
        List<string> output
    )
    {
        foreach (NaiveCascaderOption node in nodes)
        {
            if (!_cascade)
            {
                if (_checkedValues.Contains(node.Value))
                {
                    output.Add(node.Value);
                }

                if (node.HasChildren)
                {
                    CollectEffectiveValues(node.Children, output);
                }

                continue;
            }

            bool? state = GetOptionCheckState(node);
            if (_checkStrategy == NaiveCascaderCheckStrategy.Parent)
            {
                if (state == true)
                {
                    output.Add(node.Value);
                    continue;
                }

                if (node.HasChildren)
                {
                    CollectEffectiveValues(node.Children, output);
                }
            }
            else if (_checkStrategy == NaiveCascaderCheckStrategy.Child)
            {
                if (node.HasChildren)
                {
                    CollectEffectiveValues(node.Children, output);
                }
                else if (state == true)
                {
                    output.Add(node.Value);
                }
            }
            else
            {
                if (state == true)
                {
                    output.Add(node.Value);
                }

                if (node.HasChildren)
                {
                    CollectEffectiveValues(node.Children, output);
                }
            }
        }
    }

    /// <summary>
    /// Recursively collects selectable option paths whose formatted label matches <paramref name="query"/>.
    /// </summary>
    /// <param name="nodes">
    /// Current tree level.
    /// </param>
    /// <param name="query">
    /// Search keyword.
    /// </param>
    /// <param name="path">
    /// Active ancestor stack.
    /// </param>
    /// <param name="results">
    /// Output matching paths.
    /// </param>
    private void CollectFilteredPaths(
        IReadOnlyList<NaiveCascaderOption> nodes,
        string query,
        List<NaiveCascaderOption> path,
        List<IReadOnlyList<NaiveCascaderOption>> results
    )
    {
        foreach (NaiveCascaderOption node in nodes)
        {
            path.Add(node);
            bool isSelectable = !node.CanExpand || _checkStrategy == NaiveCascaderCheckStrategy.All;
            if (isSelectable)
            {
                string fullLabel = string.Join(Separator, path.Select(o => o.Label));
                if (
                    string.IsNullOrWhiteSpace(query)
                    || fullLabel.Contains(query, StringComparison.OrdinalIgnoreCase)
                )
                {
                    results.Add([.. path]);
                }
            }

            if (node.HasChildren)
            {
                CollectFilteredPaths(node.Children, query, path, results);
            }

            path.RemoveAt(path.Count - 1);
        }
    }

    /// <summary>
    /// Returns whether any selection is currently active in single or multiple mode.
    /// </summary>
    /// <returns>
    /// <c>true</c> if at least one option is selected.
    /// </returns>
    private bool HasActiveSelection() =>
        _isMultiple ? SelectedValues.Count > 0 : _selectedPath.Count > 0;

    /// <summary>
    /// Refreshes visuals and raises <see cref="MultipleSelectionChanged"/>.
    /// </summary>
    private void NotifyMultipleChanged()
    {
        InvalidateVisual();
        _activePanel?.RefreshView();
        MultipleSelectionChanged?.Invoke(SelectedValues);
    }

    /// <summary>
    /// Animates the popup reveal smoothly via VSync <see cref="AnimationClock"/>.
    /// </summary>
    /// <param name="surface">
    /// Popup surface to animate.
    /// </param>
    /// <param name="finalMargin">
    /// Target resting margin.
    /// </param>
    private void AnimatePopupReveal(NaiveCascaderPopupSurface surface, Thickness finalMargin)
    {
        StopOpenAnimation();
        if (!Application.IsRunning || !_isAttached)
        {
            surface.Margin = finalMargin;
            return;
        }

        const double offsetStart = -5.0;
        surface.Margin = new Thickness(finalMargin.Left, finalMargin.Top + offsetStart, 0, 0);

        AnimationClock clock = new(TimeSpan.FromMilliseconds(140), EnterEasing)
        {
            TickCallback = p =>
            {
                double t = Math.Clamp(p, 0.0, 1.0);
                double dy = offsetStart * (1.0 - t);
                surface.Margin = new Thickness(finalMargin.Left, finalMargin.Top + dy, 0, 0);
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
    /// Stops and clears the active popup reveal clock if running.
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
    /// Resolves the focused/validation border color for the active <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Accent border color.
    /// </returns>
    private Color ResolveAccentBorder(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.Primary,
        };

    /// <summary>
    /// Resolves the pointer-hover border color for the active <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Hover border color.
    /// </returns>
    private Color ResolveHoverBorder(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.PrimaryHover,
        };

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

/// <summary>
/// Elevated opaque popover surface hosting <see cref="NaiveCascaderPanel"/>.
/// </summary>
internal sealed class NaiveCascaderPopupSurface : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascaderPopupSurface"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner cascader panel.
    /// </param>
    internal NaiveCascaderPopupSurface(Element content)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = new Thickness(0);
        Content = content;
    }

    /// <summary>
    /// Prevents clicks inside the cascader popup surface from bubbling to the dismissal backdrop.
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
    /// Renders the opaque elevated popover card with NaiveUI drop shadow and Dark Mode hairline outline.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        context.DrawBoxShadow(rect, radius, 16.0, palette.ShadowColor, 0.0, 5.0);
        context.FillRoundedRectangle(rect, radius, radius, palette.PopoverBackground);
        if (palette.IsDark)
        {
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                palette.Border,
                1.0,
                strokeInset: true
            );
        }
    }
}

/// <summary>
/// Composite cascader popup body hosting optional inline search filter, multi-column cascade browser,
/// and optional <c>#action</c> footer bar.
/// </summary>
internal sealed class NaiveCascaderPanel : UserControl
{
    /// <summary>
    /// Fixed height of each cascade column scroll viewport in DIPs.
    /// </summary>
    internal const double ColumnHeight = 204.0;

    /// <summary>
    /// Fixed width of each cascade column in DIPs.
    /// </summary>
    internal const double ColumnWidth = 172.0;

    /// <summary>
    /// Owning <see cref="NaiveCascader"/> instance.
    /// </summary>
    private readonly NaiveCascader _owner;

    /// <summary>
    /// Currently expanded path across visible columns.
    /// </summary>
    private readonly List<NaiveCascaderOption> _activePath = [];

    /// <summary>
    /// Set of option values currently awaiting remote <see cref="NaiveCascader.OnLoad"/> completion.
    /// </summary>
    private readonly HashSet<string> _loadingValues = new(StringComparer.Ordinal);

    /// <summary>
    /// Host container switching between the multi-column cascade view and filtered search list.
    /// </summary>
    private readonly ContentControl _bodyHost;

    /// <summary>
    /// Horizontal stack hosting dynamic cascade columns separated by 1px vertical dividers.
    /// </summary>
    private readonly StackPanel _columnsStack;

    /// <summary>
    /// Current filter search keyword when <see cref="NaiveCascader.IsFilterable"/> is enabled.
    /// </summary>
    private string _filterQuery = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascaderPanel"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning cascader control.
    /// </param>
    internal NaiveCascaderPanel(NaiveCascader owner)
    {
        _owner = owner;
        if (owner.SelectedPath.Count > 0)
        {
            _activePath.AddRange(owner.SelectedPath);
        }
        else if (owner.IsMultiple && owner.SelectedValues.Count > 0)
        {
            owner.TryResolvePath(owner.SelectedValues[0], _activePath);
        }

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0 };

        if (owner.IsFilterable)
        {
            DockPanel searchBar = new()
            {
                LastChildFill = true,
                Padding = new Thickness(10, 7, 10, 7),
            };
            NaiveIcon searchIcon = new(NaiveIconKind.Search, 14.0)
            {
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            TextBox searchBox = new()
            {
                StyleName = NaiveStyleNames.InputBare,
                Placeholder = owner.FilterPlaceholder,
                Background = Color.Transparent,
                BorderBrush = Color.Transparent,
                BorderThickness = 0.0,
                MinHeight = 22.0,
                Padding = new Thickness(0),
                FontSize = 13.0,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
            };
            searchBox.TextChanged += text =>
            {
                _filterQuery = text ?? string.Empty;
                RefreshView();
            };

            DockPanel.SetDock(searchIcon, Dock.Left);
            searchBar.Add(searchIcon);
            searchBar.Add(searchBox);
            root.Add(searchBar);
            root.Add(new NaiveDivider { Height = 1.0, Margin = new Thickness(0) });
        }

        _columnsStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
        _bodyHost = new ContentControl { Content = _columnsStack };
        root.Add(_bodyHost);

        if (owner.ActionContent is not null)
        {
            root.Add(new NaiveDivider { Height = 1.0, Margin = new Thickness(0) });
            root.Add(
                new ContentControl
                {
                    Content = owner.ActionContent,
                    Padding = new Thickness(10, 8, 10, 8),
                }
            );
        }

        Content = root;
        RefreshView();
    }

    /// <summary>
    /// Rebuilds either the filtered path list or the active multi-column cascade view.
    /// </summary>
    internal void RefreshView()
    {
        if (_owner.IsFilterable && !string.IsNullOrWhiteSpace(_filterQuery))
        {
            IReadOnlyList<IReadOnlyList<NaiveCascaderOption>> matches = _owner.FilterOptionPaths(
                _filterQuery
            );
            if (matches.Count == 0)
            {
                _bodyHost.Content = new TextBlock
                {
                    Text = NaiveI18n.Current.NoMatchingOptions,
                    FontSize = 13.0,
                    Foreground = NaiveTheme.ResolvePalette(Theme).Text3,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(24, 32, 24, 32),
                };
                return;
            }

            NaiveCascaderFilterList filterList = new(_owner, matches);
            _bodyHost.Content = new ScrollViewer
            {
                Width = Math.Max(ColumnWidth * 2.0, 320.0),
                MaxHeight = ColumnHeight,
                VerticalScroll = ScrollMode.Auto,
                HorizontalScroll = ScrollMode.Disabled,
                Padding = new Thickness(4),
                Content = filterList,
            };
            return;
        }

        _bodyHost.Content = _columnsStack;
        RebuildColumns();
    }

    /// <summary>
    /// Reconstructs all active cascade columns matching <see cref="_activePath"/>.
    /// </summary>
    private void RebuildColumns()
    {
        _columnsStack.Clear();

        IReadOnlyList<NaiveCascaderOption> currentOptions = _owner.Options;
        int depth = 0;

        while (currentOptions.Count > 0)
        {
            if (depth > 0)
            {
                NaiveDivider colDivider = new NaiveDivider().Vertical();
                colDivider.Width = 1.0;
                colDivider.Margin = new Thickness(0);
                _columnsStack.Add(colDivider);
            }

            NaiveCascaderOption? activeAtDepth =
                depth < _activePath.Count ? _activePath[depth] : null;
            int capturedDepth = depth;

            NaiveCascaderColumnList columnList = new(
                _owner,
                currentOptions,
                activeAtDepth?.Value,
                _loadingValues,
                option => HandleOptionClick(capturedDepth, option),
                option => HandleOptionHover(capturedDepth, option),
                option => _owner.ToggleOptionChecked(option)
            );

            ScrollViewer colScroll = new()
            {
                Width = ColumnWidth,
                Height = ColumnHeight,
                VerticalScroll = ScrollMode.Auto,
                HorizontalScroll = ScrollMode.Disabled,
                Padding = new Thickness(4),
                Content = columnList,
            };
            _columnsStack.Add(colScroll);

            if (activeAtDepth is not null && activeAtDepth.HasChildren)
            {
                currentOptions = activeAtDepth.Children;
                depth++;
            }
            else
            {
                break;
            }
        }
    }

    /// <summary>
    /// Handles pointer hover on an option row, expanding its child column when <c>Hover</c> expand mode is active.
    /// </summary>
    /// <param name="depth">
    /// Zero-based column depth.
    /// </param>
    /// <param name="option">
    /// Hovered option.
    /// </param>
    private void HandleOptionHover(int depth, NaiveCascaderOption option)
    {
        if (
            _owner.ExpandTrigger != NaiveCascaderExpandTrigger.Hover
            || _owner.IsRemote
            || option.Disabled
            || !option.HasChildren
        )
        {
            return;
        }

        if (
            depth < _activePath.Count
            && string.Equals(_activePath[depth].Value, option.Value, StringComparison.Ordinal)
        )
        {
            return;
        }

        ExpandPathTo(depth, option);
        RebuildColumns();
    }

    /// <summary>
    /// Handles clicking an option row: triggers remote loading, expands child columns, or commits selection.
    /// </summary>
    /// <param name="depth">
    /// Zero-based column depth.
    /// </param>
    /// <param name="option">
    /// Clicked option.
    /// </param>
    private void HandleOptionClick(int depth, NaiveCascaderOption option)
    {
        if (option.Disabled)
        {
            return;
        }

        ExpandPathTo(depth, option);

        // Phase 1: Trigger remote lazy loading if node is marked non-leaf without children yet.
        if (
            _owner.IsRemote
            && !option.HasChildren
            && option.IsLeaf == false
            && _owner.OnLoad is not null
        )
        {
            if (_loadingValues.Add(option.Value))
            {
                RebuildColumns();
                _ = LoadChildrenAndRefreshAsync(option);
            }

            return;
        }

        // Phase 2: Multiple mode expands parent columns or toggles leaf checkboxes.
        if (_owner.IsMultiple)
        {
            if (option.HasChildren)
            {
                RebuildColumns();
            }
            else
            {
                _owner.ToggleOptionChecked(option);
            }

            return;
        }

        // Phase 3: Single mode commits selection for leaves (and also for parents when CheckStrategy is All).
        if (option.HasChildren)
        {
            if (_owner.CheckStrategy == NaiveCascaderCheckStrategy.All)
            {
                _owner.CommitSingleSelection([.. _activePath], closePopup: false);
            }

            RebuildColumns();
        }
        else
        {
            _owner.CommitSingleSelection([.. _activePath], closePopup: true);
        }
    }

    /// <summary>
    /// Updates <see cref="_activePath"/> so <paramref name="option"/> sits at <paramref name="depth"/>.
    /// </summary>
    /// <param name="depth">
    /// Zero-based column depth.
    /// </param>
    /// <param name="option">
    /// Option to activate at <paramref name="depth"/>.
    /// </param>
    private void ExpandPathTo(int depth, NaiveCascaderOption option)
    {
        while (_activePath.Count > depth)
        {
            _activePath.RemoveAt(_activePath.Count - 1);
        }

        _activePath.Add(option);
    }

    /// <summary>
    /// Awaits remote child loading and refreshes the cascade columns safely on the UI dispatcher.
    /// </summary>
    /// <param name="option">
    /// Node being loaded asynchronously.
    /// </param>
    private async Task LoadChildrenAndRefreshAsync(NaiveCascaderOption option)
    {
        try
        {
            await _owner.LoadNodeAsync(option);
        }
        finally
        {
            Action finish = () =>
            {
                _loadingValues.Remove(option.Value);
                RefreshView();
            };

            if (Application.IsRunning && Application.Current.Dispatcher is not null)
            {
                Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Normal, finish);
            }
            else
            {
                finish();
            }
        }
    }
}

/// <summary>
/// Stateless single-column cascader option list rendered with <see cref="NaiveTextDrawing"/>, crisp checkboxes,
/// right-aligned chevrons, loading indicators, and active-path highlights.
/// </summary>
internal sealed class NaiveCascaderColumnList : Control
{
    /// <summary>
    /// Standard cascader option row height in DIPs matching NaiveUI (<c>34px</c>).
    /// </summary>
    private const double RowHeight = 34.0;

    /// <summary>
    /// Owning cascader control.
    /// </summary>
    private readonly NaiveCascader _owner;

    /// <summary>
    /// Options rendered inside this column.
    /// </summary>
    private readonly IReadOnlyList<NaiveCascaderOption> _options;

    /// <summary>
    /// Value of the active/expanded option in this column, or <c>null</c>.
    /// </summary>
    private readonly string? _activeValue;

    /// <summary>
    /// Set of option values currently loading remote children.
    /// </summary>
    private readonly IReadOnlySet<string> _loadingValues;

    /// <summary>
    /// Row click handler.
    /// </summary>
    private readonly Action<NaiveCascaderOption> _onClick;

    /// <summary>
    /// Row hover handler.
    /// </summary>
    private readonly Action<NaiveCascaderOption> _onHover;

    /// <summary>
    /// Checkbox toggle handler in multiple selection mode.
    /// </summary>
    private readonly Action<NaiveCascaderOption> _onToggleCheck;

    /// <summary>
    /// Currently hovered row index, or <c>-1</c>.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascaderColumnList"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning cascader control.
    /// </param>
    /// <param name="options">
    /// Options for this column.
    /// </param>
    /// <param name="activeValue">
    /// Currently expanded value in this column.
    /// </param>
    /// <param name="loadingValues">
    /// Set of currently loading option values.
    /// </param>
    /// <param name="onClick">
    /// Row click callback.
    /// </param>
    /// <param name="onHover">
    /// Row hover callback.
    /// </param>
    /// <param name="onToggleCheck">
    /// Multiple-mode checkbox toggle callback.
    /// </param>
    internal NaiveCascaderColumnList(
        NaiveCascader owner,
        IReadOnlyList<NaiveCascaderOption> options,
        string? activeValue,
        IReadOnlySet<string> loadingValues,
        Action<NaiveCascaderOption> onClick,
        Action<NaiveCascaderOption> onHover,
        Action<NaiveCascaderOption> onToggleCheck
    )
    {
        _owner = owner;
        _options = options;
        _activeValue = activeValue;
        _loadingValues = loadingValues;
        _onClick = onClick;
        _onHover = onHover;
        _onToggleCheck = onToggleCheck;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Focusable = false;
    }

    /// <summary>
    /// Measures total height across all options in this column.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired column dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width =
            !double.IsInfinity(availableSize.Width) && availableSize.Width > 0
                ? availableSize.Width
                : NaiveCascaderPanel.ColumnWidth - 8.0;
        return new Size(width, Math.Max(RowHeight, _options.Count * RowHeight));
    }

    /// <summary>
    /// Renders option rows, hover highlights, multiple-mode checkboxes, labels, and trailing chevrons/checkmarks.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (_options.Count == 0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = 14.0,
            Weight = FontWeight.Normal,
        };

        bool multiple = _owner.IsMultiple;
        string? selectedSingleValue = _owner.SelectedValue;

        int firstRow = 0;
        int lastRow = _options.Count - 1;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
        {
            firstRow = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / RowHeight));
            lastRow = Math.Min(
                _options.Count - 1,
                (int)Math.Floor((clip.Bottom - Bounds.Y) / RowHeight)
            );
        }

        for (int i = firstRow; i <= lastRow; i++)
        {
            NaiveCascaderOption opt = _options[i];
            double y = i * RowHeight;
            Rect drawRect = new(Bounds.X, Bounds.Y + y, Bounds.Width, RowHeight);

            bool isActive = string.Equals(opt.Value, _activeValue, StringComparison.Ordinal);
            bool isSelectedLeaf =
                !multiple
                && string.Equals(opt.Value, selectedSingleValue, StringComparison.Ordinal);

            if (!opt.Disabled && (i == _hoveredIndex || isActive))
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
            }

            double textLeft = drawRect.X + 10.0;
            if (multiple)
            {
                const double boxSize = 14.0;
                double boxX = drawRect.X + 8.0;
                double boxY = drawRect.Y + (RowHeight - boxSize) * 0.5;
                Rect boxRect = new(boxX, boxY, boxSize, boxSize);

                bool? checkState = _owner.GetOptionCheckState(opt);
                DrawCheckbox(context, boxRect, checkState, opt.Disabled, palette);
                textLeft = boxRect.Right + 8.0;
            }

            Color fg =
                opt.Disabled ? palette.TextDisabled
                : (isActive || isSelectedLeaf) ? palette.Primary
                : palette.Text2;
            FontWeight weight =
                (isActive || isSelectedLeaf) ? FontWeight.Medium : FontWeight.Normal;

            double rightReserve = 24.0;
            Rect textRect = new(
                textLeft,
                drawRect.Y,
                Math.Max(0.0, drawRect.Right - rightReserve - textLeft),
                RowHeight
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                opt.Label,
                textRect,
                fg,
                fontSize: 14.0,
                fontWeight: weight,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            // Trailing chevron, loading indicator, or single-mode checkmark.
            const double trailingSize = 13.0;
            Rect trailingRect = new(
                drawRect.Right - 8.0 - trailingSize,
                drawRect.Y + (RowHeight - trailingSize) * 0.5,
                trailingSize,
                trailingSize
            );
            if (_loadingValues.Contains(opt.Value))
            {
                NaiveIcons.Draw(context, NaiveIconKind.Loading, trailingRect, palette.Primary);
            }
            else if (opt.CanExpand)
            {
                Color chevronColor =
                    opt.Disabled ? palette.TextDisabled
                    : isActive ? palette.Primary
                    : palette.Text3;
                NaiveIcons.Draw(context, NaiveIconKind.ChevronRight, trailingRect, chevronColor);
            }
            else if (isSelectedLeaf)
            {
                NaiveIcons.Draw(context, NaiveIconKind.Check, trailingRect, palette.Primary);
            }
        }
    }

    /// <summary>
    /// Updates hover highlight and triggers hover-expansion when enabled.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int hit = HitTestRowIndex(pos);

        CursorType? nextCursor = hit >= 0 ? CursorType.Hand : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            InvalidateVisual();
            if (hit >= 0)
            {
                _onHover(_options[hit]);
            }
        }
    }

    /// <summary>
    /// Clears hover state and resets cursor when the pointer leaves the column.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (Cursor is not null)
        {
            Cursor = null;
        }

        if (_hoveredIndex >= 0)
        {
            _hoveredIndex = -1;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles clicking checkboxes or option rows in O(1) directly from row geometry.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left)
        {
            return;
        }

        Point pos = e.GetPosition(this);
        int hit = HitTestRowIndex(pos);
        if (hit < 0)
        {
            return;
        }

        e.Handled = true;
        if (_owner.IsMultiple && GetCheckboxHitRect(hit).Contains(pos))
        {
            _onToggleCheck(_options[hit]);
        }
        else
        {
            _onClick(_options[hit]);
        }
    }

    /// <summary>
    /// Computes the enabled option index under <paramref name="pos"/> in O(1) from uniform row height.
    /// </summary>
    /// <param name="pos">
    /// Pointer coordinates local to this column list.
    /// </param>
    /// <returns>
    /// Zero-based enabled option index, or <c>-1</c> if outside bounds or disabled.
    /// </returns>
    private int HitTestRowIndex(Point pos)
    {
        if (pos.X < 0.0 || pos.X > Bounds.Width || pos.Y < 0.0)
        {
            return -1;
        }

        int idx = (int)Math.Floor(pos.Y / RowHeight);
        return idx >= 0 && idx < _options.Count && !_options[idx].Disabled ? idx : -1;
    }

    /// <summary>
    /// Computes the expanded checkbox hit rectangle in local coordinates for <paramref name="rowIndex"/>.
    /// </summary>
    /// <param name="rowIndex">
    /// Zero-based row index.
    /// </param>
    /// <returns>
    /// Local hit rectangle covering the checkbox and its surrounding click target.
    /// </returns>
    private static Rect GetCheckboxHitRect(int rowIndex)
    {
        const double boxSize = 14.0;
        double boxY = rowIndex * RowHeight + (RowHeight - boxSize) * 0.5;
        return new Rect(4.0, boxY - 4.0, boxSize + 8.0, boxSize + 8.0);
    }

    /// <summary>
    /// Draws a NaiveUI tri-state checkbox (unchecked, checked with checkmark, or indeterminate with horizontal bar).
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Checkbox bounds in DIPs.
    /// </param>
    /// <param name="state">
    /// <c>true</c> checked, <c>false</c> unchecked, or <c>null</c> indeterminate.
    /// </param>
    /// <param name="disabled">
    /// Whether the option is disabled.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    internal static void DrawCheckbox(
        IGraphicsContext context,
        Rect rect,
        bool? state,
        bool disabled,
        NaivePalette palette
    )
    {
        bool filled = state != false;
        if (filled)
        {
            Color fill = disabled ? palette.Primary.WithAlpha(110) : palette.Primary;
            context.FillRoundedRectangle(rect, 2.0, 2.0, fill);
            Color markColor = palette.PrimaryText;
            if (state == true)
            {
                Rect checkRect = new(
                    rect.X + 2.0,
                    rect.Y + 2.0,
                    rect.Width - 4.0,
                    rect.Height - 4.0
                );
                NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, markColor);
            }
            else
            {
                double midY = rect.Y + rect.Height * 0.5;
                context.DrawLine(
                    new Point(rect.X + 3.0, midY),
                    new Point(rect.Right - 3.0, midY),
                    markColor,
                    1.8,
                    pixelSnap: true
                );
            }
        }
        else
        {
            Color bg = disabled ? palette.InputDisabledBackground : palette.InputBackground;
            Color border = disabled ? palette.Divider : palette.Border;
            context.FillRoundedRectangle(rect, 2.0, 2.0, bg);
            context.DrawRoundedRectangle(rect, 2.0, 2.0, border, 1.0, strokeInset: true);
        }
    }
}

/// <summary>
/// Stateless filtered full-path option list rendered inside <see cref="NaiveCascaderPanel"/> when searching.
/// </summary>
internal sealed class NaiveCascaderFilterList : Control
{
    /// <summary>
    /// Standard filtered result row height in DIPs.
    /// </summary>
    private const double RowHeight = 34.0;

    /// <summary>
    /// Owning cascader control.
    /// </summary>
    private readonly NaiveCascader _owner;

    /// <summary>
    /// Matching full paths.
    /// </summary>
    private readonly IReadOnlyList<IReadOnlyList<NaiveCascaderOption>> _paths;

    /// <summary>
    /// Currently hovered row index, or <c>-1</c>.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCascaderFilterList"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning cascader control.
    /// </param>
    /// <param name="paths">
    /// Matching option paths.
    /// </param>
    internal NaiveCascaderFilterList(
        NaiveCascader owner,
        IReadOnlyList<IReadOnlyList<NaiveCascaderOption>> paths
    )
    {
        _owner = owner;
        _paths = paths;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Focusable = false;
    }

    /// <summary>
    /// Measures total height across all filtered path results.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired list dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width =
            !double.IsInfinity(availableSize.Width) && availableSize.Width > 0
                ? availableSize.Width
                : 312.0;
        return new Size(width, Math.Max(RowHeight, _paths.Count * RowHeight));
    }

    /// <summary>
    /// Renders filtered path rows with optional multiple-mode checkboxes or single-mode checkmarks.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = new()
        {
            FontFamily = FontFamily,
            FontSize = 14.0,
            Weight = FontWeight.Normal,
        };

        bool multiple = _owner.IsMultiple;
        string? selectedSingleValue = _owner.SelectedValue;

        if (_paths.Count == 0)
        {
            return;
        }

        int firstRow = 0;
        int lastRow = _paths.Count - 1;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
        {
            firstRow = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / RowHeight));
            lastRow = Math.Min(
                _paths.Count - 1,
                (int)Math.Floor((clip.Bottom - Bounds.Y) / RowHeight)
            );
        }

        for (int i = firstRow; i <= lastRow; i++)
        {
            IReadOnlyList<NaiveCascaderOption> path = _paths[i];
            NaiveCascaderOption leaf = path[^1];
            bool disabled = IsPathDisabled(path);
            double y = i * RowHeight;
            Rect drawRect = new(Bounds.X, Bounds.Y + y, Bounds.Width, RowHeight);

            if (!disabled && i == _hoveredIndex)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
            }

            double textLeft = drawRect.X + 10.0;
            if (multiple)
            {
                const double boxSize = 14.0;
                Rect boxRect = new(
                    drawRect.X + 8.0,
                    drawRect.Y + (RowHeight - boxSize) * 0.5,
                    boxSize,
                    boxSize
                );
                NaiveCascaderColumnList.DrawCheckbox(
                    context,
                    boxRect,
                    _owner.GetOptionCheckState(leaf),
                    disabled,
                    palette
                );
                textLeft = boxRect.Right + 8.0;
            }

            bool isSelected =
                !multiple
                && string.Equals(leaf.Value, selectedSingleValue, StringComparison.Ordinal);
            Color fg =
                disabled ? palette.TextDisabled
                : isSelected ? palette.Primary
                : palette.Text2;

            string display = FormatPathLabel(path, _owner.Separator);
            Rect textRect = new(
                textLeft,
                drawRect.Y,
                Math.Max(0.0, drawRect.Right - 26.0 - textLeft),
                RowHeight
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                display,
                textRect,
                fg,
                fontSize: 14.0,
                fontWeight: isSelected ? FontWeight.Medium : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (isSelected)
            {
                const double iconSize = 13.0;
                Rect checkRect = new(
                    drawRect.Right - 8.0 - iconSize,
                    drawRect.Y + (RowHeight - iconSize) * 0.5,
                    iconSize,
                    iconSize
                );
                NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, palette.Primary);
            }
        }
    }

    /// <summary>
    /// Updates row hover highlight on pointer movement.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitTestFilteredRow(e.GetPosition(this));
        CursorType? nextCursor = hit >= 0 ? CursorType.Hand : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Selects or toggles the clicked filtered path.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left)
        {
            return;
        }

        int hit = HitTestFilteredRow(e.GetPosition(this));
        if (hit < 0)
        {
            return;
        }

        e.Handled = true;
        if (_owner.IsMultiple)
        {
            _owner.ToggleOptionChecked(_paths[hit][^1]);
        }
        else
        {
            _owner.CommitSingleSelection(_paths[hit], closePopup: true);
        }
    }

    /// <summary>
    /// Resolves the enabled filtered row index at <paramref name="pos"/> in O(1) time.
    /// </summary>
    /// <param name="pos">
    /// Local pointer position.
    /// </param>
    /// <returns>
    /// Matching enabled row index, or <c>-1</c>.
    /// </returns>
    private int HitTestFilteredRow(Point pos)
    {
        if (pos.X < 0.0 || pos.X > Bounds.Width || pos.Y < 0.0 || _paths.Count == 0)
        {
            return -1;
        }

        int idx = (int)(pos.Y / RowHeight);
        if (idx >= 0 && idx < _paths.Count && !IsPathDisabled(_paths[idx]))
        {
            return idx;
        }

        return -1;
    }

    /// <summary>
    /// Checks whether any segment in <paramref name="path"/> is disabled without LINQ allocations.
    /// </summary>
    /// <param name="path">
    /// Cascader option path.
    /// </param>
    /// <returns>
    /// <c>true</c> if any option in the path is disabled; otherwise <c>false</c>.
    /// </returns>
    private static bool IsPathDisabled(IReadOnlyList<NaiveCascaderOption> path)
    {
        for (int i = 0; i < path.Count; i++)
        {
            if (path[i].Disabled)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Joins option labels along <paramref name="path"/> using <paramref name="separator"/> without LINQ iterator allocations.
    /// </summary>
    /// <param name="path">
    /// Cascader option path.
    /// </param>
    /// <param name="separator">
    /// Display separator string.
    /// </param>
    /// <returns>
    /// Joined path string.
    /// </returns>
    private static string FormatPathLabel(IReadOnlyList<NaiveCascaderOption> path, string separator)
    {
        if (path.Count == 0)
        {
            return string.Empty;
        }

        if (path.Count == 1)
        {
            return path[0].Label;
        }

        string[] labels = new string[path.Count];
        for (int i = 0; i < path.Count; i++)
        {
            labels[i] = path[i].Label;
        }

        return string.Join(separator, labels);
    }
}
