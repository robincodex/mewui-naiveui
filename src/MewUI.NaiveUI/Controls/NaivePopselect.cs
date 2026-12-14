using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI lightweight popup option selector built on <see cref="NaivePopoverSurface"/> and <see cref="OverlayLayer"/>.
/// </summary>
/// <remarks>
/// Mirrors <c>n-popselect</c> from NaiveUI (<see href="https://www.naiveui.com/zh-CN/components/popselect"/>) with
/// single and multiple selection, grouped options, size tiers, scrollable overflow menu, directional pointer arrow,
/// 12-way anchor placement, <see cref="FormatLabel"/> / <see cref="RenderLabel"/> customization,
/// <c>#header</c> / <c>#action</c> / <c>#empty</c> slots, and keyboard navigation.
/// </remarks>
public class NaivePopselect : UserControl
{
    /// <summary>
    /// Represents a flattened row inside the popselect menu (either a group heading or a selectable option).
    /// </summary>
    /// <param name="IsGroupHeader">
    /// Whether this entry is a non-selectable group header row.
    /// </param>
    /// <param name="GroupLabel">
    /// Group header text when <paramref name="IsGroupHeader"/> is <c>true</c>.
    /// </param>
    /// <param name="Option">
    /// Selectable option when <paramref name="IsGroupHeader"/> is <c>false</c>.
    /// </param>
    /// <param name="ShowTopDivider">
    /// Whether to draw a subtle horizontal hairline above this group header.
    /// </param>
    internal sealed record MenuEntry(
        bool IsGroupHeader,
        string? GroupLabel,
        NaiveSelectOption? Option,
        bool ShowTopDivider
    );

    /// <summary>
    /// Flat option list when <see cref="_groups"/> is empty.
    /// </summary>
    private readonly List<NaiveSelectOption> _options = [];

    /// <summary>
    /// Grouped option sections mirroring NaiveUI's <c>SelectGroupOption</c>.
    /// </summary>
    private readonly List<NaiveSelectGroupOption> _groups = [];

    /// <summary>
    /// Ordered multi-selection values when <see cref="Multiple"/> is <c>true</c>.
    /// </summary>
    private readonly List<string> _selectedValues = [];

    /// <summary>
    /// Fast lookup set mirroring <see cref="_selectedValues"/>.
    /// </summary>
    private readonly HashSet<string> _selectedSet = new(StringComparer.Ordinal);

    /// <summary>
    /// Currently mounted overlay backdrop when the popselect menu is open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Active floating card surface.
    /// </summary>
    private NaivePopoverSurface? _activeSurface;

    /// <summary>
    /// Active stateless option list control when default rendering is active.
    /// </summary>
    private NaivePopselectMenuList? _activeMenuList;

    /// <summary>
    /// Active custom row controls when <see cref="RenderLabel"/> is used.
    /// </summary>
    private List<NaivePopselectCustomRow>? _activeCustomRows;

    /// <summary>
    /// Active scroll viewer hosting scrollable menu items.
    /// </summary>
    private ScrollViewer? _activeScrollViewer;

    /// <summary>
    /// Single-slot host wrapping <see cref="HeaderContent"/> for clean detachment on close.
    /// </summary>
    private ContentControl? _headerHost;

    /// <summary>
    /// Single-slot host wrapping <see cref="ActionContent"/> for clean detachment on close.
    /// </summary>
    private ContentControl? _actionHost;

    /// <summary>
    /// Single-slot host wrapping <see cref="EmptyContent"/> for clean detachment on close.
    /// </summary>
    private ContentControl? _emptyHost;

    /// <summary>
    /// Host window currently owning <see cref="_activeOverlay"/>.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Pending hover-enter open delay timer.
    /// </summary>
    private DispatcherTimer? _openTimer;

    /// <summary>
    /// Pending hover-leave close grace timer.
    /// </summary>
    private DispatcherTimer? _closeTimer;

    /// <summary>
    /// Whether the pointer is currently over the wrapped trigger element.
    /// </summary>
    private bool _isPointerOverTrigger;

    /// <summary>
    /// Whether the pointer is currently over the floating menu surface.
    /// </summary>
    private bool _isPointerOverSurface;

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private string? _value;

    /// <summary>
    /// Backing field for <see cref="Multiple"/>.
    /// </summary>
    private bool _multiple;

    /// <summary>
    /// Backing field for <see cref="Size"/>.
    /// </summary>
    private NaiveSize _size = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Trigger"/>.
    /// </summary>
    private NaivePopoverTrigger _trigger = NaivePopoverTrigger.Click;

    /// <summary>
    /// Backing field for <see cref="Placement"/>.
    /// </summary>
    private NaivePopoverPlacement _placement = NaivePopoverPlacement.Bottom;

    /// <summary>
    /// Backing field for <see cref="ResolvedPlacement"/>.
    /// </summary>
    private NaivePopoverPlacement _resolvedPlacement = NaivePopoverPlacement.Bottom;

    /// <summary>
    /// Backing field for <see cref="ShowArrow"/>.
    /// </summary>
    private bool _showArrow = true;

    /// <summary>
    /// Backing field for <see cref="Scrollable"/>.
    /// </summary>
    private bool _scrollable;

    /// <summary>
    /// Backing field for <see cref="MaxMenuHeight"/>.
    /// </summary>
    private double _maxMenuHeight = 240.0;

    /// <summary>
    /// Backing field for <see cref="MinMenuWidth"/>.
    /// </summary>
    private double _minMenuWidth = 148.0;

    /// <summary>
    /// Backing field for <see cref="ShowCheckmark"/>.
    /// </summary>
    private bool _showCheckmark = true;

    /// <summary>
    /// Backing field for <see cref="Disabled"/>.
    /// </summary>
    private bool _disabled;

    /// <summary>
    /// Backing field for <see cref="KeepAliveOnHover"/>.
    /// </summary>
    private bool _keepAliveOnHover = true;

    /// <summary>
    /// Backing field for <see cref="Delay"/>.
    /// </summary>
    private int _delay = 100;

    /// <summary>
    /// Backing field for <see cref="Duration"/>.
    /// </summary>
    private int _duration = 100;

    /// <summary>
    /// Explicit custom empty-state text override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customEmptyText;

    /// <summary>
    /// Currently highlighted entry index for keyboard navigation in custom-row mode.
    /// </summary>
    private int _keyboardIndex = -1;

    /// <summary>
    /// Raised in single-select mode whenever <see cref="Value"/> changes.
    /// </summary>
    public event Action<string?, NaiveSelectOption?>? ValueChanged;

    /// <summary>
    /// Raised in multiple-select mode whenever <see cref="SelectedValues"/> changes.
    /// </summary>
    public event Action<IReadOnlyList<string>>? SelectedValuesChanged;

    /// <summary>
    /// Raised whenever the popup menu opens (<c>true</c>) or closes (<c>false</c>).
    /// </summary>
    public event Action<bool>? ShowChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopselect"/> class.
    /// </summary>
    public NaivePopselect()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopselect"/> class wrapping a trigger element and options.
    /// </summary>
    /// <param name="target">
    /// Trigger control that opens the popselect menu.
    /// </param>
    /// <param name="options">
    /// Initial selectable options.
    /// </param>
    /// <param name="trigger">
    /// Interaction trigger mode (defaults to <see cref="NaivePopoverTrigger.Click"/>).
    /// </param>
    public NaivePopselect(
        Element target,
        IEnumerable<NaiveSelectOption>? options = null,
        NaivePopoverTrigger trigger = NaivePopoverTrigger.Click
    )
        : this()
    {
        _trigger = trigger;
        if (options is not null)
        {
            _options.AddRange(options);
        }

        Target = target;
    }

    /// <summary>
    /// Gets or sets the trigger element that opens the popselect menu.
    /// </summary>
    public Element? Target
    {
        get => Content;
        set
        {
            DetachTargetHandlers(Content);
            Content = value;
            AttachTargetHandlers(value);
        }
    }

    /// <summary>
    /// Gets the flat selectable options configured via <see cref="SetOptions"/>.
    /// </summary>
    public IReadOnlyList<NaiveSelectOption> Options => _options;

    /// <summary>
    /// Gets the grouped option sections configured via <see cref="SetGroups"/>.
    /// </summary>
    public IReadOnlyList<NaiveSelectGroupOption> Groups => _groups;

    /// <summary>
    /// Gets or sets a value indicating whether multiple options can be selected simultaneously.
    /// </summary>
    public bool Multiple
    {
        get => _multiple;
        set => _multiple = value;
    }

    /// <summary>
    /// Gets or sets the currently selected option value in single-select mode.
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
            RefreshActiveMenuVisuals();
        }
    }

    /// <summary>
    /// Gets the resolved <see cref="NaiveSelectOption"/> corresponding to <see cref="Value"/>, or <c>null</c>.
    /// </summary>
    public NaiveSelectOption? SelectedOption => _value is null ? null : FindOptionByValue(_value);

    /// <summary>
    /// Gets the currently selected values in multiple-select mode.
    /// </summary>
    public IReadOnlyList<string> SelectedValues => _selectedValues;

    /// <summary>
    /// Gets or sets the menu density size tier (defaults to <see cref="NaiveSize.Medium"/>).
    /// </summary>
    public NaiveSize Size
    {
        get => _size;
        set => _size = value;
    }

    /// <summary>
    /// Gets or sets the trigger interaction mode (defaults to <see cref="NaivePopoverTrigger.Click"/>).
    /// </summary>
    public NaivePopoverTrigger Trigger
    {
        get => _trigger;
        set => _trigger = value;
    }

    /// <summary>
    /// Gets or sets the preferred 12-way anchor placement (defaults to <see cref="NaivePopoverPlacement.Bottom"/>).
    /// </summary>
    public NaivePopoverPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>
    /// Gets the most recently resolved placement after automatic viewport-edge flipping.
    /// </summary>
    public NaivePopoverPlacement ResolvedPlacement => _resolvedPlacement;

    /// <summary>
    /// Gets or sets a value indicating whether a directional arrow points toward the trigger (defaults to <c>true</c>).
    /// </summary>
    public bool ShowArrow
    {
        get => _showArrow;
        set => _showArrow = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the option menu wraps inside a vertical <see cref="ScrollViewer"/> constrained by <see cref="MaxMenuHeight"/>.
    /// </summary>
    public bool Scrollable
    {
        get => _scrollable;
        set => _scrollable = value;
    }

    /// <summary>
    /// Gets or sets the maximum menu viewport height in DIPs when <see cref="Scrollable"/> is enabled (defaults to <c>240</c>).
    /// </summary>
    public double MaxMenuHeight
    {
        get => _maxMenuHeight;
        set => _maxMenuHeight = Math.Max(80.0, value);
    }

    /// <summary>
    /// Gets or sets the minimum popup width in DIPs (defaults to <c>148</c>).
    /// </summary>
    public double MinMenuWidth
    {
        get => _minMenuWidth;
        set => _minMenuWidth = Math.Max(80.0, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether selected options render a trailing checkmark icon (defaults to <c>true</c>).
    /// </summary>
    public bool ShowCheckmark
    {
        get => _showCheckmark;
        set => _showCheckmark = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether opening the popselect menu is disabled.
    /// </summary>
    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            if (value)
            {
                Close();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hovering over the floating menu surface keeps it open in hover mode.
    /// </summary>
    public bool KeepAliveOnHover
    {
        get => _keepAliveOnHover;
        set => _keepAliveOnHover = value;
    }

    /// <summary>
    /// Gets or sets the hover-enter delay in milliseconds (defaults to <c>100</c>).
    /// </summary>
    public int Delay
    {
        get => _delay;
        set => _delay = Math.Max(0, value);
    }

    /// <summary>
    /// Gets or sets the hover-leave grace duration in milliseconds (defaults to <c>100</c>).
    /// </summary>
    public int Duration
    {
        get => _duration;
        set => _duration = Math.Max(0, value);
    }

    /// <summary>
    /// Gets or sets an optional text formatter transforming each option's display label in the default stateless renderer.
    /// </summary>
    public Func<NaiveSelectOption, string>? FormatLabel { get; set; }

    /// <summary>
    /// Gets or sets a custom option row renderer mirroring NaiveUI's <c>render-label</c> prop.
    /// </summary>
    public Func<NaiveSelectOption, Element>? RenderLabel { get; set; }

    /// <summary>
    /// Gets or sets custom content rendered above the options list (<c>#header</c> slot).
    /// </summary>
    public Element? HeaderContent { get; set; }

    /// <summary>
    /// Gets or sets custom content rendered below the options list (<c>#action</c> slot).
    /// </summary>
    public Element? ActionContent { get; set; }

    /// <summary>
    /// Gets or sets custom empty-state content displayed when no options exist (<c>#empty</c> slot).
    /// </summary>
    public Element? EmptyContent { get; set; }

    /// <summary>
    /// Gets or sets the fallback empty-state text shown when <see cref="EmptyContent"/> is <c>null</c>
    /// (defaults to <see cref="NaiveLocale.NoData"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string EmptyText
    {
        get => _customEmptyText ?? NaiveI18n.Current.NoData;
        set => _customEmptyText = value ?? string.Empty;
    }

    /// <summary>
    /// Gets a value indicating whether the popselect menu is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Gets the active surface arrow edge for internal diagnostics and unit tests.
    /// </summary>
    internal NaivePopoverArrowSide ActiveArrowSide =>
        _activeSurface?.ArrowSide ?? NaivePopoverArrowSide.None;

    /// <summary>
    /// Replaces flat options (clearing any prior grouped sections) fluently.
    /// </summary>
    /// <param name="options">
    /// Selectable options collection.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetOptions(IEnumerable<NaiveSelectOption> options)
    {
        List<NaiveSelectOption> nextOptions = options is not null ? [.. options] : [];
        _groups.Clear();
        _options.Clear();
        _options.AddRange(nextOptions);

        return this;
    }

    /// <summary>
    /// Replaces grouped option sections (clearing any prior flat options) fluently.
    /// </summary>
    /// <param name="groups">
    /// Grouped option sections.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetGroups(IEnumerable<NaiveSelectGroupOption> groups)
    {
        List<NaiveSelectGroupOption> nextGroups = groups is not null ? [.. groups] : [];
        _options.Clear();
        _groups.Clear();
        _groups.AddRange(nextGroups);

        return this;
    }

    /// <summary>
    /// Sets <see cref="Multiple"/> fluently.
    /// </summary>
    /// <param name="multiple">
    /// Whether multiple selection is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetMultiple(bool multiple = true)
    {
        Multiple = multiple;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Selected single value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetValue(string? value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Replaces <see cref="SelectedValues"/> fluently.
    /// </summary>
    /// <param name="values">
    /// Selected values for multiple mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetSelectedValues(IEnumerable<string> values)
    {
        List<string> nextValues = [];
        HashSet<string> nextSet = new(StringComparer.Ordinal);
        if (values is not null)
        {
            foreach (string v in values)
            {
                if (nextSet.Add(v))
                {
                    nextValues.Add(v);
                }
            }
        }

        _selectedValues.Clear();
        _selectedSet.Clear();
        for (int i = 0; i < nextValues.Count; i++)
        {
            string v = nextValues[i];
            _selectedSet.Add(v);
            _selectedValues.Add(v);
        }

        RefreshActiveMenuVisuals();
        return this;
    }

    /// <summary>
    /// Sets <see cref="Size"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Option row density tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetSize(NaiveSize size)
    {
        Size = size;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Trigger"/> fluently.
    /// </summary>
    /// <param name="trigger">
    /// Trigger interaction mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetTrigger(NaivePopoverTrigger trigger)
    {
        Trigger = trigger;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Preferred 12-way placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetPlacement(NaivePopoverPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ShowArrow"/> fluently.
    /// </summary>
    /// <param name="showArrow">
    /// Whether to display the directional pointer arrow.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetShowArrow(bool showArrow)
    {
        ShowArrow = showArrow;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Scrollable"/> and optional <see cref="MaxMenuHeight"/> fluently.
    /// </summary>
    /// <param name="scrollable">
    /// Whether the options list scrolls vertically.
    /// </param>
    /// <param name="maxHeight">
    /// Optional explicit max viewport height in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetScrollable(bool scrollable = true, double? maxHeight = null)
    {
        Scrollable = scrollable;
        if (maxHeight.HasValue)
        {
            MaxMenuHeight = maxHeight.Value;
        }

        return this;
    }

    /// <summary>
    /// Sets <see cref="MinMenuWidth"/> fluently.
    /// </summary>
    /// <param name="minWidth">
    /// Minimum menu width in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetMinMenuWidth(double minWidth)
    {
        MinMenuWidth = minWidth;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ShowCheckmark"/> fluently.
    /// </summary>
    /// <param name="showCheckmark">
    /// Whether selected items render a trailing checkmark.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetShowCheckmark(bool showCheckmark)
    {
        ShowCheckmark = showCheckmark;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Disabled"/> fluently.
    /// </summary>
    /// <param name="disabled">
    /// Whether opening is disabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetDisabled(bool disabled)
    {
        Disabled = disabled;
        return this;
    }

    /// <summary>
    /// Sets <see cref="FormatLabel"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Custom label formatter callback.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetFormatLabel(Func<NaiveSelectOption, string>? formatter)
    {
        FormatLabel = formatter;
        return this;
    }

    /// <summary>
    /// Sets <see cref="RenderLabel"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom option row element factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetRenderLabel(Func<NaiveSelectOption, Element>? renderer)
    {
        RenderLabel = renderer;
        return this;
    }

    /// <summary>
    /// Sets <see cref="HeaderContent"/> fluently.
    /// </summary>
    /// <param name="header">
    /// Custom header slot element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetHeader(Element? header)
    {
        HeaderContent = header;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ActionContent"/> fluently.
    /// </summary>
    /// <param name="action">
    /// Custom footer action slot element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetAction(Element? action)
    {
        ActionContent = action;
        return this;
    }

    /// <summary>
    /// Sets <see cref="EmptyContent"/> fluently.
    /// </summary>
    /// <param name="empty">
    /// Custom empty-state slot element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetEmpty(Element? empty)
    {
        EmptyContent = empty;
        return this;
    }

    /// <summary>
    /// Sets <see cref="EmptyText"/> fluently.
    /// </summary>
    /// <param name="emptyText">
    /// Fallback empty description text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePopselect"/> instance.
    /// </returns>
    public NaivePopselect SetEmptyText(string emptyText)
    {
        EmptyText = emptyText;
        return this;
    }

    /// <summary>
    /// Opens the anchored popselect option menu inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window override for unit tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        CancelTimers();

        if (_disabled || IsOpen)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        List<MenuEntry> entries = BuildMenuEntries();
        double winH = window.ClientSize.Height > 0.0 ? window.ClientSize.Height : 768.0;
        double effectiveMaxHeight = _scrollable
            ? Math.Min(_maxMenuHeight, Math.Max(100.0, winH - 96.0))
            : Math.Max(140.0, winH - 96.0);

        StackPanel rootStack = new() { Orientation = Orientation.Vertical, Spacing = 0.0 };

        // Phase 1: Optional #header slot with 1px structural divider.
        if (HeaderContent is not null)
        {
            _headerHost = new ContentControl
            {
                Content = HeaderContent,
                Padding = new Thickness(12, 6, 12, 8),
            };
            rootStack.Add(_headerHost);
            rootStack.Add(new NaiveDivider { Height = 1.0 });
        }

        // Phase 2: Options list (empty slot, custom RenderLabel stack, or zero-allocation stateless NaivePopselectMenuList).
        if (entries.Count == 0)
        {
            if (EmptyContent is not null)
            {
                _emptyHost = new ContentControl
                {
                    Content = EmptyContent,
                    Padding = new Thickness(12, 10, 12, 10),
                    MinWidth = _minMenuWidth,
                };
                rootStack.Add(_emptyHost);
            }
            else
            {
                rootStack.Add(
                    new NaiveEmpty(EmptyText)
                    {
                        MinWidth = _minMenuWidth,
                        Padding = new Thickness(16, 12, 16, 12),
                    }.SetSize(NaiveEmptySize.Small)
                );
            }
        }
        else if (RenderLabel is not null)
        {
            Element customListHost = BuildCustomRenderedList(entries, effectiveMaxHeight);
            rootStack.Add(customListHost);
        }
        else
        {
            NaivePopselectMenuList menuList = new(
                entries,
                _size,
                _minMenuWidth,
                _showCheckmark,
                FormatOptionText,
                IsOptionSelected,
                HandleOptionSelected
            )
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            _activeMenuList = menuList;

            ScrollViewer scroll = new()
            {
                VerticalScroll = ScrollMode.Auto,
                HorizontalScroll = ScrollMode.Disabled,
                MaxHeight = effectiveMaxHeight,
                Content = menuList,
            };
            _activeScrollViewer = scroll;
            rootStack.Add(scroll);
        }

        // Phase 3: Optional #action footer slot with 1px structural divider.
        if (ActionContent is not null)
        {
            rootStack.Add(new NaiveDivider { Height = 1.0 });
            _actionHost = new ContentControl
            {
                Content = ActionContent,
                Padding = new Thickness(12, 8, 12, 6),
            };
            rootStack.Add(_actionHost);
        }

        // Phase 4: Mount floating card surface with directional arrow inside OverlayLayer.
        bool isHover = _trigger == NaivePopoverTrigger.Hover;
        NaivePopoverSurface surface = new(
            rootStack,
            isTooltipStyle: false,
            contentPadding: new Thickness(0, 4, 0, 4),
            onPointerEnter: isHover && _keepAliveOnHover ? HandleSurfacePointerEnter : null,
            onPointerLeave: isHover && _keepAliveOnHover ? HandleSurfacePointerLeave : null
        )
        {
            Margin = new Thickness(0.0),
        };

        bool captureClicks = _trigger == NaivePopoverTrigger.Click;
        _activeSurface = surface;
        _activeOverlay = new NaiveAnchoredOverlayBackdrop(
            surface,
            Close,
            captureClicks,
            HandleOverlayKeyDown
        );
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);

        _resolvedPlacement = NaiveOverlayAnchorHelper.PositionSurface(
            window,
            _activeOverlay,
            surface,
            Bounds,
            _placement,
            _showArrow,
            fallbackWidth: Math.Max(_minMenuWidth, 180.0),
            fallbackHeight: Math.Min(effectiveMaxHeight, Math.Max(48.0, entries.Count * 34.0 + 8.0))
        );

        ShowChanged?.Invoke(true);
    }

    /// <summary>
    /// Toggles the popselect menu open or closed.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window override.
    /// </param>
    public void Toggle(Window? explicitWindow = null)
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open(explicitWindow);
        }
    }

    /// <summary>
    /// Closes the popselect menu if open and detaches all reusable custom slot controls.
    /// </summary>
    public void Close()
    {
        CancelTimers();
        _isPointerOverSurface = false;
        _keyboardIndex = -1;

        if (_activeOverlay is null)
        {
            return;
        }

        // Detach reusable user slot elements so reopening never hits a stale visual parent.
        if (_headerHost is not null)
        {
            _headerHost.Content = null;
            _headerHost = null;
        }

        if (_actionHost is not null)
        {
            _actionHost.Content = null;
            _actionHost = null;
        }

        if (_emptyHost is not null)
        {
            _emptyHost.Content = null;
            _emptyHost = null;
        }

        if (_activeScrollViewer is not null)
        {
            _activeScrollViewer.Content = null;
            _activeScrollViewer = null;
        }

        if (_activeSurface is not null)
        {
            _activeSurface.Content = null;
            _activeSurface = null;
        }

        _activeMenuList = null;
        _activeCustomRows = null;

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
        ShowChanged?.Invoke(false);
    }

    /// <summary>
    /// Programmatically selects or toggles an option (also invoked by pointer and keyboard activation).
    /// </summary>
    /// <param name="option">
    /// Option to activate.
    /// </param>
    internal void SelectOption(NaiveSelectOption option)
    {
        HandleOptionSelected(option);
    }

    /// <summary>
    /// Closes any active overlay and stops pending timers when detached from the visual tree.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <c>null</c> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is null)
        {
            _isPointerOverTrigger = false;
            Close();
        }
    }

    /// <summary>
    /// Cleans up active overlays, timers, and trigger subscriptions on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isPointerOverTrigger = false;
        Close();
        DetachTargetHandlers(Content);
        base.OnDispose();
    }

    /// <summary>
    /// Schedules opening the popselect menu on hover when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Hover"/>.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        _isPointerOverTrigger = true;
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            CancelCloseTimer();
            ScheduleHoverOpen();
        }
    }

    /// <summary>
    /// Schedules closing the popselect menu on pointer exit when <see cref="Trigger"/> is <see cref="NaivePopoverTrigger.Hover"/>.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isPointerOverTrigger = false;
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            CancelOpenTimer();
            ScheduleHoverClose();
        }
    }

    /// <summary>
    /// Toggles the popselect menu when a non-button trigger is left-clicked in click mode.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (
            Content is not Button
            && _trigger == NaivePopoverTrigger.Click
            && e.Button == MouseButton.Left
        )
        {
            HandleTriggerClick();
        }
    }

    /// <summary>
    /// Builds flattened menu entries from either <see cref="_groups"/> or <see cref="_options"/>.
    /// </summary>
    /// <returns>
    /// Ordered list of menu entries including group headings.
    /// </returns>
    private List<MenuEntry> BuildMenuEntries()
    {
        List<MenuEntry> entries = [];

        if (_groups.Count > 0)
        {
            for (int g = 0; g < _groups.Count; g++)
            {
                NaiveSelectGroupOption group = _groups[g];
                entries.Add(
                    new MenuEntry(
                        IsGroupHeader: true,
                        GroupLabel: group.Label,
                        Option: null,
                        ShowTopDivider: g > 0
                    )
                );

                for (int i = 0; i < group.Children.Count; i++)
                {
                    entries.Add(new MenuEntry(false, null, group.Children[i], false));
                }
            }

            return entries;
        }

        // Group flat options that declare a Group heading while preserving order.
        string? currentGroup = null;
        bool hasSeenGroup = false;
        for (int i = 0; i < _options.Count; i++)
        {
            NaiveSelectOption opt = _options[i];
            if (
                !string.IsNullOrEmpty(opt.Group)
                && !string.Equals(opt.Group, currentGroup, StringComparison.Ordinal)
            )
            {
                entries.Add(
                    new MenuEntry(
                        IsGroupHeader: true,
                        GroupLabel: opt.Group,
                        Option: null,
                        ShowTopDivider: hasSeenGroup || entries.Count > 0
                    )
                );
                currentGroup = opt.Group;
                hasSeenGroup = true;
            }

            entries.Add(new MenuEntry(false, null, opt, false));
        }

        return entries;
    }

    /// <summary>
    /// Builds a scrollable list of custom-rendered option rows when <see cref="RenderLabel"/> is assigned.
    /// </summary>
    /// <param name="entries">
    /// Flattened menu entries.
    /// </param>
    /// <param name="effectiveMaxHeight">
    /// Maximum viewport height in DIPs.
    /// </param>
    /// <returns>
    /// Scrollable host element containing custom option rows.
    /// </returns>
    private Element BuildCustomRenderedList(List<MenuEntry> entries, double effectiveMaxHeight)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        StackPanel stack = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 1.0,
            MinWidth = _minMenuWidth,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        List<NaivePopselectCustomRow> customRows = [];
        for (int i = 0; i < entries.Count; i++)
        {
            MenuEntry entry = entries[i];
            if (entry.IsGroupHeader)
            {
                if (entry.ShowTopDivider)
                {
                    stack.Add(
                        new NaiveDivider { Height = 1.0, Margin = new Thickness(0, 4, 0, 2) }
                    );
                }

                stack.Add(
                    new TextBlock
                    {
                        Text = entry.GroupLabel ?? string.Empty,
                        FontSize = 12.0,
                        Foreground = palette.Text3,
                        Margin = new Thickness(12, 5, 12, 3),
                    }
                );
                continue;
            }

            NaiveSelectOption option = entry.Option!;
            Element labelElement = RenderLabel!(option);
            NaivePopselectCustomRow row = new(
                option,
                labelElement,
                _size,
                _showCheckmark,
                IsOptionSelected(option),
                HandleOptionSelected
            );
            customRows.Add(row);
            stack.Add(row);
        }

        _activeCustomRows = customRows;
        _keyboardIndex = -1;

        ScrollViewer scroll = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            MaxHeight = effectiveMaxHeight,
            Content = stack,
        };
        _activeScrollViewer = scroll;
        return scroll;
    }

    /// <summary>
    /// Applies selection changes when the user activates an option via pointer or keyboard.
    /// </summary>
    /// <param name="option">
    /// Activated option.
    /// </param>
    private void HandleOptionSelected(NaiveSelectOption option)
    {
        if (option.Disabled)
        {
            return;
        }

        if (_multiple)
        {
            if (_selectedSet.Contains(option.Value))
            {
                _selectedSet.Remove(option.Value);
                _selectedValues.Remove(option.Value);
            }
            else
            {
                _selectedSet.Add(option.Value);
                _selectedValues.Add(option.Value);
            }

            RefreshActiveMenuVisuals();
            SelectedValuesChanged?.Invoke([.. _selectedValues]);
            return;
        }

        bool changed = !string.Equals(_value, option.Value, StringComparison.Ordinal);
        _value = option.Value;
        Close();
        if (changed)
        {
            ValueChanged?.Invoke(_value, option);
        }
    }

    /// <summary>
    /// Handles ArrowUp / ArrowDown / Home / End / Enter / Space keyboard navigation while open.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    private void HandleOverlayKeyDown(KeyEventArgs e)
    {
        if (_activeMenuList is not null)
        {
            if (_activeMenuList.HandleKeyDown(e.Key))
            {
                e.Handled = true;
            }

            return;
        }

        if (_activeCustomRows is null || _activeCustomRows.Count == 0)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                MoveCustomKeyboardSelection(1);
                e.Handled = true;
                break;

            case Key.Up:
                MoveCustomKeyboardSelection(-1);
                e.Handled = true;
                break;

            case Key.Enter:
            case Key.Space:
                if (
                    _keyboardIndex >= 0
                    && _keyboardIndex < _activeCustomRows.Count
                    && !_activeCustomRows[_keyboardIndex].Option.Disabled
                )
                {
                    HandleOptionSelected(_activeCustomRows[_keyboardIndex].Option);
                    e.Handled = true;
                }

                break;
        }
    }

    /// <summary>
    /// Steps the highlighted keyboard index across enabled custom option rows.
    /// </summary>
    /// <param name="delta">
    /// Direction step (<c>+1</c> or <c>-1</c>).
    /// </param>
    private void MoveCustomKeyboardSelection(int delta)
    {
        if (_activeCustomRows is null || _activeCustomRows.Count == 0)
        {
            return;
        }

        int count = _activeCustomRows.Count;
        int start = _keyboardIndex;
        for (int step = 0; step < count; step++)
        {
            int next =
                start < 0
                    ? (delta > 0 ? step : count - 1 - step)
                    : (start + delta * (step + 1) % count + count) % count;
            if (!_activeCustomRows[next].Option.Disabled)
            {
                if (_keyboardIndex >= 0 && _keyboardIndex < count)
                {
                    _activeCustomRows[_keyboardIndex].SetKeyboardHighlighted(false);
                }

                _keyboardIndex = next;
                _activeCustomRows[next].SetKeyboardHighlighted(true);
                return;
            }
        }
    }

    /// <summary>
    /// Repaints the currently open menu list or custom rows after selection state mutates.
    /// </summary>
    private void RefreshActiveMenuVisuals()
    {
        _activeMenuList?.InvalidateVisual();

        if (_activeCustomRows is not null)
        {
            for (int i = 0; i < _activeCustomRows.Count; i++)
            {
                NaivePopselectCustomRow row = _activeCustomRows[i];
                row.SetSelected(IsOptionSelected(row.Option));
            }
        }
    }

    /// <summary>
    /// Formats an option's text label using <see cref="FormatLabel"/> when provided.
    /// </summary>
    /// <param name="option">
    /// Option to format.
    /// </param>
    /// <returns>
    /// Display string.
    /// </returns>
    private string FormatOptionText(NaiveSelectOption option) =>
        FormatLabel is not null ? FormatLabel(option) : option.Label;

    /// <summary>
    /// Returns whether <paramref name="option"/> is currently selected in single or multiple mode.
    /// </summary>
    /// <param name="option">
    /// Option to evaluate.
    /// </param>
    /// <returns>
    /// <c>true</c> if selected; otherwise <c>false</c>.
    /// </returns>
    private bool IsOptionSelected(NaiveSelectOption option) =>
        _multiple
            ? _selectedSet.Contains(option.Value)
            : string.Equals(_value, option.Value, StringComparison.Ordinal);

    /// <summary>
    /// Locates an option matching <paramref name="value"/> across flat options or grouped sections.
    /// </summary>
    /// <param name="value">
    /// Target option value.
    /// </param>
    /// <returns>
    /// Matching option, or <c>null</c> if not found.
    /// </returns>
    private NaiveSelectOption? FindOptionByValue(string value)
    {
        for (int i = 0; i < _options.Count; i++)
        {
            if (string.Equals(_options[i].Value, value, StringComparison.Ordinal))
            {
                return _options[i];
            }
        }

        for (int g = 0; g < _groups.Count; g++)
        {
            IReadOnlyList<NaiveSelectOption> children = _groups[g].Children;
            for (int i = 0; i < children.Count; i++)
            {
                if (string.Equals(children[i].Value, value, StringComparison.Ordinal))
                {
                    return children[i];
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Subscribes click and focus handlers to a newly assigned trigger element.
    /// </summary>
    /// <param name="target">
    /// Target element being attached.
    /// </param>
    private void AttachTargetHandlers(Element? target)
    {
        if (target is Button btn)
        {
            btn.Click += HandleTriggerClick;
        }

        if (target is NaiveInput naiveInput)
        {
            naiveInput.InputFocused += HandleTriggerGotFocus;
            naiveInput.InputBlurred += HandleTriggerLostFocus;
        }
        else if (target is UIElement ui)
        {
            ui.GotFocus += HandleTriggerGotFocus;
            ui.LostFocus += HandleTriggerLostFocus;
        }
    }

    /// <summary>
    /// Unsubscribes click and focus handlers from a previously assigned trigger element.
    /// </summary>
    /// <param name="target">
    /// Target element being detached.
    /// </param>
    private void DetachTargetHandlers(Element? target)
    {
        if (target is Button btn)
        {
            btn.Click -= HandleTriggerClick;
        }

        if (target is NaiveInput naiveInput)
        {
            naiveInput.InputFocused -= HandleTriggerGotFocus;
            naiveInput.InputBlurred -= HandleTriggerLostFocus;
        }
        else if (target is UIElement ui)
        {
            ui.GotFocus -= HandleTriggerGotFocus;
            ui.LostFocus -= HandleTriggerLostFocus;
        }
    }

    /// <summary>
    /// Opens the popselect menu when the trigger acquires focus in <see cref="NaivePopoverTrigger.Focus"/> mode.
    /// </summary>
    private void HandleTriggerGotFocus()
    {
        if (_trigger == NaivePopoverTrigger.Focus)
        {
            Open();
        }
    }

    /// <summary>
    /// Closes the popselect menu when the trigger loses focus in <see cref="NaivePopoverTrigger.Focus"/> mode.
    /// </summary>
    private void HandleTriggerLostFocus()
    {
        if (_trigger == NaivePopoverTrigger.Focus)
        {
            Close();
        }
    }

    /// <summary>
    /// Keeps a hover-triggered popselect menu open when the pointer enters the floating surface.
    /// </summary>
    private void HandleSurfacePointerEnter()
    {
        _isPointerOverSurface = true;
        CancelCloseTimer();
    }

    /// <summary>
    /// Schedules dismissal after the pointer exits the floating surface in hover mode.
    /// </summary>
    private void HandleSurfacePointerLeave()
    {
        _isPointerOverSurface = false;
        if (_trigger == NaivePopoverTrigger.Hover)
        {
            ScheduleHoverClose();
        }
    }

    /// <summary>
    /// Opens immediately in headless tests or after <see cref="Delay"/> milliseconds in interactive hover mode.
    /// </summary>
    private void ScheduleHoverOpen()
    {
        if (_disabled || IsOpen)
        {
            return;
        }

        if (!Application.IsRunning || _delay <= 0)
        {
            Open();
            return;
        }

        CancelOpenTimer();
        DispatcherTimer timer = new(TimeSpan.FromMilliseconds(_delay));
        timer.Tick += () =>
        {
            CancelOpenTimer();
            if (_isPointerOverTrigger && !_disabled && _trigger == NaivePopoverTrigger.Hover)
            {
                Open();
            }
        };
        _openTimer = timer;
        timer.Start();
    }

    /// <summary>
    /// Closes immediately in headless tests or after <see cref="Duration"/> milliseconds if pointer left both trigger and menu.
    /// </summary>
    private void ScheduleHoverClose()
    {
        if (!IsOpen)
        {
            return;
        }

        if (!Application.IsRunning || _duration <= 0)
        {
            if (!_isPointerOverTrigger && (!_keepAliveOnHover || !_isPointerOverSurface))
            {
                Close();
            }

            return;
        }

        CancelCloseTimer();
        DispatcherTimer timer = new(TimeSpan.FromMilliseconds(_duration));
        timer.Tick += () =>
        {
            CancelCloseTimer();
            if (!_isPointerOverTrigger && (!_keepAliveOnHover || !_isPointerOverSurface))
            {
                Close();
            }
        };
        _closeTimer = timer;
        timer.Start();
    }

    /// <summary>
    /// Stops, disposes, and clears any active hover-open delay timer.
    /// </summary>
    private void CancelOpenTimer()
    {
        if (_openTimer is not null)
        {
            _openTimer.Stop();
            _openTimer.Dispose();
            _openTimer = null;
        }
    }

    /// <summary>
    /// Stops, disposes, and clears any active hover-close grace timer.
    /// </summary>
    private void CancelCloseTimer()
    {
        if (_closeTimer is not null)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            _closeTimer = null;
        }
    }

    /// <summary>
    /// Stops and clears both hover timers.
    /// </summary>
    private void CancelTimers()
    {
        CancelOpenTimer();
        CancelCloseTimer();
    }

    /// <summary>
    /// Toggles the menu when a click trigger activates.
    /// </summary>
    private void HandleTriggerClick()
    {
        if (_trigger != NaivePopoverTrigger.Click || _disabled)
        {
            return;
        }

        Toggle();
    }

    /// <summary>
    /// Returns NaiveUI option row height and font size metrics for a given <see cref="NaiveSize"/> tier.
    /// </summary>
    /// <param name="size">
    /// Size tier.
    /// </param>
    /// <returns>
    /// Tuple containing option row height and font size in DIPs.
    /// </returns>
    internal static (double RowHeight, double FontSize) GetRowMetrics(NaiveSize size) =>
        size switch
        {
            NaiveSize.Tiny => (24.0, 12.0),
            NaiveSize.Small => (28.0, 13.0),
            NaiveSize.Large => (40.0, 15.0),
            _ => (34.0, 14.0),
        };
}

/// <summary>
/// Stateless, viewport-culled option list control rendering <see cref="NaivePopselect"/> items with zero per-frame allocations.
/// </summary>
internal sealed class NaivePopselectMenuList : Control
{
    /// <summary>
    /// Height in DIPs of a group heading row.
    /// </summary>
    private const double GroupHeaderHeight = 26.0;

    /// <summary>
    /// Vertical padding in DIPs above a group separator hairline.
    /// </summary>
    private const double GroupDividerSpace = 6.0;

    /// <summary>
    /// Flattened menu entries to display.
    /// </summary>
    private readonly IReadOnlyList<NaivePopselect.MenuEntry> _entries;

    /// <summary>
    /// Option row height in DIPs.
    /// </summary>
    private readonly double _rowHeight;

    /// <summary>
    /// Option text font size in DIPs.
    /// </summary>
    private readonly double _fontSize;

    /// <summary>
    /// Minimum intrinsic menu width in DIPs.
    /// </summary>
    private readonly double _minWidth;

    /// <summary>
    /// Whether selected options render a trailing checkmark icon.
    /// </summary>
    private readonly bool _showCheckmark;

    /// <summary>
    /// Label formatting delegate.
    /// </summary>
    private readonly Func<NaiveSelectOption, string> _formatLabel;

    /// <summary>
    /// Selection state predicate.
    /// </summary>
    private readonly Func<NaiveSelectOption, bool> _isSelected;

    /// <summary>
    /// Callback invoked when an enabled option is clicked or activated via keyboard.
    /// </summary>
    private readonly Action<NaiveSelectOption> _onSelect;

    /// <summary>
    /// Cached local entry rectangles rebuilt only when width changes.
    /// </summary>
    private readonly List<Rect> _entryRects = [];

    /// <summary>
    /// Width at which <see cref="_entryRects"/> was last computed.
    /// </summary>
    private double _cachedRectsWidth = double.NaN;

    /// <summary>
    /// Cached total content height in DIPs.
    /// </summary>
    private double _totalHeight;

    /// <summary>
    /// Currently hovered or keyboard-highlighted entry index (<c>-1</c> when none).
    /// </summary>
    private int _highlightedIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopselectMenuList"/> class.
    /// </summary>
    /// <param name="entries">
    /// Flattened menu entries.
    /// </param>
    /// <param name="size">
    /// Option row size tier.
    /// </param>
    /// <param name="minWidth">
    /// Minimum menu width in DIPs.
    /// </param>
    /// <param name="showCheckmark">
    /// Whether selected options display a trailing checkmark.
    /// </param>
    /// <param name="formatLabel">
    /// Label formatter delegate.
    /// </param>
    /// <param name="isSelected">
    /// Selection predicate.
    /// </param>
    /// <param name="onSelect">
    /// Activation callback.
    /// </param>
    internal NaivePopselectMenuList(
        IReadOnlyList<NaivePopselect.MenuEntry> entries,
        NaiveSize size,
        double minWidth,
        bool showCheckmark,
        Func<NaiveSelectOption, string> formatLabel,
        Func<NaiveSelectOption, bool> isSelected,
        Action<NaiveSelectOption> onSelect
    )
    {
        _entries = entries;
        (_rowHeight, _fontSize) = NaivePopselect.GetRowMetrics(size);
        _minWidth = minWidth;
        _showCheckmark = showCheckmark;
        _formatLabel = formatLabel;
        _isSelected = isSelected;
        _onSelect = onSelect;
        Focusable = false;
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Processes keyboard navigation keys forwarded from the overlay backdrop.
    /// </summary>
    /// <param name="key">
    /// Pressed key.
    /// </param>
    /// <returns>
    /// <c>true</c> if the key was handled; otherwise <c>false</c>.
    /// </returns>
    internal bool HandleKeyDown(Key key)
    {
        switch (key)
        {
            case Key.Down:
                StepHighlight(1);
                return true;

            case Key.Up:
                StepHighlight(-1);
                return true;

            case Key.Home:
                HighlightFirstOrLast(fromStart: true);
                return true;

            case Key.End:
                HighlightFirstOrLast(fromStart: false);
                return true;

            case Key.Enter:
            case Key.Space:
                if (
                    _highlightedIndex >= 0
                    && _highlightedIndex < _entries.Count
                    && _entries[_highlightedIndex].Option is { Disabled: false } activeOpt
                )
                {
                    _onSelect(activeOpt);
                    return true;
                }

                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// Measures intrinsic menu width (snug to the widest option label) and exact stacked height.
    /// </summary>
    /// <param name="availableSize">
    /// Layout constraint.
    /// </param>
    /// <returns>
    /// Desired menu dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double maxTextWidth = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < _entries.Count; i++)
        {
            NaivePopselect.MenuEntry entry = _entries[i];
            if (entry.IsGroupHeader)
            {
                if (entry.ShowTopDivider)
                {
                    totalH += GroupDividerSpace;
                }

                totalH += GroupHeaderHeight;
                maxTextWidth = Math.Max(
                    maxTextWidth,
                    MeasureTextWidthSafe(entry.GroupLabel ?? string.Empty, 12.0)
                );
            }
            else
            {
                totalH += _rowHeight;
                string label = _formatLabel(entry.Option!);
                maxTextWidth = Math.Max(maxTextWidth, MeasureTextWidthSafe(label, _fontSize));
            }
        }

        _totalHeight = totalH;

        double trailingAllowance = _showCheckmark ? 30.0 : 12.0;
        double desiredWidth = Math.Max(
            _minWidth,
            Math.Ceiling(maxTextWidth + 28.0 + trailingAllowance)
        );
        if (!double.IsInfinity(availableSize.Width) && availableSize.Width > 0.0)
        {
            desiredWidth = Math.Min(desiredWidth, availableSize.Width);
        }

        return new Size(desiredWidth, totalH);
    }

    /// <summary>
    /// Renders only the visible entries intersecting <see cref="IGraphicsContext.GetClipBoundsLocal"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (_entries.Count == 0)
        {
            return;
        }

        EnsureEntryRects(Bounds.Width);

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = GetTextRunStyle();

        // Viewport culling via O(log N) binary search against ScrollViewer clip bounds.
        Rect? clipLocal = context.GetClipBoundsLocal();
        double visibleTop = clipLocal.HasValue ? clipLocal.Value.Y - Bounds.Y : 0.0;
        double visibleBottom = clipLocal.HasValue
            ? clipLocal.Value.Bottom - Bounds.Y
            : Bounds.Height;

        int firstIndex = FindFirstVisibleEntry(visibleTop);

        for (int i = firstIndex; i < _entries.Count; i++)
        {
            Rect localRect = _entryRects[i];
            if (localRect.Y > visibleBottom)
            {
                break;
            }

            NaivePopselect.MenuEntry entry = _entries[i];
            Rect rowBounds = new(
                Bounds.X + localRect.X,
                Bounds.Y + localRect.Y,
                localRect.Width,
                localRect.Height
            );

            if (entry.IsGroupHeader)
            {
                if (entry.ShowTopDivider)
                {
                    double divY = Math.Floor(rowBounds.Y - GroupDividerSpace * 0.5) + 0.5;
                    context.DrawLine(
                        new Point(Bounds.X + 8.0, divY),
                        new Point(Bounds.Right - 8.0, divY),
                        palette.Divider,
                        1.0
                    );
                }

                Rect headerTextRect = new(
                    rowBounds.X + 12.0,
                    rowBounds.Y,
                    Math.Max(0.0, rowBounds.Width - 24.0),
                    rowBounds.Height
                );
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    baseStyle,
                    entry.GroupLabel ?? string.Empty,
                    headerTextRect,
                    palette.Text3,
                    fontSize: 12.0,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis
                );
                continue;
            }

            NaiveSelectOption option = entry.Option!;
            bool selected = _isSelected(option);
            bool highlighted = i == _highlightedIndex && !option.Disabled;

            if (highlighted)
            {
                Rect pillRect = new(
                    rowBounds.X + 4.0,
                    rowBounds.Y + 1.0,
                    Math.Max(0.0, rowBounds.Width - 8.0),
                    Math.Max(0.0, rowBounds.Height - 2.0)
                );
                context.FillRoundedRectangle(pillRect, radius, radius, palette.HoverBackground);
            }

            Color textColor = option.Disabled
                ? palette.TextDisabled
                : (selected ? palette.Primary : palette.Text2);

            double rightReserve = _showCheckmark ? 30.0 : 12.0;
            Rect textRect = new(
                rowBounds.X + 12.0,
                rowBounds.Y,
                Math.Max(0.0, rowBounds.Width - 12.0 - rightReserve),
                rowBounds.Height
            );

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                baseStyle,
                _formatLabel(option),
                textRect,
                textColor,
                fontSize: _fontSize,
                fontWeight: selected ? FontWeight.Medium : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis
            );

            if (selected && _showCheckmark)
            {
                const double iconSize = 14.0;
                Rect checkRect = new(
                    rowBounds.Right - 12.0 - iconSize,
                    rowBounds.Y + (rowBounds.Height - iconSize) * 0.5,
                    iconSize,
                    iconSize
                );
                NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, palette.Primary);
            }
        }
    }

    /// <summary>
    /// Updates hover highlight and pointer cursor via O(log N) hit testing.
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

        Point local = e.GetPosition(this);
        int hit = HitTestEnabledEntry(local.Y);
        if (hit != _highlightedIndex)
        {
            _highlightedIndex = hit;
            InvalidateVisual();
        }

        CursorType? nextCursor = hit >= 0 ? CursorType.Hand : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }
    }

    /// <summary>
    /// Clears pointer hover highlight on exit.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_highlightedIndex != -1)
        {
            _highlightedIndex = -1;
            InvalidateVisual();
        }

        if (Cursor is not null)
        {
            Cursor = null;
        }
    }

    /// <summary>
    /// Activates the clicked option via O(log N) hit testing.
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

        Point local = e.GetPosition(this);
        int hit = HitTestEnabledEntry(local.Y);
        if (hit >= 0 && _entries[hit].Option is { Disabled: false } option)
        {
            e.Handled = true;
            _onSelect(option);
        }
    }

    /// <summary>
    /// Rebuilds cached entry rectangles when <paramref name="width"/> changes.
    /// </summary>
    /// <param name="width">
    /// Current arranged control width.
    /// </param>
    private void EnsureEntryRects(double width)
    {
        if (_entryRects.Count == _entries.Count && Math.Abs(_cachedRectsWidth - width) < 0.01)
        {
            return;
        }

        _cachedRectsWidth = width;
        _entryRects.Clear();
        double y = 0.0;

        for (int i = 0; i < _entries.Count; i++)
        {
            NaivePopselect.MenuEntry entry = _entries[i];
            if (entry.IsGroupHeader)
            {
                if (entry.ShowTopDivider)
                {
                    y += GroupDividerSpace;
                }

                _entryRects.Add(new Rect(0.0, y, width, GroupHeaderHeight));
                y += GroupHeaderHeight;
            }
            else
            {
                _entryRects.Add(new Rect(0.0, y, width, _rowHeight));
                y += _rowHeight;
            }
        }

        _totalHeight = y;
    }

    /// <summary>
    /// Binary-searches the first cached entry intersecting <paramref name="localTop"/>.
    /// </summary>
    /// <param name="localTop">
    /// Top coordinate of the visible clip region in local space.
    /// </param>
    /// <returns>
    /// First visible entry index.
    /// </returns>
    private int FindFirstVisibleEntry(double localTop)
    {
        int lo = 0;
        int hi = _entryRects.Count;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (_entryRects[mid].Bottom < localTop)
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
    /// Binary-searches the enabled option entry containing local vertical coordinate <paramref name="localY"/>.
    /// </summary>
    /// <param name="localY">
    /// Pointer Y coordinate in local space.
    /// </param>
    /// <returns>
    /// Matching enabled entry index, or <c>-1</c> if none.
    /// </returns>
    private int HitTestEnabledEntry(double localY)
    {
        EnsureEntryRects(Bounds.Width);
        if (localY < 0.0 || localY > _totalHeight || _entryRects.Count == 0)
        {
            return -1;
        }

        int lo = 0;
        int hi = _entryRects.Count - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            Rect rect = _entryRects[mid];
            if (localY < rect.Y)
            {
                hi = mid - 1;
            }
            else if (localY > rect.Bottom)
            {
                lo = mid + 1;
            }
            else
            {
                NaivePopselect.MenuEntry entry = _entries[mid];
                return !entry.IsGroupHeader && entry.Option is { Disabled: false } ? mid : -1;
            }
        }

        return -1;
    }

    /// <summary>
    /// Advances <see cref="_highlightedIndex"/> to the next enabled option entry.
    /// </summary>
    /// <param name="delta">
    /// Step direction (<c>+1</c> or <c>-1</c>).
    /// </param>
    private void StepHighlight(int delta)
    {
        int count = _entries.Count;
        if (count == 0)
        {
            return;
        }

        int start = _highlightedIndex;
        for (int step = 0; step < count; step++)
        {
            int next =
                start < 0
                    ? (delta > 0 ? step : count - 1 - step)
                    : (start + delta * (step + 1) % count + count) % count;
            if (!_entries[next].IsGroupHeader && _entries[next].Option is { Disabled: false })
            {
                _highlightedIndex = next;
                InvalidateVisual();
                return;
            }
        }
    }

    /// <summary>
    /// Moves <see cref="_highlightedIndex"/> to the first or last enabled option entry.
    /// </summary>
    /// <param name="fromStart">
    /// <c>true</c> for the first enabled entry; <c>false</c> for the last enabled entry.
    /// </param>
    private void HighlightFirstOrLast(bool fromStart)
    {
        int start = fromStart ? 0 : _entries.Count - 1;
        int step = fromStart ? 1 : -1;
        for (int i = start; i >= 0 && i < _entries.Count; i += step)
        {
            if (!_entries[i].IsGroupHeader && _entries[i].Option is { Disabled: false })
            {
                _highlightedIndex = i;
                InvalidateVisual();
                return;
            }
        }
    }

    /// <summary>
    /// Measures single-line text width safely with a headless fallback when no graphics backend is registered.
    /// </summary>
    /// <param name="text">
    /// Text string to measure.
    /// </param>
    /// <param name="fontSize">
    /// Font size in DIPs.
    /// </param>
    /// <returns>
    /// Measured or estimated text width in DIPs.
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
                    maxWidth: 10000.0,
                    fontSize: fontSize
                )
                .Width;
        }
        catch (InvalidOperationException)
        {
            return text.Length * fontSize * 0.65;
        }
    }
}

/// <summary>
/// Interactive option row wrapper used when <see cref="NaivePopselect.RenderLabel"/> provides custom row visuals.
/// </summary>
internal sealed class NaivePopselectCustomRow : UserControl
{
    /// <summary>
    /// Activation callback invoked on click.
    /// </summary>
    private readonly Action<NaiveSelectOption> _onSelect;

    /// <summary>
    /// Whether selected rows display a trailing checkmark icon.
    /// </summary>
    private readonly bool _showCheckmark;

    /// <summary>
    /// Whether this row is currently selected.
    /// </summary>
    private bool _isSelected;

    /// <summary>
    /// Whether the pointer is currently hovering over this row.
    /// </summary>
    private bool _isHovered;

    /// <summary>
    /// Whether keyboard navigation currently highlights this row.
    /// </summary>
    private bool _isKeyboardHighlighted;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopselectCustomRow"/> class.
    /// </summary>
    /// <param name="option">
    /// Option represented by this row.
    /// </param>
    /// <param name="labelElement">
    /// Custom element produced by <see cref="NaivePopselect.RenderLabel"/>.
    /// </param>
    /// <param name="size">
    /// Option row size tier.
    /// </param>
    /// <param name="showCheckmark">
    /// Whether selected rows render a trailing checkmark.
    /// </param>
    /// <param name="isSelected">
    /// Initial selection state.
    /// </param>
    /// <param name="onSelect">
    /// Activation callback.
    /// </param>
    internal NaivePopselectCustomRow(
        NaiveSelectOption option,
        Element labelElement,
        NaiveSize size,
        bool showCheckmark,
        bool isSelected,
        Action<NaiveSelectOption> onSelect
    )
    {
        Option = option;
        _showCheckmark = showCheckmark;
        _isSelected = isSelected;
        _onSelect = onSelect;
        (double rowHeight, _) = NaivePopselect.GetRowMetrics(size);

        Focusable = false;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        MinHeight = rowHeight;
        Padding = new Thickness(12, 4, showCheckmark ? 30 : 12, 4);
        Content = labelElement;
        Cursor = option.Disabled ? null : CursorType.Hand;
    }

    /// <summary>
    /// Gets the option associated with this custom row.
    /// </summary>
    internal NaiveSelectOption Option { get; }

    /// <summary>
    /// Updates the row's selected visual state.
    /// </summary>
    /// <param name="selected">
    /// New selected state.
    /// </param>
    internal void SetSelected(bool selected)
    {
        if (_isSelected != selected)
        {
            _isSelected = selected;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Updates the row's keyboard highlight state.
    /// </summary>
    /// <param name="highlighted">
    /// New keyboard highlight state.
    /// </param>
    internal void SetKeyboardHighlighted(bool highlighted)
    {
        if (_isKeyboardHighlighted != highlighted)
        {
            _isKeyboardHighlighted = highlighted;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Ensures empty transparent regions of the custom row remain clickable.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Matched visual element, or <c>null</c> outside <see cref="Element.Bounds"/>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!Bounds.Contains(point))
        {
            return null;
        }

        return base.OnHitTest(point) ?? this;
    }

    /// <summary>
    /// Renders hover/keyboard pill chrome and an optional trailing checkmark icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;

        if ((_isHovered || _isKeyboardHighlighted) && !Option.Disabled)
        {
            Rect pillRect = new(
                Bounds.X + 4.0,
                Bounds.Y + 1.0,
                Math.Max(0.0, Bounds.Width - 8.0),
                Math.Max(0.0, Bounds.Height - 2.0)
            );
            context.FillRoundedRectangle(pillRect, radius, radius, palette.HoverBackground);
        }

        if (_isSelected && _showCheckmark)
        {
            const double iconSize = 14.0;
            Rect checkRect = new(
                Bounds.Right - 12.0 - iconSize,
                Bounds.Y + (Bounds.Height - iconSize) * 0.5,
                iconSize,
                iconSize
            );
            NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, palette.Primary);
        }
    }

    /// <summary>
    /// Activates pointer hover highlight for enabled rows.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        if (!Option.Disabled && !_isHovered)
        {
            _isHovered = true;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears pointer hover highlight on exit.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_isHovered)
        {
            _isHovered = false;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Selects this option on left click.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButton.Left && !Option.Disabled)
        {
            e.Handled = true;
            _onSelect(Option);
        }
    }
}
