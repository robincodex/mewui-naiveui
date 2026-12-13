using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specifies which edge of <see cref="NaiveTabs"/> hosts the tab header strip (mirrors NaiveUI <c>placement</c>).
/// </summary>
public enum NaiveTabPlacement
{
    /// <summary>
    /// Horizontal tab strip above the pane content (default).
    /// </summary>
    Top,

    /// <summary>
    /// Horizontal tab strip below the pane content.
    /// </summary>
    Bottom,

    /// <summary>
    /// Vertical tab column on the left side of the pane content.
    /// </summary>
    Left,

    /// <summary>
    /// Vertical tab column on the right side of the pane content.
    /// </summary>
    Right,
}

/// <summary>
/// Specifies horizontal distribution of tabs inside a horizontal <see cref="NaiveTabs"/> strip (mirrors NaiveUI <c>justify-content</c>).
/// </summary>
public enum NaiveTabJustify
{
    /// <summary>
    /// Packs tabs at the leading edge with standard spacing (default).
    /// </summary>
    Start,

    /// <summary>
    /// Centers the group of tabs horizontally.
    /// </summary>
    Center,

    /// <summary>
    /// Packs tabs at the trailing edge.
    /// </summary>
    End,

    /// <summary>
    /// Distributes equal space between tabs with edge tabs flush to the sides.
    /// </summary>
    SpaceBetween,

    /// <summary>
    /// Distributes equal space around each tab.
    /// </summary>
    SpaceAround,

    /// <summary>
    /// Distributes equal space between all tabs and both outer edges.
    /// </summary>
    SpaceEvenly,
}

/// <summary>
/// Represents a single tab pane hosted inside <see cref="NaiveTabs"/>.
/// </summary>
public sealed class NaiveTabPane
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTabPane"/> class.
    /// </summary>
    /// <param name="key">
    /// Unique tab identifier.
    /// </param>
    /// <param name="title">
    /// Tab header display title.
    /// </param>
    /// <param name="content">
    /// Optional tab content element.
    /// </param>
    /// <param name="closable">
    /// Whether this tab shows a close button when closable mode is active.
    /// </param>
    /// <param name="disabled">
    /// Whether the tab is disabled.
    /// </param>
    /// <param name="icon">
    /// Optional leading vector icon displayed next to the tab title.
    /// </param>
    public NaiveTabPane(
        string key,
        string title,
        Element? content = null,
        bool closable = true,
        bool disabled = false,
        NaiveIconKind icon = NaiveIconKind.None
    )
    {
        Key = key;
        Title = title;
        Content = content;
        Closable = closable;
        Disabled = disabled;
        Icon = icon;
    }

    /// <summary>
    /// Gets the unique identifier of the tab.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets or sets the header text of the tab.
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Gets or sets the content displayed when this tab is selected.
    /// </summary>
    public Element? Content { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this tab can be closed.
    /// </summary>
    public bool Closable { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this tab rejects user selection.
    /// </summary>
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets an optional leading vector icon for this tab header.
    /// </summary>
    public NaiveIconKind Icon { get; set; }
}

/// <summary>
/// Internal header bar renderer for <see cref="NaiveTabs"/> supporting Line, Bar, Segment, and Card styles,
/// 4 edge placements, VSync sliding indicator animation, justify-content distribution, and addable <c>+</c> triggers.
/// </summary>
internal sealed class NaiveTabStrip : Control
{
    /// <summary>
    /// NaiveUI canonical CSS easing curve <c>cubic-bezier(0.4, 0, 0.2, 1)</c> for sliding active indicators.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Sliding indicator transition duration in milliseconds.
    /// </summary>
    private const double IndicatorDurationMs = 220.0;

    /// <summary>
    /// Reference to the parent tabs collection.
    /// </summary>
    private readonly List<NaiveTabPane> _panes;

    /// <summary>
    /// Cached local hit rectangles for each tab header.
    /// </summary>
    private readonly List<Rect> _tabRects = [];

    /// <summary>
    /// Cached local hit rectangles for closable tab close icons.
    /// </summary>
    private readonly List<Rect> _closeRects = [];

    /// <summary>
    /// Cached local hit rectangle for the addable <c>+</c> button, or empty when hidden.
    /// </summary>
    private Rect _addButtonRect;

    /// <summary>
    /// Currently hovered tab index.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Currently hovered close button index.
    /// </summary>
    private int _hoveredCloseIndex = -1;

    /// <summary>
    /// Indicates whether the addable <c>+</c> button is currently hovered.
    /// </summary>
    private bool _hoveredAdd;

    /// <summary>
    /// Backing field for <see cref="SelectedIndex"/>.
    /// </summary>
    private int _selectedIndex = -1;

    /// <summary>
    /// Active VSync animation clock sliding the active indicator bar or segment pill.
    /// </summary>
    private AnimationClock? _indicatorClock;

    /// <summary>
    /// Starting local indicator bounds at the beginning of a slide transition.
    /// </summary>
    private Rect _animFromRect;

    /// <summary>
    /// Current interpolated local indicator bounds during animation.
    /// </summary>
    private Rect _animCurrentRect;

    /// <summary>
    /// Target local indicator bounds for the active transition.
    /// </summary>
    private Rect _animToRect;

    /// <summary>
    /// Indicates whether a slide animation is currently active.
    /// </summary>
    private bool _isAnimatingIndicator;

    /// <summary>
    /// Tracks whether this strip is attached to a live visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTabStrip"/> class.
    /// </summary>
    /// <param name="panes">
    /// Shared tab pane list owned by <see cref="NaiveTabs"/>.
    /// </param>
    internal NaiveTabStrip(List<NaiveTabPane> panes)
    {
        _panes = panes;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        FontSize = 14.0;
    }

    /// <summary>
    /// Gets or sets the selected tab index.
    /// </summary>
    internal int SelectedIndex
    {
        get => _selectedIndex;
        set => SetSelectedIndex(value, animate: true);
    }

    /// <summary>
    /// Gets or sets the visual tab header style.
    /// </summary>
    internal NaiveTabType TabType { get; set; } = NaiveTabType.Line;

    /// <summary>
    /// Gets or sets the edge placement of the tab strip.
    /// </summary>
    internal NaiveTabPlacement Placement { get; set; } = NaiveTabPlacement.Top;

    /// <summary>
    /// Gets or sets the horizontal distribution mode for horizontal Line/Bar strips.
    /// </summary>
    internal NaiveTabJustify JustifyContent { get; set; } = NaiveTabJustify.Start;

    /// <summary>
    /// Gets or sets the NaiveUI size tier.
    /// </summary>
    internal NaiveSize TabSize { get; set; } = NaiveSize.Medium;

    /// <summary>
    /// Gets or sets a value indicating whether tabs show close icons.
    /// </summary>
    internal bool IsClosable { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an addable <c>+</c> trigger button is shown at the end of the strip.
    /// </summary>
    internal bool IsAddable { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether active indicator bar/pill transitions animate smoothly.
    /// </summary>
    internal bool AnimateIndicator { get; set; } = true;

    /// <summary>
    /// Occurs when the user clicks a tab header.
    /// </summary>
    internal event Action<int>? TabSelected;

    /// <summary>
    /// Occurs when the user clicks a tab's close icon.
    /// </summary>
    internal event Action<int>? TabClosed;

    /// <summary>
    /// Occurs when the user clicks the addable <c>+</c> button.
    /// </summary>
    internal event Action? TabAdded;

    /// <summary>
    /// Gets a value indicating whether the strip lays out tabs vertically (<see cref="NaiveTabPlacement.Left"/> or <see cref="NaiveTabPlacement.Right"/>).
    /// </summary>
    internal bool IsVertical => Placement is NaiveTabPlacement.Left or NaiveTabPlacement.Right;

    /// <summary>
    /// Updates <see cref="SelectedIndex"/> and starts a smooth VSync slide transition for the active indicator when appropriate.
    /// </summary>
    /// <param name="nextIndex">
    /// New selected index.
    /// </param>
    /// <param name="animate">
    /// Whether to animate the indicator transition.
    /// </param>
    internal void SetSelectedIndex(int nextIndex, bool animate)
    {
        int prevIndex = _selectedIndex;
        _selectedIndex = nextIndex;

        if (
            !animate
            || !AnimateIndicator
            || !Application.IsRunning
            || !_isAttached
            || prevIndex < 0
            || nextIndex < 0
            || prevIndex == nextIndex
            || prevIndex >= _tabRects.Count
            || nextIndex >= _tabRects.Count
            || TabType == NaiveTabType.Card
        )
        {
            StopIndicatorAnimation();
            InvalidateVisual();
            return;
        }

        Rect fromRect = _isAnimatingIndicator ? _animCurrentRect : _tabRects[prevIndex];
        Rect toRect = _tabRects[nextIndex];
        StopIndicatorAnimation();

        _animFromRect = fromRect;
        _animToRect = toRect;
        _animCurrentRect = fromRect;
        _isAnimatingIndicator = true;

        AnimationClock clock = new(TimeSpan.FromMilliseconds(IndicatorDurationMs), StandardEasing)
        {
            TickCallback = p =>
            {
                double t = Math.Clamp(p, 0.0, 1.0);
                _animCurrentRect = new Rect(
                    _animFromRect.X + (_animToRect.X - _animFromRect.X) * t,
                    _animFromRect.Y + (_animToRect.Y - _animFromRect.Y) * t,
                    _animFromRect.Width + (_animToRect.Width - _animFromRect.Width) * t,
                    _animFromRect.Height + (_animToRect.Height - _animFromRect.Height) * t
                );
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _indicatorClock = null;
                _isAnimatingIndicator = false;
                _animCurrentRect = _animToRect;
                InvalidateVisual();
            },
        };
        _indicatorClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Measures strip dimensions for horizontal or vertical placement and the active <see cref="TabSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired tab strip size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double rowH = ResolveTabHeight();
        if (IsVertical)
        {
            double maxW = 108.0;
            foreach (NaiveTabPane pane in _panes)
            {
                double w = MeasureSingleTabWidth(pane);
                if (w > maxW)
                {
                    maxW = w;
                }
            }

            double totalH = _panes.Count * rowH + Math.Max(0, _panes.Count - 1) * 4.0;
            if (IsAddable)
            {
                totalH += rowH + 4.0;
            }

            return new Size(Math.Min(220.0, maxW + 12.0), Math.Max(rowH, totalH));
        }

        double width = double.IsInfinity(availableSize.Width) ? 320.0 : availableSize.Width;
        return new Size(width, rowH);
    }

    /// <summary>
    /// Renders Line, Bar, Segment, or Card tab headers in horizontal or vertical orientation with animated active indicators.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _tabRects.Clear();
        _closeRects.Clear();
        _addButtonRect = Rect.Empty;

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        if (_panes.Count == 0 && !IsAddable)
        {
            return;
        }

        if (IsVertical)
        {
            RenderVerticalStrip(context, palette);
            return;
        }

        if (TabType == NaiveTabType.Segment)
        {
            RenderSegmentStrip(context, palette);
            return;
        }

        RenderHorizontalStrip(context, palette);
    }

    /// <summary>
    /// Updates hovered tab, close icon, and add button indices on pointer movement.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int tabHit = FindRect(_tabRects, pos);
        int closeHit = FindRect(_closeRects, pos);
        bool addHit = _addButtonRect.Width > 0.0 && _addButtonRect.Contains(pos);

        if (tabHit != _hoveredIndex || closeHit != _hoveredCloseIndex || addHit != _hoveredAdd)
        {
            _hoveredIndex = tabHit;
            _hoveredCloseIndex = closeHit;
            _hoveredAdd = addHit;
            bool hand = addHit || closeHit >= 0 || (tabHit >= 0 && !_panes[tabHit].Disabled);
            Cursor = hand ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover highlights when the pointer leaves the strip.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredIndex != -1 || _hoveredCloseIndex != -1 || _hoveredAdd)
        {
            _hoveredIndex = -1;
            _hoveredCloseIndex = -1;
            _hoveredAdd = false;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles tab selection, close icon clicks, and add button clicks.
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

        Point pos = e.GetPosition(this);
        if (_addButtonRect.Width > 0.0 && _addButtonRect.Contains(pos))
        {
            e.Handled = true;
            TabAdded?.Invoke();
            return;
        }

        int closeHit = FindRect(_closeRects, pos);
        if (closeHit >= 0)
        {
            e.Handled = true;
            TabClosed?.Invoke(closeHit);
            return;
        }

        int tabHit = FindRect(_tabRects, pos);
        if (tabHit >= 0 && !_panes[tabHit].Disabled)
        {
            e.Handled = true;
            TabSelected?.Invoke(tabHit);
        }
    }

    /// <summary>
    /// Tracks visual attachment and cancels active slide animations when detached.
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
            StopIndicatorAnimation();
        }
    }

    /// <summary>
    /// Stops any active indicator clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        StopIndicatorAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Renders horizontal Line, Bar, and Card tabs with optional bottom/top placement, justify distribution, and add button.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    private void RenderHorizontalStrip(IGraphicsContext context, NaivePalette palette)
    {
        bool isBottom = Placement == NaiveTabPlacement.Bottom;
        double baselineY = isBottom ? Bounds.Y + 0.5 : Bounds.Bottom - 0.5;

        if (TabType is NaiveTabType.Line or NaiveTabType.Card)
        {
            context.DrawLine(
                new Point(Bounds.X, baselineY),
                new Point(Bounds.Right, baselineY),
                palette.Divider,
                1.0,
                pixelSnap: true
            );
        }

        double[] widths = new double[_panes.Count];
        double totalTabsW = 0.0;
        for (int i = 0; i < _panes.Count; i++)
        {
            widths[i] = MeasureSingleTabWidth(_panes[i]);
            totalTabsW += widths[i];
        }

        double defaultGap = TabType == NaiveTabType.Card ? 4.0 : 28.0;
        double addReserve = IsAddable ? 36.0 : 0.0;
        double availW = Math.Max(0.0, Bounds.Width - addReserve);
        double freeSpace = Math.Max(0.0, availW - totalTabsW);

        double startOffset = 0.0;
        double gap = defaultGap;
        if (TabType != NaiveTabType.Card && _panes.Count > 0)
        {
            switch (JustifyContent)
            {
                case NaiveTabJustify.Center:
                {
                    double used = totalTabsW + Math.Max(0, _panes.Count - 1) * defaultGap;
                    startOffset = Math.Max(0.0, (availW - used) * 0.5);
                    break;
                }
                case NaiveTabJustify.End:
                {
                    double used = totalTabsW + Math.Max(0, _panes.Count - 1) * defaultGap;
                    startOffset = Math.Max(0.0, availW - used);
                    break;
                }
                case NaiveTabJustify.SpaceBetween when _panes.Count > 1:
                    gap = freeSpace / (_panes.Count - 1);
                    break;
                case NaiveTabJustify.SpaceAround:
                    gap = freeSpace / _panes.Count;
                    startOffset = gap * 0.5;
                    break;
                case NaiveTabJustify.SpaceEvenly:
                    gap = freeSpace / (_panes.Count + 1);
                    startOffset = gap;
                    break;
            }
        }

        double cursorX = Bounds.X + startOffset;
        double fontSize = ResolveFontSize();

        for (int i = 0; i < _panes.Count; i++)
        {
            NaiveTabPane pane = _panes[i];
            bool selected = i == _selectedIndex;
            bool hovered = i == _hoveredIndex && !pane.Disabled;
            bool showClose = IsClosable && pane.Closable;
            double tabW = widths[i];

            Rect tabRect = new(cursorX, Bounds.Y, tabW, Bounds.Height);
            _tabRects.Add(new Rect(cursorX - Bounds.X, 0.0, tabW, Bounds.Height));

            if (TabType == NaiveTabType.Card)
            {
                Color cardBg = selected ? palette.CardBackground : palette.ActionBackground;
                context.FillRoundedRectangle(tabRect, 3.0, 3.0, cardBg);
                context.DrawRoundedRectangle(
                    tabRect,
                    3.0,
                    3.0,
                    palette.Divider,
                    1.0,
                    strokeInset: true
                );

                if (selected)
                {
                    context.DrawLine(
                        new Point(tabRect.X + 1.0, baselineY),
                        new Point(tabRect.Right - 1.0, baselineY),
                        palette.CardBackground,
                        2.0
                    );
                }
            }

            Color fg =
                pane.Disabled ? palette.TextDisabled
                : selected ? palette.Primary
                : hovered ? palette.PrimaryHover
                : palette.Text2;

            double padX = TabType == NaiveTabType.Card ? 16.0 : 2.0;
            double contentX = cursorX + padX;
            if (pane.Icon != NaiveIconKind.None)
            {
                double iconSide = fontSize;
                NaiveIcons.Draw(
                    context,
                    pane.Icon,
                    new Rect(
                        contentX,
                        Bounds.Y + (Bounds.Height - iconSide) * 0.5,
                        iconSide,
                        iconSide
                    ),
                    fg
                );
                contentX += iconSide + 6.0;
            }

            double closeReserve = showClose ? 18.0 : 0.0;
            Rect textRect = new(
                contentX,
                Bounds.Y,
                Math.Max(0.0, cursorX + tabW - padX - closeReserve - contentX),
                Bounds.Height
            );
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                pane.Title,
                textRect,
                fg,
                fontSize: fontSize,
                fontWeight: selected ? FontWeight.Medium : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (showClose)
            {
                const double iconSize = 11.0;
                double closeX = cursorX + tabW - padX - iconSize;
                double closeY = Bounds.Y + (Bounds.Height - iconSize) * 0.5;
                _closeRects.Add(
                    new Rect(
                        closeX - Bounds.X - 3.0,
                        closeY - Bounds.Y - 3.0,
                        iconSize + 6.0,
                        iconSize + 6.0
                    )
                );

                if (i == _hoveredCloseIndex)
                {
                    context.FillRoundedRectangle(
                        new Rect(closeX - 2.0, closeY - 2.0, iconSize + 4.0, iconSize + 4.0),
                        2.0,
                        2.0,
                        palette.HoverBackground
                    );
                }

                NaiveIcons.Draw(
                    context,
                    NaiveIconKind.Close,
                    new Rect(closeX, closeY, iconSize, iconSize),
                    palette.Text3
                );
            }
            else
            {
                _closeRects.Add(default);
            }

            cursorX += tabW + gap;
        }

        // Render addable '+' button at end of strip.
        if (IsAddable)
        {
            double addSide = Math.Min(32.0, Bounds.Height - 4.0);
            double addX = Math.Min(cursorX, Bounds.Right - addSide);
            double addY = Bounds.Y + (Bounds.Height - addSide) * 0.5;
            Rect addDraw = new(addX, addY, addSide, addSide);
            _addButtonRect = new Rect(addX - Bounds.X, addY - Bounds.Y, addSide, addSide);

            Color addBg = _hoveredAdd ? palette.HoverBackground : palette.ActionBackground;
            context.FillRoundedRectangle(addDraw, 3.0, 3.0, addBg);
            context.DrawRoundedRectangle(
                addDraw,
                3.0,
                3.0,
                palette.Divider,
                1.0,
                strokeInset: true
            );
            NaiveIcons.Draw(
                context,
                NaiveIconKind.Plus,
                new Rect(addX + (addSide - 12.0) * 0.5, addY + (addSide - 12.0) * 0.5, 12.0, 12.0),
                _hoveredAdd ? palette.Primary : palette.Text2
            );
        }

        // Animated 2px primary indicator bar for Line and Bar styles.
        if (
            TabType is NaiveTabType.Line or NaiveTabType.Bar
            && _selectedIndex >= 0
            && _selectedIndex < _tabRects.Count
        )
        {
            Rect activeLocal = _isAnimatingIndicator ? _animCurrentRect : _tabRects[_selectedIndex];
            double barY = isBottom ? Bounds.Y : Bounds.Bottom - 2.0;
            Rect bar = new(Bounds.X + activeLocal.X, barY, activeLocal.Width, 2.0);
            context.FillRoundedRectangle(bar, 1.0, 1.0, palette.Primary);
        }
    }

    /// <summary>
    /// Renders vertical Left/Right tab strips with vertical hairline divider and sliding vertical emerald indicator bar.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    private void RenderVerticalStrip(IGraphicsContext context, NaivePalette palette)
    {
        bool isRight = Placement == NaiveTabPlacement.Right;
        double lineX = isRight ? Bounds.X + 0.5 : Bounds.Right - 0.5;
        if (TabType is NaiveTabType.Line or NaiveTabType.Card)
        {
            context.DrawLine(
                new Point(lineX, Bounds.Y),
                new Point(lineX, Bounds.Bottom),
                palette.Divider,
                1.0,
                pixelSnap: true
            );
        }

        double rowH = ResolveTabHeight();
        double fontSize = ResolveFontSize();
        double cursorY = Bounds.Y;

        for (int i = 0; i < _panes.Count; i++)
        {
            NaiveTabPane pane = _panes[i];
            bool selected = i == _selectedIndex;
            bool hovered = i == _hoveredIndex && !pane.Disabled;
            bool showClose = IsClosable && pane.Closable;

            Rect tabRect = new(Bounds.X, cursorY, Bounds.Width, rowH);
            _tabRects.Add(new Rect(0.0, cursorY - Bounds.Y, Bounds.Width, rowH));

            if (TabType == NaiveTabType.Card)
            {
                Color bg = selected ? palette.CardBackground : palette.ActionBackground;
                context.FillRoundedRectangle(tabRect, 3.0, 3.0, bg);
                context.DrawRoundedRectangle(
                    tabRect,
                    3.0,
                    3.0,
                    palette.Divider,
                    1.0,
                    strokeInset: true
                );
            }
            else if (hovered)
            {
                context.FillRoundedRectangle(tabRect, 3.0, 3.0, palette.HoverBackground);
            }

            Color fg =
                pane.Disabled ? palette.TextDisabled
                : selected ? palette.Primary
                : hovered ? palette.PrimaryHover
                : palette.Text2;

            double contentX = Bounds.X + 12.0;
            if (pane.Icon != NaiveIconKind.None)
            {
                NaiveIcons.Draw(
                    context,
                    pane.Icon,
                    new Rect(contentX, cursorY + (rowH - fontSize) * 0.5, fontSize, fontSize),
                    fg
                );
                contentX += fontSize + 6.0;
            }

            double closeReserve = showClose ? 20.0 : 0.0;
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                pane.Title,
                new Rect(
                    contentX,
                    cursorY,
                    Math.Max(0.0, Bounds.Right - 12.0 - closeReserve - contentX),
                    rowH
                ),
                fg,
                fontSize: fontSize,
                fontWeight: selected ? FontWeight.Medium : FontWeight.Normal,
                horizontalAlignment: isRight ? TextAlignment.Left : TextAlignment.Right,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (showClose)
            {
                const double iconSize = 11.0;
                double closeX = Bounds.Right - 10.0 - iconSize;
                double closeY = cursorY + (rowH - iconSize) * 0.5;
                _closeRects.Add(
                    new Rect(
                        closeX - Bounds.X - 3.0,
                        closeY - Bounds.Y - 3.0,
                        iconSize + 6.0,
                        iconSize + 6.0
                    )
                );
                NaiveIcons.Draw(
                    context,
                    NaiveIconKind.Close,
                    new Rect(closeX, closeY, iconSize, iconSize),
                    palette.Text3
                );
            }
            else
            {
                _closeRects.Add(default);
            }

            cursorY += rowH + 4.0;
        }

        if (
            TabType is NaiveTabType.Line or NaiveTabType.Bar
            && _selectedIndex >= 0
            && _selectedIndex < _tabRects.Count
        )
        {
            Rect activeLocal = _isAnimatingIndicator ? _animCurrentRect : _tabRects[_selectedIndex];
            double barX = isRight ? Bounds.X : Bounds.Right - 2.0;
            Rect bar = new(barX, Bounds.Y + activeLocal.Y, 2.0, activeLocal.Height);
            context.FillRoundedRectangle(bar, 1.0, 1.0, palette.Primary);
        }
    }

    /// <summary>
    /// Renders equal-width NaiveUI Segment tabs inside a subtle pill container with animated sliding active pill.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    private void RenderSegmentStrip(IGraphicsContext context, NaivePalette palette)
    {
        Color railBg = palette.IsDark
            ? Color.FromArgb(20, 255, 255, 255)
            : Color.FromHex("#F3F3F5");
        context.FillRoundedRectangle(Bounds, 4.0, 4.0, railBg);

        if (_panes.Count == 0)
        {
            return;
        }

        const double inset = 3.0;
        double innerW = Math.Max(0.0, Bounds.Width - inset * 2.0);
        double innerH = Math.Max(0.0, Bounds.Height - inset * 2.0);
        double tabW = innerW / _panes.Count;

        for (int i = 0; i < _panes.Count; i++)
        {
            double x = inset + i * tabW;
            _tabRects.Add(new Rect(x, inset, tabW, innerH));
            _closeRects.Add(default);
        }

        // Draw animated elevated pill behind the selected tab label.
        if (_selectedIndex >= 0 && _selectedIndex < _tabRects.Count)
        {
            Rect activeLocal = _isAnimatingIndicator ? _animCurrentRect : _tabRects[_selectedIndex];
            Rect pillDraw = new(
                Bounds.X + activeLocal.X,
                Bounds.Y + activeLocal.Y,
                activeLocal.Width,
                activeLocal.Height
            );
            Color activePill = palette.IsDark ? Color.FromHex("#3A3A40") : palette.CardBackground;
            context.DrawBoxShadow(pillDraw, 3.0, 4.0, palette.ShadowColor, 0.0, 1.0);
            context.FillRoundedRectangle(pillDraw, 3.0, 3.0, activePill);
        }

        double fontSize = ResolveFontSize();
        for (int i = 0; i < _panes.Count; i++)
        {
            NaiveTabPane pane = _panes[i];
            bool selected = i == _selectedIndex;
            bool hovered = i == _hoveredIndex && !pane.Disabled;
            Rect tabRect = new(
                Bounds.X + _tabRects[i].X,
                Bounds.Y + _tabRects[i].Y,
                _tabRects[i].Width,
                _tabRects[i].Height
            );

            Color fg =
                pane.Disabled ? palette.TextDisabled
                : selected || hovered ? palette.Text1
                : palette.Text2;

            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                pane.Title,
                tabRect,
                fg,
                fontSize: fontSize,
                fontWeight: selected ? FontWeight.Medium : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Measures a single tab header's width including padding, optional icon, and optional close button.
    /// </summary>
    /// <param name="pane">
    /// Tab pane to measure.
    /// </param>
    /// <returns>
    /// Desired header width in DIPs.
    /// </returns>
    private double MeasureSingleTabWidth(NaiveTabPane pane)
    {
        double fontSize = ResolveFontSize();
        double textW;
        try
        {
            Size s = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                pane.Title,
                double.PositiveInfinity,
                fontSize: fontSize,
                fontWeight: FontWeight.Medium,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            textW = Math.Ceiling(s.Width);
        }
        catch (InvalidOperationException)
        {
            textW = pane.Title.Length * fontSize * 0.65;
        }

        double padX = TabType == NaiveTabType.Card ? 16.0 : (IsVertical ? 12.0 : 2.0);
        double iconW = pane.Icon != NaiveIconKind.None ? fontSize + 6.0 : 0.0;
        double closeW = IsClosable && pane.Closable ? 18.0 : 0.0;
        return textW + padX * 2.0 + iconW + closeW + 2.0;
    }

    /// <summary>
    /// Resolves tab row height in DIPs from <see cref="TabSize"/> and <see cref="TabType"/>.
    /// </summary>
    /// <returns>
    /// Row height in DIPs.
    /// </returns>
    private double ResolveTabHeight() =>
        TabSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 32.0,
            NaiveSize.Large => 46.0,
            _ => TabType is NaiveTabType.Segment or NaiveTabType.Card ? 38.0 : 40.0,
        };

    /// <summary>
    /// Resolves tab title font size in DIPs from <see cref="TabSize"/>.
    /// </summary>
    /// <returns>
    /// Font size in DIPs.
    /// </returns>
    private double ResolveFontSize() =>
        TabSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 13.0,
            NaiveSize.Large => 15.0,
            _ => 14.0,
        };

    /// <summary>
    /// Stops and clears any running indicator slide clock.
    /// </summary>
    private void StopIndicatorAnimation()
    {
        if (_indicatorClock is not null)
        {
            _indicatorClock.Stop();
            _indicatorClock = null;
        }

        _isAnimatingIndicator = false;
    }

    /// <summary>
    /// Finds the first non-empty rectangle containing <paramref name="pos"/>.
    /// </summary>
    /// <param name="rects">
    /// Candidate hit rectangles.
    /// </param>
    /// <param name="pos">
    /// Local pointer coordinates.
    /// </param>
    /// <returns>
    /// Matching index or <c>-1</c>.
    /// </returns>
    private static int FindRect(List<Rect> rects, Point pos)
    {
        for (int i = 0; i < rects.Count; i++)
        {
            if (rects[i].Width > 0.0 && rects[i].Contains(pos))
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>
/// NaiveUI tabbed navigation container matching <c>n-tabs</c> with Line, Bar, Segment, and Card styles,
/// VSync animated active indicator bar/pill, Top/Bottom/Left/Right placements, Prefix/Suffix header slots,
/// addable &amp; closable tabs, justify-content distribution, and <see cref="BeforeLeave"/> navigation guards.
/// </summary>
public class NaiveTabs : UserControl
{
    /// <summary>
    /// Registered tab panes.
    /// </summary>
    private readonly List<NaiveTabPane> _panes = [];

    /// <summary>
    /// Visual tab header strip.
    /// </summary>
    private readonly NaiveTabStrip _strip;

    /// <summary>
    /// Optional leading slot aligned beside the tab strip (mirrors <c>#prefix</c>).
    /// </summary>
    private readonly ContentControl _prefixHost;

    /// <summary>
    /// Optional trailing slot aligned beside the tab strip (mirrors <c>#suffix</c>).
    /// </summary>
    private readonly ContentControl _suffixHost;

    /// <summary>
    /// Header bar dock panel combining <see cref="_prefixHost"/>, <see cref="_strip"/>, and <see cref="_suffixHost"/>.
    /// </summary>
    private readonly DockPanel _headerBar;

    /// <summary>
    /// Host container displaying the active tab pane's content.
    /// </summary>
    private readonly ContentControl _contentHost;

    /// <summary>
    /// Root dock panel arranging <see cref="_headerBar"/> and <see cref="_contentHost"/> according to <see cref="Placement"/>.
    /// </summary>
    private readonly DockPanel _rootDock;

    /// <summary>
    /// Occurs whenever the active tab selection changes.
    /// </summary>
    public event Action<NaiveTabPane, int>? SelectionChanged;

    /// <summary>
    /// Occurs when the user clicks a tab's close button.
    /// </summary>
    public event Action<NaiveTabPane, int>? TabClosed;

    /// <summary>
    /// Occurs when the user clicks the addable <c>+</c> tab button.
    /// </summary>
    public event Action? TabAdded;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTabs"/> class.
    /// </summary>
    public NaiveTabs()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _strip = new NaiveTabStrip(_panes);
        _strip.TabSelected += SelectIndex;
        _strip.TabClosed += HandleTabClose;
        _strip.TabAdded += () => TabAdded?.Invoke();

        _prefixHost = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0.0, 0.0, 12.0, 0.0),
            IsVisible = false,
        };
        _suffixHost = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12.0, 0.0, 0.0, 0.0),
            IsVisible = false,
        };

        _headerBar = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_prefixHost, Dock.Left);
        DockPanel.SetDock(_suffixHost, Dock.Right);
        _headerBar.Add(_prefixHost);
        _headerBar.Add(_suffixHost);
        _headerBar.Add(_strip);

        _contentHost = new ContentControl();
        _rootDock = new DockPanel { LastChildFill = true };
        RebuildRootLayout();
        Content = _rootDock;
    }

    /// <summary>
    /// Gets the read-only list of tab panes.
    /// </summary>
    public IReadOnlyList<NaiveTabPane> Panes => _panes;

    /// <summary>
    /// Gets or sets the zero-based index of the active tab.
    /// </summary>
    public int SelectedIndex
    {
        get => _strip.SelectedIndex;
        set => SelectIndex(value);
    }

    /// <summary>
    /// Gets or sets the unique key of the active tab.
    /// </summary>
    public string? SelectedKey
    {
        get => SelectedPane?.Key;
        set
        {
            if (value is not null)
            {
                SelectKey(value);
            }
        }
    }

    /// <summary>
    /// Gets the currently selected <see cref="NaiveTabPane"/>, or <c>null</c> when no tabs exist.
    /// </summary>
    public NaiveTabPane? SelectedPane =>
        _strip.SelectedIndex >= 0 && _strip.SelectedIndex < _panes.Count
            ? _panes[_strip.SelectedIndex]
            : null;

    /// <summary>
    /// Gets or sets the visual style of the tab strip (<see cref="NaiveTabType.Line"/>, <see cref="NaiveTabType.Bar"/>, <see cref="NaiveTabType.Segment"/>, or <see cref="NaiveTabType.Card"/>).
    /// </summary>
    public NaiveTabType TabType
    {
        get => _strip.TabType;
        set
        {
            _strip.TabType = value;
            _strip.InvalidateMeasure();
            _strip.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets which edge hosts the tab strip (<see cref="NaiveTabPlacement.Top"/>, <see cref="NaiveTabPlacement.Bottom"/>, <see cref="NaiveTabPlacement.Left"/>, or <see cref="NaiveTabPlacement.Right"/>).
    /// </summary>
    public NaiveTabPlacement Placement
    {
        get => _strip.Placement;
        set
        {
            if (_strip.Placement != value)
            {
                _strip.Placement = value;
                RebuildRootLayout();
            }
        }
    }

    /// <summary>
    /// Gets or sets horizontal tab alignment distribution for horizontal Line/Bar strips (mirrors <c>justify-content</c>).
    /// </summary>
    public NaiveTabJustify JustifyContent
    {
        get => _strip.JustifyContent;
        set
        {
            if (_strip.JustifyContent != value)
            {
                _strip.JustifyContent = value;
                _strip.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier (<see cref="NaiveSize.Small"/>, <see cref="NaiveSize.Medium"/>, or <see cref="NaiveSize.Large"/>).
    /// </summary>
    public NaiveSize TabSize
    {
        get => _strip.TabSize;
        set
        {
            if (_strip.TabSize != value)
            {
                _strip.TabSize = value;
                _strip.InvalidateMeasure();
                _strip.InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether tabs show close icons.
    /// </summary>
    public bool IsClosable
    {
        get => _strip.IsClosable;
        set
        {
            _strip.IsClosable = value;
            _strip.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether an addable <c>+</c> button is displayed at the end of the strip (mirrors <c>addable</c>).
    /// </summary>
    public bool IsAddable
    {
        get => _strip.IsAddable;
        set
        {
            _strip.IsAddable = value;
            _strip.InvalidateMeasure();
            _strip.InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether active indicator bar/pill transitions animate smoothly (mirrors <c>animated</c>).
    /// </summary>
    public bool Animated
    {
        get => _strip.AnimateIndicator;
        set => _strip.AnimateIndicator = value;
    }

    /// <summary>
    /// Gets or sets an optional prefix element placed before the tab headers (mirrors <c>#prefix</c>).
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
    /// Gets or sets an optional suffix element placed after the tab headers (mirrors <c>#suffix</c>).
    /// </summary>
    public Element? Suffix
    {
        get => _suffixHost.Content;
        set
        {
            _suffixHost.Content = value;
            _suffixHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional navigation guard receiving <c>(nextKey, currentKey)</c>; returning <c>false</c> cancels tab switching (mirrors <c>on-before-leave</c>).
    /// </summary>
    public Func<string, string?, bool>? BeforeLeave { get; set; }

    /// <summary>
    /// Configures <see cref="TabType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Desired tab header presentation style.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs SetType(NaiveTabType type)
    {
        TabType = type;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Tab strip edge placement.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs SetPlacement(NaiveTabPlacement placement)
    {
        Placement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="JustifyContent"/> fluently.
    /// </summary>
    /// <param name="justify">
    /// Horizontal tab distribution mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs SetJustifyContent(NaiveTabJustify justify)
    {
        JustifyContent = justify;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TabSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Tab size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs SetSize(NaiveSize size)
    {
        TabSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClosable"/> fluently.
    /// </summary>
    /// <param name="closable">
    /// Whether tabs can be closed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs Closable(bool closable = true)
    {
        IsClosable = closable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsAddable"/> fluently.
    /// </summary>
    /// <param name="addable">
    /// Whether the addable <c>+</c> button is displayed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs Addable(bool addable = true)
    {
        IsAddable = addable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> and <see cref="Suffix"/> slots fluently.
    /// </summary>
    /// <param name="prefix">
    /// Optional leading slot element.
    /// </param>
    /// <param name="suffix">
    /// Optional trailing slot element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs SetSlots(Element? prefix = null, Element? suffix = null)
    {
        if (prefix is not null)
        {
            Prefix = prefix;
        }

        if (suffix is not null)
        {
            Suffix = suffix;
        }

        return this;
    }

    /// <summary>
    /// Adds a new tab pane fluently and selects it automatically if it is the first tab.
    /// </summary>
    /// <param name="key">
    /// Unique tab identifier.
    /// </param>
    /// <param name="title">
    /// Display title.
    /// </param>
    /// <param name="content">
    /// Tab body content.
    /// </param>
    /// <param name="closable">
    /// Whether this pane is closable.
    /// </param>
    /// <param name="disabled">
    /// Whether this pane is disabled.
    /// </param>
    /// <param name="icon">
    /// Optional leading vector icon.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs AddTab(
        string key,
        string title,
        Element? content = null,
        bool closable = true,
        bool disabled = false,
        NaiveIconKind icon = NaiveIconKind.None
    )
    {
        _panes.Add(new NaiveTabPane(key, title, content, closable, disabled, icon));
        if (_panes.Count == 1)
        {
            _strip.SetSelectedIndex(0, animate: false);
            _contentHost.Content = content;
        }

        _strip.InvalidateMeasure();
        _strip.InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Removes a tab by key and adjusts <see cref="SelectedIndex"/> cleanly.
    /// </summary>
    /// <param name="key">
    /// Tab identifier to remove.
    /// </param>
    /// <returns>
    /// <c>true</c> if a tab was removed; otherwise <c>false</c>.
    /// </returns>
    public bool RemoveTab(string key)
    {
        int index = _panes.FindIndex(p => string.Equals(p.Key, key, StringComparison.Ordinal));
        if (index < 0)
        {
            return false;
        }

        _panes.RemoveAt(index);
        if (_panes.Count == 0)
        {
            _strip.SetSelectedIndex(-1, animate: false);
            _contentHost.Content = null;
        }
        else
        {
            int nextIndex = Math.Clamp(_strip.SelectedIndex, 0, _panes.Count - 1);
            _strip.SetSelectedIndex(nextIndex, animate: false);
            _contentHost.Content = _panes[nextIndex].Content;
        }

        _strip.InvalidateMeasure();
        _strip.InvalidateVisual();
        return true;
    }

    /// <summary>
    /// Selects a tab by unique <paramref name="key"/> if present and enabled.
    /// </summary>
    /// <param name="key">
    /// Tab key to select.
    /// </param>
    /// <returns>
    /// <c>true</c> if found and selected; otherwise <c>false</c>.
    /// </returns>
    public bool SelectKey(string key)
    {
        int index = _panes.FindIndex(p => string.Equals(p.Key, key, StringComparison.Ordinal));
        if (index < 0)
        {
            return false;
        }

        SelectIndex(index);
        return _strip.SelectedIndex == index;
    }

    /// <summary>
    /// Selects a tab by index after consulting <see cref="BeforeLeave"/>, updating the active indicator and displayed pane content.
    /// </summary>
    /// <param name="index">
    /// Zero-based tab index.
    /// </param>
    public void SelectIndex(int index)
    {
        if (index < 0 || index >= _panes.Count || _panes[index].Disabled)
        {
            return;
        }

        NaiveTabPane nextPane = _panes[index];
        string? prevKey = SelectedPane?.Key;
        if (
            !string.Equals(prevKey, nextPane.Key, StringComparison.Ordinal)
            && BeforeLeave is not null
            && !BeforeLeave(nextPane.Key, prevKey)
        )
        {
            return;
        }

        _strip.SetSelectedIndex(index, animate: true);
        _contentHost.Content = nextPane.Content;
        SelectionChanged?.Invoke(nextPane, index);
    }

    /// <summary>
    /// Reconfigures <see cref="_rootDock"/> docking and content margins when <see cref="Placement"/> changes.
    /// </summary>
    private void RebuildRootLayout()
    {
        _rootDock.Clear();
        Dock dock = Placement switch
        {
            NaiveTabPlacement.Bottom => Dock.Bottom,
            NaiveTabPlacement.Left => Dock.Left,
            NaiveTabPlacement.Right => Dock.Right,
            _ => Dock.Top,
        };

        Element headerElement = _strip.IsVertical ? _strip : _headerBar;
        if (_strip.IsVertical)
        {
            _headerBar.Remove(_strip);
            _strip.HorizontalAlignment = HorizontalAlignment.Left;
            _strip.VerticalAlignment = VerticalAlignment.Stretch;
        }
        else
        {
            _strip.HorizontalAlignment = HorizontalAlignment.Stretch;
            _strip.VerticalAlignment = VerticalAlignment.Center;
            if (!_headerBar.Children.Contains(_strip))
            {
                _headerBar.Add(_strip);
            }
        }

        _contentHost.Margin = Placement switch
        {
            NaiveTabPlacement.Bottom => new Thickness(0.0, 0.0, 0.0, 12.0),
            NaiveTabPlacement.Left => new Thickness(16.0, 0.0, 0.0, 0.0),
            NaiveTabPlacement.Right => new Thickness(0.0, 0.0, 16.0, 0.0),
            _ => new Thickness(0.0, 12.0, 0.0, 0.0),
        };

        DockPanel.SetDock(headerElement, dock);
        _rootDock.Add(headerElement);
        _rootDock.Add(_contentHost);
        _strip.InvalidateMeasure();
        _strip.InvalidateVisual();
        InvalidateMeasure();
    }

    /// <summary>
    /// Raises <see cref="TabClosed"/> and removes the closed tab pane.
    /// </summary>
    /// <param name="index">
    /// Zero-based index of the closed tab.
    /// </param>
    private void HandleTabClose(int index)
    {
        if (index < 0 || index >= _panes.Count)
        {
            return;
        }

        NaiveTabPane closed = _panes[index];
        TabClosed?.Invoke(closed, index);
        RemoveTab(closed.Key);
    }
}
