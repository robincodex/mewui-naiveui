using System.Text;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI QR code display matching <c>n-qr-code</c> with a zero-dependency, NativeAOT-safe ISO/IEC 18004
/// encoder (Versions 1–40, UTF-8 byte mode, Reed-Solomon L/M/Q/H error correction, 8-mask penalty scoring),
/// customizable colors, padding, corner radius, and centered logo icons/monograms.
/// </summary>
/// <remarks>
/// Mirrors <c>https://www.naiveui.com/zh-CN/components/qr-code</c>: renders crisp vector module runs directly
/// via <see cref="IGraphicsContext"/> with slight sub-pixel overlap to prevent hairline seams on fractional DPI displays.
/// </remarks>
public class NaiveQrCode : Control
{
    /// <summary>
    /// Cached encoded QR matrix for the current <see cref="Value"/> and <see cref="ErrorCorrectionLevel"/>.
    /// </summary>
    private NaiveQrMatrix? _matrix;

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private string _value = string.Empty;

    /// <summary>
    /// Backing field for <see cref="QrSize"/>.
    /// </summary>
    private double _qrSize = 120.0;

    /// <summary>
    /// Backing field for <see cref="QrPadding"/>.
    /// </summary>
    private Thickness _qrPadding = new(12.0);

    /// <summary>
    /// Backing field for <see cref="Color"/>.
    /// </summary>
    private Color _color = Color.FromHex("#000000");

    /// <summary>
    /// Backing field for <see cref="BackgroundColor"/>.
    /// </summary>
    private Color _backgroundColor = Color.FromHex("#FFFFFF");

    /// <summary>
    /// Backing field for <see cref="ErrorCorrectionLevel"/>.
    /// </summary>
    private NaiveQrCodeErrorCorrectionLevel _errorCorrectionLevel =
        NaiveQrCodeErrorCorrectionLevel.M;

    /// <summary>
    /// Backing field for <see cref="QrCornerRadius"/>.
    /// </summary>
    private double _qrCornerRadius = 3.0;

    /// <summary>
    /// Backing field for <see cref="IconImage"/>.
    /// </summary>
    private IImage? _iconImage;

    /// <summary>
    /// Backing field for <see cref="IconKind"/>.
    /// </summary>
    private NaiveIconKind _iconKind = NaiveIconKind.None;

    /// <summary>
    /// Backing field for <see cref="IconColor"/>.
    /// </summary>
    private Color? _iconColor;

    /// <summary>
    /// Backing field for <see cref="IconText"/>.
    /// </summary>
    private string? _iconText;

    /// <summary>
    /// Backing field for <see cref="RenderIcon"/>.
    /// </summary>
    private Action<IGraphicsContext, Rect>? _renderIcon;

    /// <summary>
    /// Backing field for <see cref="IconSize"/>.
    /// </summary>
    private double _iconSize = 40.0;

    /// <summary>
    /// Backing field for <see cref="IconBorderRadius"/>.
    /// </summary>
    private double _iconBorderRadius = 4.0;

    /// <summary>
    /// Backing field for <see cref="IconBackgroundColor"/>.
    /// </summary>
    private Color _iconBackgroundColor = Color.FromHex("#FFFFFF");

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveQrCode"/> class.
    /// </summary>
    public NaiveQrCode()
    {
        MinWidth = 0.0;
        MinHeight = 0.0;
        Padding = new Thickness(0);
        BorderThickness = 0.0;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveQrCode"/> class encoding <paramref name="value"/>.
    /// </summary>
    /// <param name="value">
    /// Text or URL payload to encode into the QR code.
    /// </param>
    /// <param name="size">
    /// QR matrix side length in DIPs (excluding <see cref="QrPadding"/>).
    /// </param>
    /// <param name="errorCorrectionLevel">
    /// ISO/IEC 18004 error correction level.
    /// </param>
    public NaiveQrCode(
        string value,
        double size = 120.0,
        NaiveQrCodeErrorCorrectionLevel errorCorrectionLevel = NaiveQrCodeErrorCorrectionLevel.M
    )
        : this()
    {
        _qrSize = Math.Max(32.0, size);
        _errorCorrectionLevel = errorCorrectionLevel;
        Value = value;
    }

    /// <summary>
    /// Gets or sets the text or URL payload encoded inside the QR code.
    /// </summary>
    public string Value
    {
        get => _value;
        set
        {
            string next = value ?? string.Empty;
            if (!string.Equals(_value, next, StringComparison.Ordinal) || _matrix is null)
            {
                _value = next;
                RebuildMatrix();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the QR code matrix dimension in DIPs (excluding <see cref="QrPadding"/>, defaults to <c>120px</c>).
    /// </summary>
    public double QrSize
    {
        get => _qrSize;
        set
        {
            double clamped = Math.Max(32.0, value);
            if (Math.Abs(_qrSize - clamped) > 0.01)
            {
                _qrSize = clamped;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the quiet-zone padding around the QR code matrix inside the background container (defaults to <c>12px</c>).
    /// </summary>
    public Thickness QrPadding
    {
        get => _qrPadding;
        set
        {
            if (_qrPadding != value)
            {
                _qrPadding = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the foreground color of dark QR modules (defaults to <c>#000000</c>).
    /// </summary>
    public Color Color
    {
        get => _color;
        set
        {
            if (_color != value)
            {
                _color = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the background surface color of the QR code container (defaults to <c>#FFFFFF</c>).
    /// </summary>
    public Color BackgroundColor
    {
        get => _backgroundColor;
        set
        {
            if (_backgroundColor != value)
            {
                _backgroundColor = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the ISO/IEC 18004 error correction level (<c>L</c>, <c>M</c>, <c>Q</c>, or <c>H</c>; defaults to <c>M</c>).
    /// </summary>
    public NaiveQrCodeErrorCorrectionLevel ErrorCorrectionLevel
    {
        get => _errorCorrectionLevel;
        set
        {
            if (_errorCorrectionLevel != value)
            {
                _errorCorrectionLevel = value;
                RebuildMatrix();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the rounded corner radius of the outer QR background container in DIPs (defaults to <c>3px</c>).
    /// </summary>
    public double QrCornerRadius
    {
        get => _qrCornerRadius;
        set
        {
            double clamped = Math.Max(0.0, value);
            if (Math.Abs(_qrCornerRadius - clamped) > 0.01)
            {
                _qrCornerRadius = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional raster <see cref="IImage"/> rendered in the center of the QR code (mirrors <c>icon-src</c>).
    /// </summary>
    public IImage? IconImage
    {
        get => _iconImage;
        set
        {
            _iconImage = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional built-in vector <see cref="NaiveIconKind"/> rendered in the center of the QR code.
    /// </summary>
    public NaiveIconKind IconKind
    {
        get => _iconKind;
        set
        {
            if (_iconKind != value)
            {
                _iconKind = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional tint color for <see cref="IconKind"/> or <see cref="IconText"/> (defaults to <see cref="Color"/>).
    /// </summary>
    public Color? IconColor
    {
        get => _iconColor;
        set
        {
            _iconColor = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional short center monogram text rendered inside the centered logo badge.
    /// </summary>
    public string? IconText
    {
        get => _iconText;
        set
        {
            _iconText = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom center logo drawing callback receiving the graphics context and centered icon bounds.
    /// </summary>
    public Action<IGraphicsContext, Rect>? RenderIcon
    {
        get => _renderIcon;
        set
        {
            _renderIcon = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the centered icon dimension in DIPs (defaults to <c>40px</c>, automatically clamped to maintain scan readability).
    /// </summary>
    public double IconSize
    {
        get => _iconSize;
        set
        {
            double clamped = Math.Max(12.0, value);
            if (Math.Abs(_iconSize - clamped) > 0.01)
            {
                _iconSize = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the corner radius of the centered icon badge in DIPs (defaults to <c>4px</c>).
    /// </summary>
    public double IconBorderRadius
    {
        get => _iconBorderRadius;
        set
        {
            double clamped = Math.Max(0.0, value);
            if (Math.Abs(_iconBorderRadius - clamped) > 0.01)
            {
                _iconBorderRadius = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the background fill color behind the centered icon (defaults to <c>#FFFFFF</c>).
    /// </summary>
    public Color IconBackgroundColor
    {
        get => _iconBackgroundColor;
        set
        {
            if (_iconBackgroundColor != value)
            {
                _iconBackgroundColor = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets the encoded ISO/IEC 18004 QR version (<c>1..40</c>), or <c>0</c> when <see cref="Value"/> is empty.
    /// </summary>
    public int Version => _matrix?.Version ?? 0;

    /// <summary>
    /// Gets the width/height in modules of the encoded QR matrix (<c>21..177</c>), or <c>0</c> when empty.
    /// </summary>
    public int ModuleCount => _matrix?.Size ?? 0;

    /// <summary>
    /// Returns whether the QR module at <paramref name="row"/>, <paramref name="col"/> is dark.
    /// </summary>
    /// <param name="row">
    /// Zero-based module row index.
    /// </param>
    /// <param name="col">
    /// Zero-based module column index.
    /// </param>
    /// <returns>
    /// <c>true</c> if the module is dark; otherwise <c>false</c>.
    /// </returns>
    public bool IsDarkModule(int row, int col) => _matrix is not null && _matrix.Get(row, col);

    /// <summary>
    /// Configures <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Text or URL payload.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetValue(string value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Configures <see cref="QrSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Matrix dimension in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetSize(double size)
    {
        QrSize = size;
        return this;
    }

    /// <summary>
    /// Configures uniform <see cref="QrPadding"/> fluently.
    /// </summary>
    /// <param name="padding">
    /// Uniform padding in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetPadding(double padding)
    {
        QrPadding = new Thickness(Math.Max(0.0, padding));
        return this;
    }

    /// <summary>
    /// Configures <see cref="QrPadding"/> fluently.
    /// </summary>
    /// <param name="padding">
    /// Padding thickness in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetPadding(Thickness padding)
    {
        QrPadding = padding;
        return this;
    }

    /// <summary>
    /// Configures foreground and optional background colors fluently.
    /// </summary>
    /// <param name="color">
    /// Dark module color.
    /// </param>
    /// <param name="backgroundColor">
    /// Optional container background color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetColors(Color color, Color? backgroundColor = null)
    {
        Color = color;
        if (backgroundColor.HasValue)
        {
            BackgroundColor = backgroundColor.Value;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="ErrorCorrectionLevel"/> fluently.
    /// </summary>
    /// <param name="level">
    /// Desired ISO/IEC 18004 error correction level.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetErrorCorrectionLevel(NaiveQrCodeErrorCorrectionLevel level)
    {
        ErrorCorrectionLevel = level;
        return this;
    }

    /// <summary>
    /// Configures a centered built-in vector icon fluently.
    /// </summary>
    /// <param name="icon">
    /// Built-in vector icon kind.
    /// </param>
    /// <param name="iconSize">
    /// Icon badge dimension in DIPs.
    /// </param>
    /// <param name="iconColor">
    /// Optional icon foreground color.
    /// </param>
    /// <param name="backgroundColor">
    /// Optional icon badge background color.
    /// </param>
    /// <param name="borderRadius">
    /// Optional icon badge corner radius.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetIcon(
        NaiveIconKind icon,
        double iconSize = 36.0,
        Color? iconColor = null,
        Color? backgroundColor = null,
        double borderRadius = 4.0
    )
    {
        IconKind = icon;
        IconSize = iconSize;
        IconColor = iconColor;
        if (backgroundColor.HasValue)
        {
            IconBackgroundColor = backgroundColor.Value;
        }

        IconBorderRadius = borderRadius;
        return this;
    }

    /// <summary>
    /// Configures a centered raster logo image fluently.
    /// </summary>
    /// <param name="image">
    /// Raster image to render in the center.
    /// </param>
    /// <param name="iconSize">
    /// Icon badge dimension in DIPs.
    /// </param>
    /// <param name="backgroundColor">
    /// Optional icon badge background color.
    /// </param>
    /// <param name="borderRadius">
    /// Optional icon badge corner radius.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetIcon(
        IImage? image,
        double iconSize = 40.0,
        Color? backgroundColor = null,
        double borderRadius = 4.0
    )
    {
        IconImage = image;
        IconSize = iconSize;
        if (backgroundColor.HasValue)
        {
            IconBackgroundColor = backgroundColor.Value;
        }

        IconBorderRadius = borderRadius;
        return this;
    }

    /// <summary>
    /// Configures a centered text monogram badge fluently.
    /// </summary>
    /// <param name="text">
    /// Short monogram text (e.g. <c>"N"</c>).
    /// </param>
    /// <param name="iconSize">
    /// Badge dimension in DIPs.
    /// </param>
    /// <param name="textColor">
    /// Optional text foreground color.
    /// </param>
    /// <param name="backgroundColor">
    /// Optional badge background color.
    /// </param>
    /// <param name="borderRadius">
    /// Optional badge corner radius.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveQrCode"/> instance.
    /// </returns>
    public NaiveQrCode SetIconText(
        string? text,
        double iconSize = 36.0,
        Color? textColor = null,
        Color? backgroundColor = null,
        double borderRadius = 4.0
    )
    {
        IconText = text;
        IconSize = iconSize;
        IconColor = textColor;
        if (backgroundColor.HasValue)
        {
            IconBackgroundColor = backgroundColor.Value;
        }

        IconBorderRadius = borderRadius;
        return this;
    }

    /// <summary>
    /// Measures total outer container bounds including <see cref="QrSize"/> and <see cref="QrPadding"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired QR container dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize) =>
        new(
            _qrSize + _qrPadding.Left + _qrPadding.Right,
            _qrSize + _qrPadding.Top + _qrPadding.Bottom
        );

    /// <summary>
    /// Renders the QR background surface, merged horizontal dark module runs, and optional centered icon badge.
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

        context.FillRoundedRectangle(Bounds, _qrCornerRadius, _qrCornerRadius, _backgroundColor);

        if (_matrix is null || _matrix.Size <= 0)
        {
            return;
        }

        double innerW = Math.Max(0.0, Bounds.Width - _qrPadding.Left - _qrPadding.Right);
        double innerH = Math.Max(0.0, Bounds.Height - _qrPadding.Top - _qrPadding.Bottom);
        double matrixSide = Math.Min(innerW, innerH);
        if (matrixSide <= 0.0)
        {
            return;
        }

        double originX = Bounds.X + _qrPadding.Left + (innerW - matrixSide) * 0.5;
        double originY = Bounds.Y + _qrPadding.Top + (innerH - matrixSide) * 0.5;
        int n = _matrix.Size;
        double cell = matrixSide / n;

        // Slight seam overlap prevents fractional-DPI Direct2D sub-pixel hairlines between adjacent dark cells.
        const double seamOverlap = 0.25;

        for (int row = 0; row < n; row++)
        {
            double y = originY + row * cell;
            int col = 0;
            while (col < n)
            {
                if (!_matrix.Get(row, col))
                {
                    col++;
                    continue;
                }

                int runStart = col;
                while (col < n && _matrix.Get(row, col))
                {
                    col++;
                }

                double x = originX + runStart * cell;
                double w = (col - runStart) * cell;
                double drawW = col < n ? w + seamOverlap : w;
                double drawH = row + 1 < n ? cell + seamOverlap : cell;
                context.FillRectangle(new Rect(x, y, drawW, drawH), _color);
            }
        }

        // Render centered logo/icon badge if configured.
        if (HasCenterIcon())
        {
            double side = Math.Min(_iconSize, matrixSide * 0.36);
            double iconX = originX + (matrixSide - side) * 0.5;
            double iconY = originY + (matrixSide - side) * 0.5;
            Rect badgeRect = new(iconX, iconY, side, side);

            // Pad outer quiet halo slightly around the logo badge so surrounding modules remain visually separated.
            double haloPad = Math.Max(2.0, cell * 0.65);
            Rect bgRect = new(
                badgeRect.X - haloPad,
                badgeRect.Y - haloPad,
                badgeRect.Width + haloPad * 2.0,
                badgeRect.Height + haloPad * 2.0
            );
            double bgRadius = Math.Min(_iconBorderRadius + haloPad * 0.5, bgRect.Width * 0.5);
            context.FillRoundedRectangle(bgRect, bgRadius, bgRadius, _iconBackgroundColor);

            if (_renderIcon is not null)
            {
                _renderIcon(context, badgeRect);
            }
            else if (_iconImage is not null)
            {
                context.Save();
                context.SetClipRoundedRect(badgeRect, _iconBorderRadius, _iconBorderRadius);
                context.DrawImage(_iconImage, badgeRect);
                context.Restore();
            }
            else if (_iconKind != NaiveIconKind.None)
            {
                double glyphSide = side * 0.78;
                Rect glyphRect = new(
                    badgeRect.X + (side - glyphSide) * 0.5,
                    badgeRect.Y + (side - glyphSide) * 0.5,
                    glyphSide,
                    glyphSide
                );
                NaiveIcons.Draw(context, _iconKind, glyphRect, _iconColor ?? _color);
            }
            else if (!string.IsNullOrEmpty(_iconText))
            {
                double fontSize = Math.Max(10.0, side * (_iconText.Length <= 1 ? 0.58 : 0.40));
                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    _iconText,
                    badgeRect,
                    _iconColor ?? _color,
                    fontSize: fontSize,
                    fontWeight: FontWeight.Bold,
                    horizontalAlignment: TextAlignment.Center,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );
            }
        }
    }

    /// <summary>
    /// Returns whether any center icon visual source is configured.
    /// </summary>
    /// <returns>
    /// <c>true</c> if a center icon should be drawn.
    /// </returns>
    private bool HasCenterIcon() =>
        _renderIcon is not null
        || _iconImage is not null
        || _iconKind != NaiveIconKind.None
        || !string.IsNullOrEmpty(_iconText);

    /// <summary>
    /// Re-encodes <see cref="_matrix"/> for the active <see cref="Value"/> and <see cref="ErrorCorrectionLevel"/>.
    /// </summary>
    private void RebuildMatrix()
    {
        if (string.IsNullOrEmpty(_value))
        {
            _matrix = null;
            return;
        }

        _matrix = NaiveQrCodeEncoder.Encode(_value, _errorCorrectionLevel);
    }

    /// <summary>
    /// Immutable encoded QR code boolean module matrix.
    /// </summary>
    private sealed class NaiveQrMatrix
    {
        /// <summary>
        /// Flat row-major boolean array of QR modules (<c>true</c> = dark).
        /// </summary>
        private readonly bool[] _modules;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveQrMatrix"/> class.
        /// </summary>
        /// <param name="version">
        /// ISO/IEC 18004 QR version (<c>1..40</c>).
        /// </param>
        /// <param name="size">
        /// Module width and height (<c>17 + 4 * version</c>).
        /// </param>
        /// <param name="modules">
        /// Row-major dark module flags.
        /// </param>
        internal NaiveQrMatrix(int version, int size, bool[] modules)
        {
            Version = version;
            Size = size;
            _modules = modules;
        }

        /// <summary>
        /// Gets the QR version (<c>1..40</c>).
        /// </summary>
        internal int Version { get; }

        /// <summary>
        /// Gets the matrix dimension in modules.
        /// </summary>
        internal int Size { get; }

        /// <summary>
        /// Reads whether module (<paramref name="row"/>, <paramref name="col"/>) is dark.
        /// </summary>
        /// <param name="row">
        /// Row index.
        /// </param>
        /// <param name="col">
        /// Column index.
        /// </param>
        /// <returns>
        /// <c>true</c> when dark.
        /// </returns>
        internal bool Get(int row, int col)
        {
            if ((uint)row >= (uint)Size || (uint)col >= (uint)Size)
            {
                return false;
            }

            return _modules[row * Size + col];
        }
    }

    /// <summary>
    /// Pure-C#, zero-dependency ISO/IEC 18004 QR Code encoder supporting Versions 1–40,
    /// UTF-8 byte mode, all four Reed-Solomon error correction levels, and optimal 8-mask penalty scoring.
    /// </summary>
    private static class NaiveQrCodeEncoder
    {
        /// <summary>
        /// ISO/IEC 18004 error-correction codewords per block indexed by <c>[ecLevel][version]</c>.
        /// </summary>
        private static readonly byte[][] EccCodewordsPerBlock =
        [
            // L
            [
                0,
                7,
                10,
                15,
                20,
                26,
                18,
                20,
                24,
                30,
                18,
                20,
                24,
                26,
                30,
                22,
                24,
                28,
                30,
                28,
                28,
                28,
                28,
                30,
                30,
                26,
                28,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
            ],
            // M
            [
                0,
                10,
                16,
                26,
                18,
                24,
                16,
                18,
                22,
                22,
                26,
                30,
                22,
                22,
                24,
                24,
                28,
                28,
                26,
                26,
                26,
                26,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
                28,
            ],
            // Q
            [
                0,
                13,
                22,
                18,
                26,
                18,
                24,
                18,
                22,
                20,
                24,
                28,
                26,
                24,
                20,
                30,
                24,
                28,
                28,
                26,
                30,
                28,
                30,
                30,
                30,
                30,
                28,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
            ],
            // H
            [
                0,
                17,
                28,
                22,
                16,
                22,
                28,
                26,
                26,
                24,
                28,
                24,
                28,
                22,
                24,
                24,
                30,
                28,
                28,
                26,
                28,
                30,
                24,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
                30,
            ],
        ];

        /// <summary>
        /// ISO/IEC 18004 total Reed-Solomon block count indexed by <c>[ecLevel][version]</c>.
        /// </summary>
        private static readonly byte[][] NumErrorCorrectionBlocks =
        [
            // L
            [
                0,
                1,
                1,
                1,
                1,
                1,
                2,
                2,
                2,
                2,
                4,
                4,
                4,
                4,
                4,
                6,
                6,
                6,
                6,
                7,
                8,
                8,
                9,
                9,
                10,
                12,
                12,
                12,
                13,
                14,
                15,
                16,
                17,
                18,
                19,
                19,
                20,
                21,
                22,
                24,
                25,
            ],
            // M
            [
                0,
                1,
                1,
                1,
                2,
                2,
                4,
                4,
                4,
                5,
                5,
                5,
                8,
                9,
                9,
                10,
                10,
                11,
                13,
                14,
                16,
                17,
                17,
                18,
                20,
                21,
                23,
                25,
                26,
                28,
                29,
                31,
                33,
                35,
                37,
                38,
                40,
                43,
                45,
                47,
                49,
            ],
            // Q
            [
                0,
                1,
                1,
                2,
                2,
                4,
                4,
                6,
                6,
                8,
                8,
                8,
                10,
                12,
                16,
                12,
                17,
                16,
                18,
                21,
                20,
                23,
                23,
                25,
                27,
                29,
                34,
                34,
                35,
                38,
                40,
                43,
                45,
                48,
                51,
                53,
                56,
                59,
                62,
                65,
                68,
            ],
            // H
            [
                0,
                1,
                1,
                2,
                4,
                4,
                4,
                5,
                6,
                8,
                8,
                11,
                11,
                16,
                16,
                18,
                16,
                19,
                21,
                25,
                25,
                25,
                34,
                30,
                32,
                35,
                37,
                40,
                42,
                45,
                48,
                51,
                54,
                57,
                60,
                63,
                66,
                70,
                74,
                77,
                81,
            ],
        ];

        /// <summary>
        /// ISO/IEC 18004 format information 2-bit EC level indicators indexed by <see cref="NaiveQrCodeErrorCorrectionLevel"/>.
        /// </summary>
        private static readonly int[] FormatEcBits = [1, 0, 3, 2];

        /// <summary>
        /// Encodes UTF-8 <paramref name="text"/> into a minimal-version ISO/IEC 18004 QR matrix.
        /// </summary>
        /// <param name="text">
        /// Payload string to encode.
        /// </param>
        /// <param name="level">
        /// Error correction level.
        /// </param>
        /// <returns>
        /// Encoded <see cref="NaiveQrMatrix"/>.
        /// </returns>
        internal static NaiveQrMatrix Encode(string text, NaiveQrCodeErrorCorrectionLevel level)
        {
            byte[] payload = Encoding.UTF8.GetBytes(text);
            int ecIndex = (int)level;

            // 1. Choose the smallest QR version (1..40) that fits Byte mode header + UTF-8 payload.
            int version = 0;
            for (int v = 1; v <= 40; v++)
            {
                int dataCapacityBits = GetNumDataCodewords(v, ecIndex) * 8;
                int countBits = v <= 9 ? 8 : 16;
                int requiredBits = 4 + countBits + payload.Length * 8;
                if (requiredBits <= dataCapacityBits)
                {
                    version = v;
                    break;
                }
            }

            if (version == 0)
            {
                // Clamp gracefully to Version 40 capacity if an extraordinarily huge payload is passed.
                version = 40;
                int maxBytes = (GetNumDataCodewords(40, ecIndex) * 8 - 20) / 8;
                payload = payload[..Math.Min(payload.Length, maxBytes)];
            }

            // 2. Build bit stream: Byte mode (0100), character count, payload bytes, terminator, and 0xEC/0x11 padding.
            int dataCodewordsCount = GetNumDataCodewords(version, ecIndex);
            byte[] dataCodewords = BuildDataCodewords(payload, version, dataCodewordsCount);

            // 3. Split into Reed-Solomon blocks, compute EC codewords, and interleave into final codeword stream.
            byte[] allCodewords = AddEccAndInterleave(dataCodewords, version, ecIndex);

            // 4. Populate function patterns and data bits, then evaluate all 8 mask patterns to minimize penalty.
            int size = version * 4 + 17;
            bool[] baseModules = new bool[size * size];
            bool[] isFunction = new bool[size * size];

            DrawFunctionPatterns(baseModules, isFunction, version, size, ecIndex);
            DrawCodewords(baseModules, isFunction, allCodewords, size);

            int bestMask = 0;
            int bestPenalty = int.MaxValue;
            bool[] bestModules = new bool[size * size];
            bool[] candidate = new bool[size * size];

            for (int mask = 0; mask < 8; mask++)
            {
                Array.Copy(baseModules, candidate, baseModules.Length);
                ApplyMask(candidate, isFunction, size, mask);
                DrawFormatBits(candidate, isFunction, size, ecIndex, mask);
                int penalty = ComputePenaltyScore(candidate, size);
                if (penalty < bestPenalty)
                {
                    bestPenalty = penalty;
                    bestMask = mask;
                    Array.Copy(candidate, bestModules, candidate.Length);
                }
            }

            // Ensure format bits reflect the winning mask cleanly.
            _ = bestMask;
            return new NaiveQrMatrix(version, size, bestModules);
        }

        /// <summary>
        /// Computes total raw data-area bit capacity (excluding function patterns) for <paramref name="version"/>.
        /// </summary>
        /// <param name="version">
        /// QR version (<c>1..40</c>).
        /// </param>
        /// <returns>
        /// Total raw data + EC bits.
        /// </returns>
        private static int GetNumRawDataModules(int version)
        {
            int result = (16 * version + 128) * version + 64;
            if (version >= 2)
            {
                int numAlign = version / 7 + 2;
                result -= (25 * numAlign - 10) * numAlign - 55;
                if (version >= 7)
                {
                    result -= 36;
                }
            }

            return result;
        }

        /// <summary>
        /// Computes available data codeword capacity for <paramref name="version"/> and <paramref name="ecIndex"/>.
        /// </summary>
        /// <param name="version">
        /// QR version (<c>1..40</c>).
        /// </param>
        /// <param name="ecIndex">
        /// Error correction index (<c>0..3</c>).
        /// </param>
        /// <returns>
        /// Number of data codewords.
        /// </returns>
        private static int GetNumDataCodewords(int version, int ecIndex) =>
            GetNumRawDataModules(version) / 8
            - EccCodewordsPerBlock[ecIndex][version] * NumErrorCorrectionBlocks[ecIndex][version];

        /// <summary>
        /// Encodes the Byte-mode bit stream and pads with ISO/IEC 18004 alternating pad bytes (<c>0xEC</c>, <c>0x11</c>).
        /// </summary>
        /// <param name="payload">
        /// UTF-8 payload bytes.
        /// </param>
        /// <param name="version">
        /// Selected QR version.
        /// </param>
        /// <param name="dataCodewordsCount">
        /// Target data codeword count.
        /// </param>
        /// <returns>
        /// Padded data codewords array.
        /// </returns>
        private static byte[] BuildDataCodewords(
            byte[] payload,
            int version,
            int dataCodewordsCount
        )
        {
            byte[] result = new byte[dataCodewordsCount];
            int bitPos = 0;

            void AppendBits(int value, int length)
            {
                for (int i = length - 1; i >= 0; i--)
                {
                    if (((value >> i) & 1) != 0)
                    {
                        result[bitPos >> 3] |= (byte)(1 << (7 - (bitPos & 7)));
                    }

                    bitPos++;
                }
            }

            // Byte mode indicator (0100) + character count indicator (8 or 16 bits).
            AppendBits(0b0100, 4);
            AppendBits(payload.Length, version <= 9 ? 8 : 16);

            for (int i = 0; i < payload.Length; i++)
            {
                AppendBits(payload[i], 8);
            }

            // Terminator (up to 4 zero bits) and pad to next byte boundary.
            int capacityBits = dataCodewordsCount * 8;
            int terminatorBits = Math.Min(4, capacityBits - bitPos);
            bitPos += terminatorBits;
            if ((bitPos & 7) != 0)
            {
                bitPos += 8 - (bitPos & 7);
            }

            // Fill remaining bytes with alternating 0xEC and 0x11.
            int byteIdx = bitPos >> 3;
            byte padByte = 0xEC;
            while (byteIdx < dataCodewordsCount)
            {
                result[byteIdx++] = padByte;
                padByte = padByte == 0xEC ? (byte)0x11 : (byte)0xEC;
            }

            return result;
        }

        /// <summary>
        /// Splits <paramref name="data"/> into ISO/IEC 18004 blocks, generates Reed-Solomon EC codewords, and interleaves them.
        /// </summary>
        /// <param name="data">
        /// Padded data codewords.
        /// </param>
        /// <param name="version">
        /// QR version.
        /// </param>
        /// <param name="ecIndex">
        /// Error correction index.
        /// </param>
        /// <returns>
        /// Interleaved full codeword byte sequence.
        /// </returns>
        private static byte[] AddEccAndInterleave(byte[] data, int version, int ecIndex)
        {
            int numBlocks = NumErrorCorrectionBlocks[ecIndex][version];
            int blockEccLen = EccCodewordsPerBlock[ecIndex][version];
            int rawCodewords = GetNumRawDataModules(version) / 8;
            int numShortBlocks = numBlocks - rawCodewords % numBlocks;
            int shortBlockLen = rawCodewords / numBlocks;

            byte[][] dataBlocks = new byte[numBlocks][];
            byte[][] eccBlocks = new byte[numBlocks][];
            byte[] rsDivisor = ComputeReedSolomonDivisor(blockEccLen);

            int offset = 0;
            for (int i = 0; i < numBlocks; i++)
            {
                int datLen = shortBlockLen - blockEccLen + (i < numShortBlocks ? 0 : 1);
                byte[] block = new byte[datLen];
                Array.Copy(data, offset, block, 0, datLen);
                offset += datLen;

                dataBlocks[i] = block;
                eccBlocks[i] = ComputeReedSolomonRemainder(block, rsDivisor);
            }

            byte[] output = new byte[rawCodewords];
            int outIdx = 0;
            int maxDataLen = shortBlockLen - blockEccLen + (numShortBlocks < numBlocks ? 1 : 0);

            for (int i = 0; i < maxDataLen; i++)
            {
                for (int b = 0; b < numBlocks; b++)
                {
                    if (i < dataBlocks[b].Length)
                    {
                        output[outIdx++] = dataBlocks[b][i];
                    }
                }
            }

            for (int i = 0; i < blockEccLen; i++)
            {
                for (int b = 0; b < numBlocks; b++)
                {
                    output[outIdx++] = eccBlocks[b][i];
                }
            }

            return output;
        }

        /// <summary>
        /// Computes the Reed-Solomon generator polynomial coefficients of degree <paramref name="degree"/> over GF(256).
        /// </summary>
        /// <param name="degree">
        /// Number of error correction codewords per block.
        /// </param>
        /// <returns>
        /// Generator polynomial coefficients excluding the leading <c>1</c>.
        /// </returns>
        private static byte[] ComputeReedSolomonDivisor(int degree)
        {
            byte[] result = new byte[degree];
            result[degree - 1] = 1;
            int root = 1;

            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    result[j] = MultiplyGf256(result[j], (byte)root);
                    if (j + 1 < degree)
                    {
                        result[j] ^= result[j + 1];
                    }
                }

                root = MultiplyGf256((byte)root, 0x02);
            }

            return result;
        }

        /// <summary>
        /// Computes Reed-Solomon remainder codewords for <paramref name="data"/> divided by <paramref name="divisor"/>.
        /// </summary>
        /// <param name="data">
        /// Block data codewords.
        /// </param>
        /// <param name="divisor">
        /// Generator polynomial coefficients.
        /// </param>
        /// <returns>
        /// Error correction remainder bytes.
        /// </returns>
        private static byte[] ComputeReedSolomonRemainder(byte[] data, byte[] divisor)
        {
            byte[] result = new byte[divisor.Length];
            for (int i = 0; i < data.Length; i++)
            {
                byte factor = (byte)(data[i] ^ result[0]);
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[^1] = 0;
                for (int j = 0; j < result.Length; j++)
                {
                    result[j] ^= MultiplyGf256(divisor[j], factor);
                }
            }

            return result;
        }

        /// <summary>
        /// Multiplies two elements in GF(256) modulo <c>0x11D</c> (<c>x^8 + x^4 + x^3 + x^2 + 1</c>).
        /// </summary>
        /// <param name="x">
        /// First field element.
        /// </param>
        /// <param name="y">
        /// Second field element.
        /// </param>
        /// <returns>
        /// Field product byte.
        /// </returns>
        private static byte MultiplyGf256(byte x, byte y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }

            return (byte)z;
        }

        /// <summary>
        /// Places finder patterns, separators, timing patterns, alignment patterns, dark module, format reserve, and version bits.
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module reservation flags.
        /// </param>
        /// <param name="version">
        /// QR version.
        /// </param>
        /// <param name="size">
        /// Matrix width/height.
        /// </param>
        /// <param name="ecIndex">
        /// Error correction index.
        /// </param>
        private static void DrawFunctionPatterns(
            bool[] modules,
            bool[] isFunction,
            int version,
            int size,
            int ecIndex
        )
        {
            // Timing patterns on row 6 and column 6.
            for (int i = 0; i < size; i++)
            {
                SetFunction(modules, isFunction, size, 6, i, (i & 1) == 0);
                SetFunction(modules, isFunction, size, i, 6, (i & 1) == 0);
            }

            // Three 7×7 finder patterns with 1-module white separators.
            DrawFinderPattern(modules, isFunction, size, 3, 3);
            DrawFinderPattern(modules, isFunction, size, 3, size - 4);
            DrawFinderPattern(modules, isFunction, size, size - 4, 3);

            // Alignment patterns for Version 2+.
            int[] alignPos = GetAlignmentPatternPositions(version, size);
            int numAlign = alignPos.Length;
            for (int i = 0; i < numAlign; i++)
            {
                for (int j = 0; j < numAlign; j++)
                {
                    if (
                        (i == 0 && j == 0)
                        || (i == 0 && j == numAlign - 1)
                        || (i == numAlign - 1 && j == 0)
                    )
                    {
                        continue;
                    }

                    DrawAlignmentPattern(modules, isFunction, size, alignPos[i], alignPos[j]);
                }
            }

            // Reserve format info bits (dummy mask 0 overwritten during mask evaluation) and version info bits.
            DrawFormatBits(modules, isFunction, size, ecIndex, mask: 0);
            DrawVersionBits(modules, isFunction, version, size);
        }

        /// <summary>
        /// Draws a 7×7 finder pattern and its 1-module quiet separator centered at (<paramref name="centerRow"/>, <paramref name="centerCol"/>).
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module mask.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <param name="centerRow">
        /// Finder center row.
        /// </param>
        /// <param name="centerCol">
        /// Finder center column.
        /// </param>
        private static void DrawFinderPattern(
            bool[] modules,
            bool[] isFunction,
            int size,
            int centerRow,
            int centerCol
        )
        {
            for (int dr = -4; dr <= 4; dr++)
            {
                for (int dc = -4; dc <= 4; dc++)
                {
                    int r = centerRow + dr;
                    int c = centerCol + dc;
                    if ((uint)r < (uint)size && (uint)c < (uint)size)
                    {
                        int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                        bool dark = dist != 2 && dist != 4;
                        SetFunction(modules, isFunction, size, r, c, dark);
                    }
                }
            }
        }

        /// <summary>
        /// Draws a 5×5 alignment pattern centered at (<paramref name="centerRow"/>, <paramref name="centerCol"/>).
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module mask.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <param name="centerRow">
        /// Alignment center row.
        /// </param>
        /// <param name="centerCol">
        /// Alignment center column.
        /// </param>
        private static void DrawAlignmentPattern(
            bool[] modules,
            bool[] isFunction,
            int size,
            int centerRow,
            int centerCol
        )
        {
            for (int dr = -2; dr <= 2; dr++)
            {
                for (int dc = -2; dc <= 2; dc++)
                {
                    int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                    SetFunction(
                        modules,
                        isFunction,
                        size,
                        centerRow + dr,
                        centerCol + dc,
                        dist != 1
                    );
                }
            }
        }

        /// <summary>
        /// Computes ISO/IEC 18004 alignment pattern center coordinates for <paramref name="version"/>.
        /// </summary>
        /// <param name="version">
        /// QR version.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <returns>
        /// Ascending coordinate array.
        /// </returns>
        private static int[] GetAlignmentPatternPositions(int version, int size)
        {
            if (version == 1)
            {
                return [];
            }

            int numAlign = version / 7 + 2;
            int step =
                version == 32 ? 26 : (version * 4 + numAlign * 2 + 1) / (numAlign * 2 - 2) * 2;
            int[] result = new int[numAlign];
            result[0] = 6;
            for (int i = numAlign - 1, pos = size - 7; i >= 1; i--, pos -= step)
            {
                result[i] = pos;
            }

            return result;
        }

        /// <summary>
        /// Writes both copies of the 15-bit BCH(15,5) format information plus the fixed dark module.
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module mask.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <param name="ecIndex">
        /// Error correction index.
        /// </param>
        /// <param name="mask">
        /// Mask pattern index (<c>0..7</c>).
        /// </param>
        private static void DrawFormatBits(
            bool[] modules,
            bool[] isFunction,
            int size,
            int ecIndex,
            int mask
        )
        {
            int data = (FormatEcBits[ecIndex] << 3) | mask;
            int rem = data;
            for (int i = 0; i < 10; i++)
            {
                rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            }

            int bits = ((data << 10) | rem) ^ 0x5412;

            // First copy around top-left finder.
            for (int i = 0; i <= 5; i++)
            {
                SetFunction(modules, isFunction, size, i, 8, ((bits >> i) & 1) != 0);
            }

            SetFunction(modules, isFunction, size, 7, 8, ((bits >> 6) & 1) != 0);
            SetFunction(modules, isFunction, size, 8, 8, ((bits >> 7) & 1) != 0);
            SetFunction(modules, isFunction, size, 8, 7, ((bits >> 8) & 1) != 0);
            for (int i = 9; i < 15; i++)
            {
                SetFunction(modules, isFunction, size, 8, 14 - i, ((bits >> i) & 1) != 0);
            }

            // Second copy split across top-right and bottom-left edges.
            for (int i = 0; i < 8; i++)
            {
                SetFunction(modules, isFunction, size, 8, size - 1 - i, ((bits >> i) & 1) != 0);
            }

            for (int i = 8; i < 15; i++)
            {
                SetFunction(modules, isFunction, size, size - 15 + i, 8, ((bits >> i) & 1) != 0);
            }

            // Fixed dark module at (size - 8, 8).
            SetFunction(modules, isFunction, size, size - 8, 8, true);
        }

        /// <summary>
        /// Writes both copies of the 18-bit Golay(18,6) version information for Version 7+.
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module mask.
        /// </param>
        /// <param name="version">
        /// QR version.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        private static void DrawVersionBits(
            bool[] modules,
            bool[] isFunction,
            int version,
            int size
        )
        {
            if (version < 7)
            {
                return;
            }

            int rem = version;
            for (int i = 0; i < 12; i++)
            {
                rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            }

            int bits = (version << 12) | rem;
            for (int i = 0; i < 18; i++)
            {
                bool bit = ((bits >> i) & 1) != 0;
                int a = size - 11 + i % 3;
                int b = i / 3;
                SetFunction(modules, isFunction, size, b, a, bit);
                SetFunction(modules, isFunction, size, a, b, bit);
            }
        }

        /// <summary>
        /// Places interleaved data and EC bits in ISO/IEC 18004 zig-zag column pairs skipping column 6.
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module reservation flags.
        /// </param>
        /// <param name="codewords">
        /// Interleaved codeword bytes.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        private static void DrawCodewords(
            bool[] modules,
            bool[] isFunction,
            byte[] codewords,
            int size
        )
        {
            int bitIndex = 0;
            int totalBits = codewords.Length * 8;

            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6)
                {
                    right = 5;
                }

                for (int vert = 0; vert < size; vert++)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        int col = right - j;
                        bool upward = ((right + 1) & 2) == 0;
                        int row = upward ? size - 1 - vert : vert;
                        int idx = row * size + col;
                        if (!isFunction[idx] && bitIndex < totalBits)
                        {
                            modules[idx] =
                                ((codewords[bitIndex >> 3] >> (7 - (bitIndex & 7))) & 1) != 0;
                            bitIndex++;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Applies one of the 8 ISO/IEC 18004 data mask patterns exclusively to non-function modules.
        /// </summary>
        /// <param name="modules">
        /// Target dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module mask.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <param name="mask">
        /// Mask pattern index (<c>0..7</c>).
        /// </param>
        private static void ApplyMask(bool[] modules, bool[] isFunction, int size, int mask)
        {
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    int idx = r * size + c;
                    if (isFunction[idx])
                    {
                        continue;
                    }

                    bool invert = mask switch
                    {
                        0 => (r + c) % 2 == 0,
                        1 => r % 2 == 0,
                        2 => c % 3 == 0,
                        3 => (r + c) % 3 == 0,
                        4 => (r / 2 + c / 3) % 2 == 0,
                        5 => r * c % 2 + r * c % 3 == 0,
                        6 => (r * c % 2 + r * c % 3) % 2 == 0,
                        7 => ((r + c) % 2 + r * c % 3) % 2 == 0,
                        _ => false,
                    };

                    if (invert)
                    {
                        modules[idx] = !modules[idx];
                    }
                }
            }
        }

        /// <summary>
        /// Evaluates the 4 ISO/IEC 18004 mask penalty rules (runs, 2×2 blocks, finder-like patterns, dark balance).
        /// </summary>
        /// <param name="modules">
        /// Candidate masked module array.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <returns>
        /// Total penalty score (lower is better).
        /// </returns>
        private static int ComputePenaltyScore(bool[] modules, int size)
        {
            int penalty = 0;

            // Rule 1 & Rule 3 across rows.
            for (int r = 0; r < size; r++)
            {
                int runLen = 1;
                bool prev = modules[r * size];
                for (int c = 1; c < size; c++)
                {
                    bool cur = modules[r * size + c];
                    if (cur == prev)
                    {
                        runLen++;
                    }
                    else
                    {
                        if (runLen >= 5)
                        {
                            penalty += 3 + (runLen - 5);
                        }

                        prev = cur;
                        runLen = 1;
                    }
                }

                if (runLen >= 5)
                {
                    penalty += 3 + (runLen - 5);
                }

                for (int c = 0; c <= size - 11; c++)
                {
                    if (MatchesFinderLikeHorizontal(modules, r, c, size))
                    {
                        penalty += 40;
                    }
                }
            }

            // Rule 1 & Rule 3 across columns.
            for (int c = 0; c < size; c++)
            {
                int runLen = 1;
                bool prev = modules[c];
                for (int r = 1; r < size; r++)
                {
                    bool cur = modules[r * size + c];
                    if (cur == prev)
                    {
                        runLen++;
                    }
                    else
                    {
                        if (runLen >= 5)
                        {
                            penalty += 3 + (runLen - 5);
                        }

                        prev = cur;
                        runLen = 1;
                    }
                }

                if (runLen >= 5)
                {
                    penalty += 3 + (runLen - 5);
                }

                for (int r = 0; r <= size - 11; r++)
                {
                    if (MatchesFinderLikeVertical(modules, r, c, size))
                    {
                        penalty += 40;
                    }
                }
            }

            // Rule 2: 2×2 same-color blocks.
            for (int r = 0; r < size - 1; r++)
            {
                for (int c = 0; c < size - 1; c++)
                {
                    bool v = modules[r * size + c];
                    if (
                        v == modules[r * size + c + 1]
                        && v == modules[(r + 1) * size + c]
                        && v == modules[(r + 1) * size + c + 1]
                    )
                    {
                        penalty += 3;
                    }
                }
            }

            // Rule 4: Dark/light ratio balance around 50%.
            int darkCount = 0;
            for (int i = 0; i < modules.Length; i++)
            {
                if (modules[i])
                {
                    darkCount++;
                }
            }

            int total = size * size;
            int k = Math.Abs(darkCount * 20 - total * 10 + total - 1) / total - 1;
            if (k > 0)
            {
                penalty += k * 10;
            }

            return penalty;
        }

        /// <summary>
        /// Checks whether an 11-module horizontal slice matches the penalized finder-like <c>1:1:3:1:1:4</c> or <c>4:1:1:3:1:1</c> pattern.
        /// </summary>
        /// <param name="m">
        /// Module array.
        /// </param>
        /// <param name="r">
        /// Row index.
        /// </param>
        /// <param name="c">
        /// Starting column index.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <returns>
        /// <c>true</c> if matched.
        /// </returns>
        private static bool MatchesFinderLikeHorizontal(bool[] m, int r, int c, int size)
        {
            int b = r * size + c;
            bool p1 =
                m[b]
                && !m[b + 1]
                && m[b + 2]
                && m[b + 3]
                && m[b + 4]
                && !m[b + 5]
                && m[b + 6]
                && !m[b + 7]
                && !m[b + 8]
                && !m[b + 9]
                && !m[b + 10];
            bool p2 =
                !m[b]
                && !m[b + 1]
                && !m[b + 2]
                && !m[b + 3]
                && m[b + 4]
                && !m[b + 5]
                && m[b + 6]
                && m[b + 7]
                && m[b + 8]
                && !m[b + 9]
                && m[b + 10];
            return p1 || p2;
        }

        /// <summary>
        /// Checks whether an 11-module vertical slice matches the penalized finder-like pattern.
        /// </summary>
        /// <param name="m">
        /// Module array.
        /// </param>
        /// <param name="r">
        /// Starting row index.
        /// </param>
        /// <param name="c">
        /// Column index.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <returns>
        /// <c>true</c> if matched.
        /// </returns>
        private static bool MatchesFinderLikeVertical(bool[] m, int r, int c, int size)
        {
            bool p1 =
                m[r * size + c]
                && !m[(r + 1) * size + c]
                && m[(r + 2) * size + c]
                && m[(r + 3) * size + c]
                && m[(r + 4) * size + c]
                && !m[(r + 5) * size + c]
                && m[(r + 6) * size + c]
                && !m[(r + 7) * size + c]
                && !m[(r + 8) * size + c]
                && !m[(r + 9) * size + c]
                && !m[(r + 10) * size + c];
            bool p2 =
                !m[r * size + c]
                && !m[(r + 1) * size + c]
                && !m[(r + 2) * size + c]
                && !m[(r + 3) * size + c]
                && m[(r + 4) * size + c]
                && !m[(r + 5) * size + c]
                && m[(r + 6) * size + c]
                && m[(r + 7) * size + c]
                && m[(r + 8) * size + c]
                && !m[(r + 9) * size + c]
                && m[(r + 10) * size + c];
            return p1 || p2;
        }

        /// <summary>
        /// Sets a function module's dark state and marks it as reserved so data/masking do not overwrite it.
        /// </summary>
        /// <param name="modules">
        /// Dark-module array.
        /// </param>
        /// <param name="isFunction">
        /// Function-module reservation array.
        /// </param>
        /// <param name="size">
        /// Matrix dimension.
        /// </param>
        /// <param name="row">
        /// Row index.
        /// </param>
        /// <param name="col">
        /// Column index.
        /// </param>
        /// <param name="isDark">
        /// Dark state.
        /// </param>
        private static void SetFunction(
            bool[] modules,
            bool[] isFunction,
            int size,
            int row,
            int col,
            bool isDark
        )
        {
            int idx = row * size + col;
            modules[idx] = isDark;
            isFunction[idx] = true;
        }
    }
}
