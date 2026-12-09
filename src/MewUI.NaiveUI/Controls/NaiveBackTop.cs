using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI elevated circular back-to-top button matching Sketch <c>导航组件/回到顶部</c> (44×44px).
/// </summary>
/// <remarks>
/// When bound to a <see cref="TargetScrollViewer"/>, clicking resets <see cref="ScrollViewer.VerticalOffset"/> to zero.
/// </remarks>
public class NaiveBackTop : Control
{
    /// <summary>
    /// Standard Sketch diameter for the floating back-to-top button in DIPs.
    /// </summary>
    private const double DefaultDiameter = 44.0;

    /// <summary>
    /// Occurs when the back-to-top button is clicked.
    /// </summary>
    public event Action? Clicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveBackTop"/> class.
    /// </summary>
    public NaiveBackTop()
    {
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveBackTop"/> class bound to a <see cref="ScrollViewer"/>.
    /// </summary>
    /// <param name="target">
    /// Target scroll container to scroll back to the top.
    /// </param>
    public NaiveBackTop(ScrollViewer target)
        : this()
    {
        TargetScrollViewer = target;
    }

    /// <summary>
    /// Gets or sets the <see cref="ScrollViewer"/> scrolled back to top when clicked.
    /// </summary>
    public ScrollViewer? TargetScrollViewer { get; set; }

    /// <summary>
    /// Gets or sets the circular button diameter in DIPs (defaults to 44px).
    /// </summary>
    public double Diameter { get; set; } = DefaultDiameter;

    /// <summary>
    /// Triggers the scroll-to-top behavior programmatically and invokes <see cref="Clicked"/>.
    /// </summary>
    public void ScrollToTop()
    {
        if (TargetScrollViewer is not null)
        {
            TargetScrollViewer.SetScrollOffsets(TargetScrollViewer.HorizontalOffset, 0.0);
        }

        Clicked?.Invoke();
    }

    /// <summary>
    /// Measures the circular floating button dimensions.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired square size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize) => new(Diameter, Diameter);

    /// <summary>
    /// Renders the elevated circular button surface, drop shadow, and upward arrow icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double side = Math.Min(Bounds.Width, Bounds.Height);
        Rect rect = new(
            Bounds.X + (Bounds.Width - side) * 0.5,
            Bounds.Y + (Bounds.Height - side) * 0.5,
            side,
            side
        );
        double radius = side * 0.5;

        context.DrawBoxShadow(rect, radius, 14.0, palette.ShadowColor, 0.0, 4.0);
        context.FillRoundedRectangle(rect, radius, radius, palette.PopoverBackground);
        context.DrawRoundedRectangle(rect, radius, radius, palette.Divider, 1.0, strokeInset: true);

        Color iconColor =
            IsPressed ? palette.PrimaryPressed
            : IsMouseOver ? palette.Primary
            : palette.Text2;

        double iconSize = side * 0.44;
        Rect iconRect = new(
            rect.X + (side - iconSize) * 0.5,
            rect.Y + (side - iconSize) * 0.5,
            iconSize,
            iconSize
        );
        NaiveIcons.Draw(context, NaiveIconKind.ArrowUp, iconRect, iconColor);
    }

    /// <summary>
    /// Repaints hover highlight when the pointer enters the button.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Repaints default appearance when the pointer leaves the button.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Scrolls <see cref="TargetScrollViewer"/> to the top on left-click.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (IsEffectivelyEnabled && e.Button == MouseButton.Left)
        {
            e.Handled = true;
            ScrollToTop();
        }
    }
}
