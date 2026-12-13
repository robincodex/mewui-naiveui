using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI continuous horizontal scrolling marquee ticker driven by MewUI's shared VSync animation clock.
/// </summary>
/// <remarks>
/// Mirrors <c>n-marquee</c> from NaiveUI with configurable scroll <see cref="Speed"/> (DIPs/sec),
/// seamless <see cref="AutoFill"/> tiling, <see cref="NaiveMarqueeDirection.Left"/> / <see cref="NaiveMarqueeDirection.Right"/>
/// travel, hover pause (<see cref="PauseOnHover"/>), explicit pause/resume, and support for either plain text items
/// or arbitrary rich MewUI child elements.
/// </remarks>
public class NaiveMarquee : UserControl
{
    /// <summary>
    /// Identifies the <see cref="Speed"/> property.
    /// </summary>
    public static readonly MewProperty<double> SpeedProperty =
        MewProperty<double>.Register<NaiveMarquee>(
            nameof(Speed),
            48.0,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="AutoFill"/> property.
    /// </summary>
    public static readonly MewProperty<bool> AutoFillProperty =
        MewProperty<bool>.Register<NaiveMarquee>(
            nameof(AutoFill),
            true,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Direction"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveMarqueeDirection> DirectionProperty =
        MewProperty<NaiveMarqueeDirection>.Register<NaiveMarquee>(
            nameof(Direction),
            NaiveMarqueeDirection.Left,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="PauseOnHover"/> property.
    /// </summary>
    public static readonly MewProperty<bool> PauseOnHoverProperty =
        MewProperty<bool>.Register<NaiveMarquee>(
            nameof(PauseOnHover),
            true,
            MewPropertyOptions.None
        );

    /// <summary>
    /// Identifies the <see cref="IsPaused"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsPausedProperty =
        MewProperty<bool>.Register<NaiveMarquee>(
            nameof(IsPaused),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="ItemGap"/> property.
    /// </summary>
    public static readonly MewProperty<double> ItemGapProperty =
        MewProperty<double>.Register<NaiveMarquee>(
            nameof(ItemGap),
            32.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Default horizontal track used when items are added via <see cref="Add(Element)"/> or <see cref="AddText(string)"/>.
    /// </summary>
    private StackPanel? _defaultTrack;

    /// <summary>
    /// Accumulated horizontal travel distance in DIPs preserved seamlessly across pause/resume transitions.
    /// </summary>
    private double _accumulatedDistance;

    /// <summary>
    /// Last monotonic <see cref="NaiveSpinClock.ElapsedSeconds"/> timestamp sampled while actively scrolling.
    /// </summary>
    private double _lastSampleSeconds;

    /// <summary>
    /// Cached intrinsic width of the marquee content measured without horizontal constraint.
    /// </summary>
    private double _measuredContentWidth;

    /// <summary>
    /// Whether the pointer is currently hovering over the marquee bounds.
    /// </summary>
    private bool _isHovered;

    /// <summary>
    /// Whether this control is attached to a visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMarquee"/> class.
    /// </summary>
    public NaiveMarquee()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        _lastSampleSeconds = NaiveSpinClock.ElapsedSeconds;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMarquee"/> class with one or more text items.
    /// </summary>
    /// <param name="texts">
    /// Text items arranged horizontally along the marquee track.
    /// </param>
    public NaiveMarquee(params string[] texts)
        : this()
    {
        foreach (string text in texts)
        {
            AddText(text);
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMarquee"/> class wrapping custom scrolling content.
    /// </summary>
    /// <param name="content">
    /// Custom child element to scroll continuously.
    /// </param>
    public NaiveMarquee(Element content)
        : this()
    {
        SetContent(content);
    }

    /// <summary>
    /// Gets or sets the horizontal scrolling speed in DIPs per second (defaults to <c>48</c>).
    /// </summary>
    public double Speed
    {
        get => GetValue(SpeedProperty);
        set
        {
            SampleDistanceNow();
            SetValue(SpeedProperty, Math.Max(0.0, value));
            SyncClockSubscription();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether to tile copies continuously across the viewport with no blank tail.
    /// </summary>
    public bool AutoFill
    {
        get => GetValue(AutoFillProperty);
        set => SetValue(AutoFillProperty, value);
    }

    /// <summary>
    /// Gets or sets the horizontal scroll travel direction.
    /// </summary>
    public NaiveMarqueeDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether scrolling pauses while the pointer hovers over the marquee.
    /// </summary>
    public bool PauseOnHover
    {
        get => GetValue(PauseOnHoverProperty);
        set
        {
            SetValue(PauseOnHoverProperty, value);
            SyncClockSubscription();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether scrolling is explicitly paused.
    /// </summary>
    public bool IsPaused
    {
        get => GetValue(IsPausedProperty);
        set
        {
            SampleDistanceNow();
            SetValue(IsPausedProperty, value);
            _lastSampleSeconds = NaiveSpinClock.ElapsedSeconds;
            SyncClockSubscription();
        }
    }

    /// <summary>
    /// Gets or sets the horizontal gap in DIPs between repeated cycles and default track items (defaults to <c>32</c>).
    /// </summary>
    public double ItemGap
    {
        get => GetValue(ItemGapProperty);
        set
        {
            double clamped = Math.Max(0.0, value);
            SetValue(ItemGapProperty, clamped);
            if (_defaultTrack is not null)
            {
                _defaultTrack.Spacing = clamped;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the marquee is currently paused due to <see cref="IsPaused"/> or pointer hover.
    /// </summary>
    public bool IsEffectivelyPaused => IsPaused || (PauseOnHover && _isHovered) || Speed <= 0.0;

    /// <summary>
    /// Gets the current accumulated travel distance in DIPs.
    /// </summary>
    internal double ScrollDistance => _accumulatedDistance;

    /// <summary>
    /// Replaces the scrolling marquee content with a custom element.
    /// </summary>
    /// <param name="content">
    /// Scrolling content element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetContent(Element? content)
    {
        _defaultTrack = null;
        Content = content;
        ResetScroll();
        return this;
    }

    /// <summary>
    /// Appends a child element to the marquee's horizontal item track.
    /// </summary>
    /// <param name="item">
    /// Child element to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee Add(Element item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureDefaultTrack().Add(item);
        InvalidateMeasure();
        return this;
    }

    /// <summary>
    /// Appends a styled text item to the marquee's horizontal item track.
    /// </summary>
    /// <param name="text">
    /// Item text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee AddText(string text)
    {
        NaiveText label = new(text ?? string.Empty)
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        return Add(label);
    }

    /// <summary>
    /// Configures <see cref="Speed"/> fluently.
    /// </summary>
    /// <param name="speed">
    /// Scroll speed in DIPs per second.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetSpeed(double speed)
    {
        Speed = speed;
        return this;
    }

    /// <summary>
    /// Configures <see cref="AutoFill"/> fluently.
    /// </summary>
    /// <param name="autoFill">
    /// Whether to seamlessly tile copies across the viewport.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetAutoFill(bool autoFill)
    {
        AutoFill = autoFill;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Direction"/> fluently.
    /// </summary>
    /// <param name="direction">
    /// Horizontal travel direction.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetDirection(NaiveMarqueeDirection direction)
    {
        Direction = direction;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PauseOnHover"/> fluently.
    /// </summary>
    /// <param name="pauseOnHover">
    /// Whether hovering pauses scrolling.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetPauseOnHover(bool pauseOnHover)
    {
        PauseOnHover = pauseOnHover;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsPaused"/> fluently.
    /// </summary>
    /// <param name="paused">
    /// Whether scrolling is paused.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetPaused(bool paused)
    {
        IsPaused = paused;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ItemGap"/> fluently.
    /// </summary>
    /// <param name="gap">
    /// Gap in DIPs between repeated cycles and items.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveMarquee"/> instance.
    /// </returns>
    public NaiveMarquee SetItemGap(double gap)
    {
        ItemGap = gap;
        return this;
    }

    /// <summary>
    /// Pauses marquee scrolling at its current offset.
    /// </summary>
    public void Pause() => IsPaused = true;

    /// <summary>
    /// Resumes marquee scrolling from its current offset.
    /// </summary>
    public void Resume() => IsPaused = false;

    /// <summary>
    /// Resets scroll offset back to the starting origin.
    /// </summary>
    public void ResetScroll()
    {
        _accumulatedDistance = 0.0;
        _lastSampleSeconds = NaiveSpinClock.ElapsedSeconds;
        InvalidateVisual();
    }

    /// <summary>
    /// Advances scroll offset deterministically by <paramref name="deltaSeconds"/> for unit testing or manual stepping.
    /// </summary>
    /// <param name="deltaSeconds">
    /// Elapsed time delta in seconds.
    /// </param>
    internal void AdvanceBy(double deltaSeconds)
    {
        if (deltaSeconds <= 0.0 || IsEffectivelyPaused)
        {
            return;
        }

        _accumulatedDistance += deltaSeconds * Speed;
        InvalidateVisual();
    }

    /// <summary>
    /// Subscribes or unsubscribes from <see cref="NaiveSpinClock"/> when attached to or detached from a visual root.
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
        _lastSampleSeconds = NaiveSpinClock.ElapsedSeconds;
        SyncClockSubscription();
    }

    /// <summary>
    /// Unsubscribes from the shared VSync animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        NaiveSpinClock.Unsubscribe(this);
        base.OnDispose();
    }

    /// <summary>
    /// Pauses scrolling while hovered when <see cref="PauseOnHover"/> is enabled.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        SampleDistanceNow();
        _isHovered = true;
        SyncClockSubscription();
    }

    /// <summary>
    /// Resumes scrolling when the pointer leaves the marquee bounds.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isHovered = false;
        _lastSampleSeconds = NaiveSpinClock.ElapsedSeconds;
        SyncClockSubscription();
    }

    /// <summary>
    /// Measures the scrolling content without horizontal wrapping so its full intrinsic track width is known.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space from the parent container.
    /// </param>
    /// <returns>
    /// Viewport dimensions constrained to <paramref name="availableSize"/>.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (Content is null)
        {
            _measuredContentWidth = 0.0;
            double emptyW = double.IsInfinity(availableSize.Width) ? 200.0 : availableSize.Width;
            return new Size(emptyW, 24.0);
        }

        Content.Measure(new Size(double.PositiveInfinity, availableSize.Height));
        _measuredContentWidth = Content.DesiredSize.Width;

        double desiredW = double.IsInfinity(availableSize.Width)
            ? Math.Max(120.0, _measuredContentWidth)
            : availableSize.Width;
        double desiredH = Math.Max(20.0, Content.DesiredSize.Height);
        return new Size(desiredW, desiredH);
    }

    /// <summary>
    /// Arranges the scrolling content at its full intrinsic width so repeated translated copies render crisply.
    /// </summary>
    /// <param name="bounds">
    /// Allocated viewport rectangle.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        if (Content is null)
        {
            return;
        }

        double contentW = Math.Max(1.0, Content.DesiredSize.Width);
        double contentH = Math.Min(bounds.Height, Math.Max(1.0, Content.DesiredSize.Height));
        double y = bounds.Y + (bounds.Height - contentH) * 0.5;
        Content.Arrange(new Rect(bounds.X, y, contentW, contentH));
        _measuredContentWidth = contentW;
    }

    /// <summary>
    /// Clips to <see cref="Element.Bounds"/> and renders seamlessly tiled or single-pass translated marquee copies.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        if (Content is null || Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return;
        }

        SampleDistanceNow();

        double contentW = Math.Max(1.0, _measuredContentWidth);
        double cycle = contentW + ItemGap;

        context.Save();
        context.SetClip(Bounds);
        try
        {
            if (AutoFill)
            {
                double offset = ((_accumulatedDistance % cycle) + cycle) % cycle;
                double x = Direction == NaiveMarqueeDirection.Left ? -offset : offset - cycle;

                // Safety bound prevents excessive iterations if cycle is tiny.
                int copies = 0;
                while (x < Bounds.Width && copies < 64)
                {
                    if (x + contentW > 0.0)
                    {
                        RenderCopy(context, x);
                    }

                    x += cycle;
                    copies++;
                }
            }
            else
            {
                double travel = Bounds.Width + contentW;
                double pos = ((_accumulatedDistance % travel) + travel) % travel;
                double x =
                    Direction == NaiveMarqueeDirection.Left ? Bounds.Width - pos : -contentW + pos;
                RenderCopy(context, x);
            }
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>
    /// Renders a single copy of <see cref="ContentControl.Content"/> translated horizontally by <paramref name="offsetX"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="offsetX">
    /// Horizontal translation in DIPs relative to <see cref="Element.Bounds"/>.
    /// </param>
    private void RenderCopy(IGraphicsContext context, double offsetX)
    {
        context.Save();
        context.Translate(offsetX, 0.0);
        try
        {
            Content?.Render(context);
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>
    /// Advances <see cref="_accumulatedDistance"/> based on elapsed wall-clock seconds while actively scrolling.
    /// </summary>
    private void SampleDistanceNow()
    {
        double now = NaiveSpinClock.ElapsedSeconds;
        if (_isAttached && !IsEffectivelyPaused)
        {
            double dt = Math.Max(0.0, now - _lastSampleSeconds);
            // Clamp huge frame gaps (e.g. window minimized) so the marquee resumes smoothly without teleporting.
            dt = Math.Min(dt, 0.25);
            _accumulatedDistance += dt * Speed;
        }

        _lastSampleSeconds = now;
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveSpinClock"/> only while attached and actively scrolling.
    /// </summary>
    private void SyncClockSubscription()
    {
        if (_isAttached && !IsEffectivelyPaused)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }

    /// <summary>
    /// Lazily creates and mounts the default horizontal item track.
    /// </summary>
    /// <returns>
    /// Active default horizontal <see cref="StackPanel"/>.
    /// </returns>
    private StackPanel EnsureDefaultTrack()
    {
        if (_defaultTrack is not null)
        {
            return _defaultTrack;
        }

        _defaultTrack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = ItemGap,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Content = _defaultTrack;
        return _defaultTrack;
    }
}
