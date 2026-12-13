using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI notification badge matching <c>n-badge</c>, supporting numeric overflow (<c>99+</c>),
/// string text badges (<c>"New"</c>), dot indicators, animated VSync <see cref="Processing"/> pulse waves,
/// custom colors with automatic luminance contrast, and pixel <see cref="Offset"/> fine-tuning.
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
    /// Backing field for <see cref="TextValue"/>.
    /// </summary>
    private string? _textValue;

    /// <summary>
    /// Backing field for <see cref="Max"/>.
    /// </summary>
    private int _max = 99;

    /// <summary>
    /// Backing field for <see cref="IsDot"/>.
    /// </summary>
    private bool _isDot;

    /// <summary>
    /// Backing field for <see cref="Show"/>.
    /// </summary>
    private bool _show = true;

    /// <summary>
    /// Backing field for <see cref="ShowZero"/>.
    /// </summary>
    private bool _showZero;

    /// <summary>
    /// Backing field for <see cref="Processing"/>.
    /// </summary>
    private bool _processing;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Error;

    /// <summary>
    /// Backing field for <see cref="ColorOverride"/>.
    /// </summary>
    private Color? _colorOverride;

    /// <summary>
    /// Backing field for <see cref="Offset"/>.
    /// </summary>
    private Point _offset;

    /// <summary>
    /// Tracks whether this badge is attached to a live visual root (for <see cref="Processing"/> animation subscription).
    /// </summary>
    private bool _isAttached;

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
    /// Initializes a new instance of the <see cref="NaiveBadge"/> class with a string badge label and optional target child.
    /// </summary>
    /// <param name="text">
    /// String badge label (for example, <c>"New"</c> or <c>"Hot"</c>).
    /// </param>
    /// <param name="target">
    /// Optional wrapped child control.
    /// </param>
    public NaiveBadge(string text, Element? target = null)
        : this()
    {
        _textValue = text;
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
            if (_value != value)
            {
                _value = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional string label rendered instead of <see cref="Value"/> (mirrors NaiveUI string <c>value</c>).
    /// </summary>
    public string? TextValue
    {
        get => _textValue;
        set
        {
            if (!string.Equals(_textValue, value, StringComparison.Ordinal))
            {
                _textValue = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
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
            int normalized = Math.Max(1, value);
            if (_max != normalized)
            {
                _max = normalized;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether to draw an 8px notification dot instead of a numeric/text pill.
    /// </summary>
    public bool IsDot
    {
        get => _isDot;
        set
        {
            if (_isDot != value)
            {
                _isDot = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the badge is displayed (mirrors <c>show</c>; defaults to <c>true</c>).
    /// </summary>
    public bool Show
    {
        get => _show;
        set
        {
            if (_show != value)
            {
                _show = value;
                SyncProcessingSubscription();
                InvalidateVisual();
            }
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
            if (_showZero != value)
            {
                _showZero = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether an animated VSync pulse ripple expands around the badge (mirrors <c>processing</c>).
    /// </summary>
    public bool Processing
    {
        get => _processing;
        set
        {
            if (_processing != value)
            {
                _processing = value;
                SyncProcessingSubscription();
                InvalidateVisual();
            }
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
            if (_status != value)
            {
                _status = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an explicit custom badge background color overriding <see cref="Status"/> (mirrors <c>color</c>).
    /// </summary>
    public Color? ColorOverride
    {
        get => _colorOverride;
        set
        {
            if (_colorOverride != value)
            {
                _colorOverride = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an explicit <c>(X, Y)</c> pixel offset applied to the badge position (mirrors <c>offset</c>).
    /// </summary>
    public Point Offset
    {
        get => _offset;
        set
        {
            if (_offset != value)
            {
                _offset = value;
                InvalidateVisual();
            }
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
    /// Configures <see cref="Show"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether the badge is shown.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetShow(bool show)
    {
        Show = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowZero"/> fluently.
    /// </summary>
    /// <param name="showZero">
    /// Whether zero values remain visible.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetShowZero(bool showZero = true)
    {
        ShowZero = showZero;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Processing"/> fluently.
    /// </summary>
    /// <param name="processing">
    /// Whether to animate the pulsing ripple wave.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetProcessing(bool processing = true)
    {
        Processing = processing;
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
    /// Configures <see cref="ColorOverride"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Custom badge background color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetColor(Color color)
    {
        ColorOverride = color;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Offset"/> fluently.
    /// </summary>
    /// <param name="offsetX">
    /// Horizontal offset in DIPs.
    /// </param>
    /// <param name="offsetY">
    /// Vertical offset in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveBadge"/> instance.
    /// </returns>
    public NaiveBadge SetOffset(double offsetX, double offsetY)
    {
        Offset = new Point(offsetX, offsetY);
        return this;
    }

    /// <summary>
    /// Formats the badge display string respecting <see cref="TextValue"/> and <see cref="Max"/> overflow clamping.
    /// </summary>
    /// <returns>
    /// Formatted badge label (e.g., <c>"99+"</c> or <c>"New"</c>).
    /// </returns>
    public string FormatBadgeText() =>
        !string.IsNullOrEmpty(_textValue)
            ? _textValue
            : (_value > _max ? $"{_max}+" : _value.ToString());

    /// <summary>
    /// Measures either the wrapped child plus badge overhang or a standalone badge pill with headless fallback.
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
        double textW = MeasureLabelWidth(text);
        double pillW = Math.Max(18.0, Math.Ceiling(textW) + 10.0);
        return new Size(pillW, 18.0);
    }

    /// <summary>
    /// Renders the wrapped child subtree first, then draws the elevated badge capsule and optional pulsing wave on top.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        base.RenderSubtree(context);

        if (!IsBadgeVisible())
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color badgeColor = _colorOverride ?? palette.GetSemanticColor(_status);
        // Compute perceived luminance so bright custom/dark-mode accents always get high-contrast text.
        double luminance = 0.299 * badgeColor.R + 0.587 * badgeColor.G + 0.114 * badgeColor.B;
        Color textColor = luminance > 165.0 ? Color.FromHex("#18181C") : Color.FromHex("#FFFFFF");

        if (_isDot)
        {
            double dotX =
                (Content is not null ? Bounds.X + Bounds.Width - 10.0 : Bounds.X) + _offset.X;
            double dotY = (Content is not null ? Bounds.Y + 2.0 : Bounds.Y) + _offset.Y;
            Rect dotRect = new(dotX, dotY, 8.0, 8.0);

            if (_processing)
            {
                DrawProcessingWave(context, dotRect, 4.0, badgeColor);
            }

            if (Content is not null)
            {
                Rect halo = new(dotX - 1.0, dotY - 1.0, 10.0, 10.0);
                context.FillEllipse(halo, palette.CardBackground);
            }

            context.FillEllipse(dotRect, badgeColor);
            return;
        }

        string text = FormatBadgeText();
        double textW = MeasureLabelWidth(text);
        const double pillH = 18.0;
        double pillW = Math.Max(pillH, Math.Ceiling(textW) + 10.0);

        double pillX =
            (Content is not null ? Bounds.X + Bounds.Width - pillW : Bounds.X) + _offset.X;
        double pillY = Bounds.Y + _offset.Y;
        Rect pillRect = new(pillX, pillY, pillW, pillH);
        double radius = pillH * 0.5;

        if (_processing)
        {
            DrawProcessingWave(context, pillRect, radius, badgeColor);
        }

        if (Content is not null)
        {
            Rect halo = new(pillX - 1.0, pillY - 1.0, pillW + 2.0, pillH + 2.0);
            context.FillRoundedRectangle(halo, radius + 1.0, radius + 1.0, palette.CardBackground);
        }

        context.FillRoundedRectangle(pillRect, radius, radius, badgeColor);
        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            GetTextRunStyle(),
            text,
            pillRect,
            textColor,
            fontSize: 11.5,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.None,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Tracks visual attachment for <see cref="Processing"/> VSync clock subscription.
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
        SyncProcessingSubscription();
    }

    /// <summary>
    /// Unsubscribes from the shared animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Determines whether the badge indicator should be painted given <see cref="Show"/>, <see cref="IsDot"/>, <see cref="TextValue"/>, <see cref="Value"/>, and <see cref="ShowZero"/>.
    /// </summary>
    /// <returns>
    /// <c>true</c> if visible; otherwise <c>false</c>.
    /// </returns>
    internal bool IsBadgeVisible()
    {
        if (!_show)
        {
            return false;
        }

        if (_isDot || !string.IsNullOrEmpty(_textValue))
        {
            return true;
        }

        return _value > 0 || _showZero;
    }

    /// <summary>
    /// Subscribes or unsubscribes from <see cref="NaiveSpinClock"/> for smooth VSync processing pulse waves.
    /// </summary>
    private void SyncProcessingSubscription()
    {
        if (_processing && _show && _isAttached)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }

    /// <summary>
    /// Draws an expanding, fading NaiveUI pulse ring around <paramref name="rect"/> synchronized with <see cref="NaiveSpinClock.ElapsedSeconds"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Base badge pill or dot bounds.
    /// </param>
    /// <param name="radius">
    /// Base corner radius.
    /// </param>
    /// <param name="color">
    /// Badge accent color.
    /// </param>
    private static void DrawProcessingWave(
        IGraphicsContext context,
        Rect rect,
        double radius,
        Color color
    )
    {
        double phase = (NaiveSpinClock.ElapsedSeconds % 1.4) / 1.4;
        double expand = phase * 6.0;
        byte alpha = (byte)Math.Clamp(Math.Round((1.0 - phase) * 145.0), 0.0, 255.0);
        if (alpha == 0)
        {
            return;
        }

        Rect waveRect = new(
            rect.X - expand,
            rect.Y - expand,
            rect.Width + expand * 2.0,
            rect.Height + expand * 2.0
        );
        context.DrawRoundedRectangle(
            waveRect,
            radius + expand,
            radius + expand,
            color.WithAlpha(alpha),
            1.5
        );
    }

    /// <summary>
    /// Measures a badge label width with a headless fallback when no graphics backend is registered.
    /// </summary>
    /// <param name="text">
    /// Label text.
    /// </param>
    /// <returns>
    /// Measured width in DIPs.
    /// </returns>
    private double MeasureLabelWidth(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }

        try
        {
            Size s = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                text,
                double.PositiveInfinity,
                fontSize: 11.5,
                fontWeight: FontWeight.Medium,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            return s.Width;
        }
        catch (InvalidOperationException)
        {
            return text.Length * 7.2;
        }
    }
}
