using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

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
    public NaiveTabPane(
        string key,
        string title,
        Element? content = null,
        bool closable = true,
        bool disabled = false
    )
    {
        Key = key;
        Title = title;
        Content = content;
        Closable = closable;
        Disabled = disabled;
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
}

/// <summary>
/// Internal header bar renderer for <see cref="NaiveTabs"/> supporting Line, Segment, and Card styles.
/// </summary>
internal sealed class NaiveTabStrip : Control
{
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
    /// Currently hovered tab index.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Currently hovered close button index.
    /// </summary>
    private int _hoveredCloseIndex = -1;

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
    internal int SelectedIndex { get; set; }

    /// <summary>
    /// Gets or sets the visual tab header style.
    /// </summary>
    internal NaiveTabType TabType { get; set; } = NaiveTabType.Line;

    /// <summary>
    /// Gets or sets a value indicating whether tabs show close icons.
    /// </summary>
    internal bool IsClosable { get; set; }

    /// <summary>
    /// Occurs when the user clicks a tab header.
    /// </summary>
    internal event Action<int>? TabSelected;

    /// <summary>
    /// Occurs when the user clicks a tab's close icon.
    /// </summary>
    internal event Action<int>? TabClosed;

    /// <summary>
    /// Measures the strip height according to <see cref="TabType"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired tab strip size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double height = TabType switch
        {
            NaiveTabType.Segment => 38.0,
            NaiveTabType.Card => 38.0,
            _ => 40.0,
        };
        double width = double.IsInfinity(availableSize.Width) ? 320.0 : availableSize.Width;
        return new Size(width, height);
    }

    /// <summary>
    /// Renders Line, Segment, or Card tab headers with active indicator bar and optional close buttons.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _tabRects.Clear();
        _closeRects.Clear();

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        if (_panes.Count == 0)
        {
            return;
        }

        if (TabType == NaiveTabType.Segment)
        {
            RenderSegmentStrip(context, palette);
            return;
        }

        // Draw bottom divider baseline for Line and Card styles.
        double baselineY = Bounds.Y + Bounds.Height - 0.5;
        context.DrawLine(
            new Point(Bounds.X, baselineY),
            new Point(Bounds.X + Bounds.Width, baselineY),
            palette.Divider,
            1.0,
            pixelSnap: true
        );

        double cursorX = Bounds.X;
        double gap = TabType == NaiveTabType.Card ? 4.0 : 28.0;

        for (int i = 0; i < _panes.Count; i++)
        {
            NaiveTabPane pane = _panes[i];
            bool selected = i == SelectedIndex;
            bool hovered = i == _hoveredIndex && !pane.Disabled;
            bool showClose = IsClosable && pane.Closable;

            Size textSize = MeasureEngineText(
                pane.Title.AsSpan(),
                double.PositiveInfinity,
                TextWrapping.NoWrap,
                transient: true
            );

            double padX = TabType == NaiveTabType.Card ? 16.0 : 2.0;
            double closeReserve = showClose ? 18.0 : 0.0;
            double tabW = Math.Ceiling(textSize.Width) + padX * 2.0 + closeReserve;
            Rect tabRect = new(cursorX, Bounds.Y, tabW, Bounds.Height);

            _tabRects.Add(new Rect(cursorX - Bounds.X, 0, tabW, Bounds.Height));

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

                // Mask bottom border on the active card tab so it merges into the content panel.
                if (selected)
                {
                    context.DrawLine(
                        new Point(tabRect.X + 1.0, baselineY),
                        new Point(tabRect.X + tabRect.Width - 1.0, baselineY),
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

            Rect textRect = new(
                cursorX + padX,
                Bounds.Y,
                Math.Ceiling(textSize.Width) + 2.0,
                Bounds.Height
            );
            DrawEngineText(
                context,
                pane.Title.AsSpan(),
                textRect,
                fg,
                TextAlignment.Left,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );

            if (showClose)
            {
                const double iconSize = 11.0;
                double closeX = cursorX + tabW - padX - iconSize;
                double closeY = Bounds.Y + (Bounds.Height - iconSize) * 0.5;
                Rect iconRect = new(closeX, closeY, iconSize, iconSize);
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

                NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, palette.Text3);
            }
            else
            {
                _closeRects.Add(default);
            }

            // Draw NaiveUI signature 2px bottom primary indicator bar on Line mode.
            if (TabType == NaiveTabType.Line && selected)
            {
                Rect bar = new(cursorX, Bounds.Y + Bounds.Height - 2.0, tabW, 2.0);
                context.FillRoundedRectangle(bar, 1.0, 1.0, palette.Primary);
            }

            cursorX += tabW + gap;
        }
    }

    /// <summary>
    /// Renders equal-width NaiveUI Segment tabs inside a subtle pill container.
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

        const double inset = 3.0;
        double innerW = Math.Max(0, Bounds.Width - inset * 2.0);
        double innerH = Math.Max(0, Bounds.Height - inset * 2.0);
        double tabW = innerW / _panes.Count;

        for (int i = 0; i < _panes.Count; i++)
        {
            NaiveTabPane pane = _panes[i];
            bool selected = i == SelectedIndex;
            bool hovered = i == _hoveredIndex && !pane.Disabled;
            double x = Bounds.X + inset + i * tabW;
            Rect tabRect = new(x, Bounds.Y + inset, tabW, innerH);

            _tabRects.Add(new Rect(x - Bounds.X, inset, tabW, innerH));
            _closeRects.Add(default);

            if (selected)
            {
                Color activePill = palette.IsDark
                    ? Color.FromHex("#3A3A40")
                    : palette.CardBackground;
                context.DrawBoxShadow(tabRect, 3.0, 4.0, palette.ShadowColor, 0.0, 1.0);
                context.FillRoundedRectangle(tabRect, 3.0, 3.0, activePill);
            }

            Color fg =
                pane.Disabled ? palette.TextDisabled
                : selected ? palette.Text1
                : hovered ? palette.Text1
                : palette.Text2;

            DrawEngineText(
                context,
                pane.Title.AsSpan(),
                tabRect,
                fg,
                TextAlignment.Center,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Updates hovered tab and close icon indices on pointer movement.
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

        if (tabHit != _hoveredIndex || closeHit != _hoveredCloseIndex)
        {
            _hoveredIndex = tabHit;
            _hoveredCloseIndex = closeHit;
            Cursor = tabHit >= 0 && !_panes[tabHit].Disabled ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover highlights when the pointer leaves the strip.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredIndex != -1 || _hoveredCloseIndex != -1)
        {
            _hoveredIndex = -1;
            _hoveredCloseIndex = -1;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles tab selection and close icon clicks.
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
            if (rects[i].Width > 0 && rects[i].Contains(pos))
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>
/// NaiveUI tabbed navigation container supporting Line, Segment, and Card styles with closable tabs.
/// </summary>
/// <remarks>
/// Mirrors <c>导航组件/标签页</c> from the Sketch design library with crisp active indicators and dynamic content hosting.
/// </remarks>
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
    /// Host container displaying the active tab pane's content.
    /// </summary>
    private readonly ContentControl _contentHost;

    /// <summary>
    /// Occurs whenever the active tab selection changes.
    /// </summary>
    public event Action<NaiveTabPane, int>? SelectionChanged;

    /// <summary>
    /// Occurs when the user clicks a tab's close button.
    /// </summary>
    public event Action<NaiveTabPane, int>? TabClosed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTabs"/> class.
    /// </summary>
    public NaiveTabs()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _strip = new NaiveTabStrip(_panes);
        _strip.TabSelected += SelectIndex;
        _strip.TabClosed += HandleTabClose;

        _contentHost = new ContentControl { Margin = new Thickness(0, 12, 0, 0) };

        StackPanel stack = new() { Orientation = Orientation.Vertical, Spacing = 0 };
        stack.Add(_strip);
        stack.Add(_contentHost);
        Content = stack;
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
    /// Gets the currently selected <see cref="NaiveTabPane"/>, or <c>null</c> when no tabs exist.
    /// </summary>
    public NaiveTabPane? SelectedPane =>
        _strip.SelectedIndex >= 0 && _strip.SelectedIndex < _panes.Count
            ? _panes[_strip.SelectedIndex]
            : null;

    /// <summary>
    /// Gets or sets the visual style of the tab strip.
    /// </summary>
    public NaiveTabType TabType
    {
        get => _strip.TabType;
        set
        {
            _strip.TabType = value;
            _strip.InvalidateVisual();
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
    /// <returns>
    /// The current <see cref="NaiveTabs"/> instance.
    /// </returns>
    public NaiveTabs AddTab(
        string key,
        string title,
        Element? content = null,
        bool closable = true,
        bool disabled = false
    )
    {
        _panes.Add(new NaiveTabPane(key, title, content, closable, disabled));
        if (_panes.Count == 1)
        {
            _strip.SelectedIndex = 0;
            _contentHost.Content = content;
        }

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
            _strip.SelectedIndex = -1;
            _contentHost.Content = null;
        }
        else
        {
            int nextIndex = Math.Clamp(_strip.SelectedIndex, 0, _panes.Count - 1);
            _strip.SelectedIndex = nextIndex;
            _contentHost.Content = _panes[nextIndex].Content;
        }

        _strip.InvalidateVisual();
        return true;
    }

    /// <summary>
    /// Selects a tab by index and updates the displayed pane content.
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

        _strip.SelectedIndex = index;
        _contentHost.Content = _panes[index].Content;
        _strip.InvalidateVisual();
        SelectionChanged?.Invoke(_panes[index], index);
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
