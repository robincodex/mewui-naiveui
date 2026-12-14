using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specifies how <see cref="NaiveImage"/> fits its source bitmap inside its layout bounds (mirrors CSS <c>object-fit</c>).
/// </summary>
public enum NaiveImageFit
{
    /// <summary>
    /// Scales the image uniformly so the entire image fits inside the bounds with possible letterboxing.
    /// </summary>
    Contain,

    /// <summary>
    /// Scales the image uniformly to fill the bounds completely, clipping any overflow.
    /// </summary>
    Cover,

    /// <summary>
    /// Stretches the image non-uniformly to match the bounds exactly.
    /// </summary>
    Fill,

    /// <summary>
    /// Renders the image at its natural pixel dimensions centered inside the bounds.
    /// </summary>
    None,

    /// <summary>
    /// Renders at natural dimensions unless the image is larger than the bounds, in which case behaves like <see cref="Contain"/>.
    /// </summary>
    ScaleDown,
}

/// <summary>
/// NaiveUI image display control matching <c>n-image</c> with <see cref="NaiveImageFit"/> modes,
/// fallback/placeholder/error states, and an interactive fullscreen lightbox preview with zoom,
/// rotate, flip, pan, and <see cref="NaiveImageGroup"/> gallery navigation.
/// </summary>
/// <remarks>
/// Supports MewUI <see cref="IImageSource"/> (from files, byte arrays, resources, or procedural BGRA buffers),
/// direct <see cref="IImage"/> instances, and local file paths via <see cref="Src"/>.
/// </remarks>
public class NaiveImage : UserControl
{
    /// <summary>
    /// Default fallback square size in DIPs when no explicit dimensions or source size are available.
    /// </summary>
    private const double DefaultFallbackSize = 120.0;

    /// <summary>
    /// Backing field for <see cref="Source"/>.
    /// </summary>
    private IImageSource? _source;

    /// <summary>
    /// Backing field for <see cref="PreviewSource"/>.
    /// </summary>
    private IImageSource? _previewSource;

    /// <summary>
    /// Backing field for <see cref="FallbackSource"/>.
    /// </summary>
    private IImageSource? _fallbackSource;

    /// <summary>
    /// Backing field for <see cref="DirectImage"/>.
    /// </summary>
    private IImage? _directImage;

    /// <summary>
    /// Cached GPU <see cref="IImage"/> created from the active <see cref="IImageSource"/>.
    /// </summary>
    private IImage? _cachedImage;

    /// <summary>
    /// Source object for which <see cref="_cachedImage"/> was created.
    /// </summary>
    private IImageSource? _cachedForSource;

    /// <summary>
    /// Graphics factory that created <see cref="_cachedImage"/>.
    /// </summary>
    private IGraphicsFactory? _cachedForFactory;

    /// <summary>
    /// Backing field for <see cref="Src"/>.
    /// </summary>
    private string? _src;

    /// <summary>
    /// Backing field for <see cref="Alt"/>.
    /// </summary>
    private string? _alt;

    /// <summary>
    /// Backing field for <see cref="ObjectFit"/>.
    /// </summary>
    private NaiveImageFit _objectFit = NaiveImageFit.Contain;

    /// <summary>
    /// Backing field for <see cref="ImageWidth"/>.
    /// </summary>
    private double? _imageWidth;

    /// <summary>
    /// Backing field for <see cref="ImageHeight"/>.
    /// </summary>
    private double? _imageHeight;

    /// <summary>
    /// Backing field for <see cref="PreviewDisabled"/>.
    /// </summary>
    private bool _previewDisabled;

    /// <summary>
    /// Backing field for <see cref="ShowToolbar"/>.
    /// </summary>
    private bool _showToolbar = true;

    /// <summary>
    /// Backing field for <see cref="ShowToolbarTooltip"/>.
    /// </summary>
    private bool _showToolbarTooltip;

    /// <summary>
    /// Backing field for <see cref="HasError"/>.
    /// </summary>
    private bool _hasError;

    /// <summary>
    /// Backing field for <see cref="PlaceholderContent"/>.
    /// </summary>
    private Element? _placeholderContent;

    /// <summary>
    /// Backing field for <see cref="ErrorContent"/>.
    /// </summary>
    private Element? _errorContent;

    /// <summary>
    /// Optional owning <see cref="NaiveImageGroup"/> coordinating multi-image lightbox navigation.
    /// </summary>
    private NaiveImageGroup? _ownerGroup;

    /// <summary>
    /// Tracks whether this control is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Occurs when an image source decodes and prepares successfully.
    /// </summary>
    public event Action? Loaded;

    /// <summary>
    /// Occurs when loading or decoding the primary image source fails.
    /// </summary>
    public event Action<Exception?>? LoadFailed;

    /// <summary>
    /// Occurs when the fullscreen lightbox preview opens for this image.
    /// </summary>
    public event Action? PreviewOpened;

    /// <summary>
    /// Occurs when the fullscreen lightbox preview closes.
    /// </summary>
    public event Action? PreviewClosed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveImage"/> class.
    /// </summary>
    public NaiveImage()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveImage"/> class with an <see cref="IImageSource"/>.
    /// </summary>
    /// <param name="source">
    /// Primary image source.
    /// </param>
    /// <param name="width">
    /// Optional target display width in DIPs.
    /// </param>
    /// <param name="height">
    /// Optional target display height in DIPs.
    /// </param>
    public NaiveImage(IImageSource? source, double? width = null, double? height = null)
        : this()
    {
        _source = source;
        _imageWidth = width;
        _imageHeight = height;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveImage"/> class from a local file path.
    /// </summary>
    /// <param name="src">
    /// Local image file path.
    /// </param>
    /// <param name="width">
    /// Optional target display width in DIPs.
    /// </param>
    /// <param name="height">
    /// Optional target display height in DIPs.
    /// </param>
    public NaiveImage(string? src, double? width = null, double? height = null)
        : this()
    {
        _imageWidth = width;
        _imageHeight = height;
        Src = src;
    }

    /// <summary>
    /// Gets or sets the primary <see cref="IImageSource"/>.
    /// </summary>
    public IImageSource? Source
    {
        get => _source;
        set
        {
            if (!ReferenceEquals(_source, value))
            {
                _source = value;
                _hasError = false;
                InvalidateCachedImage();
                SyncSlotContent();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional pre-created <see cref="IImage"/> rendered directly.
    /// </summary>
    public IImage? DirectImage
    {
        get => _directImage;
        set
        {
            if (!ReferenceEquals(_directImage, value))
            {
                _directImage = value;
                _hasError = false;
                SyncSlotContent();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a local image file path loaded via <see cref="ImageSource.FromFile(string)"/> (mirrors <c>src</c>).
    /// </summary>
    public string? Src
    {
        get => _src;
        set
        {
            if (string.Equals(_src, value, StringComparison.Ordinal))
            {
                return;
            }

            _src = value;
            _hasError = false;
            InvalidateCachedImage();

            if (string.IsNullOrWhiteSpace(value))
            {
                _source = null;
            }
            else
            {
                try
                {
                    if (!File.Exists(value))
                    {
                        _source = null;
                        _hasError = true;
                        LoadFailed?.Invoke(
                            new FileNotFoundException("Image file not found.", value)
                        );
                    }
                    else
                    {
                        _source = ImageSource.FromFile(value);
                    }
                }
                catch (Exception ex)
                {
                    _source = null;
                    _hasError = true;
                    LoadFailed?.Invoke(ex);
                }
            }

            SyncSlotContent();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional higher-resolution source used when opening the fullscreen preview lightbox (mirrors <c>preview-src</c>).
    /// </summary>
    public IImageSource? PreviewSource
    {
        get => _previewSource;
        set => _previewSource = value;
    }

    /// <summary>
    /// Gets or sets an optional fallback image source rendered when the primary source fails (mirrors <c>fallback-src</c>).
    /// </summary>
    public IImageSource? FallbackSource
    {
        get => _fallbackSource;
        set
        {
            if (!ReferenceEquals(_fallbackSource, value))
            {
                _fallbackSource = value;
                InvalidateCachedImage();
                SyncSlotContent();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets alternative descriptive text displayed in the preview caption and error fallback (mirrors <c>alt</c>).
    /// </summary>
    public string? Alt
    {
        get => _alt;
        set
        {
            if (!string.Equals(_alt, value, StringComparison.Ordinal))
            {
                _alt = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the image scaling/cropping mode (mirrors <c>object-fit</c>).
    /// </summary>
    public NaiveImageFit ObjectFit
    {
        get => _objectFit;
        set
        {
            if (_objectFit != value)
            {
                _objectFit = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit display width in DIPs (mirrors <c>width</c>).
    /// </summary>
    public double? ImageWidth
    {
        get => _imageWidth;
        set
        {
            if (_imageWidth != value)
            {
                _imageWidth = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the explicit display height in DIPs (mirrors <c>height</c>).
    /// </summary>
    public double? ImageHeight
    {
        get => _imageHeight;
        set
        {
            if (_imageHeight != value)
            {
                _imageHeight = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether clicking the image to open the fullscreen preview is disabled (mirrors <c>preview-disabled</c>).
    /// </summary>
    public bool PreviewDisabled
    {
        get => _previewDisabled;
        set
        {
            if (_previewDisabled != value)
            {
                _previewDisabled = value;
                UpdateCursor();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the floating action toolbar is shown in the fullscreen preview (mirrors <c>show-toolbar</c>).
    /// </summary>
    public bool ShowToolbar
    {
        get => _showToolbar;
        set => _showToolbar = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether toolbar hover captions are displayed in the fullscreen preview (mirrors <c>show-toolbar-tooltip</c>).
    /// </summary>
    public bool ShowToolbarTooltip
    {
        get => _showToolbarTooltip;
        set => _showToolbarTooltip = value;
    }

    /// <summary>
    /// Gets or sets an optional placeholder element displayed when no source is assigned (mirrors <c>#placeholder</c>).
    /// </summary>
    public Element? PlaceholderContent
    {
        get => _placeholderContent;
        set
        {
            if (!ReferenceEquals(_placeholderContent, value))
            {
                _placeholderContent = value;
                SyncSlotContent();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom error element displayed when loading fails and no <see cref="FallbackSource"/> is set (mirrors <c>#error</c>).
    /// </summary>
    public Element? ErrorContent
    {
        get => _errorContent;
        set
        {
            if (!ReferenceEquals(_errorContent, value))
            {
                _errorContent = value;
                SyncSlotContent();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether loading the primary source failed.
    /// </summary>
    public bool HasError => _hasError;

    /// <summary>
    /// Configures <see cref="ObjectFit"/> fluently.
    /// </summary>
    /// <param name="fit">
    /// Desired image fit mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetFit(NaiveImageFit fit)
    {
        ObjectFit = fit;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ImageWidth"/> and <see cref="ImageHeight"/> fluently.
    /// </summary>
    /// <param name="width">
    /// Display width in DIPs.
    /// </param>
    /// <param name="height">
    /// Display height in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetSize(double? width, double? height = null)
    {
        ImageWidth = width;
        ImageHeight = height ?? width;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CornerRadius"/> fluently.
    /// </summary>
    /// <param name="radius">
    /// Corner radius in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetCornerRadius(double radius)
    {
        CornerRadius = radius;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PreviewSource"/> fluently.
    /// </summary>
    /// <param name="previewSource">
    /// High-resolution preview image source.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetPreviewSource(IImageSource? previewSource)
    {
        PreviewSource = previewSource;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FallbackSource"/> fluently.
    /// </summary>
    /// <param name="fallbackSource">
    /// Fallback image source used on load error.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetFallbackSource(IImageSource? fallbackSource)
    {
        FallbackSource = fallbackSource;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Alt"/> fluently.
    /// </summary>
    /// <param name="alt">
    /// Alternative caption text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetAlt(string? alt)
    {
        Alt = alt;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PreviewDisabled"/> fluently.
    /// </summary>
    /// <param name="disabled">
    /// Whether click-to-preview is disabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetPreviewDisabled(bool disabled = true)
    {
        PreviewDisabled = disabled;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowToolbar"/> and <see cref="ShowToolbarTooltip"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the floating preview toolbar.
    /// </param>
    /// <param name="showTooltip">
    /// Whether to display button hover labels.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetShowToolbar(bool show, bool showTooltip = false)
    {
        ShowToolbar = show;
        ShowToolbarTooltip = showTooltip;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PlaceholderContent"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetPlaceholder(Element? placeholder)
    {
        PlaceholderContent = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ErrorContent"/> fluently.
    /// </summary>
    /// <param name="errorContent">
    /// Custom error fallback element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImage"/> instance.
    /// </returns>
    public NaiveImage SetErrorContent(Element? errorContent)
    {
        ErrorContent = errorContent;
        return this;
    }

    /// <summary>
    /// Opens the fullscreen lightbox preview for this image (or its owning <see cref="NaiveImageGroup"/>).
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit owner window.
    /// </param>
    public void ShowPreview(Window? explicitWindow = null)
    {
        if (!CanPreview())
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        if (_ownerGroup is not null)
        {
            _ownerGroup.OpenPreviewAt(this, window);
            return;
        }

        IReadOnlyList<NaiveImage> single = [this];
        NaiveImagePreviewOverlay.Show(
            window,
            single,
            startIndex: 0,
            showToolbar: _showToolbar,
            showToolbarTooltip: _showToolbarTooltip,
            onPrev: null,
            onNext: null,
            onOpened: () => PreviewOpened?.Invoke(),
            onClosed: () => PreviewClosed?.Invoke()
        );
    }

    /// <summary>
    /// Computes the destination draw rectangle for an image of size <c>(srcW, srcH)</c> inside <paramref name="bounds"/> according to <paramref name="fit"/>.
    /// </summary>
    /// <param name="bounds">
    /// Available viewport rectangle.
    /// </param>
    /// <param name="srcW">
    /// Natural image width.
    /// </param>
    /// <param name="srcH">
    /// Natural image height.
    /// </param>
    /// <param name="fit">
    /// Object-fit mode.
    /// </param>
    /// <returns>
    /// Computed destination draw rectangle in DIPs.
    /// </returns>
    internal static Rect ComputeFitRect(Rect bounds, double srcW, double srcH, NaiveImageFit fit)
    {
        if (bounds.Width <= 0.0 || bounds.Height <= 0.0 || srcW <= 0.0 || srcH <= 0.0)
        {
            return bounds;
        }

        if (fit == NaiveImageFit.Fill)
        {
            return bounds;
        }

        double scale = fit switch
        {
            NaiveImageFit.Contain => Math.Min(bounds.Width / srcW, bounds.Height / srcH),
            NaiveImageFit.Cover => Math.Max(bounds.Width / srcW, bounds.Height / srcH),
            NaiveImageFit.None => 1.0,
            NaiveImageFit.ScaleDown => Math.Min(
                1.0,
                Math.Min(bounds.Width / srcW, bounds.Height / srcH)
            ),
            _ => 1.0,
        };

        double drawW = srcW * scale;
        double drawH = srcH * scale;
        double x = bounds.X + (bounds.Width - drawW) * 0.5;
        double y = bounds.Y + (bounds.Height - drawH) * 0.5;
        return new Rect(x, y, drawW, drawH);
    }

    /// <summary>
    /// Associates this image with an owning <see cref="NaiveImageGroup"/>.
    /// </summary>
    /// <param name="group">
    /// Parent image group, or <c>null</c> to detach.
    /// </param>
    internal void AttachToGroup(NaiveImageGroup? group)
    {
        _ownerGroup = group;
        UpdateCursor();
    }

    /// <summary>
    /// Raises <see cref="PreviewOpened"/> from group-coordinated lightbox launches.
    /// </summary>
    internal void NotifyPreviewOpened() => PreviewOpened?.Invoke();

    /// <summary>
    /// Raises <see cref="PreviewClosed"/> from group-coordinated lightbox closures.
    /// </summary>
    internal void NotifyPreviewClosed() => PreviewClosed?.Invoke();

    /// <summary>
    /// Resolves the best available <see cref="IImage"/> for fullscreen preview (preferring <see cref="PreviewSource"/>).
    /// </summary>
    /// <param name="factory">
    /// Graphics factory for image materialization.
    /// </param>
    /// <returns>
    /// Materialized <see cref="IImage"/>, or <c>null</c> if unavailable.
    /// </returns>
    internal IImage? ResolvePreviewImage(IGraphicsFactory factory)
    {
        if (_previewSource is not null)
        {
            try
            {
                return _previewSource.CreateImage(factory);
            }
            catch
            {
                // Fall back to primary display image if preview source fails to decode.
            }
        }

        return ResolveDisplayImage(factory);
    }

    /// <summary>
    /// Measures the image viewport using explicit dimensions, natural source dimensions, or fallback defaults.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double naturalW = 0.0;
        double naturalH = 0.0;

        if (_directImage is not null)
        {
            naturalW = _directImage.PixelWidth;
            naturalH = _directImage.PixelHeight;
        }
        else
        {
            IImageSource? activeSrc = ResolveActiveSource();
            if (activeSrc is ImageSource rasterSrc)
            {
                naturalW = rasterSrc.PixelWidth;
                naturalH = rasterSrc.PixelHeight;
            }
        }

        double w;
        double h;

        if (_imageWidth.HasValue && _imageHeight.HasValue)
        {
            w = _imageWidth.Value;
            h = _imageHeight.Value;
        }
        else if (_imageWidth.HasValue)
        {
            w = _imageWidth.Value;
            h = naturalW > 0.0 && naturalH > 0.0 ? w * (naturalH / naturalW) : w;
        }
        else if (_imageHeight.HasValue)
        {
            h = _imageHeight.Value;
            w = naturalW > 0.0 && naturalH > 0.0 ? h * (naturalW / naturalH) : h;
        }
        else if (naturalW > 0.0 && naturalH > 0.0)
        {
            w = naturalW;
            h = naturalH;
        }
        else
        {
            w = DefaultFallbackSize;
            h = DefaultFallbackSize;
        }

        if (Content is not null)
        {
            Content.Measure(new Size(w, h));
        }

        return new Size(w, h);
    }

    /// <summary>
    /// Renders the image with <see cref="ObjectFit"/> clipping and rounded corners, or falls back to placeholder/error visuals.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        IImage? img = ResolveDisplayImage(GetGraphicsFactory());

        if (img is not null && img.PixelWidth > 0 && img.PixelHeight > 0)
        {
            context.Save();
            if (CornerRadius > 0.0)
            {
                context.SetClipRoundedRect(Bounds, CornerRadius, CornerRadius);
            }
            else
            {
                context.SetClip(Bounds);
            }

            try
            {
                Rect drawRect = ComputeFitRect(Bounds, img.PixelWidth, img.PixelHeight, _objectFit);
                context.DrawImage(img, drawRect);
            }
            finally
            {
                context.Restore();
            }

            return;
        }

        // When custom placeholder/error slot Content is active, let ContentControl render it.
        if (Content is not null)
        {
            return;
        }

        // Default NaiveUI broken-image / empty placeholder tile.
        double radius = CornerRadius > 0.0 ? CornerRadius : NaiveTheme.Metrics.BorderRadius;
        Color bg = palette.IsDark ? Color.FromRgb(36, 36, 42) : Color.FromRgb(245, 245, 248);
        context.FillRoundedRectangle(Bounds, radius, radius, bg);
        context.DrawRoundedRectangle(
            Bounds,
            radius,
            radius,
            palette.Border,
            1.0,
            strokeInset: true
        );

        double iconSide = Math.Clamp(Math.Min(Bounds.Width, Bounds.Height) * 0.28, 18.0, 36.0);
        Rect iconRect = new(
            Bounds.X + (Bounds.Width - iconSide) * 0.5,
            Bounds.Y + (Bounds.Height - iconSide) * 0.5 - (_hasError ? 10.0 : 0.0),
            iconSide,
            iconSide
        );
        NaiveIcons.Draw(
            context,
            _hasError ? NaiveIconKind.Warning : NaiveIconKind.Info,
            iconRect,
            palette.Text3
        );

        if (_hasError)
        {
            string errLabel = string.IsNullOrWhiteSpace(_alt)
                ? NaiveI18n.Current.ImageLoadFailed
                : _alt;
            Rect textRect = new(
                Bounds.X + 6.0,
                iconRect.Bottom + 4.0,
                Math.Max(0.0, Bounds.Width - 12.0),
                18.0
            );
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                errLabel,
                textRect,
                palette.Text3,
                fontSize: 12.0,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Ensures the full image bounds are clickable for previewing even when no child <see cref="ContentControl.Content"/> is present.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// This control when inside <see cref="Element.Bounds"/>; otherwise <c>null</c>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !IsHitTestVisible || !Bounds.Contains(point))
        {
            return null;
        }

        return base.OnHitTest(point) ?? this;
    }

    /// <summary>
    /// Launches the fullscreen lightbox preview on left click when previewing is enabled and an image is available.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButton.Left && CanPreview())
        {
            e.Handled = true;
            ShowPreview();
        }
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so fallback load-error labels update live.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <see langword="null"/> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is not null)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            if (_hasError)
            {
                InvalidateVisual();
            }
        }
        else if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }
    }

    /// <summary>
    /// Releases any cached backend <see cref="IImage"/> and locale subscription on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        InvalidateCachedImage();
        base.OnDispose();
    }

    /// <summary>
    /// Repaints error fallback text when the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _)
    {
        if (_hasError)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Resolves the active <see cref="IImageSource"/> considering error fallback.
    /// </summary>
    /// <returns>
    /// Active source, or <c>null</c>.
    /// </returns>
    private IImageSource? ResolveActiveSource() =>
        _hasError ? _fallbackSource : (_source ?? _fallbackSource);

    /// <summary>
    /// Materializes or returns the cached <see cref="IImage"/> for rendering.
    /// </summary>
    /// <param name="factory">
    /// Active graphics factory.
    /// </param>
    /// <returns>
    /// Renderable <see cref="IImage"/>, or <c>null</c>.
    /// </returns>
    private IImage? ResolveDisplayImage(IGraphicsFactory factory)
    {
        if (_directImage is not null)
        {
            return _directImage;
        }

        IImageSource? activeSource = ResolveActiveSource();
        if (activeSource is null)
        {
            return null;
        }

        if (
            _cachedImage is not null
            && ReferenceEquals(_cachedForSource, activeSource)
            && ReferenceEquals(_cachedForFactory, factory)
        )
        {
            return _cachedImage;
        }

        InvalidateCachedImage();
        try
        {
            _cachedImage = activeSource.CreateImage(factory);
            _cachedForSource = activeSource;
            _cachedForFactory = factory;
            Loaded?.Invoke();
            return _cachedImage;
        }
        catch (Exception ex)
        {
            if (!_hasError && ReferenceEquals(activeSource, _source))
            {
                _hasError = true;
                LoadFailed?.Invoke(ex);
                SyncSlotContent();
                if (_fallbackSource is not null)
                {
                    return ResolveDisplayImage(factory);
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Determines whether clicking this image should open the fullscreen lightbox.
    /// </summary>
    /// <returns>
    /// <c>true</c> if preview is enabled and a renderable image or fallback exists.
    /// </returns>
    private bool CanPreview()
    {
        bool disabled = _previewDisabled || (_ownerGroup?.PreviewDisabled ?? false);
        if (disabled)
        {
            return false;
        }

        return _directImage is not null
            || _previewSource is not null
            || ResolveActiveSource() is not null;
    }

    /// <summary>
    /// Synchronizes pointer cursor based on preview availability.
    /// </summary>
    private void UpdateCursor()
    {
        Cursor = CanPreview() ? CursorType.Hand : CursorType.Arrow;
    }

    /// <summary>
    /// Mounts optional custom placeholder or error slot content when no image is available.
    /// </summary>
    private void SyncSlotContent()
    {
        bool hasRenderable = _directImage is not null || ResolveActiveSource() is not null;
        if (hasRenderable)
        {
            Content = null;
        }
        else if (_hasError && _errorContent is not null)
        {
            Content = _errorContent;
        }
        else if (!_hasError && _placeholderContent is not null)
        {
            Content = _placeholderContent;
        }
        else
        {
            Content = null;
        }

        UpdateCursor();
    }

    /// <summary>
    /// Disposes and clears the cached GPU <see cref="IImage"/>.
    /// </summary>
    private void InvalidateCachedImage()
    {
        if (_cachedImage is not null)
        {
            _cachedImage.Dispose();
            _cachedImage = null;
        }

        _cachedForSource = null;
        _cachedForFactory = null;
    }
}

/// <summary>
/// Container grouping multiple <see cref="NaiveImage"/> thumbnails into a shared fullscreen preview gallery
/// with previous/next keyboard and toolbar navigation (mirrors NaiveUI <c>n-image-group</c>).
/// </summary>
public class NaiveImageGroup : UserControl
{
    /// <summary>
    /// Default wrap container hosting images added via <see cref="AddImage(NaiveImage)"/>.
    /// </summary>
    private readonly WrapPanel _defaultWrap;

    /// <summary>
    /// Registered <see cref="NaiveImage"/> instances belonging to this group.
    /// </summary>
    private readonly List<NaiveImage> _images = [];

    /// <summary>
    /// Backing field for <see cref="PreviewDisabled"/>.
    /// </summary>
    private bool _previewDisabled;

    /// <summary>
    /// Occurs when navigating to the previous image inside the lightbox.
    /// </summary>
    public event Action<int>? PreviewPrevClicked;

    /// <summary>
    /// Occurs when navigating to the next image inside the lightbox.
    /// </summary>
    public event Action<int>? PreviewNextClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveImageGroup"/> class.
    /// </summary>
    public NaiveImageGroup()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _defaultWrap = new WrapPanel { Spacing = 10.0 };
        Content = _defaultWrap;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the floating preview toolbar is shown (mirrors <c>show-toolbar</c>).
    /// </summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether toolbar hover tooltips are shown (mirrors <c>show-toolbar-tooltip</c>).
    /// </summary>
    public bool ShowToolbarTooltip { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether clicking any child image to preview is disabled.
    /// </summary>
    public bool PreviewDisabled
    {
        get => _previewDisabled;
        set
        {
            if (_previewDisabled != value)
            {
                _previewDisabled = value;
                foreach (NaiveImage image in _images)
                {
                    image.AttachToGroup(this);
                }
            }
        }
    }

    /// <summary>
    /// Gets the registered images in this group.
    /// </summary>
    public IReadOnlyList<NaiveImage> Images => _images;

    /// <summary>
    /// Appends a <see cref="NaiveImage"/> to the group's default wrap layout fluently.
    /// </summary>
    /// <param name="image">
    /// Image control to add.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImageGroup"/> instance.
    /// </returns>
    public NaiveImageGroup AddImage(NaiveImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        image.AttachToGroup(this);
        _images.Add(image);
        _defaultWrap.Add(image);
        return this;
    }

    /// <summary>
    /// Registers an existing <see cref="NaiveImage"/> placed inside custom layout <see cref="ContentControl.Content"/> without reparenting it.
    /// </summary>
    /// <param name="image">
    /// Image to register with this group's preview gallery.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImageGroup"/> instance.
    /// </returns>
    public NaiveImageGroup RegisterImage(NaiveImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!_images.Contains(image))
        {
            image.AttachToGroup(this);
            _images.Add(image);
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowToolbar"/> and <see cref="ShowToolbarTooltip"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display the preview toolbar.
    /// </param>
    /// <param name="showTooltip">
    /// Whether to show toolbar hover tooltips.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveImageGroup"/> instance.
    /// </returns>
    public NaiveImageGroup SetShowToolbar(bool show, bool showTooltip = false)
    {
        ShowToolbar = show;
        ShowToolbarTooltip = showTooltip;
        return this;
    }

    /// <summary>
    /// Opens the shared fullscreen preview lightbox starting at <paramref name="clickedImage"/>.
    /// </summary>
    /// <param name="clickedImage">
    /// Image that initiated the preview.
    /// </param>
    /// <param name="window">
    /// Host window whose <see cref="OverlayLayer"/> displays the lightbox.
    /// </param>
    internal void OpenPreviewAt(NaiveImage clickedImage, Window window)
    {
        int startIndex = _images.IndexOf(clickedImage);
        if (startIndex < 0)
        {
            startIndex = 0;
        }

        NaiveImagePreviewOverlay.Show(
            window,
            _images,
            startIndex,
            ShowToolbar,
            ShowToolbarTooltip,
            onPrev: idx => PreviewPrevClicked?.Invoke(idx),
            onNext: idx => PreviewNextClicked?.Invoke(idx),
            onOpened: () => clickedImage.NotifyPreviewOpened(),
            onClosed: () => clickedImage.NotifyPreviewClosed()
        );
    }
}

/// <summary>
/// Fullscreen interactive image preview lightbox mounted in <see cref="Window.OverlayLayer"/>
/// supporting zoom, pan, 90-degree rotation, horizontal/vertical flip, reset, and gallery navigation.
/// </summary>
internal sealed class NaiveImagePreviewOverlay : Control
{
    /// <summary>
    /// Minimum zoom factor.
    /// </summary>
    private const double MinScale = 0.25;

    /// <summary>
    /// Maximum zoom factor.
    /// </summary>
    private const double MaxScale = 5.0;

    /// <summary>
    /// Zoom multiplier applied per step or scroll wheel notch.
    /// </summary>
    private const double ScaleStep = 1.25;

    /// <summary>
    /// Owning window hosting this overlay.
    /// </summary>
    private readonly Window _window;

    /// <summary>
    /// List of previewable images.
    /// </summary>
    private readonly IReadOnlyList<NaiveImage> _images;

    /// <summary>
    /// Whether the bottom floating pill toolbar is rendered.
    /// </summary>
    private readonly bool _showToolbar;

    /// <summary>
    /// Whether hover labels are rendered above toolbar buttons.
    /// </summary>
    private readonly bool _showToolbarTooltip;

    /// <summary>
    /// Optional callback invoked when navigating to the previous image.
    /// </summary>
    private readonly Action<int>? _onPrev;

    /// <summary>
    /// Optional callback invoked when navigating to the next image.
    /// </summary>
    private readonly Action<int>? _onNext;

    /// <summary>
    /// Optional callback invoked when the lightbox closes.
    /// </summary>
    private readonly Action? _onClosed;

    /// <summary>
    /// Active toolbar button descriptors and hit rectangles computed during layout/render.
    /// </summary>
    private readonly List<(string Id, string Tooltip, string Glyph, Rect Bounds)> _toolbarButtons =
    [];

    /// <summary>
    /// Top-right circular close button bounds.
    /// </summary>
    private Rect _closeButtonRect;

    /// <summary>
    /// Current rendered image bounds for outside-click dismissal detection.
    /// </summary>
    private Rect _imageHitRect;

    /// <summary>
    /// Bottom floating toolbar pill bounds.
    /// </summary>
    private Rect _toolbarRect;

    /// <summary>
    /// Currently displayed index in <see cref="_images"/>.
    /// </summary>
    private int _currentIndex;

    /// <summary>
    /// Current zoom scale factor.
    /// </summary>
    private double _scale = 1.0;

    /// <summary>
    /// Current rotation angle in degrees (multiples of 90).
    /// </summary>
    private double _rotationDegrees;

    /// <summary>
    /// Horizontal flip multiplier (<c>1</c> or <c>-1</c>).
    /// </summary>
    private double _flipX = 1.0;

    /// <summary>
    /// Vertical flip multiplier (<c>1</c> or <c>-1</c>).
    /// </summary>
    private double _flipY = 1.0;

    /// <summary>
    /// Current horizontal pan offset in DIPs.
    /// </summary>
    private double _panX;

    /// <summary>
    /// Current vertical pan offset in DIPs.
    /// </summary>
    private double _panY;

    /// <summary>
    /// Indicates whether the user is currently dragging to pan the image.
    /// </summary>
    private bool _isPanning;

    /// <summary>
    /// Last pointer position recorded during panning.
    /// </summary>
    private Point _lastPanPoint;

    /// <summary>
    /// Identifier of the currently hovered toolbar button or <c>"close"</c>.
    /// </summary>
    private string? _hoveredButtonId;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveImagePreviewOverlay"/> class.
    /// </summary>
    private NaiveImagePreviewOverlay(
        Window window,
        IReadOnlyList<NaiveImage> images,
        int startIndex,
        bool showToolbar,
        bool showToolbarTooltip,
        Action<int>? onPrev,
        Action<int>? onNext,
        Action? onClosed
    )
    {
        _window = window;
        _images = images;
        _currentIndex = Math.Clamp(startIndex, 0, Math.Max(0, images.Count - 1));
        _showToolbar = showToolbar;
        _showToolbarTooltip = showToolbarTooltip;
        _onPrev = onPrev;
        _onNext = onNext;
        _onClosed = onClosed;

        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        Focusable = true;
    }

    /// <summary>
    /// Opens a fullscreen image preview lightbox inside <paramref name="window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    internal static void Show(
        Window window,
        IReadOnlyList<NaiveImage> images,
        int startIndex,
        bool showToolbar,
        bool showToolbarTooltip,
        Action<int>? onPrev,
        Action<int>? onNext,
        Action? onOpened,
        Action? onClosed
    )
    {
        if (images.Count == 0)
        {
            return;
        }

        NaiveImagePreviewOverlay overlay = new(
            window,
            images,
            startIndex,
            showToolbar,
            showToolbarTooltip,
            onPrev,
            onNext,
            onClosed
        );
        window.OverlayLayer.Add(overlay);
        overlay.Focus();
        onOpened?.Invoke();
    }

    /// <summary>
    /// Dismisses the lightbox from <see cref="Window.OverlayLayer"/>.
    /// </summary>
    private void Dismiss()
    {
        if (_window.OverlayLayer.Contains(this))
        {
            _window.OverlayLayer.Remove(this);
        }

        _onClosed?.Invoke();
    }

    /// <summary>
    /// Resets zoom, rotation, flip, and pan offsets to defaults.
    /// </summary>
    private void ResetTransform()
    {
        _scale = 1.0;
        _rotationDegrees = 0.0;
        _flipX = 1.0;
        _flipY = 1.0;
        _panX = 0.0;
        _panY = 0.0;
        InvalidateVisual();
    }

    /// <summary>
    /// Navigates to the previous or next image in the group and resets view transforms.
    /// </summary>
    /// <param name="delta">
    /// Step offset (<c>-1</c> or <c>+1</c>).
    /// </param>
    private void Navigate(int delta)
    {
        if (_images.Count <= 1)
        {
            return;
        }

        _currentIndex = (_currentIndex + delta + _images.Count) % _images.Count;
        ResetTransform();

        if (delta < 0)
        {
            _onPrev?.Invoke(_currentIndex);
        }
        else
        {
            _onNext?.Invoke(_currentIndex);
        }
    }

    /// <summary>
    /// Adjusts zoom scale clamped to <c>[0.25, 5.0]</c>.
    /// </summary>
    /// <param name="factor">
    /// Multiplicative zoom factor.
    /// </param>
    private void Zoom(double factor)
    {
        _scale = Math.Clamp(_scale * factor, MinScale, MaxScale);
        InvalidateVisual();
    }

    /// <summary>
    /// Stretches to fill the entire window overlay bounds.
    /// </summary>
    /// <param name="availableSize">
    /// Available overlay bounds.
    /// </param>
    /// <returns>
    /// Full overlay size.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double w = double.IsInfinity(availableSize.Width) ? 0.0 : availableSize.Width;
        double h = double.IsInfinity(availableSize.Height) ? 0.0 : availableSize.Height;
        return new Size(w, h);
    }

    /// <summary>
    /// Renders the translucent dark backdrop, transformed preview image, top caption/close button, and bottom floating toolbar.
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

        // Translucent dark lightbox scrim.
        context.FillRectangle(Bounds, Color.FromArgb(148, 0, 0, 0));

        NaiveImage active = _images[_currentIndex];
        IImage? img = active.ResolvePreviewImage(GetGraphicsFactory());

        // Compute centered transformed image preview.
        double cx = Bounds.X + Bounds.Width * 0.5 + _panX;
        double cy = Bounds.Y + Bounds.Height * 0.5 + _panY;
        double maxW = Math.Max(80.0, Bounds.Width - 120.0);
        double maxH = Math.Max(80.0, Bounds.Height - 160.0);

        if (img is not null && img.PixelWidth > 0 && img.PixelHeight > 0)
        {
            double baseScale = Math.Min(
                1.0,
                Math.Min(maxW / img.PixelWidth, maxH / img.PixelHeight)
            );
            double drawW = img.PixelWidth * baseScale;
            double drawH = img.PixelHeight * baseScale;

            context.Save();
            context.Translate(cx, cy);
            if (Math.Abs(_rotationDegrees) > 0.01)
            {
                context.Rotate(_rotationDegrees * Math.PI / 180.0);
            }

            context.Scale(_scale * _flipX, _scale * _flipY);
            try
            {
                context.DrawImage(img, new Rect(-drawW * 0.5, -drawH * 0.5, drawW, drawH));
            }
            finally
            {
                context.Restore();
            }

            double hitW = drawW * _scale;
            double hitH = drawH * _scale;
            _imageHitRect = new Rect(cx - hitW * 0.5, cy - hitH * 0.5, hitW, hitH);
        }
        else
        {
            _imageHitRect = Rect.Empty;
        }

        // Top-left counter + Alt caption pill.
        string caption =
            _images.Count > 1
                ? (
                    string.IsNullOrWhiteSpace(active.Alt)
                        ? $"{_currentIndex + 1} / {_images.Count}  ·  {Math.Round(_scale * 100):0}%"
                        : $"{_currentIndex + 1} / {_images.Count}  ·  {active.Alt}  ·  {Math.Round(_scale * 100):0}%"
                )
                : (
                    string.IsNullOrWhiteSpace(active.Alt)
                        ? $"{Math.Round(_scale * 100):0}%"
                        : $"{active.Alt}  ·  {Math.Round(_scale * 100):0}%"
                );
        Rect captionRect = new(
            Bounds.X + 24.0,
            Bounds.Y + 20.0,
            Math.Max(120.0, Bounds.Width - 100.0),
            32.0
        );
        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            GetTextRunStyle(),
            caption,
            captionRect,
            Color.FromArgb(235, 255, 255, 255),
            fontSize: 13.0,
            fontWeight: FontWeight.Medium,
            horizontalAlignment: TextAlignment.Left,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );

        // Top-right circular close button.
        _closeButtonRect = new Rect(Bounds.Right - 60.0, Bounds.Y + 18.0, 38.0, 38.0);
        Color closeBg =
            _hoveredButtonId == "close"
                ? Color.FromArgb(185, 24, 24, 28)
                : Color.FromArgb(130, 24, 24, 28);
        context.FillRoundedRectangle(_closeButtonRect, 19.0, 19.0, closeBg);
        Rect closeIconRect = new(_closeButtonRect.X + 11.0, _closeButtonRect.Y + 11.0, 16.0, 16.0);
        NaiveIcons.Draw(context, NaiveIconKind.Close, closeIconRect, Color.FromRgb(255, 255, 255));

        // Bottom floating NaiveUI dark translucent pill toolbar.
        _toolbarButtons.Clear();
        if (_showToolbar)
        {
            NaiveLocale locale = NaiveI18n.Current;
            List<(string Id, string Tooltip, string Glyph)> items = [];
            if (_images.Count > 1)
            {
                items.Add(("prev", locale.ImagePreviewPrevious, "‹"));
                items.Add(("next", locale.ImagePreviewNext, "›"));
            }

            items.Add(("rotL", locale.ImagePreviewRotateLeft, "↺"));
            items.Add(("rotR", locale.ImagePreviewRotateRight, "↻"));
            items.Add(("flipH", locale.ImagePreviewFlipHorizontal, "⇄"));
            items.Add(("flipV", locale.ImagePreviewFlipVertical, "⇅"));
            items.Add(("zoomOut", locale.ImagePreviewZoomOut, "−"));
            items.Add(("zoomIn", locale.ImagePreviewZoomIn, "+"));
            items.Add(("reset", locale.ImagePreviewReset, "1:1"));

            const double btnW = 38.0;
            const double btnH = 36.0;
            const double padX = 14.0;
            double barW = items.Count * btnW + padX * 2.0;
            double barH = 46.0;
            _toolbarRect = new Rect(
                Bounds.X + (Bounds.Width - barW) * 0.5,
                Bounds.Bottom - barH - 26.0,
                barW,
                barH
            );

            context.FillRoundedRectangle(
                _toolbarRect,
                barH * 0.5,
                barH * 0.5,
                Color.FromArgb(165, 20, 20, 24)
            );

            for (int i = 0; i < items.Count; i++)
            {
                (string id, string tooltip, string glyph) = items[i];
                Rect btnRect = new(
                    _toolbarRect.X + padX + i * btnW,
                    _toolbarRect.Y + (barH - btnH) * 0.5,
                    btnW,
                    btnH
                );
                _toolbarButtons.Add((id, tooltip, glyph, btnRect));

                if (_hoveredButtonId == id)
                {
                    context.FillRoundedRectangle(
                        btnRect,
                        18.0,
                        18.0,
                        Color.FromArgb(60, 255, 255, 255)
                    );
                }

                NaiveTextDrawing.Draw(
                    context,
                    GetGraphicsFactory(),
                    GetDpi(),
                    GetTextRunStyle(),
                    glyph,
                    btnRect,
                    Color.FromRgb(255, 255, 255),
                    fontSize: id == "reset" ? 12.0 : 17.0,
                    fontWeight: FontWeight.Medium,
                    horizontalAlignment: TextAlignment.Center,
                    verticalAlignment: TextAlignment.Center,
                    wrapping: TextWrapping.NoWrap,
                    trimming: TextTrimming.None,
                    owner: this,
                    transient: true
                );

                if (_showToolbarTooltip && _hoveredButtonId == id)
                {
                    Rect tipRect = new(
                        btnRect.X - 30.0,
                        _toolbarRect.Y - 30.0,
                        btnRect.Width + 60.0,
                        24.0
                    );
                    context.FillRoundedRectangle(
                        tipRect,
                        4.0,
                        4.0,
                        Color.FromArgb(215, 24, 24, 28)
                    );
                    NaiveTextDrawing.Draw(
                        context,
                        GetGraphicsFactory(),
                        GetDpi(),
                        GetTextRunStyle(),
                        tooltip,
                        tipRect,
                        Color.FromRgb(255, 255, 255),
                        fontSize: 11.5,
                        fontWeight: FontWeight.Normal,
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
        else
        {
            _toolbarRect = Rect.Empty;
        }
    }

    /// <summary>
    /// Handles toolbar button clicks, outside-click dismissal, and drag-to-pan start.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (NaiveOverlayAnchorHelper.FindWindow(this) is null || e.Button != MouseButton.Left)
        {
            return;
        }

        Point local = e.GetPosition(this);
        Point pt = new(Bounds.X + local.X, Bounds.Y + local.Y);
        e.Handled = true;

        if (_closeButtonRect.Contains(pt))
        {
            Dismiss();
            return;
        }

        foreach ((string id, _, _, Rect btnRect) in _toolbarButtons)
        {
            if (btnRect.Contains(pt))
            {
                ExecuteToolbarCommand(id);
                return;
            }
        }

        if (_toolbarRect.Contains(pt))
        {
            return;
        }

        if (_imageHitRect.Contains(pt))
        {
            _isPanning = true;
            _lastPanPoint = pt;
            return;
        }

        Dismiss();
    }

    /// <summary>
    /// Updates hovered toolbar button feedback and pans the image while dragging.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (NaiveOverlayAnchorHelper.FindWindow(this) is null)
        {
            return;
        }

        Point local = e.GetPosition(this);
        Point pt = new(Bounds.X + local.X, Bounds.Y + local.Y);

        if (_isPanning)
        {
            _panX += pt.X - _lastPanPoint.X;
            _panY += pt.Y - _lastPanPoint.Y;
            _lastPanPoint = pt;
            InvalidateVisual();
            return;
        }

        string? nextHover = _closeButtonRect.Contains(pt) ? "close" : null;
        if (nextHover is null)
        {
            foreach ((string id, _, _, Rect btnRect) in _toolbarButtons)
            {
                if (btnRect.Contains(pt))
                {
                    nextHover = id;
                    break;
                }
            }
        }

        if (!string.Equals(_hoveredButtonId, nextHover, StringComparison.Ordinal))
        {
            _hoveredButtonId = nextHover;
            Cursor = nextHover is not null ? CursorType.Hand : CursorType.Arrow;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Ends drag-to-pan interaction on pointer release.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        _isPanning = false;
        base.OnMouseUp(e);
    }

    /// <summary>
    /// Zooms the preview image smoothly with the mouse scroll wheel.
    /// </summary>
    /// <param name="e">
    /// Mouse wheel event arguments.
    /// </param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        e.Handled = true;
        Zoom(e.Delta.Y > 0 ? ScaleStep : 1.0 / ScaleStep);
    }

    /// <summary>
    /// Supports keyboard shortcuts (<c>Esc</c>, <c>Left</c>/<c>Right</c>, <c>+</c>/<c>-</c>, <c>0</c>) inside the lightbox.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.Key)
        {
            case Key.Escape:
                e.Handled = true;
                Dismiss();
                break;
            case Key.Left:
                e.Handled = true;
                Navigate(-1);
                break;
            case Key.Right:
                e.Handled = true;
                Navigate(1);
                break;
            case Key.Add:
                e.Handled = true;
                Zoom(ScaleStep);
                break;
            case Key.Subtract:
                e.Handled = true;
                Zoom(1.0 / ScaleStep);
                break;
            case Key.D0:
                e.Handled = true;
                ResetTransform();
                break;
        }
    }

    /// <summary>
    /// Executes a toolbar button command by identifier.
    /// </summary>
    /// <param name="id">
    /// Toolbar command ID.
    /// </param>
    private void ExecuteToolbarCommand(string id)
    {
        switch (id)
        {
            case "prev":
                Navigate(-1);
                break;
            case "next":
                Navigate(1);
                break;
            case "rotL":
                _rotationDegrees -= 90.0;
                InvalidateVisual();
                break;
            case "rotR":
                _rotationDegrees += 90.0;
                InvalidateVisual();
                break;
            case "flipH":
                _flipX = -_flipX;
                InvalidateVisual();
                break;
            case "flipV":
                _flipY = -_flipY;
                InvalidateVisual();
                break;
            case "zoomOut":
                Zoom(1.0 / ScaleStep);
                break;
            case "zoomIn":
                Zoom(ScaleStep);
                break;
            case "reset":
                ResetTransform();
                break;
        }
    }
}
