using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI toggle switch matching <c>n-switch</c> with VSync rubber-band thumb stretch, smooth rail
/// color cross-fade, square/pill shapes, inner rail labels, thumb icons, and embedded loading spinner.
/// </summary>
/// <remarks>
/// Replicates NaiveUI's signature tactile switch interaction: pressing the thumb stretches it inward
/// along the rail (<see cref="RubberBand"/>), and toggling glides the thumb across the track over 280ms
/// using NaiveUI's <c>cubic-bezier(0.4, 0, 0.2, 1)</c> timing curve while cross-fading rail colors and labels.
/// </remarks>
public class NaiveSwitch : Control
{
    /// <summary>
    /// NaiveUI standard switch easing curve matching CSS <c>cubic-bezier(0.4, 0, 0.2, 1)</c>.
    /// </summary>
    private static readonly Func<double, double> StandardEasing = Easing.CubicBezier(
        0.4,
        0.0,
        0.2,
        1.0
    );

    /// <summary>
    /// Identifies the <see cref="IsChecked"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsCheckedProperty =
        MewProperty<bool>.Register<NaiveSwitch>(
            nameof(IsChecked),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="SwitchSize"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveSize> SwitchSizeProperty =
        MewProperty<NaiveSize>.Register<NaiveSwitch>(
            nameof(SwitchSize),
            NaiveSize.Medium,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsRound"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsRoundProperty =
        MewProperty<bool>.Register<NaiveSwitch>(
            nameof(IsRound),
            true,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="RubberBand"/> property.
    /// </summary>
    public static readonly MewProperty<bool> RubberBandProperty =
        MewProperty<bool>.Register<NaiveSwitch>(
            nameof(RubberBand),
            true,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="IsLoading"/> property.
    /// </summary>
    public static readonly MewProperty<bool> IsLoadingProperty =
        MewProperty<bool>.Register<NaiveSwitch>(
            nameof(IsLoading),
            false,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CheckedText"/> property.
    /// </summary>
    public static readonly MewProperty<string?> CheckedTextProperty =
        MewProperty<string?>.Register<NaiveSwitch>(
            nameof(CheckedText),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="UncheckedText"/> property.
    /// </summary>
    public static readonly MewProperty<string?> UncheckedTextProperty =
        MewProperty<string?>.Register<NaiveSwitch>(
            nameof(UncheckedText),
            null,
            MewPropertyOptions.AffectsLayout | MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CheckedIcon"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind> CheckedIconProperty =
        MewProperty<NaiveIconKind>.Register<NaiveSwitch>(
            nameof(CheckedIcon),
            NaiveIconKind.None,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="UncheckedIcon"/> property.
    /// </summary>
    public static readonly MewProperty<NaiveIconKind> UncheckedIconProperty =
        MewProperty<NaiveIconKind>.Register<NaiveSwitch>(
            nameof(UncheckedIcon),
            NaiveIconKind.None,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="CheckedColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> CheckedColorProperty =
        MewProperty<Color?>.Register<NaiveSwitch>(
            nameof(CheckedColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Identifies the <see cref="UncheckedColor"/> property.
    /// </summary>
    public static readonly MewProperty<Color?> UncheckedColorProperty =
        MewProperty<Color?>.Register<NaiveSwitch>(
            nameof(UncheckedColor),
            null,
            MewPropertyOptions.AffectsRender
        );

    /// <summary>
    /// Current animated thumb position in <c>[0, 1]</c>, where <c>0</c> is unchecked (left) and <c>1</c> is checked (right).
    /// </summary>
    private double _position;

    /// <summary>
    /// Current elastic thumb stretch factor from pointer/keyboard press in <c>[0, 1]</c>.
    /// </summary>
    private double _pressStretch;

    /// <summary>
    /// Mid-flight rubber-band stretch pulse during toggle transitions in <c>[0, 1]</c>.
    /// </summary>
    private double _toggleStretch;

    /// <summary>
    /// Tracks whether the pointer is currently pressed down inside this switch.
    /// </summary>
    private bool _isPointerPressed;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual tree.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Active VSync animation clock driving thumb slide and rail color cross-fade.
    /// </summary>
    private AnimationClock? _slideClock;

    /// <summary>
    /// Active VSync animation clock driving press/release rubber-band stretch.
    /// </summary>
    private AnimationClock? _pressClock;

    /// <summary>
    /// Occurs whenever <see cref="IsChecked"/> changes.
    /// </summary>
    public event Action<bool>? CheckedChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSwitch"/> class.
    /// </summary>
    public NaiveSwitch()
    {
        Focusable = true;
        Cursor = CursorType.Hand;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveSwitch"/> class with an initial checked state.
    /// </summary>
    /// <param name="isChecked">
    /// Initial toggle state.
    /// </param>
    public NaiveSwitch(bool isChecked)
        : this()
    {
        _position = isChecked ? 1.0 : 0.0;
        IsChecked = isChecked;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the switch is turned on.
    /// </summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier (<see cref="NaiveSize.Small"/>, <see cref="NaiveSize.Medium"/>, or <see cref="NaiveSize.Large"/>).
    /// </summary>
    public NaiveSize SwitchSize
    {
        get => GetValue(SwitchSizeProperty);
        set => SetValue(SwitchSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the switch uses pill/circular geometry (<c>true</c>) or rounded-square geometry (<c>false</c>).
    /// </summary>
    public bool IsRound
    {
        get => GetValue(IsRoundProperty);
        set => SetValue(IsRoundProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the thumb stretches elastically when pressed or toggled (defaults to <c>true</c>).
    /// </summary>
    public bool RubberBand
    {
        get => GetValue(RubberBandProperty);
        set => SetValue(RubberBandProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the switch displays a live NaiveUI loading spinner inside the thumb and blocks interaction.
    /// </summary>
    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>
    /// Gets or sets optional short text displayed inside the rail when checked.
    /// </summary>
    public string? CheckedText
    {
        get => GetValue(CheckedTextProperty);
        set => SetValue(CheckedTextProperty, value);
    }

    /// <summary>
    /// Gets or sets optional short text displayed inside the rail when unchecked.
    /// </summary>
    public string? UncheckedText
    {
        get => GetValue(UncheckedTextProperty);
        set => SetValue(UncheckedTextProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional vector icon rendered inside the thumb when checked.
    /// </summary>
    public NaiveIconKind CheckedIcon
    {
        get => GetValue(CheckedIconProperty);
        set => SetValue(CheckedIconProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional vector icon rendered inside the thumb when unchecked.
    /// </summary>
    public NaiveIconKind UncheckedIcon
    {
        get => GetValue(UncheckedIconProperty);
        set => SetValue(UncheckedIconProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom rail background color when checked.
    /// </summary>
    public Color? CheckedColor
    {
        get => GetValue(CheckedColorProperty);
        set => SetValue(CheckedColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an optional custom rail background color when unchecked.
    /// </summary>
    public Color? UncheckedColor
    {
        get => GetValue(UncheckedColorProperty);
        set => SetValue(UncheckedColorProperty, value);
    }

    /// <summary>
    /// Configures <see cref="IsChecked"/> fluently.
    /// </summary>
    /// <param name="isChecked">
    /// Desired checked state.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch Checked(bool isChecked = true)
    {
        IsChecked = isChecked;
        return this;
    }

    /// <summary>
    /// Configures <see cref="SwitchSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Desired size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch Size(NaiveSize size)
    {
        SwitchSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRound"/> fluently.
    /// </summary>
    /// <param name="round">
    /// <c>true</c> for pill/circular geometry; <c>false</c> for rounded-square geometry.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch Round(bool round = true)
    {
        IsRound = round;
        return this;
    }

    /// <summary>
    /// Configures the switch to use NaiveUI's rounded-square geometry (<c>IsRound = false</c>).
    /// </summary>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch Square() => Round(false);

    /// <summary>
    /// Configures <see cref="RubberBand"/> fluently.
    /// </summary>
    /// <param name="enabled">
    /// Whether elastic thumb stretching is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch SetRubberBand(bool enabled)
    {
        RubberBand = enabled;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsLoading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether loading state is active.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch Loading(bool loading = true)
    {
        IsLoading = loading;
        return this;
    }

    /// <summary>
    /// Configures checked and unchecked rail text labels fluently.
    /// </summary>
    /// <param name="checkedText">
    /// Label displayed when checked.
    /// </param>
    /// <param name="uncheckedText">
    /// Label displayed when unchecked.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch SetRailText(string? checkedText, string? uncheckedText)
    {
        CheckedText = checkedText;
        UncheckedText = uncheckedText;
        return this;
    }

    /// <summary>
    /// Configures checked and unchecked thumb icons fluently.
    /// </summary>
    /// <param name="checkedIcon">
    /// Vector icon shown inside the thumb when checked.
    /// </param>
    /// <param name="uncheckedIcon">
    /// Vector icon shown inside the thumb when unchecked.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch SetThumbIcons(NaiveIconKind checkedIcon, NaiveIconKind uncheckedIcon)
    {
        CheckedIcon = checkedIcon;
        UncheckedIcon = uncheckedIcon;
        return this;
    }

    /// <summary>
    /// Configures custom checked and unchecked rail background colors fluently.
    /// </summary>
    /// <param name="checkedColor">
    /// Active rail color.
    /// </param>
    /// <param name="uncheckedColor">
    /// Inactive rail color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveSwitch"/> instance.
    /// </returns>
    public NaiveSwitch SetRailColors(Color? checkedColor, Color? uncheckedColor = null)
    {
        CheckedColor = checkedColor;
        UncheckedColor = uncheckedColor;
        return this;
    }

    /// <summary>
    /// Toggles <see cref="IsChecked"/> when the control is enabled and not loading.
    /// </summary>
    public void Toggle()
    {
        if (!IsEffectivelyEnabled || IsLoading)
        {
            return;
        }

        IsChecked = !IsChecked;
    }

    /// <summary>
    /// Measures the switch rail width and height, expanding automatically to fit <see cref="CheckedText"/> or <see cref="UncheckedText"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired switch dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        SwitchMetrics m = ResolveMetrics();
        double width = m.MinWidth;

        double maxLabelWidth = Math.Max(
            MeasureLabelWidth(CheckedText, m.FontSize),
            MeasureLabelWidth(UncheckedText, m.FontSize)
        );

        if (maxLabelWidth > 0.0)
        {
            // Reserve thumb width, inner padding on both ends, and breathing gap beside the thumb.
            double textDrivenWidth =
                m.Inset * 2.0 + m.ThumbSize + 6.0 + Math.Ceiling(maxLabelWidth) + 8.0;
            width = Math.Max(width, textDrivenWidth);
        }

        // Add 2px margin around the rail when rendering outer focus rings cleanly inside bounds.
        return new Size(
            width + Padding.Left + Padding.Right,
            m.Height + Padding.Top + Padding.Bottom
        );
    }

    /// <summary>
    /// Reacts to <see cref="IsChecked"/> and <see cref="IsLoading"/> property changes to drive animations and spinner subscriptions.
    /// </summary>
    /// <param name="property">
    /// Changed property metadata.
    /// </param>
    protected override void OnMewPropertyChanged(MewProperty property)
    {
        base.OnMewPropertyChanged(property);

        if (property == IsCheckedProperty)
        {
            bool next = IsChecked;
            StartSlideAnimation(next ? 1.0 : 0.0);
            CheckedChanged?.Invoke(next);
        }
        else if (property == IsLoadingProperty)
        {
            UpdateSpinSubscription();
            Cursor = IsLoading || !IsEffectivelyEnabled ? CursorType.Arrow : CursorType.Hand;
        }
    }

    /// <summary>
    /// Synchronizes loading spinner subscriptions when attaching to or detaching from a visual tree.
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
            NaiveSpinClock.Unsubscribe(this);
            StopAllClocks();
        }
        else
        {
            // Snap initial position without running a spurious entrance slide before the first interaction.
            if (_slideClock is null)
            {
                _position = IsChecked ? 1.0 : 0.0;
            }

            UpdateSpinSubscription();
        }
    }

    /// <summary>
    /// Releases animation clocks and spinner subscriptions on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        NaiveSpinClock.Unsubscribe(this);
        StopAllClocks();
        base.OnDispose();
    }

    /// <summary>
    /// Initiates NaiveUI's elastic rubber-band thumb press stretch on left mouse button down.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!IsEffectivelyEnabled || IsLoading || e.Button != MouseButton.Left)
        {
            return;
        }

        Focus();
        _isPointerPressed = true;
        if (RubberBand)
        {
            StartPressAnimation(1.0);
        }

        e.Handled = true;
    }

    /// <summary>
    /// Releases the press stretch and toggles the switch when released inside its bounds.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Sample pointer coordinates before base.OnMouseUp in case an upstream handler detaches this control.
        bool hasPos = _isAttached;
        Point pos = hasPos ? e.GetPosition(this) : default;

        base.OnMouseUp(e);
        if (!_isPointerPressed || e.Button != MouseButton.Left)
        {
            return;
        }

        _isPointerPressed = false;
        StartPressAnimation(0.0);

        if (!_isAttached || !hasPos)
        {
            return;
        }

        bool inside = pos.X >= 0 && pos.Y >= 0 && pos.X <= Bounds.Width && pos.Y <= Bounds.Height;
        if (inside && IsEffectivelyEnabled && !IsLoading)
        {
            Toggle();
        }

        e.Handled = true;
    }

    /// <summary>
    /// Releases the elastic press stretch if the pointer leaves the switch while held down.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_isPointerPressed)
        {
            _isPointerPressed = false;
            StartPressAnimation(0.0);
        }
    }

    /// <summary>
    /// Supports keyboard toggling via Space and Enter keys.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEffectivelyEnabled || IsLoading)
        {
            return;
        }

        if (e.Key is Key.Space or Key.Enter)
        {
            Toggle();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Renders the NaiveUI switch rail, optional focus halo, cross-fading checked/unchecked labels,
    /// elevated white thumb with rubber-band width interpolation, and optional icon or loading spinner.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        SwitchMetrics m = ResolveMetrics();

        bool enabled = IsEffectivelyEnabled;
        double railW = Math.Max(m.MinWidth, Bounds.Width - Padding.Left - Padding.Right);
        double railH = m.Height;
        double railX = Bounds.X + Padding.Left;
        double railY =
            Bounds.Y + Padding.Top + (Bounds.Height - Padding.Top - Padding.Bottom - railH) * 0.5;
        Rect railRect = new(railX, railY, railW, railH);

        double railRadius = IsRound ? railH * 0.5 : NaiveTheme.Metrics.BorderRadius;
        double thumbRadius = IsRound
            ? m.ThumbSize * 0.5
            : Math.Max(2.0, NaiveTheme.Metrics.BorderRadius - 0.5);

        // Compute cross-faded rail color between unchecked and checked states.
        Color offColor = UncheckedColor ?? palette.SwitchOff;
        Color onColor = CheckedColor ?? palette.SwitchOn;
        Color railColor = LerpColor(offColor, onColor, _position);
        if (!enabled)
        {
            railColor = railColor.WithAlpha((byte)Math.Round(railColor.A * 0.5));
        }

        // Draw subtle NaiveUI focus ring around the rail when keyboard-focused.
        if (IsFocused && enabled)
        {
            Rect focusRect = new(
                railRect.X - 2.0,
                railRect.Y - 2.0,
                railRect.Width + 4.0,
                railRect.Height + 4.0
            );
            Color ringColor = (IsChecked ? onColor : palette.Primary).WithAlpha(56);
            context.DrawRoundedRectangle(
                focusRect,
                railRadius + 2.0,
                railRadius + 2.0,
                ringColor,
                2.0
            );
        }

        // Draw the switch track rail.
        context.FillRoundedRectangle(railRect, railRadius, railRadius, railColor);

        // Compute elastic thumb width and position anchored to left (0) or right (1) edge.
        double stretchFactor = RubberBand
            ? Math.Clamp(_pressStretch + _toggleStretch * 0.75, 0.0, 1.0)
            : 0.0;
        double thumbW = m.ThumbSize + (m.ThumbPressedWidth - m.ThumbSize) * stretchFactor;
        double travel = Math.Max(0.0, railRect.Width - m.Inset * 2.0 - thumbW);
        double thumbX = railRect.X + m.Inset + travel * _position;
        double thumbY = railRect.Y + m.Inset;
        Rect thumbRect = new(thumbX, thumbY, thumbW, m.ThumbSize);

        // Render checked label on the left half of the rail (fades in as thumb moves right).
        if (!string.IsNullOrEmpty(CheckedText) && _position > 0.05)
        {
            double labelAlpha = enabled ? _position : _position * 0.5;
            Color textColor = Color.FromArgb((byte)Math.Round(255.0 * labelAlpha), 255, 255, 255);
            double availableW = Math.Max(0.0, railRect.Width - m.ThumbSize - m.Inset * 2.0 - 8.0);
            Rect checkedRect = new(railRect.X + 7.0, railRect.Y, availableW, railRect.Height);
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                CheckedText,
                checkedRect,
                textColor,
                fontSize: m.FontSize,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }

        // Render unchecked label on the right half of the rail (fades out as thumb moves right).
        if (!string.IsNullOrEmpty(UncheckedText) && _position < 0.95)
        {
            double factor = 1.0 - _position;
            double labelAlpha = enabled ? factor : factor * 0.5;
            Color textColor = Color.FromArgb((byte)Math.Round(255.0 * labelAlpha), 255, 255, 255);
            double leftStart = railRect.X + m.Inset + m.ThumbSize + 4.0;
            double availableW = Math.Max(0.0, railRect.Right - leftStart - 7.0);
            Rect uncheckedRect = new(leftStart, railRect.Y, availableW, railRect.Height);
            NaiveTextDrawing.Draw(
                context,
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                UncheckedText,
                uncheckedRect,
                textColor,
                fontSize: m.FontSize,
                fontWeight: FontWeight.Normal,
                horizontalAlignment: TextAlignment.Center,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }

        // Render thumb elevation shadow and white pill/square surface.
        byte shadowAlpha = enabled ? (byte)76 : (byte)36;
        context.DrawBoxShadow(
            thumbRect,
            thumbRadius,
            4.0,
            Color.FromArgb(shadowAlpha, 0, 0, 0),
            0.0,
            1.0
        );

        Color thumbFill = enabled ? palette.SwitchThumb : palette.SwitchThumb.WithAlpha(200);
        context.FillRoundedRectangle(thumbRect, thumbRadius, thumbRadius, thumbFill);

        // Render loading breathing spinner or optional checked/unchecked icon inside the thumb.
        double iconSide = m.IconSize;
        Rect iconRect = new(
            thumbRect.X + (thumbRect.Width - iconSide) * 0.5,
            thumbRect.Y + (thumbRect.Height - iconSide) * 0.5,
            iconSide,
            iconSide
        );

        if (IsLoading)
        {
            Color spinColor = onColor;
            NaiveSpinClock.DrawNaiveSpinner(
                context,
                iconRect,
                spinColor,
                strokeWidthDip: Math.Max(1.5, m.ThumbSize * 0.11),
                animate: true
            );
        }
        else
        {
            NaiveIconKind activeIcon = IsChecked ? CheckedIcon : UncheckedIcon;
            if (activeIcon != NaiveIconKind.None)
            {
                Color iconColor = IsChecked ? onColor : palette.Text3;
                if (!enabled)
                {
                    iconColor = iconColor.WithAlpha((byte)Math.Round(iconColor.A * 0.5));
                }

                NaiveIcons.Draw(context, activeIcon, iconRect, iconColor);
            }
        }
    }

    /// <summary>
    /// Starts a VSync slide and rail color cross-fade animation toward <paramref name="targetPosition"/>.
    /// </summary>
    /// <param name="targetPosition">
    /// Destination position (<c>0.0</c> for unchecked, <c>1.0</c> for checked).
    /// </param>
    private void StartSlideAnimation(double targetPosition)
    {
        if (_slideClock is not null)
        {
            _slideClock.Stop();
            _slideClock = null;
        }

        if (!Application.IsRunning || !_isAttached)
        {
            _position = targetPosition;
            _toggleStretch = 0.0;
            InvalidateVisual();
            return;
        }

        double startPos = _position;
        if (Math.Abs(targetPosition - startPos) < 0.001)
        {
            _position = targetPosition;
            _toggleStretch = 0.0;
            InvalidateVisual();
            return;
        }

        AnimationClock clock = new(TimeSpan.FromMilliseconds(280), StandardEasing)
        {
            TickCallback = p =>
            {
                double clamped = Math.Clamp(p, 0.0, 1.0);
                _position = startPos + (targetPosition - startPos) * clamped;
                // Smooth organic mid-flight stretch peaking halfway through the glide.
                _toggleStretch = Math.Sin(clamped * Math.PI);
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _position = targetPosition;
                _toggleStretch = 0.0;
                _slideClock = null;
                InvalidateVisual();
            },
        };
        _slideClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Starts a VSync press/release animation for NaiveUI's elastic rubber-band thumb width.
    /// </summary>
    /// <param name="targetStretch">
    /// Target stretch factor (<c>1.0</c> when pressed, <c>0.0</c> when released).
    /// </param>
    private void StartPressAnimation(double targetStretch)
    {
        if (_pressClock is not null)
        {
            _pressClock.Stop();
            _pressClock = null;
        }

        if (!Application.IsRunning || !_isAttached)
        {
            _pressStretch = targetStretch;
            InvalidateVisual();
            return;
        }

        double startStretch = _pressStretch;
        if (Math.Abs(targetStretch - startStretch) < 0.001)
        {
            _pressStretch = targetStretch;
            InvalidateVisual();
            return;
        }

        int durationMs = targetStretch > startStretch ? 140 : 160;
        AnimationClock clock = new(TimeSpan.FromMilliseconds(durationMs), StandardEasing)
        {
            TickCallback = p =>
            {
                double clamped = Math.Clamp(p, 0.0, 1.0);
                _pressStretch = startStretch + (targetStretch - startStretch) * clamped;
                InvalidateVisual();
            },
            CompletedCallback = () =>
            {
                _pressStretch = targetStretch;
                _pressClock = null;
                InvalidateVisual();
            },
        };
        _pressClock = clock;
        clock.Start();
    }

    /// <summary>
    /// Subscribes or unsubscribes from <see cref="NaiveSpinClock"/> based on <see cref="IsLoading"/> and visual attachment.
    /// </summary>
    private void UpdateSpinSubscription()
    {
        if (IsLoading && _isAttached)
        {
            NaiveSpinClock.Subscribe(this);
        }
        else
        {
            NaiveSpinClock.Unsubscribe(this);
        }
    }

    /// <summary>
    /// Stops and clears all active transition clocks.
    /// </summary>
    private void StopAllClocks()
    {
        if (_slideClock is not null)
        {
            _slideClock.Stop();
            _slideClock = null;
        }

        if (_pressClock is not null)
        {
            _pressClock.Stop();
            _pressClock = null;
        }
    }

    /// <summary>
    /// Measures an optional inner rail text label using the active text engine, falling back to a metric
    /// estimate when invoked in headless environments with no graphics backend registered.
    /// </summary>
    /// <param name="text">
    /// Label string to measure.
    /// </param>
    /// <param name="fontSize">
    /// Font size in DIPs.
    /// </param>
    /// <returns>
    /// Measured width in DIPs, or <c>0</c> when <paramref name="text"/> is empty.
    /// </returns>
    private double MeasureLabelWidth(string? text, double fontSize)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }

        try
        {
            Size measured = NaiveTextDrawing.Measure(
                GetGraphicsFactory(),
                GetDpi(),
                GetTextRunStyle(),
                text,
                double.PositiveInfinity,
                fontSize: fontSize,
                fontWeight: FontWeight.Normal,
                wrapping: TextWrapping.NoWrap,
                transient: true
            );
            return measured.Width;
        }
        catch (InvalidOperationException)
        {
            // Headless unit test fallback when no platform graphics backend is registered.
            return text.Length * fontSize * 0.65;
        }
    }

    /// <summary>
    /// Resolves Sketch-calibrated rail and thumb dimensions for the configured <see cref="SwitchSize"/>.
    /// </summary>
    /// <returns>
    /// Resolved <see cref="SwitchMetrics"/> record.
    /// </returns>
    private SwitchMetrics ResolveMetrics() =>
        SwitchSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => new SwitchMetrics(
                MinWidth: 32.0,
                Height: 18.0,
                ThumbSize: 14.0,
                ThumbPressedWidth: 18.0,
                Inset: 2.0,
                FontSize: 11.0,
                IconSize: 10.0
            ),
            NaiveSize.Large => new SwitchMetrics(
                MinWidth: 48.0,
                Height: 26.0,
                ThumbSize: 22.0,
                ThumbPressedWidth: 26.0,
                Inset: 2.0,
                FontSize: 13.0,
                IconSize: 14.0
            ),
            _ => new SwitchMetrics(
                MinWidth: 40.0,
                Height: 22.0,
                ThumbSize: 18.0,
                ThumbPressedWidth: 22.0,
                Inset: 2.0,
                FontSize: 12.0,
                IconSize: 12.0
            ),
        };

    /// <summary>
    /// Linearly interpolates RGBA channels between <paramref name="from"/> and <paramref name="to"/> at <paramref name="t"/>.
    /// </summary>
    /// <param name="from">
    /// Start color.
    /// </param>
    /// <param name="to">
    /// Target color.
    /// </param>
    /// <param name="t">
    /// Normalized interpolation factor in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Blended <see cref="Color"/>.
    /// </returns>
    private static Color LerpColor(Color from, Color to, double t)
    {
        double clamped = Math.Clamp(t, 0.0, 1.0);
        byte a = (byte)Math.Round(from.A + (to.A - from.A) * clamped);
        byte r = (byte)Math.Round(from.R + (to.R - from.R) * clamped);
        byte g = (byte)Math.Round(from.G + (to.G - from.G) * clamped);
        byte b = (byte)Math.Round(from.B + (to.B - from.B) * clamped);
        return Color.FromArgb(a, r, g, b);
    }

    /// <summary>
    /// Internal size metrics bundle for a <see cref="NaiveSwitch"/> size tier.
    /// </summary>
    /// <param name="MinWidth">
    /// Minimum rail width in DIPs.
    /// </param>
    /// <param name="Height">
    /// Rail height in DIPs.
    /// </param>
    /// <param name="ThumbSize">
    /// Resting thumb width and height in DIPs.
    /// </param>
    /// <param name="ThumbPressedWidth">
    /// Stretched thumb width in DIPs when rubber-band pressed.
    /// </param>
    /// <param name="Inset">
    /// Spacing between rail edge and thumb in DIPs.
    /// </param>
    /// <param name="FontSize">
    /// Inner rail label font size in DIPs.
    /// </param>
    /// <param name="IconSize">
    /// Embedded thumb icon or spinner diameter in DIPs.
    /// </param>
    private readonly record struct SwitchMetrics(
        double MinWidth,
        double Height,
        double ThumbSize,
        double ThumbPressedWidth,
        double Inset,
        double FontSize,
        double IconSize
    );
}
