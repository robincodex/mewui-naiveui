using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Configuration options for a <see cref="NaiveNotification"/> card.
/// </summary>
public sealed record NaiveNotificationOptions
{
    /// <summary>
    /// Gets or sets the notification heading title.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets or sets the notification descriptive content.
    /// </summary>
    public string? Content { get; init; }

    /// <summary>
    /// Gets or sets optional metadata text (such as a timestamp) rendered below the body.
    /// </summary>
    public string? Meta { get; init; }

    /// <summary>
    /// Gets or sets the semantic status icon and accent color.
    /// </summary>
    public NaiveStatus Status { get; init; } = NaiveStatus.Default;

    /// <summary>
    /// Gets or sets the screen corner where the notification stacks.
    /// </summary>
    public NaiveNotificationPlacement Placement { get; init; } =
        NaiveNotificationPlacement.TopRight;

    /// <summary>
    /// Gets or sets a value indicating whether the notification shows a close button.
    /// </summary>
    public bool IsClosable { get; init; } = true;

    /// <summary>
    /// Gets or sets auto-dismiss duration in milliseconds; <c>0</c> keeps it open until closed manually.
    /// </summary>
    public int DurationMs { get; init; } = 4500;
}

/// <summary>
/// Handle representing an active <see cref="NaiveNotification"/> card.
/// </summary>
public sealed class NaiveNotificationHandle
{
    /// <summary>
    /// Dismissal callback registered by <see cref="NaiveNotificationService"/>.
    /// </summary>
    private readonly Action _dismiss;

    /// <summary>
    /// Tracks whether this notification has already been dismissed.
    /// </summary>
    private bool _isDismissed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveNotificationHandle"/> class.
    /// </summary>
    /// <param name="dismiss">
    /// Dismissal callback.
    /// </param>
    internal NaiveNotificationHandle(Action dismiss)
    {
        _dismiss = dismiss;
    }

    /// <summary>
    /// Gets a value indicating whether this notification has been dismissed.
    /// </summary>
    public bool IsDismissed => _isDismissed;

    /// <summary>
    /// Dismisses the notification immediately if still open.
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
/// Visual notification card surface matching Sketch <c>反馈/通知</c> (365px wide elevated card).
/// </summary>
internal sealed class NaiveNotificationCard : UserControl
{
    /// <summary>
    /// Optional leading semantic status icon.
    /// </summary>
    private readonly NaiveIcon? _icon;

    /// <summary>
    /// Heading title text block.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Optional body text block.
    /// </summary>
    private readonly TextBlock? _contentBlock;

    /// <summary>
    /// Optional muted timestamp/meta block.
    /// </summary>
    private readonly TextBlock? _metaBlock;

    /// <summary>
    /// Semantic status for theme-reactive icon tinting.
    /// </summary>
    private readonly NaiveStatus _status;

    /// <summary>
    /// Whether the notification is anchored on the left window edge (slides from left instead of right).
    /// </summary>
    private readonly bool _isLeftEdge;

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
    /// Active VSync animation clock driving edge slide-in and slide-out transitions.
    /// </summary>
    private AnimationClock? _animationClock;

    /// <summary>
    /// Current animation visibility progress in <c>[0, 1]</c>.
    /// </summary>
    private double _progress = 1.0;

    /// <summary>
    /// Indicates whether a leave animation is already active.
    /// </summary>
    private bool _isLeaving;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveNotificationCard"/> class.
    /// </summary>
    /// <param name="options">
    /// Notification visual options.
    /// </param>
    /// <param name="onClose">
    /// Close callback.
    /// </param>
    internal NaiveNotificationCard(NaiveNotificationOptions options, Action onClose)
    {
        _status = options.Status;
        _isLeftEdge =
            options.Placement
                is NaiveNotificationPlacement.TopLeft
                    or NaiveNotificationPlacement.BottomLeft;
        Width = 365.0;
        Padding = new Thickness(18, 16, 18, 16);

        DockPanel root = new() { LastChildFill = true };

        if (options.Status != NaiveStatus.Default)
        {
            _icon = new NaiveIcon(NaiveIcons.FromStatus(options.Status), 22.0)
            {
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 12, 0),
            };
            DockPanel.SetDock(_icon, Dock.Left);
            root.Add(_icon);
        }

        if (options.IsClosable)
        {
            NaiveButton closeBtn = new()
            {
                Icon = NaiveIconKind.Close,
                IsQuaternary = true,
                ButtonSize = NaiveSize.Tiny,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(8, 0, 0, 0),
            };
            closeBtn.Click += onClose;
            DockPanel.SetDock(closeBtn, Dock.Right);
            root.Add(closeBtn);
        }

        StackPanel bodyStack = new() { Orientation = Orientation.Vertical, Spacing = 6.0 };

        _titleBlock = new TextBlock
        {
            Text = options.Title,
            FontSize = 15.0,
            FontWeight = FontWeight.Medium,
            TextWrapping = TextWrapping.Wrap,
        };
        bodyStack.Add(_titleBlock);

        if (!string.IsNullOrWhiteSpace(options.Content))
        {
            _contentBlock = new TextBlock
            {
                Text = options.Content,
                FontSize = 14.0,
                TextWrapping = TextWrapping.Wrap,
            };
            bodyStack.Add(_contentBlock);
        }

        if (!string.IsNullOrWhiteSpace(options.Meta))
        {
            _metaBlock = new TextBlock
            {
                Text = options.Meta,
                FontSize = 12.0,
                Margin = new Thickness(0, 2, 0, 0),
            };
            bodyStack.Add(_metaBlock);
        }

        root.Add(bodyStack);
        Content = root;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Plays the NaiveUI edge slide-in and fade-in transition from the anchored left or right window edge.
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

        double slideSpan = _isLeftEdge ? -385.0 : 385.0;
        _progress = 0.0;
        ApplyVisualProgress(0.0, slideSpan);

        AnimationClock clock = new(TimeSpan.FromMilliseconds(280), EnterEasing)
        {
            TickCallback = p =>
            {
                _progress = Math.Clamp(p, 0.0, 1.0);
                ApplyVisualProgress(_progress, slideSpan * (1.0 - _progress));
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
    /// Plays the NaiveUI edge slide-out and fade-out transition, invoking <paramref name="onCompleted"/> once hidden.
    /// </summary>
    /// <param name="onCompleted">
    /// Callback invoked after the card slides completely off-edge.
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

        double slideSpan = _isLeftEdge ? -385.0 : 385.0;
        double startProgress = _progress;
        AnimationClock clock = new(TimeSpan.FromMilliseconds(220), LeaveEasing)
        {
            TickCallback = p =>
            {
                _progress = Math.Clamp(startProgress * (1.0 - p), 0.0, 1.0);
                ApplyVisualProgress(_progress, slideSpan * (1.0 - _progress));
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
    /// Stops any active notification transition clock on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        StopAnimation();
        base.OnDispose();
    }

    /// <summary>
    /// Applies opacity and zero-sum horizontal margin offset so sibling cards remain anchored during slide transitions.
    /// </summary>
    /// <param name="opacity">
    /// Card opacity in <c>[0, 1]</c>.
    /// </param>
    /// <param name="offsetX">
    /// Horizontal slide offset in DIPs.
    /// </param>
    private void ApplyVisualProgress(double opacity, double offsetX)
    {
        Opacity = opacity;
        Margin = new Thickness(offsetX, 0.0, -offsetX, 0.0);
    }

    /// <summary>
    /// Stops and clears the active <see cref="AnimationClock"/> if running.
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
    /// Updates foreground and icon colors on theme switch.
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
    /// Renders the elevated NaiveUI notification surface with drop shadow.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        context.DrawBoxShadow(rect, radius, 22.0, palette.ShadowColor, 0.0, 8.0);
        context.FillRoundedRectangle(rect, radius, radius, palette.PopoverBackground);
    }

    /// <summary>
    /// Applies palette colors to title, content, metadata, and status icon.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _titleBlock.Foreground = palette.Text1;
        if (_contentBlock is not null)
        {
            _contentBlock.Foreground = palette.Text2;
        }

        if (_metaBlock is not null)
        {
            _metaBlock.Foreground = palette.Text3;
        }

        if (_icon is not null)
        {
            _icon.ColorOverride = palette.GetSemanticColor(_status);
        }
    }
}

/// <summary>
/// Window-scoped overlay service managing corner stacks of <see cref="NaiveNotificationCard"/> instances.
/// </summary>
public sealed class NaiveNotificationService : IOverlayService
{
    /// <summary>
    /// Host window overlay layer.
    /// </summary>
    private readonly OverlayLayer _overlayLayer;

    /// <summary>
    /// Corner stack panels keyed by <see cref="NaiveNotificationPlacement"/>.
    /// </summary>
    private readonly Dictionary<NaiveNotificationPlacement, StackPanel> _stacks = [];

    /// <summary>
    /// Active notification cards mapped to their placement and optional auto-dismiss timer.
    /// </summary>
    private readonly Dictionary<
        NaiveNotificationCard,
        (NaiveNotificationPlacement Placement, DispatcherTimer? Timer)
    > _active = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveNotificationService"/> class.
    /// </summary>
    /// <param name="overlayLayer">
    /// Owner window overlay layer.
    /// </param>
    public NaiveNotificationService(OverlayLayer overlayLayer)
    {
        _overlayLayer = overlayLayer ?? throw new ArgumentNullException(nameof(overlayLayer));
    }

    /// <summary>
    /// Gets the total number of currently displayed notifications in this window.
    /// </summary>
    public int ActiveCount => _active.Count;

    /// <summary>
    /// Displays a new notification card in the requested corner stack.
    /// </summary>
    /// <param name="options">
    /// Notification options.
    /// </param>
    /// <returns>
    /// Handle allowing early programmatic dismissal.
    /// </returns>
    public NaiveNotificationHandle Show(NaiveNotificationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        StackPanel stack = GetOrCreateStack(options.Placement);
        if (!_overlayLayer.Contains(stack))
        {
            _overlayLayer.Add(stack);
        }

        NaiveNotificationCard? card = null;
        NaiveNotificationHandle handle = new(() =>
        {
            if (card is not null)
            {
                RemoveCard(card);
            }
        });

        card = new NaiveNotificationCard(options, handle.Close);
        stack.Add(card);
        card.AnimateIn();

        DispatcherTimer? timer = null;
        if (options.DurationMs > 0 && Application.IsRunning)
        {
            timer = new DispatcherTimer(TimeSpan.FromMilliseconds(options.DurationMs));
            timer.Tick += () => handle.Close();
            timer.Start();
        }

        _active[card] = (options.Placement, timer);
        return handle;
    }

    /// <summary>
    /// Dismisses all active notifications across all corners.
    /// </summary>
    public void ClearAll()
    {
        foreach (NaiveNotificationCard card in _active.Keys.ToList())
        {
            RemoveCard(card);
        }
    }

    /// <summary>
    /// Immediately stops all timers and detaches all corner notification stacks without running leave animations (used when the host window closes).
    /// </summary>
    internal void ClearAllImmediate()
    {
        foreach (var pair in _active.ToList())
        {
            pair.Value.Timer?.Stop();
            pair.Value.Timer?.Dispose();
            if (_stacks.TryGetValue(pair.Value.Placement, out StackPanel? stack))
            {
                stack.Remove(pair.Key);
            }
        }

        _active.Clear();
        foreach (StackPanel stack in _stacks.Values)
        {
            if (_overlayLayer.Contains(stack))
            {
                _overlayLayer.Remove(stack);
            }
        }
    }

    /// <summary>
    /// Gets or creates the aligned stack container for a corner placement.
    /// </summary>
    /// <param name="placement">
    /// Target corner placement.
    /// </param>
    /// <returns>
    /// Corner <see cref="StackPanel"/>.
    /// </returns>
    private StackPanel GetOrCreateStack(NaiveNotificationPlacement placement)
    {
        if (_stacks.TryGetValue(placement, out StackPanel? existing))
        {
            return existing;
        }

        HorizontalAlignment hAlign = placement
            is NaiveNotificationPlacement.TopLeft
                or NaiveNotificationPlacement.BottomLeft
            ? HorizontalAlignment.Left
            : HorizontalAlignment.Right;
        VerticalAlignment vAlign = placement
            is NaiveNotificationPlacement.BottomLeft
                or NaiveNotificationPlacement.BottomRight
            ? VerticalAlignment.Bottom
            : VerticalAlignment.Top;

        StackPanel created = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 12.0,
            HorizontalAlignment = hAlign,
            VerticalAlignment = vAlign,
            Margin = new Thickness(20),
            ClipToBounds = false,
        };
        _stacks[placement] = created;
        return created;
    }

    /// <summary>
    /// Removes a notification card, disposes its timer, and detaches empty corner stacks.
    /// </summary>
    /// <param name="card">
    /// Notification card to remove.
    /// </param>
    private void RemoveCard(NaiveNotificationCard card)
    {
        if (!_active.Remove(card, out var entry))
        {
            return;
        }

        entry.Timer?.Stop();
        entry.Timer?.Dispose();

        void Detach()
        {
            if (_stacks.TryGetValue(entry.Placement, out StackPanel? stack))
            {
                stack.Remove(card);
                bool anyRemaining =
                    stack.Count > 0 || _active.Values.Any(v => v.Placement == entry.Placement);
                if (!anyRemaining && _overlayLayer.Contains(stack))
                {
                    _overlayLayer.Remove(stack);
                }
            }
        }

        if (Application.IsRunning)
        {
            card.AnimateOut(Detach);
        }
        else
        {
            Detach();
        }
    }
}

/// <summary>
/// Static entry point for displaying NaiveUI rich corner notifications inside a <see cref="Window"/>.
/// </summary>
public static class NaiveNotification
{
    /// <summary>
    /// Resolves or registers the <see cref="NaiveNotificationService"/> bound to <paramref name="window"/>.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <returns>
    /// The window's <see cref="NaiveNotificationService"/>.
    /// </returns>
    public static NaiveNotificationService GetService(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return window.OverlayLayer.GetOrCreateService(layer =>
        {
            NaiveNotificationService service = new(layer);
            window.Closed += service.ClearAllImmediate;
            return service;
        });
    }

    /// <summary>
    /// Displays a notification using explicit <see cref="NaiveNotificationOptions"/>.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <param name="options">
    /// Notification configuration.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveNotificationHandle Show(Window window, NaiveNotificationOptions options) =>
        GetService(window).Show(options);

    /// <summary>
    /// Displays a semantic notification with title, content, and optional metadata.
    /// </summary>
    /// <param name="window">
    /// Host window.
    /// </param>
    /// <param name="title">
    /// Notification heading.
    /// </param>
    /// <param name="content">
    /// Notification body text.
    /// </param>
    /// <param name="status">
    /// Semantic status icon.
    /// </param>
    /// <param name="meta">
    /// Optional metadata or timestamp string.
    /// </param>
    /// <param name="placement">
    /// Corner anchor position.
    /// </param>
    /// <param name="durationMs">
    /// Auto-dismiss duration in milliseconds.
    /// </param>
    /// <returns>
    /// Handle for programmatic dismissal.
    /// </returns>
    public static NaiveNotificationHandle Create(
        Window window,
        string title,
        string? content = null,
        NaiveStatus status = NaiveStatus.Info,
        string? meta = null,
        NaiveNotificationPlacement placement = NaiveNotificationPlacement.TopRight,
        int durationMs = 4500
    ) =>
        Show(
            window,
            new NaiveNotificationOptions
            {
                Title = title,
                Content = content,
                Status = status,
                Meta = meta,
                Placement = placement,
                DurationMs = durationMs,
            }
        );
}
