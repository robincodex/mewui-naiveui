using System.Diagnostics;
using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents the decomposed remaining time components passed to <see cref="NaiveCountdown"/> custom formatters and renderers.
/// </summary>
/// <param name="Hours">
/// Total whole remaining hours (matching NaiveUI's <c>hours</c> field, which may exceed 23).
/// </param>
/// <param name="Minutes">
/// Remaining minutes component in <c>[0, 59]</c>.
/// </param>
/// <param name="Seconds">
/// Remaining seconds component in <c>[0, 59]</c>.
/// </param>
/// <param name="Milliseconds">
/// Remaining milliseconds component in <c>[0, 999]</c>.
/// </param>
/// <param name="Remaining">
/// Exact remaining <see cref="TimeSpan"/>.
/// </param>
public readonly record struct NaiveCountdownTimeProps(
    int Hours,
    int Minutes,
    int Seconds,
    int Milliseconds,
    TimeSpan Remaining
);

/// <summary>
/// NaiveUI countdown display matching <c>n-countdown</c> with monotonic clock precision (<c>0..3</c> decimal places),
/// pause/resume (<see cref="Active"/>), <see cref="Reset"/>, <see cref="Finished"/> callback, custom text formatting
/// (<see cref="RenderText"/>), and custom visual element rendering (<see cref="RenderContent"/>).
/// </summary>
/// <remarks>
/// Mirrors <c>https://www.naiveui.com/zh-CN/components/countdown</c>: uses a VSync <see cref="AnimationClock"/>
/// when sub-second <see cref="Precision"/> (<c>1..3</c>) is active for smooth 60/120Hz display, and a lightweight
/// monotonic timer when <see cref="Precision"/> is <c>0</c> so idle CPU remains near zero.
/// </remarks>
public class NaiveCountdown : UserControl
{
    /// <summary>
    /// Default text display element used when <see cref="RenderContent"/> is not provided.
    /// </summary>
    private readonly TextBlock _textBlock;

    /// <summary>
    /// Backing field for <see cref="Duration"/>.
    /// </summary>
    private TimeSpan _duration;

    /// <summary>
    /// Current remaining countdown duration in ticks/time.
    /// </summary>
    private TimeSpan _remaining;

    /// <summary>
    /// Backing field for <see cref="Active"/>.
    /// </summary>
    private bool _active = true;

    /// <summary>
    /// Backing field for <see cref="Precision"/>.
    /// </summary>
    private int _precision;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="TextColor"/>.
    /// </summary>
    private Color? _textColor;

    /// <summary>
    /// Backing field for <see cref="RenderText"/>.
    /// </summary>
    private Func<NaiveCountdownTimeProps, string>? _renderText;

    /// <summary>
    /// Backing field for <see cref="RenderContent"/>.
    /// </summary>
    private Func<NaiveCountdownTimeProps, Element>? _renderContent;

    /// <summary>
    /// Monotonic <see cref="Stopwatch"/> timestamp marking the start of the active countdown segment.
    /// </summary>
    private long _lastTimestamp;

    /// <summary>
    /// Active VSync animation clock used for smooth sub-second (<see cref="Precision"/> &gt; 0) updates.
    /// </summary>
    private AnimationClock? _vsyncClock;

    /// <summary>
    /// Lightweight periodic timer used when <see cref="Precision"/> is <c>0</c>.
    /// </summary>
    private DispatcherTimer? _secondTimer;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Tracks whether <see cref="Finished"/> has already fired for the current countdown cycle.
    /// </summary>
    private bool _hasFiredFinish;

    /// <summary>
    /// Tracks whether a deferred clock startup has already been queued on the UI dispatcher.
    /// </summary>
    private bool _clockStartQueued;

    /// <summary>
    /// Last rendered display string cached to avoid redundant UI updates when unchanged.
    /// </summary>
    private string? _lastRenderedKey;

    /// <summary>
    /// Occurs once when the countdown reaches zero (mirrors NaiveUI <c>on-finish</c>).
    /// </summary>
    public event Action? Finished;

    /// <summary>
    /// Occurs whenever the displayed countdown time updates.
    /// </summary>
    public event Action<NaiveCountdownTimeProps>? Tick;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCountdown"/> class.
    /// </summary>
    public NaiveCountdown()
    {
        MinWidth = 0.0;
        MinHeight = 0.0;
        Padding = new Thickness(0);
        BorderThickness = 0.0;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;

        _textBlock = new TextBlock
        {
            FontSize = 14.0,
            FontWeight = FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Content = _textBlock;

        ApplyThemeVisuals(Theme);
        RefreshVisual(force: true);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCountdown"/> class with a duration in milliseconds.
    /// </summary>
    /// <param name="durationMs">
    /// Total countdown duration in milliseconds.
    /// </param>
    /// <param name="active">
    /// Whether the countdown starts running immediately upon attachment.
    /// </param>
    /// <param name="precision">
    /// Sub-second decimal precision (<c>0</c>, <c>1</c>, <c>2</c>, or <c>3</c>).
    /// </param>
    public NaiveCountdown(double durationMs, bool active = true, int precision = 0)
        : this(TimeSpan.FromMilliseconds(Math.Max(0.0, durationMs)), active, precision) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCountdown"/> class with a <see cref="TimeSpan"/> duration.
    /// </summary>
    /// <param name="duration">
    /// Total countdown duration.
    /// </param>
    /// <param name="active">
    /// Whether the countdown starts running immediately upon attachment.
    /// </param>
    /// <param name="precision">
    /// Sub-second decimal precision (<c>0</c>, <c>1</c>, <c>2</c>, or <c>3</c>).
    /// </param>
    public NaiveCountdown(TimeSpan duration, bool active = true, int precision = 0)
        : this()
    {
        _duration = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        _remaining = _duration;
        _active = active;
        _precision = Math.Clamp(precision, 0, 3);
        _hasFiredFinish = _remaining <= TimeSpan.Zero;
        RefreshVisual(force: true);
    }

    /// <summary>
    /// Gets or sets the total countdown duration. Assigning a new duration resets <see cref="Remaining"/> to match.
    /// </summary>
    public TimeSpan Duration
    {
        get => _duration;
        set
        {
            TimeSpan clamped = value < TimeSpan.Zero ? TimeSpan.Zero : value;
            _duration = clamped;
            Reset();
        }
    }

    /// <summary>
    /// Gets or sets the total countdown duration in milliseconds (mirrors NaiveUI <c>duration</c>).
    /// </summary>
    public double DurationMs
    {
        get => _duration.TotalMilliseconds;
        set => Duration = TimeSpan.FromMilliseconds(Math.Max(0.0, value));
    }

    /// <summary>
    /// Gets the current remaining countdown <see cref="TimeSpan"/>.
    /// </summary>
    public TimeSpan Remaining => _remaining;

    /// <summary>
    /// Gets a value indicating whether the countdown has reached zero.
    /// </summary>
    public bool IsFinished => _remaining <= TimeSpan.Zero;

    /// <summary>
    /// Gets or sets a value indicating whether the countdown is actively ticking (<c>true</c>) or paused (<c>false</c>).
    /// </summary>
    public bool Active
    {
        get => _active;
        set
        {
            if (_active == value)
            {
                return;
            }

            if (_active)
            {
                // Capture elapsed time up to the exact pause instant.
                SyncElapsedFromStopwatch(raiseEvents: true);
            }

            _active = value;
            SyncClockRunningState();
        }
    }

    /// <summary>
    /// Gets or sets the number of fractional second digits displayed (<c>0</c>, <c>1</c>, <c>2</c>, or <c>3</c>).
    /// </summary>
    public int Precision
    {
        get => _precision;
        set
        {
            int clamped = Math.Clamp(value, 0, 3);
            if (_precision != clamped)
            {
                _precision = clamped;
                SyncClockRunningState();
                RefreshVisual(force: true);
            }
        }
    }

    /// <summary>
    /// Gets or sets the font size of the default countdown text in DIPs.
    /// </summary>
    public double TextFontSize
    {
        get => _textBlock.FontSize;
        set => _textBlock.FontSize = Math.Max(8.0, value);
    }

    /// <summary>
    /// Gets or sets the font weight of the default countdown text.
    /// </summary>
    public FontWeight TextFontWeight
    {
        get => _textBlock.FontWeight;
        set => _textBlock.FontWeight = value;
    }

    /// <summary>
    /// Gets or sets an optional explicit foreground color overriding the active theme/status color.
    /// </summary>
    public Color? TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            ApplyThemeVisuals(Theme);
        }
    }

    /// <summary>
    /// Gets or sets a semantic status accent color for the default countdown text.
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                ApplyThemeVisuals(Theme);
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom text formatter receiving decomposed <see cref="NaiveCountdownTimeProps"/>.
    /// </summary>
    public Func<NaiveCountdownTimeProps, string>? RenderText
    {
        get => _renderText;
        set
        {
            _renderText = value;
            RefreshVisual(force: true);
        }
    }

    /// <summary>
    /// Gets or sets an optional custom element renderer mirroring NaiveUI's <c>render</c> prop for rich visual layouts.
    /// </summary>
    public Func<NaiveCountdownTimeProps, Element>? RenderContent
    {
        get => _renderContent;
        set
        {
            _renderContent = value;
            if (value is null)
            {
                Content = _textBlock;
            }

            RefreshVisual(force: true);
        }
    }

    /// <summary>
    /// Gets the currently displayed default formatted text.
    /// </summary>
    public string FormattedText => FormatTimeProps(DecomposeTime(_remaining), _precision);

    /// <summary>
    /// Configures <see cref="Active"/> fluently.
    /// </summary>
    /// <param name="active">
    /// Whether the countdown is running.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCountdown"/> instance.
    /// </returns>
    public NaiveCountdown SetActive(bool active = true)
    {
        Active = active;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Precision"/> fluently.
    /// </summary>
    /// <param name="precision">
    /// Decimal precision (<c>0..3</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCountdown"/> instance.
    /// </returns>
    public NaiveCountdown SetPrecision(int precision)
    {
        Precision = precision;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic status tint.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCountdown"/> instance.
    /// </returns>
    public NaiveCountdown SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderText"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Text formatting delegate.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCountdown"/> instance.
    /// </returns>
    public NaiveCountdown SetRenderText(Func<NaiveCountdownTimeProps, string>? formatter)
    {
        RenderText = formatter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderContent"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Visual element factory receiving decomposed countdown time components.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCountdown"/> instance.
    /// </returns>
    public NaiveCountdown SetRender(Func<NaiveCountdownTimeProps, Element>? renderer)
    {
        RenderContent = renderer;
        return this;
    }

    /// <summary>
    /// Resets the countdown back to its full configured <see cref="Duration"/> and restarts ticking if <see cref="Active"/> is <c>true</c>.
    /// </summary>
    public void Reset()
    {
        _remaining = _duration;
        _hasFiredFinish = _remaining <= TimeSpan.Zero;
        _lastTimestamp = Stopwatch.GetTimestamp();
        RefreshVisual(force: true);
        SyncClockRunningState();
    }

    /// <summary>
    /// Deterministically advances the countdown by <paramref name="elapsed"/>, raising <see cref="Tick"/> and <see cref="Finished"/> as appropriate.
    /// </summary>
    /// <param name="elapsed">
    /// Positive elapsed duration to subtract from <see cref="Remaining"/>.
    /// </param>
    public void AdvanceBy(TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero || _remaining <= TimeSpan.Zero)
        {
            return;
        }

        _remaining = _remaining > elapsed ? _remaining - elapsed : TimeSpan.Zero;
        _lastTimestamp = Stopwatch.GetTimestamp();

        NaiveCountdownTimeProps props = DecomposeTime(_remaining);
        bool visualChanged = RefreshVisual(force: false);
        if (visualChanged || _remaining <= TimeSpan.Zero)
        {
            Tick?.Invoke(props);
        }

        if (_remaining <= TimeSpan.Zero && !_hasFiredFinish)
        {
            _hasFiredFinish = true;
            StopAllTimers();
            Finished?.Invoke();
        }
    }

    /// <summary>
    /// Decomposes a <see cref="TimeSpan"/> into NaiveUI's <see cref="NaiveCountdownTimeProps"/> components.
    /// </summary>
    /// <param name="remaining">
    /// Remaining countdown time.
    /// </param>
    /// <returns>
    /// Decomposed time components.
    /// </returns>
    public static NaiveCountdownTimeProps DecomposeTime(TimeSpan remaining)
    {
        TimeSpan clamped = remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        long totalMs = (long)Math.Floor(clamped.TotalMilliseconds);
        int hours = (int)(totalMs / 3_600_000L);
        int minutes = (int)((totalMs % 3_600_000L) / 60_000L);
        int seconds = (int)((totalMs % 60_000L) / 1_000L);
        int milliseconds = (int)(totalMs % 1_000L);
        return new NaiveCountdownTimeProps(hours, minutes, seconds, milliseconds, clamped);
    }

    /// <summary>
    /// Formats <paramref name="props"/> using NaiveUI's canonical <c>HH:mm:ss[.fff]</c> format for the requested <paramref name="precision"/>.
    /// </summary>
    /// <param name="props">
    /// Decomposed time components.
    /// </param>
    /// <param name="precision">
    /// Sub-second decimal digit count (<c>0..3</c>).
    /// </param>
    /// <returns>
    /// Formatted countdown string.
    /// </returns>
    public static string FormatTimeProps(NaiveCountdownTimeProps props, int precision)
    {
        string core = string.Create(
            CultureInfo.InvariantCulture,
            $"{props.Hours:00}:{props.Minutes:00}:{props.Seconds:00}"
        );
        int p = Math.Clamp(precision, 0, 3);
        if (p == 0)
        {
            return core;
        }

        string frac = props.Milliseconds.ToString("000", CultureInfo.InvariantCulture)[..p];
        return $"{core}.{frac}";
    }

    /// <summary>
    /// Starts or stops internal clocks when attached to or detached from a live visual tree.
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
            StopAllTimers();
        }
        else
        {
            _lastTimestamp = Stopwatch.GetTimestamp();
            SyncClockRunningState();
        }
    }

    /// <summary>
    /// Releases active animation clocks and timers on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        StopAllTimers();
        base.OnDispose();
    }

    /// <summary>
    /// Ensures active countdown clocks start lazily on the first live frame when the control was attached before <see cref="Application.Run(Window)"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        base.OnRender(context);
        if (
            _active
            && _isAttached
            && _remaining > TimeSpan.Zero
            && _vsyncClock is null
            && _secondTimer is null
            && !_clockStartQueued
            && Application.IsRunning
        )
        {
            _clockStartQueued = true;
            Application.Current.Dispatcher?.BeginInvoke(() =>
            {
                _clockStartQueued = false;
                SyncClockRunningState();
            });
        }
    }

    /// <summary>
    /// Synchronizes default text foreground color when the active Light/Dark theme changes.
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
        ApplyThemeVisuals(newTheme);
    }

    /// <summary>
    /// Applies foreground color from <see cref="TextColor"/>, <see cref="Status"/>, or active palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _textBlock.Foreground = _textColor
            ?? (_status == NaiveStatus.Default ? palette.Text2 : palette.GetSemanticColor(_status));
    }

    /// <summary>
    /// Starts or stops either the VSync clock (precision &gt; 0) or lightweight timer (precision == 0).
    /// </summary>
    private void SyncClockRunningState()
    {
        StopAllTimers();
        if (!Application.IsRunning || !_isAttached || !_active || _remaining <= TimeSpan.Zero)
        {
            return;
        }

        _lastTimestamp = Stopwatch.GetTimestamp();

        if (_precision > 0)
        {
            AnimationClock clock = new(TimeSpan.FromSeconds(1), Easing.Linear)
            {
                RepeatCount = -1,
                TickCallback = _ => SyncElapsedFromStopwatch(raiseEvents: true),
            };
            _vsyncClock = clock;
            clock.Start();
        }
        else
        {
            DispatcherTimer timer = new(TimeSpan.FromMilliseconds(100));
            timer.Tick += () => SyncElapsedFromStopwatch(raiseEvents: true);
            _secondTimer = timer;
            timer.Start();
        }
    }

    /// <summary>
    /// Stops, disposes, and clears any active VSync clock or periodic timer.
    /// </summary>
    private void StopAllTimers()
    {
        _clockStartQueued = false;
        if (_vsyncClock is not null)
        {
            _vsyncClock.Stop();
            _vsyncClock = null;
        }

        if (_secondTimer is not null)
        {
            _secondTimer.Stop();
            _secondTimer.Dispose();
            _secondTimer = null;
        }
    }

    /// <summary>
    /// Computes monotonic elapsed time since <see cref="_lastTimestamp"/> and advances the countdown.
    /// </summary>
    /// <param name="raiseEvents">
    /// Whether to raise <see cref="Tick"/> and <see cref="Finished"/>.
    /// </param>
    private void SyncElapsedFromStopwatch(bool raiseEvents)
    {
        long now = Stopwatch.GetTimestamp();
        if (_lastTimestamp == 0L)
        {
            _lastTimestamp = now;
            return;
        }

        TimeSpan elapsed = Stopwatch.GetElapsedTime(_lastTimestamp, now);
        _lastTimestamp = now;

        if (elapsed <= TimeSpan.Zero || _remaining <= TimeSpan.Zero)
        {
            return;
        }

        _remaining = _remaining > elapsed ? _remaining - elapsed : TimeSpan.Zero;
        NaiveCountdownTimeProps props = DecomposeTime(_remaining);
        bool visualChanged = RefreshVisual(force: false);

        if (raiseEvents && (visualChanged || _remaining <= TimeSpan.Zero))
        {
            Tick?.Invoke(props);
        }

        if (_remaining <= TimeSpan.Zero && !_hasFiredFinish)
        {
            _hasFiredFinish = true;
            StopAllTimers();
            if (raiseEvents)
            {
                Finished?.Invoke();
            }
        }
    }

    /// <summary>
    /// Recomputes and updates the displayed text or custom <see cref="RenderContent"/> element only when the rendered snapshot changes.
    /// </summary>
    /// <param name="force">
    /// Forces a refresh even when the formatted cache key matches.
    /// </param>
    /// <returns>
    /// <c>true</c> if the visual output was updated; otherwise <c>false</c>.
    /// </returns>
    private bool RefreshVisual(bool force)
    {
        NaiveCountdownTimeProps props = DecomposeTime(_remaining);
        string cacheKey = _renderText is not null
            ? (_renderText(props) ?? string.Empty)
            : FormatTimeProps(props, _precision);

        if (!force && string.Equals(_lastRenderedKey, cacheKey, StringComparison.Ordinal))
        {
            return false;
        }

        _lastRenderedKey = cacheKey;

        if (_renderContent is not null)
        {
            Content = _renderContent(props);
        }
        else
        {
            _textBlock.Text = cacheKey;
            if (!ReferenceEquals(Content, _textBlock))
            {
                Content = _textBlock;
            }
        }

        return true;
    }
}
