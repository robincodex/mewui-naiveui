using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Controls preferred dropdown popup anchor placement for <see cref="NaiveSelect"/>.
/// </summary>
public enum NaiveSelectPlacement
{
    /// <summary>
    /// Opens below the trigger aligned with its left edge, flipping upward if clipped.
    /// </summary>
    BottomStart,

    /// <summary>
    /// Opens below the trigger aligned with its right edge, flipping upward if clipped.
    /// </summary>
    BottomEnd,

    /// <summary>
    /// Opens above the trigger aligned with its left edge, flipping downward if clipped.
    /// </summary>
    TopStart,

    /// <summary>
    /// Opens above the trigger aligned with its right edge, flipping downward if clipped.
    /// </summary>
    TopEnd,
}

/// <summary>
/// Represents a selectable item inside a <see cref="NaiveSelect"/> dropdown menu.
/// </summary>
/// <param name="Label">
/// Display text rendered in the menu and trigger input.
/// </param>
/// <param name="Value">
/// Unique logical value associated with this option.
/// </param>
/// <param name="Disabled">
/// When <c>true</c>, renders dimmed and prevents selection via pointer or keyboard.
/// </param>
/// <param name="Group">
/// Optional group section heading used when flat options are organized into named sections.
/// </param>
/// <param name="Tag">
/// Optional user-defined payload associated with this option.
/// </param>
public sealed record NaiveSelectOption(
    string Label,
    string Value,
    bool Disabled = false,
    string? Group = null,
    object? Tag = null
);

/// <summary>
/// Represents a labeled group of options inside a <see cref="NaiveSelect"/> dropdown menu,
/// mirroring NaiveUI's <c>SelectGroupOption</c>.
/// </summary>
/// <param name="Label">
/// Group section header text.
/// </param>
/// <param name="Children">
/// Selectable options belonging to this group.
/// </param>
/// <param name="Key">
/// Optional stable group identifier.
/// </param>
public sealed record NaiveSelectGroupOption(
    string Label,
    IReadOnlyList<NaiveSelectOption> Children,
    string? Key = null
);

/// <summary>
/// NaiveUI selector component matching <c>n-select</c> with single and multiple selection, removable tags,
/// <c>max-tag-count</c> (numeric and responsive), grouped options, client-side &amp; remote filtering, dynamic
/// creatable <c>tag</c> mode, fallback options, custom <c>render-label</c> / <c>render-option</c> /
/// <c>render-tag</c>, <c>#header</c> / <c>#action</c> / <c>#empty</c> slots, clearable, loading spinner,
/// checkmark toggle, validation statuses, sizes, <see cref="NaiveInputGroup"/> joining, and keyboard navigation.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>数据录入/选择器</c> and NaiveUI web <c>n-select</c>. Renders dropdown items via
/// stateless <see cref="NaiveTextDrawing"/> inside an opaque elevated <see cref="OverlayLayer"/> popup with
/// VSync <see cref="AnimationClock"/> reveal and zero layout mutations inside <see cref="OnRender"/>.
/// </remarks>
public class NaiveSelect : UserControl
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
    /// Root dock panel inside the trigger frame pairing selection content and trailing status/chevron slot.
    /// </summary>
    private readonly DockPanel _triggerDock;

    /// <summary>
    /// Content host switching cleanly between single display text, inline filter input, and multiple tag chips.
    /// </summary>
    private readonly ContentControl _triggerContentHost;

    /// <summary>
    /// Trailing icon host showing chevron arrow, search icon, hover clear button, or loading spinner.
    /// </summary>
    private readonly ContentControl _trailingHost;

    /// <summary>
    /// Compact non-focusable inline clear button (<c>×</c>) shown on hover when <see cref="IsClearable"/> is enabled.
    /// </summary>
    private readonly NaiveInputIconTrigger _clearButton;

    /// <summary>
    /// Inline VSync-animated spinner displayed when <see cref="IsLoading"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveIcon _loadingIcon;

    /// <summary>
    /// Trailing indicator icon displaying chevron down/up or search glyph.
    /// </summary>
    private readonly NaiveIcon _arrowIcon;

    /// <summary>
    /// Chromeless inline filter input shown inside the trigger when <see cref="IsFilterable"/> or <see cref="IsTag"/> is enabled.
    /// </summary>
    private readonly TextBox _filterInput;

    /// <summary>
    /// Static flat options configured via <see cref="SetOptions(IEnumerable{NaiveSelectOption})"/>.
    /// </summary>
    private readonly List<NaiveSelectOption> _staticOptions = [];

    /// <summary>
    /// Static grouped options configured via <see cref="SetGroupedOptions"/>.
    /// </summary>
    private readonly List<NaiveSelectGroupOption> _staticGroups = [];

    /// <summary>
    /// Options created dynamically via <see cref="IsTag"/> mode so selected created tags retain metadata across filters.
    /// </summary>
    private readonly List<NaiveSelectOption> _createdTagOptions = [];

    /// <summary>
    /// Ordered selected values in multiple-selection mode.
    /// </summary>
    private readonly List<string> _values = [];

    /// <summary>
    /// Lookup set backing <see cref="_values"/> for fast selected-state checks.
    /// </summary>
    private readonly HashSet<string> _valueSet = new(StringComparer.Ordinal);

    /// <summary>
    /// Currently filtered flattened dropdown menu entries (group headers, selectable options, and optional created tag).
    /// </summary>
    private readonly List<NaiveSelectMenuEntry> _resolvedEntries = [];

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
    /// Active window hosting the currently open dropdown overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Active overlay backdrop mounted inside <see cref="_hostWindow"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    private NaiveSelectOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active popup card surface inside <see cref="_activeOverlay"/>.
    /// </summary>
    private NaiveSelectPopupSurface? _activePopupSurface;

    /// <summary>
    /// Active popup vertical stack arranging header, scroll list, and action footer.
    /// </summary>
    private StackPanel? _activePopupRootStack;

    /// <summary>
    /// Active scroll viewer enclosing dropdown options.
    /// </summary>
    private ScrollViewer? _activeScrollViewer;

    /// <summary>
    /// Ordinal value-to-option lookup table rebuilt whenever options or created tags change,
    /// keeping <see cref="FindOptionByValue"/> O(1) across flat options, grouped options, and tags.
    /// </summary>
    private readonly Dictionary<string, NaiveSelectOption> _optionByValue = new(
        StringComparer.Ordinal
    );

    /// <summary>
    /// Active custom row hosts mounted when <see cref="RenderOption"/> is set, enabling O(N) in-place
    /// highlight updates without rebuilding the entire popup stack on arrow-key navigation.
    /// </summary>
    private readonly List<(int EntryIndex, NaiveSelectCustomRowHost Host)> _activeCustomRows = [];

    /// <summary>
    /// Active stateless option list control when custom option rendering is not in use.
    /// </summary>
    private NaiveSelectMenuList? _activeMenuList;

    /// <summary>
    /// Active VSync animation clock driving the dropdown reveal motion.
    /// </summary>
    private AnimationClock? _openClock;

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private string? _value;

    /// <summary>
    /// Backing field for <see cref="IsMultiple"/>.
    /// </summary>
    private bool _isMultiple;

    /// <summary>
    /// Backing field for <see cref="IsFilterable"/>.
    /// </summary>
    private bool _isFilterable;

    /// <summary>
    /// Backing field for <see cref="IsRemote"/>.
    /// </summary>
    private bool _isRemote;

    /// <summary>
    /// Backing field for <see cref="IsTag"/>.
    /// </summary>
    private bool _isTag;

    /// <summary>
    /// Backing field for <see cref="ClearFilterAfterSelect"/>.
    /// </summary>
    private bool _clearFilterAfterSelect = true;

    /// <summary>
    /// Backing field for <see cref="Filter"/>.
    /// </summary>
    private Func<string, NaiveSelectOption, bool>? _filter;

    /// <summary>
    /// Backing field for <see cref="EnableFallbackOption"/>.
    /// </summary>
    private bool _enableFallbackOption = true;

    /// <summary>
    /// Backing field for <see cref="FallbackOptionFactory"/>.
    /// </summary>
    private Func<string, NaiveSelectOption>? _fallbackOptionFactory;

    /// <summary>
    /// Backing field for <see cref="MaxTagCount"/>.
    /// </summary>
    private int? _maxTagCount;

    /// <summary>
    /// Backing field for <see cref="IsMaxTagCountResponsive"/>.
    /// </summary>
    private bool _isMaxTagCountResponsive;

    /// <summary>
    /// Backing field for <see cref="IsClearable"/>.
    /// </summary>
    private bool _isClearable;

    /// <summary>
    /// Backing field for <see cref="IsLoading"/>.
    /// </summary>
    private bool _isLoading;

    /// <summary>
    /// Backing field for <see cref="ShowArrow"/>.
    /// </summary>
    private bool _showArrow = true;

    /// <summary>
    /// Backing field for <see cref="ShowCheckmark"/>.
    /// </summary>
    private bool _showCheckmark = true;

    /// <summary>
    /// Backing field for <see cref="ConsistentMenuWidth"/>.
    /// </summary>
    private bool _consistentMenuWidth = true;

    /// <summary>
    /// Backing field for <see cref="MaxDropdownHeight"/>.
    /// </summary>
    private double _maxDropdownHeight = 264.0;

    /// <summary>
    /// Backing field for <see cref="Placement"/>.
    /// </summary>
    private NaiveSelectPlacement _placement = NaiveSelectPlacement.BottomStart;

    /// <summary>
    /// Backing field for <see cref="SelectSize"/>.
    /// </summary>
    private NaiveSize _selectSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Explicit custom empty-state text override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customEmptyText;

    /// <summary>
    /// Tracks whether this select control is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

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
    /// Backing field for <see cref="RenderLabel"/>.
    /// </summary>
    private Func<NaiveSelectOption, string>? _renderLabel;

    /// <summary>
    /// Backing field for <see cref="RenderOption"/>.
    /// </summary>
    private Func<NaiveSelectOption, bool, Element>? _renderOption;

    /// <summary>
    /// Backing field for <see cref="RenderTag"/>.
    /// </summary>
    private Func<NaiveSelectOption, Action, Element>? _renderTag;

    /// <summary>
    /// Selective corner bitmask assigned when joined inside a <see cref="NaiveInputGroup"/>.
    /// </summary>
    private NaiveButton.ButtonCornerMask _groupCornerMask = NaiveButton.ButtonCornerMask.All;

    /// <summary>
    /// Cached available tag-strip width used when <see cref="IsMaxTagCountResponsive"/> is <c>true</c>.
    /// </summary>
    private double _lastComputedTagsWidth = -1.0;

    /// <summary>
    /// Cached responsive visible tag limit computed from <see cref="_lastComputedTagsWidth"/>.
    /// </summary>
    private int _responsiveVisibleLimit = int.MaxValue;

    /// <summary>
    /// Active keyboard/hover highlight index inside <see cref="_resolvedEntries"/>.
    /// </summary>
    private int _highlightedIndex = -1;

    /// <summary>
    /// Tracks whether the embedded <see cref="_filterInput"/> currently holds keyboard focus.
    /// </summary>
    private bool _isFilterFocused;

    /// <summary>
    /// Suppresses recursive search notifications when resetting <see cref="_filterInput"/> text programmatically.
    /// </summary>
    private bool _suppressFilterSync;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Re-entrancy guard coalescing deferred responsive tag strip rebuilds scheduled from <see cref="ArrangeContent"/>.
    /// </summary>
    private bool _pendingResponsiveRebuild;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSelect"/> class.
    /// </summary>
    /// <param name="placeholder">
    /// Optional initial placeholder prompt text, or <see langword="null"/> to follow <see cref="NaiveI18n.Current"/>.
    /// </param>
    public NaiveSelect(string? placeholder = null)
    {
        _customPlaceholder = placeholder;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = true;
        Cursor = CursorType.Hand;

        _triggerContentHost = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _clearButton = new NaiveInputIconTrigger(
            NaiveIconKind.Close,
            iconSize: 10.0,
            isCircularBadge: true
        )
        {
            VerticalAlignment = VerticalAlignment.Center,
        };
        _clearButton.Clicked += HandleClearClicked;

        _loadingIcon = new NaiveIcon(NaiveIconKind.Loading, 14.0)
        {
            IsSpinning = true,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _arrowIcon = new NaiveIcon(NaiveIconKind.ChevronDown, 14.0)
        {
            VerticalAlignment = VerticalAlignment.Center,
        };

        _trailingHost = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
        };

        _filterInput = new TextBox
        {
            StyleName = NaiveStyleNames.InputBare,
            Placeholder = Placeholder,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _filterInput.TextChanged += HandleFilterTextChanged;
        _filterInput.GotFocus += HandleFilterGotFocus;
        _filterInput.LostFocus += HandleFilterLostFocus;
        _filterInput.KeyDown += HandleFilterKeyDown;

        _triggerDock = new DockPanel { LastChildFill = true };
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
    /// Occurs when the selected single value changes via user selection or <see cref="Value"/> assignment.
    /// </summary>
    public event Action<string?, NaiveSelectOption?>? ValueChanged;

    /// <summary>
    /// Occurs when the selected values collection changes in <see cref="IsMultiple"/> mode.
    /// </summary>
    public event Action<IReadOnlyList<string>, IReadOnlyList<NaiveSelectOption>>? ValuesChanged;

    /// <summary>
    /// Occurs when the selection is cleared via the inline clear button or <see cref="Clear"/>.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Occurs when the filter query changes (particularly useful in <see cref="IsRemote"/> mode).
    /// </summary>
    public event Action<string>? Search;

    /// <summary>
    /// Occurs when the dropdown popup opens or closes.
    /// </summary>
    public event Action<bool>? ShowChanged;

    /// <summary>
    /// Occurs when a user creates and selects a brand-new option in <see cref="IsTag"/> mode.
    /// </summary>
    public event Action<NaiveSelectOption>? OptionCreated;

    /// <summary>
    /// Gets or sets the placeholder text rendered when no value is selected
    /// (defaults to <see cref="NaiveLocale.SelectPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.SelectPlaceholder;
        set
        {
            string normalized = value ?? string.Empty;
            if (!string.Equals(_customPlaceholder, normalized, StringComparison.Ordinal))
            {
                _customPlaceholder = normalized;
                RebuildTriggerContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether multiple options can be selected simultaneously as tag chips.
    /// </summary>
    public bool IsMultiple
    {
        get => _isMultiple;
        set
        {
            if (_isMultiple != value)
            {
                _isMultiple = value;
                ApplySizeMetrics();
                RecomputeResponsiveTagLimit();
                RebuildTriggerContent();
                UpdateTrailingIndicator();
                if (IsOpen && _hostWindow is not null)
                {
                    RefreshPopupContents(_hostWindow, reposition: true);
                }

                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the active selected value in single-selection mode (and mirrors the first selected value in multiple mode).
    /// </summary>
    public string? Value
    {
        get => _value;
        set
        {
            if (string.Equals(_value, value, StringComparison.Ordinal))
            {
                return;
            }

            _value = value;
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: false);
            }

            InvalidateVisual();
            ValueChanged?.Invoke(_value, SelectedOption);
        }
    }

    /// <summary>
    /// Gets the resolved option matching <see cref="Value"/> (including fallback synthesis when enabled), or <c>null</c>.
    /// </summary>
    public NaiveSelectOption? SelectedOption =>
        _value is not null ? ResolveDisplayOption(_value) : null;

    /// <summary>
    /// Gets the ordered list of selected values in <see cref="IsMultiple"/> mode.
    /// </summary>
    public IReadOnlyList<string> Values
    {
        get => _values;
        set => SetValuesInternal(value ?? [], notify: true);
    }

    /// <summary>
    /// Gets the ordered list of resolved options corresponding to <see cref="Values"/>.
    /// </summary>
    public IReadOnlyList<NaiveSelectOption> SelectedOptions
    {
        get
        {
            if (_values.Count == 0)
            {
                return [];
            }

            List<NaiveSelectOption> list = new(_values.Count);
            foreach (string v in _values)
            {
                if (ResolveDisplayOption(v) is { } opt)
                {
                    list.Add(opt);
                }
            }

            return list;
        }
    }

    /// <summary>
    /// Gets or sets whether typing inside the trigger filters options in the dropdown menu.
    /// </summary>
    public bool IsFilterable
    {
        get => _isFilterable;
        set
        {
            if (_isFilterable != value)
            {
                _isFilterable = value;
                RebuildTriggerContent();
                UpdateTrailingIndicator();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether remote search mode is enabled, disabling local filtering so <see cref="Search"/>
    /// consumers supply updated options asynchronously.
    /// </summary>
    public bool IsRemote
    {
        get => _isRemote;
        set
        {
            if (_isRemote != value)
            {
                _isRemote = value;
                if (IsOpen && _hostWindow is not null)
                {
                    RefreshPopupContents(_hostWindow, reposition: true);
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets whether users can create new options dynamically from typed query text.
    /// </summary>
    public bool IsTag
    {
        get => _isTag;
        set
        {
            if (_isTag != value)
            {
                _isTag = value;
                RebuildTriggerContent();
                UpdateTrailingIndicator();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether selecting an option clears the active filter input text (defaults to <c>true</c>).
    /// </summary>
    public bool ClearFilterAfterSelect
    {
        get => _clearFilterAfterSelect;
        set => _clearFilterAfterSelect = value;
    }

    /// <summary>
    /// Gets or sets an optional custom filter predicate evaluated when <see cref="IsFilterable"/> is <c>true</c>
    /// and <see cref="IsRemote"/> is <c>false</c>.
    /// </summary>
    public Func<string, NaiveSelectOption, bool>? Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: true);
            }
        }
    }

    /// <summary>
    /// Gets or sets whether values absent from the current option list synthesize display labels automatically
    /// (defaults to <c>true</c>).
    /// </summary>
    public bool EnableFallbackOption
    {
        get => _enableFallbackOption;
        set
        {
            if (_enableFallbackOption != value)
            {
                _enableFallbackOption = value;
                RebuildTriggerContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a factory constructing fallback options for selected values absent from the option list.
    /// </summary>
    public Func<string, NaiveSelectOption>? FallbackOptionFactory
    {
        get => _fallbackOptionFactory;
        set
        {
            _fallbackOptionFactory = value;
            RebuildTriggerContent();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an explicit maximum count of visible tag chips before collapsing excess selections into <c>+N</c>.
    /// </summary>
    public int? MaxTagCount
    {
        get => _maxTagCount;
        set
        {
            int? normalized = value.HasValue ? Math.Max(0, value.Value) : null;
            if (_maxTagCount != normalized)
            {
                _maxTagCount = normalized;
                RebuildTriggerContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether excess multiple-mode tag chips automatically collapse into <c>+N</c> on a single row
    /// based on available control width.
    /// </summary>
    public bool IsMaxTagCountResponsive
    {
        get => _isMaxTagCountResponsive;
        set
        {
            if (_isMaxTagCountResponsive != value)
            {
                _isMaxTagCountResponsive = value;
                ApplySizeMetrics();
                RecomputeResponsiveTagLimit();
                RebuildTriggerContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether hovering over a populated selector reveals a circular inline clear (<c>×</c>) button.
    /// </summary>
    public bool IsClearable
    {
        get => _isClearable;
        set
        {
            if (_isClearable != value)
            {
                _isClearable = value;
                UpdateTrailingIndicator();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the selector displays an animated loading spinner indicator.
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
                if (IsOpen && _hostWindow is not null)
                {
                    RefreshPopupContents(_hostWindow, reposition: true);
                }

                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the trailing chevron / search indicator arrow is displayed (defaults to <c>true</c>).
    /// </summary>
    public bool ShowArrow
    {
        get => _showArrow;
        set
        {
            if (_showArrow != value)
            {
                _showArrow = value;
                UpdateTrailingIndicator();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether selected options display a trailing checkmark icon inside the dropdown menu (defaults to <c>true</c>).
    /// </summary>
    public bool ShowCheckmark
    {
        get => _showCheckmark;
        set
        {
            if (_showCheckmark != value)
            {
                _showCheckmark = value;
                _activeMenuList?.SetShowCheckmark(value);
                if (IsOpen && _renderOption is not null && _hostWindow is not null)
                {
                    RefreshPopupContents(_hostWindow, reposition: false);
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the dropdown popup matches the trigger width rather than expanding to fit long option labels.
    /// </summary>
    public bool ConsistentMenuWidth
    {
        get => _consistentMenuWidth;
        set
        {
            if (_consistentMenuWidth != value)
            {
                _consistentMenuWidth = value;
                if (IsOpen && _hostWindow is not null)
                {
                    RefreshPopupContents(_hostWindow, reposition: true);
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets the maximum height of the scrollable dropdown option viewport in DIPs (defaults to <c>264</c>).
    /// </summary>
    public double MaxDropdownHeight
    {
        get => _maxDropdownHeight;
        set => _maxDropdownHeight = Math.Clamp(value, 80.0, 640.0);
    }

    /// <summary>
    /// Gets or sets the preferred dropdown popup placement relative to the trigger control.
    /// </summary>
    public NaiveSelectPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>
    /// Gets or sets the NaiveUI height and typography tier.
    /// </summary>
    public NaiveSize SelectSize
    {
        get => _selectSize;
        set
        {
            if (_selectSize != value)
            {
                _selectSize = value;
                ApplySizeMetrics();
                RecomputeResponsiveTagLimit();
                RebuildTriggerContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the validation border status (<c>Default</c>, <c>Success</c>, <c>Warning</c>, or <c>Error</c>).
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
    /// Gets or sets the default text displayed inside the dropdown when no options match
    /// (defaults to <see cref="NaiveLocale.NoData"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string EmptyText
    {
        get => _customEmptyText ?? NaiveI18n.Current.NoData;
        set
        {
            string normalized = value ?? string.Empty;
            if (!string.Equals(_customEmptyText, normalized, StringComparison.Ordinal))
            {
                _customEmptyText = normalized;
                if (IsOpen && _hostWindow is not null)
                {
                    RefreshPopupContents(_hostWindow, reposition: true);
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets fixed header content rendered above the dropdown option list (<c>#header</c> slot).
    /// </summary>
    public Element? HeaderContent
    {
        get => _headerContent;
        set
        {
            _headerContent = value;
            if (IsOpen && _hostWindow is not null)
            {
                RebuildPopupStructure(_hostWindow);
            }
        }
    }

    /// <summary>
    /// Gets or sets fixed footer action content rendered below the dropdown option list (<c>#action</c> slot).
    /// </summary>
    public Element? ActionContent
    {
        get => _actionContent;
        set
        {
            _actionContent = value;
            if (IsOpen && _hostWindow is not null)
            {
                RebuildPopupStructure(_hostWindow);
            }
        }
    }

    /// <summary>
    /// Gets or sets custom empty-state content displayed when no options match (<c>#empty</c> slot).
    /// </summary>
    public Element? EmptyContent
    {
        get => _emptyContent;
        set
        {
            _emptyContent = value;
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: true);
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional text formatter overriding default option labels in both trigger and dropdown rows.
    /// </summary>
    public Func<NaiveSelectOption, string>? RenderLabel
    {
        get => _renderLabel;
        set
        {
            _renderLabel = value;
            RebuildTriggerContent();
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: true);
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom element factory rendering each dropdown option row (<c>(option, isSelected)</c>).
    /// </summary>
    public Func<NaiveSelectOption, bool, Element>? RenderOption
    {
        get => _renderOption;
        set
        {
            _renderOption = value;
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: true);
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom tag builder for selected items rendered inside the trigger
    /// (<c>(option, handleClose)</c>).
    /// </summary>
    public Func<NaiveSelectOption, Action, Element>? RenderTag
    {
        get => _renderTag;
        set
        {
            _renderTag = value;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
        }
    }

    /// <summary>
    /// Gets the configured flat option list (empty when grouped options are active).
    /// </summary>
    public IReadOnlyList<NaiveSelectOption> Options => _staticOptions;

    /// <summary>
    /// Gets the configured grouped options list (empty when flat options are active).
    /// </summary>
    public IReadOnlyList<NaiveSelectGroupOption> GroupedOptions => _staticGroups;

    /// <summary>
    /// Gets dynamically created options introduced via <see cref="IsTag"/> mode.
    /// </summary>
    public IReadOnlyList<NaiveSelectOption> CreatedTagOptions => _createdTagOptions;

    /// <summary>
    /// Gets whether the dropdown popup is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Configures flat option items cleanly (supporting optional <see cref="NaiveSelectOption.Group"/> headers).
    /// </summary>
    /// <param name="options">
    /// Sequence of selectable options.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetOptions(IEnumerable<NaiveSelectOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<NaiveSelectOption> nextOptions = [.. options];
        _staticGroups.Clear();
        _staticOptions.Clear();
        _staticOptions.AddRange(nextOptions);
        SyncAfterOptionsChange();
        return this;
    }

    /// <summary>
    /// Configures simple string options where each entry acts as both label and value.
    /// </summary>
    /// <param name="items">
    /// Sequence of option text strings.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetOptions(IEnumerable<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return SetOptions(items.Select(s => new NaiveSelectOption(s, s)));
    }

    /// <summary>
    /// Configures structured group sections of options cleanly.
    /// </summary>
    /// <param name="groups">
    /// Sequence of option groups.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetGroupedOptions(IEnumerable<NaiveSelectGroupOption> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        List<NaiveSelectGroupOption> nextGroups = [.. groups];
        _staticOptions.Clear();
        _staticGroups.Clear();
        _staticGroups.AddRange(nextGroups);
        SyncAfterOptionsChange();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder prompt text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsMultiple"/> fluently.
    /// </summary>
    /// <param name="multiple">
    /// Whether multiple selection is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect Multiple(bool multiple = true)
    {
        IsMultiple = multiple;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Value"/> without raising change notifications during initialization, or via setter at runtime.
    /// </summary>
    /// <param name="value">
    /// Initial or updated selected value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetValue(string? value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Values"/> fluently.
    /// </summary>
    /// <param name="values">
    /// Selected option values.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetValues(IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        SetValuesInternal(values, notify: true);
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsFilterable"/> fluently.
    /// </summary>
    /// <param name="filterable">
    /// Whether search filtering is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect Filterable(bool filterable = true)
    {
        IsFilterable = filterable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRemote"/> fluently.
    /// </summary>
    /// <param name="remote">
    /// Whether remote search is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect Remote(bool remote = true)
    {
        IsRemote = remote;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsTag"/> fluently.
    /// </summary>
    /// <remarks>
    /// Intentionally shadows <see cref="FrameworkElement.Tag"/> for fluent API parity with NaiveUI's
    /// <c>tag</c> prop; set <see cref="FrameworkElement.Tag"/> via explicit cast when needed.
    /// </remarks>
    /// <param name="tag">
    /// Whether users can create new tags from typed text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public new NaiveSelect Tag(bool tag = true)
    {
        IsTag = tag;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ClearFilterAfterSelect"/> fluently.
    /// </summary>
    /// <param name="clear">
    /// Whether to clear search text upon selection.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetClearFilterAfterSelect(bool clear = true)
    {
        ClearFilterAfterSelect = clear;
        return this;
    }

    /// <summary>
    /// Configures a custom client-side <see cref="Filter"/> predicate fluently.
    /// </summary>
    /// <param name="filter">
    /// Filter predicate receiving <c>(query, option)</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetFilter(Func<string, NaiveSelectOption, bool>? filter)
    {
        Filter = filter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EnableFallbackOption"/> fluently.
    /// </summary>
    /// <param name="enable">
    /// Whether fallback synthesis is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetEnableFallbackOption(bool enable = true)
    {
        EnableFallbackOption = enable;
        return this;
    }

    /// <summary>
    /// Configures a custom <see cref="FallbackOptionFactory"/> fluently and enables fallback synthesis.
    /// </summary>
    /// <param name="factory">
    /// Factory synthesizing fallback options from raw values.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetFallbackOption(Func<string, NaiveSelectOption>? factory)
    {
        _enableFallbackOption = true;
        FallbackOptionFactory = factory;
        return this;
    }

    /// <summary>
    /// Configures <see cref="MaxTagCount"/> fluently and disables responsive truncation.
    /// </summary>
    /// <param name="maxTagCount">
    /// Maximum visible tag count before collapsing into <c>+N</c>, or <c>null</c> for unlimited tags.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetMaxTagCount(int? maxTagCount)
    {
        _isMaxTagCountResponsive = false;
        MaxTagCount = maxTagCount;
        ApplySizeMetrics();
        RebuildTriggerContent();
        return this;
    }

    /// <summary>
    /// Configures responsive single-row tag truncation matching NaiveUI <c>max-tag-count="responsive"</c>.
    /// </summary>
    /// <param name="responsive">
    /// Whether responsive truncation is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect ResponsiveMaxTagCount(bool responsive = true)
    {
        IsMaxTagCountResponsive = responsive;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether the inline clear trigger is shown on hover.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsLoading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether the loading spinner indicator is shown.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect Loading(bool loading = true)
    {
        IsLoading = loading;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowArrow"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the trailing arrow indicator.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetShowArrow(bool show = true)
    {
        ShowArrow = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowCheckmark"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether selected rows display a trailing checkmark inside the menu.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetShowCheckmark(bool show = true)
    {
        ShowCheckmark = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ConsistentMenuWidth"/> fluently.
    /// </summary>
    /// <param name="consistent">
    /// <c>true</c> to match trigger width; <c>false</c> to widen to fit longest option text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetConsistentMenuWidth(bool consistent = true)
    {
        ConsistentMenuWidth = consistent;
        return this;
    }

    /// <summary>
    /// Configures <see cref="MaxDropdownHeight"/> fluently.
    /// </summary>
    /// <param name="height">
    /// Maximum scrollable menu height in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetMaxDropdownHeight(double height)
    {
        MaxDropdownHeight = height;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred popup anchor alignment.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetPlacement(NaiveSelectPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SelectSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetSize(NaiveSize size)
    {
        SelectSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Validation status tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EmptyText"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Empty-state message text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetEmptyText(string text)
    {
        EmptyText = text;
        return this;
    }

    /// <summary>
    /// Configures fixed <see cref="HeaderContent"/> (<c>#header</c>) fluently.
    /// </summary>
    /// <param name="header">
    /// Header element rendered above the dropdown options list.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetHeader(Element? header)
    {
        HeaderContent = header;
        return this;
    }

    /// <summary>
    /// Configures fixed <see cref="ActionContent"/> (<c>#action</c>) fluently.
    /// </summary>
    /// <param name="action">
    /// Action footer element rendered below the dropdown options list.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetAction(Element? action)
    {
        ActionContent = action;
        return this;
    }

    /// <summary>
    /// Configures custom <see cref="EmptyContent"/> (<c>#empty</c>) fluently.
    /// </summary>
    /// <param name="empty">
    /// Custom element rendered when no options are displayed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetEmpty(Element? empty)
    {
        EmptyContent = empty;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderLabel"/> fluently.
    /// </summary>
    /// <param name="renderLabel">
    /// Formatter returning display text for each option.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetRenderLabel(Func<NaiveSelectOption, string>? renderLabel)
    {
        RenderLabel = renderLabel;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderOption"/> fluently.
    /// </summary>
    /// <param name="renderOption">
    /// Custom element builder receiving <c>(option, isSelected)</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetRenderOption(Func<NaiveSelectOption, bool, Element>? renderOption)
    {
        RenderOption = renderOption;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderTag"/> fluently.
    /// </summary>
    /// <param name="renderTag">
    /// Custom element builder receiving <c>(option, handleClose)</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect SetRenderTag(Func<NaiveSelectOption, Action, Element>? renderTag)
    {
        RenderTag = renderTag;
        return this;
    }

    /// <summary>
    /// Configures disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable interaction; <c>false</c> to re-enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSelect"/> instance.
    /// </returns>
    public NaiveSelect Disabled(bool disabled = true)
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
    /// Evaluates the flat list of selectable options matching <paramref name="query"/>,
    /// appending a synthetic creatable option when <see cref="IsTag"/> is active and no exact match exists.
    /// </summary>
    /// <param name="query">
    /// Filter query text.
    /// </param>
    /// <returns>
    /// Ordered matching options.
    /// </returns>
    public IReadOnlyList<NaiveSelectOption> GetFilteredOptions(string query)
    {
        List<NaiveSelectMenuEntry> entries = BuildMenuEntries(query ?? string.Empty);
        List<NaiveSelectOption> result = new(entries.Count);
        foreach (NaiveSelectMenuEntry entry in entries)
        {
            if (!entry.IsGroupHeader && entry.Option is { } opt)
            {
                result.Add(opt);
            }
        }

        return result;
    }

    /// <summary>
    /// Opens the dropdown menu anchored to this select trigger inside the owning <see cref="Window"/>'s
    /// <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit window used in headless tests.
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

        RebuildEntriesAndHighlight();

        NaiveSelectPopupSurface surface = new() { Focusable = false };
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

        NaiveSelectOverlayBackdrop overlay = new(surface, () => Bounds, Close);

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

        ScrollHighlightedOrSelectedIntoView(window);

        Thickness finalMargin = surface.Margin;
        bool opensUpward = ComputePopupOpensUpward(window);
        AnimatePopupReveal(surface, finalMargin, opensUpward);

        if (CanTypeFilter && Application.IsRunning && _isAttached)
        {
            _filterInput.Focus();
            _filterInput.MoveCaret(_filterInput.Text.Length, false);
        }

        InvalidateVisual();
        ShowChanged?.Invoke(true);
    }

    /// <summary>
    /// Closes the dropdown popup if open, detaches reusable header/action/empty slot content safely, and resets transient filter text.
    /// </summary>
    public void Close()
    {
        StopOpenAnimation();
        if (_activeOverlay is null)
        {
            return;
        }

        // Detach user-supplied header/action/empty controls before tearing down the overlay so reopening never throws due to stale parents.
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
        _activeMenuList = null;
        _activeCustomRows.Clear();
        _hostWindow = null;

        ResetFilterQuery(notifySearch: !string.IsNullOrEmpty(_filterInput.Text));
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        InvalidateVisual();
        ShowChanged?.Invoke(false);
    }

    /// <summary>
    /// Clears the current single or multiple selection and raises change and <see cref="Cleared"/> events.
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
            _values.Clear();
            _valueSet.Clear();
            _value = null;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: false);
            }

            InvalidateVisual();
            if (hadSelection)
            {
                ValuesChanged?.Invoke([], []);
            }
        }
        else
        {
            _value = null;
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: false);
            }

            InvalidateVisual();
            if (hadSelection)
            {
                ValueChanged?.Invoke(null, null);
            }
        }

        Cleared?.Invoke();
    }

    /// <summary>
    /// Selects or toggles <paramref name="option"/> cleanly according to <see cref="IsMultiple"/> and <see cref="IsTag"/>.
    /// </summary>
    /// <param name="option">
    /// Target option (or synthetic creatable tag entry).
    /// </param>
    public void SelectOption(NaiveSelectOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (!IsEffectivelyEnabled || option.Disabled)
        {
            return;
        }

        NaiveSelectOption committedOption = EnsureTagOptionMaterialized(option);

        if (_isMultiple)
        {
            if (_valueSet.Contains(committedOption.Value))
            {
                _valueSet.Remove(committedOption.Value);
                _values.RemoveAll(v =>
                    string.Equals(v, committedOption.Value, StringComparison.Ordinal)
                );
            }
            else
            {
                _valueSet.Add(committedOption.Value);
                _values.Add(committedOption.Value);
            }

            _value = _values.Count > 0 ? _values[0] : null;
            if (_clearFilterAfterSelect && !string.IsNullOrEmpty(_filterInput.Text))
            {
                ResetFilterQuery(notifySearch: true);
            }

            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: true);
                if (CanTypeFilter && Application.IsRunning && _isAttached)
                {
                    _filterInput.Focus();
                    _filterInput.MoveCaret(_filterInput.Text.Length, false);
                }
            }

            InvalidateVisual();
            ValuesChanged?.Invoke(SelectedValuesCopy(), SelectedOptions);
            return;
        }

        bool changed = !string.Equals(_value, committedOption.Value, StringComparison.Ordinal);
        _value = committedOption.Value;
        Close();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        InvalidateVisual();
        if (changed)
        {
            ValueChanged?.Invoke(_value, committedOption);
        }
    }

    /// <summary>
    /// Removes a specific selected value (typically invoked by clicking a tag chip close icon).
    /// </summary>
    /// <param name="value">
    /// Value to remove from selection.
    /// </param>
    public void RemoveValue(string value)
    {
        if (!IsEffectivelyEnabled || string.IsNullOrEmpty(value))
        {
            return;
        }

        if (_isMultiple)
        {
            if (!_valueSet.Remove(value))
            {
                return;
            }

            _values.RemoveAll(v => string.Equals(v, value, StringComparison.Ordinal));
            _value = _values.Count > 0 ? _values[0] : null;
            RecomputeResponsiveTagLimit();
            RebuildTriggerContent();
            UpdateTrailingIndicator();
            if (IsOpen && _hostWindow is not null)
            {
                RefreshPopupContents(_hostWindow, reposition: true);
            }

            InvalidateVisual();
            ValuesChanged?.Invoke(SelectedValuesCopy(), SelectedOptions);
            return;
        }

        if (string.Equals(_value, value, StringComparison.Ordinal))
        {
            Value = null;
        }
    }

    /// <summary>
    /// Moves the active keyboard highlight forward (<paramref name="delta"/> &gt; 0) or backward
    /// (<paramref name="delta"/> &lt; 0), skipping group headers and disabled options.
    /// </summary>
    /// <param name="delta">
    /// Highlight movement direction (<c>+1</c> down, <c>-1</c> up).
    /// </param>
    public void MoveHighlight(int delta)
    {
        if (_resolvedEntries.Count == 0)
        {
            RebuildEntriesAndHighlight();
        }

        int count = _resolvedEntries.Count;
        if (count == 0)
        {
            _highlightedIndex = -1;
            return;
        }

        int step = delta >= 0 ? 1 : -1;
        int start =
            _highlightedIndex < 0 || _highlightedIndex >= count
                ? (step > 0 ? -1 : count)
                : _highlightedIndex;

        for (int probe = 1; probe <= count; probe++)
        {
            int candidate = ((start + step * probe) % count + count) % count;
            NaiveSelectMenuEntry entry = _resolvedEntries[candidate];
            if (!entry.IsGroupHeader && entry.Option is { Disabled: false })
            {
                _highlightedIndex = candidate;
                SyncHighlightVisual(ensureVisible: true);
                return;
            }
        }

        _highlightedIndex = -1;
    }

    /// <summary>
    /// Updates the internal filter query text programmatically and notifies active search/dropdown listeners.
    /// </summary>
    /// <param name="query">
    /// Filter query text to apply.
    /// </param>
    internal void SetFilterQuery(string query) => _filterInput.Text = query ?? string.Empty;

    /// <summary>
    /// Sets which outer corners remain rounded when hosted inside a <see cref="NaiveInputGroup"/>.
    /// </summary>
    /// <param name="mask">
    /// Selective corner rounding mask.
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
    /// Ensures empty padded trigger areas respond to pointer hit testing.
    /// </summary>
    /// <param name="point">
    /// Local or window coordinate depending on caller routing.
    /// </param>
    /// <returns>
    /// Hit target element, or <c>null</c>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        UIElement? hit = base.OnHitTest(point);
        if (hit is not null)
        {
            return hit;
        }

        return Bounds.Contains(point) ? this : null;
    }

    /// <summary>
    /// Recomputes responsive tag truncation capacity whenever arranged trigger width changes, deferring
    /// UI child updates to avoid layout invalidation inside arrange passes.
    /// </summary>
    /// <param name="bounds">
    /// Newly arranged content bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        base.ArrangeContent(bounds);
        double chromeW = 10.0 + 8.0 + 24.0;
        double availTagsW = Math.Max(0.0, bounds.Width - chromeW);
        if (
            _isMultiple
            && _isMaxTagCountResponsive
            && Math.Abs(availTagsW - _lastComputedTagsWidth) > 0.5
        )
        {
            _lastComputedTagsWidth = availTagsW;
            int prev = _responsiveVisibleLimit;
            ComputeResponsiveVisibleLimitCore();
            if (prev != _responsiveVisibleLimit)
            {
                if (Application.IsRunning && _isAttached)
                {
                    if (!_pendingResponsiveRebuild)
                    {
                        _pendingResponsiveRebuild = true;
                        Application.Current.Dispatcher?.BeginInvoke(DispatcherPriority.Normal, () =>
                        {
                            _pendingResponsiveRebuild = false;
                            if (_isAttached)
                            {
                                RebuildTriggerContent();
                            }
                        });
                    }
                }
                else
                {
                    RebuildTriggerContent();
                }
            }
        }
    }

    /// <summary>
    /// Tracks visual tree attachment and closes any active popup cleanly when detached.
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
    /// Releases active overlays, locale subscription, and animation clocks when disposed.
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
    /// Refreshes trigger placeholder and open popup empty/loading labels whenever the active locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => ApplyLocale();

    /// <summary>
    /// Synchronizes localized placeholder and popup labels on the trigger and any open menu.
    /// </summary>
    private void ApplyLocale()
    {
        RebuildTriggerContent();
        if (IsOpen && _hostWindow is not null)
        {
            RefreshPopupContents(_hostWindow, reposition: false);
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Refreshes trigger visuals and open popup chrome on Light/Dark or accent theme switches.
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
        RebuildTriggerContent();
        _activePopupSurface?.InvalidateVisual();
        _activeMenuList?.InvalidateVisual();
        InvalidateVisual();
    }

    /// <summary>
    /// Repaints hover state and clear button visibility when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        UpdateTrailingIndicator();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores idle state and hides clear button when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        UpdateTrailingIndicator();
        InvalidateVisual();
    }

    /// <summary>
    /// Opens or closes the dropdown popup (or focuses the inline filter box) when the trigger surface is clicked.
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

        e.Handled = true;
        if (IsOpen)
        {
            if (CanTypeFilter && _filterInput.IsMouseOver)
            {
                _filterInput.Focus();
                return;
            }

            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// Handles keyboard navigation (<c>Down</c>, <c>Up</c>, <c>Enter</c>, <c>Space</c>, <c>Escape</c>, <c>Tab</c>)
    /// when focus rests on the trigger control itself.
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

        HandleNavigationKeyDown(e, fromFilterBox: false);
    }

    /// <summary>
    /// Updates focus border painting when keyboard focus enters the trigger.
    /// </summary>
    protected override void OnGotFocus()
    {
        base.OnGotFocus();
        InvalidateVisual();
    }

    /// <summary>
    /// Updates focus border painting when keyboard focus leaves the trigger.
    /// </summary>
    protected override void OnLostFocus()
    {
        base.OnLostFocus();
        InvalidateVisual();
    }

    /// <summary>
    /// Renders the unified NaiveUI select trigger surface, hover/focus/status hairline border, and translucent focus halo.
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
    /// Gets whether inline text filtering is active (<see cref="IsFilterable"/> or <see cref="IsTag"/>).
    /// </summary>
    private bool CanTypeFilter => _isFilterable || _isTag;

    /// <summary>
    /// Checks whether one or more values are currently selected.
    /// </summary>
    /// <returns>
    /// <c>true</c> if any selection is active; otherwise <c>false</c>.
    /// </returns>
    private bool HasSelection() => _isMultiple ? _values.Count > 0 : _value is not null;

    /// <summary>
    /// Checks whether <paramref name="value"/> is currently selected in single or multiple mode.
    /// </summary>
    /// <param name="value">
    /// Option value to test.
    /// </param>
    /// <returns>
    /// <c>true</c> when selected.
    /// </returns>
    private bool IsValueSelected(string value) =>
        _isMultiple
            ? _valueSet.Contains(value)
            : string.Equals(_value, value, StringComparison.Ordinal);

    /// <summary>
    /// Returns a snapshot copy of <see cref="_values"/> for external event payloads.
    /// </summary>
    /// <returns>
    /// Snapshot list of selected values.
    /// </returns>
    private IReadOnlyList<string> SelectedValuesCopy() => _values.Count == 0 ? [] : [.. _values];

    /// <summary>
    /// Applies height/min-height, padding, and typography sizing for <see cref="SelectSize"/> and selection mode.
    /// </summary>
    private void ApplySizeMetrics()
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double h = metrics.GetControlHeight(_selectSize);
        double fontSize = metrics.GetFontSize(_selectSize);
        _filterInput.FontSize = fontSize;

        if (_isMultiple && !_isMaxTagCountResponsive)
        {
            double vPad = _selectSize switch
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
    /// Updates palette colors for icons and text indicators.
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
    /// Synchronizes trailing slot content among loading spinner, hover clear button, and directional arrow.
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

        if (_showArrow)
        {
            _arrowIcon.Kind =
                IsOpen && CanTypeFilter ? NaiveIconKind.Search
                : IsOpen ? NaiveIconKind.ChevronUp
                : NaiveIconKind.ChevronDown;
            _arrowIcon.ColorOverride = enabled ? palette.Text3 : palette.TextDisabled;
            _trailingHost.Content = _arrowIcon;
            _trailingHost.IsVisible = true;
            return;
        }

        _trailingHost.Content = null;
        _trailingHost.IsVisible = false;
    }

    /// <summary>
    /// Reconstructs the trigger's center content area cleanly for single, multiple, filterable, or custom-tag modes.
    /// </summary>
    private void RebuildTriggerContent()
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double fontSize = metrics.GetFontSize(_selectSize);
        bool enabled = IsEffectivelyEnabled;

        if (_isMultiple)
        {
            IReadOnlyList<NaiveSelectOption> selectedOpts = SelectedOptions;
            bool showInlineFilter = IsOpen && CanTypeFilter;

            if (selectedOpts.Count == 0 && !showInlineFilter)
            {
                _triggerContentHost.Content = new TextBlock
                {
                    Text = Placeholder,
                    FontSize = fontSize,
                    Foreground = enabled ? palette.Placeholder : palette.TextDisabled,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.NoWrap,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                };
                return;
            }

            int maxVisible = ResolveEffectiveVisibleTagLimit(selectedOpts.Count);
            int visibleCount = Math.Min(selectedOpts.Count, maxVisible);
            int overflowCount = Math.Max(0, selectedOpts.Count - visibleCount);

            Panel tagHost = _isMaxTagCountResponsive
                ? new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 4.0,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                }
                : new WrapPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 4.0,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                };

            for (int i = 0; i < visibleCount; i++)
            {
                NaiveSelectOption opt = selectedOpts[i];
                if (_renderTag is not null)
                {
                    string capturedValue = opt.Value;
                    tagHost.Add(_renderTag(opt, () => RemoveValue(capturedValue)));
                }
                else
                {
                    tagHost.Add(CreateDefaultTagChip(opt, closable: true, enabled));
                }
            }

            if (overflowCount > 0)
            {
                tagHost.Add(CreateOverflowCounterChip(overflowCount, enabled));
            }

            if (showInlineFilter)
            {
                _filterInput.Placeholder = selectedOpts.Count == 0 ? Placeholder : string.Empty;
                _filterInput.MinWidth = 48.0;
                _filterInput.Width = double.NaN;
                _filterInput.HorizontalAlignment = HorizontalAlignment.Stretch;
                tagHost.Add(_filterInput);
            }

            _triggerContentHost.Content = tagHost;
            return;
        }

        // Single-selection mode: either active inline filter box or display label / custom tag.
        NaiveSelectOption? selected = SelectedOption;
        if (IsOpen && CanTypeFilter)
        {
            _filterInput.MinWidth = 24.0;
            _filterInput.Width = double.NaN;
            _filterInput.HorizontalAlignment = HorizontalAlignment.Stretch;
            _filterInput.Placeholder = selected is not null
                ? FormatOptionText(selected)
                : Placeholder;
            _triggerContentHost.Content = _filterInput;
            return;
        }

        if (selected is not null)
        {
            if (_renderTag is not null)
            {
                _triggerContentHost.Content = _renderTag(selected, Clear);
                return;
            }

            _triggerContentHost.Content = new TextBlock
            {
                Text = FormatOptionText(selected),
                FontSize = fontSize,
                Foreground = enabled ? palette.Text2 : palette.TextDisabled,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            return;
        }

        _triggerContentHost.Content = new TextBlock
        {
            Text = Placeholder,
            FontSize = fontSize,
            Foreground = enabled ? palette.Placeholder : palette.TextDisabled,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
    }

    /// <summary>
    /// Creates a compact NaiveUI tag chip representing a selected item in <see cref="IsMultiple"/> mode.
    /// </summary>
    /// <param name="option">
    /// Selected option represented by this chip.
    /// </param>
    /// <param name="closable">
    /// Whether clicking the trailing <c>×</c> glyph removes this value.
    /// </param>
    /// <param name="enabled">
    /// Whether the parent select control is enabled.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveSelectTagChip"/>.
    /// </returns>
    private NaiveSelectTagChip CreateDefaultTagChip(
        NaiveSelectOption option,
        bool closable,
        bool enabled
    )
    {
        string text = FormatOptionText(option);
        string val = option.Value;
        return new NaiveSelectTagChip(
            text,
            GetTagChipHeight(),
            GetTagChipFontSize(),
            closable && enabled,
            () => RemoveValue(val)
        );
    }

    /// <summary>
    /// Creates a non-closable <c>+N</c> summary chip representing collapsed overflow selections.
    /// </summary>
    /// <param name="overflowCount">
    /// Number of collapsed selected items.
    /// </param>
    /// <param name="enabled">
    /// Whether the parent select control is enabled.
    /// </param>
    /// <returns>
    /// Configured summary <see cref="NaiveSelectTagChip"/>.
    /// </returns>
    private NaiveSelectTagChip CreateOverflowCounterChip(int overflowCount, bool enabled) =>
        new(
            $"+{overflowCount}",
            GetTagChipHeight(),
            GetTagChipFontSize(),
            closable: false,
            onRemove: null,
            isDimmedDisabled: !enabled
        );

    /// <summary>
    /// Computes single-chip height matching <see cref="SelectSize"/> so single-row multiple selectors stay exact in height.
    /// </summary>
    /// <returns>
    /// Chip height in DIPs.
    /// </returns>
    private double GetTagChipHeight() =>
        _selectSize switch
        {
            NaiveSize.Tiny => 18.0,
            NaiveSize.Small => 22.0,
            NaiveSize.Large => 28.0,
            _ => 24.0,
        };

    /// <summary>
    /// Computes tag chip font size matching <see cref="SelectSize"/>.
    /// </summary>
    /// <returns>
    /// Font size in DIPs.
    /// </returns>
    private double GetTagChipFontSize() =>
        _selectSize switch
        {
            NaiveSize.Tiny => 11.0,
            NaiveSize.Small => 12.0,
            NaiveSize.Large => 14.0,
            _ => 12.0,
        };

    /// <summary>
    /// Computes effective visible tag cap from <see cref="MaxTagCount"/> or <see cref="IsMaxTagCountResponsive"/>.
    /// </summary>
    /// <param name="totalSelected">
    /// Total count of selected items.
    /// </param>
    /// <returns>
    /// Maximum number of tag chips rendered before <c>+N</c>.
    /// </returns>
    private int ResolveEffectiveVisibleTagLimit(int totalSelected)
    {
        if (_maxTagCount.HasValue)
        {
            return _maxTagCount.Value;
        }

        if (_isMaxTagCountResponsive)
        {
            return Math.Min(totalSelected, _responsiveVisibleLimit);
        }

        return totalSelected;
    }

    /// <summary>
    /// Recomputes <see cref="_responsiveVisibleLimit"/> when values, options, or size metrics change.
    /// </summary>
    private void RecomputeResponsiveTagLimit()
    {
        if (!_isMultiple || !_isMaxTagCountResponsive)
        {
            _responsiveVisibleLimit = int.MaxValue;
            return;
        }

        ComputeResponsiveVisibleLimitCore();
    }

    /// <summary>
    /// Estimates how many selected chips fit cleanly on a single row without overflowing <see cref="_lastComputedTagsWidth"/>.
    /// </summary>
    private void ComputeResponsiveVisibleLimitCore()
    {
        IReadOnlyList<NaiveSelectOption> selectedOpts = SelectedOptions;
        if (selectedOpts.Count == 0)
        {
            _responsiveVisibleLimit = int.MaxValue;
            return;
        }

        double availableW =
            _lastComputedTagsWidth > 0.0
                ? _lastComputedTagsWidth
                : (!double.IsNaN(Width) && Width > 0.0 ? Math.Max(60.0, Width - 42.0) : 180.0);
        if (IsOpen && CanTypeFilter)
        {
            availableW = Math.Max(48.0, availableW - 54.0);
        }

        double badgeReserve = 42.0;
        double usedW = 0.0;
        double chipH = GetTagChipHeight();
        double chipFont = GetTagChipFontSize();

        int fit = 0;
        for (int i = 0; i < selectedOpts.Count; i++)
        {
            string label = FormatOptionText(selectedOpts[i]);
            double chipW = EstimateTagChipWidth(label, chipH, chipFont);
            double gap = i > 0 ? 4.0 : 0.0;
            bool isLast = i == selectedOpts.Count - 1;
            double reserve = isLast ? 0.0 : badgeReserve;

            if (usedW + gap + chipW + reserve <= availableW)
            {
                usedW += gap + chipW;
                fit++;
            }
            else
            {
                break;
            }
        }

        _responsiveVisibleLimit = selectedOpts.Count > 1 ? Math.Max(0, fit) : fit;
    }

    /// <summary>
    /// Measures or estimates a default tag chip width cleanly (with headless unit test fallback).
    /// </summary>
    /// <param name="text">
    /// Chip label text.
    /// </param>
    /// <param name="chipHeight">
    /// Chip height in DIPs.
    /// </param>
    /// <param name="fontSize">
    /// Chip font size in DIPs.
    /// </param>
    /// <returns>
    /// Estimated chip width in DIPs.
    /// </returns>
    private double EstimateTagChipWidth(string text, double chipHeight, double fontSize)
    {
        double textW;
        try
        {
            IGraphicsFactory factory = GetGraphicsFactory();
            TextRunStyle style = new()
            {
                FontFamily = FontFamily,
                FontSize = fontSize,
                Weight = FontWeight.Normal,
            };
            textW = NaiveTextDrawing.Measure(factory, GetDpi(), in style, text).Width;
        }
        catch (InvalidOperationException)
        {
            textW = text.Length * fontSize * 0.65;
        }

        return Math.Ceiling(textW + 14.0 + 18.0);
    }

    /// <summary>
    /// Applies updated <paramref name="values"/> in multiple-selection mode with optional change notification.
    /// </summary>
    /// <param name="values">
    /// New selected values.
    /// </param>
    /// <param name="notify">
    /// Whether to raise <see cref="ValuesChanged"/> when membership changes.
    /// </param>
    private void SetValuesInternal(IEnumerable<string> values, bool notify)
    {
        List<string> normalized = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (string v in values)
        {
            if (v is not null && seen.Add(v))
            {
                normalized.Add(v);
            }
        }

        bool changed = normalized.Count != _values.Count;
        if (!changed)
        {
            for (int i = 0; i < normalized.Count; i++)
            {
                if (!string.Equals(normalized[i], _values[i], StringComparison.Ordinal))
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed)
        {
            return;
        }

        _values.Clear();
        _valueSet.Clear();
        foreach (string v in normalized)
        {
            _values.Add(v);
            _valueSet.Add(v);
        }

        _value = _values.Count > 0 ? _values[0] : null;
        RecomputeResponsiveTagLimit();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        if (IsOpen && _hostWindow is not null)
        {
            RefreshPopupContents(_hostWindow, reposition: false);
        }

        InvalidateVisual();
        if (notify)
        {
            ValuesChanged?.Invoke(SelectedValuesCopy(), SelectedOptions);
        }
    }

    /// <summary>
    /// Refreshes trigger labels, responsive tag capacity, and open popup list after option collections change.
    /// </summary>
    private void SyncAfterOptionsChange()
    {
        RebuildOptionIndex();
        RecomputeResponsiveTagLimit();
        RebuildTriggerContent();
        UpdateTrailingIndicator();
        if (IsOpen && _hostWindow is not null)
        {
            RefreshPopupContents(_hostWindow, reposition: true);
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Rebuilds <see cref="_optionByValue"/> across flat options, grouped options, and dynamically created tags,
    /// preserving first-match-wins lookup precedence.
    /// </summary>
    private void RebuildOptionIndex()
    {
        _optionByValue.Clear();
        for (int i = 0; i < _staticOptions.Count; i++)
        {
            NaiveSelectOption opt = _staticOptions[i];
            _optionByValue.TryAdd(opt.Value, opt);
        }

        for (int g = 0; g < _staticGroups.Count; g++)
        {
            IReadOnlyList<NaiveSelectOption> children = _staticGroups[g].Children;
            for (int i = 0; i < children.Count; i++)
            {
                NaiveSelectOption opt = children[i];
                _optionByValue.TryAdd(opt.Value, opt);
            }
        }

        for (int i = 0; i < _createdTagOptions.Count; i++)
        {
            NaiveSelectOption opt = _createdTagOptions[i];
            _optionByValue.TryAdd(opt.Value, opt);
        }
    }

    /// <summary>
    /// Finds an option matching <paramref name="value"/> in O(1) across flat options, grouped options, and dynamically created tags.
    /// </summary>
    /// <param name="value">
    /// Option value to locate.
    /// </param>
    /// <returns>
    /// Matching <see cref="NaiveSelectOption"/> or <c>null</c>.
    /// </returns>
    private NaiveSelectOption? FindOptionByValue(string value) =>
        _optionByValue.TryGetValue(value, out NaiveSelectOption? opt) ? opt : null;

    /// <summary>
    /// Resolves a display option for <paramref name="value"/>, synthesizing a fallback option if enabled.
    /// </summary>
    /// <param name="value">
    /// Selected value.
    /// </param>
    /// <returns>
    /// Resolved or fallback <see cref="NaiveSelectOption"/>, or <c>null</c> when fallback is disabled.
    /// </returns>
    private NaiveSelectOption? ResolveDisplayOption(string value)
    {
        if (FindOptionByValue(value) is { } existing)
        {
            return existing;
        }

        if (!_enableFallbackOption)
        {
            return null;
        }

        return _fallbackOptionFactory is not null
            ? _fallbackOptionFactory(value)
            : new NaiveSelectOption(value, value);
    }

    /// <summary>
    /// Materializes a synthetic creatable tag entry into <see cref="_createdTagOptions"/> when committed in <see cref="IsTag"/> mode.
    /// </summary>
    /// <param name="option">
    /// Candidate selected option.
    /// </param>
    /// <returns>
    /// Existing or newly materialized option.
    /// </returns>
    private NaiveSelectOption EnsureTagOptionMaterialized(NaiveSelectOption option)
    {
        if (FindOptionByValue(option.Value) is { } existing)
        {
            return existing;
        }

        if (!_isTag)
        {
            return option;
        }

        NaiveSelectOption cleanOption = option with { Tag = null };
        _createdTagOptions.Add(cleanOption);
        _optionByValue.TryAdd(cleanOption.Value, cleanOption);
        OptionCreated?.Invoke(cleanOption);
        return cleanOption;
    }

    /// <summary>
    /// Builds flattened menu entries (including group headings, filtered options, created tags, and synthetic tag prompt).
    /// </summary>
    /// <param name="query">
    /// Filter query text.
    /// </param>
    /// <returns>
    /// Flattened sequence of menu entries.
    /// </returns>
    private List<NaiveSelectMenuEntry> BuildMenuEntries(string query)
    {
        List<NaiveSelectMenuEntry> entries = [];
        bool applyLocalFilter = CanTypeFilter && !_isRemote && !string.IsNullOrWhiteSpace(query);

        if (_staticGroups.Count > 0)
        {
            foreach (NaiveSelectGroupOption group in _staticGroups)
            {
                List<NaiveSelectOption> matched = [];
                foreach (NaiveSelectOption child in group.Children)
                {
                    if (!applyLocalFilter || MatchesFilter(child, query))
                    {
                        matched.Add(child);
                    }
                }

                if (matched.Count == 0)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(group.Label))
                {
                    entries.Add(NaiveSelectMenuEntry.FromGroup(group.Label));
                }

                foreach (NaiveSelectOption opt in matched)
                {
                    entries.Add(NaiveSelectMenuEntry.FromOption(opt, isCreatableTag: false));
                }
            }
        }
        else
        {
            string? lastGroup = null;
            foreach (NaiveSelectOption opt in _staticOptions)
            {
                if (applyLocalFilter && !MatchesFilter(opt, query))
                {
                    continue;
                }

                if (
                    !string.IsNullOrWhiteSpace(opt.Group)
                    && !string.Equals(opt.Group, lastGroup, StringComparison.Ordinal)
                )
                {
                    entries.Add(NaiveSelectMenuEntry.FromGroup(opt.Group));
                    lastGroup = opt.Group;
                }

                entries.Add(NaiveSelectMenuEntry.FromOption(opt, isCreatableTag: false));
            }
        }

        foreach (NaiveSelectOption created in _createdTagOptions)
        {
            if (!applyLocalFilter || MatchesFilter(created, query))
            {
                entries.Add(NaiveSelectMenuEntry.FromOption(created, isCreatableTag: false));
            }
        }

        if (_isTag && !string.IsNullOrWhiteSpace(query))
        {
            string trimmed = query.Trim();
            if (
                !string.IsNullOrEmpty(trimmed)
                && FindOptionByValue(trimmed) is null
                && !HasMatchingLabel(trimmed)
            )
            {
                entries.Insert(
                    0,
                    NaiveSelectMenuEntry.FromOption(
                        new NaiveSelectOption(trimmed, trimmed),
                        isCreatableTag: true
                    )
                );
            }
        }

        return entries;
    }

    /// <summary>
    /// Checks whether any configured or created option already shares <paramref name="label"/> case-insensitively.
    /// </summary>
    /// <param name="label">
    /// Candidate tag label.
    /// </param>
    /// <returns>
    /// <c>true</c> if a matching label exists; otherwise <c>false</c>.
    /// </returns>
    private bool HasMatchingLabel(string label)
    {
        foreach (NaiveSelectOption opt in _staticOptions)
        {
            if (string.Equals(opt.Label, label, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        foreach (NaiveSelectGroupOption group in _staticGroups)
        {
            foreach (NaiveSelectOption opt in group.Children)
            {
                if (string.Equals(opt.Label, label, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        foreach (NaiveSelectOption opt in _createdTagOptions)
        {
            if (string.Equals(opt.Label, label, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Evaluates whether <paramref name="option"/> satisfies the active filter predicate or default substring match.
    /// </summary>
    /// <param name="option">
    /// Candidate option.
    /// </param>
    /// <param name="query">
    /// Filter query text.
    /// </param>
    /// <returns>
    /// <c>true</c> when the option matches.
    /// </returns>
    private bool MatchesFilter(NaiveSelectOption option, string query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return true;
        }

        if (_filter is not null)
        {
            return _filter(query, option);
        }

        string display = FormatOptionText(option);
        return display.Contains(query, StringComparison.OrdinalIgnoreCase)
            || option.Value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Formats option display text honoring <see cref="RenderLabel"/> when configured.
    /// </summary>
    /// <param name="option">
    /// Target option.
    /// </param>
    /// <returns>
    /// Formatted label string.
    /// </returns>
    private string FormatOptionText(NaiveSelectOption option) =>
        _renderLabel is not null ? _renderLabel(option) : option.Label;

    /// <summary>
    /// Recomputes <see cref="_resolvedEntries"/> from the current filter query and initializes highlight index.
    /// </summary>
    private void RebuildEntriesAndHighlight()
    {
        _resolvedEntries.Clear();
        _resolvedEntries.AddRange(BuildMenuEntries(_filterInput.Text ?? string.Empty));
        _highlightedIndex = FindPreferredInitialHighlightIndex();
    }

    /// <summary>
    /// Selects the initial highlighted entry index (preferring the first selected option, or first enabled row).
    /// </summary>
    /// <returns>
    /// Highlight index in <see cref="_resolvedEntries"/>, or <c>-1</c>.
    /// </returns>
    private int FindPreferredInitialHighlightIndex()
    {
        for (int i = 0; i < _resolvedEntries.Count; i++)
        {
            NaiveSelectMenuEntry entry = _resolvedEntries[i];
            if (
                !entry.IsGroupHeader
                && entry.Option is { Disabled: false } opt
                && IsValueSelected(opt.Value)
            )
            {
                return i;
            }
        }

        for (int i = 0; i < _resolvedEntries.Count; i++)
        {
            NaiveSelectMenuEntry entry = _resolvedEntries[i];
            if (!entry.IsGroupHeader && entry.Option is { Disabled: false })
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Rebuilds the top-level structure of the open dropdown popup including header, scrollable options, and action footer.
    /// </summary>
    /// <param name="window">
    /// Owning window.
    /// </param>
    private void RebuildPopupStructure(Window window)
    {
        if (
            _activePopupRootStack is null
            || _activeScrollViewer is null
            || _activePopupSurface is null
        )
        {
            return;
        }

        _activeHeaderHost.Content = null;
        _activeActionHost.Content = null;
        _activePopupRootStack.Clear();

        if (_headerContent is not null)
        {
            _activeHeaderHost.Padding = new Thickness(12, 8, 12, 8);
            _activeHeaderHost.Content = _headerContent;
            _activePopupRootStack.Add(_activeHeaderHost);
            _activePopupRootStack.Add(new NaiveDivider { Height = 1.0, Margin = new Thickness(0) });
        }

        _activePopupRootStack.Add(_activeScrollViewer);

        if (_actionContent is not null)
        {
            _activePopupRootStack.Add(new NaiveDivider { Height = 1.0, Margin = new Thickness(0) });
            _activeActionHost.Padding = new Thickness(12, 8, 12, 8);
            _activeActionHost.Content = _actionContent;
            _activePopupRootStack.Add(_activeActionHost);
        }

        RefreshPopupContents(window, reposition: true);
    }

    /// <summary>
    /// Rebuilds the open dropdown list content, updates scroll bounds, and recalculates popup geometry.
    /// </summary>
    /// <param name="window">
    /// Owning window.
    /// </param>
    /// <param name="reposition">
    /// Whether to recalculate popup size and anchored coordinates.
    /// </param>
    private void RefreshPopupContents(Window window, bool reposition)
    {
        if (_activePopupSurface is null || _activeScrollViewer is null)
        {
            return;
        }

        RebuildEntriesAndHighlight();

        double popupWidth = ComputePopupWidth();
        double innerWidth = Math.Max(40.0, popupWidth - 8.0);
        Element scrollContent = CreateScrollContent();

        if (reposition)
        {
            double contentHeight = MeasureScrollContentHeight(scrollContent, innerWidth);
            double chromeExtra = ComputeHeaderAndActionChromeHeight(popupWidth);
            (Thickness margin, double effectiveMaxHeight, _) = ComputePopupLayout(
                window,
                popupWidth,
                contentHeight,
                chromeExtra
            );

            _activePopupSurface.Width = popupWidth;
            _activeScrollViewer.Width = popupWidth;
            _activeScrollViewer.MaxHeight = effectiveMaxHeight;
            _activeScrollViewer.VerticalScroll = ScrollMode.Auto;
            _activeScrollViewer.Content = scrollContent;
            _activePopupSurface.Margin = margin;
        }
        else
        {
            _activeScrollViewer.Content = scrollContent;
        }

        _activePopupSurface.InvalidateMeasure();
        _activePopupSurface.InvalidateVisual();
    }

    /// <summary>
    /// Creates either loading feedback, empty-state content, custom option stack, or fast stateless <see cref="NaiveSelectMenuList"/>.
    /// </summary>
    /// <returns>
    /// Element assigned to <see cref="ContentControl.Content"/> on the popup scroll viewer.
    /// </returns>
    private Element CreateScrollContent()
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        _activeEmptyHost.Content = null;

        if (_isLoading && _resolvedEntries.Count == 0)
        {
            _activeMenuList = null;
            _activeCustomRows.Clear();
            StackPanel loadingBox = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8.0,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 16, 12, 16),
            };
            loadingBox.Add(
                new NaiveIcon(NaiveIconKind.Loading, 15.0)
                {
                    IsSpinning = true,
                    ColorOverride = palette.Primary,
                }
            );
            loadingBox.Add(
                new TextBlock
                {
                    Text = NaiveI18n.Current.Loading,
                    FontSize = 13.0,
                    Foreground = palette.Text3,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            );
            return loadingBox;
        }

        if (_resolvedEntries.Count == 0)
        {
            _activeMenuList = null;
            _activeCustomRows.Clear();
            if (_emptyContent is not null)
            {
                _activeEmptyHost.Padding = new Thickness(12, 14, 12, 14);
                _activeEmptyHost.Content = _emptyContent;
                return _activeEmptyHost;
            }

            return new TextBlock
            {
                Text = EmptyText,
                FontSize = 13.0,
                Foreground = palette.Text3,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 16, 12, 16),
            };
        }

        if (_renderOption is not null)
        {
            _activeMenuList = null;
            return BuildCustomOptionStack();
        }

        _activeCustomRows.Clear();

        NaiveSelectMenuList list = new(
            [.. _resolvedEntries],
            _highlightedIndex,
            _showCheckmark,
            IsValueSelected,
            _renderLabel,
            opt => SelectOption(opt),
            idx => _highlightedIndex = idx
        )
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Focusable = false,
        };
        _activeMenuList = list;
        return list;
    }

    /// <summary>
    /// Builds custom option rows when <see cref="RenderOption"/> is set.
    /// </summary>
    /// <returns>
    /// Vertical stack containing group headings and <see cref="NaiveSelectCustomRowHost"/> rows.
    /// </returns>
    private StackPanel BuildCustomOptionStack()
    {
        _activeCustomRows.Clear();
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        StackPanel stack = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2.0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        for (int i = 0; i < _resolvedEntries.Count; i++)
        {
            NaiveSelectMenuEntry entry = _resolvedEntries[i];
            if (entry.IsGroupHeader)
            {
                stack.Add(
                    new TextBlock
                    {
                        Text = entry.GroupLabel ?? string.Empty,
                        FontSize = 12.0,
                        Foreground = palette.Text3,
                        Margin = new Thickness(10, 6, 10, 4),
                    }
                );
                continue;
            }

            if (entry.Option is null)
            {
                continue;
            }

            int capturedIndex = i;
            NaiveSelectOption opt = entry.Option;
            bool isSelected = IsValueSelected(opt.Value);
            bool isHighlighted = capturedIndex == _highlightedIndex;
            Element customChild = _renderOption!(opt, isSelected);
            NaiveSelectCustomRowHost rowHost = new(
                customChild,
                opt,
                isSelected,
                isHighlighted,
                _showCheckmark,
                () => SelectOption(opt),
                () => UpdateCustomRowHighlight(capturedIndex)
            );
            _activeCustomRows.Add((capturedIndex, rowHost));
            stack.Add(rowHost);
        }

        return stack;
    }

    /// <summary>
    /// Updates <see cref="_highlightedIndex"/> from custom-row hover and synchronizes sibling highlight visuals in place.
    /// </summary>
    /// <param name="entryIndex">
    /// Flattened entry index of the hovered custom row.
    /// </param>
    private void UpdateCustomRowHighlight(int entryIndex)
    {
        if (_highlightedIndex == entryIndex)
        {
            return;
        }

        _highlightedIndex = entryIndex;
        for (int i = 0; i < _activeCustomRows.Count; i++)
        {
            (int idx, NaiveSelectCustomRowHost host) = _activeCustomRows[i];
            host.SetHighlighted(idx == entryIndex);
        }
    }

    /// <summary>
    /// Synchronizes keyboard highlight visuals inside the open popup list and scrolls highlighted rows into view.
    /// </summary>
    /// <param name="ensureVisible">
    /// Whether to adjust vertical scroll offset to keep the highlighted row inside the viewport.
    /// </param>
    private void SyncHighlightVisual(bool ensureVisible)
    {
        if (_activeMenuList is not null)
        {
            _activeMenuList.SetHighlightedIndex(_highlightedIndex);
            if (ensureVisible && _activeScrollViewer is not null && _highlightedIndex >= 0)
            {
                (double rowTop, double rowBottom) = _activeMenuList.GetEntryVerticalBounds(
                    _highlightedIndex
                );
                double viewportH =
                    _activeScrollViewer.Bounds.Height > 0.0
                        ? _activeScrollViewer.Bounds.Height
                        : _maxDropdownHeight;
                double offset = _activeScrollViewer.VerticalOffset;
                if (rowTop < offset)
                {
                    _activeScrollViewer.SetScrollOffsets(0, rowTop);
                }
                else if (rowBottom > offset + viewportH)
                {
                    _activeScrollViewer.SetScrollOffsets(0, Math.Max(0, rowBottom - viewportH));
                }
            }
        }
        else if (_activeCustomRows.Count > 0)
        {
            NaiveSelectCustomRowHost? activeHost = null;
            for (int i = 0; i < _activeCustomRows.Count; i++)
            {
                (int idx, NaiveSelectCustomRowHost host) = _activeCustomRows[i];
                bool isCurrent = idx == _highlightedIndex;
                host.SetHighlighted(isCurrent);
                if (isCurrent)
                {
                    activeHost = host;
                }
            }

            if (ensureVisible && activeHost is not null && _activeScrollViewer is not null)
            {
                double viewportH =
                    _activeScrollViewer.Bounds.Height > 0.0
                        ? _activeScrollViewer.Bounds.Height
                        : _maxDropdownHeight;
                double offset = _activeScrollViewer.VerticalOffset;
                double rowTop = activeHost.Bounds.Y;
                double rowBottom = activeHost.Bounds.Bottom;
                if (rowBottom > rowTop)
                {
                    if (rowTop < offset)
                    {
                        _activeScrollViewer.SetScrollOffsets(0, rowTop);
                    }
                    else if (rowBottom > offset + viewportH)
                    {
                        _activeScrollViewer.SetScrollOffsets(0, Math.Max(0, rowBottom - viewportH));
                    }
                }
            }
        }
        else if (_renderOption is not null && _hostWindow is not null)
        {
            RefreshPopupContents(_hostWindow, reposition: false);
        }
    }

    /// <summary>
    /// Scrolls the newly opened dropdown viewport so the currently selected (or highlighted) option is centered cleanly.
    /// </summary>
    /// <param name="window">
    /// Hosting window after layout.
    /// </param>
    private void ScrollHighlightedOrSelectedIntoView(Window window)
    {
        if (_activeScrollViewer is null || _activeMenuList is null || _highlightedIndex < 0)
        {
            return;
        }

        double viewportH = _activeScrollViewer.Bounds.Height;
        if (viewportH <= 0.0)
        {
            return;
        }

        (double top, double bottom) = _activeMenuList.GetEntryVerticalBounds(_highlightedIndex);
        double rowCenter = (top + bottom) * 0.5;
        double targetOffset = Math.Max(0.0, rowCenter - viewportH * 0.5);
        _activeScrollViewer.SetScrollOffsets(0, targetOffset);
        _ = window;
    }

    /// <summary>
    /// Computes the dropdown popup width matching <see cref="ConsistentMenuWidth"/>.
    /// </summary>
    /// <returns>
    /// Popup width in DIPs.
    /// </returns>
    private double ComputePopupWidth()
    {
        double triggerW = Math.Max(160.0, Bounds.Width > 0.0 ? Bounds.Width : 220.0);
        if (_consistentMenuWidth)
        {
            return triggerW;
        }

        double maxOptionW = 0.0;
        try
        {
            IGraphicsFactory factory = GetGraphicsFactory();
            uint dpi = GetDpi();
            TextRunStyle style = new()
            {
                FontFamily = FontFamily,
                FontSize = 14.0,
                Weight = FontWeight.Normal,
            };

            foreach (NaiveSelectMenuEntry entry in _resolvedEntries)
            {
                string label = entry.IsGroupHeader
                    ? (entry.GroupLabel ?? string.Empty)
                    : (entry.Option is not null ? FormatOptionText(entry.Option) : string.Empty);
                if (string.IsNullOrEmpty(label))
                {
                    continue;
                }

                double w = NaiveTextDrawing.Measure(factory, dpi, in style, label).Width;
                if (w > maxOptionW)
                {
                    maxOptionW = w;
                }
            }
        }
        catch (InvalidOperationException)
        {
            foreach (NaiveSelectMenuEntry entry in _resolvedEntries)
            {
                string label = entry.IsGroupHeader
                    ? (entry.GroupLabel ?? string.Empty)
                    : (entry.Option is not null ? FormatOptionText(entry.Option) : string.Empty);
                maxOptionW = Math.Max(maxOptionW, label.Length * 14.0 * 0.65);
            }
        }

        double desired = Math.Ceiling(maxOptionW) + (_showCheckmark ? 56.0 : 34.0);
        return Math.Min(600.0, Math.Max(triggerW, desired));
    }

    /// <summary>
    /// Estimates or measures vertical height of optional header and action sections inside the popup.
    /// </summary>
    /// <param name="popupWidth">
    /// Target popup width in DIPs.
    /// </param>
    /// <returns>
    /// Additional chrome height in DIPs.
    /// </returns>
    private double ComputeHeaderAndActionChromeHeight(double popupWidth)
    {
        double extra = 0.0;
        if (_headerContent is not null)
        {
            extra += MeasureElementHeightFallback(_activeHeaderHost, popupWidth, 40.0) + 1.0;
        }

        if (_actionContent is not null)
        {
            extra += MeasureElementHeightFallback(_activeActionHost, popupWidth, 42.0) + 1.0;
        }

        return extra;
    }

    /// <summary>
    /// Measures <paramref name="content"/> height with a headless fallback when no graphics backend is active.
    /// </summary>
    /// <param name="content">
    /// Scrollable content element.
    /// </param>
    /// <param name="innerWidth">
    /// Inner width in DIPs.
    /// </param>
    /// <returns>
    /// Desired height in DIPs.
    /// </returns>
    private double MeasureScrollContentHeight(Element content, double innerWidth)
    {
        double fallback = ComputeEntriesHeight();
        return MeasureElementHeightFallback(content, innerWidth, fallback);
    }

    /// <summary>
    /// Safely measures <paramref name="element"/> height catching <see cref="InvalidOperationException"/> in headless tests.
    /// </summary>
    /// <param name="element">
    /// Element to measure.
    /// </param>
    /// <param name="availableWidth">
    /// Width constraint in DIPs.
    /// </param>
    /// <param name="fallback">
    /// Fallback height used when graphics backend is absent or desired height is zero.
    /// </param>
    /// <returns>
    /// Measured or fallback height in DIPs.
    /// </returns>
    private static double MeasureElementHeightFallback(
        Element element,
        double availableWidth,
        double fallback
    )
    {
        try
        {
            element.Measure(new Size(Math.Max(1.0, availableWidth), double.PositiveInfinity));
            if (element.DesiredSize.Height > 0.0)
            {
                return Math.Ceiling(element.DesiredSize.Height);
            }
        }
        catch (InvalidOperationException)
        {
            // Headless unit test without graphics backend: fall back cleanly.
        }

        return fallback;
    }

    /// <summary>
    /// Computes deterministic total vertical height of <see cref="_resolvedEntries"/> in DIPs.
    /// </summary>
    /// <returns>
    /// Total height in DIPs.
    /// </returns>
    private double ComputeEntriesHeight()
    {
        if (_resolvedEntries.Count == 0)
        {
            return 52.0;
        }

        double total = 0.0;
        foreach (NaiveSelectMenuEntry entry in _resolvedEntries)
        {
            total += entry.IsGroupHeader
                ? NaiveSelectMenuList.GroupHeaderHeight
                : NaiveSelectMenuList.ItemHeight;
        }

        return Math.Max(NaiveSelectMenuList.ItemHeight, total);
    }

    /// <summary>
    /// Computes anchored top-left margin and clamped scroll viewport height respecting <see cref="Placement"/>
    /// and automatic upward/downward flipping.
    /// </summary>
    /// <param name="window">
    /// Owning window.
    /// </param>
    /// <param name="popupWidth">
    /// Popup width in DIPs.
    /// </param>
    /// <param name="contentHeight">
    /// Measured option list height in DIPs.
    /// </param>
    /// <param name="chromeExtraHeight">
    /// Additional height consumed by header/action slots and dividers.
    /// </param>
    /// <returns>
    /// Tuple containing overlay margin, effective scroll max height, and upward direction flag.
    /// </returns>
    private (Thickness Margin, double EffectiveMaxHeight, bool OpensUpward) ComputePopupLayout(
        Window window,
        double popupWidth,
        double contentHeight,
        double chromeExtraHeight
    )
    {
        Rect a = Bounds;
        double maxW = window.ClientSize.Width > 0.0 ? window.ClientSize.Width : 1024.0;
        double maxH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;

        bool alignEnd = _placement is NaiveSelectPlacement.BottomEnd or NaiveSelectPlacement.TopEnd;
        bool preferTop = _placement is NaiveSelectPlacement.TopStart or NaiveSelectPlacement.TopEnd;

        double desiredLeft = alignEnd ? a.Right - popupWidth : a.X;
        double left = Math.Clamp(desiredLeft, 8.0, Math.Max(8.0, maxW - popupWidth - 8.0));

        const double gap = 4.0;
        const double scrollPaddingVertical = 10.0;
        double nonScrollChrome = scrollPaddingVertical + chromeExtraHeight;
        double desiredTotalHeight = Math.Min(_maxDropdownHeight, contentHeight) + nonScrollChrome;
        double spaceBelow = Math.Max(0.0, maxH - (a.Bottom + gap) - 8.0);
        double spaceAbove = Math.Max(0.0, a.Y - gap - 8.0);

        bool opensUpward = preferTop
            ? (spaceAbove >= desiredTotalHeight || spaceAbove >= spaceBelow)
            : (spaceBelow < desiredTotalHeight && spaceAbove > spaceBelow);

        double availableSpace = opensUpward ? spaceAbove : spaceBelow;
        double effectiveMaxHeight = Math.Clamp(
            availableSpace - nonScrollChrome,
            68.0,
            _maxDropdownHeight
        );
        double actualPopupHeight = Math.Min(effectiveMaxHeight, contentHeight) + nonScrollChrome;

        double top = opensUpward
            ? Math.Max(8.0, a.Y - actualPopupHeight - gap)
            : Math.Min(a.Bottom + gap, Math.Max(8.0, maxH - actualPopupHeight - 8.0));

        return (new Thickness(left, top, 0, 0), effectiveMaxHeight, opensUpward);
    }

    /// <summary>
    /// Checks whether the popup currently anchors above the trigger bounds.
    /// </summary>
    /// <param name="window">
    /// Hosting window.
    /// </param>
    /// <returns>
    /// <c>true</c> if popup top sits above trigger top; otherwise <c>false</c>.
    /// </returns>
    private bool ComputePopupOpensUpward(Window window) =>
        _activePopupSurface is not null && _activePopupSurface.Margin.Top < Bounds.Y;

    /// <summary>
    /// Runs a 140ms VSync slide-in animation when opening the dropdown surface.
    /// </summary>
    /// <param name="surface">
    /// Popup surface to animate.
    /// </param>
    /// <param name="finalMargin">
    /// Target resting margin.
    /// </param>
    /// <param name="opensUpward">
    /// Whether popup expands upward.
    /// </param>
    private void AnimatePopupReveal(
        NaiveSelectPopupSurface surface,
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

        double offsetStart = opensUpward ? 5.0 : -5.0;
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
    /// Stops and clears any active popup reveal clock.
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
    /// Handles text input changes inside <see cref="_filterInput"/>, refreshing filtered suggestions and raising <see cref="Search"/>.
    /// </summary>
    /// <param name="text">
    /// Updated search query text.
    /// </param>
    private void HandleFilterTextChanged(string text)
    {
        if (_suppressFilterSync)
        {
            return;
        }

        string query = text ?? string.Empty;
        Search?.Invoke(query);
        if (IsOpen && _hostWindow is not null)
        {
            RefreshPopupContents(_hostWindow, reposition: true);
        }
    }

    /// <summary>
    /// Tracks focus arrival on <see cref="_filterInput"/> and opens the dropdown if still closed.
    /// </summary>
    private void HandleFilterGotFocus()
    {
        _isFilterFocused = true;
        InvalidateVisual();
    }

    /// <summary>
    /// Tracks focus departure on <see cref="_filterInput"/>.
    /// </summary>
    private void HandleFilterLostFocus()
    {
        _isFilterFocused = false;
        InvalidateVisual();
    }

    /// <summary>
    /// Handles navigation and backspace chip removal inside <see cref="_filterInput"/>.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    private void HandleFilterKeyDown(KeyEventArgs e)
    {
        if (!IsEffectivelyEnabled || e.Handled)
        {
            return;
        }

        HandleNavigationKeyDown(e, fromFilterBox: true);
    }

    /// <summary>
    /// Shared keyboard navigation handler for both trigger and inline filter box focus states.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    /// <param name="fromFilterBox">
    /// Whether the event originated inside <see cref="_filterInput"/>.
    /// </param>
    private void HandleNavigationKeyDown(KeyEventArgs e, bool fromFilterBox)
    {
        switch (e.Key)
        {
            case Key.Down:
                e.Handled = true;
                if (!IsOpen)
                {
                    Open();
                }
                else
                {
                    MoveHighlight(1);
                }

                break;

            case Key.Up:
                e.Handled = true;
                if (!IsOpen)
                {
                    Open();
                }
                else
                {
                    MoveHighlight(-1);
                }

                break;

            case Key.Enter:
                e.Handled = true;
                if (!IsOpen)
                {
                    Open();
                    return;
                }

                if (
                    _highlightedIndex >= 0
                    && _highlightedIndex < _resolvedEntries.Count
                    && _resolvedEntries[_highlightedIndex].Option is { Disabled: false } highlighted
                )
                {
                    SelectOption(highlighted);
                }
                else if (_isTag && !string.IsNullOrWhiteSpace(_filterInput.Text))
                {
                    string raw = _filterInput.Text.Trim();
                    if (!string.IsNullOrEmpty(raw))
                    {
                        SelectOption(new NaiveSelectOption(raw, raw));
                    }
                }

                break;

            case Key.Space when !fromFilterBox:
                e.Handled = true;
                if (IsOpen)
                {
                    Close();
                }
                else
                {
                    Open();
                }

                break;

            case Key.Escape:
                if (IsOpen)
                {
                    e.Handled = true;
                    Close();
                }

                break;

            case Key.Tab:
                if (IsOpen)
                {
                    Close();
                }

                break;

            case Key.Backspace
                when fromFilterBox && _isMultiple && string.IsNullOrEmpty(_filterInput.Text):
                if (_values.Count > 0)
                {
                    e.Handled = true;
                    RemoveValue(_values[^1]);
                }

                break;
        }
    }

    /// <summary>
    /// Clears selection when the circular inline clear button is clicked.
    /// </summary>
    private void HandleClearClicked() => Clear();

    /// <summary>
    /// Resets <see cref="_filterInput"/> text programmatically with optional <see cref="Search"/> notification.
    /// </summary>
    /// <param name="notifySearch">
    /// Whether to raise <see cref="Search"/> with an empty query string.
    /// </param>
    private void ResetFilterQuery(bool notifySearch)
    {
        if (string.IsNullOrEmpty(_filterInput.Text))
        {
            return;
        }

        _suppressFilterSync = true;
        _filterInput.Text = string.Empty;
        _suppressFilterSync = false;
        if (notifySearch)
        {
            Search?.Invoke(string.Empty);
        }
    }

    /// <summary>
    /// Resolves the focused/validation accent border color for the active <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Accent border color.
    /// </returns>
    private Color ResolveAccentColor(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.Primary,
        };

    /// <summary>
    /// Resolves the pointer hover border color for the active <see cref="Status"/>.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Hover border color.
    /// </returns>
    private Color ResolveHoverColor(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.PrimaryHover,
        };
}

/// <summary>
/// Internal flattened dropdown entry representing either a section group header or a selectable option.
/// </summary>
/// <param name="IsGroupHeader">
/// <c>true</c> for non-selectable group headings; <c>false</c> for selectable option rows.
/// </param>
/// <param name="GroupLabel">
/// Section title when <paramref name="IsGroupHeader"/> is <c>true</c>.
/// </param>
/// <param name="Option">
/// Underlying option when <paramref name="IsGroupHeader"/> is <c>false</c>.
/// </param>
/// <param name="IsCreatableTag">
/// <c>true</c> when synthesized dynamically from user query text under <see cref="NaiveSelect.IsTag"/>.
/// </param>
internal readonly record struct NaiveSelectMenuEntry(
    bool IsGroupHeader,
    string? GroupLabel,
    NaiveSelectOption? Option,
    bool IsCreatableTag
)
{
    /// <summary>
    /// Creates a non-selectable group heading entry.
    /// </summary>
    /// <param name="label">
    /// Group header text.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveSelectMenuEntry"/>.
    /// </returns>
    internal static NaiveSelectMenuEntry FromGroup(string label) =>
        new(true, label, null, IsCreatableTag: false);

    /// <summary>
    /// Creates a selectable option entry.
    /// </summary>
    /// <param name="option">
    /// Option model.
    /// </param>
    /// <param name="isCreatableTag">
    /// Whether this entry prompts creating a new tag.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveSelectMenuEntry"/>.
    /// </returns>
    internal static NaiveSelectMenuEntry FromOption(
        NaiveSelectOption option,
        bool isCreatableTag
    ) => new(false, null, option, isCreatableTag);
}

/// <summary>
/// Transparent overlay dismissal host for <see cref="NaiveSelect"/> that passes trigger clicks through
/// so inline filtering, tag removal, clearing, and toggle clicks operate seamlessly.
/// </summary>
internal sealed class NaiveSelectOverlayBackdrop : UserControl
{
    /// <summary>
    /// Callback supplying current window bounds of the owning trigger.
    /// </summary>
    private readonly Func<Rect> _triggerBoundsProvider;

    /// <summary>
    /// Dismissal callback invoked when clicking outside the trigger and popup surface or pressing Escape.
    /// </summary>
    private readonly Action _onDismiss;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSelectOverlayBackdrop"/> class.
    /// </summary>
    /// <param name="popupSurface">
    /// Positioned floating popup surface.
    /// </param>
    /// <param name="triggerBoundsProvider">
    /// Delegate returning owner trigger bounds in window coordinates.
    /// </param>
    /// <param name="onDismiss">
    /// Dismissal action callback.
    /// </param>
    internal NaiveSelectOverlayBackdrop(
        Element popupSurface,
        Func<Rect> triggerBoundsProvider,
        Action onDismiss
    )
    {
        _triggerBoundsProvider = triggerBoundsProvider;
        _onDismiss = onDismiss;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        IsHitTestVisible = true;
        Focusable = true;
        Content = popupSurface;
    }

    /// <summary>
    /// Passes pointer hit testing straight through the trigger rectangle while capturing outside dismissal clicks.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinate in window DIPs.
    /// </param>
    /// <returns>
    /// Hit target element, or <c>null</c> to let input route to the trigger control underneath.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        UIElement? inner = base.OnHitTest(point);
        if (inner is not null)
        {
            return inner;
        }

        if (_triggerBoundsProvider().Contains(point))
        {
            return null;
        }

        return Bounds.Contains(point) ? this : null;
    }

    /// <summary>
    /// Dismisses the open dropdown when clicking outside both trigger and popup surface.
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

    /// <summary>
    /// Dismisses the open dropdown when pressing Escape.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _onDismiss();
        }
    }
}

/// <summary>
/// Opaque elevated card surface hosting the <see cref="NaiveSelect"/> dropdown header, option list, and action footer.
/// </summary>
internal sealed class NaiveSelectPopupSurface : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSelectPopupSurface"/> class.
    /// </summary>
    internal NaiveSelectPopupSurface()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Focusable = false;
    }

    /// <summary>
    /// Prevents pointer presses inside the popup surface from bubbling to the dismissal backdrop.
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
    /// Renders the opaque NaiveUI popover fill, drop shadow, and Dark Mode hairline border.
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
/// Compact non-focusable pill chip representing a selected value or <c>+N</c> overflow badge inside
/// multiple-mode <see cref="NaiveSelect"/>.
/// </summary>
internal sealed class NaiveSelectTagChip : Control
{
    /// <summary>
    /// Display text inside the chip.
    /// </summary>
    private readonly string _text;

    /// <summary>
    /// Fixed chip height matching the owning select size tier.
    /// </summary>
    private readonly double _chipHeight;

    /// <summary>
    /// Label font size matching the owning select size tier.
    /// </summary>
    private readonly double _fontSize;

    /// <summary>
    /// Whether an interactive close (<c>×</c>) trigger is rendered.
    /// </summary>
    private readonly bool _closable;

    /// <summary>
    /// Callback invoked when the close button is clicked.
    /// </summary>
    private readonly Action? _onRemove;

    /// <summary>
    /// Whether the parent control is currently disabled (renders dimmed text).
    /// </summary>
    private readonly bool _isDimmedDisabled;

    /// <summary>
    /// Local hit rectangle enclosing the close icon glyph.
    /// </summary>
    private Rect _closeHitRect;

    /// <summary>
    /// Tracks whether the pointer currently hovers over the close icon.
    /// </summary>
    private bool _isCloseHovered;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSelectTagChip"/> class.
    /// </summary>
    /// <param name="text">
    /// Displayed label.
    /// </param>
    /// <param name="chipHeight">
    /// Chip height in DIPs.
    /// </param>
    /// <param name="fontSize">
    /// Label font size in DIPs.
    /// </param>
    /// <param name="closable">
    /// Whether to display a close icon.
    /// </param>
    /// <param name="onRemove">
    /// Removal callback invoked when close is clicked.
    /// </param>
    /// <param name="isDimmedDisabled">
    /// Whether to force disabled styling regardless of control tree state.
    /// </param>
    internal NaiveSelectTagChip(
        string text,
        double chipHeight,
        double fontSize,
        bool closable,
        Action? onRemove,
        bool isDimmedDisabled = false
    )
    {
        _text = text;
        _chipHeight = chipHeight;
        _fontSize = fontSize;
        _closable = closable;
        _onRemove = onRemove;
        _isDimmedDisabled = isDimmedDisabled;
        Focusable = false;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Measures label text plus horizontal padding and optional close icon slot.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired chip dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double textW;
        try
        {
            IGraphicsFactory factory = GetGraphicsFactory();
            TextRunStyle style = new()
            {
                FontFamily = FontFamily,
                FontSize = _fontSize,
                Weight = FontWeight.Normal,
            };
            textW = NaiveTextDrawing.Measure(factory, GetDpi(), in style, _text).Width;
        }
        catch (InvalidOperationException)
        {
            textW = _text.Length * _fontSize * 0.65;
        }

        double extraW = _closable ? 30.0 : 14.0;
        double maxW =
            !double.IsInfinity(availableSize.Width) && availableSize.Width > 0.0
                ? availableSize.Width
                : double.PositiveInfinity;
        return new Size(Math.Min(maxW, Math.Ceiling(textW + extraW)), _chipHeight);
    }

    /// <summary>
    /// Renders NaiveUI's subtle neutral chip fill, clipped label text, and optional circular hover close icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        bool enabled = IsEffectivelyEnabled && !_isDimmedDisabled;
        Rect rect = Bounds;
        double radius = NaiveTheme.Metrics.TagBorderRadius;

        Color fill = palette.IsDark ? Color.FromArgb(26, 255, 255, 255) : Color.FromHex("#F4F4F8");
        Color fg = enabled ? palette.Text2 : palette.TextDisabled;

        context.FillRoundedRectangle(rect, radius, radius, fill);
        if (!palette.IsDark)
        {
            context.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                palette.Border.WithAlpha(160),
                1.0,
                strokeInset: true
            );
        }

        double padLeft = 7.0;
        double rightReserve = _closable ? 21.0 : 7.0;
        double textW = Math.Max(0.0, rect.Width - padLeft - rightReserve);

        IGraphicsFactory factory = GetGraphicsFactory();
        TextRunStyle style = new()
        {
            FontFamily = FontFamily,
            FontSize = _fontSize,
            Weight = FontWeight.Normal,
        };
        NaiveTextDrawing.Draw(
            context,
            factory,
            GetDpi(),
            in style,
            _text,
            new Rect(rect.X + padLeft, rect.Y, textW, rect.Height),
            fg,
            fontSize: _fontSize,
            fontWeight: FontWeight.Normal,
            horizontalAlignment: TextAlignment.Left,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );

        if (_closable)
        {
            const double closeBox = 14.0;
            double cx = rect.Right - 4.0 - closeBox;
            double cy = rect.Y + (rect.Height - closeBox) * 0.5;
            Rect closeDrawRect = new(cx, cy, closeBox, closeBox);
            _closeHitRect = new Rect(cx - rect.X - 2.0, 0.0, closeBox + 6.0, rect.Height);

            if (_isCloseHovered)
            {
                context.FillRoundedRectangle(
                    closeDrawRect,
                    closeBox * 0.5,
                    closeBox * 0.5,
                    palette.Text3.WithAlpha(64)
                );
            }

            const double glyphSize = 10.0;
            Rect glyphRect = new(
                cx + (closeBox - glyphSize) * 0.5,
                cy + (closeBox - glyphSize) * 0.5,
                glyphSize,
                glyphSize
            );
            NaiveIcons.Draw(
                context,
                NaiveIconKind.Close,
                glyphRect,
                _isCloseHovered ? palette.Text2 : palette.Text3
            );
        }
        else
        {
            _closeHitRect = default;
        }
    }

    /// <summary>
    /// Updates close-button hover highlighting and cursor feedback.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_closable || NaiveOverlayAnchorHelper.FindWindow(this) is null)
        {
            return;
        }

        bool over = _closeHitRect.Contains(e.GetPosition(this));
        CursorType? nextCursor = over ? CursorType.Hand : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (over != _isCloseHovered)
        {
            _isCloseHovered = over;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears close-button hover state on pointer leave.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (Cursor is not null)
        {
            Cursor = null;
        }

        if (_isCloseHovered)
        {
            _isCloseHovered = false;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Removes the chip's value when its close icon is clicked without triggering the parent popup toggle.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (
            !_closable
            || e.Button != MouseButton.Left
            || NaiveOverlayAnchorHelper.FindWindow(this) is null
        )
        {
            return;
        }

        Point pos = e.GetPosition(this);
        if (_closeHitRect.Contains(pos))
        {
            e.Handled = true;
            _onRemove?.Invoke();
        }
    }
}

/// <summary>
/// Stateless high-performance dropdown menu renderer supporting group headings, active selection checkmarks,
/// disabled items, creatable tag hints, and smooth pointer/keyboard highlighting.
/// </summary>
internal sealed class NaiveSelectMenuList : Control
{
    /// <summary>
    /// Standard selectable option row height in DIPs (<c>34px</c>).
    /// </summary>
    internal const double ItemHeight = 34.0;

    /// <summary>
    /// Group header row height in DIPs (<c>28px</c>).
    /// </summary>
    internal const double GroupHeaderHeight = 28.0;

    /// <summary>
    /// Flattened dropdown entries rendered by this list.
    /// </summary>
    private readonly IReadOnlyList<NaiveSelectMenuEntry> _entries;

    /// <summary>
    /// Delegate testing whether a given option value is currently selected.
    /// </summary>
    private readonly Func<string, bool> _isSelected;

    /// <summary>
    /// Optional label formatter override.
    /// </summary>
    private readonly Func<NaiveSelectOption, string>? _renderLabel;

    /// <summary>
    /// Callback invoked when an enabled option is clicked.
    /// </summary>
    private readonly Action<NaiveSelectOption> _onSelect;

    /// <summary>
    /// Callback notifying owner when pointer hover moves highlight index.
    /// </summary>
    private readonly Action<int> _onHighlightChanged;

    /// <summary>
    /// Cached local hit rectangles aligned index-for-index with <see cref="_entries"/>.
    /// </summary>
    private readonly List<Rect> _entryRects = [];

    /// <summary>
    /// Currently highlighted entry index, or <c>-1</c>.
    /// </summary>
    private int _highlightedIndex;

    /// <summary>
    /// Whether selected rows render a trailing checkmark icon.
    /// </summary>
    private bool _showCheckmark;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSelectMenuList"/> class.
    /// </summary>
    /// <param name="entries">
    /// Flattened group headings and selectable options.
    /// </param>
    /// <param name="initialHighlight">
    /// Initial keyboard highlight index.
    /// </param>
    /// <param name="showCheckmark">
    /// Whether selected rows render a trailing checkmark icon.
    /// </param>
    /// <param name="isSelected">
    /// Predicate deciding whether an option value is active.
    /// </param>
    /// <param name="renderLabel">
    /// Optional label formatter override.
    /// </param>
    /// <param name="onSelect">
    /// Option activation callback.
    /// </param>
    /// <param name="onHighlightChanged">
    /// Pointer highlight update callback.
    /// </param>
    internal NaiveSelectMenuList(
        IReadOnlyList<NaiveSelectMenuEntry> entries,
        int initialHighlight,
        bool showCheckmark,
        Func<string, bool> isSelected,
        Func<NaiveSelectOption, string>? renderLabel,
        Action<NaiveSelectOption> onSelect,
        Action<int> onHighlightChanged
    )
    {
        _entries = entries;
        _highlightedIndex = initialHighlight;
        _showCheckmark = showCheckmark;
        _isSelected = isSelected;
        _renderLabel = renderLabel;
        _onSelect = onSelect;
        _onHighlightChanged = onHighlightChanged;
        Focusable = false;
        FontSize = 14.0;
    }

    /// <summary>
    /// Updates <see cref="_highlightedIndex"/> and repaints the option list.
    /// </summary>
    /// <param name="index">
    /// New highlighted index.
    /// </param>
    internal void SetHighlightedIndex(int index)
    {
        if (_highlightedIndex != index)
        {
            _highlightedIndex = index;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Updates trailing checkmark visibility and repaints cleanly.
    /// </summary>
    /// <param name="show">
    /// Whether checkmarks are shown.
    /// </param>
    internal void SetShowCheckmark(bool show)
    {
        if (_showCheckmark != show)
        {
            _showCheckmark = show;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Computes vertical top and bottom offsets for entry <paramref name="index"/> in DIPs.
    /// </summary>
    /// <param name="index">
    /// Target entry index.
    /// </param>
    /// <returns>
    /// Top and bottom offsets relative to list top.
    /// </returns>
    internal (double Top, double Bottom) GetEntryVerticalBounds(int index)
    {
        double y = 0.0;
        for (int i = 0; i < _entries.Count; i++)
        {
            double h = _entries[i].IsGroupHeader ? GroupHeaderHeight : ItemHeight;
            if (i == index)
            {
                return (y, y + h);
            }

            y += h;
        }

        return (0.0, ItemHeight);
    }

    /// <summary>
    /// Measures total height across all group headers and options.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired menu dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width =
            !double.IsNaN(Width) ? Width
            : !double.IsInfinity(availableSize.Width) && availableSize.Width > 0.0
                ? availableSize.Width
            : 200.0;

        double totalHeight = 0.0;
        foreach (NaiveSelectMenuEntry entry in _entries)
        {
            totalHeight += entry.IsGroupHeader ? GroupHeaderHeight : ItemHeight;
        }

        return new Size(width, Math.Max(ItemHeight, totalHeight));
    }

    /// <summary>
    /// Renders group headers, active hover/selection pills, primary checkmarks, and creatable tag hints.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        EnsureEntryRects(Bounds.Width);
        if (_entries.Count == 0)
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

        Rect? clipOpt = context.GetClipBoundsLocal();
        bool useClipCull = clipOpt is { Width: > 0.0, Height: > 0.0 };
        Rect clip = clipOpt ?? default;
        double visTop = useClipCull ? clip.Y - Bounds.Y : double.NegativeInfinity;
        double visBottom = useClipCull ? clip.Bottom - Bounds.Y : double.PositiveInfinity;
        int startIdx = useClipCull ? FindFirstVisibleEntry(visTop) : 0;

        for (int i = startIdx; i < _entries.Count; i++)
        {
            Rect localRect = _entryRects[i];
            if (useClipCull && localRect.Y > visBottom)
            {
                break;
            }

            NaiveSelectMenuEntry entry = _entries[i];
            if (entry.IsGroupHeader)
            {
                Rect headerRect = new(
                    Bounds.X + 10.0,
                    Bounds.Y + localRect.Y,
                    Math.Max(0.0, Bounds.Width - 20.0),
                    GroupHeaderHeight
                );
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in baseStyle,
                    entry.GroupLabel ?? string.Empty,
                    headerRect,
                    palette.Text3,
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

            NaiveSelectOption option = entry.Option!;
            Rect drawRect = new(Bounds.X, Bounds.Y + localRect.Y, Bounds.Width, ItemHeight);

            bool isSelected = !entry.IsCreatableTag && _isSelected(option.Value);
            bool isHighlighted = i == _highlightedIndex && !option.Disabled;

            if (isHighlighted)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
            }
            else if (isSelected && !option.Disabled)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.SelectedBackground);
            }

            Color fg =
                option.Disabled ? palette.TextDisabled
                : (isSelected || entry.IsCreatableTag) ? palette.Primary
                : palette.Text2;

            double rightReserve =
                entry.IsCreatableTag ? 46.0
                : (isSelected && _showCheckmark) ? 32.0
                : 12.0;
            string display = entry.IsCreatableTag
                ? option.Label
                : (_renderLabel is not null ? _renderLabel(option) : option.Label);

            Rect textRect = new(
                drawRect.X + 10.0,
                drawRect.Y,
                Math.Max(0.0, drawRect.Width - 10.0 - rightReserve),
                drawRect.Height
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

            if (entry.IsCreatableTag)
            {
                NaiveIcons.Draw(
                    context,
                    NaiveIconKind.Plus,
                    new Rect(
                        drawRect.Right - 24.0,
                        drawRect.Y + (ItemHeight - 14.0) * 0.5,
                        14.0,
                        14.0
                    ),
                    palette.Primary
                );
            }
            else if (isSelected && _showCheckmark)
            {
                NaiveIcons.Draw(
                    context,
                    NaiveIconKind.Check,
                    new Rect(
                        drawRect.Right - 24.0,
                        drawRect.Y + (ItemHeight - 14.0) * 0.5,
                        14.0,
                        14.0
                    ),
                    option.Disabled ? palette.TextDisabled : palette.Primary
                );
            }
        }
    }

    /// <summary>
    /// Updates hovered row highlighting and cursor style as pointer moves across options.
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

        int hit = HitTestEnabledEntry(e.GetPosition(this));
        CursorType? nextCursor = hit >= 0 ? CursorType.Hand : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (hit >= 0 && hit != _highlightedIndex)
        {
            _highlightedIndex = hit;
            _onHighlightChanged(hit);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Commits selection when an enabled row is clicked with the primary mouse button.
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

        int hit = HitTestEnabledEntry(e.GetPosition(this));
        if (hit >= 0 && _entries[hit].Option is { } opt)
        {
            e.Handled = true;
            _onSelect(opt);
        }
    }

    /// <summary>
    /// Ensures cached local entry rectangles match the current entry list and width.
    /// </summary>
    /// <param name="width">
    /// Current list width in DIPs.
    /// </param>
    private void EnsureEntryRects(double width)
    {
        if (
            _entryRects.Count == _entries.Count
            && (_entryRects.Count == 0 || Math.Abs(_entryRects[0].Width - width) <= 0.01)
        )
        {
            return;
        }

        _entryRects.Clear();
        double cursorY = 0.0;
        for (int i = 0; i < _entries.Count; i++)
        {
            double h = _entries[i].IsGroupHeader ? GroupHeaderHeight : ItemHeight;
            _entryRects.Add(new Rect(0.0, cursorY, width, h));
            cursorY += h;
        }
    }

    /// <summary>
    /// Binary-searches entry rectangles for the first entry whose bottom edge reaches <paramref name="visTop"/>.
    /// </summary>
    /// <param name="visTop">
    /// Visible top Y coordinate in local DIPs.
    /// </param>
    /// <returns>
    /// Index of the first potentially visible entry.
    /// </returns>
    private int FindFirstVisibleEntry(double visTop)
    {
        int lo = 0;
        int hi = _entryRects.Count;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (_entryRects[mid].Bottom < visTop)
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
    /// Binary-searches for an enabled non-header entry containing <paramref name="pos"/>.
    /// </summary>
    /// <param name="pos">
    /// Local pointer position.
    /// </param>
    /// <returns>
    /// Matching entry index, or <c>-1</c>.
    /// </returns>
    private int HitTestEnabledEntry(Point pos)
    {
        EnsureEntryRects(Bounds.Width);
        int lo = 0;
        int hi = _entryRects.Count - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            Rect rect = _entryRects[mid];
            if (pos.Y < rect.Y)
            {
                hi = mid - 1;
            }
            else if (pos.Y > rect.Bottom)
            {
                lo = mid + 1;
            }
            else
            {
                return
                    !_entries[mid].IsGroupHeader
                    && _entries[mid].Option is { Disabled: false }
                    && rect.Contains(pos)
                    ? mid
                    : -1;
            }
        }

        return -1;
    }
}

/// <summary>
/// Interactive row wrapper hosting custom user-rendered elements when <see cref="NaiveSelect.RenderOption"/> is set.
/// </summary>
internal sealed class NaiveSelectCustomRowHost : UserControl
{
    /// <summary>
    /// Underlying select option represented by this row.
    /// </summary>
    private readonly NaiveSelectOption _option;

    /// <summary>
    /// Whether this row's value is currently selected.
    /// </summary>
    private readonly bool _isSelected;

    /// <summary>
    /// Whether trailing selection checkmark is enabled.
    /// </summary>
    private readonly bool _showCheckmark;

    /// <summary>
    /// Callback invoked on row activation.
    /// </summary>
    private readonly Action _onSelect;

    /// <summary>
    /// Callback invoked when pointer hovers onto this row.
    /// </summary>
    private readonly Action _onHover;

    /// <summary>
    /// Tracks keyboard/hover highlight state.
    /// </summary>
    private bool _isHighlighted;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSelectCustomRowHost"/> class.
    /// </summary>
    /// <param name="child">
    /// User-supplied element for the option label content.
    /// </param>
    /// <param name="option">
    /// Select option model.
    /// </param>
    /// <param name="isSelected">
    /// Whether this option is currently active.
    /// </param>
    /// <param name="isHighlighted">
    /// Initial keyboard highlight flag.
    /// </param>
    /// <param name="showCheckmark">
    /// Whether to draw a trailing checkmark when selected.
    /// </param>
    /// <param name="onSelect">
    /// Selection activation callback.
    /// </param>
    /// <param name="onHover">
    /// Hover highlight callback.
    /// </param>
    internal NaiveSelectCustomRowHost(
        Element child,
        NaiveSelectOption option,
        bool isSelected,
        bool isHighlighted,
        bool showCheckmark,
        Action onSelect,
        Action onHover
    )
    {
        _option = option;
        _isSelected = isSelected;
        _isHighlighted = isHighlighted;
        _showCheckmark = showCheckmark;
        _onSelect = onSelect;
        _onHover = onHover;
        Focusable = false;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(10, 6, showCheckmark ? 30 : 10, 6);
        Cursor = option.Disabled ? null : CursorType.Hand;
        Content = child;
    }

    /// <summary>
    /// Updates the keyboard/hover highlight state in place without rebuilding the custom row host.
    /// </summary>
    /// <param name="highlighted">
    /// Whether this row should render highlighted.
    /// </param>
    internal void SetHighlighted(bool highlighted)
    {
        if (_isHighlighted == highlighted)
        {
            return;
        }

        _isHighlighted = highlighted;
        InvalidateVisual();
    }

    /// <summary>
    /// Paints hover/selected row pill backgrounds and optional trailing checkmark.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        if (!_option.Disabled && (_isHighlighted || IsMouseOver))
        {
            context.FillRoundedRectangle(Bounds, 3.0, 3.0, palette.HoverBackground);
        }
        else if (_isSelected && !_option.Disabled)
        {
            context.FillRoundedRectangle(Bounds, 3.0, 3.0, palette.SelectedBackground);
        }

        if (_isSelected && _showCheckmark)
        {
            NaiveIcons.Draw(
                context,
                NaiveIconKind.Check,
                new Rect(Bounds.Right - 22.0, Bounds.Y + (Bounds.Height - 14.0) * 0.5, 14.0, 14.0),
                _option.Disabled ? palette.TextDisabled : palette.Primary
            );
        }
    }

    /// <summary>
    /// Activates hover highlight when pointer enters the row.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (!_option.Disabled)
        {
            _isHighlighted = true;
            _onHover();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover highlight when pointer leaves the row.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isHighlighted = false;
        InvalidateVisual();
    }

    /// <summary>
    /// Commits selection when left-clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (
            !_option.Disabled
            && e.Button == MouseButton.Left
            && NaiveOverlayAnchorHelper.FindWindow(this) is not null
        )
        {
            e.Handled = true;
            _onSelect();
        }
    }
}
