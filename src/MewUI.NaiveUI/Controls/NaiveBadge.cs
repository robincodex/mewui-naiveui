using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI notification badge supporting standalone pills, numeric overflow (<c>99+</c>), and dot indicators overlaid on a child element.
/// </summary>
/// <remarks>
/// Mirrors <c>通用/头像/亮色/数量</c> from the Sketch design library with 18px capsule height and error-red default accent.
/// </remarks>
public class NaiveBadge : UserControl
{
    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private int _value;

    /// <summary>
    /// Backing field for <see cref="Max"/>.
    /// </summary>
    private int _max = 99;

    /// <summary>
    /// Backing field for <see cref="IsDot"/>.
    /// </summary>
    private bool _isDot;

    /// <summary>
    /// Backing field for <see cref="ShowZero"/>.
    /// </summary>
    private bool _showZero;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Error;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveBadge"/> class.
    /// </summary>
    public NaiveBadge()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 12.0;
        FontWeight = FontWeight.Medium;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveBadge"/> class with a count and optional target child.
    /// </summary>
    /// <param name="value">
    /// Numeric badge count.
    /// </param>
    /// <param name="target">
    /// Optional wrapped child control (such as a <see cref="NaiveAvatar"/> or <see cref="NaiveButton"/>).
    /// </param>
    public NaiveBadge(int value, Element? target = null)
        : this()
    {
        _value = value;
        if (target is not null)
        {
            Target = target;
        }
    }

    /// <summary>
    /// Gets or sets the numeric badge value.
    /// </summary>
    public int Value
    {
        get => _value;
        set
        {
            _value = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the maximum value before rendering with a trailing <c>+</c> overflow suffix.
    /// </summary>
    public int Max
    {
        get => _max;
        set
        {
            _max = Math.Max(1, value);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether to draw an 8px notification dot instead of a numeric pill.
    /// </summary>
    public bool IsDot
    {
        get => _isDot;
        set
        {
            _isDot = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether to display the badge when <see cref="Value"/> is zero.
    /// </summary>
    public bool ShowZero
    {
        get => _showZero;
        set
        {
            _showZero = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the semantic accent color of the badge pill (defaults to <see cref="NaiveStatus.Error"/>).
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
    /// Gets or sets the wrapped target element to decorate with the corner badge.
    /// </summary>
    public Element? Target
    {
        get => Content;
        set
        {
            Content = value;
            Padding = value is not null ? new Thickness(0, 6, 8, 0) : new Thickness(0);
        }
    }

    /// <summary>
    /// Configures <see cref="IsDot"/> fluently.
    /// </summary>
    /// <param name="dot">
    /// Whether to display dot mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge Dot(bool dot = true)
    {
        IsDot = dot;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Max"/> fluently.
    /// </summary>
    /// <param name="max">
    /// Overflow ceiling.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetMax(int max)
    {
        Max = max;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic badge color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Formats the badge display string respecting <see cref="Max"/> overflow clamping.
    /// </summary>
    /// <returns>
    /// Formatted badge label (e.g., <c>"99+"</c>).
    /// </returns>
    public string FormatBadgeText() => _value > _max ? $"{_max}+" : _value.ToString();

    /// <summary>
    /// Measures either the wrapped child plus badge overhang or a standalone badge pill.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (Content is not null)
        {
            return base.MeasureContent(availableSize);
        }

        if (_isDot)
        {
            return new Size(8.0, 8.0);
        }

        string text = FormatBadgeText();
        Size textSize = MeasureEngineText(
            text.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );
        double pillW = Math.Max(18.0, Math.Ceiling(textSize.Width) + 10.0);
        return new Size(pillW, 18.0);
    }

    /// <summary>
    /// Renders the wrapped child subtree first, then draws the elevated badge capsule on top.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        base.RenderSubtree(context);

        if (!_isDot && _value <= 0 && !_showZero)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color badgeColor = palette.GetSemanticColor(_status);
        Color textColor = palette.IsDark ? Color.FromHex("#000000") : Color.FromHex("#FFFFFF");

        if (_isDot)
        {
            double dotX = Content is not null ? Bounds.X + Bounds.Width - 10.0 : Bounds.X;
            double dotY = Content is not null ? Bounds.Y + 2.0 : Bounds.Y;
            context.FillEllipse(new Rect(dotX, dotY, 8.0, 8.0), badgeColor);
            return;
        }

        string text = FormatBadgeText();
        Size textSize = MeasureEngineText(
            text.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );
        const double pillH = 18.0;
        double pillW = Math.Max(pillH, Math.Ceiling(textSize.Width) + 10.0);

        double pillX = Content is not null ? Bounds.X + Bounds.Width - pillW : Bounds.X;
        double pillY = Bounds.Y;
        Rect pillRect = new(pillX, pillY, pillW, pillH);

        context.FillRoundedRectangle(pillRect, pillH * 0.5, pillH * 0.5, badgeColor);
        DrawEngineText(
            context,
            text.AsSpan(),
            pillRect,
            textColor,
            TextAlignment.Center,
            TextAlignment.Center,
            TextWrapping.NoWrap,
            TextTrimming.None,
            owner: this,
            transient: true
        );
    }
}
