using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI pagination bar with smart page window ellipsis, previous/next navigation, and Sketch 28×28 page buttons.
/// </summary>
/// <remarks>
/// Mirrors <c>导航组件/分页</c> from the Sketch design library: 28×28 buttons, 3px corner radius,
/// emerald outlined active page button, and automatic ellipsis collapsing for large page counts.
/// </remarks>
public class NaivePagination : Control
{
    /// <summary>
    /// Standard Sketch page button square size in DIPs.
    /// </summary>
    private const double ButtonSide = 28.0;

    /// <summary>
    /// Horizontal gap between pagination buttons in DIPs.
    /// </summary>
    private const double ButtonGap = 6.0;

    /// <summary>
    /// Represents a single rendered button slot in the pagination strip.
    /// </summary>
    /// <param name="LocalRect">
    /// Local hit-test rectangle.
    /// </param>
    /// <param name="TargetPage">
    /// Target 1-based page number, or <c>-1</c> for non-clickable disabled slots.
    /// </param>
    /// <param name="IsEnabled">
    /// Whether the button accepts clicks.
    /// </param>
    private readonly record struct PageButtonSlot(Rect LocalRect, int TargetPage, bool IsEnabled);

    /// <summary>
    /// Cached interactive button slots calculated during rendering.
    /// </summary>
    private readonly List<PageButtonSlot> _slots = [];

    /// <summary>
    /// Currently hovered slot index, or <c>-1</c>.
    /// </summary>
    private int _hoveredSlot = -1;

    /// <summary>
    /// Backing field for <see cref="Page"/>.
    /// </summary>
    private int _page = 1;

    /// <summary>
    /// Backing field for <see cref="PageCount"/>.
    /// </summary>
    private int _pageCount = 1;

    /// <summary>
    /// Occurs whenever <see cref="Page"/> changes due to user interaction or navigation.
    /// </summary>
    public event Action<int>? PageChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePagination"/> class.
    /// </summary>
    public NaivePagination()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePagination"/> class with page and total page count.
    /// </summary>
    /// <param name="page">
    /// Initial 1-based current page.
    /// </param>
    /// <param name="pageCount">
    /// Total number of pages.
    /// </param>
    public NaivePagination(int page, int pageCount)
        : this()
    {
        _pageCount = Math.Max(1, pageCount);
        _page = Math.Clamp(page, 1, _pageCount);
    }

    /// <summary>
    /// Gets or sets the 1-based active page index.
    /// </summary>
    public int Page
    {
        get => _page;
        set
        {
            int clamped = Math.Clamp(value, 1, _pageCount);
            if (_page != clamped)
            {
                _page = clamped;
                InvalidateVisual();
                PageChanged?.Invoke(_page);
            }
        }
    }

    /// <summary>
    /// Gets or sets the total number of available pages (minimum 1).
    /// </summary>
    public int PageCount
    {
        get => _pageCount;
        set
        {
            _pageCount = Math.Max(1, value);
            _page = Math.Clamp(_page, 1, _pageCount);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Computes the ordered sequence of visible page tokens (<c>&gt; 0</c> for page numbers, <c>0</c> for ellipsis).
    /// </summary>
    /// <param name="currentPage">
    /// Current 1-based page number.
    /// </param>
    /// <param name="totalPages">
    /// Total number of pages.
    /// </param>
    /// <returns>
    /// List of page numbers and ellipsis placeholders (<c>0</c>).
    /// </returns>
    public static IReadOnlyList<int> BuildPageTokens(int currentPage, int totalPages)
    {
        int total = Math.Max(1, totalPages);
        int current = Math.Clamp(currentPage, 1, total);

        if (total <= 7)
        {
            return Enumerable.Range(1, total).ToList();
        }

        List<int> tokens = [1];
        int windowStart = Math.Max(2, current - 1);
        int windowEnd = Math.Min(total - 1, current + 1);

        if (current <= 3)
        {
            windowStart = 2;
            windowEnd = 5;
        }
        else if (current >= total - 2)
        {
            windowStart = total - 4;
            windowEnd = total - 1;
        }

        if (windowStart > 2)
        {
            tokens.Add(0);
        }

        for (int p = windowStart; p <= windowEnd; p++)
        {
            tokens.Add(p);
        }

        if (windowEnd < total - 1)
        {
            tokens.Add(0);
        }

        tokens.Add(total);
        return tokens;
    }

    /// <summary>
    /// Measures total pagination width across prev, page tokens, and next buttons.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired pagination bar size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        IReadOnlyList<int> tokens = BuildPageTokens(_page, _pageCount);
        int totalButtons = tokens.Count + 2;
        double width = totalButtons * ButtonSide + Math.Max(0, totalButtons - 1) * ButtonGap;
        return new Size(width, ButtonSide);
    }

    /// <summary>
    /// Renders previous arrow, page numbers/ellipses, and next arrow buttons.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _slots.Clear();
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IReadOnlyList<int> tokens = BuildPageTokens(_page, _pageCount);

        double cursorX = Bounds.X;
        int slotIndex = 0;

        // Previous button.
        bool canPrev = IsEffectivelyEnabled && _page > 1;
        DrawNavButton(context, palette, cursorX, NaiveIconKind.ChevronLeft, canPrev, slotIndex);
        _slots.Add(
            new PageButtonSlot(
                new Rect(cursorX - Bounds.X, 0, ButtonSide, ButtonSide),
                _page - 1,
                canPrev
            )
        );
        cursorX += ButtonSide + ButtonGap;
        slotIndex++;

        // Page number & ellipsis buttons.
        for (int i = 0; i < tokens.Count; i++)
        {
            int token = tokens[i];
            Rect rect = new(cursorX, Bounds.Y, ButtonSide, ButtonSide);
            Rect localRect = new(cursorX - Bounds.X, 0, ButtonSide, ButtonSide);

            if (token == 0)
            {
                // Fast-jump ellipsis (+/- 5 pages).
                bool isLeftEllipsis = i < tokens.Count / 2;
                int jumpTarget = isLeftEllipsis
                    ? Math.Max(1, _page - 5)
                    : Math.Min(_pageCount, _page + 5);
                bool hovered = slotIndex == _hoveredSlot && IsEffectivelyEnabled;

                if (hovered)
                {
                    context.FillRoundedRectangle(rect, 3.0, 3.0, palette.HoverBackground);
                }

                DrawEngineText(
                    context,
                    "...".AsSpan(),
                    rect,
                    hovered ? palette.Primary : palette.Text3,
                    TextAlignment.Center,
                    TextAlignment.Center,
                    TextWrapping.NoWrap,
                    TextTrimming.None,
                    owner: this,
                    transient: true
                );
                _slots.Add(new PageButtonSlot(localRect, jumpTarget, IsEffectivelyEnabled));
            }
            else
            {
                bool active = token == _page;
                bool hovered = slotIndex == _hoveredSlot && IsEffectivelyEnabled;

                if (active)
                {
                    Color activeBorder = IsEffectivelyEnabled ? palette.Primary : palette.Border;
                    context.DrawRoundedRectangle(
                        rect,
                        3.0,
                        3.0,
                        activeBorder,
                        1.0,
                        strokeInset: true
                    );
                }
                else if (hovered)
                {
                    context.FillRoundedRectangle(rect, 3.0, 3.0, palette.HoverBackground);
                }

                Color fg =
                    !IsEffectivelyEnabled ? palette.TextDisabled
                    : active ? palette.Primary
                    : palette.Text2;

                DrawEngineText(
                    context,
                    token.ToString().AsSpan(),
                    rect,
                    fg,
                    TextAlignment.Center,
                    TextAlignment.Center,
                    TextWrapping.NoWrap,
                    TextTrimming.None,
                    owner: this,
                    transient: true
                );
                _slots.Add(new PageButtonSlot(localRect, token, IsEffectivelyEnabled));
            }

            cursorX += ButtonSide + ButtonGap;
            slotIndex++;
        }

        // Next button.
        bool canNext = IsEffectivelyEnabled && _page < _pageCount;
        DrawNavButton(context, palette, cursorX, NaiveIconKind.ChevronRight, canNext, slotIndex);
        _slots.Add(
            new PageButtonSlot(
                new Rect(cursorX - Bounds.X, 0, ButtonSide, ButtonSide),
                _page + 1,
                canNext
            )
        );
    }

    /// <summary>
    /// Updates hovered button index and cursor state on pointer move.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitTestSlot(e.GetPosition(this));
        if (hit != _hoveredSlot)
        {
            _hoveredSlot = hit;
            Cursor = hit >= 0 && _slots[hit].IsEnabled ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover state when the pointer exits the pagination bar.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredSlot != -1)
        {
            _hoveredSlot = -1;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Navigates to the clicked page slot.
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

        int hit = HitTestSlot(e.GetPosition(this));
        if (hit >= 0 && _slots[hit].IsEnabled)
        {
            e.Handled = true;
            Page = _slots[hit].TargetPage;
        }
    }

    /// <summary>
    /// Renders a previous or next chevron navigation button.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="x">
    /// Left X coordinate in surface space.
    /// </param>
    /// <param name="icon">
    /// Chevron icon direction.
    /// </param>
    /// <param name="enabled">
    /// Whether the navigation direction is enabled.
    /// </param>
    /// <param name="slotIndex">
    /// Index of the slot for hover lookup.
    /// </param>
    private void DrawNavButton(
        IGraphicsContext context,
        NaivePalette palette,
        double x,
        NaiveIconKind icon,
        bool enabled,
        int slotIndex
    )
    {
        Rect rect = new(x, Bounds.Y, ButtonSide, ButtonSide);
        bool hovered = enabled && slotIndex == _hoveredSlot;

        Color borderColor = hovered ? palette.PrimaryHover : palette.Border;
        if (!enabled)
        {
            borderColor = palette.Divider;
        }

        context.DrawRoundedRectangle(rect, 3.0, 3.0, borderColor, 1.0, strokeInset: true);

        Color iconColor =
            !enabled ? palette.TextDisabled
            : hovered ? palette.PrimaryHover
            : palette.Text2;
        Rect iconRect = new(x + 7.0, Bounds.Y + 7.0, 14.0, 14.0);
        NaiveIcons.Draw(context, icon, iconRect, iconColor);
    }

    /// <summary>
    /// Locates the slot index containing <paramref name="localPos"/>, or <c>-1</c>.
    /// </summary>
    /// <param name="localPos">
    /// Local pointer coordinates.
    /// </param>
    /// <returns>
    /// Matching slot index or <c>-1</c>.
    /// </returns>
    private int HitTestSlot(Point localPos)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].LocalRect.Contains(localPos))
            {
                return i;
            }
        }

        return -1;
    }
}
