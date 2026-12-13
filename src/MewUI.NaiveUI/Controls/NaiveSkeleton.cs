using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI loading placeholder skeleton supporting text lines, rectangular blocks, pills, circles, repeated rows,
/// and smooth VSync shimmer pulsing.
/// </summary>
/// <remarks>
/// Mirrors <c>n-skeleton</c> from NaiveUI with <see cref="Text"/>, <see cref="Circle"/>, <see cref="Round"/>,
/// <see cref="Sharp"/>, <see cref="Repeat"/> (auto-shortening the trailing text line to 60%), explicit dimensions,
/// and Light/Dark theme-aware animated shimmer driven by <see cref="NaiveSpinClock"/>.
/// </remarks>
public class NaiveSkeleton : Control
{
    /// <summary>
    /// Breathing shimmer cycle period in seconds matching NaiveUI's 2s skeleton pulse.
    /// </summary>
    private const double ShimmerPeriodSeconds = 2.0;

    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<bool> TextProperty =
        MewProperty<bool>.Register<NaiveSkeleton>(
            nameof(Text),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Circle"/> property.
    /// </summary>
    public static readonly MewProperty<bool> CircleProperty =
        MewProperty<bool>.Register<NaiveSkeleton>(
            nameof(Circle),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Round"/> property.
    /// </summary>
    public static readonly MewProperty<bool> RoundProperty =
        MewProperty<bool>.Register<NaiveSkeleton>(
            nameof(Round),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Sharp"/> property.
    /// </summary>
    public static readonly MewProperty<bool> SharpProperty =
        MewProperty<bool>.Register<NaiveSkeleton>(
            nameof(Sharp),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Repeat"/> property.
    /// </summary>
    public static readonly MewProperty<int> RepeatProperty =
        MewProperty<int>.Register<NaiveSkeleton>(
            nameof(Repeat),
            1,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="RowSpacing"/> property.
    /// </summary>
    public static readonly MewProperty<double> RowSpacingProperty =
        MewProperty<double>.Register<NaiveSkeleton>(
            nameof(RowSpacing),
            8.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Animated"/> property.
    /// </summary>
    public static readonly MewProperty<bool> AnimatedProperty =
        MewProperty<bool>.Register<NaiveSkeleton>(
            nameof(Animated),
            true,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Backing field for <see cref="SkeletonWidth"/>.
    /// </summary>
    private double? _skeletonWidth;

    /// <summary>
    /// Backing field for <see cref="SkeletonHeight"/>.
    /// </summary>
    private double? _skeletonHeight;

    /// <summary>
    /// Backing field for <see cref="BorderRadiusOverride"/>.
    /// </summary>
    private double? _borderRadiusOverride;

    /// <summary>
    /// Backing field for <see cref="ColorOverride"/>.
    /// </summary>
    private Color? _colorOverride;

    /// <summary>
    /// Backing field for <see cref="HighlightColorOverride"/>.
    /// </summary>
    private Color? _highlightColorOverride;

    /// <summary>
    /// Whether this control is currently attached to a visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSkeleton"/> class.
    /// </summary>
    public NaiveSkeleton()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSkeleton"/> class with explicit dimensions.
    /// </summary>
    /// <param name="width">
    /// Optional explicit width in DIPs; <c>null</c> stretches horizontally.
    /// </param>
    /// <param name="height">
    /// Optional explicit height in DIPs.
    /// </param>
    public NaiveSkeleton(double? width, double? height = null)
        : this()
    {
        SkeletonWidth = width;
        SkeletonHeight = height;
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render text-line placeholders (auto-shortening the last line when <see cref="Repeat"/> &gt; 1).
    /// </summary>
    public bool Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render circular avatar/icon placeholders.
    /// </summary>
    public bool Circle
    {
        get => GetValue(CircleProperty);
        set
        {
            SetValue(CircleProperty, value);
            if (value)
            {
                HorizontalAlignment = HorizontalAlignment.Left;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render fully pill-rounded capsule placeholders.
    /// </summary>
    public bool Round
    {
        get => GetValue(RoundProperty);
        set => SetValue(RoundProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render sharp square corners (<c>0px</c> radius).
    /// </summary>
    public bool Sharp
    {
        get => GetValue(SharpProperty);
        set => SetValue(SharpProperty, value);
    }

    /// <summary>
    /// Gets or sets the number of stacked skeleton rows to render (clamped to at least <c>1</c>).
    /// </summary>
    public int Repeat
    {
        get => GetValue(RepeatProperty);
        set => SetValue(RepeatProperty, Math.Max(1, value));
    }

    /// <summary>
    /// Gets or sets the vertical gap in DIPs between repeated rows (defaults to <c>8</c>).
    /// </summary>
    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, Math.Max(0.0, value));
    }

    /// <summary>
    /// Gets or sets a value indicating whether to animate the breathing shimmer pulse via <see cref="NaiveSpinClock"/>.
    /// </summary>
    public bool Animated
    {
        get => GetValue(AnimatedProperty);
        set
        {
            SetValue(AnimatedProperty, value);
            SyncAnimationSubscription();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit placeholder width in DIPs.
    /// </summary>
    public double? SkeletonWidth
    {
        get => _skeletonWidth;
        set
        {
            _skeletonWidth = value.HasValue ? Math.Max(4.0, value.Value) : null;
            if (_skeletonWidth.HasValue)
            {
                HorizontalAlignment = HorizontalAlignment.Left;
            }

            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit per-row placeholder height in DIPs.
    /// </summary>
    public double? SkeletonHeight
    {
        get => _skeletonHeight;
        set
        {
            _skeletonHeight = value.HasValue ? Math.Max(4.0, value.Value) : null;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit corner radius in DIPs.
    /// </summary>
    public double? BorderRadiusOverride
    {
        get => _borderRadiusOverride;
        set
        {
            _borderRadiusOverride = value.HasValue ? Math.Max(0.0, value.Value) : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit base fill color overriding the active theme skeleton color.
    /// </summary>
    public Color? ColorOverride
    {
        get => _colorOverride;
        set
        {
            _colorOverride = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit shimmer peak color overriding the active theme highlight color.
    /// </summary>
    public Color? HighlightColorOverride
    {
        get => _highlightColorOverride;
        set
        {
            _highlightColorOverride = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Configures <see cref="Text"/> mode fluently.
    /// </summary>
    /// <param name="text">
    /// Whether to render text-line placeholders.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetText(bool text = true)
    {
        Text = text;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Circle"/> mode fluently.
    /// </summary>
    /// <param name="circle">
    /// Whether to render circular placeholders.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetCircle(bool circle = true)
    {
        Circle = circle;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Round"/> pill mode fluently.
    /// </summary>
    /// <param name="round">
    /// Whether to render pill-rounded placeholders.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetRound(bool round = true)
    {
        Round = round;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Sharp"/> square corners fluently.
    /// </summary>
    /// <param name="sharp">
    /// Whether to use sharp <c>0px</c> corners.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetSharp(bool sharp = true)
    {
        Sharp = sharp;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Repeat"/> row count fluently.
    /// </summary>
    /// <param name="repeat">
    /// Number of vertical placeholder rows.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetRepeat(int repeat)
    {
        Repeat = repeat;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RowSpacing"/> fluently.
    /// </summary>
    /// <param name="spacing">
    /// Gap in DIPs between repeated rows.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetRowSpacing(double spacing)
    {
        RowSpacing = spacing;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SkeletonWidth"/> and <see cref="SkeletonHeight"/> fluently.
    /// </summary>
    /// <param name="width">
    /// Optional explicit width in DIPs.
    /// </param>
    /// <param name="height">
    /// Optional explicit height in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetSize(double? width, double? height = null)
    {
        SkeletonWidth = width;
        SkeletonHeight = height;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Animated"/> shimmer state fluently.
    /// </summary>
    /// <param name="animated">
    /// Whether shimmer pulsing is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetAnimated(bool animated)
    {
        Animated = animated;
        return this;
    }

    /// <summary>
    /// Configures <see cref="BorderRadiusOverride"/> fluently.
    /// </summary>
    /// <param name="radius">
    /// Explicit corner radius in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetBorderRadius(double? radius)
    {
        BorderRadiusOverride = radius;
        return this;
    }

    /// <summary>
    /// Configures custom base and highlight shimmer colors fluently.
    /// </summary>
    /// <param name="baseColor">
    /// Optional base skeleton fill color.
    /// </param>
    /// <param name="highlightColor">
    /// Optional shimmer peak color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSkeleton"/> instance.
    /// </returns>
    public NaiveSkeleton SetColors(Color? baseColor, Color? highlightColor = null)
    {
        ColorOverride = baseColor;
        HighlightColorOverride = highlightColor;
        return this;
    }

    /// <summary>
    /// Subscribes or unsubscribes from <see cref="NaiveSpinClock"/> on visual tree attachment changes.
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
        SyncAnimationSubscription();
    }

    /// <summary>
    /// Unsubscribes from <see cref="NaiveSpinClock"/> on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Measures total width and height for single or repeated skeleton rows.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired skeleton dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        int rows = Math.Max(1, Repeat);
        if (Circle)
        {
            double diameter = _skeletonWidth ?? _skeletonHeight ?? 34.0;
            double totalH = diameter * rows + RowSpacing * (rows - 1);
            return new Size(diameter, totalH);
        }

        double rowH = ResolveRowHeight();
        double width = _skeletonWidth
            ?? (double.IsInfinity(availableSize.Width) ? 240.0 : availableSize.Width);
        double height = rowH * rows + RowSpacing * (rows - 1);
        return new Size(Math.Max(4.0, width), height);
    }

    /// <summary>
    /// Renders single or repeated animated skeleton shapes respecting Light and Dark NaiveUI palettes.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color fill = ResolveAnimatedFill(palette);
        int rows = Math.Max(1, Repeat);

        if (Circle)
        {
            double diameter = Math.Min(Bounds.Width, _skeletonWidth ?? _skeletonHeight ?? 34.0);
            for (int i = 0; i < rows; i++)
            {
                double y = Bounds.Y + i * (diameter + RowSpacing);
                Rect rect = new(Bounds.X, y, diameter, diameter);
                context.FillEllipse(rect, fill);
            }

            return;
        }

        double rowH = ResolveRowHeight();
        double radius = ResolveCornerRadius(rowH);

        for (int i = 0; i < rows; i++)
        {
            double y = Bounds.Y + i * (rowH + RowSpacing);
            double rowW = _skeletonWidth.HasValue
                ? Math.Min(Bounds.Width, _skeletonWidth.Value)
                : Bounds.Width;

            // Mirror NaiveUI: multi-line text skeletons shorten the trailing line to 60% width.
            if (Text && rows > 1 && i == rows - 1)
            {
                rowW *= 0.6;
            }

            Rect rect = new(Bounds.X, y, Math.Max(2.0, rowW), rowH);
            if (radius > 0.0)
            {
                context.FillRoundedRectangle(rect, radius, radius, fill);
            }
            else
            {
                context.FillRectangle(rect, fill);
            }
        }
    }

    /// <summary>
    /// Computes the height of a single skeleton row in DIPs.
    /// </summary>
    /// <returns>
    /// Row height in DIPs.
    /// </returns>
    internal double ResolveRowHeight() => _skeletonHeight ?? (Text ? 16.0 : 20.0);

    /// <summary>
    /// Computes the corner radius in DIPs for non-circular skeleton bars.
    /// </summary>
    /// <param name="rowHeight">
    /// Height of a single skeleton row.
    /// </param>
    /// <returns>
    /// Corner radius in DIPs.
    /// </returns>
    internal double ResolveCornerRadius(double rowHeight)
    {
        if (_borderRadiusOverride.HasValue)
        {
            return _borderRadiusOverride.Value;
        }

        if (Round)
        {
            return rowHeight * 0.5;
        }

        if (Sharp)
        {
            return 0.0;
        }

        return NaiveTheme.Metrics.BorderRadius;
    }

    /// <summary>
    /// Evaluates the current skeleton fill color blended along the smooth VSync shimmer pulse.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Interpolated fill color.
    /// </returns>
    private Color ResolveAnimatedFill(NaivePalette palette)
    {
        Color baseColor = _colorOverride
            ?? (palette.IsDark ? Color.FromArgb(31, 255, 255, 255) : Color.FromHex("#EEEEEE"));
        Color highlightColor = _highlightColorOverride
            ?? (palette.IsDark ? Color.FromArgb(48, 255, 255, 255) : Color.FromHex("#DDDDDD"));

        if (!Animated)
        {
            return baseColor;
        }

        double phase =
            (NaiveSpinClock.ElapsedSeconds % ShimmerPeriodSeconds) / ShimmerPeriodSeconds;
        double t = 0.5 - 0.5 * Math.Cos(phase * Math.PI * 2.0);
        return LerpColor(baseColor, highlightColor, t);
    }

    /// <summary>
    /// Linearly interpolates between two ARGB colors.
    /// </summary>
    /// <param name="a">
    /// Start color.
    /// </param>
    /// <param name="b">
    /// End color.
    /// </param>
    /// <param name="t">
    /// Interpolation factor in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Interpolated <see cref="Color"/>.
    /// </returns>
    private static Color LerpColor(Color a, Color b, double t)
    {
        double clamped = Math.Clamp(t, 0.0, 1.0);
        byte alpha = (byte)Math.Round(a.A + (b.A - a.A) * clamped);
        byte r = (byte)Math.Round(a.R + (b.R - a.R) * clamped);
        byte g = (byte)Math.Round(a.G + (b.G - a.G) * clamped);
        byte bl = (byte)Math.Round(a.B + (b.B - a.B) * clamped);
        return Color.FromArgb(alpha, r, g, bl);
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveSpinClock"/> only while attached and <see cref="Animated"/> is enabled.
    /// </summary>
    private void SyncAnimationSubscription()
    {
        if (_isAttached && Animated)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }
}
