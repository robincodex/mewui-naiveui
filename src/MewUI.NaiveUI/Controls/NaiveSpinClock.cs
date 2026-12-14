using System.Diagnostics;
using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Shared on-demand VSync animation clock and NaiveUI Material-style breathing arc spinner renderer.
/// </summary>
/// <remarks>
/// Replicates NaiveUI's <c>BaseLoading</c> dual-phase animation: a 1568.235ms linear outer rotation combined
/// with a 1333ms cubic-bezier (0.4, 0, 0.2, 1) arc expand/contract cycle between 10° and 270° with rounded caps.
/// Driven by MewUI's native <see cref="AnimationClock"/> (synchronized with the engine's VSync render loop rather
/// than OS coarse timers) and started lazily only while at least one control is subscribed and
/// <see cref="Application.IsRunning"/> is <c>true</c>.
/// </remarks>
internal static class NaiveSpinClock
{
    /// <summary>
    /// NaiveUI outer container linear rotation period in seconds (<c>1568.2353ms</c>).
    /// </summary>
    private const double OuterRotationPeriodSeconds = 1.5682352941176;

    /// <summary>
    /// NaiveUI arc breathing expand/contract cycle period in seconds (<c>1333ms</c>).
    /// </summary>
    private const double BreathingCycleSeconds = 1.333;

    /// <summary>
    /// Minimum arc sweep angle in radians (<c>10°</c>).
    /// </summary>
    private const double MinSweepRadians = 10.0 * Math.PI / 180.0;

    /// <summary>
    /// Maximum arc sweep angle in radians (<c>270°</c>).
    /// </summary>
    private const double MaxSweepRadians = 270.0 * Math.PI / 180.0;

    /// <summary>
    /// Standard uniform rotation angular speed in radians per second for generic spinning icons.
    /// </summary>
    private const double UniformRadiansPerSecond = Math.PI * 2.0;

    /// <summary>
    /// Shared rounded stroke cap/join style avoiding per-frame allocations on 60/120Hz spinner redraws.
    /// </summary>
    private static readonly StrokeStyle SpinnerCapStyle = new()
    {
        LineCap = StrokeLineCap.Round,
        LineJoin = StrokeLineJoin.Round,
    };

    /// <summary>
    /// Synchronization lock protecting subscriber set and shared animation clock lifecycle.
    /// </summary>
    private static readonly object SyncRoot = new();

    /// <summary>
    /// Active UI elements requesting repaint notifications on each VSync frame tick.
    /// </summary>
    private static readonly HashSet<UIElement> Subscribers = [];

    /// <summary>
    /// Reusable UI-thread snapshot buffer avoiding per-frame array allocations during VSync ticks.
    /// </summary>
    private static readonly List<UIElement> TickSnapshot = [];

    /// <summary>
    /// Shared monotonic stopwatch epoch for frame-rate-independent animation sampling.
    /// </summary>
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    /// <summary>
    /// Shared MewUI VSync <see cref="AnimationClock"/> active while <see cref="Subscribers"/> is non-empty.
    /// </summary>
    private static AnimationClock? _animationClock;

    /// <summary>
    /// Gets the current number of active spinning UI subscribers.
    /// </summary>
    internal static int SubscriberCount
    {
        get
        {
            lock (SyncRoot)
            {
                return Subscribers.Count;
            }
        }
    }

    /// <summary>
    /// Gets elapsed monotonic seconds from the shared animation clock.
    /// </summary>
    internal static double ElapsedSeconds => Clock.Elapsed.TotalSeconds;

    /// <summary>
    /// Computes the uniform rotation angle in radians for generic spinning icons.
    /// </summary>
    /// <returns>
    /// Angle in radians within <c>[0, 2π)</c>.
    /// </returns>
    internal static double GetAngleRadians() =>
        (Clock.Elapsed.TotalSeconds * UniformRadiansPerSecond) % (Math.PI * 2.0);

    /// <summary>
    /// Computes the start angle and sweep angle (in radians) for NaiveUI's breathing arc spinner at <paramref name="elapsedSeconds"/>.
    /// </summary>
    /// <param name="elapsedSeconds">
    /// Monotonic elapsed time in seconds.
    /// </param>
    /// <returns>
    /// Tuple of clockwise start angle and positive sweep angle in radians.
    /// </returns>
    internal static (double StartAngleRadians, double SweepAngleRadians) ComputeLoadingArc(
        double elapsedSeconds
    )
    {
        double t = Math.Max(0.0, elapsedSeconds);

        // Continuous linear outer container rotation (360° per 1568.235ms).
        double outerAngle = (t / OuterRotationPeriodSeconds) * (Math.PI * 2.0);

        // 1333ms breathing cycle advancing 270° per cycle across 4 phases.
        double cyclePos = t / BreathingCycleSeconds;
        long cycleIndex = (long)Math.Floor(cyclePos);
        double u = cyclePos - cycleIndex;

        double span = MaxSweepRadians - MinSweepRadians;
        double phaseBase = (cycleIndex % 4) * span;

        double headOffset;
        double tailOffset;
        if (u < 0.5)
        {
            // Expand half: leading edge stretches ahead while trailing edge stays anchored.
            double eased = SampleMaterialEase(u * 2.0);
            tailOffset = 0.0;
            headOffset = MinSweepRadians + span * eased;
        }
        else
        {
            // Contract half: trailing edge catches up while leading edge holds at 270°.
            double eased = SampleMaterialEase((u - 0.5) * 2.0);
            tailOffset = span * eased;
            headOffset = MaxSweepRadians;
        }

        double startAngle = -Math.PI * 0.5 + outerAngle + phaseBase + tailOffset;
        double sweepAngle = Math.Max(MinSweepRadians, headOffset - tailOffset);
        return (startAngle, sweepAngle);
    }

    /// <summary>
    /// Draws NaiveUI's signature breathing arc loading spinner centered inside <paramref name="destRect"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="destRect">
    /// Destination bounds in DIPs.
    /// </param>
    /// <param name="color">
    /// Arc stroke color.
    /// </param>
    /// <param name="strokeWidthDip">
    /// Optional explicit stroke thickness in DIPs; auto-scaled from diameter when <c>null</c>.
    /// </param>
    /// <param name="animate">
    /// <c>true</c> to sample live animated angles; <c>false</c> to render a crisp static 240° arc.
    /// </param>
    internal static void DrawNaiveSpinner(
        IGraphicsContext context,
        Rect destRect,
        Color color,
        double? strokeWidthDip = null,
        bool animate = true
    )
    {
        double side = Math.Min(destRect.Width, destRect.Height);
        if (side <= 2.0)
        {
            return;
        }

        // Default NaiveUI stroke ratio matches BaseLoading (~10-12% of icon diameter, clamped cleanly).
        double stroke = strokeWidthDip ?? Math.Clamp(side * 0.115, 1.8, 4.2);
        double radius = Math.Max(1.0, (side - stroke) * 0.5);
        double cx = destRect.X + destRect.Width * 0.5;
        double cy = destRect.Y + destRect.Height * 0.5;

        if (animate && _animationClock is null && Application.IsRunning)
        {
            lock (SyncRoot)
            {
                if (Subscribers.Count > 0)
                {
                    EnsureClockRunningLocked();
                }
            }
        }

        (double startAngle, double sweepAngle) = animate
            ? ComputeLoadingArc(ElapsedSeconds)
            : (-Math.PI * 0.5, Math.PI * 1.35);

        PathGeometry arc = new();
        arc.Arc(
            cx,
            cy,
            radius,
            radius,
            startAngle,
            startAngle + sweepAngle,
            counterClockwise: false
        );

        context.DrawPath(arc, new Pen(color, stroke, SpinnerCapStyle));
    }

    /// <summary>
    /// Registers <paramref name="element"/> for periodic VSync invalidation and starts the shared clock if needed.
    /// </summary>
    /// <param name="element">
    /// Animated control to repaint.
    /// </param>
    internal static void Subscribe(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        lock (SyncRoot)
        {
            Subscribers.Add(element);
            EnsureClockRunningLocked();
        }
    }

    /// <summary>
    /// Unregisters <paramref name="element"/> and stops the shared clock when no subscribers remain.
    /// </summary>
    /// <param name="element">
    /// Control no longer animating.
    /// </param>
    internal static void Unsubscribe(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        lock (SyncRoot)
        {
            if (!Subscribers.Remove(element))
            {
                return;
            }

            if (Subscribers.Count == 0 && _animationClock is not null)
            {
                _animationClock.Stop();
                _animationClock = null;
            }
        }
    }

    /// <summary>
    /// Evaluates CSS <c>cubic-bezier(0.4, 0, 0.2, 1)</c> (Material / NaiveUI standard curve) at normalized time <paramref name="x"/>.
    /// </summary>
    /// <param name="x">
    /// Normalized progress in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Eased output value in <c>[0, 1]</c>.
    /// </returns>
    private static double SampleMaterialEase(double x)
    {
        double clamped = Math.Clamp(x, 0.0, 1.0);
        // Solve X(t) = clamped for cubic-bezier(0.4, 0.0, 0.2, 1.0) using 5 Newton-Raphson iterations.
        double t = clamped;
        for (int i = 0; i < 5; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * 0.4 + 3.0 * inv * t * t * 0.2 + t * t * t;
            double dbx =
                3.0 * inv * inv * 0.4 + 6.0 * inv * t * (0.2 - 0.4) + 3.0 * t * t * (1.0 - 0.2);
            if (Math.Abs(dbx) < 1e-6)
            {
                break;
            }

            t = Math.Clamp(t - (bx - clamped) / dbx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * t * t * 1.0 + t * t * t;
    }

    /// <summary>
    /// Starts the shared VSync <see cref="AnimationClock"/> when an application loop is running.
    /// </summary>
    private static void EnsureClockRunningLocked()
    {
        if (_animationClock is not null || !Application.IsRunning)
        {
            return;
        }

        _animationClock = new AnimationClock(TimeSpan.FromSeconds(1), Easing.Linear)
        {
            RepeatCount = -1,
            TickCallback = HandleFrameTick,
        };
        _animationClock.Start();
    }

    /// <summary>
    /// Invalidates all subscribed controls on every VSync frame tick from <see cref="AnimationManager"/>.
    /// </summary>
    /// <param name="_">
    /// Normalized clock progress (unused because angle sampling uses monotonic <see cref="ElapsedSeconds"/>).
    /// </param>
    private static void HandleFrameTick(double _)
    {
        TickSnapshot.Clear();
        lock (SyncRoot)
        {
            if (Subscribers.Count == 0)
            {
                return;
            }

            foreach (UIElement element in Subscribers)
            {
                TickSnapshot.Add(element);
            }
        }

        try
        {
            for (int i = 0; i < TickSnapshot.Count; i++)
            {
                UIElement element = TickSnapshot[i];
                if (element.IsVisible)
                {
                    element.InvalidateVisual();
                }
            }
        }
        finally
        {
            // Release UIElement references immediately so closed controls remain collectible between frames.
            TickSnapshot.Clear();
        }
    }
}
