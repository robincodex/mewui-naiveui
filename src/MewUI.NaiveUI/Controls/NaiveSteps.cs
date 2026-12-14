using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a single stage inside a <see cref="NaiveSteps"/> progression bar.
/// </summary>
/// <param name="Title">
/// Primary step heading.
/// </param>
/// <param name="Description">
/// Optional secondary explanation text.
/// </param>
/// <param name="StatusOverride">
/// Optional explicit status overriding automatic index-based status resolution.
/// </param>
public sealed record NaiveStepItem(
    string Title,
    string? Description = null,
    NaiveStepStatus? StatusOverride = null
);

/// <summary>
/// NaiveUI multi-step progress indicator supporting horizontal and vertical layouts with Process, Finish, Wait, and Error states.
/// </summary>
/// <remarks>
/// Mirrors <c>导航组件/步骤</c> from the Sketch design library with 28px/22px step indicators,
/// crisp checkmark/error icons, and connecting progress tracks.
/// </remarks>
public class NaiveSteps : Control
{
    /// <summary>
    /// Ordered step items.
    /// </summary>
    private readonly List<NaiveStepItem> _items = [];

    /// <summary>
    /// Backing field for <see cref="Current"/> (1-based step index matching NaiveUI API).
    /// </summary>
    private int _current = 1;

    /// <summary>
    /// Backing field for <see cref="CurrentStatus"/>.
    /// </summary>
    private NaiveStepStatus _currentStatus = NaiveStepStatus.Process;

    /// <summary>
    /// Backing field for <see cref="Orientation"/>.
    /// </summary>
    private Orientation _orientation = Orientation.Horizontal;

    /// <summary>
    /// Backing field for <see cref="StepSize"/>.
    /// </summary>
    private NaiveSize _stepSize = NaiveSize.Medium;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSteps"/> class.
    /// </summary>
    public NaiveSteps()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Gets the read-only list of step items.
    /// </summary>
    public IReadOnlyList<NaiveStepItem> Items => _items;

    /// <summary>
    /// Gets or sets the 1-based active step number.
    /// </summary>
    public int Current
    {
        get => _current;
        set
        {
            _current = Math.Max(1, value);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the visual status applied to the currently active step.
    /// </summary>
    public NaiveStepStatus CurrentStatus
    {
        get => _currentStatus;
        set
        {
            _currentStatus = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets whether steps lay out horizontally or vertically.
    /// </summary>
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation == value)
            {
                return;
            }

            _orientation = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the step badge size tier (Small uses 22px circles; Medium/Large use 28px circles).
    /// </summary>
    public NaiveSize StepSize
    {
        get => _stepSize;
        set
        {
            if (_stepSize == value)
            {
                return;
            }

            _stepSize = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Appends a step fluently.
    /// </summary>
    /// <param name="title">
    /// Step title.
    /// </param>
    /// <param name="description">
    /// Optional step description.
    /// </param>
    /// <param name="statusOverride">
    /// Optional explicit step status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSteps"/> instance.
    /// </returns>
    public NaiveSteps AddStep(
        string title,
        string? description = null,
        NaiveStepStatus? statusOverride = null
    )
    {
        _items.Add(new NaiveStepItem(title, description, statusOverride));
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Current"/> and optional <see cref="CurrentStatus"/> fluently.
    /// </summary>
    /// <param name="current">
    /// 1-based current step number.
    /// </param>
    /// <param name="status">
    /// Status of the active step.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSteps"/> instance.
    /// </returns>
    public NaiveSteps SetCurrent(int current, NaiveStepStatus status = NaiveStepStatus.Process)
    {
        _current = Math.Max(1, current);
        _currentStatus = status;
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Orientation"/> fluently.
    /// </summary>
    /// <param name="orientation">
    /// Horizontal or vertical direction.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSteps"/> instance.
    /// </returns>
    public NaiveSteps SetOrientation(Orientation orientation)
    {
        Orientation = orientation;
        return this;
    }

    /// <summary>
    /// Resolves the effective <see cref="NaiveStepStatus"/> for a zero-based step index.
    /// </summary>
    /// <param name="index">
    /// Zero-based step index.
    /// </param>
    /// <returns>
    /// Resolved <see cref="NaiveStepStatus"/>.
    /// </returns>
    public NaiveStepStatus ResolveStepStatus(int index)
    {
        if (index >= 0 && index < _items.Count && _items[index].StatusOverride.HasValue)
        {
            return _items[index].StatusOverride!.Value;
        }

        int stepNumber = index + 1;
        if (stepNumber < _current)
        {
            return NaiveStepStatus.Finish;
        }

        if (stepNumber == _current)
        {
            return _currentStatus;
        }

        return NaiveStepStatus.Wait;
    }

    /// <summary>
    /// Measures total size for horizontal or vertical step arrangements.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (_items.Count == 0)
        {
            return new Size(0, 0);
        }

        double width = double.IsInfinity(availableSize.Width) ? 600.0 : availableSize.Width;
        if (_orientation == Orientation.Vertical)
        {
            return new Size(width, _items.Count * 62.0);
        }

        bool hasDescriptions = _items.Any(s => !string.IsNullOrWhiteSpace(s.Description));
        return new Size(width, hasDescriptions ? 60.0 : 34.0);
    }

    /// <summary>
    /// Renders step circles, labels, descriptions, and connecting track lines.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (_items.Count == 0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double badgeSize = _stepSize is NaiveSize.Tiny or NaiveSize.Small ? 22.0 : 28.0;

        if (_orientation == Orientation.Vertical)
        {
            RenderVertical(context, palette, badgeSize);
        }
        else
        {
            RenderHorizontal(context, palette, badgeSize);
        }
    }

    /// <summary>
    /// Renders horizontal steps evenly distributed across <see cref="Element.Bounds"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="badgeSize">
    /// Step indicator circle diameter.
    /// </param>
    private void RenderHorizontal(IGraphicsContext context, NaivePalette palette, double badgeSize)
    {
        double slotWidth = Bounds.Width / _items.Count;
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle textRunStyle = GetTextRunStyle();

        for (int i = 0; i < _items.Count; i++)
        {
            NaiveStepItem item = _items[i];
            NaiveStepStatus status = ResolveStepStatus(i);
            double x = Bounds.X + i * slotWidth;

            Rect circleRect = new(x, Bounds.Y, badgeSize, badgeSize);
            DrawStepBadge(context, palette, circleRect, i + 1, status);

            double textX = x + badgeSize + 10.0;
            double titleFontSize = badgeSize < 25.0 ? 14.0 : 15.0;
            FontWeight titleWeight =
                status == NaiveStepStatus.Process ? FontWeight.SemiBold : FontWeight.Medium;

            Size titleSize = NaiveTextDrawing.Measure(
                factory,
                dpi,
                in textRunStyle,
                item.Title,
                double.PositiveInfinity,
                fontSize: titleFontSize,
                fontWeight: titleWeight,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );

            Color titleColor = status switch
            {
                NaiveStepStatus.Error => palette.Error,
                NaiveStepStatus.Wait => palette.Text3,
                _ => palette.Text1,
            };

            Rect titleRect = new(
                textX,
                Bounds.Y,
                Math.Max(0, slotWidth - badgeSize - 24.0),
                badgeSize
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                item.Title,
                titleRect,
                titleColor,
                fontSize: titleFontSize,
                fontWeight: titleWeight,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (!string.IsNullOrWhiteSpace(item.Description))
            {
                Rect descRect = new(
                    textX,
                    Bounds.Y + badgeSize + 2.0,
                    Math.Max(0, slotWidth - badgeSize - 18.0),
                    24.0
                );
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in textRunStyle,
                    item.Description,
                    descRect,
                    palette.Text3,
                    fontSize: 13.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Top,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis,
                    owner: this,
                    transient: true
                );
            }

            // Draw connecting horizontal line to next step.
            if (i < _items.Count - 1)
            {
                double lineStart =
                    textX + Math.Min(titleSize.Width, slotWidth - badgeSize - 40.0) + 12.0;
                double lineEnd = x + slotWidth - 12.0;
                if (lineEnd > lineStart + 6.0)
                {
                    double lineY = Bounds.Y + badgeSize * 0.5;
                    Color lineColor =
                        status == NaiveStepStatus.Finish ? palette.Primary : palette.Divider;
                    context.DrawLine(
                        new Point(lineStart, lineY),
                        new Point(lineEnd, lineY),
                        lineColor,
                        1.0,
                        pixelSnap: true
                    );
                }
            }
        }
    }

    /// <summary>
    /// Renders vertical stacked steps with vertical connector tracks.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="badgeSize">
    /// Step indicator circle diameter.
    /// </param>
    private void RenderVertical(IGraphicsContext context, NaivePalette palette, double badgeSize)
    {
        const double rowHeight = 62.0;
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle textRunStyle = GetTextRunStyle();

        int firstIndex = 0;
        int lastIndex = _items.Count - 1;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
        {
            firstIndex = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / rowHeight) - 1);
            lastIndex = Math.Min(
                _items.Count - 1,
                (int)Math.Floor((clip.Bottom - Bounds.Y) / rowHeight) + 1
            );
        }

        for (int i = firstIndex; i <= lastIndex; i++)
        {
            NaiveStepItem item = _items[i];
            NaiveStepStatus status = ResolveStepStatus(i);
            double y = Bounds.Y + i * rowHeight;

            Rect circleRect = new(Bounds.X, y, badgeSize, badgeSize);
            DrawStepBadge(context, palette, circleRect, i + 1, status);

            if (i < _items.Count - 1)
            {
                double lineX = Bounds.X + badgeSize * 0.5;
                Color lineColor =
                    status == NaiveStepStatus.Finish ? palette.Primary : palette.Divider;
                context.DrawLine(
                    new Point(lineX, y + badgeSize + 6.0),
                    new Point(lineX, y + rowHeight - 6.0),
                    lineColor,
                    1.0,
                    pixelSnap: true
                );
            }

            double textX = Bounds.X + badgeSize + 12.0;
            double textW = Math.Max(0, Bounds.Width - badgeSize - 12.0);
            FontWeight titleWeight =
                status == NaiveStepStatus.Process ? FontWeight.SemiBold : FontWeight.Medium;

            Color titleColor = status switch
            {
                NaiveStepStatus.Error => palette.Error,
                NaiveStepStatus.Wait => palette.Text3,
                _ => palette.Text1,
            };

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                item.Title,
                new Rect(textX, y, textW, badgeSize),
                titleColor,
                fontSize: 15.0,
                fontWeight: titleWeight,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            if (!string.IsNullOrWhiteSpace(item.Description))
            {
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in textRunStyle,
                    item.Description,
                    new Rect(textX, y + badgeSize + 2.0, textW, 24.0),
                    palette.Text3,
                    fontSize: 13.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Top,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis,
                    owner: this,
                    transient: true
                );
            }
        }
    }

    /// <summary>
    /// Draws a single numbered or icon step circle matching NaiveUI visual states.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="rect">
    /// Circle bounding rectangle.
    /// </param>
    /// <param name="stepNumber">
    /// 1-based step number.
    /// </param>
    /// <param name="status">
    /// Resolved step status.
    /// </param>
    private void DrawStepBadge(
        IGraphicsContext context,
        NaivePalette palette,
        Rect rect,
        int stepNumber,
        NaiveStepStatus status
    )
    {
        switch (status)
        {
            case NaiveStepStatus.Process:
                context.FillEllipse(rect, palette.Primary);
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    stepNumber.ToString(),
                    rect,
                    palette.PrimaryText,
                    fontSize: 13.0,
                    fontWeight: FontWeight.Medium,
                    horizontalAlignment: TextAlignment.Center,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
                break;

            case NaiveStepStatus.Finish:
                context.DrawEllipse(rect, palette.Primary, 1.5, strokeInset: true);
                Rect checkRect = new(
                    rect.X + rect.Width * 0.22,
                    rect.Y + rect.Height * 0.22,
                    rect.Width * 0.56,
                    rect.Height * 0.56
                );
                NaiveIcons.Draw(context, NaiveIconKind.Check, checkRect, palette.Primary);
                break;

            case NaiveStepStatus.Error:
                context.FillEllipse(rect, palette.Error);
                Rect errRect = new(
                    rect.X + rect.Width * 0.24,
                    rect.Y + rect.Height * 0.24,
                    rect.Width * 0.52,
                    rect.Height * 0.52
                );
                NaiveIcons.Draw(context, NaiveIconKind.Close, errRect, palette.ErrorText);
                break;

            default:
                context.DrawEllipse(rect, palette.Border, 1.0, strokeInset: true);
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    stepNumber.ToString(),
                    rect,
                    palette.Text3,
                    fontSize: 13.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Center,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
                break;
        }
    }
}
