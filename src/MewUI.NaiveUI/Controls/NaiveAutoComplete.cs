using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a selectable suggestion item inside a <see cref="NaiveAutoComplete"/> dropdown menu.
/// </summary>
/// <param name="Label">
/// Display text rendered in the suggestion menu.
/// </param>
/// <param name="Value">
/// Value written into the input when this option is selected.
/// </param>
/// <param name="Disabled">
/// When <c>true</c>, renders dimmed and prevents selection via pointer or keyboard.
/// </param>
/// <param name="Group">
/// Optional group header title used when flat options are organized into named sections.
/// </param>
/// <param name="Tag">
/// Optional user-defined payload associated with this option.
/// </param>
public sealed record NaiveAutoCompleteOption(
    string Label,
    string Value,
    bool Disabled = false,
    string? Group = null,
    object? Tag = null
);

/// <summary>
/// Represents a labeled group of suggestion options inside a <see cref="NaiveAutoComplete"/> dropdown menu,
/// mirroring NaiveUI's <c>AutoCompleteGroupOption</c>.
/// </summary>
/// <param name="Label">
/// Group section header text.
/// </param>
/// <param name="Children">
/// Selectable suggestion options belonging to this group.
/// </param>
/// <param name="Key">
/// Optional stable identifier for the group.
/// </param>
public sealed record NaiveAutoCompleteGroupOption(
    string Label,
    IReadOnlyList<NaiveAutoCompleteOption> Children,
    string? Key = null
);

/// <summary>
/// NaiveUI autocomplete input matching <c>n-auto-complete</c> with dynamic or static suggestions, grouped options,
/// custom label/row renderers, prefix/suffix slots, clearable and loading indicators, <c>get-show</c>,
/// <c>blur-after-select</c>, <c>clear-after-select</c>, validation statuses, sizes, pill rounding, and keyboard navigation.
/// </summary>
/// <remarks>
/// Hosts a chromeless <see cref="TextBox"/> (<see cref="NaiveStyleNames.InputBare"/>) inside a unified NaiveUI input
/// frame and mounts its non-blocking floating suggestion list directly in the owning <see cref="Window"/>'s
/// <see cref="OverlayLayer"/> so users can keep typing while navigating or clicking suggestions.
/// </remarks>
public class NaiveAutoComplete : UserControl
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
    /// Internal horizontal layout pairing optional prefix, chromeless text box, and trailing indicators/suffix.
    /// </summary>
    private readonly DockPanel _layoutDock;

    /// <summary>
    /// Host container for the optional leading <see cref="Prefix"/> element.
    /// </summary>
    private readonly ContentControl _prefixHost;

    /// <summary>
    /// Inner chromeless editable text box.
    /// </summary>
    private readonly TextBox _input;

    /// <summary>
    /// Right-aligned stack holding clear button, loading spinner, and optional <see cref="Suffix"/> element.
    /// </summary>
    private readonly StackPanel _trailingStack;

    /// <summary>
    /// Compact clickable clear button displayed when <see cref="IsClearable"/> is enabled and text is non-empty.
    /// </summary>
    private readonly NaiveAutoCompleteClearButton _clearButton;

    /// <summary>
    /// Compact inline loading spinner displayed when <see cref="IsLoading"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveSpin _loadingSpinner;

    /// <summary>
    /// Host container for the optional trailing <see cref="Suffix"/> element.
    /// </summary>
    private readonly ContentControl _suffixHost;

    /// <summary>
    /// Static flat suggestion options configured via <see cref="SetOptions(IEnumerable{NaiveAutoCompleteOption})"/>.
    /// </summary>
    private readonly List<NaiveAutoCompleteOption> _staticOptions = [];

    /// <summary>
    /// Static grouped suggestion options configured via <see cref="SetGroupedOptions"/>.
    /// </summary>
    private readonly List<NaiveAutoCompleteGroupOption> _staticGroups = [];

    /// <summary>
    /// Currently resolved flattened display entries (group headers and selectable options) shown in the popup.
    /// </summary>
    private readonly List<NaiveAutoCompleteMenuEntry> _resolvedEntries = [];

    /// <summary>
    /// Optional dynamic flat option provider evaluated whenever the input value changes.
    /// </summary>
    private Func<string, IReadOnlyList<NaiveAutoCompleteOption>>? _optionsProvider;

    /// <summary>
    /// Optional dynamic grouped option provider evaluated whenever the input value changes.
    /// </summary>
    private Func<string, IReadOnlyList<NaiveAutoCompleteGroupOption>>? _groupedOptionsProvider;

    /// <summary>
    /// Optional custom predicate deciding whether to display the popup for the current input value.
    /// </summary>
    private Func<string, bool>? _getShow;

    /// <summary>
    /// Optional custom text formatter for option labels in the dropdown list.
    /// </summary>
    private Func<NaiveAutoCompleteOption, string>? _renderLabel;

    /// <summary>
    /// Optional custom element builder for each selectable option row.
    /// </summary>
    private Func<NaiveAutoCompleteOption, bool, Element>? _renderOption;

    /// <summary>
    /// Active floating popup surface mounted inside <see cref="_hostWindow"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    private NaiveAutoCompletePopupSurface? _activePopup;

    /// <summary>
    /// Active menu list control rendered inside <see cref="_activePopup"/>.
    /// </summary>
    private NaiveAutoCompleteMenuList? _activeMenuList;

    /// <summary>
    /// Active scroll viewer wrapping the popup list inside <see cref="_activePopup"/>.
    /// </summary>
    private ScrollViewer? _activeScrollViewer;

    /// <summary>
    /// Active window currently hosting <see cref="_activePopup"/>.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Active VSync animation clock driving the popup reveal slide.
    /// </summary>
    private AnimationClock? _openClock;

    /// <summary>
    /// Backing field for <see cref="InputSize"/>.
    /// </summary>
    private NaiveSize _inputSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="IsRound"/>.
    /// </summary>
    private bool _isRound;

    /// <summary>
    /// Backing field for <see cref="IsClearable"/>.
    /// </summary>
    private bool _isClearable;

    /// <summary>
    /// Backing field for <see cref="IsLoading"/>.
    /// </summary>
    private bool _isLoading;

    /// <summary>
    /// Backing field for <see cref="BlurAfterSelect"/>.
    /// </summary>
    private bool _blurAfterSelect;

    /// <summary>
    /// Backing field for <see cref="ClearAfterSelect"/>.
    /// </summary>
    private bool _clearAfterSelect;

    /// <summary>
    /// Backing field for <see cref="FilterOptions"/>.
    /// </summary>
    private bool _filterOptions = true;

    /// <summary>
    /// Backing field for <see cref="Placement"/>.
    /// </summary>
    private NaiveAutoCompletePlacement _placement = NaiveAutoCompletePlacement.BottomStart;

    /// <summary>
    /// Backing field for <see cref="EmptyText"/>.
    /// </summary>
    private string? _emptyText;

    /// <summary>
    /// Backing field for <see cref="MaxDropdownHeight"/>.
    /// </summary>
    private double _maxDropdownHeight = 240.0;

    /// <summary>
    /// Index of the currently highlighted selectable entry in <see cref="_resolvedEntries"/>, or <c>-1</c>.
    /// </summary>
    private int _highlightedIndex = -1;

    /// <summary>
    /// Guards against recursive <see cref="TextBase.TextChanged"/> re-entry during programmatic text updates.
    /// </summary>
    private bool _suppressTextSync;

    /// <summary>
    /// Tracks whether the user is mid-click on a popup option so <see cref="UIElement.LostFocus"/> does not close early.
    /// </summary>
    private bool _selectingFromPopup;

    /// <summary>
    /// Tracks whether the inner <see cref="TextBox"/> currently holds keyboard focus.
    /// </summary>
    private bool _isInputFocused;

    /// <summary>
    /// Tracks whether this control is attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes due to typing, clearing, or selecting a suggestion.
    /// </summary>
    public event Action<string>? ValueChanged;

    /// <summary>
    /// Occurs when the user selects a suggestion via pointer click or Enter key.
    /// </summary>
    public event Action<NaiveAutoCompleteOption>? OptionSelected;

    /// <summary>
    /// Occurs when the user clicks the inline clear button.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Occurs when the inner input gains keyboard focus.
    /// </summary>
    public event Action? InputFocused;

    /// <summary>
    /// Occurs when the inner input loses keyboard focus.
    /// </summary>
    public event Action? InputBlurred;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAutoComplete"/> class.
    /// </summary>
    public NaiveAutoComplete()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;

        _prefixHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        };

        _input = new TextBox
        {
            StyleName = NaiveStyleNames.InputBare,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _input.TextChanged += HandleInputTextChanged;
        _input.GotFocus += HandleInputGotFocus;
        _input.LostFocus += HandleInputLostFocus;
        _input.KeyDown += HandleInputKeyDown;

        _clearButton = new NaiveAutoCompleteClearButton(HandleClearClicked) { IsVisible = false };

        _loadingSpinner = new NaiveSpin
        {
            CustomSize = 14.0,
            StrokeWidth = 1.8,
            Show = false,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _suffixHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _trailingStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
            IsVisible = false,
        };
        _trailingStack.Add(_clearButton);
        _trailingStack.Add(_loadingSpinner);
        _trailingStack.Add(_suffixHost);

        _layoutDock = new DockPanel
        {
            LastChildFill = true,
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(_prefixHost, Dock.Left);
        DockPanel.SetDock(_trailingStack, Dock.Right);
        _layoutDock.Add(_prefixHost);
        _layoutDock.Add(_trailingStack);
        _layoutDock.Add(_input);

        Content = _layoutDock;
        ApplyMetrics();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAutoComplete"/> class with placeholder text.
    /// </summary>
    /// <param name="placeholder">
    /// Input placeholder prompt.
    /// </param>
    public NaiveAutoComplete(string placeholder)
        : this()
    {
        Placeholder = placeholder;
    }

    /// <summary>
    /// Gets or sets the current input text value.
    /// </summary>
    public string Value
    {
        get => _input.Text;
        set
        {
            string normalized = value ?? string.Empty;
            if (string.Equals(_input.Text, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _suppressTextSync = true;
            _input.Text = normalized;
            _suppressTextSync = false;

            UpdateTrailingVisibility();
            ValueChanged?.Invoke(normalized);
            if (_isInputFocused || IsOpen)
            {
                RefreshSuggestions(openIfEligible: _isInputFocused);
            }
            else
            {
                RebuildResolvedEntries();
            }
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="Value"/> is empty.
    /// </summary>
    public string Placeholder
    {
        get => _input.Placeholder;
        set => _input.Placeholder = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the NaiveUI height and typography tier of the input.
    /// </summary>
    public NaiveSize InputSize
    {
        get => _inputSize;
        set
        {
            _inputSize = value;
            ApplyMetrics();
        }
    }

    /// <summary>
    /// Gets or sets the semantic validation status (<c>Default</c>, <c>Success</c>, <c>Warning</c>, or <c>Error</c>).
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
    /// Gets or sets a value indicating whether the input renders with pill-rounded corners.
    /// </summary>
    public bool IsRound
    {
        get => _isRound;
        set
        {
            _isRound = value;
            ApplyMetrics();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether an inline clear button appears when non-empty.
    /// </summary>
    public bool IsClearable
    {
        get => _isClearable;
        set
        {
            _isClearable = value;
            UpdateTrailingVisibility();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether an inline loading spinner is shown for asynchronous suggestion fetches.
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            _loadingSpinner.Show = value;
            _loadingSpinner.IsVisible = value;
            UpdateTrailingVisibility();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether selecting a suggestion blurs the input automatically.
    /// </summary>
    public bool BlurAfterSelect
    {
        get => _blurAfterSelect;
        set => _blurAfterSelect = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether selecting a suggestion clears <see cref="Value"/> afterwards.
    /// </summary>
    public bool ClearAfterSelect
    {
        get => _clearAfterSelect;
        set => _clearAfterSelect = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether static options are automatically case-insensitively filtered
    /// against <see cref="Value"/>.
    /// </summary>
    public bool FilterOptions
    {
        get => _filterOptions;
        set
        {
            _filterOptions = value;
            if (IsOpen)
            {
                RefreshSuggestions(openIfEligible: true);
            }
        }
    }

    /// <summary>
    /// Gets or sets the preferred floating dropdown menu placement relative to the input.
    /// </summary>
    public NaiveAutoCompletePlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>
    /// Gets or sets an optional leading prefix element rendered inside the left edge of the input frame.
    /// </summary>
    public Element? Prefix
    {
        get => _prefixHost.Content;
        set
        {
            _prefixHost.Content = value;
            _prefixHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional trailing suffix element rendered inside the right edge of the input frame.
    /// </summary>
    public Element? Suffix
    {
        get => _suffixHost.Content;
        set
        {
            _suffixHost.Content = value;
            _suffixHost.IsVisible = value is not null;
            UpdateTrailingVisibility();
        }
    }

    /// <summary>
    /// Gets or sets an optional predicate controlling whether the suggestion popup should show for the current
    /// <see cref="Value"/> (mirrors NaiveUI's <c>get-show</c>).
    /// </summary>
    public Func<string, bool>? GetShow
    {
        get => _getShow;
        set => _getShow = value;
    }

    /// <summary>
    /// Gets or sets an optional text formatter overriding the display label for each suggestion item.
    /// </summary>
    public Func<NaiveAutoCompleteOption, string>? RenderLabel
    {
        get => _renderLabel;
        set => _renderLabel = value;
    }

    /// <summary>
    /// Gets or sets an optional custom element factory rendering each suggestion row.
    /// </summary>
    public Func<NaiveAutoCompleteOption, bool, Element>? RenderOption
    {
        get => _renderOption;
        set => _renderOption = value;
    }

    /// <summary>
    /// Gets or sets optional empty-state text shown when no options match; when <c>null</c> (default), the menu stays
    /// hidden when zero options match, matching NaiveUI <c>n-auto-complete</c>.
    /// </summary>
    public string? EmptyText
    {
        get => _emptyText;
        set => _emptyText = value;
    }

    /// <summary>
    /// Gets or sets the maximum height of the floating dropdown list before scrolling activates.
    /// </summary>
    public double MaxDropdownHeight
    {
        get => _maxDropdownHeight;
        set => _maxDropdownHeight = Math.Max(80.0, value);
    }

    /// <summary>
    /// Gets a value indicating whether the suggestion dropdown is currently open.
    /// </summary>
    public bool IsOpen => _activePopup is not null;

    /// <summary>
    /// Gets the currently resolved selectable suggestions matching the active input value.
    /// </summary>
    public IReadOnlyList<NaiveAutoCompleteOption> FilteredOptions =>
        _resolvedEntries
            .Where(e => !e.IsGroupHeader && e.Option is not null)
            .Select(e => e.Option!)
            .ToList();

    /// <summary>
    /// Gets the index of the currently highlighted selectable option in <see cref="FilteredOptions"/>, or <c>-1</c>.
    /// </summary>
    public int HighlightedOptionIndex
    {
        get
        {
            if (_highlightedIndex < 0 || _highlightedIndex >= _resolvedEntries.Count)
            {
                return -1;
            }

            int optionIdx = 0;
            for (int i = 0; i < _resolvedEntries.Count; i++)
            {
                if (_resolvedEntries[i].IsGroupHeader)
                {
                    continue;
                }

                if (i == _highlightedIndex)
                {
                    return optionIdx;
                }

                optionIdx++;
            }

            return -1;
        }
    }

    /// <summary>
    /// Configures <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Initial or updated input text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetValue(string value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder prompt text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetSize(NaiveSize size)
    {
        InputSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRound"/> fluently.
    /// </summary>
    /// <param name="round">
    /// Whether to apply pill rounding.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete Round(bool round = true)
    {
        IsRound = round;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether to show an inline clear button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsLoading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether to show the inline loading indicator.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete Loading(bool loading = true)
    {
        IsLoading = loading;
        return this;
    }

    /// <summary>
    /// Configures <see cref="BlurAfterSelect"/> fluently.
    /// </summary>
    /// <param name="blur">
    /// Whether to blur the input after selecting an option.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete WithBlurAfterSelect(bool blur = true)
    {
        BlurAfterSelect = blur;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ClearAfterSelect"/> fluently.
    /// </summary>
    /// <param name="clear">
    /// Whether to clear the input value after selecting an option.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete WithClearAfterSelect(bool clear = true)
    {
        ClearAfterSelect = clear;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred dropdown placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetPlacement(NaiveAutoCompletePlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> fluently.
    /// </summary>
    /// <param name="prefix">
    /// Leading prefix element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetPrefix(Element? prefix)
    {
        Prefix = prefix;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> fluently.
    /// </summary>
    /// <param name="suffix">
    /// Trailing suffix element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetSuffix(Element? suffix)
    {
        Suffix = suffix;
        return this;
    }

    /// <summary>
    /// Configures <see cref="GetShow"/> fluently.
    /// </summary>
    /// <param name="predicate">
    /// Custom visibility predicate evaluated against the current input value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetGetShow(Func<string, bool>? predicate)
    {
        GetShow = predicate;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderLabel"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Custom text label formatter.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetRenderLabel(Func<NaiveAutoCompleteOption, string>? formatter)
    {
        RenderLabel = formatter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderOption"/> fluently.
    /// </summary>
    /// <param name="factory">
    /// Custom row element factory receiving the option and its active highlight state.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetRenderOption(Func<NaiveAutoCompleteOption, bool, Element>? factory)
    {
        RenderOption = factory;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EmptyText"/> fluently.
    /// </summary>
    /// <param name="emptyText">
    /// Optional empty-state label.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetEmptyText(string? emptyText)
    {
        EmptyText = emptyText;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FilterOptions"/> fluently.
    /// </summary>
    /// <param name="filter">
    /// Whether to apply built-in substring filtering to static options.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetFilterOptions(bool filter)
    {
        FilterOptions = filter;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable input and suggestions; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        _input.IsEnabled = !disabled;
        if (disabled)
        {
            Close();
        }

        UpdateTrailingVisibility();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Replaces the static suggestion list with string items where label and value are identical.
    /// </summary>
    /// <param name="options">
    /// String suggestion values.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetOptions(IEnumerable<string> options) =>
        SetOptions(options.Select(v => new NaiveAutoCompleteOption(v, v)));

    /// <summary>
    /// Replaces the static suggestion list with structured <see cref="NaiveAutoCompleteOption"/> items.
    /// </summary>
    /// <param name="options">
    /// Suggestion option sequence.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetOptions(IEnumerable<NaiveAutoCompleteOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<NaiveAutoCompleteOption> nextOptions = [.. options];
        _optionsProvider = null;
        _groupedOptionsProvider = null;
        _staticGroups.Clear();
        _staticOptions.Clear();
        _staticOptions.AddRange(nextOptions);
        RefreshSuggestions(openIfEligible: _isInputFocused || IsOpen);
        return this;
    }

    /// <summary>
    /// Replaces the static suggestions with grouped <see cref="NaiveAutoCompleteGroupOption"/> sections.
    /// </summary>
    /// <param name="groups">
    /// Option group sequence.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetGroupedOptions(IEnumerable<NaiveAutoCompleteGroupOption> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        List<NaiveAutoCompleteGroupOption> nextGroups = [.. groups];
        _optionsProvider = null;
        _groupedOptionsProvider = null;
        _staticOptions.Clear();
        _staticGroups.Clear();
        _staticGroups.AddRange(nextGroups);
        RefreshSuggestions(openIfEligible: _isInputFocused || IsOpen);
        return this;
    }

    /// <summary>
    /// Configures a dynamic suggestion generator evaluated whenever <see cref="Value"/> changes
    /// (ideal for email domain completion or asynchronous search results).
    /// </summary>
    /// <param name="provider">
    /// Delegate returning suggestion options for the current input value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetOptionsProvider(
        Func<string, IReadOnlyList<NaiveAutoCompleteOption>> provider
    )
    {
        _optionsProvider = provider;
        _groupedOptionsProvider = null;
        _staticOptions.Clear();
        _staticGroups.Clear();
        RefreshSuggestions(openIfEligible: _isInputFocused || IsOpen);
        return this;
    }

    /// <summary>
    /// Configures a dynamic grouped suggestion generator evaluated whenever <see cref="Value"/> changes.
    /// </summary>
    /// <param name="provider">
    /// Delegate returning grouped suggestions for the current input value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAutoComplete"/> instance.
    /// </returns>
    public NaiveAutoComplete SetGroupedOptionsProvider(
        Func<string, IReadOnlyList<NaiveAutoCompleteGroupOption>> provider
    )
    {
        _groupedOptionsProvider = provider;
        _optionsProvider = null;
        _staticOptions.Clear();
        _staticGroups.Clear();
        RefreshSuggestions(openIfEligible: _isInputFocused || IsOpen);
        return this;
    }

    /// <summary>
    /// Moves keyboard focus to the inner text box.
    /// </summary>
    public void FocusInput()
    {
        if (IsEffectivelyEnabled)
        {
            _input.Focus();
        }
    }

    /// <summary>
    /// Clears keyboard focus from the inner text box and closes the suggestion menu.
    /// </summary>
    public void BlurInput()
    {
        Window? window = _hostWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is not null && ReferenceEquals(window.FocusManager.FocusedElement, _input))
        {
            window.FocusManager.ClearFocus();
        }

        Close();
    }

    /// <summary>
    /// Opens the suggestion dropdown anchored to this control in the owning <see cref="Window"/>'s
    /// <see cref="OverlayLayer"/> when eligible suggestions exist.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window for headless tests or detached scenarios.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        RebuildResolvedEntries();
        if (!ShouldShowMenu())
        {
            Close();
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        if (_activePopup is not null && ReferenceEquals(_hostWindow, window))
        {
            UpdatePopupContents(window);
            return;
        }

        Close();

        double popupWidth = ComputePopupWidth();
        double innerWidth = popupWidth - 8.0;
        Element listContent = CreateMenuContent();
        double measuredHeight = MeasureMenuContentHeight(listContent, innerWidth);
        (Thickness finalMargin, double effectiveMaxHeight, bool opensUpward) = ComputePopupLayout(
            window,
            popupWidth,
            measuredHeight
        );

        ScrollViewer scrollViewer = new()
        {
            Width = innerWidth,
            MaxHeight = effectiveMaxHeight,
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Focusable = false,
            Content = listContent,
        };

        NaiveAutoCompletePopupSurface surface = new(scrollViewer)
        {
            Width = popupWidth,
            Padding = new Thickness(4, 5, 4, 5),
            Margin = finalMargin,
            Focusable = false,
        };

        _activeScrollViewer = scrollViewer;
        _activePopup = surface;
        _hostWindow = window;
        window.OverlayLayer.Add(surface);

        AnimatePopupReveal(surface, finalMargin, opensUpward);
        InvalidateVisual();
    }

    /// <summary>
    /// Closes the suggestion dropdown if currently open.
    /// </summary>
    public void Close()
    {
        StopOpenAnimation();
        if (_activePopup is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activePopup);
        _activePopup = null;
        _activeMenuList = null;
        _activeScrollViewer = null;
        _hostWindow = null;
        InvalidateVisual();
    }

    /// <summary>
    /// Programmatically selects <paramref name="option"/>, updating <see cref="Value"/>, raising
    /// <see cref="OptionSelected"/>, and applying <see cref="ClearAfterSelect"/> and <see cref="BlurAfterSelect"/>.
    /// </summary>
    /// <param name="option">
    /// Suggestion option to select.
    /// </param>
    public void SelectOption(NaiveAutoCompleteOption option)
    {
        if (!IsEffectivelyEnabled || option.Disabled)
        {
            return;
        }

        _selectingFromPopup = true;
        try
        {
            string nextValue = _clearAfterSelect ? string.Empty : option.Value;
            bool changed = !string.Equals(_input.Text, nextValue, StringComparison.Ordinal);

            _suppressTextSync = true;
            _input.Text = nextValue;
            _suppressTextSync = false;

            Close();
            UpdateTrailingVisibility();

            if (changed)
            {
                ValueChanged?.Invoke(nextValue);
            }

            OptionSelected?.Invoke(option);

            if (_blurAfterSelect)
            {
                BlurInput();
            }
            else if (Application.IsRunning && _isAttached)
            {
                _input.Focus();
                _input.MoveCaret(_input.Text.Length, false);
            }
        }
        finally
        {
            if (Application.IsRunning && _isAttached)
            {
                Application.Current.Dispatcher?.BeginInvoke(DispatcherPriority.Normal, () =>
                    _selectingFromPopup = false
                );
            }
            else
            {
                _selectingFromPopup = false;
            }
        }
    }

    /// <summary>
    /// Moves the active keyboard highlight forward (<paramref name="delta"/> &gt; 0) or backward
    /// (<paramref name="delta"/> &lt; 0), skipping group headers and disabled suggestions.
    /// </summary>
    /// <param name="delta">
    /// Step direction (<c>+1</c> for down, <c>-1</c> for up).
    /// </param>
    public void MoveHighlight(int delta)
    {
        if (_resolvedEntries.Count == 0)
        {
            RebuildResolvedEntries();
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
            NaiveAutoCompleteMenuEntry entry = _resolvedEntries[candidate];
            if (!entry.IsGroupHeader && entry.Option is { Disabled: false })
            {
                _highlightedIndex = candidate;
                SyncPopupHighlight(ensureVisible: true);
                return;
            }
        }

        _highlightedIndex = -1;
    }

    /// <summary>
    /// Tracks visual tree attachment and closes any open popup when detached.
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
        if (!_isAttached)
        {
            Close();
        }
    }

    /// <summary>
    /// Cleans up active popup overlays and animation clocks on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Refreshes border and frame colors when the active MewUI theme changes.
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
        InvalidateVisual();
        _activePopup?.InvalidateVisual();
    }

    /// <summary>
    /// Updates hover visual state and clear button visibility when the pointer enters the input frame.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        UpdateTrailingVisibility();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores default hover state and clear button visibility when the pointer leaves the input frame.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        UpdateTrailingVisibility();
        InvalidateVisual();
    }

    /// <summary>
    /// Redirects clicks on the outer input padding area to focus the inner text box and open suggestions.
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

        if (!_input.IsFocused)
        {
            _input.Focus();
        }
        else if (!IsOpen)
        {
            RefreshSuggestions(openIfEligible: true);
        }
    }

    /// <summary>
    /// Renders the unified NaiveUI input surface, focus ring, and status-aware 1px border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = _isRound ? rect.Height * 0.5 : metrics.BorderRadius;
        bool enabled = IsEffectivelyEnabled;

        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color accentBorder = ResolveAccentBorder(palette);
        Color border =
            !enabled ? palette.Divider
            : (_isInputFocused || IsOpen) ? accentBorder
            : IsMouseOver ? ResolveHoverBorder(palette)
            : _status is NaiveStatus.Warning or NaiveStatus.Error ? accentBorder
            : palette.Border;

        if (enabled && (_isInputFocused || IsOpen))
        {
            Rect focusRing = new(rect.X - 1.5, rect.Y - 1.5, rect.Width + 3.0, rect.Height + 3.0);
            double ringRadius = radius + 1.5;
            context.DrawRoundedRectangle(
                focusRing,
                ringRadius,
                ringRadius,
                accentBorder.WithAlpha(51),
                2.0,
                strokeInset: false
            );
        }

        context.FillRoundedRectangle(rect, radius, radius, bg);
        context.DrawRoundedRectangle(
            rect,
            radius,
            radius,
            border,
            metrics.BorderThickness,
            strokeInset: true
        );
    }

    /// <summary>
    /// Synchronizes height, font size, and horizontal padding with <see cref="InputSize"/> and <see cref="IsRound"/>.
    /// </summary>
    private void ApplyMetrics()
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double height = metrics.GetControlHeight(_inputSize);
        double fontSize = metrics.GetFontSize(_inputSize);
        Thickness pad = metrics.GetInputPadding(_inputSize, _isRound);

        Height = height;
        Padding = new Thickness(pad.Left, 0.0, pad.Right, 0.0);
        _input.FontSize = fontSize;
        _input.IsEnabled = IsEnabled;
    }

    /// <summary>
    /// Handles text changes emitted by the inner <see cref="TextBox"/>.
    /// </summary>
    /// <param name="text">
    /// Updated text value.
    /// </param>
    private void HandleInputTextChanged(string text)
    {
        if (_suppressTextSync)
        {
            return;
        }

        UpdateTrailingVisibility();
        ValueChanged?.Invoke(text);
        RefreshSuggestions(openIfEligible: _isInputFocused);
    }

    /// <summary>
    /// Handles focus arrival on the inner <see cref="TextBox"/>.
    /// </summary>
    private void HandleInputGotFocus()
    {
        _isInputFocused = true;
        UpdateTrailingVisibility();
        InvalidateVisual();
        InputFocused?.Invoke();
        RefreshSuggestions(openIfEligible: true);
    }

    /// <summary>
    /// Handles focus loss on the inner <see cref="TextBox"/>, deferring blur/close while a pointer click inside
    /// the suggestion popup is in flight so <see cref="OptionSelected"/> fires cleanly before any host unmounts this control.
    /// </summary>
    private void HandleInputLostFocus()
    {
        _isInputFocused = false;
        UpdateTrailingVisibility();
        InvalidateVisual();

        if (_selectingFromPopup)
        {
            return;
        }

        // Clicking an option inside the overlay fires LostFocus on the TextBox before OnMouseDown reaches the menu list.
        // Whenever the popup is open, defer Close() and InputBlurred so any in-flight popup click completes OptionSelected first.
        if (_activePopup is not null && Application.IsRunning && _isAttached)
        {
            Application.Current.Dispatcher?.BeginInvoke(DispatcherPriority.Normal, () =>
            {
                if (_selectingFromPopup || _isInputFocused || !_isAttached)
                {
                    return;
                }

                if (_activePopup?.IsMouseOver != true)
                {
                    Close();
                    InputBlurred?.Invoke();
                }
            });
            return;
        }

        InputBlurred?.Invoke();
        Close();
    }

    /// <summary>
    /// Handles keyboard navigation (<c>Down</c>, <c>Up</c>, <c>Enter</c>, <c>Escape</c>, <c>Tab</c>) inside the input.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    private void HandleInputKeyDown(KeyEventArgs e)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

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
                if (
                    IsOpen
                    && _highlightedIndex >= 0
                    && _highlightedIndex < _resolvedEntries.Count
                    && _resolvedEntries[_highlightedIndex].Option is { Disabled: false } selected
                )
                {
                    e.Handled = true;
                    SelectOption(selected);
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
        }
    }

    /// <summary>
    /// Clears the input value when the inline clear button is clicked.
    /// </summary>
    private void HandleClearClicked()
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        Value = string.Empty;
        Cleared?.Invoke();
        _input.Focus();
    }

    /// <summary>
    /// Recomputes matching suggestions and opens, updates, or closes the floating popup accordingly.
    /// </summary>
    /// <param name="openIfEligible">
    /// Whether to open the popup if it is currently closed and eligible to show.
    /// </param>
    private void RefreshSuggestions(bool openIfEligible)
    {
        RebuildResolvedEntries();

        if (!ShouldShowMenu())
        {
            Close();
            return;
        }

        if (IsOpen && _hostWindow is not null)
        {
            UpdatePopupContents(_hostWindow);
        }
        else if (openIfEligible)
        {
            Open();
        }
    }

    /// <summary>
    /// Evaluates configured static/dynamic options and groups into <see cref="_resolvedEntries"/>.
    /// </summary>
    private void RebuildResolvedEntries()
    {
        _resolvedEntries.Clear();
        string query = _input.Text ?? string.Empty;

        // Phase 1: Evaluate grouped providers/options if configured.
        if (_groupedOptionsProvider is not null)
        {
            IReadOnlyList<NaiveAutoCompleteGroupOption> groups = _groupedOptionsProvider(query)
                ?? [];
            AppendGroupEntries(groups, applyFilter: false, query);
        }
        else if (_staticGroups.Count > 0)
        {
            AppendGroupEntries(_staticGroups, applyFilter: _filterOptions, query);
        }
        // Phase 2: Evaluate flat dynamic provider or flat static options (preserving optional Group tags).
        else if (_optionsProvider is not null)
        {
            IReadOnlyList<NaiveAutoCompleteOption> dynamicOptions = _optionsProvider(query) ?? [];
            AppendFlatEntries(dynamicOptions, applyFilter: false, query);
        }
        else if (_staticOptions.Count > 0)
        {
            AppendFlatEntries(_staticOptions, applyFilter: _filterOptions, query);
        }

        // Default highlight to the first selectable enabled option.
        _highlightedIndex = FindFirstEnabledEntryIndex();
    }

    /// <summary>
    /// Appends grouped suggestions into <see cref="_resolvedEntries"/>, omitting empty groups after filtering.
    /// </summary>
    /// <param name="groups">
    /// Source option groups.
    /// </param>
    /// <param name="applyFilter">
    /// Whether to filter children against <paramref name="query"/>.
    /// </param>
    /// <param name="query">
    /// Current input text.
    /// </param>
    private void AppendGroupEntries(
        IReadOnlyList<NaiveAutoCompleteGroupOption> groups,
        bool applyFilter,
        string query
    )
    {
        foreach (NaiveAutoCompleteGroupOption group in groups)
        {
            List<NaiveAutoCompleteOption> matched = [];
            foreach (NaiveAutoCompleteOption child in group.Children)
            {
                if (!applyFilter || MatchesQuery(child, query))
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
                _resolvedEntries.Add(NaiveAutoCompleteMenuEntry.FromGroup(group.Label));
            }

            foreach (NaiveAutoCompleteOption item in matched)
            {
                _resolvedEntries.Add(NaiveAutoCompleteMenuEntry.FromOption(item));
            }
        }
    }

    /// <summary>
    /// Appends flat options into <see cref="_resolvedEntries"/>, synthesizing group headers when <see cref="NaiveAutoCompleteOption.Group"/> changes.
    /// </summary>
    /// <param name="options">
    /// Source flat options.
    /// </param>
    /// <param name="applyFilter">
    /// Whether to filter options against <paramref name="query"/>.
    /// </param>
    /// <param name="query">
    /// Current input text.
    /// </param>
    private void AppendFlatEntries(
        IReadOnlyList<NaiveAutoCompleteOption> options,
        bool applyFilter,
        string query
    )
    {
        string? lastGroup = null;
        foreach (NaiveAutoCompleteOption opt in options)
        {
            if (applyFilter && !MatchesQuery(opt, query))
            {
                continue;
            }

            if (
                !string.IsNullOrWhiteSpace(opt.Group)
                && !string.Equals(opt.Group, lastGroup, StringComparison.Ordinal)
            )
            {
                _resolvedEntries.Add(NaiveAutoCompleteMenuEntry.FromGroup(opt.Group));
                lastGroup = opt.Group;
            }

            _resolvedEntries.Add(NaiveAutoCompleteMenuEntry.FromOption(opt));
        }
    }

    /// <summary>
    /// Determines whether <paramref name="option"/> matches the current <paramref name="query"/> text.
    /// </summary>
    /// <param name="option">
    /// Candidate option.
    /// </param>
    /// <param name="query">
    /// Current input value.
    /// </param>
    /// <returns>
    /// <c>true</c> if the query is empty or contained case-insensitively in the label or value.
    /// </returns>
    private static bool MatchesQuery(NaiveAutoCompleteOption option, string query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return true;
        }

        return option.Label.Contains(query, StringComparison.OrdinalIgnoreCase)
            || option.Value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Evaluates <see cref="GetShow"/> and available entries to decide whether the popup should be displayed.
    /// </summary>
    /// <returns>
    /// <c>true</c> if the dropdown menu should be visible.
    /// </returns>
    private bool ShouldShowMenu()
    {
        string value = _input.Text ?? string.Empty;
        if (_getShow is not null && !_getShow(value))
        {
            return false;
        }

        return _resolvedEntries.Count > 0 || !string.IsNullOrWhiteSpace(_emptyText);
    }

    /// <summary>
    /// Updates the live popup surface dimensions, scroll bounds, and rendered entries without recreating the overlay.
    /// </summary>
    /// <param name="window">
    /// Owning window hosting the popup.
    /// </param>
    private void UpdatePopupContents(Window window)
    {
        if (_activePopup is null || _activeScrollViewer is null)
        {
            return;
        }

        double popupWidth = ComputePopupWidth();
        double innerWidth = popupWidth - 8.0;
        Element listContent = CreateMenuContent();
        double measuredHeight = MeasureMenuContentHeight(listContent, innerWidth);
        (Thickness margin, double effectiveMaxHeight, _) = ComputePopupLayout(
            window,
            popupWidth,
            measuredHeight
        );

        _activePopup.Width = popupWidth;
        _activeScrollViewer.Width = innerWidth;
        _activeScrollViewer.MaxHeight = effectiveMaxHeight;
        _activeScrollViewer.VerticalScroll = ScrollMode.Auto;
        _activeScrollViewer.Content = listContent;

        _activePopup.Margin = margin;
        _activePopup.InvalidateMeasure();
        _activePopup.InvalidateVisual();
    }

    /// <summary>
    /// Creates either the custom-element option stack or the fast stateless <see cref="NaiveAutoCompleteMenuList"/>.
    /// </summary>
    /// <returns>
    /// Content element placed inside the popup scroll viewer.
    /// </returns>
    private Element CreateMenuContent()
    {
        if (_resolvedEntries.Count == 0 && !string.IsNullOrWhiteSpace(_emptyText))
        {
            _activeMenuList = null;
            return new TextBlock
            {
                Text = _emptyText,
                FontSize = 13.0,
                Foreground = NaiveTheme.ResolvePalette(Theme).Text3,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 14, 12, 14),
            };
        }

        if (_renderOption is not null)
        {
            _activeMenuList = null;
            return BuildCustomOptionStack();
        }

        NaiveAutoCompleteMenuList list = new(
            [.. _resolvedEntries],
            _highlightedIndex,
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
    /// Builds a custom element row stack when <see cref="RenderOption"/> is provided.
    /// </summary>
    /// <returns>
    /// Vertical stack containing custom option rows and group headers.
    /// </returns>
    private StackPanel BuildCustomOptionStack()
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        StackPanel stack = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2.0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        for (int i = 0; i < _resolvedEntries.Count; i++)
        {
            NaiveAutoCompleteMenuEntry entry = _resolvedEntries[i];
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
            NaiveAutoCompleteOption option = entry.Option;
            bool isHighlighted = capturedIndex == _highlightedIndex;
            Element customChild = _renderOption!(option, isHighlighted);
            NaiveAutoCompleteCustomRowHost rowHost = new(
                customChild,
                option,
                isHighlighted,
                () => SelectOption(option),
                () => _highlightedIndex = capturedIndex
            );
            stack.Add(rowHost);
        }

        return stack;
    }

    /// <summary>
    /// Synchronizes the active keyboard highlight with the rendered menu list and scrolls it into view if needed.
    /// </summary>
    /// <param name="ensureVisible">
    /// Whether to adjust scroll offset so the highlighted row stays visible.
    /// </param>
    private void SyncPopupHighlight(bool ensureVisible)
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
        else if (_renderOption is not null && _hostWindow is not null)
        {
            UpdatePopupContents(_hostWindow);
        }
    }

    /// <summary>
    /// Finds the index of the first enabled selectable entry in <see cref="_resolvedEntries"/>.
    /// </summary>
    /// <returns>
    /// Entry index, or <c>-1</c> if none are enabled.
    /// </returns>
    private int FindFirstEnabledEntryIndex()
    {
        for (int i = 0; i < _resolvedEntries.Count; i++)
        {
            NaiveAutoCompleteMenuEntry entry = _resolvedEntries[i];
            if (!entry.IsGroupHeader && entry.Option is { Disabled: false })
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Updates visibility of the inline clear button and trailing container stack.
    /// </summary>
    private void UpdateTrailingVisibility()
    {
        bool showClear =
            _isClearable
            && !string.IsNullOrEmpty(_input.Text)
            && IsEffectivelyEnabled
            && (IsMouseOver || _isInputFocused);
        _clearButton.IsVisible = showClear;
        _trailingStack.IsVisible = showClear || _isLoading || _suffixHost.Content is not null;
    }

    /// <summary>
    /// Computes the popup width matching the input width (with a clean 160 DIP minimum).
    /// </summary>
    /// <returns>
    /// Popup width in DIPs.
    /// </returns>
    private double ComputePopupWidth() => Math.Max(160.0, Bounds.Width > 0 ? Bounds.Width : 240.0);

    /// <summary>
    /// Measures the actual desired height of <paramref name="content"/> with a headless fallback to
    /// <see cref="ComputeEntriesHeight"/> when no graphics factory is registered.
    /// </summary>
    /// <param name="content">
    /// Menu content element to measure.
    /// </param>
    /// <param name="innerWidth">
    /// Available inner popup width in DIPs.
    /// </param>
    /// <returns>
    /// Measured menu content height in DIPs.
    /// </returns>
    private double MeasureMenuContentHeight(Element content, double innerWidth)
    {
        try
        {
            content.Measure(new Size(Math.Max(1.0, innerWidth), double.PositiveInfinity));
            if (content.DesiredSize.Height > 0.0)
            {
                return Math.Ceiling(content.DesiredSize.Height);
            }
        }
        catch (InvalidOperationException)
        {
            // Headless unit test without graphics backend: fall back to row-count height estimate.
        }

        return ComputeEntriesHeight();
    }

    /// <summary>
    /// Estimates total vertical height of all current popup entries in DIPs.
    /// </summary>
    /// <returns>
    /// Total menu content height in DIPs.
    /// </returns>
    private double ComputeEntriesHeight()
    {
        if (_resolvedEntries.Count == 0)
        {
            return 46.0;
        }

        double total = 0.0;
        foreach (NaiveAutoCompleteMenuEntry entry in _resolvedEntries)
        {
            total += entry.IsGroupHeader
                ? NaiveAutoCompleteMenuList.GroupHeaderHeight
                : NaiveAutoCompleteMenuList.ItemHeight;
        }

        return Math.Max(NaiveAutoCompleteMenuList.ItemHeight, total);
    }

    /// <summary>
    /// Computes anchored top-left overlay placement and viewport-clamped maximum list height respecting
    /// <see cref="Placement"/> and automatic upward/downward flipping.
    /// </summary>
    /// <param name="window">
    /// Hosting window.
    /// </param>
    /// <param name="popupWidth">
    /// Popup width in DIPs.
    /// </param>
    /// <param name="contentHeight">
    /// Measured menu content height in DIPs.
    /// </param>
    /// <returns>
    /// Tuple of final margin, effective maximum scroll-viewport height, and whether the popup opens upward.
    /// </returns>
    private (Thickness Margin, double EffectiveMaxHeight, bool OpensUpward) ComputePopupLayout(
        Window window,
        double popupWidth,
        double contentHeight
    )
    {
        Rect a = Bounds;
        double maxW = window.ClientSize.Width > 0.0 ? window.ClientSize.Width : 1024.0;
        double maxH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;

        bool alignEnd =
            _placement is NaiveAutoCompletePlacement.BottomEnd or NaiveAutoCompletePlacement.TopEnd;
        bool preferTop =
            _placement is NaiveAutoCompletePlacement.TopStart or NaiveAutoCompletePlacement.TopEnd;

        double desiredLeft = alignEnd ? a.Right - popupWidth : a.X;
        double left = Math.Clamp(desiredLeft, 8.0, Math.Max(8.0, maxW - popupWidth - 8.0));

        const double gap = 4.0;
        const double chromeVertical = 10.0;
        double desiredTotalHeight = Math.Min(_maxDropdownHeight, contentHeight) + chromeVertical;
        double spaceBelow = Math.Max(0.0, maxH - (a.Bottom + gap) - 8.0);
        double spaceAbove = Math.Max(0.0, a.Y - gap - 8.0);

        bool opensUpward = preferTop
            ? (spaceAbove >= desiredTotalHeight || spaceAbove >= spaceBelow)
            : (spaceBelow < desiredTotalHeight && spaceAbove > spaceBelow);

        double availableSpace = opensUpward ? spaceAbove : spaceBelow;
        double effectiveMaxHeight = Math.Clamp(
            availableSpace - chromeVertical,
            68.0,
            _maxDropdownHeight
        );
        double actualPopupHeight = Math.Min(effectiveMaxHeight, contentHeight) + chromeVertical;

        double top = opensUpward
            ? Math.Max(8.0, a.Y - actualPopupHeight - gap)
            : Math.Min(a.Bottom + gap, Math.Max(8.0, maxH - actualPopupHeight - 8.0));

        return (new Thickness(left, top, 0, 0), effectiveMaxHeight, opensUpward);
    }

    /// <summary>
    /// Runs a subtle 140ms VSync slide-in animation when opening the suggestion dropdown.
    /// </summary>
    /// <param name="surface">
    /// Popup surface to animate.
    /// </param>
    /// <param name="finalMargin">
    /// Target resting margin.
    /// </param>
    /// <param name="opensUpward">
    /// Whether the popup opens above the input.
    /// </param>
    private void AnimatePopupReveal(
        NaiveAutoCompletePopupSurface surface,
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
    /// Stops and clears the active popup reveal animation clock if running.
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
}

/// <summary>
/// Internal flattened menu row representing either a group section header or a selectable suggestion option.
/// </summary>
/// <param name="IsGroupHeader">
/// <c>true</c> for non-selectable group header rows; <c>false</c> for selectable options.
/// </param>
/// <param name="GroupLabel">
/// Group header text when <paramref name="IsGroupHeader"/> is <c>true</c>.
/// </param>
/// <param name="Option">
/// Option payload when <paramref name="IsGroupHeader"/> is <c>false</c>.
/// </param>
internal readonly record struct NaiveAutoCompleteMenuEntry(
    bool IsGroupHeader,
    string? GroupLabel,
    NaiveAutoCompleteOption? Option
)
{
    /// <summary>
    /// Creates a group header entry.
    /// </summary>
    /// <param name="label">
    /// Group header text.
    /// </param>
    /// <returns>
    /// A group header <see cref="NaiveAutoCompleteMenuEntry"/>.
    /// </returns>
    internal static NaiveAutoCompleteMenuEntry FromGroup(string label) => new(true, label, null);

    /// <summary>
    /// Creates a selectable option entry.
    /// </summary>
    /// <param name="option">
    /// Suggestion option.
    /// </param>
    /// <returns>
    /// An option <see cref="NaiveAutoCompleteMenuEntry"/>.
    /// </returns>
    internal static NaiveAutoCompleteMenuEntry FromOption(NaiveAutoCompleteOption option) =>
        new(false, null, option);
}

/// <summary>
/// Opaque elevated popup card surface hosting the <see cref="NaiveAutoComplete"/> suggestion list.
/// </summary>
internal sealed class NaiveAutoCompletePopupSurface : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAutoCompletePopupSurface"/> class.
    /// </summary>
    /// <param name="content">
    /// Inner scroll viewer and suggestion list.
    /// </param>
    internal NaiveAutoCompletePopupSurface(Element content)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Focusable = false;
        Content = content;
    }

    /// <summary>
    /// Renders the opaque NaiveUI popover surface, drop shadow, and subtle Dark Mode hairline outline.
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
/// Stateless high-performance suggestion list renderer supporting group headers, keyboard/pointer highlighting,
/// disabled dimming, and custom label formatting without mutating font properties during render.
/// </summary>
internal sealed class NaiveAutoCompleteMenuList : Control
{
    /// <summary>
    /// Standard suggestion option row height in DIPs matching NaiveUI (<c>34px</c>).
    /// </summary>
    internal const double ItemHeight = 34.0;

    /// <summary>
    /// Group section header row height in DIPs (<c>28px</c>).
    /// </summary>
    internal const double GroupHeaderHeight = 28.0;

    /// <summary>
    /// Entries rendered by this suggestion list.
    /// </summary>
    private readonly IReadOnlyList<NaiveAutoCompleteMenuEntry> _entries;

    /// <summary>
    /// Optional label formatter override.
    /// </summary>
    private readonly Func<NaiveAutoCompleteOption, string>? _renderLabel;

    /// <summary>
    /// Callback invoked when an enabled suggestion row is clicked.
    /// </summary>
    private readonly Action<NaiveAutoCompleteOption> _onSelect;

    /// <summary>
    /// Callback notifying the owner control when pointer hover updates the active highlight index.
    /// </summary>
    private readonly Action<int> _onHighlightChanged;

    /// <summary>
    /// Cached local hit rectangles aligned with <see cref="_entries"/>.
    /// </summary>
    private readonly List<Rect> _entryRects = [];

    /// <summary>
    /// Currently highlighted entry index, or <c>-1</c>.
    /// </summary>
    private int _highlightedIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAutoCompleteMenuList"/> class.
    /// </summary>
    /// <param name="entries">
    /// Flattened group headers and selectable suggestion options.
    /// </param>
    /// <param name="initialHighlight">
    /// Initially highlighted entry index.
    /// </param>
    /// <param name="renderLabel">
    /// Optional label formatter override.
    /// </param>
    /// <param name="onSelect">
    /// Callback invoked on option click.
    /// </param>
    /// <param name="onHighlightChanged">
    /// Callback invoked when hover highlight changes.
    /// </param>
    internal NaiveAutoCompleteMenuList(
        IReadOnlyList<NaiveAutoCompleteMenuEntry> entries,
        int initialHighlight,
        Func<NaiveAutoCompleteOption, string>? renderLabel,
        Action<NaiveAutoCompleteOption> onSelect,
        Action<int> onHighlightChanged
    )
    {
        _entries = entries;
        _highlightedIndex = initialHighlight;
        _renderLabel = renderLabel;
        _onSelect = onSelect;
        _onHighlightChanged = onHighlightChanged;
        Focusable = false;
        FontSize = 14.0;
    }

    /// <summary>
    /// Updates the highlighted row index and repaints the list.
    /// </summary>
    /// <param name="index">
    /// New highlighted entry index.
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
    /// Computes the vertical top and bottom offsets of entry <paramref name="index"/> in DIPs.
    /// </summary>
    /// <param name="index">
    /// Target entry index.
    /// </param>
    /// <returns>
    /// Tuple of top and bottom Y coordinates relative to the list top.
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
    /// Measures total height across all group headers and suggestion rows.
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
            !double.IsNaN(Width) ? Width
            : !double.IsInfinity(availableSize.Width) && availableSize.Width > 0
                ? availableSize.Width
            : 200.0;
        double totalHeight = 0.0;
        foreach (NaiveAutoCompleteMenuEntry entry in _entries)
        {
            totalHeight += entry.IsGroupHeader ? GroupHeaderHeight : ItemHeight;
        }

        return new Size(width, Math.Max(ItemHeight, totalHeight));
    }

    /// <summary>
    /// Renders group headers, active highlight pills, and suggestion option labels via stateless <see cref="NaiveTextDrawing"/>.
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

            NaiveAutoCompleteMenuEntry entry = _entries[i];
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

            NaiveAutoCompleteOption option = entry.Option!;
            Rect drawRect = new(Bounds.X, Bounds.Y + localRect.Y, Bounds.Width, ItemHeight);

            if (i == _highlightedIndex && !option.Disabled)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
            }

            Color fg = option.Disabled ? palette.TextDisabled : palette.Text2;
            string display = _renderLabel is not null ? _renderLabel(option) : option.Label;
            Rect textRect = new(
                drawRect.X + 10.0,
                drawRect.Y,
                Math.Max(0.0, drawRect.Width - 20.0),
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
                fontWeight: FontWeight.Normal,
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
    /// Updates the active highlight row and hand cursor as the pointer moves over suggestions.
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
    /// Selects the clicked suggestion option immediately on left mouse down.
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
/// Interactive wrapper row hosting custom user-rendered elements when <see cref="NaiveAutoComplete.RenderOption"/> is set.
/// </summary>
internal sealed class NaiveAutoCompleteCustomRowHost : UserControl
{
    /// <summary>
    /// Underlying suggestion option.
    /// </summary>
    private readonly NaiveAutoCompleteOption _option;

    /// <summary>
    /// Callback invoked when clicked.
    /// </summary>
    private readonly Action _onSelect;

    /// <summary>
    /// Callback invoked on pointer hover.
    /// </summary>
    private readonly Action _onHover;

    /// <summary>
    /// Whether this row is highlighted via keyboard or hover.
    /// </summary>
    private bool _isHighlighted;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAutoCompleteCustomRowHost"/> class.
    /// </summary>
    /// <param name="child">
    /// Custom element rendered inside the row.
    /// </param>
    /// <param name="option">
    /// Suggestion option represented by this row.
    /// </param>
    /// <param name="isHighlighted">
    /// Initial highlight state.
    /// </param>
    /// <param name="onSelect">
    /// Selection callback.
    /// </param>
    /// <param name="onHover">
    /// Hover highlight callback.
    /// </param>
    internal NaiveAutoCompleteCustomRowHost(
        Element child,
        NaiveAutoCompleteOption option,
        bool isHighlighted,
        Action onSelect,
        Action onHover
    )
    {
        _option = option;
        _isHighlighted = isHighlighted;
        _onSelect = onSelect;
        _onHover = onHover;
        Focusable = false;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(10, 6, 10, 6);
        Cursor = option.Disabled ? null : CursorType.Hand;
        Content = child;
    }

    /// <summary>
    /// Paints the NaiveUI hover highlight pill behind the custom child content.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (!_option.Disabled && (_isHighlighted || IsMouseOver))
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            context.FillRoundedRectangle(Bounds, 3.0, 3.0, palette.HoverBackground);
        }
    }

    /// <summary>
    /// Updates highlight feedback when the pointer enters the custom row.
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
    /// Clears pointer hover highlight when leaving the custom row.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isHighlighted = false;
        InvalidateVisual();
    }

    /// <summary>
    /// Selects the underlying suggestion when left-clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!_option.Disabled && e.Button == MouseButton.Left)
        {
            e.Handled = true;
            _onSelect();
        }
    }
}

/// <summary>
/// Compact non-focusable inline clear button (<c>×</c>) rendered inside <see cref="NaiveAutoComplete"/>.
/// </summary>
internal sealed class NaiveAutoCompleteClearButton : Control
{
    /// <summary>
    /// Callback invoked when the clear button is clicked.
    /// </summary>
    private readonly Action _onClick;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAutoCompleteClearButton"/> class.
    /// </summary>
    /// <param name="onClick">
    /// Clear action callback.
    /// </param>
    internal NaiveAutoCompleteClearButton(Action onClick)
    {
        _onClick = onClick;
        Width = 16.0;
        Height = 16.0;
        Focusable = false;
        VerticalAlignment = VerticalAlignment.Center;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Renders a compact circular tinted clear button with a crisp close glyph.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Rect rect = Bounds;
        double radius = rect.Height * 0.5;
        Color circleColor = IsMouseOver ? palette.Text3 : palette.Text3.WithAlpha(150);
        context.FillRoundedRectangle(rect, radius, radius, circleColor);

        double glyphSize = 10.0;
        Rect iconRect = new(
            rect.X + (rect.Width - glyphSize) * 0.5,
            rect.Y + (rect.Height - glyphSize) * 0.5,
            glyphSize,
            glyphSize
        );
        Color glyphColor = palette.IsDark ? Color.FromHex("#18181C") : Color.FromHex("#FFFFFF");
        NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, glyphColor);
    }

    /// <summary>
    /// Repaints hover state on mouse enter.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores idle state on mouse leave.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Triggers the clear callback on left mouse down without stealing focus from the text box.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButton.Left)
        {
            e.Handled = true;
            _onClick();
        }
    }
}
