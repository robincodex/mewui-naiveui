using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI tiled watermark container matching <c>n-watermark</c> for protecting sensitive content
/// with repeating text, multi-line text, raster images, or vector icons in scoped or fullscreen mode.
/// </summary>
/// <remarks>
/// Wraps arbitrary child <see cref="ContentControl.Content"/> and overlays a clipped, click-through
/// tiled pattern rendered natively via <see cref="IGraphicsContext"/> transforms without mutating
/// dependency properties during render. When <see cref="Fullscreen"/> is <c>true</c>, the watermark
/// mounts an automatically managed click-through overlay in the owning <see cref="Window"/>'s
/// <see cref="OverlayLayer"/> and detaches cleanly on hide, toggle, or disposal.
/// </remarks>
public class NaiveWatermark : UserControl
{
    /// <summary>
    /// Minimum allowed tile width or height in DIPs to prevent degenerate infinite tiling loops.
    /// </summary>
    private const double MinTileDimension = 16.0;

    /// <summary>
    /// Default horizontal tile width in DIPs when unspecified.
    /// </summary>
    private const double DefaultTileWidth = 240.0;

    /// <summary>
    /// Default vertical tile height in DIPs when unspecified.
    /// </summary>
    private const double DefaultTileHeight = 140.0;

    /// <summary>
    /// Default watermark font size in DIPs matching NaiveUI <c>font-size: 14</c>.
    /// </summary>
    private const double DefaultFontSize = 14.0;

    /// <summary>
    /// Safety cap on total rendered tile iterations per frame to protect against extreme window/tile ratios.
    /// </summary>
    private const int MaxTileCount = 4096;

    /// <summary>
    /// Backing field for <see cref="Text"/>.
    /// </summary>
    private string? _text;

    /// <summary>
    /// Backing field for <see cref="Image"/>.
    /// </summary>
    private IImage? _image;

    /// <summary>
    /// Backing field for <see cref="IconKind"/>.
    /// </summary>
    private NaiveIconKind _iconKind = NaiveIconKind.None;

    /// <summary>
    /// Backing field for <see cref="IconPathData"/>.
    /// </summary>
    private string? _iconPathData;

    /// <summary>
    /// Backing field for <see cref="Show"/>.
    /// </summary>
    private bool _show = true;

    /// <summary>
    /// Backing field for <see cref="Cross"/>.
    /// </summary>
    private bool _cross;

    /// <summary>
    /// Backing field for <see cref="Fullscreen"/>.
    /// </summary>
    private bool _fullscreen;

    /// <summary>
    /// Backing field for <see cref="Debug"/>.
    /// </summary>
    private bool _debug;

    /// <summary>
    /// Backing field for <see cref="Selectable"/>.
    /// </summary>
    private bool _selectable = true;

    /// <summary>
    /// Backing field for <see cref="TileWidth"/>.
    /// </summary>
    private double _tileWidth = DefaultTileWidth;

    /// <summary>
    /// Backing field for <see cref="TileHeight"/>.
    /// </summary>
    private double _tileHeight = DefaultTileHeight;

    /// <summary>
    /// Backing field for <see cref="XGap"/>.
    /// </summary>
    private double _xGap;

    /// <summary>
    /// Backing field for <see cref="YGap"/>.
    /// </summary>
    private double _yGap;

    /// <summary>
    /// Backing field for <see cref="XOffset"/>.
    /// </summary>
    private double _xOffset;

    /// <summary>
    /// Backing field for <see cref="YOffset"/>.
    /// </summary>
    private double _yOffset;

    /// <summary>
    /// Backing field for <see cref="Rotate"/> in degrees.
    /// </summary>
    private double _rotate;

    /// <summary>
    /// Backing field for <see cref="GlobalRotate"/> in degrees.
    /// </summary>
    private double _globalRotate;

    /// <summary>
    /// Backing field for <see cref="WatermarkFontSize"/>.
    /// </summary>
    private double _watermarkFontSize = DefaultFontSize;

    /// <summary>
    /// Backing field for <see cref="LineHeight"/>.
    /// </summary>
    private double? _lineHeight;

    /// <summary>
    /// Backing field for <see cref="FontColor"/>.
    /// </summary>
    private Color? _fontColor;

    /// <summary>
    /// Backing field for <see cref="WatermarkFontFamily"/>.
    /// </summary>
    private string? _watermarkFontFamily;

    /// <summary>
    /// Backing field for <see cref="WatermarkFontWeight"/>.
    /// </summary>
    private FontWeight _watermarkFontWeight = FontWeight.Normal;

    /// <summary>
    /// Backing field for <see cref="WatermarkFontStyle"/>.
    /// </summary>
    private FontStyle _watermarkFontStyle = FontStyle.Normal;

    /// <summary>
    /// Backing field for <see cref="TextAlign"/>.
    /// </summary>
    private TextAlignment _textAlign = TextAlignment.Center;

    /// <summary>
    /// Backing field for <see cref="ImageWidth"/>.
    /// </summary>
    private double? _imageWidth;

    /// <summary>
    /// Backing field for <see cref="ImageHeight"/>.
    /// </summary>
    private double? _imageHeight;

    /// <summary>
    /// Backing field for <see cref="ImageOpacity"/>.
    /// </summary>
    private double _imageOpacity = 1.0;

    /// <summary>
    /// Backing field for <see cref="ZIndex"/>.
    /// </summary>
    private int _zIndex = 10;

    /// <summary>
    /// Active fullscreen click-through overlay element mounted in <see cref="_overlayWindow"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    private NaiveWatermarkOverlay? _fullscreenOverlay;

    /// <summary>
    /// Window currently hosting <see cref="_fullscreenOverlay"/>, if any.
    /// </summary>
    private Window? _overlayWindow;

    /// <summary>
    /// Optional explicit window target used when mounting a fullscreen watermark outside a visual tree.
    /// </summary>
    private Window? _explicitHostWindow;

    /// <summary>
    /// Cached split text lines to avoid per-frame string splitting when <see cref="Text"/> has not changed.
    /// </summary>
    private string[] _cachedLines = [];

    /// <summary>
    /// Source string corresponding to <see cref="_cachedLines"/>.
    /// </summary>
    private string? _cachedLinesSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveWatermark"/> class.
    /// </summary>
    public NaiveWatermark()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveWatermark"/> class with text and optional wrapped content.
    /// </summary>
    /// <param name="text">
    /// Watermark text content (supports multi-line text separated by <c>\n</c>).
    /// </param>
    /// <param name="content">
    /// Optional child element covered by the watermark.
    /// </param>
    public NaiveWatermark(string? text, Element? content = null)
        : this()
    {
        _text = text;
        Content = content;
    }

    /// <summary>
    /// Gets or sets the watermark text content (mirrors NaiveUI <c>content</c>; supports <c>\n</c> multi-line text).
    /// </summary>
    public string? Text
    {
        get => _text;
        set
        {
            if (!string.Equals(_text, value, StringComparison.Ordinal))
            {
                _text = value;
                _cachedLinesSource = null;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional raster <see cref="IImage"/> rendered as the watermark instead of text (mirrors NaiveUI <c>image</c>).
    /// </summary>
    public IImage? Image
    {
        get => _image;
        set
        {
            if (!ReferenceEquals(_image, value))
            {
                _image = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional built-in <see cref="NaiveIconKind"/> vector watermark icon rendered cleanly at any DPI.
    /// </summary>
    public NaiveIconKind IconKind
    {
        get => _iconKind;
        set
        {
            if (_iconKind != value)
            {
                _iconKind = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom SVG path data string rendered as a vector watermark when <see cref="Image"/> is <c>null</c>.
    /// </summary>
    public string? IconPathData
    {
        get => _iconPathData;
        set
        {
            if (!string.Equals(_iconPathData, value, StringComparison.Ordinal))
            {
                _iconPathData = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the watermark overlay is currently rendered.
    /// </summary>
    public bool Show
    {
        get => _show;
        set
        {
            if (_show != value)
            {
                _show = value;
                SyncFullscreenOverlay();
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether rows stagger by half a tile step to create a diagonal cross pattern (mirrors NaiveUI <c>cross</c>).
    /// </summary>
    public bool Cross
    {
        get => _cross;
        set
        {
            if (_cross != value)
            {
                _cross = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the watermark covers the entire window viewport via <see cref="OverlayLayer"/> (mirrors NaiveUI <c>fullscreen</c>).
    /// </summary>
    public bool Fullscreen
    {
        get => _fullscreen;
        set
        {
            if (_fullscreen != value)
            {
                _fullscreen = value;
                SyncFullscreenOverlay();
                InvalidateMeasure();
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether tile cell bounding boxes and anchor crosshairs are drawn for layout debugging (mirrors NaiveUI <c>debug</c>).
    /// </summary>
    public bool Debug
    {
        get => _debug;
        set
        {
            if (_debug != value)
            {
                _debug = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether wrapped content remains selectable beneath the watermark (mirrors NaiveUI <c>selectable</c>).
    /// </summary>
    public bool Selectable
    {
        get => _selectable;
        set => _selectable = value;
    }

    /// <summary>
    /// Gets or sets the width of a single watermark tile cell in DIPs (mirrors NaiveUI <c>width</c>).
    /// </summary>
    public double TileWidth
    {
        get => _tileWidth;
        set
        {
            double normalized = Math.Max(MinTileDimension, value);
            if (Math.Abs(_tileWidth - normalized) > 0.001)
            {
                _tileWidth = normalized;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the height of a single watermark tile cell in DIPs (mirrors NaiveUI <c>height</c>).
    /// </summary>
    public double TileHeight
    {
        get => _tileHeight;
        set
        {
            double normalized = Math.Max(MinTileDimension, value);
            if (Math.Abs(_tileHeight - normalized) > 0.001)
            {
                _tileHeight = normalized;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the additional horizontal spacing between adjacent watermark cells in DIPs (mirrors NaiveUI <c>x-gap</c>).
    /// </summary>
    public double XGap
    {
        get => _xGap;
        set
        {
            if (Math.Abs(_xGap - value) > 0.001)
            {
                _xGap = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the additional vertical spacing between adjacent watermark cells in DIPs (mirrors NaiveUI <c>y-gap</c>).
    /// </summary>
    public double YGap
    {
        get => _yGap;
        set
        {
            if (Math.Abs(_yGap - value) > 0.001)
            {
                _yGap = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the horizontal offset applied to each watermark anchor inside its tile in DIPs (mirrors NaiveUI <c>x-offset</c>).
    /// </summary>
    public double XOffset
    {
        get => _xOffset;
        set
        {
            if (Math.Abs(_xOffset - value) > 0.001)
            {
                _xOffset = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the vertical offset applied to each watermark anchor inside its tile in DIPs (mirrors NaiveUI <c>y-offset</c>).
    /// </summary>
    public double YOffset
    {
        get => _yOffset;
        set
        {
            if (Math.Abs(_yOffset - value) > 0.001)
            {
                _yOffset = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the rotation angle of each individual watermark tile in degrees (mirrors NaiveUI <c>rotate</c>; negative rotates counter-clockwise).
    /// </summary>
    public double Rotate
    {
        get => _rotate;
        set
        {
            if (Math.Abs(_rotate - value) > 0.001)
            {
                _rotate = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the global rotation angle applied to the entire watermark pattern layer in degrees (mirrors NaiveUI <c>global-rotate</c>).
    /// </summary>
    public double GlobalRotate
    {
        get => _globalRotate;
        set
        {
            if (Math.Abs(_globalRotate - value) > 0.001)
            {
                _globalRotate = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the watermark text font size in DIPs (mirrors NaiveUI <c>font-size</c>).
    /// </summary>
    public double WatermarkFontSize
    {
        get => _watermarkFontSize;
        set
        {
            double normalized = Math.Max(6.0, value);
            if (Math.Abs(_watermarkFontSize - normalized) > 0.001)
            {
                _watermarkFontSize = normalized;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit multi-line spacing height in DIPs, or <c>null</c> for automatic scaling from <see cref="WatermarkFontSize"/> (mirrors NaiveUI <c>line-height</c>).
    /// </summary>
    public double? LineHeight
    {
        get => _lineHeight;
        set
        {
            if (_lineHeight != value)
            {
                _lineHeight = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the watermark text/icon color, or <c>null</c> to resolve a theme-aware subtle gray (mirrors NaiveUI <c>font-color</c>).
    /// </summary>
    public Color? FontColor
    {
        get => _fontColor;
        set
        {
            if (_fontColor != value)
            {
                _fontColor = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom font family name for watermark text (mirrors NaiveUI <c>font-family</c>).
    /// </summary>
    public string? WatermarkFontFamily
    {
        get => _watermarkFontFamily;
        set
        {
            if (!string.Equals(_watermarkFontFamily, value, StringComparison.Ordinal))
            {
                _watermarkFontFamily = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the font weight of watermark text (mirrors NaiveUI <c>font-weight</c>).
    /// </summary>
    public FontWeight WatermarkFontWeight
    {
        get => _watermarkFontWeight;
        set
        {
            if (_watermarkFontWeight != value)
            {
                _watermarkFontWeight = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the font style (<see cref="FontStyle.Normal"/> or <see cref="FontStyle.Italic"/>) of watermark text (mirrors NaiveUI <c>font-style</c>).
    /// </summary>
    public FontStyle WatermarkFontStyle
    {
        get => _watermarkFontStyle;
        set
        {
            if (_watermarkFontStyle != value)
            {
                _watermarkFontStyle = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets horizontal text alignment for multi-line watermark text (mirrors NaiveUI <c>text-align</c>).
    /// </summary>
    public TextAlignment TextAlign
    {
        get => _textAlign;
        set
        {
            if (_textAlign != value)
            {
                _textAlign = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit rendered width in DIPs for <see cref="Image"/> or vector icon watermarks (mirrors NaiveUI <c>image-width</c>).
    /// </summary>
    public double? ImageWidth
    {
        get => _imageWidth;
        set
        {
            if (_imageWidth != value)
            {
                _imageWidth = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit rendered height in DIPs for <see cref="Image"/> or vector icon watermarks (mirrors NaiveUI <c>image-height</c>).
    /// </summary>
    public double? ImageHeight
    {
        get => _imageHeight;
        set
        {
            if (_imageHeight != value)
            {
                _imageHeight = value;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the opacity multiplier in <c>[0, 1]</c> applied to <see cref="Image"/> or vector icon watermarks (mirrors NaiveUI <c>image-opacity</c>).
    /// </summary>
    public double ImageOpacity
    {
        get => _imageOpacity;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 1.0);
            if (Math.Abs(_imageOpacity - clamped) > 0.001)
            {
                _imageOpacity = clamped;
                InvalidateWatermark();
            }
        }
    }

    /// <summary>
    /// Gets or sets the logical layer priority metadata (mirrors NaiveUI <c>z-index</c>; defaults to <c>10</c>).
    /// </summary>
    public int ZIndex
    {
        get => _zIndex;
        set => _zIndex = value;
    }

    /// <summary>
    /// Gets a value indicating whether the fullscreen overlay is currently mounted in a window's <see cref="OverlayLayer"/>.
    /// </summary>
    internal bool IsFullscreenOverlayMounted =>
        _fullscreenOverlay is not null
        && _overlayWindow is not null
        && _overlayWindow.OverlayLayer.Contains(_fullscreenOverlay);

    /// <summary>
    /// Configures <see cref="Text"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Watermark text content.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetText(string? text)
    {
        Text = text;
        return this;
    }

    /// <summary>
    /// Configures wrapped <see cref="ContentControl.Content"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Child content covered by the watermark.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark Body(Element? content)
    {
        Content = content;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Image"/> and optional sizing/opacity fluently.
    /// </summary>
    /// <param name="image">
    /// Raster watermark image.
    /// </param>
    /// <param name="width">
    /// Optional rendered width in DIPs.
    /// </param>
    /// <param name="height">
    /// Optional rendered height in DIPs.
    /// </param>
    /// <param name="opacity">
    /// Image opacity in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetImage(
        IImage? image,
        double? width = null,
        double? height = null,
        double opacity = 0.25
    )
    {
        Image = image;
        ImageWidth = width;
        ImageHeight = height;
        ImageOpacity = opacity;
        return this;
    }

    /// <summary>
    /// Configures a built-in vector <see cref="NaiveIconKind"/> watermark fluently.
    /// </summary>
    /// <param name="iconKind">
    /// Built-in vector icon kind.
    /// </param>
    /// <param name="size">
    /// Optional square icon size in DIPs.
    /// </param>
    /// <param name="opacity">
    /// Opacity multiplier in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetIcon(NaiveIconKind iconKind, double? size = null, double opacity = 1.0)
    {
        IconKind = iconKind;
        if (size.HasValue)
        {
            ImageWidth = size.Value;
            ImageHeight = size.Value;
        }

        ImageOpacity = opacity;
        return this;
    }

    /// <summary>
    /// Configures a custom SVG path vector watermark fluently.
    /// </summary>
    /// <param name="pathData">
    /// SVG path string normalized to a 24×24 view-box.
    /// </param>
    /// <param name="size">
    /// Optional square icon size in DIPs.
    /// </param>
    /// <param name="opacity">
    /// Opacity multiplier in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetIconPath(string? pathData, double? size = null, double opacity = 1.0)
    {
        IconPathData = pathData;
        if (size.HasValue)
        {
            ImageWidth = size.Value;
            ImageHeight = size.Value;
        }

        ImageOpacity = opacity;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TileWidth"/> and <see cref="TileHeight"/> fluently.
    /// </summary>
    /// <param name="width">
    /// Tile cell width in DIPs.
    /// </param>
    /// <param name="height">
    /// Tile cell height in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetTileSize(double width, double height)
    {
        TileWidth = width;
        TileHeight = height;
        return this;
    }

    /// <summary>
    /// Configures <see cref="XGap"/> and <see cref="YGap"/> fluently.
    /// </summary>
    /// <param name="xGap">
    /// Additional horizontal gap in DIPs.
    /// </param>
    /// <param name="yGap">
    /// Additional vertical gap in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetGap(double xGap, double yGap)
    {
        XGap = xGap;
        YGap = yGap;
        return this;
    }

    /// <summary>
    /// Configures <see cref="XOffset"/> and <see cref="YOffset"/> fluently.
    /// </summary>
    /// <param name="xOffset">
    /// Horizontal tile offset in DIPs.
    /// </param>
    /// <param name="yOffset">
    /// Vertical tile offset in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetOffset(double xOffset, double yOffset)
    {
        XOffset = xOffset;
        YOffset = yOffset;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Rotate"/> (per-tile angle in degrees) fluently.
    /// </summary>
    /// <param name="degrees">
    /// Rotation angle in degrees.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetRotate(double degrees)
    {
        Rotate = degrees;
        return this;
    }

    /// <summary>
    /// Configures <see cref="GlobalRotate"/> (layer rotation angle in degrees) fluently.
    /// </summary>
    /// <param name="degrees">
    /// Global layer rotation angle in degrees.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetGlobalRotate(double degrees)
    {
        GlobalRotate = degrees;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Cross"/> fluently.
    /// </summary>
    /// <param name="cross">
    /// Whether to stagger alternate rows into a diagonal cross grid.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetCross(bool cross = true)
    {
        Cross = cross;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Fullscreen"/> fluently, optionally specifying an explicit target <see cref="Window"/>.
    /// </summary>
    /// <param name="fullscreen">
    /// Whether to display across the full window viewport.
    /// </param>
    /// <param name="hostWindow">
    /// Optional explicit window whose <see cref="OverlayLayer"/> hosts the fullscreen watermark.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetFullscreen(bool fullscreen = true, Window? hostWindow = null)
    {
        if (hostWindow is not null)
        {
            _explicitHostWindow = hostWindow;
        }

        Fullscreen = fullscreen;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Debug"/> fluently.
    /// </summary>
    /// <param name="debug">
    /// Whether to draw debug tile cell borders and anchor crosshairs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetDebug(bool debug = true)
    {
        Debug = debug;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Show"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether the watermark is visible.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetShow(bool show)
    {
        Show = show;
        return this;
    }

    /// <summary>
    /// Configures watermark typography properties fluently.
    /// </summary>
    /// <param name="fontSize">
    /// Font size in DIPs.
    /// </param>
    /// <param name="lineHeight">
    /// Optional multi-line height in DIPs.
    /// </param>
    /// <param name="fontWeight">
    /// Optional font weight.
    /// </param>
    /// <param name="fontStyle">
    /// Optional font style.
    /// </param>
    /// <param name="fontColor">
    /// Optional foreground color override.
    /// </param>
    /// <param name="textAlign">
    /// Optional multi-line text alignment.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveWatermark"/> instance.
    /// </returns>
    public NaiveWatermark SetFont(
        double? fontSize = null,
        double? lineHeight = null,
        FontWeight? fontWeight = null,
        FontStyle? fontStyle = null,
        Color? fontColor = null,
        TextAlignment? textAlign = null
    )
    {
        if (fontSize.HasValue)
        {
            WatermarkFontSize = fontSize.Value;
        }

        if (lineHeight.HasValue)
        {
            LineHeight = lineHeight.Value;
        }

        if (fontWeight.HasValue)
        {
            WatermarkFontWeight = fontWeight.Value;
        }

        if (fontStyle.HasValue)
        {
            WatermarkFontStyle = fontStyle.Value;
        }

        if (fontColor.HasValue)
        {
            FontColor = fontColor.Value;
        }

        if (textAlign.HasValue)
        {
            TextAlign = textAlign.Value;
        }

        return this;
    }

    /// <summary>
    /// Splits <see cref="Text"/> into logical lines, caching the result until <see cref="Text"/> changes.
    /// </summary>
    /// <returns>
    /// Array of text lines, or an empty array when <see cref="Text"/> is empty.
    /// </returns>
    internal string[] GetLines()
    {
        if (string.Equals(_cachedLinesSource, _text, StringComparison.Ordinal))
        {
            return _cachedLines;
        }

        _cachedLinesSource = _text;
        _cachedLines = string.IsNullOrEmpty(_text)
            ? []
            : _text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        return _cachedLines;
    }

    /// <summary>
    /// Computes the resolved effective horizontal and vertical tile steps in DIPs.
    /// </summary>
    /// <returns>
    /// Tuple of <c>(StepX, StepY)</c> guaranteed to be at least <see cref="MinTileDimension"/>.
    /// </returns>
    internal (double StepX, double StepY) ResolveTileSteps() =>
        (
            Math.Max(MinTileDimension, _tileWidth + _xGap),
            Math.Max(MinTileDimension, _tileHeight + _yGap)
        );

    /// <summary>
    /// Resolves the theme-aware watermark foreground color when <see cref="FontColor"/> is <c>null</c>.
    /// </summary>
    /// <param name="theme">
    /// Active theme used to resolve Light/Dark default contrast.
    /// </param>
    /// <returns>
    /// Resolved watermark color.
    /// </returns>
    internal Color ResolveForegroundColor(Theme? theme)
    {
        if (_fontColor.HasValue)
        {
            return _fontColor.Value;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        return palette.IsDark
            ? Color.FromArgb(44, 210, 210, 224)
            : Color.FromArgb(52, 128, 128, 128);
    }

    /// <summary>
    /// Renders the tiled watermark pattern across <paramref name="targetRect"/> using native transforms and clipping.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="theme">
    /// Active theme for resolving default Light/Dark watermark contrast.
    /// </param>
    /// <param name="factory">
    /// Active graphics factory for text shaping.
    /// </param>
    /// <param name="dpi">
    /// Current window DPI value.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline <see cref="TextRunStyle"/> inherited from the rendering host control.
    /// </param>
    /// <param name="drawOwner">
    /// Logical owner object passed to <see cref="TextDrawOptions"/>.
    /// </param>
    /// <param name="targetRect">
    /// Surface-space rectangle to fill and clip with the watermark pattern.
    /// </param>
    internal void RenderWatermarkPattern(
        IGraphicsContext context,
        Theme theme,
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        object drawOwner,
        Rect targetRect
    )
    {
        if (!_show || targetRect.Width <= 0.0 || targetRect.Height <= 0.0)
        {
            return;
        }

        string[] lines = GetLines();
        bool hasImage = _image is not null;
        bool hasIcon =
            !hasImage
            && (_iconKind != NaiveIconKind.None || !string.IsNullOrWhiteSpace(_iconPathData));
        bool hasText = !hasImage && lines.Length > 0;
        if (!hasImage && !hasIcon && !hasText && !_debug)
        {
            return;
        }

        Color fgColor = ResolveForegroundColor(theme);
        (double stepX, double stepY) = ResolveTileSteps();
        double cellW = Math.Max(MinTileDimension, _tileWidth);
        double cellH = Math.Max(MinTileDimension, _tileHeight);
        double tileRotateRad = _rotate * (Math.PI / 180.0);
        double globalRotateRad = _globalRotate * (Math.PI / 180.0);

        // Pre-shape text lines once per frame so tiling reuses immutable ITextLayout instances at high FPS.
        ITextLayout[]? shapedLines = null;
        double textBlockW = 0.0;
        double textBlockH = 0.0;
        double lineStep = _lineHeight
            ?? Math.Max(_watermarkFontSize, Math.Ceiling(_watermarkFontSize * 1.35));
        if (hasText)
        {
            shapedLines = BuildLineLayouts(factory, dpi, in baseStyle, lines, out textBlockW);
            textBlockH = shapedLines.Length * lineStep;
        }

        // Resolve optional image/icon display size once per frame.
        (double graphicW, double graphicH) = ResolveGraphicSize(cellW, cellH, hasImage, hasIcon);

        context.Save();
        context.SetClip(targetRect);
        try
        {
            double tileRegionW;
            double tileRegionH;

            if (Math.Abs(globalRotateRad) > 0.0001)
            {
                // Expand the tiled canvas to the bounding diagonal so rotated corners never leave bare triangles.
                double diag = Math.Sqrt(
                    targetRect.Width * targetRect.Width + targetRect.Height * targetRect.Height
                );
                double cx = targetRect.X + targetRect.Width * 0.5;
                double cy = targetRect.Y + targetRect.Height * 0.5;
                context.Translate(cx, cy);
                context.Rotate(globalRotateRad);
                context.Translate(-diag * 0.5, -diag * 0.5);
                tileRegionW = diag;
                tileRegionH = diag;
            }
            else
            {
                context.Translate(targetRect.X, targetRect.Y);
                tileRegionW = targetRect.Width;
                tileRegionH = targetRect.Height;
            }

            // Extend one cell past every edge so cross-staggering, offsets, and per-tile rotations stay seamless.
            int startCol = -1 - (int)Math.Ceiling(Math.Abs(_xOffset) / stepX);
            int startRow = -1 - (int)Math.Ceiling(Math.Abs(_yOffset) / stepY);
            int endCol =
                (int)Math.Ceiling(tileRegionW / stepX)
                + 1
                + (int)Math.Ceiling(Math.Abs(_xOffset) / stepX);
            int endRow =
                (int)Math.Ceiling(tileRegionH / stepY)
                + 1
                + (int)Math.Ceiling(Math.Abs(_yOffset) / stepY);

            Color debugStroke = Color.FromArgb(140, 239, 68, 68);
            int drawnTiles = 0;

            for (int row = startRow; row <= endRow && drawnTiles < MaxTileCount; row++)
            {
                double staggerX = _cross && ((row & 1) != 0) ? stepX * 0.5 : 0.0;
                double cellY = row * stepY;

                for (int col = startCol; col <= endCol && drawnTiles < MaxTileCount; col++)
                {
                    drawnTiles++;
                    double cellX = col * stepX + staggerX;
                    double anchorX = cellX + cellW * 0.5 + _xOffset;
                    double anchorY = cellY + cellH * 0.5 + _yOffset;

                    if (_debug)
                    {
                        context.DrawRectangle(
                            new Rect(cellX, cellY, cellW, cellH),
                            debugStroke,
                            1.0,
                            strokeInset: true
                        );
                        context.DrawLine(
                            new Point(anchorX - 4.0, anchorY),
                            new Point(anchorX + 4.0, anchorY),
                            debugStroke,
                            1.0
                        );
                        context.DrawLine(
                            new Point(anchorX, anchorY - 4.0),
                            new Point(anchorX, anchorY + 4.0),
                            debugStroke,
                            1.0
                        );
                    }

                    context.Save();
                    context.Translate(anchorX, anchorY);
                    if (Math.Abs(tileRotateRad) > 0.0001)
                    {
                        context.Rotate(tileRotateRad);
                    }

                    try
                    {
                        if (hasImage && _image is not null)
                        {
                            DrawImageMark(context, _image, graphicW, graphicH);
                        }
                        else if (hasIcon && shapedLines is not null)
                        {
                            DrawCombinedIconAndTextMark(
                                context,
                                drawOwner,
                                shapedLines,
                                textBlockW,
                                textBlockH,
                                lineStep,
                                graphicW,
                                graphicH,
                                fgColor
                            );
                        }
                        else if (hasIcon)
                        {
                            DrawVectorIconMark(context, graphicW, graphicH, fgColor);
                        }
                        else if (shapedLines is not null)
                        {
                            DrawTextMark(
                                context,
                                drawOwner,
                                shapedLines,
                                textBlockW,
                                textBlockH,
                                lineStep,
                                fgColor
                            );
                        }
                    }
                    finally
                    {
                        context.Restore();
                    }
                }
            }
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>
    /// Measures wrapped <see cref="ContentControl.Content"/> transparently (returning empty size when operating as a content-less fullscreen watermark).
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (Content is null && _fullscreen)
        {
            return Size.Empty;
        }

        return base.MeasureContent(availableSize);
    }

    /// <summary>
    /// Renders wrapped child content first, then overlays the clipped scoped watermark pattern when <see cref="Fullscreen"/> is <c>false</c>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        base.RenderSubtree(context);

        if (!_fullscreen && _show)
        {
            TextRunStyle baseStyle = GetTextRunStyle();
            RenderWatermarkPattern(
                context,
                Theme,
                GetGraphicsFactory(),
                GetDpi(),
                in baseStyle,
                this,
                Bounds
            );
        }
    }

    /// <summary>
    /// Preserves pointer pass-through to wrapped content beneath the watermark overlay.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Underlying hit element inside <see cref="ContentControl.Content"/>, or <c>null</c>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !Bounds.Contains(point))
        {
            return null;
        }

        return base.OnHitTest(point);
    }

    /// <summary>
    /// Mounts or unmounts the fullscreen <see cref="OverlayLayer"/> surface when attaching or detaching from a window.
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
        if (newRoot is null)
        {
            RemoveFullscreenOverlay();
        }
        else
        {
            SyncFullscreenOverlay();
        }
    }

    /// <summary>
    /// Repaints both scoped and fullscreen watermarks when Light/Dark theme changes.
    /// </summary>
    /// <param name="oldTheme">
    /// Previous theme.
    /// </param>
    /// <param name="newTheme">
    /// New active theme.
    /// </param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        InvalidateWatermark();
    }

    /// <summary>
    /// Detaches any mounted fullscreen overlay when the watermark control is disposed.
    /// </summary>
    protected override void OnDispose()
    {
        RemoveFullscreenOverlay();
        base.OnDispose();
    }

    /// <summary>
    /// Shapes each watermark text line once per frame using an immutable <see cref="TextRunStyle"/>.
    /// </summary>
    /// <param name="factory">
    /// Active graphics factory for text shaping.
    /// </param>
    /// <param name="dpi">
    /// Current window DPI value.
    /// </param>
    /// <param name="baseStyle">
    /// Baseline text run style inherited from the rendering host.
    /// </param>
    /// <param name="lines">
    /// Split text lines to shape.
    /// </param>
    /// <param name="maxLineWidth">
    /// Outputs the widest shaped line width in DIPs.
    /// </param>
    /// <returns>
    /// Array of shaped <see cref="ITextLayout"/> instances.
    /// </returns>
    private ITextLayout[] BuildLineLayouts(
        IGraphicsFactory factory,
        uint dpi,
        in TextRunStyle baseStyle,
        string[] lines,
        out double maxLineWidth
    )
    {
        TextRunStyle style = baseStyle with
        {
            FontFamily = string.IsNullOrWhiteSpace(_watermarkFontFamily)
                ? baseStyle.FontFamily
                : _watermarkFontFamily,
            FontSize = _watermarkFontSize,
            Weight = _watermarkFontWeight,
            Italic = _watermarkFontStyle == FontStyle.Italic,
        };

        ITextLayout[] layouts = new ITextLayout[lines.Length];
        double widest = 0.0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            TextLayoutRequest request = new()
            {
                Text = line.AsMemory(),
                Dpi = dpi,
                DefaultStyle = style,
                Paragraph = new TextParagraphStyle
                {
                    MaxWidth = double.PositiveInfinity,
                    MaxHeight = double.PositiveInfinity,
                    Wrapping = TextWrapping.NoWrap,
                    Trimming = TextTrimming.None,
                    Alignment = TextAlignment.Left,
                },
                Transient = true,
            };

            ITextLayout layout = factory.TextEngine.GetOrCreateLayout(
                request,
                TextLayoutCachePolicy.Content,
                owner: null
            );
            layouts[i] = layout;
            if (layout.MeasuredSize.Width > widest)
            {
                widest = layout.MeasuredSize.Width;
            }
        }

        maxLineWidth = widest;
        return layouts;
    }

    /// <summary>
    /// Draws a raster image mark centered at the current transformed origin with <see cref="ImageOpacity"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="image">
    /// Image to draw.
    /// </param>
    /// <param name="width">
    /// Target width in DIPs.
    /// </param>
    /// <param name="height">
    /// Target height in DIPs.
    /// </param>
    private void DrawImageMark(IGraphicsContext context, IImage image, double width, double height)
    {
        if (width <= 0.0 || height <= 0.0 || _imageOpacity <= 0.001)
        {
            return;
        }

        Rect dest = new(-width * 0.5, -height * 0.5, width, height);
        if (_imageOpacity < 0.999)
        {
            context.BeginOpacity(_imageOpacity);
            try
            {
                context.DrawImage(image, dest);
            }
            finally
            {
                context.EndOpacity();
            }
        }
        else
        {
            context.DrawImage(image, dest);
        }
    }

    /// <summary>
    /// Draws a vector icon mark centered at the current transformed origin.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="width">
    /// Target width in DIPs.
    /// </param>
    /// <param name="height">
    /// Target height in DIPs.
    /// </param>
    /// <param name="color">
    /// Resolved base foreground color.
    /// </param>
    private void DrawVectorIconMark(
        IGraphicsContext context,
        double width,
        double height,
        Color color
    )
    {
        if (width <= 0.0 || height <= 0.0 || _imageOpacity <= 0.001)
        {
            return;
        }

        Color effectiveColor = color.WithAlpha(
            (byte)Math.Clamp(Math.Round(color.A * _imageOpacity), 0.0, 255.0)
        );
        Rect dest = new(-width * 0.5, -height * 0.5, width, height);

        if (!string.IsNullOrWhiteSpace(_iconPathData))
        {
            NaiveIcons.Draw(context, _iconPathData, dest, effectiveColor);
        }
        else if (_iconKind != NaiveIconKind.None)
        {
            NaiveIcons.Draw(context, _iconKind, dest, effectiveColor);
        }
    }

    /// <summary>
    /// Draws a combined vector icon + multi-line text watermark centered horizontally around the origin.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="drawOwner">
    /// Logical owner for text draw options.
    /// </param>
    /// <param name="layouts">
    /// Pre-shaped text line layouts.
    /// </param>
    /// <param name="textBlockW">
    /// Widest line width in DIPs.
    /// </param>
    /// <param name="textBlockH">
    /// Total stacked text block height in DIPs.
    /// </param>
    /// <param name="lineStep">
    /// Vertical spacing per line in DIPs.
    /// </param>
    /// <param name="iconW">
    /// Icon width in DIPs.
    /// </param>
    /// <param name="iconH">
    /// Icon height in DIPs.
    /// </param>
    /// <param name="color">
    /// Resolved foreground color.
    /// </param>
    private void DrawCombinedIconAndTextMark(
        IGraphicsContext context,
        object drawOwner,
        ITextLayout[] layouts,
        double textBlockW,
        double textBlockH,
        double lineStep,
        double iconW,
        double iconH,
        Color color
    )
    {
        const double gap = 6.0;
        double totalW = iconW + gap + textBlockW;
        double startX = -totalW * 0.5;

        Color iconColor = color.WithAlpha(
            (byte)Math.Clamp(Math.Round(color.A * _imageOpacity), 0.0, 255.0)
        );
        Rect iconRect = new(startX, -iconH * 0.5, iconW, iconH);
        if (!string.IsNullOrWhiteSpace(_iconPathData))
        {
            NaiveIcons.Draw(context, _iconPathData, iconRect, iconColor);
        }
        else if (_iconKind != NaiveIconKind.None)
        {
            NaiveIcons.Draw(context, _iconKind, iconRect, iconColor);
        }

        context.Save();
        context.Translate(startX + iconW + gap + textBlockW * 0.5, 0.0);
        try
        {
            DrawTextMark(context, drawOwner, layouts, textBlockW, textBlockH, lineStep, color);
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>
    /// Draws one or more pre-shaped watermark text lines centered at the current transformed origin.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="drawOwner">
    /// Logical owner for text draw options.
    /// </param>
    /// <param name="layouts">
    /// Pre-shaped line layouts.
    /// </param>
    /// <param name="blockWidth">
    /// Widest line width in DIPs.
    /// </param>
    /// <param name="blockHeight">
    /// Total text block height in DIPs.
    /// </param>
    /// <param name="lineStep">
    /// Vertical line step in DIPs.
    /// </param>
    /// <param name="color">
    /// Foreground text color.
    /// </param>
    private void DrawTextMark(
        IGraphicsContext context,
        object drawOwner,
        ITextLayout[] layouts,
        double blockWidth,
        double blockHeight,
        double lineStep,
        Color color
    )
    {
        TextDrawOptions options = new(
            color,
            ReadOnlyMemory<TextPaintSpan>.Empty,
            ReadOnlyMemory<TextOverlay>.Empty,
            drawOwner,
            true
        );

        double startY = -blockHeight * 0.5;
        for (int i = 0; i < layouts.Length; i++)
        {
            ITextLayout layout = layouts[i];
            double lineW = layout.MeasuredSize.Width;
            double lineH =
                layout.ContentHeight > 0.0 ? layout.ContentHeight : layout.MeasuredSize.Height;

            double x = _textAlign switch
            {
                TextAlignment.Left => -blockWidth * 0.5,
                TextAlignment.Right => blockWidth * 0.5 - lineW,
                _ => -lineW * 0.5,
            };
            double y = startY + i * lineStep + (lineStep - lineH) * 0.5;

            context.Text.Draw(layout, new Point(x, y), in options);
        }
    }

    /// <summary>
    /// Resolves rendered width and height for raster images or vector icon watermarks.
    /// </summary>
    /// <param name="cellW">
    /// Tile cell width in DIPs.
    /// </param>
    /// <param name="cellH">
    /// Tile cell height in DIPs.
    /// </param>
    /// <param name="hasImage">
    /// Whether a raster <see cref="Image"/> is set.
    /// </param>
    /// <param name="hasIcon">
    /// Whether a vector icon is set.
    /// </param>
    /// <returns>
    /// Resolved <c>(Width, Height)</c> pair in DIPs.
    /// </returns>
    private (double Width, double Height) ResolveGraphicSize(
        double cellW,
        double cellH,
        bool hasImage,
        bool hasIcon
    )
    {
        if (hasImage && _image is not null)
        {
            double naturalW = _image.PixelWidth > 0 ? _image.PixelWidth : 64.0;
            double naturalH = _image.PixelHeight > 0 ? _image.PixelHeight : 64.0;

            if (_imageWidth.HasValue && _imageHeight.HasValue)
            {
                return (_imageWidth.Value, _imageHeight.Value);
            }

            if (_imageWidth.HasValue)
            {
                return (_imageWidth.Value, _imageWidth.Value * (naturalH / naturalW));
            }

            if (_imageHeight.HasValue)
            {
                return (_imageHeight.Value * (naturalW / naturalH), _imageHeight.Value);
            }

            double maxW = Math.Min(cellW * 0.6, naturalW);
            double scale = Math.Min(maxW / naturalW, Math.Min(cellH * 0.6, naturalH) / naturalH);
            return (naturalW * scale, naturalH * scale);
        }

        if (hasIcon)
        {
            double defaultSide = string.IsNullOrEmpty(_text)
                ? 28.0
                : Math.Max(16.0, _watermarkFontSize + 2.0);
            return (_imageWidth ?? defaultSide, _imageHeight ?? defaultSide);
        }

        return (0.0, 0.0);
    }

    /// <summary>
    /// Mounts or removes <see cref="_fullscreenOverlay"/> in the owning window's <see cref="OverlayLayer"/> according to <see cref="Fullscreen"/> and <see cref="Show"/>.
    /// </summary>
    private void SyncFullscreenOverlay()
    {
        if (!_fullscreen || !_show)
        {
            RemoveFullscreenOverlay();
            return;
        }

        Window? targetWindow = _explicitHostWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (targetWindow is null)
        {
            return;
        }

        if (!ReferenceEquals(_overlayWindow, targetWindow))
        {
            RemoveFullscreenOverlay();
            _overlayWindow = targetWindow;
        }

        _fullscreenOverlay ??= new NaiveWatermarkOverlay(this);
        if (!targetWindow.OverlayLayer.Contains(_fullscreenOverlay))
        {
            targetWindow.OverlayLayer.Add(_fullscreenOverlay);
        }

        _fullscreenOverlay.InvalidateVisual();
    }

    /// <summary>
    /// Removes any active fullscreen watermark overlay from its hosting <see cref="OverlayLayer"/>.
    /// </summary>
    private void RemoveFullscreenOverlay()
    {
        if (_fullscreenOverlay is not null && _overlayWindow is not null)
        {
            if (_overlayWindow.OverlayLayer.Contains(_fullscreenOverlay))
            {
                _overlayWindow.OverlayLayer.Remove(_fullscreenOverlay);
            }
        }

        _fullscreenOverlay = null;
        _overlayWindow = null;
    }

    /// <summary>
    /// Invalidates both the local scoped watermark surface and any mounted fullscreen overlay surface.
    /// </summary>
    private void InvalidateWatermark()
    {
        InvalidateVisual();
        _fullscreenOverlay?.InvalidateVisual();
    }

    /// <summary>
    /// Full-window click-through overlay element mounted in <see cref="Window.OverlayLayer"/> when <see cref="Fullscreen"/> is <c>true</c>.
    /// </summary>
    private sealed class NaiveWatermarkOverlay : Control
    {
        /// <summary>
        /// Owning <see cref="NaiveWatermark"/> supplying pattern configuration and renderer.
        /// </summary>
        private readonly NaiveWatermark _owner;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveWatermarkOverlay"/> class.
        /// </summary>
        /// <param name="owner">
        /// Owning watermark control.
        /// </param>
        public NaiveWatermarkOverlay(NaiveWatermark owner)
        {
            _owner = owner;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            IsHitTestVisible = false;
            Focusable = false;
        }

        /// <summary>
        /// Stretches to fill the entire <see cref="OverlayLayer"/> viewport.
        /// </summary>
        /// <param name="availableSize">
        /// Available overlay bounds from <see cref="Window.OverlayLayer"/>.
        /// </param>
        /// <returns>
        /// Full viewport size in DIPs.
        /// </returns>
        protected override Size MeasureContent(Size availableSize)
        {
            double w = double.IsInfinity(availableSize.Width) ? 0.0 : availableSize.Width;
            double h = double.IsInfinity(availableSize.Height) ? 0.0 : availableSize.Height;
            return new Size(w, h);
        }

        /// <summary>
        /// Never intercepts pointer events so all controls beneath the fullscreen watermark stay fully interactive.
        /// </summary>
        /// <param name="point">
        /// Pointer coordinates in window space.
        /// </param>
        /// <returns>
        /// Always <c>null</c>.
        /// </returns>
        protected override UIElement? OnHitTest(Point point) => null;

        /// <summary>
        /// Renders the owning <see cref="NaiveWatermark"/> pattern across the entire overlay viewport.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            TextRunStyle baseStyle = GetTextRunStyle();
            _owner.RenderWatermarkPattern(
                context,
                Theme,
                GetGraphicsFactory(),
                GetDpi(),
                in baseStyle,
                this,
                Bounds
            );
        }
    }
}
