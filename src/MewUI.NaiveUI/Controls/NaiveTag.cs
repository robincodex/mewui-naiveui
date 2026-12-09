using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Custom background, text, and border color overrides for <see cref="NaiveTag"/>, mirroring NaiveUI's
/// <c>:color="{ color, textColor, borderColor }"</c> object.
/// </summary>
/// <param name="Background">
/// Optional fill color override; falls back to the resolved semantic status background when <c>null</c>.
/// </param>
/// <param name="Text">
/// Optional foreground text and icon color override; falls back to the resolved status foreground when <c>null</c>.
/// </param>
/// <param name="Border">
/// Optional 1px border color override; falls back to the resolved status border when <c>null</c>.
/// </param>
public readonly record struct NaiveTagColor(
    Color? Background = null,
    Color? Text = null,
    Color? Border = null
);

/// <summary>
/// Lightweight leading avatar badge rendered nested inside the left edge of a <see cref="NaiveTag"/>,
/// mirroring NaiveUI's <c>#avatar</c> tag slot.
/// </summary>
/// <param name="Text">
/// Optional short initials displayed centered inside the circular avatar (used when provided).
/// </param>
/// <param name="Icon">
/// Optional vector icon displayed inside the circular avatar when <paramref name="Text"/> is empty.
/// </param>
/// <param name="Background">
/// Optional circular fill color override; defaults to the tag's accent color.
/// </param>
/// <param name="Foreground">
/// Optional foreground color override for initials or icon; defaults to high-contrast white.
/// </param>
public readonly record struct NaiveTagAvatar(
    string? Text = null,
    NaiveIconKind? Icon = null,
    Color? Background = null,
    Color? Foreground = null
);

/// <summary>
/// NaiveUI tag component matching <c>n-tag</c> with semantic/primary statuses, custom colors, leading icons and
/// embedded avatars, sizes, pill rounding, borderless/strong modes, disabled styling, closable dismissal with
/// <c>trigger-click-on-close</c>, and VSync-animated checkable selection.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>通用/标签</c> and NaiveUI web <c>n-tag</c>: 22/28/34px heights, 2px default corner radius
/// or pill endcaps, pastel Light Mode fills with translucent borders, Dark Mode tinted surfaces, stateless
/// <see cref="NaiveTextDrawing"/> shaping (zero layout invalidation during render), and smooth VSync checkable color
/// transitions.
/// </remarks>
public class NaiveTag : Control
{
    /// <summary>
    /// NaiveUI standard transition curve matching CSS <c>cubic-bezier(0.4, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Cached hit rectangle for the close button in local control coordinates.
    /// </summary>
    private Rect _closeHitRect;

    /// <summary>
    /// Tracks whether the pointer currently hovers over the close icon.
    /// </summary>
    private bool _isCloseHovered;

    /// <summary>
    /// Tracks whether the primary mouse button is currently pressed on the close icon.
    /// </summary>
    private bool _isClosePressed;

    /// <summary>
    /// Tracks whether the primary mouse button is currently pressed on the tag body.
    /// </summary>
    private bool _isPressed;

    /// <summary>
    /// Tracks whether this tag is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Current animated checked color cross-fade progress in <c>[0, 1]</c> for checkable tags.
    /// </summary>
    private double _checkedProgress;

    /// <summary>
    /// Active VSync animation clock driving smooth checkable background and foreground transitions.
    /// </summary>
    private AnimationClock? _checkClock;

    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string> TextProperty =
        MewProperty<string>.Register<NaiveTag>(
            nameof(Text),
            string.Empty,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Status"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveStatus> StatusProperty =
        MewProperty<NaiveStatus>.Register<NaiveTag>(
            nameof(Status),
            NaiveStatus.Default,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="TagSize"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSize> TagSizeProperty =
        MewProperty<NaiveSize>.Register<NaiveTag>(
            nameof(TagSize),
            NaiveSize.Medium,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsRound"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsRoundProperty = MewProperty<bool>.Register<NaiveTag>(
        nameof(IsRound),
        false,
        MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
    );

    /// <summary>
    /// Identifies the <see cref="IsBordered"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsBorderedProperty =
        MewProperty<bool>.Register<NaiveTag>(
            nameof(IsBordered),
            true,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsStrong"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsStrongProperty =
        MewProperty<bool>.Register<NaiveTag>(
            nameof(IsStrong),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsClosable"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsClosableProperty =
        MewProperty<bool>.Register<NaiveTag>(
            nameof(IsClosable),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="TriggerClickOnClose"/> property.
    /// </summary>
    public static readonly MewProperty<bool> TriggerClickOnCloseProperty =
        MewProperty<bool>.Register<NaiveTag>(
            nameof(TriggerClickOnClose),
            false,
            MewPropertyOptions.None
        );

    /// <summary>
    /// Identifies the <see cref="IsCheckable"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsCheckableProperty =
        MewProperty<bool>.Register<NaiveTag>(
            nameof(IsCheckable),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsChecked"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsCheckedProperty =
        MewProperty<bool>.Register<NaiveTag>(
            nameof(IsChecked),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CustomColor"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveTagColor?> CustomColorProperty =
        MewProperty<NaiveTagColor?>.Register<NaiveTag>(
            nameof(CustomColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Icon"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind?> IconProperty =
        MewProperty<NaiveIconKind?>.Register<NaiveTag>(
            nameof(Icon),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Avatar"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveTagAvatar?> AvatarProperty =
        MewProperty<NaiveTagAvatar?>.Register<NaiveTag>(
            nameof(Avatar),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Occurs when the user clicks the tag's close button while enabled.
    /// </summary>
    public event Action? Closed;

    /// <summary>
    /// Occurs when <see cref="IsChecked"/> changes on an enabled checkable tag.
    /// </summary>
    public event Action<bool>? CheckedChanged;

    /// <summary>
    /// Occurs when the user clicks the tag body (and also when clicking the close button if
    /// <see cref="TriggerClickOnClose"/> is <c>true</c>).
    /// </summary>
    public event Action? Clicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTag"/> class.
    /// </summary>
    public NaiveTag()
    {
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Left;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveTag"/> class with label text and optional semantic status.
    /// </summary>
    /// <param name="text">
    /// Tag text.
    /// </param>
    /// <param name="status">
    /// Semantic color status.
    /// </param>
    public NaiveTag(string text, NaiveStatus status = NaiveStatus.Default)
        : this()
    {
        Text = text;
        Status = status;
    }

    /// <summary>
    /// Gets or sets the tag text.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>
    /// Gets or sets the semantic status color of the tag (<c>Default</c>, <c>Primary</c>, <c>Info</c>,
    /// <c>Success</c>, <c>Warning</c>, or <c>Error</c>).
    /// </summary>
    public NaiveStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier of the tag.
    /// </summary>
    public NaiveSize TagSize
    {
        get => GetValue(TagSizeProperty);
        set => SetValue(TagSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the tag uses pill rounding.
    /// </summary>
    public bool IsRound
    {
        get => GetValue(IsRoundProperty);
        set => SetValue(IsRoundProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a 1px border is drawn around the tag.
    /// </summary>
    public bool IsBordered
    {
        get => GetValue(IsBorderedProperty);
        set => SetValue(IsBorderedProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the tag renders with semi-bold text emphasis.
    /// </summary>
    public bool IsStrong
    {
        get => GetValue(IsStrongProperty);
        set => SetValue(IsStrongProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the tag displays a clickable close button.
    /// </summary>
    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether clicking the close icon also raises <see cref="Clicked"/>.
    /// </summary>
    public bool TriggerClickOnClose
    {
        get => GetValue(TriggerClickOnCloseProperty);
        set => SetValue(TriggerClickOnCloseProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether clicking the tag toggles <see cref="IsChecked"/>.
    /// </summary>
    public bool IsCheckable
    {
        get => GetValue(IsCheckableProperty);
        set
        {
            SetValue(IsCheckableProperty, value);
            UpdateCursor();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether this checkable tag is currently selected.
    /// </summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set
        {
            bool previous = GetValue(IsCheckedProperty);
            SetValue(IsCheckedProperty, value);
            if (previous != value || _checkClock is null)
            {
                AnimateChecked(value ? 1.0 : 0.0);
            }
        }
    }

    /// <summary>
    /// Gets or sets custom background, text, and border color overrides for the tag.
    /// </summary>
    public NaiveTagColor? CustomColor
    {
        get => GetValue(CustomColorProperty);
        set => SetValue(CustomColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional leading vector icon displayed to the left of the tag text.
    /// </summary>
    public NaiveIconKind? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional leading circular avatar nested inside the left edge of the tag.
    /// </summary>
    public NaiveTagAvatar? Avatar
    {
        get => GetValue(AvatarProperty);
        set => SetValue(AvatarProperty, value);
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target semantic status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TagSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetSize(NaiveSize size)
    {
        TagSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRound"/> fluently.
    /// </summary>
    /// <param name="round">
    /// Whether to use pill corners.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag Round(bool round = true)
    {
        IsRound = round;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClosable"/> fluently.
    /// </summary>
    /// <param name="closable">
    /// Whether to display a close icon.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag Closable(bool closable = true)
    {
        IsClosable = closable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TriggerClickOnClose"/> fluently.
    /// </summary>
    /// <param name="trigger">
    /// Whether clicking the close icon also raises <see cref="Clicked"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag WithTriggerClickOnClose(bool trigger = true)
    {
        TriggerClickOnClose = trigger;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsCheckable"/> and initial <see cref="IsChecked"/> state fluently.
    /// </summary>
    /// <param name="isChecked">
    /// Initial checked state.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag Checkable(bool isChecked = false)
    {
        IsCheckable = true;
        IsChecked = isChecked;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsBordered"/> fluently.
    /// </summary>
    /// <param name="bordered">
    /// Whether to draw the tag border.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag Bordered(bool bordered)
    {
        IsBordered = bordered;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsStrong"/> fluently.
    /// </summary>
    /// <param name="strong">
    /// Whether to render semi-bold text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag Strong(bool strong = true)
    {
        IsStrong = strong;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CustomColor"/> fluently using a <see cref="NaiveTagColor"/> descriptor.
    /// </summary>
    /// <param name="color">
    /// Custom tag color set.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetColor(NaiveTagColor color)
    {
        CustomColor = color;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CustomColor"/> fluently with individual background, text, and border color overrides.
    /// </summary>
    /// <param name="background">
    /// Optional fill color override.
    /// </param>
    /// <param name="text">
    /// Optional text and icon color override.
    /// </param>
    /// <param name="border">
    /// Optional border color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetColor(Color? background = null, Color? text = null, Color? border = null)
    {
        CustomColor = new NaiveTagColor(background, text, border);
        return this;
    }

    /// <summary>
    /// Configures a leading vector <see cref="Icon"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Vector icon kind displayed on the left of the text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetIcon(NaiveIconKind? icon)
    {
        Icon = icon;
        return this;
    }

    /// <summary>
    /// Configures a leading circular <see cref="Avatar"/> fluently.
    /// </summary>
    /// <param name="avatar">
    /// Leading avatar descriptor, or <c>null</c> to remove it.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetAvatar(NaiveTagAvatar? avatar)
    {
        Avatar = avatar;
        return this;
    }

    /// <summary>
    /// Configures a leading circular text-initials <see cref="Avatar"/> fluently.
    /// </summary>
    /// <param name="initials">
    /// Short initials displayed inside the avatar circle.
    /// </param>
    /// <param name="background">
    /// Optional circular fill color override.
    /// </param>
    /// <param name="foreground">
    /// Optional initials foreground color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetAvatar(string initials, Color? background = null, Color? foreground = null)
    {
        Avatar = new NaiveTagAvatar(initials, null, background, foreground);
        return this;
    }

    /// <summary>
    /// Configures a leading circular vector-icon <see cref="Avatar"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Vector icon rendered inside the avatar circle.
    /// </param>
    /// <param name="background">
    /// Optional circular fill color override.
    /// </param>
    /// <param name="foreground">
    /// Optional icon foreground color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag SetAvatar(
        NaiveIconKind icon,
        Color? background = null,
        Color? foreground = null
    )
    {
        Avatar = new NaiveTagAvatar(null, icon, background, foreground);
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable the tag; <c>false</c> to enable it.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveTag"/> instance.
    /// </returns>
    public NaiveTag Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        UpdateCursor();
        return this;
    }

    /// <summary>
    /// Tracks visual tree attachment and stops checkable animations when detached.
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
            StopCheckAnimation();
            _checkedProgress = IsChecked ? 1.0 : 0.0;
        }
    }

    /// <summary>
    /// Stops any active checkable transition clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        StopCheckAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Measures the tag width and height based on size tier, optional leading avatar/icon, text width, and close icon.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired tag dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double height = metrics.GetTagHeight(TagSize);
        double fontSize = GetFontSize();
        FontWeight fontWeight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal;

        (double padLeft, double padRight) = GetHorizontalPaddings(height);
        double leadingExtra = GetLeadingSlotWidth(height);
        double closeExtra = GetCloseSlotWidth();

        Size textSize = MeasureTagText(Text, fontSize, fontWeight);

        // Add 4 DIPs horizontal breathing room so high-DPI Direct2D pixel snapping never clips or spuriously ellipses trailing glyphs.
        double textWidth = string.IsNullOrEmpty(Text) ? 0.0 : Math.Ceiling(textSize.Width) + 4.0;
        double naturalWidth = padLeft + leadingExtra + textWidth + closeExtra + padRight;
        double desiredWidth = Math.Max(height, naturalWidth);

        if (!double.IsInfinity(availableSize.Width) && availableSize.Width > 0.0)
        {
            desiredWidth = Math.Min(desiredWidth, availableSize.Width);
        }

        return new Size(desiredWidth, height);
    }

    /// <summary>
    /// Renders the tag surface, border, optional avatar or leading icon, label text, and optional close button.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Rect rect = GetSnappedBorderBounds(Bounds);
        bool enabled = IsEffectivelyEnabled;

        // Phase 1: Resolve surface, border, and foreground colors for checkable, custom-color, or semantic states.
        (Color bg, Color border, Color fg) = ResolveTagVisualColors(palette, enabled);

        if (!enabled)
        {
            bg = ScaleAlpha(bg, 0.5);
            border = ScaleAlpha(border, 0.5);
            fg = ScaleAlpha(fg, 0.5);
        }

        double radius = IsRound ? rect.Height * 0.5 : metrics.TagBorderRadius;

        if (bg.A > 0)
        {
            context.FillRoundedRectangle(rect, radius, radius, bg);
        }

        if (border.A > 0)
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

        // Phase 2: Compute horizontal slots for leading avatar/icon, text label, and trailing close icon.
        double fontSize = GetFontSize();
        FontWeight fontWeight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal;
        (double padLeft, double padRight) = GetHorizontalPaddings(rect.Height);
        double cursorX = rect.X + padLeft;

        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle baseStyle = GetBaseTextStyle();

        if (Avatar.HasValue)
        {
            NaiveTagAvatar avatar = Avatar.Value;
            double diameter = Math.Max(14.0, rect.Height - 4.0);
            double avatarY = rect.Y + (rect.Height - diameter) * 0.5;
            Rect avatarRect = new(cursorX, avatarY, diameter, diameter);
            double avatarRadius = diameter * 0.5;

            Color avatarBg = avatar.Background
                ?? (
                    Status == NaiveStatus.Default
                        ? palette.Primary
                        : palette.GetSemanticColor(Status)
                );
            Color avatarFg = avatar.Foreground ?? ResolveContrastingForeground(avatarBg);
            if (!enabled)
            {
                avatarBg = ScaleAlpha(avatarBg, 0.5);
                avatarFg = ScaleAlpha(avatarFg, 0.5);
            }

            context.FillRoundedRectangle(avatarRect, avatarRadius, avatarRadius, avatarBg);

            if (!string.IsNullOrWhiteSpace(avatar.Text))
            {
                double scaleFactor = avatar.Text.Length > 1 ? 0.38 : 0.48;
                double initialsSize = Math.Max(8.5, Math.Round(diameter * scaleFactor));
                NaiveTextDrawing.Draw(
                    context,
                    factory,
                    dpi,
                    in baseStyle,
                    avatar.Text,
                    avatarRect,
                    avatarFg,
                    fontSize: initialsSize,
                    fontWeight: FontWeight.SemiBold,
                    horizontalAlignment: TextAlignment.Center,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
            else if (avatar.Icon.HasValue)
            {
                double glyphSize = Math.Max(10.0, Math.Round(diameter * 0.58));
                Rect glyphRect = new(
                    avatarRect.X + (diameter - glyphSize) * 0.5,
                    avatarRect.Y + (diameter - glyphSize) * 0.5,
                    glyphSize,
                    glyphSize
                );
                NaiveIcons.Draw(context, avatar.Icon.Value, glyphRect, avatarFg);
            }

            cursorX += diameter + GetLeadingGap();
        }
        else if (Icon.HasValue)
        {
            double iconSize = GetLeadingIconSize();
            double iconY = rect.Y + (rect.Height - iconSize) * 0.5;
            Rect iconRect = new(cursorX, iconY, iconSize, iconSize);
            NaiveIcons.Draw(context, Icon.Value, iconRect, fg);
            cursorX += iconSize + GetLeadingGap();
        }

        // Phase 3: Render tag text with automatic ellipsis trimming if constrained by MaxWidth.
        double closeReserve = GetCloseSlotWidth();
        double textRight = rect.Right - padRight - closeReserve;
        double textWidth = Math.Max(0.0, textRight - cursorX);
        Rect textRect = new(cursorX, rect.Y, textWidth, rect.Height);

        bool hasSideDecorations = Avatar.HasValue || Icon.HasValue || IsClosable;
        if (!string.IsNullOrEmpty(Text) && textRect.Width > 0.0)
        {
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in baseStyle,
                Text,
                textRect,
                fg,
                fontSize: fontSize,
                fontWeight: fontWeight,
                horizontalAlignment: hasSideDecorations ? TextAlignment.Left : TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }

        // Phase 4: Render close button with hover/pressed circular pill feedback and cache its hit rect.
        if (IsClosable)
        {
            double closeIconSize = GetCloseIconSize();
            double closePillSize = closeIconSize + 4.0;
            double closePillX = rect.Right - padRight - closePillSize;
            double closePillY = rect.Y + (rect.Height - closePillSize) * 0.5;
            Rect pillRect = new(closePillX, closePillY, closePillSize, closePillSize);
            Rect iconRect = new(closePillX + 2.0, closePillY + 2.0, closeIconSize, closeIconSize);

            // Cache local hit rect slightly expanded for comfortable pointer clicking.
            _closeHitRect = new Rect(
                closePillX - Bounds.X - 2.0,
                closePillY - Bounds.Y - 2.0,
                closePillSize + 4.0,
                closePillSize + 4.0
            );

            if (enabled && (_isCloseHovered || _isClosePressed))
            {
                double hoverRadius = IsRound ? closePillSize * 0.5 : 2.0;
                byte hoverAlpha = _isClosePressed ? (byte)64 : (byte)38;
                context.FillRoundedRectangle(
                    pillRect,
                    hoverRadius,
                    hoverRadius,
                    fg.WithAlpha(hoverAlpha)
                );
            }

            Color closeColor = enabled ? fg.WithAlpha(212) : fg;
            NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, closeColor);
        }
        else
        {
            _closeHitRect = default;
        }
    }

    /// <summary>
    /// Updates close-button hover feedback and pointer cursor as the pointer moves across the tag.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsClosable || !IsEffectivelyEnabled)
        {
            return;
        }

        Point pos = e.GetPosition(this);
        bool hovered = _closeHitRect.Contains(pos);
        if (hovered != _isCloseHovered)
        {
            _isCloseHovered = hovered;
            UpdateCursor();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Updates hover visual state when the pointer enters an enabled checkable tag.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        UpdateCursor();
        if (IsCheckable && IsEffectivelyEnabled)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover and pressed feedback when the pointer leaves the tag.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        bool changed = _isCloseHovered || _isClosePressed || _isPressed || IsCheckable;
        _isCloseHovered = false;
        _isClosePressed = false;
        _isPressed = false;
        UpdateCursor();
        if (changed)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles clicks on the close button, toggles <see cref="IsChecked"/> on checkable tags,
    /// and raises <see cref="Clicked"/> according to <see cref="TriggerClickOnClose"/>.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!IsEffectivelyEnabled || e.Button != MouseButton.Left)
        {
            return;
        }

        Point pos = e.GetPosition(this);
        if (IsClosable && _closeHitRect.Contains(pos))
        {
            _isClosePressed = true;
            e.Handled = true;
            InvalidateVisual();
            Closed?.Invoke();

            if (TriggerClickOnClose)
            {
                Clicked?.Invoke();
            }

            return;
        }

        _isPressed = true;
        if (IsCheckable)
        {
            e.Handled = true;
            IsChecked = !IsChecked;
            CheckedChanged?.Invoke(IsChecked);
            Clicked?.Invoke();
            InvalidateVisual();
            return;
        }

        if (Clicked is not null)
        {
            e.Handled = true;
            Clicked.Invoke();
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Clears active pressed feedback on mouse button release.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isPressed || _isClosePressed)
        {
            _isPressed = false;
            _isClosePressed = false;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Resolves the tag's background, border, and foreground colors for the current state and theme.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI color palette.
    /// </param>
    /// <param name="enabled">
    /// Whether the tag is effectively enabled.
    /// </param>
    /// <returns>
    /// Resolved tuple of background, border, and foreground colors.
    /// </returns>
    private (Color Background, Color Border, Color Foreground) ResolveTagVisualColors(
        NaivePalette palette,
        bool enabled
    )
    {
        if (IsCheckable)
        {
            Color pressedNeutralBg = palette.IsDark
                ? Color.FromArgb(36, 255, 255, 255)
                : Color.FromHex("#E6E6EA");
            Color uncheckedBg =
                enabled && _isPressed ? pressedNeutralBg
                : enabled && IsMouseOver ? palette.HoverBackground
                : Color.Transparent;
            Color checkedBg =
                enabled && _isPressed ? palette.PrimaryPressed
                : enabled && IsMouseOver ? palette.PrimaryHover
                : palette.Primary;

            double t = Math.Clamp(_checkedProgress, 0.0, 1.0);
            Color bg = uncheckedBg.Lerp(checkedBg, t);
            Color fg = palette.Text2.Lerp(palette.PrimaryText, t);
            return (bg, Color.Transparent, fg);
        }

        NaiveTagColorSet baseColors = palette.GetTagColors(Status);
        Color resolvedBg = CustomColor?.Background ?? baseColors.Background;
        Color resolvedFg = CustomColor?.Text ?? baseColors.Foreground;
        Color resolvedBorder = IsBordered
            ? (CustomColor?.Border ?? baseColors.Border)
            : Color.Transparent;

        return (resolvedBg, resolvedBorder, resolvedFg);
    }

    /// <summary>
    /// Animates <see cref="_checkedProgress"/> smoothly toward <paramref name="target"/> using NaiveUI's standard curve.
    /// </summary>
    /// <param name="target">
    /// Target checked progress (<c>1.0</c> checked, <c>0.0</c> unchecked).
    /// </param>
    private void AnimateChecked(double target)
    {
        StopCheckAnimation();
        if (!Application.IsRunning || !_isAttached || !IsCheckable)
        {
            _checkedProgress = target;
            InvalidateVisual();
            return;
        }

        double start = _checkedProgress;
        if (Math.Abs(target - start) < 0.001)
        {
            _checkedProgress = target;
            InvalidateVisual();
            return;
        }

        AnimationClock clock = new(TimeSpan.FromMilliseconds(180), StandardEasing)
        {
            TickCallback = p =>
            {
                _checkedProgress = start + (target - start) * Math.Clamp(p, 0.0, 1.0);
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _checkedProgress = target;
                _checkClock = null;
                InvalidateVisual();
            },
        };
        _checkClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops and clears the active checkable transition clock if running.
    /// </summary>
    private void StopCheckAnimation()
    {
        if (_checkClock is not null)
        {
            _checkClock.Stop();
            _checkClock = null;
        }
    }

    /// <summary>
    /// Updates the pointer cursor based on enabled, checkable, and close-button hover states.
    /// </summary>
    private void UpdateCursor()
    {
        if (!IsEffectivelyEnabled)
        {
            Cursor = null;
            return;
        }

        Cursor = IsCheckable || _isCloseHovered ? CursorType.Hand : null;
    }

    /// <summary>
    /// Measures <paramref name="text"/> via <see cref="NaiveTextDrawing"/> with an estimation fallback for headless tests.
    /// </summary>
    /// <param name="text">
    /// Text string to measure.
    /// </param>
    /// <param name="fontSize">
    /// Explicit font size in DIPs.
    /// </param>
    /// <param name="fontWeight">
    /// Explicit font weight.
    /// </param>
    /// <returns>
    /// Measured text dimensions in DIPs.
    /// </returns>
    private Size MeasureTagText(string text, double fontSize, FontWeight fontWeight)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Size.Empty;
        }

        try
        {
            IGraphicsFactory factory = GetGraphicsFactory();
            uint dpi = GetDpi();
            TextRunStyle baseStyle = GetBaseTextStyle();
            return NaiveTextDrawing.Measure(
                factory,
                dpi,
                in baseStyle,
                text,
                fontSize: fontSize,
                fontWeight: fontWeight
            );
        }
        catch (InvalidOperationException)
        {
            return new Size(text.Length * fontSize * 0.65, fontSize * 1.25);
        }
    }

    /// <summary>
    /// Constructs a baseline <see cref="TextRunStyle"/> from the tag's current typography properties.
    /// </summary>
    /// <returns>
    /// Baseline immutable <see cref="TextRunStyle"/>.
    /// </returns>
    private TextRunStyle GetBaseTextStyle() =>
        new()
        {
            FontFamily = FontFamily,
            FontSize = GetFontSize(),
            Weight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal,
        };

    /// <summary>
    /// Resolves NaiveUI's font size for the current <see cref="TagSize"/> tier.
    /// </summary>
    /// <returns>
    /// Font size in DIPs.
    /// </returns>
    private double GetFontSize() => TagSize is NaiveSize.Tiny or NaiveSize.Small ? 12.0 : 14.0;

    /// <summary>
    /// Computes asymmetric left and right horizontal padding taking pill rounding and leading avatars into account.
    /// </summary>
    /// <param name="height">
    /// Tag height in DIPs.
    /// </param>
    /// <returns>
    /// Tuple of left and right horizontal paddings in DIPs.
    /// </returns>
    private (double Left, double Right) GetHorizontalPaddings(double height)
    {
        double basePad = TagSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 7.0,
            NaiveSize.Large => 10.0,
            _ => 8.0,
        };

        double roundExtra = IsRound ? Math.Round(height * 0.14) : 0.0;
        double padRight = basePad + roundExtra;
        double padLeft = Avatar.HasValue ? (IsRound ? 2.0 : 3.0) : (basePad + roundExtra);
        return (padLeft, padRight);
    }

    /// <summary>
    /// Computes total horizontal width reserved for the optional leading avatar or vector icon plus gap.
    /// </summary>
    /// <param name="height">
    /// Tag height in DIPs.
    /// </param>
    /// <returns>
    /// Reserved leading width in DIPs.
    /// </returns>
    private double GetLeadingSlotWidth(double height)
    {
        if (Avatar.HasValue)
        {
            return Math.Max(14.0, height - 4.0) + GetLeadingGap();
        }

        if (Icon.HasValue)
        {
            return GetLeadingIconSize() + GetLeadingGap();
        }

        return 0.0;
    }

    /// <summary>
    /// Computes spacing between a leading avatar or icon and the tag label.
    /// </summary>
    /// <returns>
    /// Gap width in DIPs.
    /// </returns>
    private double GetLeadingGap() => Avatar.HasValue ? 6.0 : 5.0;

    /// <summary>
    /// Resolves the vector icon size matching the current <see cref="TagSize"/> tier.
    /// </summary>
    /// <remarks>
    /// Accounts for the 24x24 icon viewBox inset (20/24 visual glyph ratio) so leading icons visually match
    /// NaiveUI <c>n-tag</c> typography proportions.
    /// </remarks>
    /// <returns>
    /// Leading icon size in DIPs.
    /// </returns>
    private double GetLeadingIconSize() =>
        TagSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 15.0,
            NaiveSize.Large => 20.0,
            _ => 18.0,
        };

    /// <summary>
    /// Resolves the close icon glyph size matching the current <see cref="TagSize"/> tier.
    /// </summary>
    /// <returns>
    /// Close icon glyph size in DIPs.
    /// </returns>
    private double GetCloseIconSize() =>
        TagSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 12.0,
            NaiveSize.Large => 15.0,
            _ => 13.0,
        };

    /// <summary>
    /// Computes total horizontal width reserved for the trailing close button and its leading gap.
    /// </summary>
    /// <returns>
    /// Reserved trailing width in DIPs, or <c>0</c> when <see cref="IsClosable"/> is <c>false</c>.
    /// </returns>
    private double GetCloseSlotWidth() => IsClosable ? GetCloseIconSize() + 8.0 : 0.0;

    /// <summary>
    /// Multiplies the alpha channel of <paramref name="color"/> by <paramref name="factor"/>.
    /// </summary>
    /// <param name="color">
    /// Source color.
    /// </param>
    /// <param name="factor">
    /// Alpha scale multiplier in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Color with scaled alpha channel.
    /// </returns>
    private static Color ScaleAlpha(Color color, double factor)
    {
        if (color.A == 0)
        {
            return color;
        }

        byte scaled = (byte)Math.Clamp(Math.Round(color.A * factor), 0, 255);
        return color.WithAlpha(scaled);
    }

    /// <summary>
    /// Resolves a high-contrast dark or white foreground color based on perceived luminance of <paramref name="background"/>.
    /// </summary>
    /// <param name="background">
    /// Avatar or badge background color.
    /// </param>
    /// <returns>
    /// High-contrast foreground color.
    /// </returns>
    private static Color ResolveContrastingForeground(Color background)
    {
        double luminance = 0.299 * background.R + 0.587 * background.G + 0.114 * background.B;
        return luminance > 165.0 ? Color.FromHex("#101014") : Color.FromHex("#FFFFFF");
    }
}
