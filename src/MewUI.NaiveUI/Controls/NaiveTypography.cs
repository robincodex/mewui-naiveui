using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI text control supporting typography hierarchy depths, semantic colors, strong emphasis, and inline code badges.
/// </summary>
public class NaiveText : Control
{
    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string> TextProperty =
        MewProperty<string>.Register<NaiveText>(
            nameof(Text),
            string.Empty,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Depth"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveTypographyDepth> DepthProperty =
        MewProperty<NaiveTypographyDepth>.Register<NaiveText>(
            nameof(Depth),
            NaiveTypographyDepth.Depth2,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Status"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveStatus> StatusProperty =
        MewProperty<NaiveStatus>.Register<NaiveText>(
            nameof(Status),
            NaiveStatus.Default,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsCode"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsCodeProperty = MewProperty<bool>.Register<NaiveText>(
        nameof(IsCode),
        false,
        MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
    );

    /// <summary>
    /// Identifies the <see cref="IsStrong"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsStrongProperty =
        MewProperty<bool>.Register<NaiveText>(
            nameof(IsStrong),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveText"/> class.
    /// </summary>
    public NaiveText()
    {
        FontSize = NaiveTheme.Metrics.FontSizeMedium;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveText"/> class with display text.
    /// </summary>
    /// <param name="text">
    /// Display text.
    /// </param>
    public NaiveText(string text)
        : this()
    {
        Text = text;
    }

    /// <summary>
    /// Gets or sets the displayed text string.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>
    /// Gets or sets the neutral contrast depth used when <see cref="Status"/> is <see cref="NaiveStatus.Default"/>.
    /// </summary>
    public NaiveTypographyDepth Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional semantic color override.
    /// </summary>
    public NaiveStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the text renders inside a NaiveUI inline code pill.
    /// </summary>
    public bool IsCode
    {
        get => GetValue(IsCodeProperty);
        set => SetValue(IsCodeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the text renders with semi-bold weight.
    /// </summary>
    public bool IsStrong
    {
        get => GetValue(IsStrongProperty);
        set => SetValue(IsStrongProperty, value);
    }

    /// <summary>
    /// Configures <see cref="Depth"/> fluently.
    /// </summary>
    /// <param name="depth">
    /// Typography depth level.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveText"/> instance.
    /// </returns>
    public NaiveText SetDepth(NaiveTypographyDepth depth)
    {
        Depth = depth;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic text status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveText"/> instance.
    /// </returns>
    public NaiveText SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsCode"/> fluently.
    /// </summary>
    /// <param name="code">
    /// Whether to style as inline code.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveText"/> instance.
    /// </returns>
    public NaiveText Code(bool code = true)
    {
        IsCode = code;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsStrong"/> fluently.
    /// </summary>
    /// <param name="strong">
    /// Whether to use semi-bold emphasis.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveText"/> instance.
    /// </returns>
    public NaiveText Strong(bool strong = true)
    {
        IsStrong = strong;
        return this;
    }

    /// <summary>
    /// Measures the text bounds including optional inline code padding.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control size.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        FontWeight = IsStrong ? FontWeight.SemiBold : FontWeight.Normal;
        double padX = IsCode ? 6.0 : 0.0;
        double padY = IsCode ? 2.0 : 0.0;

        double maxWidth = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - padX * 2.0);

        Size measured = MeasureEngineText(
            Text.AsSpan(),
            maxWidth,
            IsCode ? TextWrapping.NoWrap : TextWrapping.Wrap,
            transient: true
        );
        return new Size(
            Math.Ceiling(measured.Width) + padX * 2.0,
            Math.Ceiling(measured.Height) + padY * 2.0
        );
    }

    /// <summary>
    /// Renders the optional code backdrop and typography text.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color fg =
            Status == NaiveStatus.Default
                ? palette.GetTypographyColor(Depth)
                : palette.GetSemanticColor(Status);

        Rect textRect = Bounds;
        if (IsCode)
        {
            Rect pill = GetSnappedBorderBounds(Bounds);
            Color codeBg = palette.IsDark
                ? Color.FromArgb(30, 255, 255, 255)
                : Color.FromHex("#F4F4F8");
            context.FillRoundedRectangle(pill, 2.0, 2.0, codeBg);
            textRect = new Rect(
                pill.X + 6.0,
                pill.Y + 1.0,
                Math.Max(0, pill.Width - 12.0),
                Math.Max(0, pill.Height - 2.0)
            );
        }

        DrawEngineText(
            context,
            Text.AsSpan(),
            textRect,
            fg,
            TextAlignment.Left,
            TextAlignment.Center,
            IsCode ? TextWrapping.NoWrap : TextWrapping.Wrap,
            TextTrimming.None,
            owner: this,
            transient: true
        );
    }
}

/// <summary>
/// NaiveUI heading typography control (<c>H1</c>–<c>H6</c>) with optional accent prefix bar.
/// </summary>
public class NaiveHeading : Control
{
    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string> TextProperty =
        MewProperty<string>.Register<NaiveHeading>(
            nameof(Text),
            string.Empty,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Level"/> property.
    /// </summary>
    public static readonly MewProperty<int> LevelProperty = MewProperty<int>.Register<NaiveHeading>(
        nameof(Level),
        2,
        MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
    );

    /// <summary>
    /// Identifies the <see cref="ShowPrefixBar"/> property.
    /// </summary>
    public static readonly MewProperty<bool> ShowPrefixBarProperty =
        MewProperty<bool>.Register<NaiveHeading>(
            nameof(ShowPrefixBar),
            false,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveHeading"/> class.
    /// </summary>
    public NaiveHeading()
    {
        FontWeight = FontWeight.Medium;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveHeading"/> class with text and heading level.
    /// </summary>
    /// <param name="text">
    /// Heading text.
    /// </param>
    /// <param name="level">
    /// Heading level between 1 and 6.
    /// </param>
    public NaiveHeading(string text, int level = 2)
        : this()
    {
        Text = text;
        Level = level;
    }

    /// <summary>
    /// Gets or sets the heading text.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>
    /// Gets or sets the heading level (1 through 6).
    /// </summary>
    public int Level
    {
        get => GetValue(LevelProperty);
        set => SetValue(LevelProperty, Math.Clamp(value, 1, 6));
    }

    /// <summary>
    /// Gets or sets a value indicating whether to draw NaiveUI's signature vertical primary accent bar before the heading.
    /// </summary>
    public bool ShowPrefixBar
    {
        get => GetValue(ShowPrefixBarProperty);
        set => SetValue(ShowPrefixBarProperty, value);
    }

    /// <summary>
    /// Configures <see cref="ShowPrefixBar"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the accent prefix bar.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHeading"/> instance.
    /// </returns>
    public NaiveHeading PrefixBar(bool show = true)
    {
        ShowPrefixBar = show;
        return this;
    }

    /// <summary>
    /// Measures the heading using NaiveUI Sketch font scale for levels 1–6.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired heading size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        FontSize = Level switch
        {
            1 => 30.0,
            2 => 22.0,
            3 => 18.0,
            4 => 16.0,
            5 => 15.0,
            _ => 14.0,
        };
        FontWeight = Level <= 3 ? FontWeight.SemiBold : FontWeight.Medium;

        double barReserve = ShowPrefixBar ? 12.0 : 0.0;
        double maxWidth = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - barReserve);

        Size textSize = MeasureEngineText(
            Text.AsSpan(),
            maxWidth,
            TextWrapping.Wrap,
            transient: true
        );
        return new Size(
            Math.Ceiling(textSize.Width) + barReserve,
            Math.Ceiling(textSize.Height) + 2.0
        );
    }

    /// <summary>
    /// Renders the optional vertical accent prefix bar and heading text.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double offsetX = 0.0;

        if (ShowPrefixBar)
        {
            double barHeight = Math.Max(12.0, Bounds.Height - 6.0);
            Rect bar = new(Bounds.X, Bounds.Y + (Bounds.Height - barHeight) * 0.5, 4.0, barHeight);
            context.FillRoundedRectangle(bar, 2.0, 2.0, palette.Primary);
            offsetX = 12.0;
        }

        Rect textRect = new(
            Bounds.X + offsetX,
            Bounds.Y,
            Math.Max(0, Bounds.Width - offsetX),
            Bounds.Height
        );
        DrawEngineText(
            context,
            Text.AsSpan(),
            textRect,
            palette.Text1,
            TextAlignment.Left,
            TextAlignment.Center,
            TextWrapping.Wrap,
            TextTrimming.None,
            owner: this,
            transient: true
        );
    }
}

/// <summary>
/// NaiveUI gradient text control rendering smooth multi-stop character color transitions matching Sketch <c>通用/渐变文字</c>.
/// </summary>
/// <remarks>
/// Uses per-glyph <see cref="TextPaintSpan"/> interpolation over <see cref="ITextLayout"/> so gradient text renders
/// consistently across Direct2D, GDI, and MewVG backends without platform-specific shader dependencies.
/// </remarks>
public class NaiveGradientText : Control
{
    /// <summary>
    /// Identifies the <see cref="Text"/> property.
    /// </summary>
    public static readonly MewProperty<string> TextProperty =
        MewProperty<string>.Register<NaiveGradientText>(
            nameof(Text),
            string.Empty,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Status"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveStatus> StatusProperty =
        MewProperty<NaiveStatus>.Register<NaiveGradientText>(
            nameof(Status),
            NaiveStatus.Success,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="StartColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> StartColorProperty =
        MewProperty<Color?>.Register<NaiveGradientText>(
            nameof(StartColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="EndColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> EndColorProperty =
        MewProperty<Color?>.Register<NaiveGradientText>(
            nameof(EndColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveGradientText"/> class.
    /// </summary>
    public NaiveGradientText()
    {
        FontSize = 24.0;
        FontWeight = FontWeight.SemiBold;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveGradientText"/> class with text and preset semantic gradient.
    /// </summary>
    /// <param name="text">
    /// Display text.
    /// </param>
    /// <param name="status">
    /// Semantic gradient preset.
    /// </param>
    public NaiveGradientText(string text, NaiveStatus status = NaiveStatus.Success)
        : this()
    {
        Text = text;
        Status = status;
    }

    /// <summary>
    /// Gets or sets the text rendered with a gradient ramp.
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>
    /// Gets or sets the semantic NaiveUI gradient preset used when custom colors are not specified.
    /// </summary>
    public NaiveStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom gradient start color.
    /// </summary>
    public Color? StartColor
    {
        get => GetValue(StartColorProperty);
        set => SetValue(StartColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom gradient end color.
    /// </summary>
    public Color? EndColor
    {
        get => GetValue(EndColorProperty);
        set => SetValue(EndColorProperty, value);
    }

    /// <summary>
    /// Configures custom gradient endpoints fluently.
    /// </summary>
    /// <param name="start">
    /// Start color.
    /// </param>
    /// <param name="end">
    /// End color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveGradientText"/> instance.
    /// </returns>
    public NaiveGradientText Gradient(Color start, Color end)
    {
        StartColor = start;
        EndColor = end;
        return this;
    }

    /// <summary>
    /// Measures the gradient text bounds.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired text bounds in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        Size size = MeasureEngineText(
            Text.AsSpan(),
            double.PositiveInfinity,
            TextWrapping.NoWrap,
            transient: true
        );
        return new Size(Math.Ceiling(size.Width) + 2.0, Math.Ceiling(size.Height) + 2.0);
    }

    /// <summary>
    /// Renders the text with smooth interpolated color spans from start to end.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (string.IsNullOrEmpty(Text))
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveGradientStops preset = palette.GetGradientStops(Status);
        Color start = StartColor ?? preset.Start;
        Color end = EndColor ?? preset.End;

        int len = Text.Length;
        if (len == 1)
        {
            DrawEngineText(
                context,
                Text.AsSpan(),
                Bounds,
                start.Lerp(end, 0.5),
                TextAlignment.Left,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );
            return;
        }

        // Paint each character slice with a linearly interpolated gradient tone for universal backend fidelity.
        double cursorX = Bounds.X;
        for (int i = 0; i < len; i++)
        {
            double t = (double)i / (len - 1);
            Color glyphColor = start.Lerp(end, t);
            ReadOnlySpan<char> slice = Text.AsSpan(i, 1);
            Size charSize = MeasureEngineText(
                slice,
                double.PositiveInfinity,
                TextWrapping.NoWrap,
                transient: true
            );
            Rect charRect = new(
                cursorX,
                Bounds.Y,
                Math.Ceiling(charSize.Width) + 1.0,
                Bounds.Height
            );
            DrawEngineText(
                context,
                slice,
                charRect,
                glyphColor,
                TextAlignment.Left,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.None,
                owner: this,
                transient: true
            );
            cursorX += charSize.Width;
        }
    }
}
