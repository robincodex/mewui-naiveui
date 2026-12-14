using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a single entry in a <see cref="NaiveBreadcrumb"/> trail.
/// </summary>
/// <param name="Label">
/// Display text of the breadcrumb segment.
/// </param>
/// <param name="Key">
/// Optional logical key passed to click handlers; defaults to <paramref name="Label"/>.
/// </param>
/// <param name="Icon">
/// Optional leading vector icon.
/// </param>
public sealed record NaiveBreadcrumbItem(
    string Label,
    string? Key = null,
    NaiveIconKind Icon = NaiveIconKind.None
);

/// <summary>
/// NaiveUI breadcrumb navigation trail matching Sketch <c>导航组件/面包屑</c>.
/// </summary>
/// <remarks>
/// Displays clickable ancestor items with hover pill feedback and a high-contrast terminal current item.
/// </remarks>
public class NaiveBreadcrumb : Control
{
    /// <summary>
    /// Internal list of breadcrumb items in display order.
    /// </summary>
    private readonly List<NaiveBreadcrumbItem> _items = [];

    /// <summary>
    /// Cached local hit rectangles for each item calculated during rendering.
    /// </summary>
    private readonly List<Rect> _itemHitRects = [];

    /// <summary>
    /// Index of the currently hovered item, or <c>-1</c> when none is hovered.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Backing field for <see cref="Separator"/>.
    /// </summary>
    private string _separator = "/";

    /// <summary>
    /// Occurs when a non-terminal breadcrumb item is clicked.
    /// </summary>
    public event Action<NaiveBreadcrumbItem, int>? ItemClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveBreadcrumb"/> class.
    /// </summary>
    public NaiveBreadcrumb()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
    }

    /// <summary>
    /// Gets the read-only list of breadcrumb items.
    /// </summary>
    public IReadOnlyList<NaiveBreadcrumbItem> Items => _items;

    /// <summary>
    /// Gets or sets the separator string rendered between items (defaults to <c>"/"</c>).
    /// </summary>
    public string Separator
    {
        get => _separator;
        set
        {
            _separator = string.IsNullOrEmpty(value) ? "/" : value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Replaces the breadcrumb items fluently.
    /// </summary>
    /// <param name="items">
    /// Sequence of breadcrumb items.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBreadcrumb"/> instance.
    /// </returns>
    public NaiveBreadcrumb SetItems(IEnumerable<NaiveBreadcrumbItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        List<NaiveBreadcrumbItem> nextItems = [.. items];
        _items.Clear();
        _items.AddRange(nextItems);
        _hoveredIndex = -1;
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Appends a breadcrumb item fluently.
    /// </summary>
    /// <param name="label">
    /// Item label text.
    /// </param>
    /// <param name="icon">
    /// Optional leading icon.
    /// </param>
    /// <param name="key">
    /// Optional item key.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBreadcrumb"/> instance.
    /// </returns>
    public NaiveBreadcrumb AddItem(
        string label,
        NaiveIconKind icon = NaiveIconKind.None,
        string? key = null
    )
    {
        _items.Add(new NaiveBreadcrumbItem(label, key ?? label, icon));
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Separator"/> fluently.
    /// </summary>
    /// <param name="separator">
    /// Custom separator string.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBreadcrumb"/> instance.
    /// </returns>
    public NaiveBreadcrumb SetSeparator(string separator)
    {
        Separator = separator;
        return this;
    }

    /// <summary>
    /// Measures total horizontal width across all items, icons, and separators.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired breadcrumb bar size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (_items.Count == 0)
        {
            return new Size(0, 26.0);
        }

        double totalWidth = 0;
        Size sepSize = MeasureEngineText(
            _separator.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );

        for (int i = 0; i < _items.Count; i++)
        {
            NaiveBreadcrumbItem item = _items[i];
            Size textSize = MeasureEngineText(
                item.Label.AsSpan(),
                double.PositiveInfinity,
                TextWrapping.NoWrap,
                transient: true
            );
            double iconExtra = item.Icon != NaiveIconKind.None ? 18.0 : 0.0;
            totalWidth += Math.Ceiling(textSize.Width) + iconExtra + 12.0;

            if (i < _items.Count - 1)
            {
                totalWidth += Math.Ceiling(sepSize.Width) + 10.0;
            }
        }

        return new Size(totalWidth, 26.0);
    }

    /// <summary>
    /// Renders each breadcrumb item, optional leading icon, hover background pill, and separator.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _itemHitRects.Clear();
        if (_items.Count == 0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Size sepSize = MeasureEngineText(
            _separator.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );

        double cursorX = Bounds.X;
        double h = Bounds.Height;

        for (int i = 0; i < _items.Count; i++)
        {
            NaiveBreadcrumbItem item = _items[i];
            bool isLast = i == _items.Count - 1;
            bool isHovered = i == _hoveredIndex && !isLast;

            Size textSize = MeasureEngineText(
                item.Label.AsSpan(),
                double.PositiveInfinity,
                TextWrapping.NoWrap,
                transient: true
            );
            bool hasIcon = item.Icon != NaiveIconKind.None;
            double itemW = Math.Ceiling(textSize.Width) + (hasIcon ? 18.0 : 0.0) + 12.0;
            Rect itemRect = new(cursorX, Bounds.Y, itemW, h);

            // Store local coordinates for pointer hit testing.
            _itemHitRects.Add(new Rect(cursorX - Bounds.X, 0, itemW, h));

            if (isHovered)
            {
                context.FillRoundedRectangle(itemRect, 3.0, 3.0, palette.HoverBackground);
            }

            Color fg =
                isLast ? palette.Text1
                : isHovered ? palette.Text2
                : palette.Text3;
            double innerX = cursorX + 6.0;

            if (hasIcon)
            {
                Rect iconRect = new(innerX, Bounds.Y + (h - 14.0) * 0.5, 14.0, 14.0);
                NaiveIcons.Draw(context, item.Icon, iconRect, fg);
                innerX += 18.0;
            }

            Rect textRect = new(innerX, Bounds.Y, Math.Ceiling(textSize.Width) + 2.0, h);
            DrawEngineText(
                context,
                item.Label.AsSpan(),
                textRect,
                fg,
                TextAlignment.Left,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );

            cursorX += itemW;

            if (!isLast)
            {
                double sepW = Math.Ceiling(sepSize.Width) + 10.0;
                Rect sepRect = new(cursorX, Bounds.Y, sepW, h);
                DrawEngineText(
                    context,
                    _separator.AsSpan(),
                    sepRect,
                    palette.Text3,
                    TextAlignment.Center,
                    TextAlignment.Center,
                    TextWrapping.NoWrap,
                    TextTrimming.None,
                    owner: this,
                    transient: true
                );
                cursorX += sepW;
            }
        }
    }

    /// <summary>
    /// Updates hovered item index and hand cursor feedback as the pointer moves over the breadcrumb trail.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int hit = HitTestItem(pos);

        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            Cursor = hit >= 0 && hit < _items.Count - 1 ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover state when the pointer leaves the control.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Invokes <see cref="ItemClicked"/> when the user clicks an ancestor breadcrumb item.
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

        int hit = HitTestItem(e.GetPosition(this));
        if (hit >= 0 && hit < _items.Count - 1)
        {
            e.Handled = true;
            ItemClicked?.Invoke(_items[hit], hit);
        }
    }

    /// <summary>
    /// Resolves the item index containing <paramref name="localPoint"/>, or <c>-1</c> if none matches.
    /// </summary>
    /// <param name="localPoint">
    /// Pointer position relative to this control.
    /// </param>
    /// <returns>
    /// Zero-based item index or <c>-1</c>.
    /// </returns>
    private int HitTestItem(Point localPoint)
    {
        for (int i = 0; i < _itemHitRects.Count; i++)
        {
            if (_itemHitRects[i].Contains(localPoint))
            {
                return i;
            }
        }

        return -1;
    }
}
