using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI avatar control rendering initials, a vector icon, or a clipped image in rounded-square or circular form.
/// </summary>
/// <remarks>
/// Matches the Sketch <c>通用/头像</c> size scale (Small 28px, Medium 34px, Large 40px, or custom pixel diameter).
/// </remarks>
public class NaiveAvatar : Control
{
    /// <summary>
    /// Identifies the <see cref="AvatarSize"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSize> AvatarSizeProperty =
        MewProperty<NaiveSize>.Register<NaiveAvatar>(
            nameof(AvatarSize),
            NaiveSize.Medium,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CustomDiameter"/> property.
    /// </summary>
    public static readonly MewProperty<double?> CustomDiameterProperty =
        MewProperty<double?>.Register<NaiveAvatar>(
            nameof(CustomDiameter),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Shape"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveAvatarShape> ShapeProperty =
        MewProperty<NaiveAvatarShape>.Register<NaiveAvatar>(
            nameof(Shape),
            NaiveAvatarShape.Rounded,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string?> TextProperty =
        MewProperty<string?>.Register<NaiveAvatar>(
            nameof(Text),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Icon"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind> IconProperty =
        MewProperty<NaiveIconKind>.Register<NaiveAvatar>(
            nameof(Icon),
            NaiveIconKind.User,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ColorOverride"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> ColorOverrideProperty =
        MewProperty<Color?>.Register<NaiveAvatar>(
            nameof(ColorOverride),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ForegroundOverride"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> ForegroundOverrideProperty =
        MewProperty<Color?>.Register<NaiveAvatar>(
            nameof(ForegroundOverride),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAvatar"/> class.
    /// </summary>
    public NaiveAvatar()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        FontWeight = FontWeight.Medium;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveAvatar"/> class with display text initials.
    /// </summary>
    /// <param name="text">
    /// Initials or short label displayed inside the avatar.
    /// </param>
    public NaiveAvatar(string text)
        : this()
    {
        Text = text;
    }

    /// <summary>
    /// Gets or sets the preset NaiveUI size tier.
    /// </summary>
    public NaiveSize AvatarSize
    {
        get => GetValue(AvatarSizeProperty);
        set => SetValue(AvatarSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets an explicit diameter in DIPs overriding <see cref="AvatarSize"/>.
    /// </summary>
    public double? CustomDiameter
    {
        get => GetValue(CustomDiameterProperty);
        set => SetValue(CustomDiameterProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the avatar uses rounded square or full circular clipping.
    /// </summary>
    public NaiveAvatarShape Shape
    {
        get => GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    /// <summary>
    /// Gets or sets short text or initials rendered when no custom image is set.
    /// </summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets the fallback vector icon rendered when <see cref="Text"/> is empty.
    /// </summary>
    public NaiveIconKind Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit background fill color.
    /// </summary>
    public Color? ColorOverride
    {
        get => GetValue(ColorOverrideProperty);
        set => SetValue(ColorOverrideProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit text/icon foreground color.
    /// </summary>
    public Color? ForegroundOverride
    {
        get => GetValue(ForegroundOverrideProperty);
        set => SetValue(ForegroundOverrideProperty, value);
    }

    /// <summary>
    /// Configures <see cref="AvatarSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Preset NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAvatar"/> instance.
    /// </returns>
    public NaiveAvatar SetSize(NaiveSize size)
    {
        AvatarSize = size;
        CustomDiameter = null;
        return this;
    }

    /// <summary>
    /// Configures a custom square diameter fluently.
    /// </summary>
    /// <param name="diameter">
    /// Explicit diameter in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAvatar"/> instance.
    /// </returns>
    public NaiveAvatar SetDiameter(double diameter)
    {
        CustomDiameter = Math.Max(16.0, diameter);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Shape"/> as circular fluently.
    /// </summary>
    /// <param name="round">
    /// <c>true</c> for circular shape; <c>false</c> for rounded square.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAvatar"/> instance.
    /// </returns>
    public NaiveAvatar Round(bool round = true)
    {
        Shape = round ? NaiveAvatarShape.Circle : NaiveAvatarShape.Rounded;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ColorOverride"/> and optional <see cref="ForegroundOverride"/> fluently.
    /// </summary>
    /// <param name="background">
    /// Avatar background color.
    /// </param>
    /// <param name="foreground">
    /// Optional foreground color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAvatar"/> instance.
    /// </returns>
    public NaiveAvatar Colors(Color background, Color? foreground = null)
    {
        ColorOverride = background;
        if (foreground.HasValue)
        {
            ForegroundOverride = foreground;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="Icon"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Built-in icon kind.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveAvatar"/> instance.
    /// </returns>
    public NaiveAvatar SetIcon(NaiveIconKind icon)
    {
        Icon = icon;
        return this;
    }

    /// <summary>
    /// Resolves the effective square diameter in DIPs.
    /// </summary>
    /// <returns>
    /// Effective avatar side length.
    /// </returns>
    public double GetEffectiveDiameter() =>
        CustomDiameter ?? NaiveTheme.Metrics.GetAvatarDiameter(AvatarSize);

    /// <summary>
    /// Measures the avatar to its effective square diameter.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired square size.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double d = GetEffectiveDiameter();
        FontSize = Math.Max(11.0, Math.Round(d * 0.42));
        return new Size(d, d);
    }

    /// <summary>
    /// Renders the avatar background shape and centered initials or vector icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color bg = ColorOverride ?? palette.AvatarBackground;
        Color fg = ForegroundOverride ?? palette.AvatarForeground;

        double side = Math.Min(Bounds.Width, Bounds.Height);
        Rect rect = new(
            Bounds.X + (Bounds.Width - side) * 0.5,
            Bounds.Y + (Bounds.Height - side) * 0.5,
            side,
            side
        );
        double radius =
            Shape == NaiveAvatarShape.Circle ? side * 0.5 : NaiveTheme.Metrics.BorderRadius;

        context.FillRoundedRectangle(rect, radius, radius, bg);

        if (!string.IsNullOrWhiteSpace(Text))
        {
            DrawEngineText(
                context,
                Text.AsSpan(),
                rect,
                fg,
                TextAlignment.Center,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );
            return;
        }

        if (Icon != NaiveIconKind.None)
        {
            double iconSide = side * 0.56;
            Rect iconRect = new(
                rect.X + (side - iconSide) * 0.5,
                rect.Y + (side - iconSide) * 0.5,
                iconSide,
                iconSide
            );
            NaiveIcons.Draw(context, Icon, iconRect, fg);
        }
    }
}
