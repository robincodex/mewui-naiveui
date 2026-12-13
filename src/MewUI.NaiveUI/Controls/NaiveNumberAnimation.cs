using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI animated numeric counter matching <c>n-number-animation</c>, smoothly interpolating
/// from <see cref="From"/> to <see cref="To"/> over <see cref="Duration"/> using MewUI's VSync <see cref="AnimationClock"/>.
/// </summary>
/// <remarks>
/// Supports configurable decimal <see cref="Precision"/>, locale-aware thousand separators (<see cref="ShowSeparator"/>),
/// manual or automatic playback (<see cref="Active"/> / <see cref="Play"/>), custom formatters, and semantic colors.
/// Short-circuits synchronously when <see cref="Application.IsRunning"/> is <c>false</c> for deterministic unit tests.
/// </remarks>
public class NaiveNumberAnimation : Control
{
    /// <summary>
    /// Default smooth ease-out curve matching NaiveUI's decelerating numeric roll.
    /// </summary>
    private static readonly Func<double, double> DefaultEasing = Easing.CubicBezier(
        0.2,
        0.0,
        0.0,
        1.0
    );

    /// <summary>
    /// Backing field for <see cref="From"/>.
    /// </summary>
    private double _from;

    /// <summary>
    /// Backing field for <see cref="To"/>.
    /// </summary>
    private double _to;

    /// <summary>
    /// Current interpolated value displayed by the control.
    /// </summary>
    private double _currentValue;

    /// <summary>
    /// Backing field for <see cref="Duration"/>.
    /// </summary>
    private TimeSpan _duration = TimeSpan.FromMilliseconds(3000);

    /// <summary>
    /// Backing field for <see cref="Precision"/>.
    /// </summary>
    private int _precision;

    /// <summary>
    /// Backing field for <see cref="ShowSeparator"/>.
    /// </summary>
    private bool _showSeparator;

    /// <summary>
    /// Backing field for <see cref="Active"/>.
    /// </summary>
    private bool _active = true;

    /// <summary>
    /// Backing field for <see cref="Culture"/>.
    /// </summary>
    private CultureInfo _culture = CultureInfo.InvariantCulture;

    /// <summary>
    /// Backing field for <see cref="Prefix"/>.
    /// </summary>
    private string? _prefix;

    /// <summary>
    /// Backing field for <see cref="Suffix"/>.
    /// </summary>
    private string? _suffix;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="TextFontSize"/>.
    /// </summary>
    private double _textFontSize = 24.0;

    /// <summary>
    /// Backing field for <see cref="TextFontWeight"/>.
    /// </summary>
    private FontWeight _textFontWeight = FontWeight.Medium;

    /// <summary>
    /// Active VSync animation clock, or <c>null</c> when idle.
    /// </summary>
    private AnimationClock? _clock;

    /// <summary>
    /// Tracks whether this control is attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Occurs when the numeric animation completes reaching <see cref="To"/>.
    /// </summary>
    public event Action? Finished;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveNumberAnimation"/> class.
    /// </summary>
    public NaiveNumberAnimation()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveNumberAnimation"/> class with start and target values.
    /// </summary>
    /// <param name="from">
    /// Starting numeric value.
    /// </param>
    /// <param name="to">
    /// Target numeric value.
    /// </param>
    /// <param name="durationMs">
    /// Animation duration in milliseconds.
    /// </param>
    /// <param name="active">
    /// Whether to play automatically upon attachment.
    /// </param>
    public NaiveNumberAnimation(
        double from,
        double to,
        double durationMs = 3000.0,
        bool active = true
    )
        : this()
    {
        _from = from;
        _to = to;
        _duration = TimeSpan.FromMilliseconds(Math.Max(0.0, durationMs));
        _active = active;
        _currentValue = active && !Application.IsRunning ? to : from;
    }

    /// <summary>
    /// Gets or sets the starting numeric value (mirrors <c>from</c>).
    /// </summary>
    public double From
    {
        get => _from;
        set
        {
            if (Math.Abs(_from - value) > double.Epsilon)
            {
                _from = value;
                if (!_active && _clock is null)
                {
                    _currentValue = value;
                    InvalidateMeasure();
                    InvalidateVisual();
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets the target numeric value (mirrors <c>to</c>).
    /// </summary>
    public double To
    {
        get => _to;
        set
        {
            if (Math.Abs(_to - value) > double.Epsilon)
            {
                _to = value;
                if (_active)
                {
                    Play();
                }
            }
        }
    }

    /// <summary>
    /// Gets the currently displayed interpolated numeric value.
    /// </summary>
    public double CurrentValue => _currentValue;

    /// <summary>
    /// Gets or sets the total animation duration (mirrors <c>duration</c>; defaults to 3000ms).
    /// </summary>
    public TimeSpan Duration
    {
        get => _duration;
        set => _duration = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>
    /// Gets or sets the number of fractional digits displayed (<c>0..10</c>; mirrors <c>precision</c>).
    /// </summary>
    public int Precision
    {
        get => _precision;
        set
        {
            int clamped = Math.Clamp(value, 0, 10);
            if (_precision != clamped)
            {
                _precision = clamped;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether thousands grouping separators are shown (mirrors <c>show-separator</c>).
    /// </summary>
    public bool ShowSeparator
    {
        get => _showSeparator;
        set
        {
            if (_showSeparator != value)
            {
                _showSeparator = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the culture used for numeric formatting (mirrors <c>locale</c>).
    /// </summary>
    public CultureInfo Culture
    {
        get => _culture;
        set
        {
            _culture = value ?? CultureInfo.InvariantCulture;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the animation runs automatically on attach or target change (mirrors <c>active</c>).
    /// </summary>
    public bool Active
    {
        get => _active;
        set
        {
            if (_active != value)
            {
                _active = value;
                if (_active && _isAttached)
                {
                    Play();
                }
                else if (!_active)
                {
                    Stop();
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional easing function mapping normalized time <c>[0, 1]</c> to interpolation progress.
    /// </summary>
    public Func<double, double>? EasingCurve { get; set; }

    /// <summary>
    /// Gets or sets an optional custom formatter overriding default numeric formatting.
    /// </summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>
    /// Gets or sets an optional leading prefix string (for example, <c>"$"</c> or <c>"+"</c>).
    /// </summary>
    public string? Prefix
    {
        get => _prefix;
        set
        {
            if (!string.Equals(_prefix, value, StringComparison.Ordinal))
            {
                _prefix = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional trailing suffix string (for example, <c>"%"</c> or <c>" ms"</c>).
    /// </summary>
    public string? Suffix
    {
        get => _suffix;
        set
        {
            if (!string.Equals(_suffix, value, StringComparison.Ordinal))
            {
                _suffix = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the semantic foreground color status.
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the display font size in DIPs.
    /// </summary>
    public double TextFontSize
    {
        get => _textFontSize;
        set
        {
            double normalized = Math.Max(8.0, value);
            if (Math.Abs(_textFontSize - normalized) > 0.001)
            {
                _textFontSize = normalized;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the display font weight.
    /// </summary>
    public FontWeight TextFontWeight
    {
        get => _textFontWeight;
        set
        {
            if (_textFontWeight != value)
            {
                _textFontWeight = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether an animation is currently running.
    /// </summary>
    public bool IsAnimating => _clock is not null;

    /// <summary>
    /// Configures <see cref="Precision"/> fluently.
    /// </summary>
    /// <param name="precision">
    /// Decimal digit count.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveNumberAnimation"/> instance.
    /// </returns>
    public NaiveNumberAnimation SetPrecision(int precision)
    {
        Precision = precision;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowSeparator"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to include thousands separators.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveNumberAnimation"/> instance.
    /// </returns>
    public NaiveNumberAnimation SetShowSeparator(bool show = true)
    {
        ShowSeparator = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> and <see cref="Suffix"/> fluently.
    /// </summary>
    /// <param name="prefix">
    /// Leading prefix text.
    /// </param>
    /// <param name="suffix">
    /// Trailing suffix text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveNumberAnimation"/> instance.
    /// </returns>
    public NaiveNumberAnimation SetAffixes(string? prefix = null, string? suffix = null)
    {
        Prefix = prefix;
        Suffix = suffix;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic status color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveNumberAnimation"/> instance.
    /// </returns>
    public NaiveNumberAnimation SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Starts (or restarts) the numeric animation from <see cref="From"/> to <see cref="To"/> (mirrors <c>play()</c>).
    /// </summary>
    public void Play()
    {
        Stop();
        _currentValue = _from;

        if (_duration <= TimeSpan.Zero || !Application.IsRunning || !_isAttached)
        {
            _currentValue = _to;
            InvalidateMeasure();
            InvalidateVisual();
            Finished?.Invoke();
            return;
        }

        double start = _from;
        double target = _to;
        Func<double, double> easing = EasingCurve ?? DefaultEasing;

        AnimationClock clock = new(_duration, easing)
        {
            TickCallback = p =>
            {
                _currentValue = start + (target - start) * Math.Clamp(p, 0.0, 1.0);
                InvalidateMeasure();
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _clock = null;
                _currentValue = target;
                InvalidateMeasure();
                InvalidateVisual();
                Finished?.Invoke();
            },
        };
        _clock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops any active animation clock at the current value.
    /// </summary>
    public void Stop()
    {
        if (_clock is not null)
        {
            _clock.Stop();
            _clock = null;
        }
    }

    /// <summary>
    /// Stops the animation and resets <see cref="CurrentValue"/> back to <see cref="From"/>.
    /// </summary>
    public void Reset()
    {
        Stop();
        _currentValue = _from;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Formats a numeric value using <see cref="FormatValue"/>, <see cref="Precision"/>, <see cref="ShowSeparator"/>, <see cref="Prefix"/>, and <see cref="Suffix"/>.
    /// </summary>
    /// <param name="value">
    /// Value to format.
    /// </param>
    /// <returns>
    /// Formatted display string.
    /// </returns>
    public string FormatNumber(double value)
    {
        string core;
        if (FormatValue is not null)
        {
            core = FormatValue(value);
        }
        else
        {
            string format = _showSeparator ? $"N{_precision}" : $"F{_precision}";
            core = value.ToString(format, _culture);
        }

        return $"{_prefix}{core}{_suffix}";
    }

    /// <summary>
    /// Measures the formatted display string with a headless fallback when no graphics backend is registered.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        string text = FormatNumber(_currentValue);
        try
        {
            Size measured = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                text,
                double.PositiveInfinity,
                fontSize: _textFontSize,
                fontWeight: _textFontWeight,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            return new Size(
                Math.Ceiling(measured.Width) + 2.0,
                Math.Ceiling(measured.Height) + 2.0
            );
        }
        catch (InvalidOperationException)
        {
            return new Size(text.Length * _textFontSize * 0.65, _textFontSize * 1.35);
        }
    }

    /// <summary>
    /// Renders the current formatted number using stateless <see cref="NaiveTextDrawing"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color color = _status switch
        {
            NaiveStatus.Primary => palette.Primary,
            NaiveStatus.Info => palette.Info,
            NaiveStatus.Success => palette.Success,
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            _ => palette.Text1,
        };

        string text = FormatNumber(_currentValue);
        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            GetTextRunStyle(),
            text,
            Bounds,
            color,
            fontSize: _textFontSize,
            fontWeight: _textFontWeight,
            horizontalAlignment: TextAlignment.Left,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.None,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Auto-starts playback when attached with <see cref="Active"/> enabled, and stops clocks on detach.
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
        _isAttached = newRoot is not null;
        if (_isAttached)
        {
            if (_active)
            {
                Play();
            }
        }
        else
        {
            Stop();
        }
    }

    /// <summary>
    /// Stops any active animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        Stop();
        base.OnDispose();
    }
}
