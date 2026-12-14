using System.Diagnostics;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Context passed to custom <see cref="NaiveCarousel.RenderArrow"/> and <see cref="NaiveCarousel.RenderDots"/> slot factories.
/// </summary>
/// <param name="Total">
/// Total number of slides currently in the carousel.
/// </param>
/// <param name="CurrentIndex">
/// Zero-based index of the active slide.
/// </param>
/// <param name="ToPrev">
/// Action navigating to the previous slide.
/// </param>
/// <param name="ToNext">
/// Action navigating to the next slide.
/// </param>
/// <param name="To">
/// Action navigating directly to a specific zero-based slide index.
/// </param>
public sealed record NaiveCarouselSlotContext(
    int Total,
    int CurrentIndex,
    Action ToPrev,
    Action ToNext,
    Action<int> To
);

/// <summary>
/// NaiveUI carousel component mirroring <c>n-carousel</c> with Slide / Fade / Card effects, horizontal &amp; vertical
/// orientations, multi-slide viewports, seamless looping, VSync <see cref="AnimationClock"/> transitions, autoplay,
/// mouse dragging, keyboard &amp; wheel navigation, built-in arrows/dots, and custom <c>#arrow</c> / <c>#dots</c> slots.
/// </summary>
/// <remarks>
/// Mirrors <see href="https://www.naiveui.com/zh-CN/components/carousel"/>. All animations drive GPU transforms
/// (<see cref="IGraphicsContext.Translate(double, double)"/> / <see cref="IGraphicsContext.Scale(double, double)"/>)
/// and VSync opacity updates without mutating layout properties during <see cref="RenderSubtree(IGraphicsContext)"/>.
/// </remarks>
public class NaiveCarousel : Panel
{
    /// <summary>
    /// NaiveUI canonical cubic-bezier transition curve <c>cubic-bezier(0.4, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Ratio of viewport extent occupied by the centered active card in <see cref="NaiveCarouselEffect.Card"/> mode.
    /// </summary>
    private const double CardExtentRatio = 0.56;

    /// <summary>
    /// Cross-axis ratio occupied by cards in <see cref="NaiveCarouselEffect.Card"/> mode.
    /// </summary>
    private const double CardCrossRatio = 0.90;

    /// <summary>
    /// Scale factor applied to adjacent side cards in <see cref="NaiveCarouselEffect.Card"/> mode.
    /// </summary>
    private const double SideCardScale = 0.83;

    /// <summary>
    /// Center-to-center spacing ratio along the primary axis for adjacent cards in <see cref="NaiveCarouselEffect.Card"/> mode.
    /// </summary>
    private const double CardOffsetRatio = 0.25;

    /// <summary>
    /// Built-in navigation arrow square dimension in DIPs.
    /// </summary>
    private const double ArrowButtonSize = 28.0;

    /// <summary>
    /// Spacing in DIPs between the Prev and Next built-in arrow buttons.
    /// </summary>
    private const double ArrowButtonGap = 10.0;

    /// <summary>
    /// Minimum wheel step cooldown in milliseconds so smooth scroll wheels step one slide at a time.
    /// </summary>
    private const double WheelCooldownMs = 220.0;

    /// <summary>
    /// Minimum pointer travel in DIPs before a press is treated as a drag gesture.
    /// </summary>
    private const double DragActivationThreshold = 4.0;

    /// <summary>
    /// Ordered user slide elements mounted as visual children.
    /// </summary>
    private readonly List<Element> _slides = [];

    /// <summary>
    /// Cached per-slide resting origins in window coordinates matching the last <see cref="ArrangeContent(Rect)"/> pass.
    /// </summary>
    private readonly List<Point> _restingOrigins = [];

    /// <summary>
    /// Reusable buffer storing hit-testable dot rectangles in local coordinates.
    /// </summary>
    private readonly List<Rect> _dotHitRects = [];

    /// <summary>
    /// Reusable buffer storing card paint order sorted back-to-front by distance from active center.
    /// </summary>
    private readonly List<(int Index, double Delta, double AbsDelta)> _cardRenderOrder = [];

    /// <summary>
    /// Reusable buffer storing card visual bounding rectangles in local coordinates for side-card click promotion.
    /// </summary>
    private readonly List<(int Index, Rect LocalRect, double AbsDelta)> _cardVisualRects = [];

    /// <summary>
    /// Active VSync animation clock driving slide, fade, or card transitions.
    /// </summary>
    private AnimationClock? _transitionClock;

    /// <summary>
    /// Autoplay timer advancing slides at <see cref="Interval"/> milliseconds.
    /// </summary>
    private DispatcherTimer? _autoplayTimer;

    /// <summary>
    /// Optional custom element rendered by <see cref="RenderArrow"/>.
    /// </summary>
    private Element? _customArrowElement;

    /// <summary>
    /// Optional custom element rendered by <see cref="RenderDots"/>.
    /// </summary>
    private Element? _customDotsElement;

    /// <summary>
    /// Window currently holding mouse capture during an active drag gesture.
    /// </summary>
    private Window? _captureWindow;

    /// <summary>
    /// Backing field for <see cref="CurrentIndex"/>.
    /// </summary>
    private int _currentIndex;

    /// <summary>
    /// Previous active index kept visible underneath during <see cref="NaiveCarouselEffect.Fade"/> transitions.
    /// </summary>
    private int _fadeFromIndex = -1;

    /// <summary>
    /// Current eased fade progress in <c>[0, 1]</c> during <see cref="NaiveCarouselEffect.Fade"/> transitions.
    /// </summary>
    private double _fadeProgress = 1.0;

    /// <summary>
    /// Continuous visual track position in slide units during animations and dragging.
    /// </summary>
    private double _displayPosition;

    /// <summary>
    /// Starting track position of the active VSync transition.
    /// </summary>
    private double _animFromPos;

    /// <summary>
    /// Target track position of the active VSync transition.
    /// </summary>
    private double _animToPos;

    /// <summary>
    /// Whether a VSync transition animation is currently in progress.
    /// </summary>
    private bool _isAnimating;

    /// <summary>
    /// Whether this control is currently attached to a visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Whether the pointer is currently hovering inside the carousel bounds.
    /// </summary>
    private bool _isPointerOver;

    /// <summary>
    /// Whether a pointer press is active on the carousel for dragging.
    /// </summary>
    private bool _isPointerDown;

    /// <summary>
    /// Whether pointer movement has exceeded <see cref="DragActivationThreshold"/>.
    /// </summary>
    private bool _isDragging;

    /// <summary>
    /// Pointer coordinates in local space where the current press began.
    /// </summary>
    private Point _dragStartLocal;

    /// <summary>
    /// Live drag displacement in DIPs along the active axis.
    /// </summary>
    private double _dragOffsetPx;

    /// <summary>
    /// Hovered built-in arrow index (<c>0</c> = Prev, <c>1</c> = Next, <c>-1</c> = none).
    /// </summary>
    private int _hoveredArrow = -1;

    /// <summary>
    /// Hovered built-in dot index (<c>-1</c> when none).
    /// </summary>
    private int _hoveredDot = -1;

    /// <summary>
    /// Cached built-in Prev arrow rectangle in local coordinates.
    /// </summary>
    private Rect _prevArrowLocalRect;

    /// <summary>
    /// Cached built-in Next arrow rectangle in local coordinates.
    /// </summary>
    private Rect _nextArrowLocalRect;

    /// <summary>
    /// High-resolution timestamp of the last accepted wheel navigation step.
    /// </summary>
    private long _lastWheelTimestamp;

    /// <summary>
    /// Backing field for <see cref="Effect"/>.
    /// </summary>
    private NaiveCarouselEffect _effect = NaiveCarouselEffect.Slide;

    /// <summary>
    /// Backing field for <see cref="Direction"/>.
    /// </summary>
    private NaiveCarouselDirection _direction = NaiveCarouselDirection.Horizontal;

    /// <summary>
    /// Backing field for <see cref="Autoplay"/>.
    /// </summary>
    private bool _autoplay;

    /// <summary>
    /// Backing field for <see cref="Interval"/>.
    /// </summary>
    private int _interval = 5000;

    /// <summary>
    /// Backing field for <see cref="Loop"/>.
    /// </summary>
    private bool _loop = true;

    /// <summary>
    /// Backing field for <see cref="SlidesPerView"/>.
    /// </summary>
    private int _slidesPerView = 1;

    /// <summary>
    /// Backing field for <see cref="SpaceBetween"/>.
    /// </summary>
    private double _spaceBetween;

    /// <summary>
    /// Backing field for <see cref="CenteredSlides"/>.
    /// </summary>
    private bool _centeredSlides;

    /// <summary>
    /// Backing field for <see cref="Draggable"/>.
    /// </summary>
    private bool _draggable;

    /// <summary>
    /// Backing field for <see cref="Keyboard"/>.
    /// </summary>
    private bool _keyboard;

    /// <summary>
    /// Backing field for <see cref="Mousewheel"/>.
    /// </summary>
    private bool _mousewheel;

    /// <summary>
    /// Backing field for <see cref="ShowArrow"/>.
    /// </summary>
    private bool _showArrow;

    /// <summary>
    /// Backing field for <see cref="ShowDots"/>.
    /// </summary>
    private bool _showDots = true;

    /// <summary>
    /// Backing field for <see cref="DotType"/>.
    /// </summary>
    private NaiveCarouselDotType _dotType = NaiveCarouselDotType.Dot;

    /// <summary>
    /// Backing field for <see cref="DotPlacement"/>.
    /// </summary>
    private NaiveCarouselDotPlacement _dotPlacement = NaiveCarouselDotPlacement.Bottom;

    /// <summary>
    /// Backing field for <see cref="Trigger"/>.
    /// </summary>
    private NaiveCarouselTrigger _trigger = NaiveCarouselTrigger.Click;

    /// <summary>
    /// Backing field for <see cref="TransitionDurationMs"/>.
    /// </summary>
    private double _transitionDurationMs = 360.0;

    /// <summary>
    /// Backing field for <see cref="BorderRadiusOverride"/>.
    /// </summary>
    private double? _borderRadiusOverride;

    /// <summary>
    /// Backing field for <see cref="RenderArrow"/>.
    /// </summary>
    private Func<NaiveCarouselSlotContext, Element>? _renderArrow;

    /// <summary>
    /// Backing field for <see cref="RenderDots"/>.
    /// </summary>
    private Func<NaiveCarouselSlotContext, Element>? _renderDots;

    /// <summary>
    /// Occurs whenever the active slide index changes, passing <c>(currentIndex, lastIndex)</c>.
    /// </summary>
    public event Action<int, int>? CurrentIndexChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCarousel"/> class.
    /// </summary>
    public NaiveCarousel()
    {
        Focusable = false;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveCarousel"/> class populated with initial slides.
    /// </summary>
    /// <param name="slides">
    /// Slide elements to display.
    /// </param>
    public NaiveCarousel(IEnumerable<Element> slides)
        : this()
    {
        SetSlides(slides);
    }

    /// <summary>
    /// Gets the read-only list of slide elements currently hosted in the carousel.
    /// </summary>
    public IReadOnlyList<Element> Slides => _slides;

    /// <summary>
    /// Gets or sets the zero-based index of the currently active slide.
    /// </summary>
    public int CurrentIndex
    {
        get => _currentIndex;
        set => To(value);
    }

    /// <summary>
    /// Gets or sets the transition effect (<see cref="NaiveCarouselEffect.Slide"/>, <see cref="NaiveCarouselEffect.Fade"/>, or <see cref="NaiveCarouselEffect.Card"/>).
    /// </summary>
    public NaiveCarouselEffect Effect
    {
        get => _effect;
        set
        {
            if (_effect != value)
            {
                _effect = value;
                ResetSlideOpacities();
                StopTransition(snap: true);
                InvalidateMeasure();
                InvalidateArrange();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the slide layout and transition direction (defaults to <see cref="NaiveCarouselDirection.Horizontal"/>).
    /// </summary>
    public NaiveCarouselDirection Direction
    {
        get => _direction;
        set
        {
            if (_direction != value)
            {
                _direction = value;
                StopTransition(snap: true);
                InvalidateMeasure();
                InvalidateArrange();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether slides advance automatically every <see cref="Interval"/> milliseconds.
    /// </summary>
    public bool Autoplay
    {
        get => _autoplay;
        set
        {
            if (_autoplay != value)
            {
                _autoplay = value;
                SyncAutoplayTimer();
            }
        }
    }

    /// <summary>
    /// Gets or sets the autoplay interval in milliseconds (defaults to <c>5000</c>).
    /// </summary>
    public int Interval
    {
        get => _interval;
        set
        {
            int clamped = Math.Max(300, value);
            if (_interval != clamped)
            {
                _interval = clamped;
                SyncAutoplayTimer();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether navigation wraps seamlessly from the last slide back to the first (defaults to <c>true</c>).
    /// </summary>
    public bool Loop
    {
        get => _loop;
        set
        {
            if (_loop != value)
            {
                _loop = value;
                InvalidateArrange();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the number of visible slides simultaneously displayed in <see cref="NaiveCarouselEffect.Slide"/> mode (defaults to <c>1</c>).
    /// </summary>
    public int SlidesPerView
    {
        get => _slidesPerView;
        set
        {
            int clamped = Math.Max(1, value);
            if (_slidesPerView != clamped)
            {
                _slidesPerView = clamped;
                ClampCurrentIndexAfterChange();
                InvalidateMeasure();
                InvalidateArrange();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the spacing in DIPs between adjacent slides in <see cref="NaiveCarouselEffect.Slide"/> mode.
    /// </summary>
    public double SpaceBetween
    {
        get => _spaceBetween;
        set
        {
            double clamped = Math.Max(0.0, value);
            if (Math.Abs(_spaceBetween - clamped) > 0.01)
            {
                _spaceBetween = clamped;
                InvalidateMeasure();
                InvalidateArrange();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the active slide is centered in multi-slide <see cref="NaiveCarouselEffect.Slide"/> mode.
    /// </summary>
    public bool CenteredSlides
    {
        get => _centeredSlides;
        set
        {
            if (_centeredSlides != value)
            {
                _centeredSlides = value;
                InvalidateArrange();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can click and drag slides with the mouse pointer.
    /// </summary>
    public bool Draggable
    {
        get => _draggable;
        set => _draggable = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether keyboard arrow keys navigate slides when focused.
    /// </summary>
    public bool Keyboard
    {
        get => _keyboard;
        set
        {
            _keyboard = value;
            Focusable = value;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether scrolling the mouse wheel over the carousel steps slides.
    /// </summary>
    public bool Mousewheel
    {
        get => _mousewheel;
        set => _mousewheel = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether built-in previous/next arrow buttons are displayed (defaults to <c>false</c>).
    /// </summary>
    public bool ShowArrow
    {
        get => _showArrow;
        set
        {
            if (_showArrow != value)
            {
                _showArrow = value;
                RebuildCustomSlots();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether pagination indicator dots are displayed (defaults to <c>true</c>).
    /// </summary>
    public bool ShowDots
    {
        get => _showDots;
        set
        {
            if (_showDots != value)
            {
                _showDots = value;
                RebuildCustomSlots();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the indicator shape (<see cref="NaiveCarouselDotType.Dot"/> or <see cref="NaiveCarouselDotType.Line"/>).
    /// </summary>
    public NaiveCarouselDotType DotType
    {
        get => _dotType;
        set
        {
            if (_dotType != value)
            {
                _dotType = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets which edge displays the pagination indicators (defaults to <see cref="NaiveCarouselDotPlacement.Bottom"/>).
    /// </summary>
    public NaiveCarouselDotPlacement DotPlacement
    {
        get => _dotPlacement;
        set
        {
            if (_dotPlacement != value)
            {
                _dotPlacement = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether indicator dots activate on click or hover (defaults to <see cref="NaiveCarouselTrigger.Click"/>).
    /// </summary>
    public NaiveCarouselTrigger Trigger
    {
        get => _trigger;
        set => _trigger = value;
    }

    /// <summary>
    /// Gets or sets the VSync transition duration in milliseconds (defaults to <c>360</c>).
    /// </summary>
    public double TransitionDurationMs
    {
        get => _transitionDurationMs;
        set => _transitionDurationMs = Math.Max(0.0, value);
    }

    /// <summary>
    /// Gets or sets an optional explicit clip corner radius in DIPs (defaults to <see cref="NaiveThemeMetrics.BorderRadius"/>).
    /// </summary>
    public double? BorderRadiusOverride
    {
        get => _borderRadiusOverride;
        set
        {
            _borderRadiusOverride = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a custom arrow slot renderer mirroring NaiveUI's <c>#arrow</c> slot.
    /// </summary>
    public Func<NaiveCarouselSlotContext, Element>? RenderArrow
    {
        get => _renderArrow;
        set
        {
            _renderArrow = value;
            RebuildCustomSlots();
        }
    }

    /// <summary>
    /// Gets or sets a custom pagination dots slot renderer mirroring NaiveUI's <c>#dots</c> slot.
    /// </summary>
    public Func<NaiveCarouselSlotContext, Element>? RenderDots
    {
        get => _renderDots;
        set
        {
            _renderDots = value;
            RebuildCustomSlots();
        }
    }

    /// <summary>
    /// Appends a single slide element fluently.
    /// </summary>
    /// <param name="slide">
    /// Slide element to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel AddSlide(Element slide)
    {
        ArgumentNullException.ThrowIfNull(slide);
        _slides.Add(slide);
        RebuildVisualChildren();
        return this;
    }

    /// <summary>
    /// Replaces all carousel slides fluently.
    /// </summary>
    /// <param name="slides">
    /// New slide elements.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetSlides(IEnumerable<Element> slides)
    {
        List<Element> nextSlides = slides is not null ? [.. slides] : [];
        _slides.Clear();
        _slides.AddRange(nextSlides);

        _currentIndex = _slides.Count > 0 ? Math.Clamp(_currentIndex, 0, _slides.Count - 1) : 0;
        _displayPosition = _currentIndex;
        _fadeFromIndex = -1;
        _fadeProgress = 1.0;
        RebuildVisualChildren();
        SyncAutoplayTimer();
        return this;
    }

    /// <summary>
    /// Removes all slides from the carousel.
    /// </summary>
    public void ClearSlides()
    {
        StopTransition(snap: true);
        StopAutoplayTimer();
        _slides.Clear();
        _currentIndex = 0;
        _displayPosition = 0.0;
        _fadeFromIndex = -1;
        RebuildVisualChildren();
    }

    /// <summary>
    /// Sets the active slide index without animation (useful during initialization) fluently.
    /// </summary>
    /// <param name="index">
    /// Zero-based initial slide index.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetCurrentIndex(int index)
    {
        if (_slides.Count == 0)
        {
            _currentIndex = 0;
            _displayPosition = 0.0;
            return this;
        }

        _currentIndex = NormalizeIndex(index);
        _displayPosition = _currentIndex;
        _fadeFromIndex = -1;
        _fadeProgress = 1.0;
        ResetSlideOpacities();
        RebuildCustomSlots();
        InvalidateArrange();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Sets <see cref="Effect"/> fluently.
    /// </summary>
    /// <param name="effect">
    /// Transition effect mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetEffect(NaiveCarouselEffect effect)
    {
        Effect = effect;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Direction"/> fluently.
    /// </summary>
    /// <param name="direction">
    /// Layout and slide direction.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetDirection(NaiveCarouselDirection direction)
    {
        Direction = direction;
        return this;
    }

    /// <summary>
    /// Enables or disables autoplay with an optional interval in milliseconds fluently.
    /// </summary>
    /// <param name="autoplay">
    /// Whether autoplay is enabled.
    /// </param>
    /// <param name="intervalMs">
    /// Optional autoplay interval in milliseconds.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetAutoplay(bool autoplay = true, int? intervalMs = null)
    {
        if (intervalMs.HasValue)
        {
            Interval = intervalMs.Value;
        }

        Autoplay = autoplay;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ShowArrow"/> fluently.
    /// </summary>
    /// <param name="showArrow">
    /// Whether navigation arrows are displayed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetShowArrow(bool showArrow = true)
    {
        ShowArrow = showArrow;
        return this;
    }

    /// <summary>
    /// Sets <see cref="ShowDots"/> fluently.
    /// </summary>
    /// <param name="showDots">
    /// Whether pagination dots are displayed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetShowDots(bool showDots)
    {
        ShowDots = showDots;
        return this;
    }

    /// <summary>
    /// Sets <see cref="DotType"/> fluently.
    /// </summary>
    /// <param name="dotType">
    /// Pagination indicator shape.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetDotType(NaiveCarouselDotType dotType)
    {
        DotType = dotType;
        return this;
    }

    /// <summary>
    /// Sets <see cref="DotPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// Edge where pagination indicators are placed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetDotPlacement(NaiveCarouselDotPlacement placement)
    {
        DotPlacement = placement;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Trigger"/> fluently.
    /// </summary>
    /// <param name="trigger">
    /// Indicator dot activation mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetTrigger(NaiveCarouselTrigger trigger)
    {
        Trigger = trigger;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Loop"/> fluently.
    /// </summary>
    /// <param name="loop">
    /// Whether circular wrap-around is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetLoop(bool loop)
    {
        Loop = loop;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Draggable"/> fluently.
    /// </summary>
    /// <param name="draggable">
    /// Whether mouse dragging is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetDraggable(bool draggable = true)
    {
        Draggable = draggable;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Keyboard"/> fluently.
    /// </summary>
    /// <param name="keyboard">
    /// Whether arrow key navigation is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetKeyboard(bool keyboard = true)
    {
        Keyboard = keyboard;
        return this;
    }

    /// <summary>
    /// Sets <see cref="Mousewheel"/> fluently.
    /// </summary>
    /// <param name="mousewheel">
    /// Whether mouse wheel navigation is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetMousewheel(bool mousewheel = true)
    {
        Mousewheel = mousewheel;
        return this;
    }

    /// <summary>
    /// Sets <see cref="SlidesPerView"/> and optional <see cref="SpaceBetween"/> fluently.
    /// </summary>
    /// <param name="slidesPerView">
    /// Number of visible slides in <see cref="NaiveCarouselEffect.Slide"/> mode.
    /// </param>
    /// <param name="spaceBetween">
    /// Optional spacing between slides in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetSlidesPerView(int slidesPerView, double? spaceBetween = null)
    {
        SlidesPerView = slidesPerView;
        if (spaceBetween.HasValue)
        {
            SpaceBetween = spaceBetween.Value;
        }

        return this;
    }

    /// <summary>
    /// Sets <see cref="SpaceBetween"/> fluently.
    /// </summary>
    /// <param name="spaceBetween">
    /// Spacing between slides in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetSpaceBetween(double spaceBetween)
    {
        SpaceBetween = spaceBetween;
        return this;
    }

    /// <summary>
    /// Sets <see cref="CenteredSlides"/> fluently.
    /// </summary>
    /// <param name="centered">
    /// Whether to center the active slide in multi-slide layouts.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetCenteredSlides(bool centered = true)
    {
        CenteredSlides = centered;
        return this;
    }

    /// <summary>
    /// Sets <see cref="TransitionDurationMs"/> fluently.
    /// </summary>
    /// <param name="durationMs">
    /// Transition duration in milliseconds.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetTransitionDuration(double durationMs)
    {
        TransitionDurationMs = durationMs;
        return this;
    }

    /// <summary>
    /// Sets <see cref="BorderRadiusOverride"/> fluently.
    /// </summary>
    /// <param name="radius">
    /// Corner radius in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetBorderRadius(double radius)
    {
        BorderRadiusOverride = radius;
        return this;
    }

    /// <summary>
    /// Sets <see cref="RenderArrow"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom arrow slot element factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetRenderArrow(Func<NaiveCarouselSlotContext, Element>? renderer)
    {
        RenderArrow = renderer;
        return this;
    }

    /// <summary>
    /// Sets <see cref="RenderDots"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom dots slot element factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveCarousel"/> instance.
    /// </returns>
    public NaiveCarousel SetRenderDots(Func<NaiveCarouselSlotContext, Element>? renderer)
    {
        RenderDots = renderer;
        return this;
    }

    /// <summary>
    /// Advances to the next slide (wrapping to index <c>0</c> when <see cref="Loop"/> is enabled).
    /// </summary>
    public void Next()
    {
        if (_slides.Count <= 1)
        {
            return;
        }

        int maxIdx = GetMaxValidIndex();
        if (_loop)
        {
            NavigateTo((_currentIndex + 1) % _slides.Count, forcedStep: 1.0);
        }
        else if (_currentIndex < maxIdx)
        {
            NavigateTo(_currentIndex + 1, forcedStep: 1.0);
        }
    }

    /// <summary>
    /// Steps back to the previous slide (wrapping to the last slide when <see cref="Loop"/> is enabled).
    /// </summary>
    public void Prev()
    {
        if (_slides.Count <= 1)
        {
            return;
        }

        if (_loop)
        {
            int target = (_currentIndex - 1 + _slides.Count) % _slides.Count;
            NavigateTo(target, forcedStep: -1.0);
        }
        else if (_currentIndex > 0)
        {
            NavigateTo(_currentIndex - 1, forcedStep: -1.0);
        }
    }

    /// <summary>
    /// Transitions to the specified zero-based slide index.
    /// </summary>
    /// <param name="index">
    /// Target slide index.
    /// </param>
    public void To(int index)
    {
        if (_slides.Count == 0)
        {
            return;
        }

        int normalized = NormalizeIndex(index);
        if (normalized == _currentIndex && !_isAnimating && Math.Abs(_dragOffsetPx) < 0.01)
        {
            return;
        }

        double step = ComputeShortestDelta(_displayPosition, normalized);
        NavigateTo(normalized, forcedStep: step);
    }

    /// <summary>
    /// Measures slides and optional custom chrome slots within <paramref name="availableSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Layout constraint.
    /// </param>
    /// <returns>
    /// Desired carousel viewport dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width =
            !double.IsNaN(Width) && Width > 0.0
                ? Width
                : (
                    !double.IsInfinity(availableSize.Width) && availableSize.Width > 0.0
                        ? availableSize.Width
                        : 480.0
                );
        double height =
            !double.IsNaN(Height) && Height > 0.0
                ? Height
                : (
                    !double.IsInfinity(availableSize.Height) && availableSize.Height > 0.0
                        ? availableSize.Height
                        : 240.0
                );

        (double slideW, double slideH) = ComputeSlideDimensions(width, height);
        Size slideConstraint = new(Math.Max(0.0, slideW), Math.Max(0.0, slideH));

        for (int i = 0; i < _slides.Count; i++)
        {
            _slides[i].Measure(slideConstraint);
        }

        Size overlayConstraint = new(Math.Max(0.0, width), Math.Max(0.0, height));
        _customArrowElement?.Measure(overlayConstraint);
        _customDotsElement?.Measure(overlayConstraint);

        return new Size(width, height);
    }

    /// <summary>
    /// Arranges all slides at their resting positions and positions optional custom arrow/dots slots.
    /// </summary>
    /// <param name="bounds">
    /// Arranged carousel bounds in window coordinates.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        _restingOrigins.Clear();

        if (_slides.Count > 0)
        {
            (double slideW, double slideH) = ComputeSlideDimensions(bounds.Width, bounds.Height);
            double pitch = GetSlidePitch(bounds.Width, bounds.Height);
            double centerShift = GetCenteredLeadOffset(bounds.Width, bounds.Height, slideW, slideH);

            for (int i = 0; i < _slides.Count; i++)
            {
                Rect slideRect;
                if (_effect == NaiveCarouselEffect.Card)
                {
                    double x = bounds.X + (bounds.Width - slideW) * 0.5;
                    double y = bounds.Y + (bounds.Height - slideH) * 0.5;
                    slideRect = new Rect(x, y, slideW, slideH);
                }
                else if (_effect == NaiveCarouselEffect.Fade)
                {
                    slideRect = bounds;
                }
                else
                {
                    double delta = ComputeSlideSignedDelta(i, _currentIndex);
                    if (_direction == NaiveCarouselDirection.Horizontal)
                    {
                        slideRect = new Rect(
                            bounds.X + centerShift + delta * pitch,
                            bounds.Y,
                            slideW,
                            slideH
                        );
                    }
                    else
                    {
                        slideRect = new Rect(
                            bounds.X,
                            bounds.Y + centerShift + delta * pitch,
                            slideW,
                            slideH
                        );
                    }
                }

                _restingOrigins.Add(new Point(slideRect.X, slideRect.Y));
                _slides[i].Arrange(slideRect);
            }
        }

        _customArrowElement?.Arrange(bounds);
        _customDotsElement?.Arrange(bounds);
    }

    /// <summary>
    /// Renders clipped slides with GPU transforms/opacity, followed by built-in or custom arrows and indicator dots.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void RenderSubtree(IGraphicsContext context)
    {
        if (Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return;
        }

        double radius = _borderRadiusOverride ?? NaiveTheme.Metrics.BorderRadius;

        context.Save();
        try
        {
            if (radius > 0.0)
            {
                context.SetClipRoundedRect(Bounds, radius, radius);
            }
            else
            {
                context.SetClip(Bounds);
            }

            // Phase 1: Render visible slides using the selected effect mode.
            if (_slides.Count > 0)
            {
                switch (_effect)
                {
                    case NaiveCarouselEffect.Fade:
                        RenderFadeSlides(context);
                        break;

                    case NaiveCarouselEffect.Card:
                        RenderCardSlides(context);
                        break;

                    case NaiveCarouselEffect.Slide:
                    default:
                        RenderTrackSlides(context);
                        break;
                }
            }

            // Phase 2: Render built-in or custom pagination dots and navigation arrows on top.
            if (_showDots && _slides.Count > 1)
            {
                if (_customDotsElement is not null)
                {
                    _customDotsElement.Render(context);
                }
                else
                {
                    RenderBuiltInDots(context);
                }
            }
            else
            {
                _dotHitRects.Clear();
            }

            if (_showArrow && _slides.Count > 1)
            {
                if (_customArrowElement is not null)
                {
                    _customArrowElement.Render(context);
                }
                else
                {
                    RenderBuiltInArrows(context);
                }
            }
            else
            {
                _prevArrowLocalRect = default;
                _nextArrowLocalRect = default;
            }
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>
    /// Routes pointer hit-testing to built-in arrows/dots, custom slots, side cards in Card mode, or visible slides.
    /// </summary>
    /// <param name="point">
    /// Pointer coordinates in window space.
    /// </param>
    /// <returns>
    /// Matched <see cref="UIElement"/>, or <c>null</c> outside <see cref="Element.Bounds"/>.
    /// </returns>
    protected override UIElement? OnHitTest(Point point)
    {
        if (!IsVisible || !Bounds.Contains(point))
        {
            return null;
        }

        Point local = new(point.X - Bounds.X, point.Y - Bounds.Y);

        // 1. Custom slots take highest hit-test priority.
        if (_customArrowElement is UIElement arrowUi)
        {
            UIElement? hit = arrowUi.HitTest(point);
            if (hit is not null && !ReferenceEquals(hit, arrowUi))
            {
                return hit;
            }
        }

        if (_customDotsElement is UIElement dotsUi)
        {
            UIElement? hit = dotsUi.HitTest(point);
            if (hit is not null && !ReferenceEquals(hit, dotsUi))
            {
                return hit;
            }
        }

        // 2. Built-in arrows and indicator dots route directly to the carousel.
        if (_showArrow && _customArrowElement is null && _slides.Count > 1)
        {
            if (_prevArrowLocalRect.Contains(local) || _nextArrowLocalRect.Contains(local))
            {
                return this;
            }
        }

        if (_showDots && _customDotsElement is null && _slides.Count > 1)
        {
            if (HitTestDot(local) >= 0)
            {
                return this;
            }
        }

        // 3. In Draggable mode, route drag initiation to the carousel so dragging works cleanly across slide surfaces.
        if (_draggable)
        {
            return this;
        }

        // 4. In Card mode, hit-test center active card first; clicking any flanking card routes to carousel to focus it.
        if (_effect == NaiveCarouselEffect.Card && _slides.Count > 0)
        {
            if (
                _currentIndex >= 0
                && _currentIndex < _slides.Count
                && _slides[_currentIndex] is UIElement activeUi
                && activeUi.Bounds.Contains(point)
            )
            {
                return activeUi.HitTest(point) ?? this;
            }

            return this;
        }

        // 5. In Fade mode, only the active slide receives input.
        if (_effect == NaiveCarouselEffect.Fade && _slides.Count > 0)
        {
            if (_slides[_currentIndex] is UIElement activeUi)
            {
                return activeUi.HitTest(point) ?? this;
            }

            return this;
        }

        // 6. In Slide mode, hit-test visible slides at their arranged resting bounds.
        for (int i = _slides.Count - 1; i >= 0; i--)
        {
            if (_slides[i] is UIElement slideUi && slideUi.Bounds.Contains(point))
            {
                UIElement? childHit = slideUi.HitTest(point);
                if (childHit is not null)
                {
                    return childHit;
                }
            }
        }

        return this;
    }

    /// <summary>
    /// Tracks attachment state and manages autoplay/transition lifecycle cleanly on attach or detach.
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

        if (!_isAttached)
        {
            ReleaseDragCapture();
            StopTransition(snap: true);
            StopAutoplayTimer();
        }
        else
        {
            SyncAutoplayTimer();
        }
    }

    /// <summary>
    /// Stops timers, animation clocks, and any active mouse capture on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        _isAttached = false;
        ReleaseDragCapture();
        StopTransition(snap: true);
        StopAutoplayTimer();
        base.OnDispose();
    }

    /// <summary>
    /// Pauses autoplay while the pointer hovers over the carousel.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        _isPointerOver = true;
        StopAutoplayTimer();
    }

    /// <summary>
    /// Clears hover highlights and resumes autoplay when the pointer exits the carousel.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        _isPointerOver = false;

        bool needsVisual = _hoveredArrow != -1 || _hoveredDot != -1;
        _hoveredArrow = -1;
        _hoveredDot = -1;
        if (needsVisual)
        {
            InvalidateVisual();
        }

        if (Cursor is not null)
        {
            Cursor = null;
        }

        SyncAutoplayTimer();
    }

    /// <summary>
    /// Handles built-in arrow clicks, indicator dot clicks, side-card promotion, keyboard focus, and drag initiation.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left || !_isAttached)
        {
            return;
        }

        Point local = e.GetPosition(this);

        if (_keyboard)
        {
            Focus();
        }

        // 1. Built-in Prev / Next arrows
        if (_showArrow && _customArrowElement is null && _slides.Count > 1)
        {
            if (_prevArrowLocalRect.Contains(local))
            {
                e.Handled = true;
                Prev();
                return;
            }

            if (_nextArrowLocalRect.Contains(local))
            {
                e.Handled = true;
                Next();
                return;
            }
        }

        // 2. Built-in indicator dots
        if (_showDots && _customDotsElement is null && _slides.Count > 1)
        {
            int dotIndex = HitTestDot(local);
            if (dotIndex >= 0)
            {
                e.Handled = true;
                To(dotIndex);
                return;
            }
        }

        // 3. Card mode side-card click promotion
        if (_effect == NaiveCarouselEffect.Card && !_draggable)
        {
            int clickedCard = HitTestSideCard(local);
            if (clickedCard >= 0 && clickedCard != _currentIndex)
            {
                e.Handled = true;
                To(clickedCard);
                return;
            }
        }

        // 4. Begin drag tracking when Draggable is enabled
        if (_draggable && _slides.Count > 1)
        {
            StopTransition(snap: false);
            StopAutoplayTimer();
            _isPointerDown = true;
            _isDragging = false;
            _dragStartLocal = local;
            _dragOffsetPx = 0.0;

            Window? window = NaiveOverlayAnchorHelper.FindWindow(this);
            if (window is not null)
            {
                _captureWindow = window;
                window.CaptureMouse(this);
            }

            e.Handled = true;
        }
    }

    /// <summary>
    /// Tracks hover states on arrows/dots (triggering slide change in <see cref="NaiveCarouselTrigger.Hover"/> mode)
    /// and updates live drag offsets when dragging.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isAttached)
        {
            return;
        }

        Point local = e.GetPosition(this);

        if (_isPointerDown && _draggable)
        {
            double rawDelta =
                _direction == NaiveCarouselDirection.Horizontal
                    ? local.X - _dragStartLocal.X
                    : local.Y - _dragStartLocal.Y;

            if (!_isDragging && Math.Abs(rawDelta) >= DragActivationThreshold)
            {
                _isDragging = true;
            }

            if (_isDragging)
            {
                // Apply gentle rubber-band resistance at boundaries when Loop is disabled.
                double effectiveDelta = rawDelta;
                if (!_loop)
                {
                    int maxIdx = GetMaxValidIndex();
                    if (
                        (_currentIndex == 0 && rawDelta > 0.0)
                        || (_currentIndex >= maxIdx && rawDelta < 0.0)
                    )
                    {
                        effectiveDelta = rawDelta * 0.32;
                    }
                }

                _dragOffsetPx = effectiveDelta;
                InvalidateVisual();
            }

            return;
        }

        // Update built-in arrow and dot hover visuals
        int nextArrow = -1;
        if (_showArrow && _customArrowElement is null && _slides.Count > 1)
        {
            if (_prevArrowLocalRect.Contains(local))
            {
                nextArrow = 0;
            }
            else if (_nextArrowLocalRect.Contains(local))
            {
                nextArrow = 1;
            }
        }

        int nextDot =
            _showDots && _customDotsElement is null && _slides.Count > 1 ? HitTestDot(local) : -1;

        if (nextArrow != _hoveredArrow || nextDot != _hoveredDot)
        {
            _hoveredArrow = nextArrow;
            _hoveredDot = nextDot;
            InvalidateVisual();

            if (nextDot >= 0 && _trigger == NaiveCarouselTrigger.Hover)
            {
                To(nextDot);
            }
        }

        bool clickableSideCard =
            _effect == NaiveCarouselEffect.Card
            && HitTestSideCard(local) is >= 0 and var cardIdx
            && cardIdx != _currentIndex;
        CursorType? nextCursor =
            nextArrow >= 0 || nextDot >= 0 || clickableSideCard || _draggable
                ? CursorType.Hand
                : null;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }
    }

    /// <summary>
    /// Completes an active drag gesture (snapping to the next, previous, or resting slide) or promotes a clicked side card.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        Point local = _isAttached ? e.GetPosition(this) : default;
        base.OnMouseUp(e);

        if (!_isAttached || !_isPointerDown)
        {
            return;
        }

        bool wasDragging = _isDragging;
        double finalOffset = _dragOffsetPx;
        _isPointerDown = false;
        _isDragging = false;
        ReleaseDragCapture();

        if (!wasDragging)
        {
            _dragOffsetPx = 0.0;
            if (_effect == NaiveCarouselEffect.Card)
            {
                int clickedCard = HitTestSideCard(local);
                if (clickedCard >= 0 && clickedCard != _currentIndex)
                {
                    To(clickedCard);
                }
            }

            SyncAutoplayTimer();
            return;
        }

        double pitch = GetSlidePitch(Bounds.Width, Bounds.Height);
        double threshold = Math.Min(pitch * 0.22, 64.0);
        double dragInSlides = pitch > 1.0 ? -finalOffset / pitch : 0.0;
        _displayPosition += dragInSlides;
        _dragOffsetPx = 0.0;

        if (finalOffset <= -threshold && (_loop || _currentIndex < GetMaxValidIndex()))
        {
            Next();
        }
        else if (finalOffset >= threshold && (_loop || _currentIndex > 0))
        {
            Prev();
        }
        else
        {
            // Snap smoothly back to the resting slide.
            StartPositionAnimation(_displayPosition, _currentIndex);
        }

        SyncAutoplayTimer();
    }

    /// <summary>
    /// Navigates slides via mouse wheel when <see cref="Mousewheel"/> is enabled.
    /// </summary>
    /// <param name="e">
    /// Mouse wheel event arguments.
    /// </param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_mousewheel || _slides.Count <= 1 || Math.Abs(e.Delta.Y) < 0.01)
        {
            return;
        }

        long now = Stopwatch.GetTimestamp();
        double elapsedMs = (now - _lastWheelTimestamp) * 1000.0 / Stopwatch.Frequency;
        if (_lastWheelTimestamp != 0 && elapsedMs < WheelCooldownMs)
        {
            e.Handled = true;
            return;
        }

        _lastWheelTimestamp = now;
        e.Handled = true;

        if (e.Delta.Y > 0.0)
        {
            Prev();
        }
        else
        {
            Next();
        }
    }

    /// <summary>
    /// Navigates slides via keyboard arrow keys when <see cref="Keyboard"/> is enabled.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!_keyboard || _slides.Count <= 1)
        {
            return;
        }

        if (_direction == NaiveCarouselDirection.Horizontal)
        {
            if (e.Key == Key.Left)
            {
                e.Handled = true;
                Prev();
            }
            else if (e.Key == Key.Right)
            {
                e.Handled = true;
                Next();
            }
        }
        else
        {
            if (e.Key == Key.Up)
            {
                e.Handled = true;
                Prev();
            }
            else if (e.Key == Key.Down)
            {
                e.Handled = true;
                Next();
            }
        }
    }

    /// <summary>
    /// Commits navigation to <paramref name="targetIndex"/> using either VSync animation or synchronous completion.
    /// </summary>
    /// <param name="targetIndex">
    /// Normalized target slide index.
    /// </param>
    /// <param name="forcedStep">
    /// Signed track step in slide units preserving circular wrap direction.
    /// </param>
    private void NavigateTo(int targetIndex, double forcedStep)
    {
        int previousIndex = _currentIndex;
        _currentIndex = targetIndex;

        bool canAnimate =
            Application.IsRunning
            && _isAttached
            && _transitionDurationMs > 0.0
            && Bounds.Width > 0.0
            && Bounds.Height > 0.0;

        if (_effect == NaiveCarouselEffect.Fade)
        {
            StartFadeTransition(previousIndex, targetIndex, canAnimate);
        }
        else
        {
            double fromPos = _displayPosition;
            double toPos = fromPos + forcedStep;
            if (canAnimate)
            {
                StartPositionAnimation(fromPos, toPos);
            }
            else
            {
                StopTransition(snap: false);
                _displayPosition = _currentIndex;
                InvalidateArrange();
                InvalidateVisual();
            }
        }

        if (previousIndex != targetIndex)
        {
            RebuildCustomSlots();
            CurrentIndexChanged?.Invoke(_currentIndex, previousIndex);
        }

        // Restart autoplay countdown after user-initiated or programmatic slide switch.
        SyncAutoplayTimer();
    }

    /// <summary>
    /// Runs a VSync <see cref="AnimationClock"/> interpolating <see cref="_displayPosition"/> for Slide and Card effects.
    /// </summary>
    /// <param name="fromPos">
    /// Starting track coordinate in slide units.
    /// </param>
    /// <param name="toPos">
    /// Target track coordinate in slide units.
    /// </param>
    private void StartPositionAnimation(double fromPos, double toPos)
    {
        StopTransition(snap: false);

        if (!Application.IsRunning || !_isAttached || _transitionDurationMs <= 0.0)
        {
            _displayPosition = _currentIndex;
            InvalidateArrange();
            InvalidateVisual();
            return;
        }

        _animFromPos = fromPos;
        _animToPos = toPos;
        _isAnimating = true;

        AnimationClock clock = new(
            TimeSpan.FromMilliseconds(_transitionDurationMs),
            StandardEasing
        );
        clock.TickCallback = progress =>
        {
            _displayPosition = _animFromPos + (_animToPos - _animFromPos) * progress;
            InvalidateVisual();
        };
        clock.CompletedCallback = () =>
        {
            _isAnimating = false;
            _transitionClock = null;
            _displayPosition = _currentIndex;
            InvalidateArrange();
            InvalidateVisual();
        };

        _transitionClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Runs a VSync opacity cross-fade transition between <paramref name="fromIndex"/> and <paramref name="toIndex"/>.
    /// </summary>
    /// <param name="fromIndex">
    /// Outgoing slide index.
    /// </param>
    /// <param name="toIndex">
    /// Incoming slide index.
    /// </param>
    /// <param name="animate">
    /// Whether to animate smoothly via <see cref="AnimationClock"/>.
    /// </param>
    private void StartFadeTransition(int fromIndex, int toIndex, bool animate)
    {
        StopTransition(snap: false);
        ResetSlideOpacities();

        if (!animate || fromIndex == toIndex || fromIndex < 0 || fromIndex >= _slides.Count)
        {
            _fadeFromIndex = -1;
            _fadeProgress = 1.0;
            _displayPosition = toIndex;
            InvalidateArrange();
            InvalidateVisual();
            return;
        }

        _fadeFromIndex = fromIndex;
        _fadeProgress = 0.0;
        _displayPosition = toIndex;
        _isAnimating = true;

        if (_slides[toIndex] is UIElement incomingUi)
        {
            incomingUi.Opacity = 0.0;
        }

        AnimationClock clock = new(
            TimeSpan.FromMilliseconds(_transitionDurationMs),
            StandardEasing
        );
        clock.TickCallback = progress =>
        {
            _fadeProgress = progress;
            if (toIndex >= 0 && toIndex < _slides.Count && _slides[toIndex] is UIElement ui)
            {
                ui.Opacity = progress;
            }

            InvalidateVisual();
        };
        clock.CompletedCallback = () =>
        {
            _isAnimating = false;
            _transitionClock = null;
            _fadeFromIndex = -1;
            _fadeProgress = 1.0;
            ResetSlideOpacities();
            InvalidateVisual();
        };

        _transitionClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops any active VSync transition clock and optionally snaps visual state to <see cref="_currentIndex"/>.
    /// </summary>
    /// <param name="snap">
    /// When <c>true</c>, resets display position and fade opacity immediately.
    /// </param>
    private void StopTransition(bool snap)
    {
        if (_transitionClock is not null)
        {
            _transitionClock.Stop();
            _transitionClock = null;
        }

        _isAnimating = false;
        if (snap)
        {
            _displayPosition = _currentIndex;
            _fadeFromIndex = -1;
            _fadeProgress = 1.0;
            ResetSlideOpacities();
        }
    }

    /// <summary>
    /// Restores full opacity on all slide elements after fade transitions or effect changes.
    /// </summary>
    private void ResetSlideOpacities()
    {
        for (int i = 0; i < _slides.Count; i++)
        {
            if (_slides[i] is UIElement ui && Math.Abs(ui.Opacity - 1.0) > 0.001)
            {
                ui.Opacity = 1.0;
            }
        }
    }

    /// <summary>
    /// Renders visible slides in <see cref="NaiveCarouselEffect.Slide"/> mode using viewport-culled GPU translation.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    private void RenderTrackSlides(IGraphicsContext context)
    {
        (double slideW, double slideH) = ComputeSlideDimensions(Bounds.Width, Bounds.Height);
        double pitch = GetSlidePitch(Bounds.Width, Bounds.Height);
        double centerShift = GetCenteredLeadOffset(Bounds.Width, Bounds.Height, slideW, slideH);
        double activePos = _displayPosition + (pitch > 1.0 ? -_dragOffsetPx / pitch : 0.0);

        for (int i = 0; i < _slides.Count; i++)
        {
            double delta = ComputeSlideSignedDelta(i, activePos);
            double targetX =
                _direction == NaiveCarouselDirection.Horizontal
                    ? Bounds.X + centerShift + delta * pitch
                    : Bounds.X;
            double targetY =
                _direction == NaiveCarouselDirection.Vertical
                    ? Bounds.Y + centerShift + delta * pitch
                    : Bounds.Y;

            // Cull off-screen slides cleanly before issuing GPU draw calls.
            if (
                targetX + slideW <= Bounds.X - 1.0
                || targetX >= Bounds.Right + 1.0
                || targetY + slideH <= Bounds.Y - 1.0
                || targetY >= Bounds.Bottom + 1.0
            )
            {
                continue;
            }

            Point resting =
                i < _restingOrigins.Count ? _restingOrigins[i] : new Point(Bounds.X, Bounds.Y);
            double tx = targetX - resting.X;
            double ty = targetY - resting.Y;

            if (Math.Abs(tx) > 0.01 || Math.Abs(ty) > 0.01)
            {
                context.Save();
                context.Translate(tx, ty);
                _slides[i].Render(context);
                context.Restore();
            }
            else
            {
                _slides[i].Render(context);
            }
        }
    }

    /// <summary>
    /// Renders outgoing and incoming slides in <see cref="NaiveCarouselEffect.Fade"/> mode.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    private void RenderFadeSlides(IGraphicsContext context)
    {
        if (
            _fadeFromIndex >= 0
            && _fadeFromIndex < _slides.Count
            && _fadeFromIndex != _currentIndex
            && _fadeProgress < 1.0
        )
        {
            _slides[_fadeFromIndex].Render(context);
        }

        if (_currentIndex >= 0 && _currentIndex < _slides.Count)
        {
            _slides[_currentIndex].Render(context);
        }
    }

    /// <summary>
    /// Renders depth-sorted, scaled 3D-style focus and side cards in <see cref="NaiveCarouselEffect.Card"/> mode.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    private void RenderCardSlides(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        (double cardW, double cardH) = ComputeSlideDimensions(Bounds.Width, Bounds.Height);
        double primaryViewport =
            _direction == NaiveCarouselDirection.Horizontal ? Bounds.Width : Bounds.Height;
        double cardSpacing = primaryViewport * CardOffsetRatio;
        double activePos =
            _displayPosition + (cardSpacing > 1.0 ? -_dragOffsetPx / cardSpacing : 0.0);

        _cardRenderOrder.Clear();
        _cardVisualRects.Clear();

        for (int i = 0; i < _slides.Count; i++)
        {
            double delta = ComputeSlideSignedDelta(i, activePos);
            double absDelta = Math.Abs(delta);
            if (absDelta <= 1.65)
            {
                _cardRenderOrder.Add((i, delta, absDelta));
            }
        }

        // Paint farthest side cards first so the active center card always renders on top with crisp elevation.
        _cardRenderOrder.Sort((a, b) => b.AbsDelta.CompareTo(a.AbsDelta));

        double centerX = Bounds.X + Bounds.Width * 0.5;
        double centerY = Bounds.Y + Bounds.Height * 0.5;
        double radius = _borderRadiusOverride ?? NaiveTheme.Metrics.BorderRadius;

        for (int k = 0; k < _cardRenderOrder.Count; k++)
        {
            (int index, double delta, double absDelta) = _cardRenderOrder[k];
            double t = Math.Clamp(absDelta, 0.0, 1.0);
            double scale = 1.0 + (SideCardScale - 1.0) * t;
            double offset = delta * cardSpacing;

            double targetCenterX =
                _direction == NaiveCarouselDirection.Horizontal ? centerX + offset : centerX;
            double targetCenterY =
                _direction == NaiveCarouselDirection.Vertical ? centerY + offset : centerY;

            double scaledW = cardW * scale;
            double scaledH = cardH * scale;
            Rect visualRect = new(
                targetCenterX - scaledW * 0.5,
                targetCenterY - scaledH * 0.5,
                scaledW,
                scaledH
            );
            _cardVisualRects.Add(
                (
                    index,
                    new Rect(visualRect.X - Bounds.X, visualRect.Y - Bounds.Y, scaledW, scaledH),
                    absDelta
                )
            );

            // Subtle elevation shadow makes the centered active card pop cleanly over flanking cards.
            double shadowBlur = 16.0 - 6.0 * t;
            context.DrawBoxShadow(visualRect, radius, shadowBlur, palette.ShadowColor, 0.0, 4.0);

            Point resting =
                index < _restingOrigins.Count
                    ? _restingOrigins[index]
                    : new Point(centerX - cardW * 0.5, centerY - cardH * 0.5);
            double restingCenterX = resting.X + cardW * 0.5;
            double restingCenterY = resting.Y + cardH * 0.5;

            context.Save();
            try
            {
                context.Translate(targetCenterX, targetCenterY);
                context.Scale(scale, scale);
                context.Translate(-restingCenterX, -restingCenterY);
                _slides[index].Render(context);
            }
            finally
            {
                context.Restore();
            }

            // Soft depth scrim dims flanking side cards gently so the center slide stands out.
            if (t > 0.02)
            {
                byte veilAlpha = (byte)Math.Round((palette.IsDark ? 68.0 : 42.0) * t);
                Color veil = palette.IsDark
                    ? Color.FromArgb(veilAlpha, 0, 0, 0)
                    : Color.FromArgb(veilAlpha, 255, 255, 255);
                context.FillRoundedRectangle(visualRect, radius, radius, veil);
            }
        }
    }

    /// <summary>
    /// Draws built-in NaiveUI circular dots or expanding line bars along <see cref="DotPlacement"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    private void RenderBuiltInDots(IGraphicsContext context)
    {
        _dotHitRects.Clear();
        int count = _slides.Count;
        if (count <= 1)
        {
            return;
        }

        bool verticalTrack =
            _dotPlacement is NaiveCarouselDotPlacement.Left or NaiveCarouselDotPlacement.Right;
        bool isLine = _dotType == NaiveCarouselDotType.Line;

        double gap = isLine ? 8.0 : 10.0;
        double inactiveLen = isLine ? 16.0 : 8.0;
        double activeLen = isLine ? 24.0 : 8.0;
        double thickness = isLine ? 4.0 : 8.0;

        double totalPrimary = (count - 1) * (inactiveLen + gap) + activeLen;
        double edgeInset = 12.0;

        double startX;
        double startY;

        switch (_dotPlacement)
        {
            case NaiveCarouselDotPlacement.Top:
                startX = Bounds.X + (Bounds.Width - totalPrimary) * 0.5;
                startY = Bounds.Y + edgeInset;
                break;

            case NaiveCarouselDotPlacement.Left:
                startX = Bounds.X + edgeInset;
                startY = Bounds.Y + (Bounds.Height - totalPrimary) * 0.5;
                break;

            case NaiveCarouselDotPlacement.Right:
                startX = Bounds.Right - edgeInset - thickness;
                startY = Bounds.Y + (Bounds.Height - totalPrimary) * 0.5;
                break;

            case NaiveCarouselDotPlacement.Bottom:
            default:
                startX = Bounds.X + (Bounds.Width - totalPrimary) * 0.5;
                startY = Bounds.Bottom - edgeInset - thickness;
                break;
        }

        Color activeFill = Color.FromHex("#FFFFFF");
        Color inactiveFill = Color.FromArgb(128, 255, 255, 255);
        Color hoverFill = Color.FromArgb(200, 255, 255, 255);
        Color shadowHalo = Color.FromArgb(40, 0, 0, 0);

        double cursor = 0.0;
        for (int i = 0; i < count; i++)
        {
            bool active = i == _currentIndex;
            bool hovered = i == _hoveredDot;
            double len = active ? activeLen : inactiveLen;

            Rect drawRect = verticalTrack
                ? new Rect(startX, startY + cursor, thickness, len)
                : new Rect(startX + cursor, startY, len, thickness);

            double r = thickness * 0.5;
            // Subtle shadow under each dot guarantees legibility on bright white slides.
            Rect shadowRect = new(
                drawRect.X - 0.5,
                drawRect.Y + 0.5,
                drawRect.Width + 1.0,
                drawRect.Height + 1.0
            );
            context.FillRoundedRectangle(shadowRect, r + 0.5, r + 0.5, shadowHalo);

            Color fill = active ? activeFill : (hovered ? hoverFill : inactiveFill);
            context.FillRoundedRectangle(drawRect, r, r, fill);

            // Generous hit rect around slim line indicators makes clicking/hovering effortless.
            _dotHitRects.Add(
                new Rect(
                    drawRect.X - Bounds.X - 4.0,
                    drawRect.Y - Bounds.Y - 4.0,
                    drawRect.Width + 8.0,
                    drawRect.Height + 8.0
                )
            );

            cursor += len + gap;
        }
    }

    /// <summary>
    /// Draws built-in NaiveUI translucent glass Prev/Next arrow buttons in the corner clear of dots.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    private void RenderBuiltInArrows(IGraphicsContext context)
    {
        double rightInset =
            _showDots && _dotPlacement == NaiveCarouselDotPlacement.Right
                ? 32.0
                : (_effect == NaiveCarouselEffect.Card ? 24.0 : 12.0);
        double bottomInset = _effect == NaiveCarouselEffect.Card ? 22.0 : 12.0;

        Rect prevWindowRect;
        Rect nextWindowRect;

        if (_direction == NaiveCarouselDirection.Horizontal)
        {
            double nextX = Bounds.Right - rightInset - ArrowButtonSize;
            double prevX = nextX - ArrowButtonGap - ArrowButtonSize;
            double y = Bounds.Bottom - bottomInset - ArrowButtonSize;
            prevWindowRect = new Rect(prevX, y, ArrowButtonSize, ArrowButtonSize);
            nextWindowRect = new Rect(nextX, y, ArrowButtonSize, ArrowButtonSize);
        }
        else
        {
            double x = Bounds.Right - rightInset - ArrowButtonSize;
            double nextY = Bounds.Bottom - bottomInset - ArrowButtonSize;
            double prevY = nextY - ArrowButtonGap - ArrowButtonSize;
            prevWindowRect = new Rect(x, prevY, ArrowButtonSize, ArrowButtonSize);
            nextWindowRect = new Rect(x, nextY, ArrowButtonSize, ArrowButtonSize);
        }

        _prevArrowLocalRect = new Rect(
            prevWindowRect.X - Bounds.X,
            prevWindowRect.Y - Bounds.Y,
            prevWindowRect.Width,
            prevWindowRect.Height
        );
        _nextArrowLocalRect = new Rect(
            nextWindowRect.X - Bounds.X,
            nextWindowRect.Y - Bounds.Y,
            nextWindowRect.Width,
            nextWindowRect.Height
        );

        bool canPrev = _loop || _currentIndex > 0;
        bool canNext = _loop || _currentIndex < GetMaxValidIndex();

        NaiveIconKind prevIcon =
            _direction == NaiveCarouselDirection.Horizontal
                ? NaiveIconKind.ChevronLeft
                : NaiveIconKind.ChevronUp;
        NaiveIconKind nextIcon =
            _direction == NaiveCarouselDirection.Horizontal
                ? NaiveIconKind.ChevronRight
                : NaiveIconKind.ChevronDown;

        DrawArrowButton(context, prevWindowRect, prevIcon, canPrev, _hoveredArrow == 0);
        DrawArrowButton(context, nextWindowRect, nextIcon, canNext, _hoveredArrow == 1);
    }

    /// <summary>
    /// Draws a single translucent rounded-square NaiveUI carousel navigation arrow button.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Button bounds in window coordinates.
    /// </param>
    /// <param name="icon">
    /// Chevron icon kind.
    /// </param>
    /// <param name="enabled">
    /// Whether navigation in this direction is allowed.
    /// </param>
    /// <param name="hovered">
    /// Whether the pointer is hovering over this arrow button.
    /// </param>
    private static void DrawArrowButton(
        IGraphicsContext context,
        Rect rect,
        NaiveIconKind icon,
        bool enabled,
        bool hovered
    )
    {
        Color bg = !enabled
            ? Color.FromArgb(32, 0, 0, 0)
            : (hovered ? Color.FromArgb(116, 0, 0, 0) : Color.FromArgb(68, 0, 0, 0));
        Color fg = enabled ? Color.FromHex("#FFFFFF") : Color.FromArgb(110, 255, 255, 255);

        context.FillRoundedRectangle(rect, 8.0, 8.0, bg);

        const double iconSize = 14.0;
        Rect iconRect = new(
            rect.X + (rect.Width - iconSize) * 0.5,
            rect.Y + (rect.Height - iconSize) * 0.5,
            iconSize,
            iconSize
        );
        NaiveIcons.Draw(context, icon, iconRect, fg);
    }

    /// <summary>
    /// Rebuilds the panel's visual children list from <see cref="_slides"/> and any custom slots.
    /// </summary>
    private void RebuildVisualChildren()
    {
        Clear();
        for (int i = 0; i < _slides.Count; i++)
        {
            Add(_slides[i]);
        }

        _customArrowElement = null;
        _customDotsElement = null;
        RebuildCustomSlots();
        InvalidateMeasure();
        InvalidateArrange();
        InvalidateVisual();
    }

    /// <summary>
    /// Rebuilds custom <see cref="RenderArrow"/> and <see cref="RenderDots"/> slot elements with updated slide state.
    /// </summary>
    private void RebuildCustomSlots()
    {
        if (_customArrowElement is not null)
        {
            Remove(_customArrowElement);
            _customArrowElement = null;
        }

        if (_customDotsElement is not null)
        {
            Remove(_customDotsElement);
            _customDotsElement = null;
        }

        if (_slides.Count <= 1)
        {
            return;
        }

        NaiveCarouselSlotContext? ctx = null;

        if (_showArrow && _renderArrow is not null)
        {
            ctx ??= new NaiveCarouselSlotContext(_slides.Count, _currentIndex, Prev, Next, To);
            _customArrowElement = _renderArrow(ctx);
            if (_customArrowElement is not null)
            {
                Add(_customArrowElement);
            }
        }

        if (_showDots && _renderDots is not null)
        {
            ctx ??= new NaiveCarouselSlotContext(_slides.Count, _currentIndex, Prev, Next, To);
            _customDotsElement = _renderDots(ctx);
            if (_customDotsElement is not null)
            {
                Add(_customDotsElement);
            }
        }

        InvalidateArrange();
    }

    /// <summary>
    /// Starts or stops the autoplay timer based on <see cref="Autoplay"/>, attachment, hover, and drag states.
    /// </summary>
    private void SyncAutoplayTimer()
    {
        StopAutoplayTimer();

        if (
            !_autoplay
            || !_isAttached
            || !Application.IsRunning
            || _slides.Count <= 1
            || _isPointerOver
            || _isPointerDown
        )
        {
            return;
        }

        DispatcherTimer timer = new(TimeSpan.FromMilliseconds(_interval));
        timer.Tick += () =>
        {
            if (
                !_isAttached
                || !_autoplay
                || _isPointerOver
                || _isPointerDown
                || _slides.Count <= 1
            )
            {
                return;
            }

            if (_loop || _currentIndex < GetMaxValidIndex())
            {
                Next();
            }
            else
            {
                To(0);
            }
        };
        _autoplayTimer = timer;
        timer.Start();
    }

    /// <summary>
    /// Stops, disposes, and clears any active autoplay timer.
    /// </summary>
    private void StopAutoplayTimer()
    {
        if (_autoplayTimer is not null)
        {
            _autoplayTimer.Stop();
            _autoplayTimer.Dispose();
            _autoplayTimer = null;
        }
    }

    /// <summary>
    /// Releases mouse capture held during a drag gesture.
    /// </summary>
    private void ReleaseDragCapture()
    {
        if (_captureWindow is not null)
        {
            _captureWindow.ReleaseMouseCapture();
            _captureWindow = null;
        }

        _isPointerDown = false;
        _isDragging = false;
        _dragOffsetPx = 0.0;
    }

    /// <summary>
    /// Computes individual slide width and height for the current <see cref="Effect"/> and <see cref="Direction"/>.
    /// </summary>
    /// <param name="viewportW">
    /// Viewport width in DIPs.
    /// </param>
    /// <param name="viewportH">
    /// Viewport height in DIPs.
    /// </param>
    /// <returns>
    /// Individual slide width and height in DIPs.
    /// </returns>
    private (double SlideW, double SlideH) ComputeSlideDimensions(
        double viewportW,
        double viewportH
    )
    {
        if (_effect == NaiveCarouselEffect.Card)
        {
            return _direction == NaiveCarouselDirection.Horizontal
                ? (viewportW * CardExtentRatio, viewportH * CardCrossRatio)
                : (viewportW * CardCrossRatio, viewportH * CardExtentRatio);
        }

        if (_effect == NaiveCarouselEffect.Fade)
        {
            return (viewportW, viewportH);
        }

        int perView = GetEffectiveSlidesPerView();
        if (_direction == NaiveCarouselDirection.Horizontal)
        {
            double w = Math.Max(0.0, (viewportW - _spaceBetween * (perView - 1)) / perView);
            return (w, viewportH);
        }

        double h = Math.Max(0.0, (viewportH - _spaceBetween * (perView - 1)) / perView);
        return (viewportW, h);
    }

    /// <summary>
    /// Computes center-to-center slide pitch in DIPs along the active axis.
    /// </summary>
    /// <param name="viewportW">
    /// Viewport width in DIPs.
    /// </param>
    /// <param name="viewportH">
    /// Viewport height in DIPs.
    /// </param>
    /// <returns>
    /// Slide step pitch in DIPs.
    /// </returns>
    private double GetSlidePitch(double viewportW, double viewportH)
    {
        (double slideW, double slideH) = ComputeSlideDimensions(viewportW, viewportH);
        if (_effect == NaiveCarouselEffect.Card)
        {
            return (_direction == NaiveCarouselDirection.Horizontal ? viewportW : viewportH)
                * CardOffsetRatio;
        }

        return (_direction == NaiveCarouselDirection.Horizontal ? slideW : slideH) + _spaceBetween;
    }

    /// <summary>
    /// Computes leading offset used when <see cref="CenteredSlides"/> is enabled in <see cref="NaiveCarouselEffect.Slide"/> mode.
    /// </summary>
    /// <param name="viewportW">
    /// Viewport width in DIPs.
    /// </param>
    /// <param name="viewportH">
    /// Viewport height in DIPs.
    /// </param>
    /// <param name="slideW">
    /// Single slide width in DIPs.
    /// </param>
    /// <param name="slideH">
    /// Single slide height in DIPs.
    /// </param>
    /// <returns>
    /// Leading pixel offset along the active axis.
    /// </returns>
    private double GetCenteredLeadOffset(
        double viewportW,
        double viewportH,
        double slideW,
        double slideH
    )
    {
        if (!_centeredSlides || _effect != NaiveCarouselEffect.Slide)
        {
            return 0.0;
        }

        return _direction == NaiveCarouselDirection.Horizontal
            ? (viewportW - slideW) * 0.5
            : (viewportH - slideH) * 0.5;
    }

    /// <summary>
    /// Computes effective <see cref="SlidesPerView"/> clamped to at most the slide count.
    /// </summary>
    /// <returns>
    /// Effective visible slide count.
    /// </returns>
    private int GetEffectiveSlidesPerView()
    {
        if (_effect != NaiveCarouselEffect.Slide || _slides.Count == 0)
        {
            return 1;
        }

        return Math.Clamp(_slidesPerView, 1, _slides.Count);
    }

    /// <summary>
    /// Computes the maximum valid slide index when <see cref="Loop"/> is disabled.
    /// </summary>
    /// <returns>
    /// Highest valid slide index.
    /// </returns>
    private int GetMaxValidIndex()
    {
        if (_slides.Count == 0)
        {
            return 0;
        }

        if (_effect == NaiveCarouselEffect.Slide && !_loop && !_centeredSlides)
        {
            return Math.Max(0, _slides.Count - GetEffectiveSlidesPerView());
        }

        return _slides.Count - 1;
    }

    /// <summary>
    /// Normalizes a requested index respecting <see cref="Loop"/> and <see cref="GetMaxValidIndex"/>.
    /// </summary>
    /// <param name="index">
    /// Raw slide index.
    /// </param>
    /// <returns>
    /// Valid zero-based slide index.
    /// </returns>
    private int NormalizeIndex(int index)
    {
        int count = _slides.Count;
        if (count == 0)
        {
            return 0;
        }

        if (_loop)
        {
            int mod = index % count;
            return mod < 0 ? mod + count : mod;
        }

        return Math.Clamp(index, 0, GetMaxValidIndex());
    }

    /// <summary>
    /// Re-clamps <see cref="_currentIndex"/> after <see cref="SlidesPerView"/> or slide count changes.
    /// </summary>
    private void ClampCurrentIndexAfterChange()
    {
        if (_slides.Count == 0)
        {
            _currentIndex = 0;
            _displayPosition = 0.0;
            return;
        }

        int clamped = NormalizeIndex(_currentIndex);
        _currentIndex = clamped;
        if (!_isAnimating)
        {
            _displayPosition = clamped;
        }
    }

    /// <summary>
    /// Computes signed visual slide distance from <paramref name="referencePos"/> wrapping smoothly when <see cref="Loop"/> is enabled.
    /// </summary>
    /// <param name="slideIndex">
    /// Slide index being positioned.
    /// </param>
    /// <param name="referencePos">
    /// Continuous active track position in slide units.
    /// </param>
    /// <returns>
    /// Signed offset in slide units.
    /// </returns>
    private double ComputeSlideSignedDelta(int slideIndex, double referencePos)
    {
        int count = _slides.Count;
        double delta = slideIndex - referencePos;
        if (!_loop || count <= 1)
        {
            return delta;
        }

        // Preserve positive [0, perView) slots in multi-slide non-centered mode while wrapping excess slides smoothly.
        double wrapPivot =
            _effect == NaiveCarouselEffect.Slide && !_centeredSlides
                ? Math.Max(GetEffectiveSlidesPerView(), count * 0.5)
                : count * 0.5;

        double wrapped = ((delta % count) + count) % count;
        if (wrapped >= wrapPivot)
        {
            wrapped -= count;
        }

        return wrapped;
    }

    /// <summary>
    /// Computes shortest signed track delta from <paramref name="fromPos"/> to <paramref name="targetIndex"/>.
    /// </summary>
    /// <param name="fromPos">
    /// Current continuous track position.
    /// </param>
    /// <param name="targetIndex">
    /// Target slide index.
    /// </param>
    /// <returns>
    /// Shortest signed step in slide units.
    /// </returns>
    private double ComputeShortestDelta(double fromPos, int targetIndex)
    {
        int count = _slides.Count;
        double delta = targetIndex - fromPos;
        if (!_loop || count <= 1)
        {
            return delta;
        }

        double wrapped = ((delta % count) + count) % count;
        if (wrapped >= count * 0.5)
        {
            wrapped -= count;
        }

        return wrapped;
    }

    /// <summary>
    /// Finds the built-in indicator dot containing <paramref name="localPoint"/>, or <c>-1</c>.
    /// </summary>
    /// <param name="localPoint">
    /// Local pointer coordinates.
    /// </param>
    /// <returns>
    /// Zero-based dot index, or <c>-1</c>.
    /// </returns>
    private int HitTestDot(Point localPoint)
    {
        for (int i = 0; i < _dotHitRects.Count; i++)
        {
            if (_dotHitRects[i].Contains(localPoint))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Finds the front-most card containing <paramref name="localPoint"/> in <see cref="NaiveCarouselEffect.Card"/> mode, or <c>-1</c>.
    /// </summary>
    /// <param name="localPoint">
    /// Local pointer coordinates.
    /// </param>
    /// <returns>
    /// Matching slide index, or <c>-1</c>.
    /// </returns>
    private int HitTestSideCard(Point localPoint)
    {
        // _cardVisualRects is ordered back-to-front, so iterate backwards to hit the front-most card first.
        for (int i = _cardVisualRects.Count - 1; i >= 0; i--)
        {
            if (_cardVisualRects[i].LocalRect.Contains(localPoint))
            {
                return _cardVisualRects[i].Index;
            }
        }

        return -1;
    }
}
