using System.Diagnostics;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Shared on-demand animation clock driving smooth 60fps rotation for spinning icons and loading buttons.
/// </summary>
/// <remarks>
/// Uses a single <see cref="DispatcherTimer"/> started lazily only while at least one control is subscribed and
/// <see cref="Application.IsRunning"/> is <c>true</c>, stopping immediately when the last subscriber unsubscribes.
/// </remarks>
internal static class NaiveSpinClock
{
    /// <summary>
    /// Full rotation angular speed in radians per second (1.0 revolution per second, matching NaiveUI CSS spin).
    /// </summary>
    private const double RadiansPerSecond = Math.PI * 2.0;

    /// <summary>
    /// Synchronization lock protecting subscriber set and shared timer lifecycle.
    /// </summary>
    private static readonly object SyncRoot = new();

    /// <summary>
    /// Active UI elements requesting repaint notifications on each spin tick.
    /// </summary>
    private static readonly HashSet<UIElement> Subscribers = [];

    /// <summary>
    /// Shared monotonic stopwatch epoch for continuous frame-rate-independent rotation angles.
    /// </summary>
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    /// <summary>
    /// Shared dispatcher timer active while <see cref="Subscribers"/> is non-empty.
    /// </summary>
    private static DispatcherTimer? _timer;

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
    /// Computes the current rotation angle in radians based on monotonic elapsed time.
    /// </summary>
    /// <returns>
    /// Angle in radians within <c>[0, 2π)</c>.
    /// </returns>
    internal static double GetAngleRadians() =>
        (Clock.Elapsed.TotalSeconds * RadiansPerSecond) % (Math.PI * 2.0);

    /// <summary>
    /// Registers <paramref name="element"/> for periodic invalidation and starts the shared timer if needed.
    /// </summary>
    /// <param name="element">
    /// Spinning control to repaint.
    /// </param>
    internal static void Subscribe(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        lock (SyncRoot)
        {
            Subscribers.Add(element);
            EnsureTimerRunningLocked();
        }
    }

    /// <summary>
    /// Unregisters <paramref name="element"/> and stops the shared timer when no subscribers remain.
    /// </summary>
    /// <param name="element">
    /// Control no longer spinning.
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

            if (Subscribers.Count == 0 && _timer is not null)
            {
                _timer.Stop();
                _timer.Dispose();
                _timer = null;
            }
        }
    }

    /// <summary>
    /// Starts the shared 16ms <see cref="DispatcherTimer"/> when an application loop is running.
    /// </summary>
    private static void EnsureTimerRunningLocked()
    {
        if (_timer is not null || !Application.IsRunning)
        {
            return;
        }

        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16));
        _timer.Tick += HandleTick;
        _timer.Start();
    }

    /// <summary>
    /// Invalidates all subscribed spinning controls on every animation tick.
    /// </summary>
    private static void HandleTick()
    {
        UIElement[] snapshot;
        lock (SyncRoot)
        {
            if (Subscribers.Count == 0)
            {
                return;
            }

            snapshot = [.. Subscribers];
        }

        foreach (UIElement element in snapshot)
        {
            if (element.IsVisible)
            {
                element.InvalidateVisual();
            }
        }
    }
}
