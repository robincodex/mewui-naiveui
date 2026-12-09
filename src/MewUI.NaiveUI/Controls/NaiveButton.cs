using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Enhanced NaiveUI button deriving from <see cref="Button"/> with full Sketch variant fidelity.
/// </summary>
/// <remarks>
/// Preserves all native <see cref="Button"/> click, command, keyboard, and focus behaviors while adding
/// NaiveUI dashed borders, soft secondary tints, leading vector icons, round/circle shapes, and loading indicators.
/// </remarks>
public class NaiveButton : Button
{
    /// <summary>
    /// Dash pattern used when <see cref="IsDashed"/> is enabled.
    /// </summary>
    private static readonly double[] DashedPattern = [4.0, 3.0];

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
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string> TextProperty =
        MewProperty<string>.Register<NaiveButton>(
            nameof(Text),
            string.Empty,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveButton"/> class.
    /// </summary>
    public NaiveButton()
    {
        Cursor = CursorType.Hand;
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
    /// Gets or sets a value indicating whether the button uses NaiveUI's soft-tinted secondary style.
    /// </summary>
    public bool IsSecondary
    {
        get => GetValue(IsSecondaryProperty);
        set => SetValue(IsSecondaryProperty, value);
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
    /// Gets or sets a value indicating whether a loading indicator is shown before the label.
    /// </summary>
    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional leading vector icon.
    /// </summary>
    public NaiveIconKind Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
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
    /// Leading vector icon kind.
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
    /// Synchronizes spin clock registration whenever <see cref="IsLoading"/> changes.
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
        }
    }

    /// <summary>
    /// Starts or stops spin clock subscription as the button attaches to or detaches from a visual tree.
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
    /// Releases spin clock subscription when the button is disposed.
    /// </summary>
    protected override void OnDispose()
    {
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Measures button dimensions according to <see cref="ButtonSize"/>, label text, icon, and shape flags.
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
        double height = metrics.GetControlHeight(ButtonSize);
        FontSize = metrics.GetFontSize(ButtonSize);

        bool hasIcon = IsLoading || Icon != NaiveIconKind.None;
        bool hasText = !string.IsNullOrEmpty(Text);
        if (IsCircle || (hasIcon && !hasText))
        {
            return new Size(height, height);
        }

        Thickness pad = metrics.GetButtonPadding(ButtonSize);
        double iconSize = Math.Max(12.0, FontSize);

        double contentWidth = 0;
        if (hasIcon)
        {
            contentWidth += iconSize;
        }

        if (hasText)
        {
            Size textSize = MeasureEngineText(
                Text.AsSpan(),
                double.PositiveInfinity,
                TextWrapping.NoWrap,
                transient: true
            );
            if (hasIcon)
            {
                contentWidth += 6.0;
            }

            contentWidth += textSize.Width;
        }

        double width = Math.Max(height, Math.Ceiling(contentWidth) + pad.Left + pad.Right);
        return new Size(width, height);
    }

    /// <summary>
    /// Renders the NaiveUI button surface, solid or dashed border, optional icon/loading arc, and label.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;

        // Resolve visual state colors according to NaiveUI button hierarchy.
        (Color fill, Color border, Color foreground) = ResolveStateColors(palette);

        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = IsCircle || IsRound ? rect.Height * 0.5 : metrics.BorderRadius;

        // Render background fill when non-transparent.
        if (fill.A > 0)
        {
            context.FillRoundedRectangle(rect, radius, radius, fill);
        }

        // Render either dashed or solid hairline border.
        if (border.A > 0 && !IsQuaternary)
        {
            if (IsDashed)
            {
                StrokeStyle dashedStyle = new()
                {
                    DashArray = DashedPattern,
                    LineCap = StrokeLineCap.Flat,
                };
                Rect strokeRect = new(
                    rect.X + 0.5,
                    rect.Y + 0.5,
                    Math.Max(0, rect.Width - 1.0),
                    Math.Max(0, rect.Height - 1.0)
                );
                context.DrawRoundedRectangle(
                    strokeRect,
                    radius,
                    radius,
                    new Pen(border, metrics.BorderThickness, dashedStyle)
                );
            }
            else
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
        }

        // Render centered icon + text layout inside the button bounds.
        RenderIconAndLabel(context, rect, foreground);
    }

    /// <summary>
    /// Resolves background, border, and foreground colors for the current hover/pressed/disabled state.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <returns>
    /// Color tuple for fill, border, and foreground.
    /// </returns>
    private (Color Fill, Color Border, Color Foreground) ResolveStateColors(NaivePalette palette)
    {
        bool enabled = IsEffectivelyEnabled && !IsLoading;
        bool hot = enabled && IsMouseOver;
        bool pressed = enabled && IsPressed;

        Color baseAccent = ButtonType is NaiveButtonType.Default or NaiveButtonType.Tertiary
            ? palette.Text2
            : palette.GetButtonColor(ButtonType);
        Color hoverAccent = palette.GetButtonHoverColor(ButtonType);
        Color pressedAccent = palette.GetButtonPressedColor(ButtonType);

        if (IsQuaternary)
        {
            Color bg =
                pressed ? palette.SelectedBackground
                : hot ? palette.HoverBackground
                : Color.Transparent;
            Color fg = !enabled ? palette.TextDisabled : baseAccent;
            return (bg, Color.Transparent, fg);
        }

        if (IsSecondary)
        {
            Color tintSource = ButtonType is NaiveButtonType.Default or NaiveButtonType.Tertiary
                ? palette.Text2
                : baseAccent;
            byte alpha =
                pressed ? (byte)56
                : hot ? (byte)42
                : (byte)28;
            Color bg = tintSource.WithAlpha(enabled ? alpha : (byte)16);
            Color fg = !enabled ? palette.TextDisabled : tintSource;
            return (bg, Color.Transparent, fg);
        }

        if (IsDashed || IsGhost || ButtonType == NaiveButtonType.Default)
        {
            Color borderColor = ButtonType == NaiveButtonType.Default ? palette.Border : baseAccent;
            Color fgColor = ButtonType == NaiveButtonType.Default ? palette.Text2 : baseAccent;

            if (!enabled)
            {
                return (Color.Transparent, palette.Divider, palette.TextDisabled);
            }

            if (pressed)
            {
                return (pressedAccent.WithAlpha(20), pressedAccent, pressedAccent);
            }

            if (hot)
            {
                return (hoverAccent.WithAlpha(12), hoverAccent, hoverAccent);
            }

            return (Color.Transparent, borderColor, fgColor);
        }

        if (ButtonType == NaiveButtonType.Tertiary)
        {
            if (!enabled)
            {
                return (Color.Transparent, palette.Divider, palette.TextDisabled);
            }

            return pressed ? (palette.SelectedBackground, palette.Border, palette.Text1)
                : hot ? (palette.HoverBackground, palette.Border, palette.Text2)
                : (Color.Transparent, palette.Border, palette.Text3);
        }

        // Solid semantic button (Primary, Info, Success, Warning, Error).
        Color solidFill =
            pressed ? pressedAccent
            : hot ? hoverAccent
            : baseAccent;
        Color solidText = palette.GetButtonForeground(ButtonType);
        if (!enabled)
        {
            solidFill = baseAccent.WithAlpha(128);
            solidText = solidText.WithAlpha(178);
        }

        return (solidFill, solidFill, solidText);
    }

    /// <summary>
    /// Draws the optional leading icon/loading glyph and centered label text.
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
        NaiveIconKind activeIcon = IsLoading ? NaiveIconKind.Loading : Icon;
        bool hasIcon = activeIcon != NaiveIconKind.None;
        bool hasText = !string.IsNullOrEmpty(Text);
        double iconSize = Math.Max(12.0, FontSize);

        if (hasIcon && !hasText)
        {
            Rect iconRect = new(
                rect.X + (rect.Width - iconSize) * 0.5,
                rect.Y + (rect.Height - iconSize) * 0.5,
                iconSize,
                iconSize
            );
            if (IsLoading)
            {
                NaiveSpinClock.DrawNaiveSpinner(context, iconRect, foreground);
            }
            else
            {
                NaiveIcons.Draw(context, activeIcon, iconRect, foreground);
            }

            return;
        }

        if (!hasIcon && hasText)
        {
            DrawEngineText(
                context,
                Text.AsSpan(),
                rect,
                foreground,
                TextAlignment.Center,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );
            return;
        }

        if (hasIcon && hasText)
        {
            Size textSize = MeasureEngineText(
                Text.AsSpan(),
                double.PositiveInfinity,
                TextWrapping.NoWrap,
                transient: true
            );
            const double gap = 6.0;
            double totalWidth = iconSize + gap + textSize.Width;
            double startX = rect.X + (rect.Width - totalWidth) * 0.5;

            Rect iconRect = new(
                startX,
                rect.Y + (rect.Height - iconSize) * 0.5,
                iconSize,
                iconSize
            );
            if (IsLoading)
            {
                NaiveSpinClock.DrawNaiveSpinner(context, iconRect, foreground);
            }
            else
            {
                NaiveIcons.Draw(context, activeIcon, iconRect, foreground);
            }

            Rect textRect = new(startX + iconSize + gap, rect.Y, textSize.Width + 2.0, rect.Height);
            DrawEngineText(
                context,
                Text.AsSpan(),
                textRect,
                foreground,
                TextAlignment.Left,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Registers or unregisters this button with <see cref="NaiveSpinClock"/> based on <see cref="IsLoading"/>.
    /// </summary>
    private void UpdateSpinSubscription()
    {
        if (IsLoading)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }
}
