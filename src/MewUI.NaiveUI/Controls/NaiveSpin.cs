using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI loading spinner supporting standalone indicators and content-wrapping loading overlays with optional description text.
/// </summary>
/// <remarks>
/// Mirrors NaiveUI's <c>n-spin</c> component: uses the 1568.235ms/1333ms Material breathing arc animation,
/// Small (28px) / Medium (34px) / Large (40px) or custom numeric diameters, configurable stroke color and width,
/// and a click-blocking translucent mask when wrapping <see cref="SpinContent"/> with <see cref="Show"/> enabled.
/// </remarks>
public class NaiveSpin : UserControl
{
    /// <summary>
    /// Identifies the <see cref="Show"/> property.
    /// </summary>
    public static readonly MewProperty<bool> ShowProperty = MewProperty<bool>.Register<NaiveSpin>(
        nameof(Show),
        true,
        MewPropertyOptions.AffectsRender
    );

    /// <summary>
    /// Identifies the <see cref="SpinSize"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSize> SpinSizeProperty =
        MewProperty<NaiveSize>.Register<NaiveSpin>(
            nameof(SpinSize),
            NaiveSize.Medium,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CustomSize"/> property.
    /// </summary>
    public static readonly MewProperty<double?> CustomSizeProperty =
        MewProperty<double?>.Register<NaiveSpin>(
            nameof(CustomSize),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Description"/> property.
    /// </summary>
    public static readonly MewProperty<string?> DescriptionProperty =
        MewProperty<string?>.Register<NaiveSpin>(
            nameof(Description),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="StrokeColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> StrokeColorProperty =
        MewProperty<Color?>.Register<NaiveSpin>(
            nameof(StrokeColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="StrokeWidth"/> property.
    /// </summary>
    public static readonly MewProperty<double?> StrokeWidthProperty =
        MewProperty<double?>.Register<NaiveSpin>(
            nameof(StrokeWidth),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Rotate"/> property.
    /// </summary>
    public static readonly MewProperty<bool> RotateProperty = MewProperty<bool>.Register<NaiveSpin>(
        nameof(Rotate),
        true,
        MewPropertyOptions.AffectsRender
    );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSpin"/> class in standalone mode.
    /// </summary>
    public NaiveSpin()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontSize = 14.0;
        UpdateSpinSubscription();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSpin"/> class wrapping an arbitrary content element.
    /// </summary>
    /// <param name="content">
    /// Content element overlaid with a loading mask whenever <see cref="Show"/> is <c>true</c>.
    /// </param>
    /// <param name="show">
    /// Initial loading state.
    /// </param>
    /// <param name="description">
    /// Optional description text displayed beneath the spinner.
    /// </param>
    public NaiveSpin(Element content, bool show = true, string? description = null)
        : this()
    {
        SpinContent = content;
        Show = show;
        Description = description;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the loading spinner (and overlay mask in wrapper mode) is active.
    /// </summary>
    public bool Show
    {
        get => GetValue(ShowProperty);
        set => SetValue(ShowProperty, value);
    }

    /// <summary>
    /// Gets or sets the preset NaiveUI spinner size tier (Small=28px, Medium=34px, Large=40px).
    /// </summary>
    public NaiveSize SpinSize
    {
        get => GetValue(SpinSizeProperty);
        set => SetValue(SpinSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets an explicit spinner diameter in DIPs overriding <see cref="SpinSize"/>.
    /// </summary>
    public double? CustomSize
    {
        get => GetValue(CustomSizeProperty);
        set => SetValue(CustomSizeProperty, value.HasValue ? Math.Max(12.0, value.Value) : null);
    }

    /// <summary>
    /// Gets or sets optional description text displayed below the spinner indicator.
    /// </summary>
    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit spinner stroke color overriding <see cref="NaivePalette.Primary"/>.
    /// </summary>
    public Color? StrokeColor
    {
        get => GetValue(StrokeColorProperty);
        set => SetValue(StrokeColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit arc stroke thickness in DIPs.
    /// </summary>
    public double? StrokeWidth
    {
        get => GetValue(StrokeWidthProperty);
        set => SetValue(StrokeWidthProperty, value.HasValue ? Math.Max(1.0, value.Value) : null);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the spinner animates continuously (defaults to <c>true</c>).
    /// </summary>
    public bool Rotate
    {
        get => GetValue(RotateProperty);
        set => SetValue(RotateProperty, value);
    }

    /// <summary>
    /// Gets or sets optional wrapped content covered by a translucent loading mask when <see cref="Show"/> is <c>true</c>.
    /// </summary>
    public Element? SpinContent
    {
        get => Content;
        set
        {
            Content = value;
            HorizontalAlignment = value is not null
                ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Left;
        }
    }

    /// <summary>
    /// Configures <see cref="Show"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether the loading state is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin SetShow(bool show)
    {
        Show = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SpinSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Preset size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin SetSize(NaiveSize size)
    {
        SpinSize = size;
        CustomSize = null;
        return this;
    }

    /// <summary>
    /// Configures a custom numeric diameter fluently.
    /// </summary>
    /// <param name="diameter">
    /// Spinner diameter in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin SetSize(double diameter)
    {
        CustomSize = diameter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Description"/> fluently.
    /// </summary>
    /// <param name="description">
    /// Loading caption text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin SetDescription(string? description)
    {
        Description = description;
        return this;
    }

    /// <summary>
    /// Configures <see cref="StrokeColor"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Custom spinner color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin SetStroke(Color color)
    {
        StrokeColor = color;
        return this;
    }

    /// <summary>
    /// Configures <see cref="StrokeWidth"/> fluently.
    /// </summary>
    /// <param name="width">
    /// Explicit stroke thickness in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin SetStrokeWidth(double width)
    {
        StrokeWidth = width;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SpinContent"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Wrapped content element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSpin"/> instance.
    /// </returns>
    public NaiveSpin Body(Element content)
    {
        SpinContent = content;
        return this;
    }

    /// <summary>
    /// Resolves the effective spinner diameter in DIPs matching NaiveUI's <c>n-spin</c> size scale.
    /// </summary>
    /// <returns>
    /// Spinner diameter in DIPs.
    /// </returns>
    public double GetEffectiveDiameter()
    {
        if (CustomSize.HasValue)
        {
            return CustomSize.Value;
        }

        return SpinSize switch
        {
            NaiveSize.Tiny => 22.0,
            NaiveSize.Small => 28.0,
            NaiveSize.Large => 40.0,
            _ => 34.0,
        };
    }

    /// <summary>
    /// Synchronizes spin clock registration when <see cref="Show"/> or <see cref="Rotate"/> changes.
    /// </summary>
    /// <param name="property">
    /// Changed property metadata.
    /// </param>
    protected override void OnMewPropertyChanged(MewProperty property)
    {
        base.OnMewPropertyChanged(property);
        if (property == ShowProperty || property == RotateProperty)
        {
            UpdateSpinSubscription();
        }
    }

    /// <summary>
    /// Attaches or detaches from <see cref="NaiveSpinClock"/> with the visual tree lifecycle.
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
    /// Releases spin clock subscription on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Measures wrapped content in overlay mode or the spinner + optional description in standalone mode.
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

        double diameter = GetEffectiveDiameter();
        if (string.IsNullOrWhiteSpace(Description))
        {
            return new Size(diameter, diameter);
        }

        Size textSize = MeasureEngineText(
            Description.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );
        double w = Math.Max(diameter, Math.Ceiling(textSize.Width) + 8.0);
        double h = diameter + 8.0 + Math.Ceiling(textSize.Height);
        return new Size(w, h);
    }

    /// <summary>
    /// Renders wrapped content (when present), then overlays the translucent scrim and centered NaiveUI breathing spinner.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        base.RenderSubtree(context);

        if (!Show)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color accent = StrokeColor ?? palette.Primary;

        // Draw translucent mask backdrop over wrapped content matching NaiveUI n-spin overlay styling.
        if (Content is not null)
        {
            Color scrim = palette.IsDark
                ? Color.FromArgb(156, 16, 16, 20)
                : Color.FromArgb(168, 255, 255, 255);
            double radius = NaiveTheme.Metrics.BorderRadius;
            context.FillRoundedRectangle(Bounds, radius, radius, scrim);
        }

        double diameter = GetEffectiveDiameter();
        bool hasDescription = !string.IsNullOrWhiteSpace(Description);
        double descHeight = 0.0;
        if (hasDescription)
        {
            Size descSize = MeasureEngineText(
                Description!.AsSpan(),
                Math.Max(60.0, Bounds.Width - 16.0),
                TextWrapping.NoWrap,
                transient: true
            );
            descHeight = Math.Ceiling(descSize.Height);
        }

        double gap = hasDescription ? 8.0 : 0.0;
        double totalH = diameter + gap + descHeight;
        double startY = Bounds.Y + (Bounds.Height - totalH) * 0.5;
        double spinX = Bounds.X + (Bounds.Width - diameter) * 0.5;

        Rect spinRect = new(spinX, startY, diameter, diameter);
        NaiveSpinClock.DrawNaiveSpinner(context, spinRect, accent, StrokeWidth, animate: Rotate);

        if (hasDescription)
        {
            Rect textRect = new(Bounds.X, startY + diameter + gap, Bounds.Width, descHeight + 2.0);
            DrawEngineText(
                context,
                Description!.AsSpan(),
                textRect,
                accent,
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
    /// Intercepts pointer hit-testing over wrapped content while <see cref="Show"/> is active so masked controls cannot be clicked.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in parent space.
    /// </param>
    /// <returns>
    /// This control when blocking masked content; otherwise default subtree hit-test result.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (Content is not null && Show && Bounds.Contains(point))
        {
            return this;
        }

        return base.OnHitTest(point);
    }

    /// <summary>
    /// Registers or unregisters this spinner with <see cref="NaiveSpinClock"/> based on <see cref="Show"/> and <see cref="Rotate"/>.
    /// </summary>
    private void UpdateSpinSubscription()
    {
        if (Show && Rotate)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }
}
