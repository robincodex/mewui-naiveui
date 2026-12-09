using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI tag component supporting semantic colors, sizes, pill rounding, closable dismissal, and checkable selection.
/// </summary>
/// <remarks>
/// Mirrors the Sketch <c>通用/标签</c> specifications: 22/28/34px heights, 2px default corner radius,
/// pastel Light Mode fills with translucent borders, and Dark Mode tinted surfaces.
/// </remarks>
public class NaiveTag : Control
{
    /// <summary>
    /// Cached hit rectangle for the close button in local control coordinates.
    /// </summary>
    private Rect _closeHitRect;

    /// <summary>
    /// Tracks whether the pointer currently hovers over the close icon.
    /// </summary>
    private bool _isCloseHovered;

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
        MewPropertyOptions.AffectsRender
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
    /// Occurs when the user clicks the tag's close button.
    /// </summary>
    public event Action? Closed;

    /// <summary>
    /// Occurs when <see cref="IsChecked"/> changes on a checkable tag.
    /// </summary>
    public event Action<bool>? CheckedChanged;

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
    /// Gets or sets the semantic status color of the tag.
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
    /// Gets or sets a value indicating whether clicking the tag toggles <see cref="IsChecked"/>.
    /// </summary>
    public bool IsCheckable
    {
        get => GetValue(IsCheckableProperty);
        set
        {
            SetValue(IsCheckableProperty, value);
            Cursor = value ? CursorType.Hand : null;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether this checkable tag is currently selected.
    /// </summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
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
    /// Measures the tag width and height based on size tier, text width, and optional close button.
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
        FontSize = TagSize is NaiveSize.Tiny or NaiveSize.Small ? 12.0 : 14.0;
        FontWeight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal;

        double padX = GetHorizontalPadding();

        Size textSize = MeasureEngineText(
            Text.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );

        double closeExtra = IsClosable ? 18.0 : 0.0;
        // Add 4 DIPs horizontal breathing room so high-DPI Direct2D pixel snapping never clips trailing glyphs.
        double width = Math.Ceiling(textSize.Width) + 4.0 + padX * 2.0 + closeExtra;
        return new Size(Math.Max(height, width), height);
    }

    /// <summary>
    /// Renders the tag surface, border, text label, and optional close icon.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Rect rect = GetSnappedBorderBounds(Bounds);

        // Resolve colors for checkable vs standard semantic tag states.
        Color bg;
        Color border;
        Color fg;

        if (IsCheckable)
        {
            if (IsChecked)
            {
                bg = IsEffectivelyEnabled ? palette.Primary : palette.Primary.WithAlpha(128);
                border = bg;
                fg = palette.PrimaryText;
            }
            else
            {
                bg =
                    IsMouseOver && IsEffectivelyEnabled
                        ? palette.HoverBackground
                        : Color.Transparent;
                border = Color.Transparent;
                fg = IsEffectivelyEnabled ? palette.Text2 : palette.TextDisabled;
            }
        }
        else
        {
            NaiveTagColorSet colors = palette.GetTagColors(Status);
            bg = colors.Background;
            border = IsBordered ? colors.Border : Color.Transparent;
            fg = IsEffectivelyEnabled ? colors.Foreground : palette.TextDisabled;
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

        double padX = GetHorizontalPadding();
        double rightReserve = IsClosable ? 18.0 : 0.0;
        Rect textRect = new(
            rect.X + padX,
            rect.Y,
            Math.Max(0, rect.Width - padX * 2.0 - rightReserve),
            rect.Height
        );

        DrawEngineText(
            context,
            Text.AsSpan(),
            textRect,
            fg,
            IsClosable ? TextAlignment.Left : TextAlignment.Center,
            TextAlignment.Center,
            TextWrapping.NoWrap,
            TextTrimming.None,
            owner: this,
            transient: true
        );

        if (IsClosable)
        {
            double iconSize = 11.0;
            double closeX = rect.X + rect.Width - padX - iconSize;
            double closeY = rect.Y + (rect.Height - iconSize) * 0.5;
            Rect iconRect = new(closeX, closeY, iconSize, iconSize);

            // Cache local hit rect slightly expanded for comfortable pointer clicking.
            _closeHitRect = new Rect(
                closeX - Bounds.X - 3.0,
                closeY - Bounds.Y - 3.0,
                iconSize + 6.0,
                iconSize + 6.0
            );

            if (_isCloseHovered && IsEffectivelyEnabled)
            {
                Rect hoverBg = new(closeX - 2.0, closeY - 2.0, iconSize + 4.0, iconSize + 4.0);
                context.FillRoundedRectangle(hoverBg, 2.0, 2.0, fg.WithAlpha(36));
            }

            NaiveIcons.Draw(context, NaiveIconKind.Close, iconRect, fg.WithAlpha(204));
        }
        else
        {
            _closeHitRect = default;
        }
    }

    /// <summary>
    /// Updates close-button hover feedback as the pointer moves across the tag.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsClosable)
        {
            return;
        }

        Point pos = e.GetPosition(this);
        bool hovered = _closeHitRect.Contains(pos);
        if (hovered != _isCloseHovered)
        {
            _isCloseHovered = hovered;
            Cursor = hovered || IsCheckable ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears close-button hover state when the pointer leaves the tag.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_isCloseHovered)
        {
            _isCloseHovered = false;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Handles clicks on the close icon or toggles <see cref="IsChecked"/> for checkable tags.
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
            e.Handled = true;
            Closed?.Invoke();
            return;
        }

        if (IsCheckable)
        {
            e.Handled = true;
            IsChecked = !IsChecked;
            CheckedChanged?.Invoke(IsChecked);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Computes consistent horizontal inner padding for the current <see cref="TagSize"/> tier.
    /// </summary>
    /// <returns>
    /// Horizontal padding in DIPs.
    /// </returns>
    private double GetHorizontalPadding() =>
        TagSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 8.0,
            NaiveSize.Large => 12.0,
            _ => 10.0,
        };
}
