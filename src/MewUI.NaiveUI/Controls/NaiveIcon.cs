using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Vector icon control rendering either a built-in <see cref="NaiveIconKind"/> or custom SVG path data.
/// </summary>
/// <remarks>
/// Uses MewUI's native <see cref="PathGeometry"/> pipeline for crisp DPI-independent rendering without external icon fonts.
/// </remarks>
public class NaiveIcon : Control
{
    /// <summary>
    /// Identifies the <see cref="Kind"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind> KindProperty =
        MewProperty<NaiveIconKind>.Register<NaiveIcon>(
            nameof(Kind),
            NaiveIconKind.None,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="PathData"/> property.
    /// </summary>
    public static readonly MewProperty<string?> PathDataProperty =
        MewProperty<string?>.Register<NaiveIcon>(
            nameof(PathData),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IconSize"/> property.
    /// </summary>
    public static readonly MewProperty<double> IconSizeProperty =
        MewProperty<double>.Register<NaiveIcon>(
            nameof(IconSize),
            16.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsFilled"/> property.
    /// </summary>
    public static readonly MewProperty<bool?> IsFilledProperty =
        MewProperty<bool?>.Register<NaiveIcon>(
            nameof(IsFilled),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ViewBoxSize"/> property.
    /// </summary>
    public static readonly MewProperty<double> ViewBoxSizeProperty =
        MewProperty<double>.Register<NaiveIcon>(
            nameof(ViewBoxSize),
            24.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="StrokeWidth"/> property.
    /// </summary>
    public static readonly MewProperty<double> StrokeWidthProperty =
        MewProperty<double>.Register<NaiveIcon>(
            nameof(StrokeWidth),
            2.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ColorOverride"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> ColorOverrideProperty =
        MewProperty<Color?>.Register<NaiveIcon>(
            nameof(ColorOverride),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsSpinning"/> property.
    /// </summary>
    public static readonly MewProperty<bool?> IsSpinningProperty =
        MewProperty<bool?>.Register<NaiveIcon>(
            nameof(IsSpinning),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveIcon"/> class.
    /// </summary>
    public NaiveIcon()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveIcon"/> class with a built-in icon kind.
    /// </summary>
    /// <param name="kind">
    /// Built-in icon identifier.
    /// </param>
    /// <param name="size">
    /// Icon width and height in DIPs.
    /// </param>
    public NaiveIcon(NaiveIconKind kind, double size = 16.0)
        : this()
    {
        Kind = kind;
        IconSize = size;
    }

    /// <summary>
    /// Gets or sets the built-in icon kind to display when <see cref="PathData"/> is not set.
    /// </summary>
    public NaiveIconKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>
    /// Gets or sets custom SVG path data. When non-empty, this takes precedence over <see cref="Kind"/>.
    /// </summary>
    public string? PathData
    {
        get => GetValue(PathDataProperty);
        set => SetValue(PathDataProperty, value);
    }

    /// <summary>
    /// Gets or sets the square icon dimension in DIPs.
    /// </summary>
    public double IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, Math.Max(4.0, value));
    }

    /// <summary>
    /// Gets or sets an explicit fill/stroke override for custom <see cref="PathData"/>.
    /// </summary>
    public bool? IsFilled
    {
        get => GetValue(IsFilledProperty);
        set => SetValue(IsFilledProperty, value);
    }

    /// <summary>
    /// Gets or sets the coordinate view-box side length for custom <see cref="PathData"/>.
    /// </summary>
    public double ViewBoxSize
    {
        get => GetValue(ViewBoxSizeProperty);
        set => SetValue(ViewBoxSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets the stroke thickness in view-box units when rendering a stroked icon.
    /// </summary>
    public double StrokeWidth
    {
        get => GetValue(StrokeWidthProperty);
        set => SetValue(StrokeWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit icon color overriding the active theme text color.
    /// </summary>
    public Color? ColorOverride
    {
        get => GetValue(ColorOverrideProperty);
        set => SetValue(ColorOverrideProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the icon continuously rotates. When <c>null</c>, <see cref="NaiveIconKind.Loading"/> spins automatically.
    /// </summary>
    public bool? IsSpinning
    {
        get => GetValue(IsSpinningProperty);
        set => SetValue(IsSpinningProperty, value);
    }

    /// <summary>
    /// Gets a value indicating whether continuous spin animation is effectively active for this icon.
    /// </summary>
    public bool EffectiveIsSpinning => IsSpinning ?? (Kind == NaiveIconKind.Loading);

    /// <summary>
    /// Configures <see cref="IsSpinning"/> fluently.
    /// </summary>
    /// <param name="spinning">
    /// Whether the icon should spin continuously.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveIcon"/> instance.
    /// </returns>
    public NaiveIcon Spin(bool spinning = true)
    {
        IsSpinning = spinning;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Kind"/> fluently.
    /// </summary>
    /// <param name="kind">
    /// Built-in icon kind.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveIcon"/> instance.
    /// </returns>
    public NaiveIcon SetKind(NaiveIconKind kind)
    {
        Kind = kind;
        return this;
    }

    /// <summary>
    /// Sets custom SVG <see cref="PathData"/> fluently.
    /// </summary>
    /// <param name="pathData">
    /// SVG path data string.
    /// </param>
    /// <param name="isFilled">
    /// Whether to fill or stroke the custom path.
    /// </param>
    /// <param name="viewBoxSize">
    /// Source view-box side length.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveIcon"/> instance.
    /// </returns>
    public NaiveIcon SetPathData(string pathData, bool isFilled = true, double viewBoxSize = 24.0)
    {
        PathData = pathData;
        IsFilled = isFilled;
        ViewBoxSize = viewBoxSize;
        return this;
    }

    /// <summary>
    /// Sets <see cref="IconSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Square icon dimension in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveIcon"/> instance.
    /// </returns>
    public NaiveIcon SetSize(double size)
    {
        IconSize = size;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ColorOverride"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Explicit icon color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveIcon"/> instance.
    /// </returns>
    public NaiveIcon SetColor(Color color)
    {
        ColorOverride = color;
        return this;
    }

    /// <summary>
    /// Measures the icon to its configured square <see cref="IconSize"/> plus padding.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired icon bounds size.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double s = IconSize;
        return new Size(s + Padding.Left + Padding.Right, s + Padding.Top + Padding.Bottom);
    }

    /// <summary>
    /// Synchronizes spin clock registration when <see cref="Kind"/> or <see cref="IsSpinning"/> changes.
    /// </summary>
    /// <param name="property">
    /// Changed property metadata.
    /// </param>
    protected override void OnMewPropertyChanged(MewProperty property)
    {
        base.OnMewPropertyChanged(property);
        if (property == KindProperty || property == IsSpinningProperty)
        {
            UpdateSpinSubscription();
        }
    }

    /// <summary>
    /// Starts or stops spin clock subscription as the icon attaches to or detaches from a visual tree.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is null)
        {
            NaiveSpinClock.Unsubscribe(this);
        }
        else
        {
            UpdateSpinSubscription();
        }
    }

    /// <summary>
    /// Ensures spin clock subscription is released on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Renders the vector icon path inside the control bounds.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        Color color = ColorOverride ?? NaiveTheme.ResolvePalette(Theme).Text2;
        if (!IsEffectivelyEnabled)
        {
            color = NaiveTheme.ResolvePalette(Theme).TextDisabled;
        }

        double side = Math.Min(
            Math.Max(0, Bounds.Width - Padding.Left - Padding.Right),
            Math.Max(0, Bounds.Height - Padding.Top - Padding.Bottom)
        );
        double x =
            Bounds.X + Padding.Left + (Bounds.Width - Padding.Left - Padding.Right - side) * 0.5;
        double y =
            Bounds.Y + Padding.Top + (Bounds.Height - Padding.Top - Padding.Bottom - side) * 0.5;
        Rect dest = new(x, y, side, side);
        double rotation = EffectiveIsSpinning ? NaiveSpinClock.GetAngleRadians() : 0.0;

        if (!string.IsNullOrWhiteSpace(PathData))
        {
            NaiveIcons.Draw(
                context,
                PathData,
                dest,
                color,
                IsFilled ?? true,
                ViewBoxSize,
                StrokeWidth,
                rotation
            );
            return;
        }

        if (Kind == NaiveIconKind.Loading)
        {
            NaiveSpinClock.DrawNaiveSpinner(context, dest, color, animate: EffectiveIsSpinning);
            return;
        }

        NaiveIcons.Draw(context, Kind, dest, color, rotation);
    }

    /// <summary>
    /// Registers or unregisters this icon with <see cref="NaiveSpinClock"/> based on <see cref="EffectiveIsSpinning"/>.
    /// </summary>
    private void UpdateSpinSubscription()
    {
        if (EffectiveIsSpinning)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }
}
