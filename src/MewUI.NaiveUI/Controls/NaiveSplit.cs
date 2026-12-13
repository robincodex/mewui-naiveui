using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI resizable split-pane layout container arranging two panes horizontally or vertically with a draggable divider.
/// </summary>
/// <remarks>
/// Mirrors <c>n-split</c> from NaiveUI with <see cref="NaiveSplitDirection.Horizontal"/> and
/// <see cref="NaiveSplitDirection.Vertical"/> orientations, <see cref="NaiveSplitSizeUnit.Ratio"/> or
/// <see cref="NaiveSplitSizeUnit.Pixel"/> sizing, <see cref="Min"/>/<see cref="Max"/> bounds clamping,
/// <see cref="Disabled"/> lock, custom <c>#resize-trigger</c> handle support, nested split compatibility,
/// and drag lifecycle events.
/// </remarks>
public class NaiveSplit : Panel
{
    /// <summary>
    /// Minimum interactive grab hit thickness in DIPs so thin 3px dividers remain effortless to grab.
    /// </summary>
    private const double MinHitThickness = 9.0;

    /// <summary>
    /// Identifies the <see cref="Direction"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSplitDirection> DirectionProperty =
        MewProperty<NaiveSplitDirection>.Register<NaiveSplit>(
            nameof(Direction),
            NaiveSplitDirection.Horizontal,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Size"/> property.
    /// </summary>
    public static readonly MewProperty<double> SizeProperty =
        MewProperty<double>.Register<NaiveSplit>(
            nameof(Size),
            0.5,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="SizeUnit"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSplitSizeUnit> SizeUnitProperty =
        MewProperty<NaiveSplitSizeUnit>.Register<NaiveSplit>(
            nameof(SizeUnit),
            NaiveSplitSizeUnit.Ratio,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Min"/> property.
    /// </summary>
    public static readonly MewProperty<double> MinProperty =
        MewProperty<double>.Register<NaiveSplit>(
            nameof(Min),
            0.0,
            MewPropertyOptions.AffectsLayout
        );

    /// <summary>
    /// Identifies the <see cref="Max"/> property.
    /// </summary>
    public static readonly MewProperty<double> MaxProperty =
        MewProperty<double>.Register<NaiveSplit>(
            nameof(Max),
            1.0,
            MewPropertyOptions.AffectsLayout
        );

    /// <summary>
    /// Identifies the <see cref="ResizeTriggerSize"/> property.
    /// </summary>
    public static readonly MewProperty<double> ResizeTriggerSizeProperty =
        MewProperty<double>.Register<NaiveSplit>(
            nameof(ResizeTriggerSize),
            3.0,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="Disabled"/> property.
    /// </summary>
    public static readonly MewProperty<bool> DisabledProperty =
        MewProperty<bool>.Register<NaiveSplit>(
            nameof(Disabled),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Clipped host wrapping <see cref="Pane1"/>.
    /// </summary>
    private readonly NaiveSplitPaneHost _pane1Host = new();

    /// <summary>
    /// Clipped host wrapping <see cref="Pane2"/>.
    /// </summary>
    private readonly NaiveSplitPaneHost _pane2Host = new();

    /// <summary>
    /// Interactive divider bar handling pointer hover, drag capture, and custom trigger rendering.
    /// </summary>
    private readonly NaiveSplitDivider _divider;

    /// <summary>
    /// Occurs whenever <see cref="Size"/> changes via dragging or programmatic updates.
    /// </summary>
    public event Action<double>? SplitSizeChanged;

    /// <summary>
    /// Occurs when the user presses down on the resize divider to begin dragging.
    /// </summary>
    public event Action? DragStart;

    /// <summary>
    /// Occurs continuously while the user drags the resize divider, reporting the updated <see cref="Size"/>.
    /// </summary>
    public event Action<double>? DragMove;

    /// <summary>
    /// Occurs when the user finishes dragging the resize divider.
    /// </summary>
    public event Action? DragEnd;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSplit"/> class.
    /// </summary>
    public NaiveSplit()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;

        _divider = new NaiveSplitDivider(this);
        Add(_pane1Host);
        Add(_pane2Host);
        // Add divider last so its hit-test grab strip sits cleanly above adjacent pane edges.
        Add(_divider);
        _divider.SyncCursor();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSplit"/> class with two initial panes.
    /// </summary>
    /// <param name="pane1">
    /// First pane element.
    /// </param>
    /// <param name="pane2">
    /// Second pane element.
    /// </param>
    /// <param name="direction">
    /// Split layout direction.
    /// </param>
    public NaiveSplit(
        Element? pane1,
        Element? pane2,
        NaiveSplitDirection direction = NaiveSplitDirection.Horizontal
    )
        : this()
    {
        Direction = direction;
        Pane1 = pane1;
        Pane2 = pane2;
    }

    /// <summary>
    /// Gets or sets the split layout orientation (Horizontal or Vertical).
    /// </summary>
    public NaiveSplitDirection Direction
    {
        get => GetValue(DirectionProperty);
        set
        {
            SetValue(DirectionProperty, value);
            _divider.SyncCursor();
        }
    }

    /// <summary>
    /// Gets or sets the first pane size expressed in <see cref="SizeUnit"/> (default <c>0.5</c> ratio).
    /// </summary>
    public double Size
    {
        get => GetValue(SizeProperty);
        set
        {
            double clamped = ClampSizeValue(value);
            if (Math.Abs(clamped - GetValue(SizeProperty)) < 1e-6)
            {
                return;
            }

            SetValue(SizeProperty, clamped);
            SplitSizeChanged?.Invoke(clamped);
        }
    }

    /// <summary>
    /// Gets or sets whether <see cref="Size"/>, <see cref="Min"/>, and <see cref="Max"/> use ratios or pixels.
    /// </summary>
    public NaiveSplitSizeUnit SizeUnit
    {
        get => GetValue(SizeUnitProperty);
        set => SetValue(SizeUnitProperty, value);
    }

    /// <summary>
    /// Gets or sets the minimum allowed size of <see cref="Pane1"/> in <see cref="SizeUnit"/>.
    /// </summary>
    public double Min
    {
        get => GetValue(MinProperty);
        set => SetValue(MinProperty, Math.Max(0.0, value));
    }

    /// <summary>
    /// Gets or sets the maximum allowed size of <see cref="Pane1"/> in <see cref="SizeUnit"/>.
    /// </summary>
    public double Max
    {
        get => GetValue(MaxProperty);
        set => SetValue(MaxProperty, Math.Max(0.0, value));
    }

    /// <summary>
    /// Gets or sets the visual thickness of the resize divider bar in DIPs (defaults to <c>3</c>).
    /// </summary>
    public double ResizeTriggerSize
    {
        get => GetValue(ResizeTriggerSizeProperty);
        set => SetValue(ResizeTriggerSizeProperty, Math.Max(1.0, value));
    }

    /// <summary>
    /// Gets or sets a value indicating whether dragging the resize divider is disabled.
    /// </summary>
    public bool Disabled
    {
        get => GetValue(DisabledProperty);
        set
        {
            SetValue(DisabledProperty, value);
            _divider.SyncCursor();
        }
    }

    /// <summary>
    /// Gets or sets the first pane element (left pane in horizontal mode, top pane in vertical mode).
    /// </summary>
    public Element? Pane1
    {
        get => _pane1Host.Content;
        set
        {
            _pane1Host.Content = value;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets the second pane element (right pane in horizontal mode, bottom pane in vertical mode).
    /// </summary>
    public Element? Pane2
    {
        get => _pane2Host.Content;
        set
        {
            _pane2Host.Content = value;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets a custom resize handle element mirroring NaiveUI's <c>#resize-trigger</c> slot.
    /// </summary>
    public Element? CustomTrigger
    {
        get => _divider.Content;
        set
        {
            _divider.Content = value;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets the last arranged rectangle of <see cref="Pane1"/> in DIPs.
    /// </summary>
    internal Rect Pane1Bounds => _pane1Host.Bounds;

    /// <summary>
    /// Gets the last arranged rectangle of <see cref="Pane2"/> in DIPs.
    /// </summary>
    internal Rect Pane2Bounds => _pane2Host.Bounds;

    /// <summary>
    /// Gets the last arranged rectangle of the resize divider hit strip in DIPs.
    /// </summary>
    internal Rect DividerBounds => _divider.Bounds;

    /// <summary>
    /// Configures <see cref="Direction"/> fluently.
    /// </summary>
    /// <param name="direction">
    /// Split orientation.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetDirection(NaiveSplitDirection direction)
    {
        Direction = direction;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Size"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Initial first-pane size in <see cref="SizeUnit"/>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetSize(double size)
    {
        Size = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SizeUnit"/> along with optional <see cref="Size"/>, <see cref="Min"/>, and <see cref="Max"/> bounds fluently.
    /// </summary>
    /// <param name="unit">
    /// Ratio or Pixel sizing mode.
    /// </param>
    /// <param name="size">
    /// Optional initial size in the specified unit.
    /// </param>
    /// <param name="min">
    /// Optional minimum size in the specified unit.
    /// </param>
    /// <param name="max">
    /// Optional maximum size in the specified unit.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetSizeUnit(
        NaiveSplitSizeUnit unit,
        double? size = null,
        double? min = null,
        double? max = null
    )
    {
        SizeUnit = unit;
        if (min.HasValue)
        {
            Min = min.Value;
        }

        if (max.HasValue)
        {
            Max = max.Value;
        }
        else if (unit == NaiveSplitSizeUnit.Pixel && Max <= 1.0)
        {
            Max = double.PositiveInfinity;
        }

        if (size.HasValue)
        {
            Size = size.Value;
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="Min"/> and <see cref="Max"/> bounds fluently.
    /// </summary>
    /// <param name="min">
    /// Minimum first-pane size.
    /// </param>
    /// <param name="max">
    /// Maximum first-pane size.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetRange(double min, double max)
    {
        Min = min;
        Max = max;
        Size = ClampSizeValue(Size);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Pane1"/> fluently.
    /// </summary>
    /// <param name="pane">
    /// First pane element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetPane1(Element? pane)
    {
        Pane1 = pane;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Pane2"/> fluently.
    /// </summary>
    /// <param name="pane">
    /// Second pane element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetPane2(Element? pane)
    {
        Pane2 = pane;
        return this;
    }

    /// <summary>
    /// Configures both <see cref="Pane1"/> and <see cref="Pane2"/> fluently.
    /// </summary>
    /// <param name="pane1">
    /// First pane element.
    /// </param>
    /// <param name="pane2">
    /// Second pane element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetPanes(Element? pane1, Element? pane2)
    {
        Pane1 = pane1;
        Pane2 = pane2;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ResizeTriggerSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Divider visual bar thickness in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetResizeTriggerSize(double size)
    {
        ResizeTriggerSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CustomTrigger"/> fluently.
    /// </summary>
    /// <param name="trigger">
    /// Custom resize handle element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetCustomTrigger(Element? trigger)
    {
        CustomTrigger = trigger;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Disabled"/> fluently.
    /// </summary>
    /// <param name="disabled">
    /// Whether dragging is disabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSplit"/> instance.
    /// </returns>
    public NaiveSplit SetDisabled(bool disabled = true)
    {
        Disabled = disabled;
        return this;
    }

    /// <summary>
    /// Resolves the first pane length in DIPs for a given container span along the active split axis.
    /// </summary>
    /// <param name="totalSpan">
    /// Total container width (Horizontal) or height (Vertical) in DIPs.
    /// </param>
    /// <returns>
    /// Clamped first-pane length in DIPs.
    /// </returns>
    internal double ComputePane1Length(double totalSpan)
    {
        double trigger = ResolveVisualTriggerThickness();
        double available = Math.Max(0.0, totalSpan - trigger);
        if (available <= 0.0)
        {
            return 0.0;
        }

        if (SizeUnit == NaiveSplitSizeUnit.Pixel)
        {
            double minPx = Math.Clamp(Min, 0.0, available);
            double maxPx = double.IsInfinity(Max) ? available : Math.Clamp(Max, minPx, available);
            return Math.Clamp(Size, minPx, maxPx);
        }

        double minRatio = Math.Clamp(Min, 0.0, 1.0);
        double maxRatio = Math.Clamp(Max, minRatio, 1.0);
        double ratio = Math.Clamp(Size, minRatio, maxRatio);
        return available * ratio;
    }

    /// <summary>
    /// Applies a pointer coordinate update from an active drag gesture along the split axis.
    /// </summary>
    /// <param name="localPos">
    /// Pointer position in local <see cref="NaiveSplit"/> DIP coordinates.
    /// </param>
    internal void ApplyDragPosition(Point localPos)
    {
        double totalSpan =
            Direction == NaiveSplitDirection.Horizontal ? Bounds.Width : Bounds.Height;
        double trigger = ResolveVisualTriggerThickness();
        double available = Math.Max(1.0, totalSpan - trigger);
        double offset =
            Direction == NaiveSplitDirection.Horizontal
                ? localPos.X - trigger * 0.5
                : localPos.Y - trigger * 0.5;

        double clampedPx = Math.Clamp(offset, 0.0, available);
        double nextValue =
            SizeUnit == NaiveSplitSizeUnit.Pixel
                ? Math.Clamp(
                    clampedPx,
                    Math.Clamp(Min, 0.0, available),
                    double.IsInfinity(Max) ? available : Math.Clamp(Max, Min, available)
                )
                : Math.Clamp(
                    clampedPx / available,
                    Math.Clamp(Min, 0.0, 1.0),
                    Math.Clamp(Max, Math.Clamp(Min, 0.0, 1.0), 1.0)
                );

        if (Math.Abs(nextValue - Size) > 1e-5)
        {
            SetValue(SizeProperty, nextValue);
            InvalidateMeasure();
            SplitSizeChanged?.Invoke(nextValue);
            DragMove?.Invoke(nextValue);
        }
    }

    /// <summary>
    /// Raises <see cref="DragStart"/> when the divider starts a drag gesture.
    /// </summary>
    internal void NotifyDragStart() => DragStart?.Invoke();

    /// <summary>
    /// Raises <see cref="DragEnd"/> when the divider completes a drag gesture.
    /// </summary>
    internal void NotifyDragEnd() => DragEnd?.Invoke();

    /// <summary>
    /// Measures both panes and the divider handle within <paramref name="availableSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired container dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 400.0 : availableSize.Width;
        double height = double.IsInfinity(availableSize.Height) ? 200.0 : availableSize.Height;

        double trigger = ResolveVisualTriggerThickness();
        if (Direction == NaiveSplitDirection.Horizontal)
        {
            double p1W = ComputePane1Length(width);
            double p2W = Math.Max(0.0, width - trigger - p1W);
            _pane1Host.Measure(new Size(p1W, height));
            _pane2Host.Measure(new Size(p2W, height));
            _divider.Measure(new Size(Math.Max(MinHitThickness, trigger), height));
        }
        else
        {
            double p1H = ComputePane1Length(height);
            double p2H = Math.Max(0.0, height - trigger - p1H);
            _pane1Host.Measure(new Size(width, p1H));
            _pane2Host.Measure(new Size(width, p2H));
            _divider.Measure(new Size(width, Math.Max(MinHitThickness, trigger)));
        }

        return new Size(width, height);
    }

    /// <summary>
    /// Arranges <see cref="Pane1"/>, <see cref="Pane2"/>, and the draggable divider strip within <paramref name="bounds"/>.
    /// </summary>
    /// <param name="bounds">
    /// Allocated container bounds.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        double trigger = ResolveVisualTriggerThickness();
        double hitThickness = Math.Max(MinHitThickness, trigger);

        if (Direction == NaiveSplitDirection.Horizontal)
        {
            double p1W = ComputePane1Length(bounds.Width);
            double p2W = Math.Max(0.0, bounds.Width - trigger - p1W);
            double dividerCenterX = bounds.X + p1W + trigger * 0.5;

            _pane1Host.Arrange(new Rect(bounds.X, bounds.Y, p1W, bounds.Height));
            _pane2Host.Arrange(new Rect(bounds.X + p1W + trigger, bounds.Y, p2W, bounds.Height));
            _divider.Arrange(
                new Rect(dividerCenterX - hitThickness * 0.5, bounds.Y, hitThickness, bounds.Height)
            );
        }
        else
        {
            double p1H = ComputePane1Length(bounds.Height);
            double p2H = Math.Max(0.0, bounds.Height - trigger - p1H);
            double dividerCenterY = bounds.Y + p1H + trigger * 0.5;

            _pane1Host.Arrange(new Rect(bounds.X, bounds.Y, bounds.Width, p1H));
            _pane2Host.Arrange(new Rect(bounds.X, bounds.Y + p1H + trigger, bounds.Width, p2H));
            _divider.Arrange(
                new Rect(bounds.X, dividerCenterY - hitThickness * 0.5, bounds.Width, hitThickness)
            );
        }
    }

    /// <summary>
    /// Resolves the visual divider thickness accounting for <see cref="CustomTrigger"/> when supplied.
    /// </summary>
    /// <returns>
    /// Visual divider thickness in DIPs.
    /// </returns>
    internal double ResolveVisualTriggerThickness()
    {
        if (CustomTrigger is null)
        {
            return ResizeTriggerSize;
        }

        return Math.Max(ResizeTriggerSize, 12.0);
    }

    /// <summary>
    /// Clamps a candidate <see cref="Size"/> value to configured <see cref="Min"/> / <see cref="Max"/> bounds.
    /// </summary>
    /// <param name="value">
    /// Candidate size value.
    /// </param>
    /// <returns>
    /// Clamped size value.
    /// </returns>
    private double ClampSizeValue(double value)
    {
        if (SizeUnit == NaiveSplitSizeUnit.Pixel)
        {
            double minPx = Math.Max(0.0, Min);
            double maxPx = double.IsInfinity(Max) ? double.MaxValue : Math.Max(minPx, Max);
            return Math.Clamp(value, minPx, maxPx);
        }

        double minR = Math.Clamp(Min, 0.0, 1.0);
        double maxR = Math.Clamp(Max, minR, 1.0);
        return Math.Clamp(value, minR, maxR);
    }

    /// <summary>
    /// Clipped single-pane container preventing pane content from overflowing across the split divider.
    /// </summary>
    private sealed class NaiveSplitPaneHost : UserControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveSplitPaneHost"/> class.
        /// </summary>
        internal NaiveSplitPaneHost()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
        }

        /// <summary>
        /// Clips child rendering strictly to this pane's allocated <see cref="Element.Bounds"/>.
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

            context.Save();
            context.SetClip(Bounds);
            try
            {
                base.RenderSubtree(context);
            }
            finally
            {
                context.Restore();
            }
        }
    }

    /// <summary>
    /// Interactive divider control rendering NaiveUI's split resize bar (or custom trigger) and capturing drag gestures.
    /// </summary>
    private sealed class NaiveSplitDivider : UserControl
    {
        /// <summary>
        /// Owning split container.
        /// </summary>
        private readonly NaiveSplit _owner;

        /// <summary>
        /// Window currently holding mouse capture during an active drag.
        /// </summary>
        private Window? _captureWindow;

        /// <summary>
        /// Whether the pointer is currently hovering over the divider.
        /// </summary>
        private bool _isHovered;

        /// <summary>
        /// Whether a drag gesture is currently active.
        /// </summary>
        private bool _isDragging;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveSplitDivider"/> class.
        /// </summary>
        /// <param name="owner">
        /// Owning <see cref="NaiveSplit"/> container.
        /// </param>
        internal NaiveSplitDivider(NaiveSplit owner)
        {
            _owner = owner;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
        }

        /// <summary>
        /// Updates the pointer cursor based on <see cref="NaiveSplit.Direction"/> and <see cref="NaiveSplit.Disabled"/>.
        /// </summary>
        internal void SyncCursor()
        {
            if (_owner.Disabled)
            {
                Cursor = CursorType.Arrow;
            }
            else
            {
                Cursor =
                    _owner.Direction == NaiveSplitDirection.Horizontal
                        ? CursorType.SizeWE
                        : CursorType.SizeNS;
            }
        }

        /// <summary>
        /// Highlights the divider bar on pointer hover.
        /// </summary>
        protected override void OnMouseEnter()
        {
            base.OnMouseEnter();
            _isHovered = true;
            InvalidateVisual();
        }

        /// <summary>
        /// Restores resting divider bar color when pointer leaves.
        /// </summary>
        protected override void OnMouseLeave()
        {
            base.OnMouseLeave();
            _isHovered = false;
            InvalidateVisual();
        }

        /// <summary>
        /// Starts a mouse-captured resize drag gesture on primary button press.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_owner.Disabled || e.Button != MouseButton.Left)
            {
                return;
            }

            _isDragging = true;
            e.Handled = true;
            InvalidateVisual();

            Window? window = NaiveOverlayAnchorHelper.FindWindow(this);
            if (window is not null)
            {
                _captureWindow = window;
                window.CaptureMouse(this);
            }

            _owner.NotifyDragStart();
        }

        /// <summary>
        /// Updates split pane ratio/pixels continuously while dragging.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging)
            {
                return;
            }

            e.Handled = true;
            _owner.ApplyDragPosition(e.GetPosition(_owner));
        }

        /// <summary>
        /// Completes an active drag gesture and releases mouse capture.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isDragging)
            {
                e.Handled = true;
                EndDrag(notify: true);
            }
        }

        /// <summary>
        /// Releases mouse capture if detached mid-drag.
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
            if (newRoot is null && _isDragging)
            {
                EndDrag(notify: false);
            }
        }

        /// <summary>
        /// Releases mouse capture during disposal.
        /// </summary>
        protected override void OnDispose()
        {
            if (_isDragging)
            {
                EndDrag(notify: false);
            }

            base.OnDispose();
        }

        /// <summary>
        /// Renders the centered NaiveUI divider bar when no <see cref="NaiveSplit.CustomTrigger"/> is supplied.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            if (Content is not null)
            {
                return;
            }

            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            bool active = !_owner.Disabled && (_isHovered || _isDragging);
            Color barColor = active ? palette.Primary : palette.Divider;
            double barThickness = _owner.ResizeTriggerSize;

            Rect barRect =
                _owner.Direction == NaiveSplitDirection.Horizontal
                    ? new Rect(
                        Bounds.X + (Bounds.Width - barThickness) * 0.5,
                        Bounds.Y,
                        barThickness,
                        Bounds.Height
                    )
                    : new Rect(
                        Bounds.X,
                        Bounds.Y + (Bounds.Height - barThickness) * 0.5,
                        Bounds.Width,
                        barThickness
                    );

            context.FillRectangle(barRect, barColor);
        }

        /// <summary>
        /// Ends the active drag gesture and releases pointer capture.
        /// </summary>
        /// <param name="notify">
        /// Whether to raise <see cref="NaiveSplit.DragEnd"/>.
        /// </param>
        private void EndDrag(bool notify)
        {
            _isDragging = false;
            if (_captureWindow is not null)
            {
                Window capture = _captureWindow;
                _captureWindow = null;
                capture.ReleaseMouseCapture();
            }

            InvalidateVisual();
            if (notify)
            {
                _owner.NotifyDragEnd();
            }
        }
    }
}
