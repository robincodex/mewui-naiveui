using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Options controlling a single <see cref="NaiveMessage"/> toast notification.
/// </summary>
public sealed record NaiveMessageOptions
{
    /// <summary>
    /// Gets or sets the message content text.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Gets or sets the semantic status icon and accent color.
    /// </summary>
    public NaiveStatus Status { get; init; } = NaiveStatus.Info;

    /// <summary>
    /// Gets or sets a value indicating whether to display a loading spinner icon instead of a status icon.
    /// </summary>
    public bool IsLoading { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can dismiss the toast manually.
    /// </summary>
    public bool IsClosable { get; init; }

    /// <summary>
    /// Gets or sets auto-dismissal duration in milliseconds; set to <c>0</c> to keep the toast open until closed.
    /// </summary>
    public int DurationMs { get; init; } = 3000;
}

/// <summary>
/// Handle representing an active <see cref="NaiveMessage"/> toast instance that can be dismissed programmatically.
/// </summary>
public sealed class NaiveMessageHandle
{
    /// <summary>
    /// Callback invoked when the message is closed.
    /// </summary>
    private readonly Action _dismiss;

    /// <summary>
    /// Tracks whether this message has already been dismissed.
    /// </summary>
    private bool _isDismissed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMessageHandle"/> class.
    /// </summary>
    /// <param name="dismiss">
    /// Dismissal callback registered by <see cref="NaiveMessageService"/>.
    /// </param>
    internal NaiveMessageHandle(Action dismiss)
    {
        _dismiss = dismiss;
    }

    /// <summary>
    /// Gets a value indicating whether this toast has already been dismissed.
    /// </summary>
    public bool IsDismissed => _isDismissed;

    /// <summary>
    /// Dismisses the toast immediately if still visible.
    /// </summary>
    public void Close()
    {
        if (_isDismissed)
        {
            return;
        }

        _isDismissed = true;
        _dismiss();
    }
}

/// <summary>
/// Renders a single floating NaiveUI toast message pill matching Sketch <c>反馈/信息</c>.
/// </summary>
internal sealed class NaiveMessageToast : UserControl
{
    /// <summary>
    /// Leading status or loading vector icon.
    /// </summary>
    private readonly NaiveIcon _icon;

    /// <summary>
    /// Message text block.
    /// </summary>
    private readonly TextBlock _textBlock;

    /// <summary>
    /// Optional close button.
    /// </summary>
    private readonly NaiveButton _closeButton;

    /// <summary>
    /// Semantic status used to refresh icon accent colors across theme switches.
    /// </summary>
    private readonly NaiveStatus _status;

    /// <summary>
    /// Whether the loading spinner icon is displayed.
    /// </summary>
    private readonly bool _isLoading;

    /// <summary>
    /// NaiveUI enter easing curve matching CSS <c>cubic-bezier(0, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> EnterEasing = Easing.CubicBezier(
        0.0,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// NaiveUI leave easing curve matching CSS <c>cubic-bezier(0.4, 0, 1, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> LeaveEasing = Easing.CubicBezier(
        0.4,
        0.0,
        1.0,
        1.0
    );

    /// <summary>
    /// Active VSync animation clock driving enter/leave fade and vertical slide offsets.
    /// </summary>
    private AnimationClock? _animationClock;

    /// <summary>
    /// Current animation visibility progress in <c>[0, 1]</c>.
    /// </summary>
    private double _progress = 1.0;

    /// <summary>
    /// Tracks whether the leave animation is already running.
    /// </summary>
    private bool _isLeaving;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMessageToast"/> class.
    /// </summary>
    /// <param name="options">
    /// Message display options.
    /// </param>
    /// <param name="onClose">
    /// Callback invoked when the close button is clicked.
    /// </param>
    internal NaiveMessageToast(NaiveMessageOptions options, Action onClose)
    {
        _status = options.Status;
        _isLoading = options.IsLoading;

        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Top;
        MinHeight = NaiveTheme.Metrics.MessageHeight;
        Padding = new Thickness(16, 10, 16, 10);

        _icon = new NaiveIcon(
            options.IsLoading ? NaiveIconKind.Loading : NaiveIcons.FromStatus(options.Status),
            18.0
        )
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
        };

        _textBlock = new TextBlock
        {
            Text = options.Content,
            FontSize = 14.0,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 520.0,
        };

        _closeButton = new NaiveButton
        {
            Icon = NaiveIconKind.Close,
            IsQuaternary = true,
            ButtonSize = NaiveSize.Tiny,
            IsVisible = options.IsClosable,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
        };
        _closeButton.Click += onClose;

        StackPanel row = new()
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.Add(_icon);
        row.Add(_textBlock);
        row.Add(_closeButton);

        Content = row;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Plays the NaiveUI top-edge slide-down and fade-in transition for this toast.
    /// </summary>
    internal void AnimateIn()
    {
        StopAnimation();
        if (!Application.IsRunning)
        {
            _progress = 1.0;
            Opacity = 1.0;
            Margin = new Thickness(0);
            return;
        }

        _progress = 0.0;
        ApplyVisualProgress(0.0, -24.0);

        AnimationClock clock = new(TimeSpan.FromMilliseconds(240), EnterEasing)
        {
            TickCallback = p =>
            {
                _progress = Math.Clamp(p, 0.0, 1.0);
                ApplyVisualProgress(_progress, -24.0 * (1.0 - _progress));
            },
            CompletedCallback = () =>
            {
                _progress = 1.0;
                _animationClock = null;
                ApplyVisualProgress(1.0, 0.0);
            },
        };
        _animationClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Plays the NaiveUI upward retract and fade-out transition, invoking <paramref name="onCompleted"/> when done.
    /// </summary>
    /// <param name="onCompleted">
    /// Callback invoked once the toast is completely hidden.
    /// </param>
    internal void AnimateOut(Action onCompleted)
    {
        if (_isLeaving)
        {
            return;
        }

        _isLeaving = true;
        StopAnimation();

        if (!Application.IsRunning)
        {
            _progress = 0.0;
            onCompleted();
            return;
        }

        double startProgress = _progress;
        AnimationClock clock = new(TimeSpan.FromMilliseconds(180), LeaveEasing)
        {
            TickCallback = p =>
            {
                _progress = Math.Clamp(startProgress * (1.0 - p), 0.0, 1.0);
                ApplyVisualProgress(_progress, -18.0 * p);
            },
            CompletedCallback = () =>
            {
                _progress = 0.0;
                _animationClock = null;
                onCompleted();
            },
        };
        _animationClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Stops any active enter/leave animation clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        StopAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Applies opacity and zero-sum vertical margin offset so sibling toasts do not jitter during slide transitions.
    /// </summary>
    /// <param name="opacity">
    /// Target toast opacity in <c>[0, 1]</c>.
    /// </param>
    /// <param name="offsetY">
    /// Vertical pixel translation in DIPs.
    /// </param>
    private void ApplyVisualProgress(double opacity, double offsetY)
    {
        Opacity = opacity;
        Margin = new Thickness(0.0, offsetY, 0.0, -offsetY);
    }

    /// <summary>
    /// Stops and releases the active <see cref="AnimationClock"/> if running.
    /// </summary>
    private void StopAnimation()
    {
        if (_animationClock is not null)
        {
            _animationClock.Stop();
            _animationClock = null;
        }
    }

    /// <summary>
    /// Updates toast text and icon colors when the active theme changes.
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
    /// Renders the elevated NaiveUI toast capsule with soft drop shadow and popover surface color.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        context.DrawBoxShadow(rect, radius, 18.0, palette.ShadowColor, 0.0, 6.0);
        context.FillRoundedRectangle(rect, radius, radius, palette.PopoverBackground);
    }

    /// <summary>
    /// Synchronizes text and icon colors with the active Light/Dark palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _textBlock.Foreground = palette.Text2;
        _icon.ColorOverride = _isLoading ? palette.Primary : palette.GetSemanticColor(_status);
    }
}

/// <summary>
/// Window-scoped overlay service managing a top-centered vertical stack of <see cref="NaiveMessageToast"/> items.
/// </summary>
public sealed class NaiveMessageService : IOverlayService
{
    /// <summary>
    /// Owner window overlay layer where the message stack container is mounted.
    /// </summary>
    private readonly OverlayLayer _overlayLayer;

    /// <summary>
    /// Vertical container stacking active toasts near the top center of the window.
    /// </summary>
    private readonly StackPanel _container;

    /// <summary>
    /// Tracks active toast elements and their auto-dismiss timers for cleanup.
    /// </summary>
    private readonly Dictionary<NaiveMessageToast, DispatcherTimer?> _activeTimers = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveMessageService"/> class bound to an <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="overlayLayer">
    /// Target window's overlay layer.
    /// </param>
    public NaiveMessageService(OverlayLayer overlayLayer)
    {
        _overlayLayer = overlayLayer ?? throw new ArgumentNullException(nameof(overlayLayer));
        _container = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16, 18, 16, 0),
            ClipToBounds = false,
        };
    }

    /// <summary>
    /// Gets the number of currently visible messages in this window.
    /// </summary>
    public int ActiveCount => _activeTimers.Count;

    /// <summary>
    /// Displays a new toast message according to <paramref name="options"/>.
    /// </summary>
    /// <param name="options">
    /// Message content, status, closability, and auto-dismiss duration.
    /// </param>
    /// <returns>
    /// A <see cref="NaiveMessageHandle"/> that can close the message early.
    /// </returns>
    public NaiveMessageHandle Show(NaiveMessageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Mount the shared toast stack container into the window OverlayLayer on first message.
        if (!_overlayLayer.Contains(_container))
        {
            _overlayLayer.Add(_container);
        }

        NaiveMessageToast? toast = null;
        NaiveMessageHandle handle = new(() =>
        {
            if (toast is not null)
            {
                RemoveToast(toast);
            }
        });

        toast = new NaiveMessageToast(options, handle.Close);
        _container.Add(toast);
        toast.AnimateIn();

        DispatcherTimer? timer = null;
        if (options.DurationMs > 0 && Application.IsRunning)
        {
            timer = new DispatcherTimer(TimeSpan.FromMilliseconds(options.DurationMs));
            timer.Tick += () => handle.Close();
            timer.Start();
        }

        _activeTimers[toast] = timer;
        return handle;
    }

    /// <summary>
    /// Dismisses all currently active toast messages in this window.
    /// </summary>
    public void ClearAll()
    {
        foreach (NaiveMessageToast toast in _activeTimers.Keys.ToList())
        {
            RemoveToast(toast);
        }
    }

    /// <summary>
    /// Immediately stops all timers and detaches all toast elements without running leave animations (used when the host window closes).
    /// </summary>
    internal void ClearAllImmediate()
    {
        foreach (KeyValuePair<NaiveMessageToast, DispatcherTimer?> pair in _activeTimers.ToList())
        {
            pair.Value?.Stop();
            pair.Value?.Dispose();
            _container.Remove(pair.Key);
        }

        _activeTimers.Clear();
        if (_overlayLayer.Contains(_container))
        {
            _overlayLayer.Remove(_container);
        }
    }

    /// <summary>
    /// Removes a single toast from the overlay stack and stops/disposes its timer.
    /// </summary>
    /// <param name="toast">
    /// Toast instance to remove.
    /// </param>
    private void RemoveToast(NaiveMessageToast toast)
    {
        // Guard against re-entrant or duplicate dismissal (e.g. close click racing with auto-dismiss timer).
        if (!_activeTimers.Remove(toast, out DispatcherTimer? timer))
        {
            return;
        }

        timer?.Stop();
        timer?.Dispose();

        void Detach()
        {
            _container.Remove(toast);

            // Detach the container from OverlayLayer once empty to avoid unnecessary layout overhead.
            if (
                _container.Count == 0
                && _activeTimers.Count == 0
                && _overlayLayer.Contains(_container)
            )
            {
                _overlayLayer.Remove(_container);
            }
        }

        if (Application.IsRunning)
        {
            toast.AnimateOut(Detach);
        }
        else
        {
            Detach();
        }
    }
}

/// <summary>
/// Static entry point for displaying NaiveUI floating toast messages inside a <see cref="Window"/>'s <see cref="OverlayLayer"/>.
/// </summary>
public static class NaiveMessage
{
    /// <summary>
    /// Resolves or registers the <see cref="NaiveMessageService"/> attached to <paramref name="window"/>.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <returns>
    /// The window's <see cref="NaiveMessageService"/>.
    /// </returns>
    public static NaiveMessageService GetService(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return window.OverlayLayer.GetOrCreateService(layer =>
        {
            NaiveMessageService service = new(layer);
            window.Closed += service.ClearAllImmediate;
            return service;
        });
    }

    /// <summary>
    /// Displays a toast message using explicit <see cref="NaiveMessageOptions"/>.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <param name="options">
    /// Toast configuration options.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveMessageHandle Show(Window window, NaiveMessageOptions options) =>
        GetService(window).Show(options);

    /// <summary>
    /// Displays an informational toast message.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <param name="content">
    /// Message text.
    /// </param>
    /// <param name="durationMs">
    /// Auto-dismiss duration in milliseconds.
    /// </param>
    /// <param name="closable">
    /// Whether to display a close button.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveMessageHandle Info(
        Window window,
        string content,
        int durationMs = 3000,
        bool closable = false
    ) =>
        Show(
            window,
            new NaiveMessageOptions
            {
                Content = content,
                Status = NaiveStatus.Info,
                DurationMs = durationMs,
                IsClosable = closable,
            }
        );

    /// <summary>
    /// Displays a success toast message.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <param name="content">
    /// Message text.
    /// </param>
    /// <param name="durationMs">
    /// Auto-dismiss duration in milliseconds.
    /// </param>
    /// <param name="closable">
    /// Whether to display a close button.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveMessageHandle Success(
        Window window,
        string content,
        int durationMs = 3000,
        bool closable = false
    ) =>
        Show(
            window,
            new NaiveMessageOptions
            {
                Content = content,
                Status = NaiveStatus.Success,
                DurationMs = durationMs,
                IsClosable = closable,
            }
        );

    /// <summary>
    /// Displays a warning toast message.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <param name="content">
    /// Message text.
    /// </param>
    /// <param name="durationMs">
    /// Auto-dismiss duration in milliseconds.
    /// </param>
    /// <param name="closable">
    /// Whether to display a close button.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveMessageHandle Warning(
        Window window,
        string content,
        int durationMs = 3000,
        bool closable = false
    ) =>
        Show(
            window,
            new NaiveMessageOptions
            {
                Content = content,
                Status = NaiveStatus.Warning,
                DurationMs = durationMs,
                IsClosable = closable,
            }
        );

    /// <summary>
    /// Displays an error toast message.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <param name="content">
    /// Message text.
    /// </param>
    /// <param name="durationMs">
    /// Auto-dismiss duration in milliseconds.
    /// </param>
    /// <param name="closable">
    /// Whether to display a close button.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveMessageHandle Error(
        Window window,
        string content,
        int durationMs = 3000,
        bool closable = false
    ) =>
        Show(
            window,
            new NaiveMessageOptions
            {
                Content = content,
                Status = NaiveStatus.Error,
                DurationMs = durationMs,
                IsClosable = closable,
            }
        );

    /// <summary>
    /// Displays a loading toast message.
    /// </summary>
    /// <param name="window">
    /// Target host window.
    /// </param>
    /// <param name="content">
    /// Loading description text.
    /// </param>
    /// <param name="durationMs">
    /// Auto-dismiss duration in milliseconds (<c>0</c> keeps it open until closed manually).
    /// </param>
    /// <param name="closable">
    /// Whether to display a close button.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveMessageHandle Loading(
        Window window,
        string content,
        int durationMs = 3000,
        bool closable = false
    ) =>
        Show(
            window,
            new NaiveMessageOptions
            {
                Content = content,
                Status = NaiveStatus.Info,
                IsLoading = true,
                DurationMs = durationMs,
                IsClosable = closable,
            }
        );
}
