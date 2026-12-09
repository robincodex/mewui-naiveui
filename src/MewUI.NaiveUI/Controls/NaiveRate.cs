using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI star rating input supporting whole and half-star precision, hover previews, click-to-clear, and read-only display.
/// </summary>
/// <remarks>
/// Mirrors <c>数据录入/评分</c> from the Sketch design library: 20×20px stars with 6px spacing and <c>#FFCC33</c> active gold.
/// </remarks>
public class NaiveRate : Control
{
    /// <summary>
    /// Default NaiveUI active star gold color.
    /// </summary>
    private static readonly Color DefaultActiveColor = Color.FromHex("#FFCC33");

    /// <summary>
    /// Horizontal gap between consecutive stars in DIPs.
    /// </summary>
    private const double StarGap = 6.0;

    /// <summary>
    /// Backing field for <see cref="Count"/>.
    /// </summary>
    private int _count = 5;

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private double _value;

    /// <summary>
    /// Transient hover preview value while the pointer hovers over the control.
    /// </summary>
    private double? _hoverValue;

    /// <summary>
    /// Backing field for <see cref="StarSize"/>.
    /// </summary>
    private double _starSize = 20.0;

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes.
    /// </summary>
    public event Action<double>? ValueChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveRate"/> class.
    /// </summary>
    public NaiveRate()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveRate"/> class with an initial rating value.
    /// </summary>
    /// <param name="value">
    /// Initial star rating value.
    /// </param>
    /// <param name="count">
    /// Total number of stars.
    /// </param>
    public NaiveRate(double value, int count = 5)
        : this()
    {
        _count = Math.Max(1, count);
        _value = ClampRating(value);
    }

    /// <summary>
    /// Gets or sets the total number of stars (defaults to 5).
    /// </summary>
    public int Count
    {
        get => _count;
        set
        {
            _count = Math.Max(1, value);
            _value = ClampRating(_value);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets the current rating value in <c>[0, Count]</c>.
    /// </summary>
    public double Value
    {
        get => _value;
        set
        {
            double next = ClampRating(value);
            if (Math.Abs(_value - next) > 0.001)
            {
                _value = next;
                InvalidateVisual();
                ValueChanged?.Invoke(_value);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether half-star increments (<c>0.5</c>) are allowed.
    /// </summary>
    public bool AllowHalf { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether clicking the active value resets <see cref="Value"/> to zero.
    /// </summary>
    public bool AllowClear { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether user interaction is disabled.
    /// </summary>
    public bool IsReadOnly
    {
        get => _isReadOnly;
        set
        {
            _isReadOnly = value;
            Cursor = value ? null : CursorType.Hand;
        }
    }

    /// <summary>
    /// Backing field for <see cref="IsReadOnly"/>.
    /// </summary>
    private bool _isReadOnly;

    /// <summary>
    /// Gets or sets the square star dimension in DIPs (defaults to 20px).
    /// </summary>
    public double StarSize
    {
        get => _starSize;
        set
        {
            _starSize = Math.Max(12.0, value);
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional explicit active star color overriding NaiveUI gold.
    /// </summary>
    public Color? ActiveColor { get; set; }

    /// <summary>
    /// Configures <see cref="AllowHalf"/> fluently.
    /// </summary>
    /// <param name="allowHalf">
    /// Whether to allow half-star ratings.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveRate"/> instance.
    /// </returns>
    public NaiveRate Half(bool allowHalf = true)
    {
        AllowHalf = allowHalf;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsReadOnly"/> fluently.
    /// </summary>
    /// <param name="readOnly">
    /// Whether the rating is display-only.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveRate"/> instance.
    /// </returns>
    public NaiveRate ReadOnly(bool readOnly = true)
    {
        IsReadOnly = readOnly;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ActiveColor"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Active star fill color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveRate"/> instance.
    /// </returns>
    public NaiveRate SetColor(Color color)
    {
        ActiveColor = color;
        return this;
    }

    /// <summary>
    /// Measures total star strip width and height.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired rating strip size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width = _count * _starSize + Math.Max(0, _count - 1) * StarGap;
        return new Size(width, _starSize);
    }

    /// <summary>
    /// Renders empty stars, active full stars, and clipped half-stars using <see cref="NaiveIcons"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color active = ActiveColor ?? DefaultActiveColor;
        Color inactive = palette.IsDark
            ? Color.FromArgb(46, 255, 255, 255)
            : Color.FromHex("#E0E0E6");

        double displayValue = _hoverValue ?? _value;

        for (int i = 0; i < _count; i++)
        {
            double x = Bounds.X + i * (_starSize + StarGap);
            double y = Bounds.Y + (Bounds.Height - _starSize) * 0.5;
            Rect starRect = new(x, y, _starSize, _starSize);

            // Base inactive star.
            NaiveIcons.Draw(context, NaiveIconKind.Star, starRect, inactive);

            double fillAmount = displayValue - i;
            if (fillAmount >= 1.0)
            {
                NaiveIcons.Draw(context, NaiveIconKind.Star, starRect, active);
            }
            else if (fillAmount >= 0.5)
            {
                // Clip to the left half for crisp DPI-independent half-star rendering.
                context.Save();
                context.IntersectClip(new Rect(x, y, _starSize * 0.5, _starSize));
                NaiveIcons.Draw(context, NaiveIconKind.Star, starRect, active);
                context.Restore();
            }
        }
    }

    /// <summary>
    /// Updates live hover preview value as the pointer moves across stars.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_isReadOnly || !IsEffectivelyEnabled)
        {
            return;
        }

        double candidate = ComputeRatingAtPoint(e.GetPosition(this));
        if (_hoverValue != candidate)
        {
            _hoverValue = candidate;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Restores the committed rating display when the pointer leaves the control.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoverValue.HasValue)
        {
            _hoverValue = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Commits the clicked star rating (or clears to 0 when <see cref="AllowClear"/> is enabled).
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_isReadOnly || !IsEffectivelyEnabled || e.Button != MouseButton.Left)
        {
            return;
        }

        e.Handled = true;
        double picked = ComputeRatingAtPoint(e.GetPosition(this));
        if (AllowClear && Math.Abs(picked - _value) < 0.001)
        {
            Value = 0;
        }
        else
        {
            Value = picked;
        }
    }

    /// <summary>
    /// Computes the rating value corresponding to a local horizontal pointer coordinate.
    /// </summary>
    /// <param name="localPos">
    /// Pointer coordinates relative to this control.
    /// </param>
    /// <returns>
    /// Computed whole or half-star value.
    /// </returns>
    private double ComputeRatingAtPoint(Point localPos)
    {
        double stride = _starSize + StarGap;
        int index = Math.Clamp((int)(localPos.X / stride), 0, _count - 1);
        double offsetInStar = localPos.X - index * stride;

        if (AllowHalf && offsetInStar <= _starSize * 0.5)
        {
            return index + 0.5;
        }

        return index + 1.0;
    }

    /// <summary>
    /// Clamps and quantizes a rating value to whole or half-star bounds.
    /// </summary>
    /// <param name="raw">
    /// Candidate rating value.
    /// </param>
    /// <returns>
    /// Validated rating value.
    /// </returns>
    private double ClampRating(double raw)
    {
        double clamped = Math.Clamp(raw, 0.0, _count);
        return AllowHalf ? Math.Round(clamped * 2.0) / 2.0 : Math.Round(clamped);
    }
}
