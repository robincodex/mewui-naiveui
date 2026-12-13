using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Enhanced NaiveUI button deriving from <see cref="Button"/> with full <c>n-button</c> parity.
/// </summary>
/// <remarks>
/// Preserves native <see cref="Button"/> click, command, keyboard, and focus semantics while implementing
/// NaiveUI's complete variant hierarchy (Solid, Default, Secondary, Tertiary, Quaternary, Ghost, Dashed, Text),
/// <see cref="IsStrong"/> typography, <see cref="IsBlock"/> full-width layout, custom colors, left/right icon
/// placement, smooth VSync loading-slot expansion, expanding click wave animation (<see cref="EnableWave"/>),
/// and seamless joining inside <see cref="NaiveButtonGroup"/>.
/// </remarks>
public class NaiveButton : Button
{
    /// <summary>
    /// Dash pattern used when <see cref="IsDashed"/> is enabled.
    /// </summary>
    private static readonly double[] DashedPattern = [4.0, 3.0];

    /// <summary>
    /// Cached stroke style for dashed button outlines.
    /// </summary>
    private static readonly StrokeStyle DashedStrokeStyle = new()
    {
        DashArray = DashedPattern,
        LineCap = StrokeLineCap.Flat,
    };

    /// <summary>
    /// NaiveUI wave and transition easing curve matching CSS <c>cubic-bezier(0, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> EaseOutCurve = Easing.CubicBezier(
        0.0,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// NaiveUI standard transition curve matching CSS <c>cubic-bezier(0.4, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> StandardCurve = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Identifies the <see cref="ButtonType"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveButtonType> ButtonTypeProperty =
        MewProperty<NaiveButtonType>.Register<NaiveButton>(
            nameof(ButtonType),
            NaiveButtonType.Default,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ButtonSize"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSize> ButtonSizeProperty =
        MewProperty<NaiveSize>.Register<NaiveButton>(
            nameof(ButtonSize),
            NaiveSize.Medium,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsDashed"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsDashedProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsDashed),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsSecondary"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsSecondaryProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsSecondary),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsTertiary"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsTertiaryProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsTertiary),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsGhost"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsGhostProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsGhost),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsQuaternary"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsQuaternaryProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsQuaternary),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsText"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsTextProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsText),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsStrong"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsStrongProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsStrong),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsBlock"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsBlockProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsBlock),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsRound"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsRoundProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsRound),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsCircle"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsCircleProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsCircle),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsLoading"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsLoadingProperty =
        MewProperty<bool>.Register<NaiveButton>(
            nameof(IsLoading),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Icon"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind> IconProperty =
        MewProperty<NaiveIconKind>.Register<NaiveButton>(
            nameof(Icon),
            NaiveIconKind.None,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IconPlacement"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconPlacement> IconPlacementProperty =
        MewProperty<NaiveIconPlacement>.Register<NaiveButton>(
            nameof(IconPlacement),
            NaiveIconPlacement.Left,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CustomColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> CustomColorProperty =
        MewProperty<Color?>.Register<NaiveButton>(
            nameof(CustomColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CustomTextColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> CustomTextColorProperty =
        MewProperty<Color?>.Register<NaiveButton>(
            nameof(CustomTextColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="EnableWave"/> property.
    /// </summary>
    public static readonly MewProperty<bool> EnableWaveProperty =
        MewProperty<bool>.Register<NaiveButton>(nameof(EnableWave), true, MewPropertyOptions.None);

    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string> TextProperty =
        MewProperty<string>.Register<NaiveButton>(
            nameof(Text),
            string.Empty,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Tracks whether this button is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Normalized progress (<c>0..1</c>) of the expanding NaiveUI click wave ring.
    /// </summary>
    private double _waveProgress;

    /// <summary>
    /// Indicates whether a click wave animation is currently visible.
    /// </summary>
    private bool _waveActive;

    /// <summary>
    /// Active VSync animation clock driving the click wave expansion.
    /// </summary>
    private AnimationClock? _waveClock;

    /// <summary>
    /// Normalized expansion factor (<c>0..1</c>) for the icon/loading slot when toggling <see cref="IsLoading"/>.
    /// </summary>
    private double _loadingSlotFactor;

    /// <summary>
    /// Active VSync animation clock animating the loading icon slot width.
    /// </summary>
    private AnimationClock? _loadingSlotClock;

    /// <summary>
    /// Optional selective corner mask applied when hosted inside a <see cref="NaiveButtonGroup"/>.
    /// </summary>
    private ButtonCornerMask _groupCornerMask = ButtonCornerMask.All;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveButton"/> class.
    /// </summary>
    public NaiveButton()
    {
        Cursor = CursorType.Hand;
        VerticalAlignment = VerticalAlignment.Center;
        // Prevent Button's default Medium stylesheet MinHeight (34px) from stretching Tiny/Small NaiveButtons.
        MinWidth = 0.0;
        MinHeight = 0.0;
        Padding = new Thickness(0);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveButton"/> class with label text.
    /// </summary>
    /// <param name="text">
    /// Button display text.
    /// </param>
    public NaiveButton(string text)
        : this()
    {
        Text = text;
    }

    /// <summary>
    /// Gets or sets the semantic button color variant.
    /// </summary>
    public NaiveButtonType ButtonType
    {
        get => GetValue(ButtonTypeProperty);
        set => SetValue(ButtonTypeProperty, value);
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier controlling height, padding, and font size.
    /// </summary>
    public NaiveSize ButtonSize
    {
        get => GetValue(ButtonSizeProperty);
        set => SetValue(ButtonSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button renders with a NaiveUI dashed outline.
    /// </summary>
    public bool IsDashed
    {
        get => GetValue(IsDashedProperty);
        set => SetValue(IsDashedProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button uses NaiveUI's soft semantic-tinted secondary style.
    /// </summary>
    public bool IsSecondary
    {
        get => GetValue(IsSecondaryProperty);
        set => SetValue(IsSecondaryProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button uses NaiveUI's neutral-filled tertiary modifier style.
    /// </summary>
    public bool IsTertiary
    {
        get => GetValue(IsTertiaryProperty);
        set => SetValue(IsTertiaryProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button uses transparent outlined ghost styling.
    /// </summary>
    public bool IsGhost
    {
        get => GetValue(IsGhostProperty);
        set => SetValue(IsGhostProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button uses borderless hover-tinted quaternary styling.
    /// </summary>
    public bool IsQuaternary
    {
        get => GetValue(IsQuaternaryProperty);
        set => SetValue(IsQuaternaryProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button renders as a borderless, backgroundless inline text button.
    /// </summary>
    public bool IsText
    {
        get => GetValue(IsTextProperty);
        set => SetValue(IsTextProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button text uses emphasized bold/semibold weight.
    /// </summary>
    public bool IsStrong
    {
        get => GetValue(IsStrongProperty);
        set => SetValue(IsStrongProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button expands horizontally to fill its parent container.
    /// </summary>
    public bool IsBlock
    {
        get => GetValue(IsBlockProperty);
        set => SetValue(IsBlockProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button renders with pill-rounded corners.
    /// </summary>
    public bool IsRound
    {
        get => GetValue(IsRoundProperty);
        set => SetValue(IsRoundProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the button renders as a circular icon button.
    /// </summary>
    public bool IsCircle
    {
        get => GetValue(IsCircleProperty);
        set => SetValue(IsCircleProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a live loading indicator is shown and user clicks are blocked.
    /// </summary>
    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional vector icon rendered alongside <see cref="Text"/>.
    /// </summary>
    public NaiveIconKind Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets whether <see cref="Icon"/> (or loading spinner) appears on the left or right of <see cref="Text"/>.
    /// </summary>
    public NaiveIconPlacement IconPlacement
    {
        get => GetValue(IconPlacementProperty);
        set => SetValue(IconPlacementProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom accent/fill color overriding the theme semantic palette.
    /// </summary>
    public Color? CustomColor
    {
        get => GetValue(CustomColorProperty);
        set => SetValue(CustomColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit text/icon color overriding the computed foreground color.
    /// </summary>
    public Color? CustomTextColor
    {
        get => GetValue(CustomTextColorProperty);
        set => SetValue(CustomTextColorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether clicking plays NaiveUI's expanding outer wave ring animation.
    /// </summary>
    public bool EnableWave
    {
        get => GetValue(EnableWaveProperty);
        set => SetValue(EnableWaveProperty, value);
    }

    /// <summary>
    /// Gets or sets the button label text.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>
    /// Configures <see cref="Text"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Display text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton SetText(string text)
    {
        Text = text;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ButtonType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Semantic button type.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Type(NaiveButtonType type)
    {
        ButtonType = type;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ButtonSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Size(NaiveSize size)
    {
        ButtonSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsDashed"/> fluently.
    /// </summary>
    /// <param name="dashed">
    /// Whether to draw a dashed border.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Dashed(bool dashed = true)
    {
        IsDashed = dashed;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsSecondary"/> fluently.
    /// </summary>
    /// <param name="secondary">
    /// Whether to render as a soft secondary button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Secondary(bool secondary = true)
    {
        IsSecondary = secondary;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsTertiary"/> fluently.
    /// </summary>
    /// <param name="tertiary">
    /// Whether to render with NaiveUI's neutral-filled tertiary modifier style.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Tertiary(bool tertiary = true)
    {
        IsTertiary = tertiary;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsGhost"/> fluently.
    /// </summary>
    /// <param name="ghost">
    /// Whether to render as a ghost button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Ghost(bool ghost = true)
    {
        IsGhost = ghost;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsQuaternary"/> fluently.
    /// </summary>
    /// <param name="quaternary">
    /// Whether to render as a quaternary button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Quaternary(bool quaternary = true)
    {
        IsQuaternary = quaternary;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsText"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Whether to render as a borderless inline text button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton AsText(bool text = true)
    {
        IsText = text;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsStrong"/> fluently.
    /// </summary>
    /// <param name="strong">
    /// Whether to emphasize the label with semibold weight.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Strong(bool strong = true)
    {
        IsStrong = strong;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsBlock"/> fluently so the button fills its parent's horizontal width.
    /// </summary>
    /// <param name="block">
    /// Whether to stretch full-width.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Block(bool block = true)
    {
        IsBlock = block;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRound"/> fluently.
    /// </summary>
    /// <param name="round">
    /// Whether to use pill-rounded corners.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Round(bool round = true)
    {
        IsRound = round;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsCircle"/> fluently.
    /// </summary>
    /// <param name="circle">
    /// Whether to render as a circular button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Circle(bool circle = true)
    {
        IsCircle = circle;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsLoading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether to display a loading indicator.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Loading(bool loading = true)
    {
        IsLoading = loading;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Icon"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Vector icon kind.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton SetIcon(NaiveIconKind icon)
    {
        Icon = icon;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IconPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Icon placement relative to <see cref="Text"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton SetIconPlacement(NaiveIconPlacement placement)
    {
        IconPlacement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CustomColor"/> and optional <see cref="CustomTextColor"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Custom accent or fill color.
    /// </param>
    /// <param name="textColor">
    /// Optional explicit foreground color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton SetColor(Color color, Color? textColor = null)
    {
        CustomColor = color;
        if (textColor.HasValue)
        {
            CustomTextColor = textColor.Value;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="CustomTextColor"/> fluently.
    /// </summary>
    /// <param name="textColor">
    /// Explicit label and icon color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton SetTextColor(Color textColor)
    {
        CustomTextColor = textColor;
        return this;
    }

    /// <summary>
    /// Configures <see cref="EnableWave"/> fluently.
    /// </summary>
    /// <param name="enable">
    /// Whether the click wave animation is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButton"/> instance.
    /// </returns>
    public NaiveButton Wave(bool enable = true)
    {
        EnableWave = enable;
        return this;
    }

    /// <summary>
    /// Gets whether this button should elevate above sibling controls in a group due to active press or click wave.
    /// </summary>
    internal bool IsGroupElevatedActive =>
        IsEffectivelyEnabled && !IsLoading && (IsPressed || _waveActive);

    /// <summary>
    /// Sets which corners remain rounded when this button participates in a <see cref="NaiveButtonGroup"/>.
    /// </summary>
    /// <param name="mask">
    /// Corner rounding bitmask.
    /// </param>
    internal void SetGroupCornerMask(ButtonCornerMask mask)
    {
        if (_groupCornerMask != mask)
        {
            _groupCornerMask = mask;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Synchronizes spin clock registration, loading slot animation, block alignment, and cursor state.
    /// </summary>
    /// <param name="property">
    /// Changed property metadata.
    /// </param>
    protected override void OnMewPropertyChanged(MewProperty property)
    {
        base.OnMewPropertyChanged(property);

        if (property == IsLoadingProperty)
        {
            UpdateSpinSubscription();
            AnimateLoadingSlot(IsLoading);
            Cursor = IsLoading || !IsEffectivelyEnabled ? CursorType.Arrow : CursorType.Hand;
        }
        else if (property == IsBlockProperty)
        {
            HorizontalAlignment = IsBlock ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
        }
    }

    /// <summary>
    /// Starts or stops spin clock and wave animations as the button attaches to or detaches from a visual tree.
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
        _isAttached = newRoot is not null;
        if (!_isAttached)
        {
            NaiveSpinClock.Unsubscribe(this);
            StopAnimations();
        }
        else
        {
            _loadingSlotFactor = IsLoading ? 1.0 : 0.0;
            UpdateSpinSubscription();
        }
    }

    /// <summary>
    /// Releases spin clock and transition clocks when the button is disposed.
    /// </summary>
    protected override void OnDispose()
    {
        NaiveSpinClock.Unsubscribe(this);
        StopAnimations();
        base.OnDispose();
    }

    /// <summary>
    /// Suppresses pointer clicks while <see cref="IsLoading"/> is active.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (IsLoading)
        {
            e.Handled = true;
            return;
        }

        base.OnMouseDown(e);
    }

    /// <summary>
    /// Triggers NaiveUI's expanding click wave ring when activated by pointer release.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (IsLoading)
        {
            e.Handled = true;
            return;
        }

        bool wasPressed = IsPressed;
        bool wasInside = false;
        if (wasPressed && _isAttached && e.Button == MouseButton.Left && IsEffectivelyEnabled)
        {
            Point pos = e.GetPosition(this);
            wasInside = pos.X >= 0 && pos.Y >= 0 && pos.X <= Bounds.Width && pos.Y <= Bounds.Height;
        }

        // base.OnMouseUp invokes Click handlers, which may detach this button (e.g. closing an overlay/modal).
        base.OnMouseUp(e);

        if (wasInside && _isAttached && IsEffectivelyEnabled)
        {
            TriggerWave();
        }
    }

    /// <summary>
    /// Suppresses keyboard activation while <see cref="IsLoading"/> is active and triggers click wave on activation.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsLoading && e.Key is Key.Space or Key.Enter)
        {
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
        if (_isAttached && IsEffectivelyEnabled && e.Key is Key.Space or Key.Enter)
        {
            TriggerWave();
        }
    }

    /// <summary>
    /// Measures button dimensions according to <see cref="ButtonSize"/>, label text, icon, loading slot, and shape flags.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired button size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double fontSize = metrics.GetFontSize(ButtonSize);
        FontWeight weight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal;
        double iconSize = Math.Max(12.0, fontSize);

        bool hasStaticIcon = Icon != NaiveIconKind.None;
        bool hasText = !string.IsNullOrEmpty(Text);
        double effectiveIconFactor = hasStaticIcon
            ? 1.0
            : (
                IsLoading
                    ? Math.Max(_loadingSlotFactor, _isAttached ? 0.0 : 1.0)
                    : _loadingSlotFactor
            );

        if (IsText)
        {
            double textW = hasText ? MeasureLabelWidth(Text, fontSize, weight) : 0.0;
            double iconW = effectiveIconFactor > 0.001 ? iconSize * effectiveIconFactor : 0.0;
            double gapW = hasText && effectiveIconFactor > 0.001 ? 6.0 * effectiveIconFactor : 0.0;
            double textH = Math.Ceiling(fontSize * 1.45);
            return new Size(Math.Ceiling(iconW + gapW + textW), Math.Max(textH, iconSize));
        }

        double height = metrics.GetControlHeight(ButtonSize);
        bool hasAnyIcon = hasStaticIcon || IsLoading || _loadingSlotFactor > 0.001;
        if (IsCircle || (hasAnyIcon && !hasText))
        {
            return new Size(height, height);
        }

        Thickness pad = metrics.GetButtonPadding(ButtonSize);
        double contentWidth = 0.0;
        if (effectiveIconFactor > 0.001)
        {
            contentWidth += iconSize * effectiveIconFactor;
        }

        if (hasText)
        {
            double textW = MeasureLabelWidth(Text, fontSize, weight);
            if (effectiveIconFactor > 0.001)
            {
                contentWidth += 6.0 * effectiveIconFactor;
            }

            contentWidth += textW;
        }

        double width = Math.Max(height, Math.Ceiling(contentWidth) + pad.Left + pad.Right);
        return new Size(width, height);
    }

    /// <summary>
    /// Renders the NaiveUI button surface, optional click wave ring, solid or dashed border, icon/loading spinner, and label.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;

        // Resolve visual state colors according to NaiveUI button hierarchy.
        (Color fill, Color border, Color foreground, Color waveColor) = ResolveStateColors(palette);

        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = IsCircle || IsRound ? rect.Height * 0.5 : metrics.BorderRadius;

        // Draw NaiveUI expanding click wave halo around the button silhouette.
        if (_waveActive && !IsText && !IsQuaternary && waveColor.A > 0)
        {
            double spread = 6.0 * _waveProgress;
            double waveAlphaFactor = Math.Max(0.0, 1.0 - _waveProgress);
            byte alpha = (byte)Math.Round(150.0 * waveAlphaFactor * waveAlphaFactor);
            if (alpha > 0)
            {
                Rect waveRect = new(
                    rect.X - spread,
                    rect.Y - spread,
                    rect.Width + spread * 2.0,
                    rect.Height + spread * 2.0
                );
                double waveRadius = radius + spread;
                DrawShapeOutline(
                    context,
                    waveRect,
                    waveRadius,
                    new Pen(waveColor.WithAlpha(alpha), 1.5),
                    _groupCornerMask
                );
            }
        }

        // Render background fill when non-transparent.
        if (!IsText && fill.A > 0)
        {
            FillShape(context, rect, radius, fill, _groupCornerMask);
        }

        // Render either dashed or solid hairline border.
        if (!IsText && border.A > 0 && !IsQuaternary && !IsSecondary && !IsTertiary)
        {
            if (IsDashed)
            {
                Rect strokeRect = new(
                    rect.X + 0.5,
                    rect.Y + 0.5,
                    Math.Max(0, rect.Width - 1.0),
                    Math.Max(0, rect.Height - 1.0)
                );
                DrawShapeOutline(
                    context,
                    strokeRect,
                    radius,
                    new Pen(border, metrics.BorderThickness, DashedStrokeStyle),
                    _groupCornerMask
                );
            }
            else if (_groupCornerMask == ButtonCornerMask.All)
            {
                context.DrawRoundedRectangle(
                    rect,
                    radius,
                    radius,
                    border,
                    metrics.BorderThickness,
                    strokeInset: true
                );
            }
            else
            {
                Rect insetRect = new(
                    rect.X + 0.5,
                    rect.Y + 0.5,
                    Math.Max(0, rect.Width - 1.0),
                    Math.Max(0, rect.Height - 1.0)
                );
                DrawShapeOutline(
                    context,
                    insetRect,
                    radius,
                    new Pen(border, metrics.BorderThickness),
                    _groupCornerMask
                );
            }
        }

        // Render centered icon/spinner + text layout inside the button bounds.
        RenderIconAndLabel(context, rect, foreground);
    }

    /// <summary>
    /// Resolves background, border, foreground, and click-wave colors for the current button mode and state.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Tuple of fill, border, foreground, and wave colors.
    /// </returns>
    private (Color Fill, Color Border, Color Foreground, Color Wave) ResolveStateColors(
        NaivePalette palette
    )
    {
        // Keep loading buttons vivid (matching NaiveUI web) while suppressing hover/press feedback.
        bool enabled = IsEffectivelyEnabled;
        bool interactive = enabled && !IsLoading;
        bool hot = interactive && IsMouseOver;
        bool pressed = interactive && IsPressed;

        bool hasCustomColor = CustomColor.HasValue;
        Color baseAccent =
            hasCustomColor ? CustomColor!.Value
            : ButtonType is NaiveButtonType.Default or NaiveButtonType.Tertiary ? palette.Text2
            : palette.GetButtonColor(ButtonType);
        Color hoverAccent = hasCustomColor
            ? AdjustBrightness(CustomColor!.Value, 0.14)
            : palette.GetButtonHoverColor(ButtonType);
        Color pressedAccent = hasCustomColor
            ? AdjustBrightness(CustomColor!.Value, -0.14)
            : palette.GetButtonPressedColor(ButtonType);
        Color waveAccent =
            hasCustomColor ? CustomColor!.Value
            : ButtonType is NaiveButtonType.Default or NaiveButtonType.Tertiary ? palette.Primary
            : palette.GetButtonColor(ButtonType);

        // 1. Borderless inline text button.
        if (IsText)
        {
            if (!enabled)
            {
                Color disabledText = (CustomTextColor ?? baseAccent).WithAlpha(128);
                return (Color.Transparent, Color.Transparent, disabledText, Color.Transparent);
            }

            Color textFg = CustomTextColor is { } explicitFg
                ? (
                    pressed ? AdjustBrightness(explicitFg, -0.14)
                    : hot ? AdjustBrightness(explicitFg, 0.14)
                    : explicitFg
                )
                : (
                    pressed ? pressedAccent
                    : hot ? hoverAccent
                    : baseAccent
                );
            return (Color.Transparent, Color.Transparent, textFg, Color.Transparent);
        }

        // 2. Quaternary button (transparent at rest, neutral tint on hover/press).
        if (IsQuaternary)
        {
            Color bg =
                pressed ? palette.SelectedBackground
                : hot ? palette.HoverBackground
                : Color.Transparent;
            Color fg = CustomTextColor ?? baseAccent;
            if (!enabled)
            {
                fg = palette.TextDisabled;
            }

            return (bg, Color.Transparent, fg, Color.Transparent);
        }

        // 3. Tertiary modifier button (neutral subtle gray fill + semantic text color).
        if (IsTertiary)
        {
            Color restFill = palette.IsDark
                ? Color.FromArgb(20, 255, 255, 255)
                : Color.FromArgb(14, 46, 51, 56);
            Color hoverFill = palette.IsDark
                ? Color.FromArgb(32, 255, 255, 255)
                : Color.FromArgb(24, 46, 51, 56);
            Color pressFill = palette.IsDark
                ? Color.FromArgb(44, 255, 255, 255)
                : Color.FromArgb(36, 46, 51, 56);

            Color bg =
                !enabled ? restFill.WithAlpha((byte)(restFill.A / 2))
                : pressed ? pressFill
                : hot ? hoverFill
                : restFill;
            Color fg = CustomTextColor ?? baseAccent;
            if (!enabled)
            {
                fg = fg.WithAlpha(128);
            }

            return (bg, Color.Transparent, fg, waveAccent);
        }

        // 4. Secondary modifier button (soft semantic-tinted fill + semantic text color).
        if (IsSecondary)
        {
            Color tintSource =
                !hasCustomColor && ButtonType is NaiveButtonType.Default or NaiveButtonType.Tertiary
                    ? palette.Text2
                    : baseAccent;
            byte alpha =
                pressed ? (byte)56
                : hot ? (byte)42
                : (byte)28;
            Color bg = tintSource.WithAlpha(enabled ? alpha : (byte)16);
            Color fg = CustomTextColor ?? tintSource;
            if (!enabled)
            {
                fg = fg.WithAlpha(128);
            }

            return (bg, Color.Transparent, fg, waveAccent);
        }

        // 5. Ghost, Dashed, or Default outlined button.
        if (IsDashed || IsGhost || (!hasCustomColor && ButtonType == NaiveButtonType.Default))
        {
            Color borderColor =
                !hasCustomColor && ButtonType == NaiveButtonType.Default
                    ? palette.Border
                    : baseAccent;
            Color fgColor = CustomTextColor
                ?? (
                    !hasCustomColor && ButtonType == NaiveButtonType.Default
                        ? palette.Text2
                        : baseAccent
                );

            if (!enabled)
            {
                return (
                    Color.Transparent,
                    palette.Divider,
                    palette.TextDisabled,
                    Color.Transparent
                );
            }

            if (pressed)
            {
                return (pressedAccent.WithAlpha(20), pressedAccent, pressedAccent, waveAccent);
            }

            if (hot)
            {
                return (hoverAccent.WithAlpha(12), hoverAccent, hoverAccent, waveAccent);
            }

            return (Color.Transparent, borderColor, fgColor, waveAccent);
        }

        // 6. Legacy ButtonType.Tertiary outline button.
        if (!hasCustomColor && ButtonType == NaiveButtonType.Tertiary)
        {
            if (!enabled)
            {
                return (
                    Color.Transparent,
                    palette.Divider,
                    palette.TextDisabled,
                    Color.Transparent
                );
            }

            return pressed ? (palette.SelectedBackground, palette.Border, palette.Text1, waveAccent)
                : hot ? (palette.HoverBackground, palette.Border, palette.Text2, waveAccent)
                : (Color.Transparent, palette.Border, palette.Text3, waveAccent);
        }

        // 7. Solid semantic or custom-colored button.
        Color solidFill =
            pressed ? pressedAccent
            : hot ? hoverAccent
            : baseAccent;
        Color solidText = CustomTextColor
            ?? (
                hasCustomColor
                    ? ComputeContrastingText(CustomColor!.Value)
                    : palette.GetButtonForeground(ButtonType)
            );
        if (!enabled)
        {
            solidFill = baseAccent.WithAlpha(128);
            solidText = solidText.WithAlpha(178);
        }

        return (solidFill, solidFill, solidText, waveAccent);
    }

    /// <summary>
    /// Draws the optional icon/loading spinner and centered label text with left or right icon placement.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Outer button bounds.
    /// </param>
    /// <param name="foreground">
    /// Resolved foreground color.
    /// </param>
    private void RenderIconAndLabel(IGraphicsContext context, Rect rect, Color foreground)
    {
        double fontSize = NaiveTheme.Metrics.GetFontSize(ButtonSize);
        FontWeight weight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal;
        double iconSize = Math.Max(12.0, fontSize);

        bool hasStaticIcon = Icon != NaiveIconKind.None;
        bool showSpinner = IsLoading || (!hasStaticIcon && _loadingSlotFactor > 0.02);
        bool hasIcon = hasStaticIcon || showSpinner;
        bool hasText = !string.IsNullOrEmpty(Text);
        double slotFactor = hasStaticIcon
            ? 1.0
            : (IsLoading ? Math.Max(_loadingSlotFactor, 0.05) : _loadingSlotFactor);

        if (hasIcon && !hasText)
        {
            Rect iconRect = new(
                rect.X + (rect.Width - iconSize) * 0.5,
                rect.Y + (rect.Height - iconSize) * 0.5,
                iconSize,
                iconSize
            );
            DrawButtonIcon(context, iconRect, foreground, showSpinner, slotFactor);
            return;
        }

        if (!hasIcon && hasText)
        {
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                Text,
                rect,
                foreground,
                fontSize: fontSize,
                fontWeight: weight,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
            return;
        }

        if (hasIcon && hasText)
        {
            double textWidth = MeasureLabelWidth(Text, fontSize, weight);
            double renderedIconW = iconSize * slotFactor;
            double gap = 6.0 * slotFactor;
            double totalWidth = renderedIconW + gap + textWidth;
            double startX = rect.X + (rect.Width - totalWidth) * 0.5;

            double iconX;
            double textX;
            if (IconPlacement == NaiveIconPlacement.Right)
            {
                textX = startX;
                iconX = startX + textWidth + gap;
            }
            else
            {
                iconX = startX;
                textX = startX + renderedIconW + gap;
            }

            if (renderedIconW > 1.0)
            {
                double scaledSide = Math.Max(2.0, iconSize * slotFactor);
                Rect iconRect = new(
                    iconX + (renderedIconW - scaledSide) * 0.5,
                    rect.Y + (rect.Height - scaledSide) * 0.5,
                    scaledSide,
                    scaledSide
                );
                DrawButtonIcon(context, iconRect, foreground, showSpinner, slotFactor);
            }

            Rect textRect = new(textX, rect.Y, textWidth + 2.0, rect.Height);
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                Text,
                textRect,
                foreground,
                fontSize: fontSize,
                fontWeight: weight,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Draws either the animated NaiveUI breathing spinner or static vector icon inside <paramref name="iconRect"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="iconRect">
    /// Target icon bounds.
    /// </param>
    /// <param name="foreground">
    /// Foreground color.
    /// </param>
    /// <param name="showSpinner">
    /// Whether to render the loading spinner instead of <see cref="Icon"/>.
    /// </param>
    /// <param name="opacityFactor">
    /// Opacity multiplier in <c>[0, 1]</c> during slot expansion/collapse.
    /// </param>
    private void DrawButtonIcon(
        IGraphicsContext context,
        Rect iconRect,
        Color foreground,
        bool showSpinner,
        double opacityFactor
    )
    {
        Color tinted = foreground.WithAlpha(
            (byte)Math.Round(foreground.A * Math.Clamp(opacityFactor, 0.0, 1.0))
        );
        if (showSpinner)
        {
            NaiveSpinClock.DrawNaiveSpinner(context, iconRect, tinted);
        }
        else if (Icon != NaiveIconKind.None)
        {
            NaiveIcons.Draw(context, Icon, iconRect, tinted);
        }
    }

    /// <summary>
    /// Starts NaiveUI's expanding click wave animation around the button border.
    /// </summary>
    private void TriggerWave()
    {
        if (!EnableWave || IsText || IsQuaternary || !Application.IsRunning || !_isAttached)
        {
            return;
        }

        if (_waveClock is not null)
        {
            _waveClock.Stop();
            _waveClock = null;
        }

        _waveActive = true;
        _waveProgress = 0.0;
        InvalidateVisual();

        AnimationClock clock = new(TimeSpan.FromMilliseconds(560), EaseOutCurve)
        {
            TickCallback = p =>
            {
                _waveProgress = Math.Clamp(p, 0.0, 1.0);
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _waveActive = false;
                _waveProgress = 0.0;
                _waveClock = null;
                InvalidateVisual();
            },
        };
        _waveClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Smoothly expands or collapses the loading spinner slot width when <see cref="IsLoading"/> toggles.
    /// </summary>
    /// <param name="loading">
    /// Target loading state.
    /// </param>
    private void AnimateLoadingSlot(bool loading)
    {
        if (_loadingSlotClock is not null)
        {
            _loadingSlotClock.Stop();
            _loadingSlotClock = null;
        }

        double target = loading ? 1.0 : 0.0;
        if (!Application.IsRunning || !_isAttached || Icon != NaiveIconKind.None)
        {
            _loadingSlotFactor = target;
            InvalidateMeasure();
            InvalidateVisual();
            return;
        }

        double start = _loadingSlotFactor;
        if (Math.Abs(target - start) < 0.001)
        {
            _loadingSlotFactor = target;
            return;
        }

        AnimationClock clock = new(TimeSpan.FromMilliseconds(200), StandardCurve)
        {
            TickCallback = p =>
            {
                _loadingSlotFactor = start + (target - start) * Math.Clamp(p, 0.0, 1.0);
                InvalidateMeasure();
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _loadingSlotFactor = target;
                _loadingSlotClock = null;
                InvalidateMeasure();
                InvalidateVisual();
            },
        };
        _loadingSlotClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Registers or unregisters this button with <see cref="NaiveSpinClock"/> based on <see cref="IsLoading"/>.
    /// </summary>
    private void UpdateSpinSubscription()
    {
        if (IsLoading && _isAttached)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }

    /// <summary>
    /// Stops all active wave and loading-slot transition clocks.
    /// </summary>
    private void StopAnimations()
    {
        if (_waveClock is not null)
        {
            _waveClock.Stop();
            _waveClock = null;
        }

        _waveActive = false;
        _waveProgress = 0.0;

        if (_loadingSlotClock is not null)
        {
            _loadingSlotClock.Stop();
            _loadingSlotClock = null;
        }
    }

    /// <summary>
    /// Measures label width using <see cref="NaiveTextDrawing.Measure"/> with a headless unit test fallback.
    /// </summary>
    /// <param name="text">
    /// Text string to measure.
    /// </param>
    /// <param name="fontSize">
    /// Font size in DIPs.
    /// </param>
    /// <param name="weight">
    /// Font weight.
    /// </param>
    /// <returns>
    /// Measured width in DIPs.
    /// </returns>
    private double MeasureLabelWidth(string text, double fontSize, FontWeight weight)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }

        try
        {
            Size size = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                text,
                double.PositiveInfinity,
                fontSize: fontSize,
                fontWeight: weight,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            return size.Width;
        }
        catch (InvalidOperationException)
        {
            return text.Length * fontSize * 0.6;
        }
    }

    /// <summary>
    /// Fills a full or selectively rounded button rectangle according to <paramref name="mask"/>.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="rect">
    /// Target rectangle.
    /// </param>
    /// <param name="radius">
    /// Corner radius for enabled corners.
    /// </param>
    /// <param name="fill">
    /// Fill color.
    /// </param>
    /// <param name="mask">
    /// Selective corner mask.
    /// </param>
    private static void FillShape(
        IGraphicsContext context,
        Rect rect,
        double radius,
        Color fill,
        ButtonCornerMask mask
    )
    {
        if (mask == ButtonCornerMask.All)
        {
            context.FillRoundedRectangle(rect, radius, radius, fill);
            return;
        }

        PathGeometry path = BuildSelectiveRoundedRect(rect, radius, mask);
        context.FillPath(path, fill);
    }

    /// <summary>
    /// Strokes a full or selectively rounded button outline according to <paramref name="mask"/>.
    /// </summary>
    /// <param name="context">
    /// Graphics context.
    /// </param>
    /// <param name="rect">
    /// Target rectangle.
    /// </param>
    /// <param name="radius">
    /// Corner radius for enabled corners.
    /// </param>
    /// <param name="pen">
    /// Stroke pen.
    /// </param>
    /// <param name="mask">
    /// Selective corner mask.
    /// </param>
    private static void DrawShapeOutline(
        IGraphicsContext context,
        Rect rect,
        double radius,
        Pen pen,
        ButtonCornerMask mask
    )
    {
        if (mask == ButtonCornerMask.All)
        {
            context.DrawRoundedRectangle(rect, radius, radius, pen);
            return;
        }

        PathGeometry path = BuildSelectiveRoundedRect(rect, radius, mask);
        context.DrawPath(path, pen);
    }

    /// <summary>
    /// Constructs a closed <see cref="PathGeometry"/> rounding only the corners specified by <paramref name="mask"/>.
    /// </summary>
    /// <param name="rect">
    /// Bounding rectangle.
    /// </param>
    /// <param name="radius">
    /// Corner radius for rounded corners.
    /// </param>
    /// <param name="mask">
    /// Corner bitmask.
    /// </param>
    /// <returns>
    /// Closed path geometry.
    /// </returns>
    private static PathGeometry BuildSelectiveRoundedRect(
        Rect rect,
        double radius,
        ButtonCornerMask mask
    )
    {
        double maxR = Math.Min(rect.Width, rect.Height) * 0.5;
        double tl = mask.HasFlag(ButtonCornerMask.TopLeft) ? Math.Min(radius, maxR) : 0.0;
        double tr = mask.HasFlag(ButtonCornerMask.TopRight) ? Math.Min(radius, maxR) : 0.0;
        double br = mask.HasFlag(ButtonCornerMask.BottomRight) ? Math.Min(radius, maxR) : 0.0;
        double bl = mask.HasFlag(ButtonCornerMask.BottomLeft) ? Math.Min(radius, maxR) : 0.0;

        double left = rect.X;
        double top = rect.Y;
        double right = rect.Right;
        double bottom = rect.Bottom;

        PathGeometry path = new();
        path.MoveTo(left + tl, top);
        path.LineTo(right - tr, top);
        if (tr > 0.0)
        {
            path.Arc(right - tr, top + tr, tr, tr, -Math.PI * 0.5, 0.0, counterClockwise: false);
        }

        path.LineTo(right, bottom - br);
        if (br > 0.0)
        {
            path.Arc(right - br, bottom - br, br, br, 0.0, Math.PI * 0.5, counterClockwise: false);
        }

        path.LineTo(left + bl, bottom);
        if (bl > 0.0)
        {
            path.Arc(
                left + bl,
                bottom - bl,
                bl,
                bl,
                Math.PI * 0.5,
                Math.PI,
                counterClockwise: false
            );
        }

        path.LineTo(left, top + tl);
        if (tl > 0.0)
        {
            path.Arc(left + tl, top + tl, tl, tl, Math.PI, Math.PI * 1.5, counterClockwise: false);
        }

        path.Close();
        return path;
    }

    /// <summary>
    /// Adjusts the lightness of <paramref name="color"/> by <paramref name="delta"/> (<c>-1..+1</c>) to synthesize hover and pressed shades.
    /// </summary>
    /// <param name="color">
    /// Base color.
    /// </param>
    /// <param name="delta">
    /// Positive values lighten toward white; negative values darken toward black.
    /// </param>
    /// <returns>
    /// Adjusted color preserving alpha.
    /// </returns>
    private static Color AdjustBrightness(Color color, double delta)
    {
        if (delta >= 0.0)
        {
            byte r = (byte)Math.Clamp(Math.Round(color.R + (255 - color.R) * delta), 0, 255);
            byte g = (byte)Math.Clamp(Math.Round(color.G + (255 - color.G) * delta), 0, 255);
            byte b = (byte)Math.Clamp(Math.Round(color.B + (255 - color.B) * delta), 0, 255);
            return Color.FromArgb(color.A, r, g, b);
        }

        double factor = 1.0 + delta;
        byte dr = (byte)Math.Clamp(Math.Round(color.R * factor), 0, 255);
        byte dg = (byte)Math.Clamp(Math.Round(color.G * factor), 0, 255);
        byte db = (byte)Math.Clamp(Math.Round(color.B * factor), 0, 255);
        return Color.FromArgb(color.A, dr, dg, db);
    }

    /// <summary>
    /// Selects readable white or dark foreground text based on the perceptual luminance of <paramref name="background"/>.
    /// </summary>
    /// <param name="background">
    /// Solid button background color.
    /// </param>
    /// <returns>
    /// Contrasting text color.
    /// </returns>
    private static Color ComputeContrastingText(Color background)
    {
        double luminance =
            (0.299 * background.R + 0.587 * background.G + 0.114 * background.B) / 255.0;
        return luminance > 0.65 ? Color.FromHex("#1F2225") : Color.FromHex("#FFFFFF");
    }

    /// <summary>
    /// Corner bitmask used internally by <see cref="NaiveButtonGroup"/> to flatten joined inner corners.
    /// </summary>
    [Flags]
    internal enum ButtonCornerMask
    {
        /// <summary>
        /// No rounded corners (middle button in a group).
        /// </summary>
        None = 0,

        /// <summary>
        /// Top-left corner rounded.
        /// </summary>
        TopLeft = 1,

        /// <summary>
        /// Top-right corner rounded.
        /// </summary>
        TopRight = 2,

        /// <summary>
        /// Bottom-right corner rounded.
        /// </summary>
        BottomRight = 4,

        /// <summary>
        /// Bottom-left corner rounded.
        /// </summary>
        BottomLeft = 8,

        /// <summary>
        /// Left-side corners rounded (first button in a horizontal group).
        /// </summary>
        Left = TopLeft | BottomLeft,

        /// <summary>
        /// Right-side corners rounded (last button in a horizontal group).
        /// </summary>
        Right = TopRight | BottomRight,

        /// <summary>
        /// Top-side corners rounded (first button in a vertical group).
        /// </summary>
        Top = TopLeft | TopRight,

        /// <summary>
        /// Bottom-side corners rounded (last button in a vertical group).
        /// </summary>
        Bottom = BottomLeft | BottomRight,

        /// <summary>
        /// All four corners rounded (standalone button).
        /// </summary>
        All = TopLeft | TopRight | BottomRight | BottomLeft,
    }
}
