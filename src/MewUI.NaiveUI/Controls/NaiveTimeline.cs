using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a single chronological entry in a <see cref="NaiveTimeline"/>.
/// </summary>
/// <param name="Title">
/// Primary event heading.
/// </param>
/// <param name="Content">
/// Optional body description.
/// </param>
/// <param name="Time">
/// Optional timestamp text rendered beneath the content.
/// </param>
/// <param name="Status">
/// Semantic ring color for this timeline marker.
/// </param>
public sealed record NaiveTimelineItem(
    string Title,
    string? Content = null,
    string? Time = null,
    NaiveStatus Status = NaiveStatus.Default
);

/// <summary>
/// NaiveUI vertical timeline display with hollow semantic node rings, connector lines, titles, content, and timestamps.
/// </summary>
/// <remarks>
/// Mirrors <c>数据展示/时间线</c> from the Sketch design library across Default, Info, Success, Warning, and Error states.
/// </remarks>
public class NaiveTimeline : Control
{
    /// <summary>
    /// Ordered timeline entries.
    /// </summary>
    private readonly List<NaiveTimelineItem> _items = [];

    /// <summary>
    /// Fixed height allocated per timeline entry in DIPs.
    /// </summary>
    private const double ItemRowHeight = 72.0;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTimeline"/> class.
    /// </summary>
    public NaiveTimeline()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Gets the read-only list of timeline items.
    /// </summary>
    public IReadOnlyList<NaiveTimelineItem> Items => _items;

    /// <summary>
    /// Appends a timeline item fluently.
    /// </summary>
    /// <param name="title">
    /// Event title.
    /// </param>
    /// <param name="content">
    /// Optional description text.
    /// </param>
    /// <param name="time">
    /// Optional timestamp string.
    /// </param>
    /// <param name="status">
    /// Semantic ring color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTimeline"/> instance.
    /// </returns>
    public NaiveTimeline AddItem(
        string title,
        string? content = null,
        string? time = null,
        NaiveStatus status = NaiveStatus.Default
    )
    {
        _items.Add(new NaiveTimelineItem(title, content, time, status));
        InvalidateMeasure();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Measures total vertical height across all timeline entries.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired timeline size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 360.0 : availableSize.Width;
        double height = _items.Count == 0 ? 0.0 : _items.Count * ItemRowHeight - 12.0;
        return new Size(width, Math.Max(0, height));
    }

    /// <summary>
    /// Renders timeline rings, vertical connector lines, titles, content, and timestamps.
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
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle textRunStyle = GetTextRunStyle();
        const double ringDiameter = 12.0;
        double centerX = Bounds.X + 8.0;

        int firstIndex = 0;
        int lastIndex = _items.Count - 1;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip)
        {
            firstIndex = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / ItemRowHeight) - 1);
            lastIndex = Math.Min(
                _items.Count - 1,
                (int)Math.Floor((clip.Bottom - Bounds.Y) / ItemRowHeight) + 1
            );
        }

        for (int i = firstIndex; i <= lastIndex; i++)
        {
            NaiveTimelineItem item = _items[i];
            double rowY = Bounds.Y + i * ItemRowHeight;
            double ringY = rowY + 4.0;

            // Vertical connector line between consecutive rings.
            if (i < _items.Count - 1)
            {
                context.DrawLine(
                    new Point(centerX, ringY + ringDiameter + 3.0),
                    new Point(centerX, rowY + ItemRowHeight + 1.0),
                    palette.Divider,
                    2.0,
                    pixelSnap: true
                );
            }

            // Semantic hollow ring node.
            Color ringColor =
                item.Status == NaiveStatus.Default
                    ? palette.Border
                    : palette.GetSemanticColor(item.Status);
            Rect ringRect = new(centerX - ringDiameter * 0.5, ringY, ringDiameter, ringDiameter);
            context.DrawEllipse(ringRect, ringColor, 2.0, strokeInset: true);

            double textX = Bounds.X + 26.0;
            double textW = Math.Max(0, Bounds.Width - 26.0);

            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                item.Title,
                new Rect(textX, rowY, textW, 20.0),
                palette.Text1,
                fontSize: 14.0,
                fontWeight: FontWeight.Medium,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            double subY = rowY + 22.0;
            if (!string.IsNullOrWhiteSpace(item.Content))
            {
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in textRunStyle,
                    item.Content,
                    new Rect(textX, subY, textW, 18.0),
                    palette.Text2,
                    fontSize: 13.0,
                    fontWeight: FontWeight.Normal,
                    horizontalAlignment: TextAlignment.Left,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.CharacterEllipsis,
                    owner: this,
                    transient: true
                );
                subY += 19.0;
            }

            if (!string.IsNullOrWhiteSpace(item.Time))
            {
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in textRunStyle,
                    item.Time,
                    new Rect(textX, subY, textW, 16.0),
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
            }
        }
    }
}
