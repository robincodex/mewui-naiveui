using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specifies where the expand/collapse chevron arrow is positioned relative to the header title in <see cref="NaiveCollapse"/>.
/// </summary>
public enum NaiveCollapseArrowPlacement
{
    /// <summary>
    /// Places the chevron arrow to the left of the header title (NaiveUI default).
    /// </summary>
    Left,

    /// <summary>
    /// Places the chevron arrow immediately to the right of the header title.
    /// </summary>
    Right,
}

/// <summary>
/// Specifies which header regions can be clicked to toggle a <see cref="NaiveCollapseItem"/>.
/// </summary>
/// <remarks>
/// Mirrors NaiveUI's <c>trigger-areas</c> property (<c>['main', 'arrow', 'extra']</c>) as a combinable flags enum.
/// </remarks>
[Flags]
public enum NaiveCollapseTriggerAreas
{
    /// <summary>
    /// Disables pointer toggling on all header regions.
    /// </summary>
    None = 0,

    /// <summary>
    /// Allows clicking the main header title and full-row flexible area to toggle the panel.
    /// </summary>
    Main = 1 << 0,

    /// <summary>
    /// Allows clicking the chevron arrow icon region to toggle the panel.
    /// </summary>
    Arrow = 1 << 1,

    /// <summary>
    /// Allows clicking non-interactive content inside the trailing <see cref="NaiveCollapseItem.HeaderExtra"/> region to toggle the panel.
    /// </summary>
    Extra = 1 << 2,

    /// <summary>
    /// Enables clicking anywhere along the full header row (main, arrow, and non-interactive extra).
    /// </summary>
    All = Main | Arrow | Extra,
}

/// <summary>
/// Controls how a collapsed <see cref="NaiveCollapseItem"/> handles its body content element.
/// </summary>
/// <remarks>
/// Mirrors NaiveUI's <c>display-directive</c> option (<c>'if'</c> vs <c>'show'</c>).
/// </remarks>
public enum NaiveCollapseDisplayDirective
{
    /// <summary>
    /// Keeps the body content mounted while hidden (<see cref="UIElement.IsVisible"/> set to <c>false</c>) so inner control state is preserved across toggles.
    /// </summary>
    Show,

    /// <summary>
    /// Detaches the body content from the visual tree once fully collapsed and reattaches it when expanding.
    /// </summary>
    If,
}

/// <summary>
/// Event payload raised when a <see cref="NaiveCollapseItem"/> header is clicked.
/// </summary>
/// <param name="Key">
/// Unique key of the clicked panel.
/// </param>
/// <param name="Expanded">
/// Resulting expanded state of the panel after the click.
/// </param>
/// <param name="Item">
/// The clicked <see cref="NaiveCollapseItem"/> instance.
/// </param>
public sealed record NaiveCollapseItemHeaderClickEventArgs(
    string Key,
    bool Expanded,
    NaiveCollapseItem Item
);

/// <summary>
/// Represents a single collapsible section inside <see cref="NaiveCollapse"/>.
/// </summary>
/// <remarks>
/// Supports full-row header interaction, configurable <see cref="TriggerAreas"/>, <see cref="ArrowPlacement"/>,
/// custom header/extra/arrow slots, disabled state, and smooth VSync <see cref="AnimationClock"/> height reveal
/// with synchronized 90-degree chevron rotation.
/// </remarks>
public class NaiveCollapseItem : UserControl
{
    /// <summary>
    /// NaiveUI canonical CSS easing curve <c>cubic-bezier(0.4, 0, 0.2, 1)</c> for collapse height and arrow transitions.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Full expand/collapse transition duration in milliseconds.
    /// </summary>
    private const double TransitionDurationMs = 240.0;

    /// <summary>
    /// Minimum animation duration in milliseconds when reversing mid-transition.
    /// </summary>
    private const double MinReverseDurationMs = 70.0;

    /// <summary>
    /// Full-row interactive header control displaying arrow, title/custom header, and optional trailing extra.
    /// </summary>
    private readonly NaiveCollapseHeader _header;

    /// <summary>
    /// Clipped and animated body container hosting <see cref="PanelContent"/>.
    /// </summary>
    private readonly NaiveCollapseBodyHost _bodyHost;

    /// <summary>
    /// Active VSync animation clock driving height reveal and chevron rotation, or <c>null</c> when idle.
    /// </summary>
    private AnimationClock? _expandClock;

    /// <summary>
    /// Parent <see cref="NaiveCollapse"/> container supplying inherited configuration when attached.
    /// </summary>
    private NaiveCollapse? _ownerCollapse;

    /// <summary>
    /// Backing field for <see cref="PanelContent"/>, retained even when detached under <see cref="NaiveCollapseDisplayDirective.If"/>.
    /// </summary>
    private Element? _panelContent;

    /// <summary>
    /// Backing field for <see cref="IsExpanded"/>.
    /// </summary>
    private bool _isExpanded;

    /// <summary>
    /// Current normalized animation progress in <c>[0, 1]</c> (<c>0</c> = collapsed, <c>1</c> = expanded).
    /// </summary>
    private double _progress;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Backing field controlling whether a 1px top hairline divider is rendered above this item.
    /// </summary>
    private bool _showTopDivider;

    /// <summary>
    /// Backing field for <see cref="ArrowPlacement"/>.
    /// </summary>
    private NaiveCollapseArrowPlacement? _arrowPlacement;

    /// <summary>
    /// Backing field for <see cref="TriggerAreas"/>.
    /// </summary>
    private NaiveCollapseTriggerAreas? _triggerAreas;

    /// <summary>
    /// Backing field for <see cref="DisplayDirective"/>.
    /// </summary>
    private NaiveCollapseDisplayDirective? _displayDirective;

    /// <summary>
    /// Backing field for <see cref="IsDisabled"/>.
    /// </summary>
    private bool _isDisabled;

    /// <summary>
    /// Backing field for <see cref="ShowArrow"/>.
    /// </summary>
    private bool _showArrow = true;

    /// <summary>
    /// Backing field for <see cref="Animate"/>.
    /// </summary>
    private bool _animate = true;

    /// <summary>
    /// Backing field for <see cref="ArrowContent"/>.
    /// </summary>
    private Element? _arrowContent;

    /// <summary>
    /// Backing field for <see cref="ArrowBuilder"/>.
    /// </summary>
    private Func<bool, Element>? _arrowBuilder;

    /// <summary>
    /// Occurs when an enabled header trigger region is clicked or activated via keyboard.
    /// </summary>
    public event Action<NaiveCollapseItem>? HeaderClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapseItem"/> class.
    /// </summary>
    /// <param name="key">
    /// Unique panel key.
    /// </param>
    /// <param name="title">
    /// Header text.
    /// </param>
    /// <param name="content">
    /// Collapsible body element.
    /// </param>
    /// <param name="isExpanded">
    /// Initial expanded state.
    /// </param>
    public NaiveCollapseItem(
        string key,
        string title,
        Element? content = null,
        bool isExpanded = false
    )
    {
        Key = key;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _isExpanded = isExpanded;
        _progress = isExpanded ? 1.0 : 0.0;
        _panelContent = content;

        _header = new NaiveCollapseHeader(this, title, _progress);
        _bodyHost = new NaiveCollapseBodyHost(isExpanded)
        {
            Padding = new Thickness(4.0, 2.0, 4.0, 16.0),
        };
        SyncBodyHostContent();

        StackPanel stack = new() { Orientation = Orientation.Vertical, Spacing = 0.0 };
        stack.Add(_header);
        stack.Add(_bodyHost);
        Content = stack;
    }

    /// <summary>
    /// Gets the unique identifier of this panel.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets or sets the panel header title displayed when <see cref="HeaderContent"/> is not set.
    /// </summary>
    public string Title
    {
        get => _header.Title;
        set => _header.Title = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets a custom header element (NaiveUI <c>#header</c> slot) replacing the default <see cref="Title"/> text.
    /// </summary>
    public Element? HeaderContent
    {
        get => _header.HeaderContent;
        set => _header.HeaderContent = value;
    }

    /// <summary>
    /// Gets or sets an optional trailing element rendered on the right side of the header (NaiveUI <c>#header-extra</c> slot).
    /// </summary>
    public Element? HeaderExtra
    {
        get => _header.HeaderExtra;
        set => _header.HeaderExtra = value;
    }

    /// <summary>
    /// Gets or sets a static custom arrow element (NaiveUI <c>#arrow</c> slot) replacing the default rotating chevron.
    /// </summary>
    public Element? ArrowContent
    {
        get => _arrowContent;
        set
        {
            if (!ReferenceEquals(_arrowContent, value))
            {
                _arrowContent = value;
                RefreshCustomArrow();
            }
        }
    }

    /// <summary>
    /// Gets or sets a dynamic arrow factory invoked with <c>collapsed</c> (<c>!IsExpanded</c>) to mirror NaiveUI's <c>#arrow="{ collapsed }"</c> slot.
    /// </summary>
    public Func<bool, Element>? ArrowBuilder
    {
        get => _arrowBuilder;
        set
        {
            if (!ReferenceEquals(_arrowBuilder, value))
            {
                _arrowBuilder = value;
                RefreshCustomArrow();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the expand/collapse arrow is shown in the header.
    /// </summary>
    public bool ShowArrow
    {
        get => _showArrow;
        set
        {
            if (_showArrow != value)
            {
                _showArrow = value;
                _header.RefreshLayout();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional per-item arrow placement overriding the parent <see cref="NaiveCollapse.ArrowPlacement"/>.
    /// </summary>
    public NaiveCollapseArrowPlacement? ArrowPlacement
    {
        get => _arrowPlacement;
        set
        {
            if (_arrowPlacement != value)
            {
                _arrowPlacement = value;
                _header.RefreshLayout();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional per-item trigger-area mask overriding the parent <see cref="NaiveCollapse.TriggerAreas"/>.
    /// </summary>
    public NaiveCollapseTriggerAreas? TriggerAreas
    {
        get => _triggerAreas;
        set
        {
            if (_triggerAreas != value)
            {
                _triggerAreas = value;
                _header.RefreshInteractionState();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional per-item display directive overriding the parent <see cref="NaiveCollapse.DisplayDirective"/>.
    /// </summary>
    public NaiveCollapseDisplayDirective? DisplayDirective
    {
        get => _displayDirective;
        set
        {
            if (_displayDirective != value)
            {
                _displayDirective = value;
                SyncBodyHostContent();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether this panel is disabled and cannot be toggled by user interaction.
    /// </summary>
    public bool IsDisabled
    {
        get => _isDisabled;
        set
        {
            if (_isDisabled != value)
            {
                _isDisabled = value;
                _header.RefreshInteractionState();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether expand/collapse transitions animate smoothly when attached to a running application.
    /// </summary>
    public bool Animate
    {
        get => _animate;
        set => _animate = value;
    }

    /// <summary>
    /// Gets or sets the collapsible body content.
    /// </summary>
    public Element? PanelContent
    {
        get => _panelContent;
        set
        {
            if (!ReferenceEquals(_panelContent, value))
            {
                _panelContent = value;
                SyncBodyHostContent();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the body content is currently expanded.
    /// </summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetExpanded(value, animate: EffectiveAnimate);
    }

    /// <summary>
    /// Gets the current normalized expand/collapse animation progress in <c>[0, 1]</c>.
    /// </summary>
    public double AnimationProgress => _progress;

    /// <summary>
    /// Gets the resolved <see cref="NaiveCollapseArrowPlacement"/> after applying parent inheritance.
    /// </summary>
    internal NaiveCollapseArrowPlacement EffectiveArrowPlacement =>
        _arrowPlacement ?? _ownerCollapse?.ArrowPlacement ?? NaiveCollapseArrowPlacement.Left;

    /// <summary>
    /// Gets the resolved <see cref="NaiveCollapseTriggerAreas"/> after applying parent inheritance.
    /// </summary>
    internal NaiveCollapseTriggerAreas EffectiveTriggerAreas =>
        _triggerAreas ?? _ownerCollapse?.TriggerAreas ?? NaiveCollapseTriggerAreas.All;

    /// <summary>
    /// Gets the resolved <see cref="NaiveCollapseDisplayDirective"/> after applying parent inheritance.
    /// </summary>
    internal NaiveCollapseDisplayDirective EffectiveDisplayDirective =>
        _displayDirective ?? _ownerCollapse?.DisplayDirective ?? NaiveCollapseDisplayDirective.Show;

    /// <summary>
    /// Gets a value indicating whether smooth transition animation is enabled for this item.
    /// </summary>
    internal bool EffectiveAnimate => _animate && (_ownerCollapse?.Animate ?? true);

    /// <summary>
    /// Gets a value indicating whether the body content is currently mounted in the internal body host.
    /// </summary>
    internal bool IsBodyContentMounted => _bodyHost.Content is not null;

    /// <summary>
    /// Gets the internal interactive header control for diagnostics and layout inspection.
    /// </summary>
    internal NaiveCollapseHeader HeaderControl => _header;

    /// <summary>
    /// Sets <see cref="IsExpanded"/> with explicit control over whether to animate the transition.
    /// </summary>
    /// <param name="expanded">
    /// Target expanded state.
    /// </param>
    /// <param name="animate">
    /// <c>true</c> to animate via VSync <see cref="AnimationClock"/> when attached; <c>false</c> to snap immediately.
    /// </param>
    public void SetExpanded(bool expanded, bool animate = true)
    {
        bool stateChanged = _isExpanded != expanded;
        _isExpanded = expanded;

        if (stateChanged && _arrowBuilder is not null)
        {
            RefreshCustomArrow();
        }

        double target = expanded ? 1.0 : 0.0;
        if (!stateChanged && Math.Abs(_progress - target) < 0.0001 && _expandClock is null)
        {
            return;
        }

        StopAnimation();

        // Short-circuit synchronously in headless unit tests, detached trees, or when animations are disabled.
        if (!animate || !EffectiveAnimate || !Application.IsRunning || !_isAttached)
        {
            ApplyProgress(target);
            return;
        }

        double start = _progress;
        double delta = Math.Abs(target - start);
        if (delta < 0.0001)
        {
            ApplyProgress(target);
            return;
        }

        // Ensure content is mounted before the expand curtain opens under DisplayDirective.If.
        if (expanded)
        {
            EnsureBodyContentMounted();
        }

        double durationMs = Math.Max(MinReverseDurationMs, TransitionDurationMs * delta);
        AnimationClock clock = new(TimeSpan.FromMilliseconds(durationMs), StandardEasing)
        {
            TickCallback = eased =>
            {
                double clamped = Math.Clamp(eased, 0.0, 1.0);
                ApplyProgress(start + (target - start) * clamped);
            },
            CompletedCallback = () =>
            {
                _expandClock = null;
                ApplyProgress(target);
            },
        };
        _expandClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Configures <see cref="Title"/> fluently.
    /// </summary>
    /// <param name="title">
    /// Header title text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetTitle(string title)
    {
        Title = title;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderContent"/> fluently.
    /// </summary>
    /// <param name="headerContent">
    /// Custom header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetHeaderContent(Element? headerContent)
    {
        HeaderContent = headerContent;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderExtra"/> fluently.
    /// </summary>
    /// <param name="headerExtra">
    /// Trailing header extra element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetHeaderExtra(Element? headerExtra)
    {
        HeaderExtra = headerExtra;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ArrowContent"/> fluently.
    /// </summary>
    /// <param name="arrowContent">
    /// Static custom arrow element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetArrowContent(Element? arrowContent)
    {
        ArrowContent = arrowContent;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ArrowBuilder"/> fluently.
    /// </summary>
    /// <param name="arrowBuilder">
    /// Dynamic arrow factory receiving <c>collapsed</c> (<c>!IsExpanded</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetArrowBuilder(Func<bool, Element>? arrowBuilder)
    {
        ArrowBuilder = arrowBuilder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowArrow"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the header arrow.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetShowArrow(bool show)
    {
        ShowArrow = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ArrowPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Arrow placement override, or <c>null</c> to inherit from parent <see cref="NaiveCollapse"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetArrowPlacement(NaiveCollapseArrowPlacement? placement)
    {
        ArrowPlacement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TriggerAreas"/> fluently.
    /// </summary>
    /// <param name="areas">
    /// Clickable trigger-area mask override, or <c>null</c> to inherit from parent <see cref="NaiveCollapse"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetTriggerAreas(NaiveCollapseTriggerAreas? areas)
    {
        TriggerAreas = areas;
        return this;
    }

    /// <summary>
    /// Configures <see cref="DisplayDirective"/> fluently.
    /// </summary>
    /// <param name="directive">
    /// Display directive override, or <c>null</c> to inherit from parent <see cref="NaiveCollapse"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetDisplayDirective(NaiveCollapseDisplayDirective? directive)
    {
        DisplayDirective = directive;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsDisabled"/> fluently.
    /// </summary>
    /// <param name="disabled">
    /// Whether interaction is disabled for this panel.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapseItem"/> instance.
    /// </returns>
    public NaiveCollapseItem SetDisabled(bool disabled = true)
    {
        IsDisabled = disabled;
        return this;
    }

    /// <summary>
    /// Binds this item to a parent <see cref="NaiveCollapse"/> and refreshes inherited visual settings.
    /// </summary>
    /// <param name="owner">
    /// Parent collapse container, or <c>null</c> when removed.
    /// </param>
    /// <param name="showTopDivider">
    /// Whether to paint the 1px top hairline divider above this item.
    /// </param>
    internal void AttachToOwner(NaiveCollapse? owner, bool showTopDivider)
    {
        _ownerCollapse = owner;
        SetShowTopDivider(showTopDivider);
        SyncInheritedAppearance();
    }

    /// <summary>
    /// Updates whether a 1px top separator hairline is drawn above this item.
    /// </summary>
    /// <param name="show">
    /// <c>true</c> for non-first items when dividers are enabled.
    /// </param>
    internal void SetShowTopDivider(bool show)
    {
        if (_showTopDivider != show)
        {
            _showTopDivider = show;
            _header.Margin = show ? new Thickness(0.0, 1.0, 0.0, 0.0) : new Thickness(0.0);
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Synchronizes header layout, interaction state, and display directive after parent <see cref="NaiveCollapse"/> configuration changes.
    /// </summary>
    internal void SyncInheritedAppearance()
    {
        _header.RefreshLayout();
        _header.RefreshInteractionState();
        SyncBodyHostContent();
    }

    /// <summary>
    /// Invoked by <see cref="NaiveCollapseHeader"/> when an enabled trigger zone is clicked or keyboard-activated.
    /// </summary>
    internal void NotifyHeaderActivated()
    {
        if (_isDisabled || !IsEffectivelyEnabled)
        {
            return;
        }

        if (HeaderClicked is not null)
        {
            HeaderClicked.Invoke(this);
        }
        else
        {
            // Support standalone NaiveCollapseItem usage outside a parent NaiveCollapse.
            IsExpanded = !IsExpanded;
        }
    }

    /// <summary>
    /// Draws the crisp 1px top separator hairline between sibling items matching NaiveUI <c>n-collapse</c>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        base.OnRender(context);
        if (_showTopDivider && Bounds.Width > 0.0)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            context.FillRectangle(new Rect(Bounds.X, Bounds.Y, Bounds.Width, 1.0), palette.Divider);
        }
    }

    /// <summary>
    /// Tracks visual attachment and cancels running animations when detached from the window.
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
        _isAttached = newRoot is not null;
        if (!_isAttached)
        {
            StopAnimation();
            ApplyProgress(_isExpanded ? 1.0 : 0.0);
        }
    }

    /// <summary>
    /// Releases any active animation clock when the collapse item is disposed.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        StopAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Applies a normalized animation progress value to the header chevron and body curtain container.
    /// </summary>
    /// <param name="value">
    /// Progress value in <c>[0, 1]</c>.
    /// </param>
    private void ApplyProgress(double value)
    {
        _progress = Math.Clamp(value, 0.0, 1.0);
        _header.SetArrowProgress(_progress);

        if (_progress > 0.0001)
        {
            EnsureBodyContentMounted();
        }

        _bodyHost.SetProgress(_progress);

        if (_progress <= 0.0001 && EffectiveDisplayDirective == NaiveCollapseDisplayDirective.If)
        {
            _bodyHost.Content = null;
        }
    }

    /// <summary>
    /// Recomputes and attaches any custom arrow element from <see cref="ArrowBuilder"/> or <see cref="ArrowContent"/>.
    /// </summary>
    private void RefreshCustomArrow()
    {
        Element? custom = _arrowBuilder is not null ? _arrowBuilder(!_isExpanded) : _arrowContent;
        _header.SetCustomArrow(custom);
    }

    /// <summary>
    /// Mounts or unmounts <see cref="PanelContent"/> inside <see cref="_bodyHost"/> according to <see cref="EffectiveDisplayDirective"/>.
    /// </summary>
    private void SyncBodyHostContent()
    {
        bool shouldMount =
            _progress > 0.0001 || EffectiveDisplayDirective == NaiveCollapseDisplayDirective.Show;
        _bodyHost.Content = shouldMount ? _panelContent : null;
    }

    /// <summary>
    /// Ensures <see cref="_panelContent"/> is mounted into <see cref="_bodyHost"/> prior to layout and animation.
    /// </summary>
    private void EnsureBodyContentMounted()
    {
        if (!ReferenceEquals(_bodyHost.Content, _panelContent))
        {
            _bodyHost.Content = _panelContent;
        }
    }

    /// <summary>
    /// Stops and clears any running expand/collapse <see cref="AnimationClock"/>.
    /// </summary>
    private void StopAnimation()
    {
        if (_expandClock is not null)
        {
            _expandClock.Stop();
            _expandClock = null;
        }
    }
}

/// <summary>
/// Full-row interactive header for <see cref="NaiveCollapseItem"/> supporting arrow placement,
/// custom header/arrow/extra slots, granular <see cref="NaiveCollapseTriggerAreas"/>, and keyboard accessibility.
/// </summary>
internal sealed class NaiveCollapseHeader : UserControl
{
    /// <summary>
    /// Standard horizontal gap between the arrow and title/header content in DIPs.
    /// </summary>
    private const double ArrowTitleGap = 6.0;

    /// <summary>
    /// Minimum horizontal gap between the main header area and trailing extra content in DIPs.
    /// </summary>
    private const double ExtraGap = 8.0;

    /// <summary>
    /// Owning <see cref="NaiveCollapseItem"/>.
    /// </summary>
    private readonly NaiveCollapseItem _owner;

    /// <summary>
    /// Root horizontal dock panel spanning the full header row width.
    /// </summary>
    private readonly DockPanel _rootDock;

    /// <summary>
    /// Left/main horizontal stack containing arrow and title/custom header ordered by <see cref="NaiveCollapseArrowPlacement"/>.
    /// </summary>
    private readonly StackPanel _mainStack;

    /// <summary>
    /// Host for either the built-in rotating chevron or a custom arrow slot element.
    /// </summary>
    private readonly ContentControl _arrowHost;

    /// <summary>
    /// Built-in vector chevron control smoothly rotating from 0 to 90 degrees.
    /// </summary>
    private readonly NaiveCollapseArrow _defaultArrow;

    /// <summary>
    /// Host for either the default text title label or a custom <see cref="NaiveCollapseItem.HeaderContent"/> element.
    /// </summary>
    private readonly ContentControl _titleHost;

    /// <summary>
    /// Default text title renderer using stateless <see cref="NaiveTextDrawing"/>.
    /// </summary>
    private readonly NaiveCollapseTitleLabel _defaultTitle;

    /// <summary>
    /// Trailing extra content host docked at the right edge of the header row.
    /// </summary>
    private readonly ContentControl _extraHost;

    /// <summary>
    /// Custom arrow element when provided by <see cref="NaiveCollapseItem.ArrowContent"/> or <see cref="NaiveCollapseItem.ArrowBuilder"/>.
    /// </summary>
    private Element? _customArrow;

    /// <summary>
    /// Custom header element replacing <see cref="_defaultTitle"/> when set.
    /// </summary>
    private Element? _headerContent;

    /// <summary>
    /// Header region currently under the pointer.
    /// </summary>
    private NaiveCollapseTriggerAreas _hoveredZone = NaiveCollapseTriggerAreas.None;

    /// <summary>
    /// Indicates whether a valid left-button press started on an enabled trigger area.
    /// </summary>
    private bool _isPointerPressed;

    /// <summary>
    /// Tracks whether this header is currently connected to a live visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapseHeader"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning collapse item.
    /// </param>
    /// <param name="title">
    /// Initial header title text.
    /// </param>
    /// <param name="initialProgress">
    /// Initial animation progress in <c>[0, 1]</c>.
    /// </param>
    public NaiveCollapseHeader(NaiveCollapseItem owner, string title, double initialProgress)
    {
        _owner = owner;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(4.0, 13.0, 4.0, 13.0);
        Focusable = true;

        _defaultArrow = new NaiveCollapseArrow(owner, initialProgress);
        _arrowHost = new ContentControl
        {
            Content = _defaultArrow,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };

        _defaultTitle = new NaiveCollapseTitleLabel(owner, title);
        _titleHost = new ContentControl
        {
            Content = _defaultTitle,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _mainStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = ArrowTitleGap,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        _extraHost = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(ExtraGap, 0.0, 0.0, 0.0),
            IsVisible = false,
        };

        _rootDock = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_extraHost, Dock.Right);
        _rootDock.Add(_extraHost);
        _rootDock.Add(_mainStack);

        Content = _rootDock;
        RefreshLayout();
        RefreshInteractionState();
    }

    /// <summary>
    /// Gets or sets the default header title text.
    /// </summary>
    public string Title
    {
        get => _defaultTitle.Text;
        set => _defaultTitle.Text = value;
    }

    /// <summary>
    /// Gets or sets a custom header element replacing the default title text.
    /// </summary>
    public Element? HeaderContent
    {
        get => _headerContent;
        set
        {
            if (!ReferenceEquals(_headerContent, value))
            {
                _headerContent = value;
                _titleHost.Content = value ?? _defaultTitle;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional trailing element docked on the right side of the header.
    /// </summary>
    public Element? HeaderExtra
    {
        get => _extraHost.Content;
        set
        {
            _extraHost.Content = value;
            _extraHost.IsVisible = value is not null;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Updates the built-in chevron rotation progress in <c>[0, 1]</c>.
    /// </summary>
    /// <param name="progress">
    /// Normalized animation progress.
    /// </param>
    public void SetArrowProgress(double progress)
    {
        _defaultArrow.Progress = progress;
    }

    /// <summary>
    /// Installs or clears a custom arrow slot element.
    /// </summary>
    /// <param name="arrow">
    /// Custom arrow element, or <c>null</c> to restore the built-in rotating chevron.
    /// </param>
    public void SetCustomArrow(Element? arrow)
    {
        _customArrow = arrow;
        _arrowHost.Content = arrow ?? _defaultArrow;
        _arrowHost.IsHitTestVisible = arrow is not null;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Reorders arrow and title children according to <see cref="NaiveCollapseItem.EffectiveArrowPlacement"/> and <see cref="NaiveCollapseItem.ShowArrow"/>.
    /// </summary>
    public void RefreshLayout()
    {
        _mainStack.Clear();
        bool showArrow = _owner.ShowArrow;
        _arrowHost.IsVisible = showArrow;

        if (_owner.EffectiveArrowPlacement == NaiveCollapseArrowPlacement.Right)
        {
            _mainStack.Add(_titleHost);
            if (showArrow)
            {
                _mainStack.Add(_arrowHost);
            }
        }
        else
        {
            if (showArrow)
            {
                _mainStack.Add(_arrowHost);
            }

            _mainStack.Add(_titleHost);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Synchronizes focusability, cursor, and disabled visuals after state changes.
    /// </summary>
    public void RefreshInteractionState()
    {
        bool canInteract =
            !_owner.IsDisabled && _owner.EffectiveTriggerAreas != NaiveCollapseTriggerAreas.None;
        Focusable = canInteract;
        if (!canInteract)
        {
            _hoveredZone = NaiveCollapseTriggerAreas.None;
            _isPointerPressed = false;
            Cursor = CursorType.Arrow;
        }
        else
        {
            UpdateCursorForZone(_hoveredZone);
        }

        _defaultTitle.InvalidateVisual();
        _defaultArrow.InvalidateVisual();
        InvalidateVisual();
    }

    /// <summary>
    /// Resolves which <see cref="NaiveCollapseTriggerAreas"/> region contains a header-local pointer position.
    /// </summary>
    /// <param name="localPoint">
    /// Pointer coordinates relative to this header's top-left corner.
    /// </param>
    /// <returns>
    /// The matched trigger area, or <see cref="NaiveCollapseTriggerAreas.None"/> if outside bounds.
    /// </returns>
    internal NaiveCollapseTriggerAreas ResolveZone(Point localPoint)
    {
        if (
            localPoint.X < 0.0
            || localPoint.Y < 0.0
            || localPoint.X > Bounds.Width
            || localPoint.Y > Bounds.Height
        )
        {
            return NaiveCollapseTriggerAreas.None;
        }

        // Convert header-local pointer position to window space to compare against child Bounds.
        Point windowPoint = new(Bounds.X + localPoint.X, Bounds.Y + localPoint.Y);

        if (_owner.ShowArrow && _arrowHost.IsVisible)
        {
            Rect arrowHit = new(
                _arrowHost.Bounds.X - 4.0,
                Bounds.Y,
                _arrowHost.Bounds.Width + 8.0,
                Bounds.Height
            );
            if (arrowHit.Contains(windowPoint))
            {
                return NaiveCollapseTriggerAreas.Arrow;
            }
        }

        if (_extraHost.IsVisible && _extraHost.Content is not null)
        {
            Rect extraHit = new(
                _extraHost.Bounds.X - 4.0,
                Bounds.Y,
                Math.Max(0.0, Bounds.Right - (_extraHost.Bounds.X - 4.0)),
                Bounds.Height
            );
            if (extraHit.Contains(windowPoint))
            {
                return NaiveCollapseTriggerAreas.Extra;
            }
        }

        return NaiveCollapseTriggerAreas.Main;
    }

    /// <summary>
    /// Determines whether the specified trigger zone is currently enabled and clickable.
    /// </summary>
    /// <param name="zone">
    /// Trigger zone to evaluate.
    /// </param>
    /// <returns>
    /// <c>true</c> if clicking <paramref name="zone"/> toggles the collapse item.
    /// </returns>
    internal bool IsZoneClickable(NaiveCollapseTriggerAreas zone) =>
        zone != NaiveCollapseTriggerAreas.None
        && !_owner.IsDisabled
        && IsEffectivelyEnabled
        && (_owner.EffectiveTriggerAreas & zone) != 0;

    /// <summary>
    /// Routes full-row clicks to this header while allowing interactive controls inside custom slots (e.g. buttons or switches in <c>HeaderExtra</c>) to handle their own input.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Interactive child control if directly hit; otherwise this header for full-row click support.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !IsHitTestVisible || !Bounds.Contains(point))
        {
            return null;
        }

        UIElement? hit = base.OnHitTest(point);
        if (hit is not null && !ReferenceEquals(hit, this) && IsInteractiveDescendant(hit))
        {
            return hit;
        }

        return this;
    }

    /// <summary>
    /// Renders subtle full-row hover/press feedback and keyboard focus indicator behind header content.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        base.OnRender(context);
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;

        // Paint subtle hover/press feedback over the full row when Main is clickable, or over the specific active zone.
        if (IsZoneClickable(_hoveredZone))
        {
            Color tint = _isPointerPressed
                ? (palette.IsDark ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(14, 0, 0, 0))
                : (palette.IsDark ? Color.FromArgb(14, 255, 255, 255) : Color.FromArgb(8, 0, 0, 0));

            Rect highlightRect = ResolveHighlightRect(_hoveredZone);
            if (highlightRect.Width > 0.0 && highlightRect.Height > 0.0)
            {
                context.FillRoundedRectangle(highlightRect, radius, radius, tint);
            }
        }

        // Draw subtle NaiveUI focus outline when focused via keyboard navigation.
        if (IsFocused && !_owner.IsDisabled && IsEffectivelyEnabled)
        {
            Rect focusRect = new(
                Bounds.X + 0.5,
                Bounds.Y + 2.5,
                Math.Max(0.0, Bounds.Width - 1.0),
                Math.Max(0.0, Bounds.Height - 5.0)
            );
            context.DrawRoundedRectangle(
                focusRect,
                radius,
                radius,
                palette.Primary.WithAlpha(110),
                1.5,
                strokeInset: true
            );
        }
    }

    /// <summary>
    /// Updates hovered trigger zone and pointer cursor as the mouse moves across the full header row.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isAttached)
        {
            return;
        }

        Point localPos = e.GetPosition(this);
        NaiveCollapseTriggerAreas nextZone = ResolveZone(localPos);
        if (nextZone != _hoveredZone)
        {
            _hoveredZone = nextZone;
            UpdateCursorForZone(nextZone);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover and press visuals when the pointer leaves the header row.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        bool changed = _hoveredZone != NaiveCollapseTriggerAreas.None || _isPointerPressed;
        _hoveredZone = NaiveCollapseTriggerAreas.None;
        _isPointerPressed = false;
        Cursor = CursorType.Arrow;
        if (changed)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Records pointer press initiation when clicking inside an enabled trigger area.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (!_isAttached || e.Button != MouseButton.Left)
        {
            base.OnMouseDown(e);
            return;
        }

        Point localPos = e.GetPosition(this);
        NaiveCollapseTriggerAreas zone = ResolveZone(localPos);
        _hoveredZone = zone;
        UpdateCursorForZone(zone);

        if (IsZoneClickable(zone))
        {
            if (Focusable)
            {
                Focus();
            }

            _isPointerPressed = true;
            e.Handled = true;
            InvalidateVisual();
        }

        base.OnMouseDown(e);
    }

    /// <summary>
    /// Completes header click activation when pointer release occurs within an enabled trigger area.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Sample pointer coordinates BEFORE base.OnMouseUp in case handlers detach this visual.
        Point localPos = _isAttached ? e.GetPosition(this) : new Point(-1.0, -1.0);
        bool wasPressed = _isPointerPressed;
        _isPointerPressed = false;

        base.OnMouseUp(e);

        if (!_isAttached)
        {
            return;
        }

        if (wasPressed && e.Button == MouseButton.Left)
        {
            NaiveCollapseTriggerAreas releaseZone = ResolveZone(localPos);
            _hoveredZone = releaseZone;
            UpdateCursorForZone(releaseZone);
            InvalidateVisual();

            if (IsZoneClickable(releaseZone))
            {
                e.Handled = true;
                _owner.NotifyHeaderActivated();
            }
        }
        else
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Supports toggling the collapse panel via Space or Enter when the header has keyboard focus.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (
            !_owner.IsDisabled
            && IsEffectivelyEnabled
            && _owner.EffectiveTriggerAreas != NaiveCollapseTriggerAreas.None
            && e.Key is Key.Space or Key.Enter
        )
        {
            e.Handled = true;
            _owner.NotifyHeaderActivated();
        }
    }

    /// <summary>
    /// Tracks visual attachment so pointer coordinate queries never run on a detached header.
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
        _isAttached = newRoot is not null;
        if (!_isAttached)
        {
            _hoveredZone = NaiveCollapseTriggerAreas.None;
            _isPointerPressed = false;
        }
    }

    /// <summary>
    /// Updates the pointer cursor based on whether the hovered header zone is clickable.
    /// </summary>
    /// <param name="zone">
    /// Currently hovered trigger zone.
    /// </param>
    private void UpdateCursorForZone(NaiveCollapseTriggerAreas zone)
    {
        Cursor = IsZoneClickable(zone) ? CursorType.Hand : CursorType.Arrow;
    }

    /// <summary>
    /// Computes the hover highlight rectangle so full-row triggers highlight the whole header while restricted triggers highlight only their active region.
    /// </summary>
    /// <param name="hoveredZone">
    /// Currently hovered clickable zone.
    /// </param>
    /// <returns>
    /// Window-space rectangle for the hover background pill.
    /// </returns>
    private Rect ResolveHighlightRect(NaiveCollapseTriggerAreas hoveredZone)
    {
        // When Main is clickable and hovered (or Main+Arrow both clickable), highlight the full header row.
        if (
            (_owner.EffectiveTriggerAreas & NaiveCollapseTriggerAreas.Main) != 0
            && hoveredZone is NaiveCollapseTriggerAreas.Main or NaiveCollapseTriggerAreas.Arrow
        )
        {
            return new Rect(
                Bounds.X,
                Bounds.Y + 3.0,
                Bounds.Width,
                Math.Max(0.0, Bounds.Height - 6.0)
            );
        }

        if (hoveredZone == NaiveCollapseTriggerAreas.Arrow && _arrowHost.IsVisible)
        {
            return new Rect(
                _arrowHost.Bounds.X - 4.0,
                _arrowHost.Bounds.Y - 4.0,
                _arrowHost.Bounds.Width + 8.0,
                _arrowHost.Bounds.Height + 8.0
            );
        }

        if (hoveredZone == NaiveCollapseTriggerAreas.Extra && _extraHost.IsVisible)
        {
            return new Rect(
                _extraHost.Bounds.X - 6.0,
                Bounds.Y + 3.0,
                Math.Max(0.0, Bounds.Right - (_extraHost.Bounds.X - 6.0)),
                Math.Max(0.0, Bounds.Height - 6.0)
            );
        }

        return new Rect(Bounds.X, Bounds.Y + 3.0, Bounds.Width, Math.Max(0.0, Bounds.Height - 6.0));
    }

    /// <summary>
    /// Checks whether a hit descendant element (or any ancestor below this header) is an independently interactive
    /// control that should receive clicks directly instead of toggling the collapse row.
    /// </summary>
    /// <param name="element">
    /// Descendant element returned by default hit-testing.
    /// </param>
    /// <returns>
    /// <c>true</c> for interactive controls (buttons, switches, inputs, closable tags, etc.); <c>false</c> for passive display elements.
    /// </returns>
    private bool IsInteractiveDescendant(UIElement element)
    {
        Element? current = element;
        while (current is not null && !ReferenceEquals(current, this))
        {
            if (current is UIElement ui && IsInteractiveElement(ui))
            {
                return true;
            }

            current = current.Parent;
        }

        return false;
    }

    /// <summary>
    /// Determines whether a single element handles its own pointer clicks independently of the collapse header.
    /// </summary>
    /// <param name="element">
    /// Element to inspect.
    /// </param>
    /// <returns>
    /// <c>true</c> when the element is independently interactive; otherwise <c>false</c>.
    /// </returns>
    private static bool IsInteractiveElement(UIElement element)
    {
        if (element is NaiveTag tag)
        {
            return tag.IsClosable || tag.IsCheckable;
        }

        if (
            element
            is Button
                or NaiveButton
                or CheckBox
                or RadioButton
                or ToggleSwitch
                or NaiveSwitch
                or TextBox
                or Slider
                or NaiveSlider
                or NumericUpDown
                or NaiveInput
                or NaiveInputNumber
                or NaiveSelect
                or NaiveAutoComplete
                or NaiveDropdown
                or NaivePopconfirm
                or NaivePopover
                or NaiveRate
                or NaiveDatePicker
                or NaiveTimePicker
                or NaiveCascader
                or NaiveTreeSelect
        )
        {
            return true;
        }

        return element.Focusable;
    }
}

/// <summary>
/// Built-in vector chevron control that smoothly rotates from 0° (collapsed) to 90° (expanded).
/// </summary>
internal sealed class NaiveCollapseArrow : Control
{
    /// <summary>
    /// Chevron icon box size in DIPs.
    /// </summary>
    private const double IconBoxSize = 14.0;

    /// <summary>
    /// Owning collapse item providing disabled state.
    /// </summary>
    private readonly NaiveCollapseItem _owner;

    /// <summary>
    /// Normalized rotation progress in <c>[0, 1]</c>.
    /// </summary>
    private double _progress;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapseArrow"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning collapse item.
    /// </param>
    /// <param name="initialProgress">
    /// Initial rotation progress in <c>[0, 1]</c>.
    /// </param>
    public NaiveCollapseArrow(NaiveCollapseItem owner, double initialProgress)
    {
        _owner = owner;
        _progress = Math.Clamp(initialProgress, 0.0, 1.0);
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
    }

    /// <summary>
    /// Gets or sets the normalized rotation progress in <c>[0, 1]</c>.
    /// </summary>
    public double Progress
    {
        get => _progress;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 1.0);
            if (Math.Abs(_progress - clamped) > 0.0001)
            {
                _progress = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Measures the fixed 14×14 chevron icon box.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired square icon size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize) => new(IconBoxSize, IconBoxSize);

    /// <summary>
    /// Renders the vector right-pointing chevron rotated clockwise by <c>Progress * π/2</c>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color color =
            (_owner.IsDisabled || !IsEffectivelyEnabled) ? palette.TextDisabled : palette.Text2;

        double angleRadians = _progress * (Math.PI * 0.5);
        Rect iconRect = new(
            Bounds.X + (Bounds.Width - IconBoxSize) * 0.5,
            Bounds.Y + (Bounds.Height - IconBoxSize) * 0.5,
            IconBoxSize,
            IconBoxSize
        );
        NaiveIcons.Draw(context, NaiveIconKind.ChevronRight, iconRect, color, angleRadians);
    }
}

/// <summary>
/// Lightweight stateless header title label rendered with <see cref="NaiveTextDrawing"/> so font weight
/// changes never mutate <see cref="MewProperty"/> during layout or render.
/// </summary>
internal sealed class NaiveCollapseTitleLabel : Control
{
    /// <summary>
    /// Standard NaiveUI collapse header title font size in DIPs.
    /// </summary>
    private const double TitleFontSize = 14.0;

    /// <summary>
    /// Owning collapse item providing disabled state.
    /// </summary>
    private readonly NaiveCollapseItem _owner;

    /// <summary>
    /// Backing field for <see cref="Text"/>.
    /// </summary>
    private string _text;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapseTitleLabel"/> class.
    /// </summary>
    /// <param name="owner">
    /// Owning collapse item.
    /// </param>
    /// <param name="text">
    /// Initial title text.
    /// </param>
    public NaiveCollapseTitleLabel(NaiveCollapseItem owner, string text)
    {
        _owner = owner;
        _text = text ?? string.Empty;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
    }

    /// <summary>
    /// Gets or sets the title text displayed in the header.
    /// </summary>
    public string Text
    {
        get => _text;
        set
        {
            string normalized = value ?? string.Empty;
            if (!string.Equals(_text, normalized, StringComparison.Ordinal))
            {
                _text = normalized;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Measures the header title with a headless-safe fallback when no graphics backend is registered.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Measured title size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (string.IsNullOrEmpty(_text))
        {
            return new Size(0.0, 20.0);
        }

        try
        {
            Size measured = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                _text,
                double.PositiveInfinity,
                fontSize: TitleFontSize,
                fontWeight: FontWeight.Medium,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            return new Size(
                Math.Ceiling(measured.Width) + 2.0,
                Math.Max(20.0, Math.Ceiling(measured.Height))
            );
        }
        catch (InvalidOperationException)
        {
            // Headless unit test fallback when no graphics backend is registered.
            return new Size(_text.Length * TitleFontSize * 0.65, 20.0);
        }
    }

    /// <summary>
    /// Renders the header title using <see cref="NaiveTextDrawing"/> without mutating control properties.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (string.IsNullOrEmpty(_text))
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color color =
            (_owner.IsDisabled || !IsEffectivelyEnabled) ? palette.TextDisabled : palette.Text1;

        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            GetTextRunStyle(),
            _text,
            Bounds,
            color,
            fontSize: TitleFontSize,
            fontWeight: FontWeight.Medium,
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
/// Animated height-curtain container for <see cref="NaiveCollapseItem"/> body content.
/// </summary>
/// <remarks>
/// Measures the wrapped content at its natural full height, scales its reported layout height by <see cref="Progress"/>,
/// arranges the child at its full natural height (preventing text reflow/squishing), and clips rendering strictly to
/// <see cref="Element.Bounds"/> while mid-transition.
/// </remarks>
internal sealed class NaiveCollapseBodyHost : ContentControl
{
    /// <summary>
    /// Current normalized reveal progress in <c>[0, 1]</c>.
    /// </summary>
    private double _progress;

    /// <summary>
    /// Most recently measured natural full height including padding in DIPs.
    /// </summary>
    private double _lastNaturalHeight;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapseBodyHost"/> class.
    /// </summary>
    /// <param name="isExpanded">
    /// Initial expanded state.
    /// </param>
    public NaiveCollapseBodyHost(bool isExpanded)
    {
        _progress = isExpanded ? 1.0 : 0.0;
        IsVisible = isExpanded;
        Opacity = isExpanded ? 1.0 : 0.0;
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Gets the current reveal progress in <c>[0, 1]</c>.
    /// </summary>
    public double Progress => _progress;

    /// <summary>
    /// Updates the reveal progress, toggling visibility, opacity fade, clipping, and layout measurement.
    /// </summary>
    /// <param name="value">
    /// Normalized progress in <c>[0, 1]</c>.
    /// </param>
    public void SetProgress(double value)
    {
        double clamped = Math.Clamp(value, 0.0, 1.0);
        bool visible = clamped > 0.0001;
        bool animating = visible && clamped < 0.9999;

        _progress = clamped;
        IsVisible = visible;
        Opacity = animating ? Math.Clamp(clamped * 1.15, 0.0, 1.0) : (visible ? 1.0 : 0.0);
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Measures the full natural height of <see cref="ContentControl.Content"/> and scales it smoothly by <see cref="Progress"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Scaled desired size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (_progress <= 0.0001 || Content is null)
        {
            _lastNaturalHeight = 0.0;
            return Size.Empty;
        }

        Thickness pad = Padding;
        double availW = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0.0, availableSize.Width - pad.HorizontalThickness);

        Content.Measure(new Size(availW, double.PositiveInfinity));
        Size childDesired = Content.DesiredSize;
        double fullW = childDesired.Width + pad.HorizontalThickness;
        double fullH = childDesired.Height + pad.VerticalThickness;
        _lastNaturalHeight = fullH;

        double targetH = _progress >= 0.9999 ? fullH : Math.Max(0.0, fullH * _progress);
        return new Size(fullW, targetH);
    }

    /// <summary>
    /// Arranges the body content at its natural full height anchored to the top so text and nested controls never squish while animating.
    /// </summary>
    /// <param name="bounds">
    /// Arranged viewport bounds for the body container.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        if (Content is null || _progress <= 0.0001)
        {
            return;
        }

        Thickness pad = Padding;
        double innerW = Math.Max(0.0, bounds.Width - pad.HorizontalThickness);
        double naturalInnerH = Math.Max(0.0, _lastNaturalHeight - pad.VerticalThickness);
        double availableInnerH = Math.Max(0.0, bounds.Height - pad.VerticalThickness);
        double arrangeH =
            _progress >= 0.9999 ? availableInnerH : Math.Max(naturalInnerH, availableInnerH);

        Content.Arrange(new Rect(bounds.X + pad.Left, bounds.Y + pad.Top, innerW, arrangeH));
    }

    /// <summary>
    /// Clips body rendering strictly to <see cref="Element.Bounds"/> during mid-animation transitions.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        if (_progress <= 0.0001)
        {
            return;
        }

        if (_progress < 0.9999)
        {
            context.Save();
            context.SetClip(Bounds);
            try
            {
                base.RenderSubtree(context);
            }
            finally
            {
                context.Restore();
            }
        }
        else
        {
            base.RenderSubtree(context);
        }
    }

    /// <summary>
    /// Prevents pointer hit-testing on clipped or collapsed body regions outside the currently revealed viewport.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Hit visual element within the revealed viewport, or <c>null</c> when collapsed or outside bounds.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (_progress <= 0.0001 || !Bounds.Contains(point))
        {
            return null;
        }

        return base.OnHitTest(point);
    }
}

/// <summary>
/// NaiveUI collapsible panel container matching <c>n-collapse</c> with smooth VSync expand/collapse animation,
/// full-row clickable headers, accordion mode, arrow placement, trigger-area control, and nested panel support.
/// </summary>
/// <remarks>
/// Mirrors <c>n-collapse</c> from NaiveUI and <c>通用/折叠面板</c> from the Sketch design library.
/// </remarks>
public class NaiveCollapse : UserControl
{
    /// <summary>
    /// Vertical stack hosting child <see cref="NaiveCollapseItem"/> sections.
    /// </summary>
    private readonly StackPanel _stack;

    /// <summary>
    /// Registered collapse items.
    /// </summary>
    private readonly List<NaiveCollapseItem> _items = [];

    /// <summary>
    /// Backing field for <see cref="ArrowPlacement"/>.
    /// </summary>
    private NaiveCollapseArrowPlacement _arrowPlacement = NaiveCollapseArrowPlacement.Left;

    /// <summary>
    /// Backing field for <see cref="TriggerAreas"/>.
    /// </summary>
    private NaiveCollapseTriggerAreas _triggerAreas = NaiveCollapseTriggerAreas.All;

    /// <summary>
    /// Backing field for <see cref="DisplayDirective"/>.
    /// </summary>
    private NaiveCollapseDisplayDirective _displayDirective = NaiveCollapseDisplayDirective.Show;

    /// <summary>
    /// Backing field for <see cref="Animate"/>.
    /// </summary>
    private bool _animate = true;

    /// <summary>
    /// Backing field for <see cref="ShowDividers"/>.
    /// </summary>
    private bool _showDividers = true;

    /// <summary>
    /// Occurs whenever an item's expanded state changes.
    /// </summary>
    public event Action<string, bool>? ItemToggled;

    /// <summary>
    /// Occurs whenever a collapse item header is clicked, providing key, resulting state, and item reference.
    /// </summary>
    public event Action<NaiveCollapseItemHeaderClickEventArgs>? ItemHeaderClicked;

    /// <summary>
    /// Occurs whenever the set of expanded item keys changes.
    /// </summary>
    public event Action<IReadOnlyList<string>>? ExpandedKeysChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCollapse"/> class.
    /// </summary>
    public NaiveCollapse()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0.0 };
        Content = _stack;
    }

    /// <summary>
    /// Gets or sets a value indicating whether only one panel may remain expanded at a time.
    /// </summary>
    public bool IsAccordion { get; set; }

    /// <summary>
    /// Gets or sets the default arrow placement inherited by child items (<see cref="NaiveCollapseArrowPlacement.Left"/> by default).
    /// </summary>
    public NaiveCollapseArrowPlacement ArrowPlacement
    {
        get => _arrowPlacement;
        set
        {
            if (_arrowPlacement != value)
            {
                _arrowPlacement = value;
                SyncAllItems();
            }
        }
    }

    /// <summary>
    /// Gets or sets the default clickable header regions inherited by child items (<see cref="NaiveCollapseTriggerAreas.All"/> by default).
    /// </summary>
    public NaiveCollapseTriggerAreas TriggerAreas
    {
        get => _triggerAreas;
        set
        {
            if (_triggerAreas != value)
            {
                _triggerAreas = value;
                SyncAllItems();
            }
        }
    }

    /// <summary>
    /// Gets or sets how collapsed items treat their body content element (<see cref="NaiveCollapseDisplayDirective.Show"/> by default).
    /// </summary>
    public NaiveCollapseDisplayDirective DisplayDirective
    {
        get => _displayDirective;
        set
        {
            if (_displayDirective != value)
            {
                _displayDirective = value;
                SyncAllItems();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether smooth VSync height and arrow animations are enabled.
    /// </summary>
    public bool Animate
    {
        get => _animate;
        set => _animate = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether 1px hairline dividers are rendered between sibling collapse items.
    /// </summary>
    public bool ShowDividers
    {
        get => _showDividers;
        set
        {
            if (_showDividers != value)
            {
                _showDividers = value;
                RefreshItemDividers();
            }
        }
    }

    /// <summary>
    /// Gets the read-only list of collapse items.
    /// </summary>
    public IReadOnlyList<NaiveCollapseItem> Items => _items;

    /// <summary>
    /// Gets the keys of all currently expanded collapse items in visual order.
    /// </summary>
    public IReadOnlyList<string> ExpandedKeys =>
        _items.Where(i => i.IsExpanded).Select(i => i.Key).ToArray();

    /// <summary>
    /// Configures <see cref="IsAccordion"/> fluently.
    /// </summary>
    /// <param name="accordion">
    /// Whether to enforce single-item accordion behavior.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse Accordion(bool accordion = true)
    {
        IsAccordion = accordion;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ArrowPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Left or right arrow placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetArrowPlacement(NaiveCollapseArrowPlacement placement)
    {
        ArrowPlacement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TriggerAreas"/> fluently.
    /// </summary>
    /// <param name="areas">
    /// Clickable header trigger regions.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetTriggerAreas(NaiveCollapseTriggerAreas areas)
    {
        TriggerAreas = areas;
        return this;
    }

    /// <summary>
    /// Configures <see cref="DisplayDirective"/> fluently.
    /// </summary>
    /// <param name="directive">
    /// Body mounting directive for collapsed items.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetDisplayDirective(NaiveCollapseDisplayDirective directive)
    {
        DisplayDirective = directive;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Animate"/> fluently.
    /// </summary>
    /// <param name="animate">
    /// Whether expand/collapse transitions animate smoothly.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetAnimate(bool animate)
    {
        Animate = animate;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowDividers"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to draw 1px hairline dividers between sibling items.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetShowDividers(bool show)
    {
        ShowDividers = show;
        return this;
    }

    /// <summary>
    /// Appends a collapsible section fluently.
    /// </summary>
    /// <param name="key">
    /// Unique panel key.
    /// </param>
    /// <param name="title">
    /// Header title.
    /// </param>
    /// <param name="content">
    /// Body content.
    /// </param>
    /// <param name="isExpanded">
    /// Initial expanded state.
    /// </param>
    /// <param name="headerExtra">
    /// Optional trailing header element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse AddItem(
        string key,
        string title,
        Element? content,
        bool isExpanded = false,
        Element? headerExtra = null
    )
    {
        NaiveCollapseItem item = new(key, title, content, isExpanded) { HeaderExtra = headerExtra };
        return AddItem(item);
    }

    /// <summary>
    /// Appends a preconfigured <see cref="NaiveCollapseItem"/> fluently.
    /// </summary>
    /// <param name="item">
    /// Preconfigured collapse item instance.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse AddItem(NaiveCollapseItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        // Enforce single-open invariant when adding an expanded item to an accordion.
        if (IsAccordion && item.IsExpanded)
        {
            foreach (NaiveCollapseItem existing in _items)
            {
                if (existing.IsExpanded)
                {
                    existing.SetExpanded(false, animate: false);
                }
            }
        }

        item.HeaderClicked += OnItemHeaderClicked;
        _items.Add(item);
        item.AttachToOwner(this, showTopDivider: _showDividers && _items.Count > 1);
        _stack.Add(item);
        return this;
    }

    /// <summary>
    /// Removes the collapse item matching <paramref name="key"/>.
    /// </summary>
    /// <param name="key">
    /// Panel key to remove.
    /// </param>
    /// <returns>
    /// <c>true</c> if a matching item was removed; otherwise <c>false</c>.
    /// </returns>
    public bool RemoveItem(string key)
    {
        int index = _items.FindIndex(i => string.Equals(i.Key, key, StringComparison.Ordinal));
        if (index < 0)
        {
            return false;
        }

        NaiveCollapseItem item = _items[index];
        item.HeaderClicked -= OnItemHeaderClicked;
        item.AttachToOwner(null, showTopDivider: false);
        _items.RemoveAt(index);
        _stack.Remove(item);
        RefreshItemDividers();
        return true;
    }

    /// <summary>
    /// Removes all collapse items from this container.
    /// </summary>
    public void ClearItems()
    {
        foreach (NaiveCollapseItem item in _items)
        {
            item.HeaderClicked -= OnItemHeaderClicked;
            item.AttachToOwner(null, showTopDivider: false);
        }

        _items.Clear();
        _stack.Clear();
    }

    /// <summary>
    /// Replaces the expanded state across all panels to match <paramref name="keys"/>.
    /// </summary>
    /// <param name="keys">
    /// Panel keys that should be expanded (when <see cref="IsAccordion"/> is enabled, only the first matching key remains expanded).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetExpandedKeys(params string[] keys) =>
        SetExpandedKeys((IEnumerable<string>)keys);

    /// <summary>
    /// Replaces the expanded state across all panels to match <paramref name="keys"/>.
    /// </summary>
    /// <param name="keys">
    /// Panel keys that should be expanded (when <see cref="IsAccordion"/> is enabled, only the first matching key remains expanded).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCollapse"/> instance.
    /// </returns>
    public NaiveCollapse SetExpandedKeys(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);

        HashSet<string> targetSet = new(keys, StringComparer.Ordinal);
        bool anyChanged = false;
        bool accordionKept = false;

        foreach (NaiveCollapseItem item in _items)
        {
            bool nextExpanded = targetSet.Contains(item.Key);
            if (IsAccordion && nextExpanded)
            {
                if (accordionKept)
                {
                    nextExpanded = false;
                }
                else
                {
                    accordionKept = true;
                }
            }

            if (item.IsExpanded != nextExpanded)
            {
                item.SetExpanded(nextExpanded, animate: _animate);
                anyChanged = true;
            }
        }

        if (anyChanged)
        {
            ExpandedKeysChanged?.Invoke(ExpandedKeys);
        }

        return this;
    }

    /// <summary>
    /// Expands the panel matching <paramref name="key"/> (collapsing siblings when <see cref="IsAccordion"/> is enabled).
    /// </summary>
    /// <param name="key">
    /// Panel key to expand.
    /// </param>
    public void Expand(string key)
    {
        NaiveCollapseItem? item = FindItem(key);
        if (item is not null && !item.IsExpanded)
        {
            ApplyToggle(item, nextState: true, fromHeaderClick: false);
        }
    }

    /// <summary>
    /// Collapses the panel matching <paramref name="key"/>.
    /// </summary>
    /// <param name="key">
    /// Panel key to collapse.
    /// </param>
    public void Collapse(string key)
    {
        NaiveCollapseItem? item = FindItem(key);
        if (item is not null && item.IsExpanded)
        {
            ApplyToggle(item, nextState: false, fromHeaderClick: false);
        }
    }

    /// <summary>
    /// Expands all enabled panels (or the first enabled panel when <see cref="IsAccordion"/> is enabled).
    /// </summary>
    public void ExpandAll()
    {
        if (IsAccordion)
        {
            NaiveCollapseItem? first = _items.FirstOrDefault(i => !i.IsDisabled);
            if (first is not null)
            {
                SetExpandedKeys(first.Key);
            }

            return;
        }

        SetExpandedKeys(_items.Where(i => !i.IsDisabled).Select(i => i.Key));
    }

    /// <summary>
    /// Collapses all panels.
    /// </summary>
    public void CollapseAll() => SetExpandedKeys(Array.Empty<string>());

    /// <summary>
    /// Toggles a panel by key, collapsing sibling panels when <see cref="IsAccordion"/> is enabled.
    /// </summary>
    /// <param name="key">
    /// Panel key to toggle.
    /// </param>
    public void Toggle(string key)
    {
        NaiveCollapseItem? item = FindItem(key);
        if (item is not null && !item.IsDisabled)
        {
            ApplyToggle(item, nextState: !item.IsExpanded, fromHeaderClick: false);
        }
    }

    /// <summary>
    /// Finds a child <see cref="NaiveCollapseItem"/> by exact key.
    /// </summary>
    /// <param name="key">
    /// Panel key to locate.
    /// </param>
    /// <returns>
    /// Matching item, or <c>null</c> if not found.
    /// </returns>
    private NaiveCollapseItem? FindItem(string key) =>
        _items.FirstOrDefault(i => string.Equals(i.Key, key, StringComparison.Ordinal));

    /// <summary>
    /// Handles a header click notification from a child item.
    /// </summary>
    /// <param name="target">
    /// Clicked panel item.
    /// </param>
    private void OnItemHeaderClicked(NaiveCollapseItem target)
    {
        if (target.IsDisabled)
        {
            return;
        }

        ApplyToggle(target, nextState: !target.IsExpanded, fromHeaderClick: true);
    }

    /// <summary>
    /// Applies accordion constraints, transitions the target panel, and raises toggle/selection events.
    /// </summary>
    /// <param name="target">
    /// Target panel item.
    /// </param>
    /// <param name="nextState">
    /// Desired expanded state.
    /// </param>
    /// <param name="fromHeaderClick">
    /// <c>true</c> when triggered by clicking the panel header so <see cref="ItemHeaderClicked"/> is also raised.
    /// </param>
    private void ApplyToggle(NaiveCollapseItem target, bool nextState, bool fromHeaderClick)
    {
        if (IsAccordion && nextState)
        {
            foreach (NaiveCollapseItem other in _items)
            {
                if (!ReferenceEquals(other, target) && other.IsExpanded)
                {
                    other.SetExpanded(false, animate: _animate);
                }
            }
        }

        target.SetExpanded(nextState, animate: _animate);

        if (fromHeaderClick)
        {
            ItemHeaderClicked?.Invoke(
                new NaiveCollapseItemHeaderClickEventArgs(target.Key, nextState, target)
            );
        }

        ItemToggled?.Invoke(target.Key, nextState);
        ExpandedKeysChanged?.Invoke(ExpandedKeys);
    }

    /// <summary>
    /// Propagates updated container defaults to every registered child item.
    /// </summary>
    private void SyncAllItems()
    {
        foreach (NaiveCollapseItem item in _items)
        {
            item.SyncInheritedAppearance();
        }
    }

    /// <summary>
    /// Updates top hairline divider visibility on all items so only non-first items draw a separator.
    /// </summary>
    private void RefreshItemDividers()
    {
        for (int i = 0; i < _items.Count; i++)
        {
            _items[i].SetShowTopDivider(_showDividers && i > 0);
        }
    }
}
