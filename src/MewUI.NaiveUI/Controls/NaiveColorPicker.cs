using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Specifies the color string representation format used by <see cref="NaiveColorPicker"/>.
/// </summary>
public enum NaiveColorMode
{
    /// <summary>
    /// Hexadecimal notation (<c>#RRGGBB</c> or <c>#RRGGBBAA</c>).
    /// </summary>
    Hex,

    /// <summary>
    /// Red-green-blue functional notation (<c>rgb(r, g, b)</c> or <c>rgba(r, g, b, a)</c>).
    /// </summary>
    Rgb,

    /// <summary>
    /// Hue-saturation-lightness functional notation (<c>hsl(h, s%, l%)</c> or <c>hsla(h, s%, l%, a)</c>).
    /// </summary>
    Hsl,

    /// <summary>
    /// Hue-saturation-value functional notation (<c>hsv(h, s%, v%)</c> or <c>hsva(h, s%, v%, a)</c>).
    /// </summary>
    Hsv,
}

/// <summary>
/// Specifies optional footer action buttons displayed inside the <see cref="NaiveColorPicker"/> popup.
/// </summary>
[Flags]
public enum NaiveColorPickerActions
{
    /// <summary>
    /// No footer buttons; color changes commit immediately as the user picks colors.
    /// </summary>
    None = 0,

    /// <summary>
    /// Displays a Confirm button that commits pending draft color edits and closes the popup.
    /// </summary>
    Confirm = 1 << 0,

    /// <summary>
    /// Displays a Clear button that resets <see cref="NaiveColorPicker.Value"/> to <c>null</c> and closes the popup.
    /// </summary>
    Clear = 1 << 1,

    /// <summary>
    /// Displays both Clear and Confirm buttons.
    /// </summary>
    ClearAndConfirm = Clear | Confirm,
}

/// <summary>
/// NaiveUI color picker matching <c>n-color-picker</c>, powered by MewUI's built-in <see cref="ColorPicker"/>
/// inside an anchored NaiveUI popup with HEX/RGB/HSL/HSV input, alpha channel support, preset swatches,
/// preview swatch, action buttons, and <see cref="NaiveFormItem"/> validation status integration.
/// </summary>
/// <remarks>
/// Reuses <see cref="Aprillz.MewUI.Controls.ColorPicker"/> (supporting <see cref="ColorPickerKind.Panel"/>,
/// <see cref="ColorPickerKind.Wheel"/>, and <see cref="ColorPickerKind.Both"/>) inside a theme-aware
/// <see cref="OverlayLayer"/> popup that automatically flips above the trigger when viewport space is limited.
/// </remarks>
public class NaiveColorPicker : Control
{
    /// <summary>
    /// Default list of supported color modes matching NaiveUI's <c>['rgb', 'hex', 'hsl']</c> plus <c>hsv</c>.
    /// </summary>
    private static readonly NaiveColorMode[] DefaultModes =
    [
        NaiveColorMode.Hex,
        NaiveColorMode.Rgb,
        NaiveColorMode.Hsl,
        NaiveColorMode.Hsv,
    ];

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private Color? _value = Color.FromHex("#18A058");

    /// <summary>
    /// Backing field for <see cref="ShowAlpha"/>.
    /// </summary>
    private bool _showAlpha = true;

    /// <summary>
    /// Backing field for <see cref="ShowPreview"/>.
    /// </summary>
    private bool _showPreview;

    /// <summary>
    /// Backing field for <see cref="PickerSize"/>.
    /// </summary>
    private NaiveSize _pickerSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="PickerKind"/>.
    /// </summary>
    private ColorPickerKind _pickerKind = ColorPickerKind.Panel;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="Modes"/>.
    /// </summary>
    private NaiveColorMode[] _modes = [.. DefaultModes];

    /// <summary>
    /// Backing field for <see cref="ActiveMode"/>.
    /// </summary>
    private NaiveColorMode _activeMode = NaiveColorMode.Hex;

    /// <summary>
    /// Backing field for <see cref="Swatches"/>.
    /// </summary>
    private IReadOnlyList<Color>? _swatches;

    /// <summary>
    /// Backing field for <see cref="Actions"/>.
    /// </summary>
    private NaiveColorPickerActions _actions = NaiveColorPickerActions.None;

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Tracks whether this color picker is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="FormatLabel"/>.
    /// </summary>
    private Func<Color?, string>? _formatLabel;

    /// <summary>
    /// Backing field for <see cref="ActionContent"/>.
    /// </summary>
    private Element? _actionContent;

    /// <summary>
    /// Active floating popup backdrop mounted in <see cref="_hostWindow"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    private NaiveColorPickerBackdrop? _activeOverlay;

    /// <summary>
    /// Active popup surface instance while open.
    /// </summary>
    private NaiveColorPickerPopup? _activePopup;

    /// <summary>
    /// Window currently hosting <see cref="_activeOverlay"/>.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Indicates whether the popup is currently open.
    /// </summary>
    private bool _isOpen;

    /// <summary>
    /// Tracks whether this control is currently attached to a live visual root.
    /// </summary>
    private bool _isAttached;

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes.
    /// </summary>
    public event Action<Color?>? ValueChanged;

    /// <summary>
    /// Occurs when the user clicks the Confirm button in <see cref="NaiveColorPickerActions.Confirm"/> mode.
    /// </summary>
    public event Action<Color?>? Confirmed;

    /// <summary>
    /// Occurs when the user finishes picking a color (on Confirm, Clear, Swatch click, or live change).
    /// </summary>
    public event Action<Color?>? Completed;

    /// <summary>
    /// Occurs when the popup opens or closes.
    /// </summary>
    public event Action<bool>? ShowChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveColorPicker"/> class.
    /// </summary>
    public NaiveColorPicker()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = true;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveColorPicker"/> class with an initial color value.
    /// </summary>
    /// <param name="initialColor">
    /// Initial selected color, or <c>null</c> for an empty state.
    /// </param>
    public NaiveColorPicker(Color? initialColor)
        : this()
    {
        _value = initialColor;
    }

    /// <summary>
    /// Gets or sets the selected color, or <c>null</c> when cleared.
    /// </summary>
    public Color? Value
    {
        get => _value;
        set
        {
            Color? normalized = value.HasValue && !_showAlpha ? value.Value.WithAlpha(255) : value;
            if (_value != normalized)
            {
                _value = normalized;
                InvalidateVisual();
                ValueChanged?.Invoke(_value);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the alpha opacity channel is editable and shown (mirrors <c>show-alpha</c>).
    /// </summary>
    public bool ShowAlpha
    {
        get => _showAlpha;
        set
        {
            if (_showAlpha != value)
            {
                _showAlpha = value;
                if (!_showAlpha && _value.HasValue && _value.Value.A != 255)
                {
                    _value = _value.Value.WithAlpha(255);
                }

                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether an extra color preview swatch is displayed inside the popup (mirrors <c>show-preview</c>).
    /// </summary>
    public bool ShowPreview
    {
        get => _showPreview;
        set => _showPreview = value;
    }

    /// <summary>
    /// Gets or sets the NaiveUI height tier (<see cref="NaiveSize.Small"/> 28px, <see cref="NaiveSize.Medium"/> 34px, <see cref="NaiveSize.Large"/> 40px).
    /// </summary>
    public NaiveSize PickerSize
    {
        get => _pickerSize;
        set
        {
            if (_pickerSize != value)
            {
                _pickerSize = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets which visual mode of MewUI's built-in <see cref="ColorPicker"/> is displayed (<see cref="ColorPickerKind.Panel"/>, <see cref="ColorPickerKind.Wheel"/>, or <see cref="ColorPickerKind.Both"/>).
    /// </summary>
    public ColorPickerKind PickerKind
    {
        get => _pickerKind;
        set => _pickerKind = value;
    }

    /// <summary>
    /// Gets or sets the semantic validation border status (wired automatically by <see cref="NaiveFormItem"/>).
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
    /// Gets or sets the enabled color string representation modes cycled in the popup.
    /// </summary>
    public IReadOnlyList<NaiveColorMode> Modes
    {
        get => _modes;
        set
        {
            NaiveColorMode[] next = value is { Count: > 0 }
                ? [.. value.Distinct()]
                : [.. DefaultModes];
            _modes = next;
            if (!_modes.Contains(_activeMode))
            {
                _activeMode = _modes[0];
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the active color format displayed on the trigger and in the popup input box.
    /// </summary>
    public NaiveColorMode ActiveMode
    {
        get => _activeMode;
        set
        {
            if (_activeMode != value)
            {
                _activeMode = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets optional preset swatch colors rendered as clickable chips inside the popup (mirrors <c>swatches</c>).
    /// </summary>
    public IReadOnlyList<Color>? Swatches
    {
        get => _swatches;
        set => _swatches = value;
    }

    /// <summary>
    /// Gets or sets optional popup footer action buttons (<see cref="NaiveColorPickerActions.Confirm"/> and/or <see cref="NaiveColorPickerActions.Clear"/>).
    /// </summary>
    public NaiveColorPickerActions Actions
    {
        get => _actions;
        set => _actions = value;
    }

    /// <summary>
    /// Gets or sets the muted placeholder text shown when <see cref="Value"/> is <c>null</c>
    /// (defaults to <see cref="NaiveLocale.ColorPickerPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.ColorPickerPlaceholder;
        set
        {
            string normalized = value ?? string.Empty;
            if (!string.Equals(_customPlaceholder, normalized, StringComparison.Ordinal))
            {
                _customPlaceholder = normalized;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional custom label formatter rendered on the trigger swatch (mirrors <c>#label</c>).
    /// </summary>
    public Func<Color?, string>? FormatLabel
    {
        get => _formatLabel;
        set
        {
            _formatLabel = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom footer element rendered inside the popup (mirrors <c>#action</c>).
    /// </summary>
    public Element? ActionContent
    {
        get => _actionContent;
        set => _actionContent = value;
    }

    /// <summary>
    /// Gets a value indicating whether the color picker popup is currently open.
    /// </summary>
    public bool IsOpen => _isOpen;

    /// <summary>
    /// Configures <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Selected color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetValue(Color? color)
    {
        Value = color;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowAlpha"/> fluently.
    /// </summary>
    /// <param name="showAlpha">
    /// Whether alpha channel editing is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetShowAlpha(bool showAlpha)
    {
        ShowAlpha = showAlpha;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowPreview"/> fluently.
    /// </summary>
    /// <param name="showPreview">
    /// Whether to display the preview swatch inside the popup.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetShowPreview(bool showPreview = true)
    {
        ShowPreview = showPreview;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PickerSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// NaiveUI control size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetSize(NaiveSize size)
    {
        PickerSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PickerKind"/> fluently.
    /// </summary>
    /// <param name="kind">
    /// MewUI built-in <see cref="ColorPickerKind"/> (<c>Panel</c>, <c>Wheel</c>, or <c>Both</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetPickerKind(ColorPickerKind kind)
    {
        PickerKind = kind;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Modes"/> fluently.
    /// </summary>
    /// <param name="modes">
    /// Ordered color modes available in the popup.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetModes(params NaiveColorMode[] modes)
    {
        Modes = modes;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Swatches"/> fluently.
    /// </summary>
    /// <param name="swatches">
    /// Preset color swatches.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetSwatches(params Color[] swatches)
    {
        Swatches = swatches;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Actions"/> fluently.
    /// </summary>
    /// <param name="actions">
    /// Footer action buttons mask.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetActions(NaiveColorPickerActions actions)
    {
        Actions = actions;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FormatLabel"/> fluently.
    /// </summary>
    /// <param name="formatter">
    /// Custom trigger label formatter.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetFormatLabel(Func<Color?, string>? formatter)
    {
        FormatLabel = formatter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ActionContent"/> fluently.
    /// </summary>
    /// <param name="actionContent">
    /// Custom footer element inside the popup.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveColorPicker"/> instance.
    /// </returns>
    public NaiveColorPicker SetActionContent(Element? actionContent)
    {
        ActionContent = actionContent;
        return this;
    }

    /// <summary>
    /// Formats a <see cref="Color"/> into its canonical NaiveUI string representation for <paramref name="mode"/>.
    /// </summary>
    /// <param name="color">
    /// Color to format.
    /// </param>
    /// <param name="mode">
    /// Target color mode.
    /// </param>
    /// <param name="showAlpha">
    /// Whether to include the alpha channel when applicable.
    /// </param>
    /// <returns>
    /// Formatted color string.
    /// </returns>
    public static string FormatColor(Color color, NaiveColorMode mode, bool showAlpha = true)
    {
        double alpha = Math.Round(color.A / 255.0, 2);
        string alphaStr = alpha.ToString("0.##", CultureInfo.InvariantCulture);

        switch (mode)
        {
            case NaiveColorMode.Rgb:
                return showAlpha
                    ? $"rgba({color.R}, {color.G}, {color.B}, {alphaStr})"
                    : $"rgb({color.R}, {color.G}, {color.B})";

            case NaiveColorMode.Hsv:
            {
                HsvColor hsv = HsvColor.FromColor(color);
                int h = (int)Math.Round(hsv.H);
                int s = (int)Math.Round(hsv.S * 100.0);
                int v = (int)Math.Round(hsv.V * 100.0);
                return showAlpha ? $"hsva({h}, {s}%, {v}%, {alphaStr})" : $"hsv({h}, {s}%, {v}%)";
            }

            case NaiveColorMode.Hsl:
            {
                (double h, double s, double l) = RgbToHsl(color.R, color.G, color.B);
                int hi = (int)Math.Round(h);
                int si = (int)Math.Round(s * 100.0);
                int li = (int)Math.Round(l * 100.0);
                return showAlpha
                    ? $"hsla({hi}, {si}%, {li}%, {alphaStr})"
                    : $"hsl({hi}, {si}%, {li}%)";
            }

            default:
                return showAlpha && color.A < 255
                    ? $"#{color.R:X2}{color.G:X2}{color.B:X2}{color.A:X2}"
                    : $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }

    /// <summary>
    /// Parses a HEX, RGB(A), HSL(A), or HSV(A) color string into a <see cref="Color"/>.
    /// </summary>
    /// <param name="input">
    /// User-entered color text.
    /// </param>
    /// <param name="color">
    /// Parsed <see cref="Color"/> when successful.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="input"/> was recognized and parsed; otherwise <c>false</c>.
    /// </returns>
    public static bool TryParseColor(string? input, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        string trimmed = input.Trim();
        if (trimmed.StartsWith('#'))
        {
            return TryParseHex(trimmed, out color);
        }

        int openIdx = trimmed.IndexOf('(');
        int closeIdx = trimmed.LastIndexOf(')');
        if (openIdx > 0 && closeIdx > openIdx)
        {
            string fn = trimmed[..openIdx].Trim().ToLowerInvariant();
            string argsText = trimmed[(openIdx + 1)..closeIdx];
            string[] parts = argsText.Split(
                [',', '/'],
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
            );
            if (parts.Length < 3 || parts.Length > 4)
            {
                return false;
            }

            byte alpha = 255;
            if (parts.Length == 4)
            {
                if (!TryParseAlpha(parts[3], out alpha))
                {
                    return false;
                }
            }

            if (fn is "rgb" or "rgba")
            {
                if (
                    TryParseChannelByte(parts[0], out byte r)
                    && TryParseChannelByte(parts[1], out byte g)
                    && TryParseChannelByte(parts[2], out byte b)
                )
                {
                    color = Color.FromArgb(alpha, r, g, b);
                    return true;
                }

                return false;
            }

            if (fn is "hsv" or "hsva")
            {
                if (
                    TryParseDouble(parts[0], out double h)
                    && TryParsePercent(parts[1], out double s)
                    && TryParsePercent(parts[2], out double v)
                )
                {
                    double wrappedH = ((h % 360.0) + 360.0) % 360.0;
                    Color rgb = HsvColor.HsvToRgb(
                        (float)wrappedH,
                        (float)Math.Clamp(s, 0.0, 1.0),
                        (float)Math.Clamp(v, 0.0, 1.0)
                    );
                    color = rgb.WithAlpha(alpha);
                    return true;
                }

                return false;
            }

            if (fn is "hsl" or "hsla")
            {
                if (
                    TryParseDouble(parts[0], out double h)
                    && TryParsePercent(parts[1], out double s)
                    && TryParsePercent(parts[2], out double l)
                )
                {
                    (byte r, byte g, byte b) = HslToRgb(
                        ((h % 360.0) + 360.0) % 360.0,
                        Math.Clamp(s, 0.0, 1.0),
                        Math.Clamp(l, 0.0, 1.0)
                    );
                    color = Color.FromArgb(alpha, r, g, b);
                    return true;
                }

                return false;
            }
        }

        // Fallback: allow bare 6-digit or 8-digit hex strings without a leading '#'.
        if (trimmed.Length is 6 or 8)
        {
            return TryParseHex("#" + trimmed, out color);
        }

        return false;
    }

    /// <summary>
    /// Opens the floating color picker popup anchored to this trigger inside the owning window's <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit owner window override.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (!IsEffectivelyEnabled || _isOpen)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        _hostWindow = window;
        NaiveColorPickerPopup popup = new(this);
        const double popupW = 268.0;
        const double gap = 4.0;
        const double edgeMargin = 8.0;

        popup.Width = popupW;
        popup.HorizontalAlignment = HorizontalAlignment.Left;
        popup.VerticalAlignment = VerticalAlignment.Top;
        // Start at (0, 0) margin so the initial layout pass measures the popup's full unconstrained height
        // rather than clamping it to the narrow space left below a near-bottom trigger.
        popup.Margin = new Thickness(0.0);

        NaiveColorPickerBackdrop backdrop = new(popup, Close);
        _activePopup = popup;
        _activeOverlay = backdrop;
        _isOpen = true;
        window.OverlayLayer.Add(backdrop);

        // Measure with active Theme/DPI at unconstrained height so actualH matches the rendered popup pixel-for-pixel.
        window.PerformLayout();
        popup.Measure(new Size(popupW, double.PositiveInfinity));

        double actualW = popup.DesiredSize.Width > 0.0 ? popup.DesiredSize.Width : popupW;
        double actualH =
            popup.DesiredSize.Height > 0.0 ? popup.DesiredSize.Height : popup.Bounds.Height;
        double clientW = window.ClientSize.Width;
        double clientH = window.ClientSize.Height;

        double belowSpace = Math.Max(0.0, clientH - Bounds.Bottom - edgeMargin);
        double aboveSpace = Math.Max(0.0, Bounds.Y - edgeMargin);
        bool openUpward = belowSpace < actualH + gap && aboveSpace > belowSpace;

        double left = Math.Clamp(
            Bounds.X,
            edgeMargin,
            Math.Max(edgeMargin, clientW - actualW - edgeMargin)
        );
        double top = openUpward
            ? Math.Max(edgeMargin, Bounds.Y - actualH - gap)
            : Math.Min(Math.Max(edgeMargin, clientH - actualH - edgeMargin), Bounds.Bottom + gap);

        popup.Margin = new Thickness(left, top, 0.0, 0.0);
        window.PerformLayout();
        InvalidateVisual();
        ShowChanged?.Invoke(true);
    }

    /// <summary>
    /// Closes the floating color picker popup if open and detaches reusable custom slots cleanly.
    /// </summary>
    public void Close()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        _activePopup?.DetachCustomSlots();

        if (_activeOverlay is not null && _hostWindow is not null)
        {
            if (_hostWindow.OverlayLayer.Contains(_activeOverlay))
            {
                _hostWindow.OverlayLayer.Remove(_activeOverlay);
            }
        }

        _activeOverlay = null;
        _activePopup = null;
        _hostWindow = null;
        InvalidateVisual();
        ShowChanged?.Invoke(false);
    }

    /// <summary>
    /// Commits a color edit originating from the popup panel.
    /// </summary>
    /// <param name="nextColor">
    /// New selected color, or <c>null</c> when cleared.
    /// </param>
    /// <param name="isConfirm">
    /// <c>true</c> when triggered by the Confirm button.
    /// </param>
    /// <param name="isComplete">
    /// <c>true</c> when the interaction step is finalized.
    /// </param>
    internal void CommitFromPopup(Color? nextColor, bool isConfirm, bool isComplete)
    {
        Color? normalized =
            nextColor.HasValue && !_showAlpha ? nextColor.Value.WithAlpha(255) : nextColor;
        bool changed = _value != normalized;
        _value = normalized;
        InvalidateVisual();

        if (changed)
        {
            ValueChanged?.Invoke(_value);
        }

        if (isConfirm)
        {
            Confirmed?.Invoke(_value);
        }

        if (isComplete)
        {
            Completed?.Invoke(_value);
        }
    }

    /// <summary>
    /// Draws a classic subtle alpha checkerboard inside <paramref name="rect"/> clipped to rounded corners.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Target bounds in DIPs.
    /// </param>
    /// <param name="radius">
    /// Corner radius in DIPs.
    /// </param>
    /// <param name="cellSize">
    /// Square checker size in DIPs.
    /// </param>
    internal static void DrawCheckerboard(
        IGraphicsContext context,
        Rect rect,
        double radius,
        double cellSize = 6.0
    )
    {
        if (rect.Width <= 0.0 || rect.Height <= 0.0)
        {
            return;
        }

        context.Save();
        if (radius > 0.0)
        {
            context.SetClipRoundedRect(rect, radius, radius);
        }
        else
        {
            context.SetClip(rect);
        }

        try
        {
            Color light = Color.FromRgb(255, 255, 255);
            Color gray = Color.FromRgb(218, 218, 224);
            context.FillRectangle(rect, light);

            int cols = (int)Math.Ceiling(rect.Width / cellSize);
            int rows = (int)Math.Ceiling(rect.Height / cellSize);
            for (int r = 0; r < rows; r++)
            {
                for (int c = (r & 1); c < cols; c += 2)
                {
                    context.FillRectangle(
                        new Rect(rect.X + c * cellSize, rect.Y + r * cellSize, cellSize, cellSize),
                        gray
                    );
                }
            }
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>
    /// Measures the NaiveUI trigger swatch bar height according to <see cref="PickerSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired trigger size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double height = ResolveHeight();
        double width = double.IsInfinity(availableSize.Width)
            ? 180.0
            : Math.Max(96.0, availableSize.Width);
        return new Size(width, height);
    }

    /// <summary>
    /// Renders the NaiveUI trigger frame, alpha checkerboard, active color swatch fill, and auto-contrasting formatted label.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        bool enabled = IsEffectivelyEnabled;
        double radius = NaiveTheme.Metrics.BorderRadius;

        // Outer NaiveUI input-style border frame.
        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border = ResolveBorderColor(palette, enabled);
        context.FillRoundedRectangle(Bounds, radius, radius, bg);
        context.DrawRoundedRectangle(Bounds, radius, radius, border, 1.0, strokeInset: true);

        if ((_isOpen || IsFocused) && enabled)
        {
            Color ring = ResolveFocusRingColor(palette);
            Rect ringRect = new(
                Bounds.X - 1.5,
                Bounds.Y - 1.5,
                Bounds.Width + 3.0,
                Bounds.Height + 3.0
            );
            context.DrawRoundedRectangle(ringRect, radius + 1.5, radius + 1.5, ring, 2.0);
        }

        // Inner color fill bar inset by 4px on every side matching NaiveUI n-color-picker-trigger.
        const double inset = 4.0;
        Rect fillRect = new(
            Bounds.X + inset,
            Bounds.Y + inset,
            Math.Max(0.0, Bounds.Width - inset * 2.0),
            Math.Max(0.0, Bounds.Height - inset * 2.0)
        );
        double fillRadius = Math.Max(2.0, radius - 1.0);

        if (fillRect.Width > 0.0 && fillRect.Height > 0.0)
        {
            if (_value.HasValue)
            {
                Color c = _value.Value;
                if (c.A < 255)
                {
                    DrawCheckerboard(context, fillRect, fillRadius, 5.0);
                }

                Color renderColor = enabled ? c : c.WithAlpha((byte)Math.Round(c.A * 0.55));
                context.FillRoundedRectangle(fillRect, fillRadius, fillRadius, renderColor);
            }
            else
            {
                DrawCheckerboard(context, fillRect, fillRadius, 5.0);
            }
        }

        // Centered contrasting formatted label (auto light/dark ink over blended fill luminance).
        string label = _formatLabel is not null
            ? _formatLabel(_value)
            : (_value.HasValue ? FormatColor(_value.Value, _activeMode, _showAlpha) : Placeholder);

        Color textColor = ResolveTriggerTextColor(palette, enabled);
        double fontSize = _pickerSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => 12.0,
            NaiveSize.Large => 15.0,
            _ => 13.0,
        };

        NaiveTextDrawing.Draw(
            context,
            GetGraphicsFactory(),
            GetDpi(),
            GetTextRunStyle(),
            label,
            fillRect,
            textColor,
            fontSize: fontSize,
            fontWeight: FontWeight.Normal,
            horizontalAlignment: TextAlignment.Center,
            verticalAlignment: TextAlignment.Center,
            wrapping: TextWrapping.NoWrap,
            trimming: TextTrimming.CharacterEllipsis,
            owner: this,
            transient: true
        );
    }

    /// <summary>
    /// Toggles the anchored color picker popup on left click.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!IsEffectivelyEnabled || e.Button != MouseButton.Left)
        {
            return;
        }

        Focus();
        e.Handled = true;
        if (_isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// Opens or closes the popup via Enter, Space, or Escape keys.
    /// </summary>
    /// <param name="e">
    /// Keyboard event arguments.
    /// </param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        if (e.Key is Key.Enter or Key.Space)
        {
            e.Handled = true;
            if (_isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }
        else if (e.Key == Key.Escape && _isOpen)
        {
            e.Handled = true;
            Close();
        }
    }

    /// <summary>
    /// Repaints hover border feedback on pointer enter.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Repaints default border feedback on pointer leave.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Tracks attachment and closes any open popup when detached from the visual tree.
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
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            InvalidateVisual();
        }
        else
        {
            if (_localeSubscribed)
            {
                NaiveI18n.Changed -= HandleLocaleChanged;
                _localeSubscribed = false;
            }

            Close();
        }
    }

    /// <summary>
    /// Ensures any open popup overlay and locale subscription are cleaned up on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Repaints the color picker trigger whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => InvalidateVisual();

    /// <summary>
    /// Resolves trigger height in DIPs from <see cref="PickerSize"/>.
    /// </summary>
    /// <returns>
    /// Trigger height in DIPs.
    /// </returns>
    private double ResolveHeight() =>
        _pickerSize switch
        {
            NaiveSize.Tiny => 24.0,
            NaiveSize.Small => 28.0,
            NaiveSize.Large => 40.0,
            _ => 34.0,
        };

    /// <summary>
    /// Resolves border color accounting for validation status, open/focus state, and hover.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="enabled">
    /// Whether the control is enabled.
    /// </param>
    /// <returns>
    /// Border color.
    /// </returns>
    private Color ResolveBorderColor(NaivePalette palette, bool enabled)
    {
        if (!enabled)
        {
            return palette.Border;
        }

        if (_status == NaiveStatus.Error)
        {
            return palette.Error;
        }

        if (_status == NaiveStatus.Warning)
        {
            return palette.Warning;
        }

        if (_isOpen || IsFocused || IsMouseOver)
        {
            return palette.Primary;
        }

        return palette.Border;
    }

    /// <summary>
    /// Resolves focus ring halo color accounting for semantic validation status.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <returns>
    /// Translucent focus ring color.
    /// </returns>
    private Color ResolveFocusRingColor(NaivePalette palette)
    {
        Color accent = _status switch
        {
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Warning => palette.Warning,
            _ => palette.Primary,
        };
        return accent.WithAlpha(48);
    }

    /// <summary>
    /// Computes high-contrast label foreground color over the blended swatch fill luminance.
    /// </summary>
    /// <param name="palette">
    /// Active NaiveUI palette.
    /// </param>
    /// <param name="enabled">
    /// Whether the control is enabled.
    /// </param>
    /// <returns>
    /// High-contrast text color.
    /// </returns>
    private Color ResolveTriggerTextColor(NaivePalette palette, bool enabled)
    {
        if (!enabled)
        {
            return palette.TextDisabled;
        }

        if (!_value.HasValue)
        {
            return Color.FromRgb(82, 86, 94);
        }

        Color c = _value.Value;
        double a = c.A / 255.0;
        // Blend over light checkerboard (~236) to compute effective perceived luminance.
        double r = c.R * a + 236.0 * (1.0 - a);
        double g = c.G * a + 236.0 * (1.0 - a);
        double b = c.B * a + 236.0 * (1.0 - a);
        double luminance = 0.299 * r + 0.587 * g + 0.114 * b;
        return luminance > 165.0 ? Color.FromRgb(34, 34, 38) : Color.FromRgb(255, 255, 255);
    }

    /// <summary>
    /// Parses a <c>#RGB</c>, <c>#RGBA</c>, <c>#RRGGBB</c>, or <c>#RRGGBBAA</c> string.
    /// </summary>
    /// <param name="hex">
    /// Hex string beginning with <c>#</c>.
    /// </param>
    /// <param name="color">
    /// Parsed color on success.
    /// </param>
    /// <returns>
    /// <c>true</c> if valid hex; otherwise <c>false</c>.
    /// </returns>
    private static bool TryParseHex(string hex, out Color color)
    {
        color = default;
        ReadOnlySpan<char> digits = hex.AsSpan(1);
        if (digits.Length is 3 or 4)
        {
            if (
                TryParseHexNibble(digits[0], out byte r)
                && TryParseHexNibble(digits[1], out byte g)
                && TryParseHexNibble(digits[2], out byte b)
            )
            {
                byte a = 255;
                if (digits.Length == 4 && !TryParseHexNibble(digits[3], out a))
                {
                    return false;
                }

                color = Color.FromArgb(
                    (byte)(a * 17),
                    (byte)(r * 17),
                    (byte)(g * 17),
                    (byte)(b * 17)
                );
                return true;
            }

            return false;
        }

        if (digits.Length is 6 or 8)
        {
            if (
                byte.TryParse(
                    digits[0..2],
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out byte r
                )
                && byte.TryParse(
                    digits[2..4],
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out byte g
                )
                && byte.TryParse(
                    digits[4..6],
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out byte b
                )
            )
            {
                byte a = 255;
                if (
                    digits.Length == 8
                    && !byte.TryParse(
                        digits[6..8],
                        NumberStyles.HexNumber,
                        CultureInfo.InvariantCulture,
                        out a
                    )
                )
                {
                    return false;
                }

                color = Color.FromArgb(a, r, g, b);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Parses a single hexadecimal character into a nibble in <c>0..15</c>.
    /// </summary>
    /// <param name="c">
    /// Hex character.
    /// </param>
    /// <param name="nibble">
    /// Parsed value in <c>0..15</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> when valid; otherwise <c>false</c>.
    /// </returns>
    private static bool TryParseHexNibble(char c, out byte nibble)
    {
        if (c is >= '0' and <= '9')
        {
            nibble = (byte)(c - '0');
            return true;
        }

        if (c is >= 'a' and <= 'f')
        {
            nibble = (byte)(10 + c - 'a');
            return true;
        }

        if (c is >= 'A' and <= 'F')
        {
            nibble = (byte)(10 + c - 'A');
            return true;
        }

        nibble = 0;
        return false;
    }

    /// <summary>
    /// Parses an integer RGB channel token (<c>0..255</c>) or percentage (<c>0%..100%</c>).
    /// </summary>
    /// <param name="token">
    /// Channel text token.
    /// </param>
    /// <param name="value">
    /// Parsed byte value.
    /// </param>
    /// <returns>
    /// <c>true</c> on success.
    /// </returns>
    private static bool TryParseChannelByte(string token, out byte value)
    {
        value = 0;
        if (token.EndsWith('%'))
        {
            if (TryParsePercent(token, out double pct))
            {
                value = (byte)Math.Clamp(Math.Round(pct * 255.0), 0.0, 255.0);
                return true;
            }

            return false;
        }

        if (TryParseDouble(token, out double raw))
        {
            value = (byte)Math.Clamp(Math.Round(raw), 0.0, 255.0);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses an alpha token (<c>0..1</c> or <c>0%..100%</c>) into a byte in <c>0..255</c>.
    /// </summary>
    /// <param name="token">
    /// Alpha text token.
    /// </param>
    /// <param name="alpha">
    /// Parsed alpha byte.
    /// </param>
    /// <returns>
    /// <c>true</c> on success.
    /// </returns>
    private static bool TryParseAlpha(string token, out byte alpha)
    {
        alpha = 255;
        if (token.EndsWith('%'))
        {
            if (TryParsePercent(token, out double pct))
            {
                alpha = (byte)Math.Clamp(Math.Round(pct * 255.0), 0.0, 255.0);
                return true;
            }

            return false;
        }

        if (TryParseDouble(token, out double raw))
        {
            double normalized = raw > 1.0 ? raw / 255.0 : raw;
            alpha = (byte)Math.Clamp(Math.Round(normalized * 255.0), 0.0, 255.0);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses a percentage token (with or without trailing <c>%</c>) into <c>[0, 1]</c>.
    /// </summary>
    /// <param name="token">
    /// Percentage text token.
    /// </param>
    /// <param name="normalized">
    /// Normalized fraction in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> on success.
    /// </returns>
    private static bool TryParsePercent(string token, out double normalized)
    {
        normalized = 0.0;
        string cleaned = token.Trim().TrimEnd('%');
        if (TryParseDouble(cleaned, out double val))
        {
            normalized = val / 100.0;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses an invariant-culture floating-point number.
    /// </summary>
    /// <param name="token">
    /// Numeric text token.
    /// </param>
    /// <param name="value">
    /// Parsed value.
    /// </param>
    /// <returns>
    /// <c>true</c> on success.
    /// </returns>
    private static bool TryParseDouble(string token, out double value) =>
        double.TryParse(token.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    /// <summary>
    /// Converts RGB bytes to HSL (<c>H</c> in <c>[0, 360)</c>, <c>S</c> and <c>L</c> in <c>[0, 1]</c>).
    /// </summary>
    /// <param name="r">
    /// Red channel.
    /// </param>
    /// <param name="g">
    /// Green channel.
    /// </param>
    /// <param name="b">
    /// Blue channel.
    /// </param>
    /// <returns>
    /// Tuple <c>(H, S, L)</c>.
    /// </returns>
    private static (double H, double S, double L) RgbToHsl(byte r, byte g, byte b)
    {
        double rf = r / 255.0;
        double gf = g / 255.0;
        double bf = b / 255.0;
        double max = Math.Max(rf, Math.Max(gf, bf));
        double min = Math.Min(rf, Math.Min(gf, bf));
        double l = (max + min) * 0.5;
        double delta = max - min;

        if (delta < 0.00001)
        {
            return (0.0, 0.0, l);
        }

        double s = l > 0.5 ? delta / (2.0 - max - min) : delta / (max + min);
        double h;
        if (Math.Abs(max - rf) < 0.00001)
        {
            h = (gf - bf) / delta + (gf < bf ? 6.0 : 0.0);
        }
        else if (Math.Abs(max - gf) < 0.00001)
        {
            h = (bf - rf) / delta + 2.0;
        }
        else
        {
            h = (rf - gf) / delta + 4.0;
        }

        return (h * 60.0, s, l);
    }

    /// <summary>
    /// Converts HSL (<c>H</c> in <c>[0, 360)</c>, <c>S</c> and <c>L</c> in <c>[0, 1]</c>) to RGB bytes.
    /// </summary>
    /// <param name="h">
    /// Hue in degrees.
    /// </param>
    /// <param name="s">
    /// Saturation in <c>[0, 1]</c>.
    /// </param>
    /// <param name="l">
    /// Lightness in <c>[0, 1]</c>.
    /// </param>
    /// <returns>
    /// Tuple <c>(R, G, B)</c>.
    /// </returns>
    private static (byte R, byte G, byte B) HslToRgb(double h, double s, double l)
    {
        if (s <= 0.00001)
        {
            byte gray = (byte)Math.Clamp(Math.Round(l * 255.0), 0.0, 255.0);
            return (gray, gray, gray);
        }

        double q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
        double p = 2.0 * l - q;
        double hk = h / 360.0;

        static double HueToChannel(double pVal, double qVal, double t)
        {
            if (t < 0.0)
            {
                t += 1.0;
            }
            else if (t > 1.0)
            {
                t -= 1.0;
            }

            if (t < 1.0 / 6.0)
            {
                return pVal + (qVal - pVal) * 6.0 * t;
            }

            if (t < 0.5)
            {
                return qVal;
            }

            if (t < 2.0 / 3.0)
            {
                return pVal + (qVal - pVal) * (2.0 / 3.0 - t) * 6.0;
            }

            return pVal;
        }

        byte r = (byte)
            Math.Clamp(Math.Round(HueToChannel(p, q, hk + 1.0 / 3.0) * 255.0), 0.0, 255.0);
        byte g = (byte)Math.Clamp(Math.Round(HueToChannel(p, q, hk) * 255.0), 0.0, 255.0);
        byte b = (byte)
            Math.Clamp(Math.Round(HueToChannel(p, q, hk - 1.0 / 3.0) * 255.0), 0.0, 255.0);
        return (r, g, b);
    }

    /// <summary>
    /// Elevated popup surface hosting MewUI's built-in <see cref="ColorPicker"/>, mode/input row, swatches, and action bar.
    /// </summary>
    private sealed class NaiveColorPickerPopup : UserControl
    {
        /// <summary>
        /// Owning <see cref="NaiveColorPicker"/> trigger control.
        /// </summary>
        private readonly NaiveColorPicker _owner;

        /// <summary>
        /// Interactive inline HSV Saturation-Value 2D spectrum + Hue rainbow + Alpha bar powered by MewUI's <see cref="HsvColor"/> and <see cref="ImageSource"/>.
        /// </summary>
        private readonly NaiveColorSpectrumCanvas _spectrumCanvas;

        /// <summary>
        /// Built-in MewUI <see cref="ColorPicker"/> synchronized with this popup (provides direct access to MewUI's native Wheel/Panel/Both picker).
        /// </summary>
        private readonly ColorPicker _nativePicker;

        /// <summary>
        /// Editable text box synchronized with the active color mode string.
        /// </summary>
        private readonly TextBox _colorInput;

        /// <summary>
        /// Mode cycle button displaying <c>HEX</c>/<c>RGB</c>/<c>HSL</c>/<c>HSV</c>.
        /// </summary>
        private readonly NaiveButton _modeButton;

        /// <summary>
        /// Optional preview swatch control when <see cref="NaiveColorPicker.ShowPreview"/> is enabled.
        /// </summary>
        private readonly NaiveColorSwatchChip? _previewChip;

        /// <summary>
        /// Optional host for reusable user <see cref="NaiveColorPicker.ActionContent"/>.
        /// </summary>
        private readonly ContentControl? _customActionHost;

        /// <summary>
        /// Draft color maintained while the popup is open.
        /// </summary>
        private Color _draftColor;

        /// <summary>
        /// Re-entrancy guard preventing feedback loops between picker and text input synchronization.
        /// </summary>
        private bool _syncing;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveColorPickerPopup"/> class.
        /// </summary>
        /// <param name="owner">
        /// Owning color picker control.
        /// </param>
        public NaiveColorPickerPopup(NaiveColorPicker owner)
        {
            _owner = owner;
            _draftColor = owner.Value ?? Color.FromHex("#18A058");
            Padding = new Thickness(12.0);

            StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };

            // 1. Inline NaiveUI SV Spectrum + Hue Rainbow + Alpha Slider powered by MewUI HsvColor & ImageSource
            _spectrumCanvas = new NaiveColorSpectrumCanvas(_draftColor, owner.ShowAlpha)
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            _spectrumCanvas.ColorChanged += OnNativeColorChanged;
            root.Add(_spectrumCanvas);

            // 2. Mode switcher + optional preview chip + editable color string input
            DockPanel inputRow = new() { LastChildFill = true };

            _modeButton = new NaiveButton(FormatModeLabel(owner.ActiveMode))
                .Size(NaiveSize.Small)
                .Quaternary();
            _modeButton.VerticalAlignment = VerticalAlignment.Center;
            _modeButton.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
            _modeButton.Click += CycleMode;
            DockPanel.SetDock(_modeButton, Dock.Left);
            inputRow.Add(_modeButton);

            if (owner.ShowPreview)
            {
                _previewChip = new NaiveColorSwatchChip(_draftColor, interactive: false)
                {
                    Width = 24.0,
                    Height = 24.0,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
                };
                DockPanel.SetDock(_previewChip, Dock.Left);
                inputRow.Add(_previewChip);
            }

            _colorInput = new TextBox
            {
                Text = FormatColor(_draftColor, owner.ActiveMode, owner.ShowAlpha),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
            }.NaiveSize(NaiveSize.Small);
            _colorInput.TextChanged += OnInputTextChanged;
            inputRow.Add(_colorInput);
            root.Add(inputRow);

            // 3. Synchronized MewUI built-in ColorPicker launcher (Wheel / Panel / Both)
            DockPanel nativeRow = new() { LastChildFill = true };
            NaiveText nativeCaption = new NaiveText($"MewUI {owner.PickerKind}:").SetDepth(
                NaiveTypographyDepth.Depth3
            );
            nativeCaption.VerticalAlignment = VerticalAlignment.Center;
            nativeCaption.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
            DockPanel.SetDock(nativeCaption, Dock.Left);
            nativeRow.Add(nativeCaption);

            _nativePicker = new ColorPicker
            {
                Kind = owner.PickerKind,
                ShowAlpha = owner.ShowAlpha,
                SelectedColor = _draftColor,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
                MinHeight = 28.0,
                Height = 28.0,
                Padding = new Thickness(6.0, 4.0, 6.0, 4.0),
            };
            _nativePicker.SelectedColorChanged += OnNativeColorChanged;
            nativeRow.Add(_nativePicker);
            root.Add(nativeRow);

            // 3. Optional preset swatches wrap grid
            if (owner.Swatches is { Count: > 0 } swatches)
            {
                WrapPanel swatchWrap = new()
                {
                    Spacing = 6.0,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                };
                foreach (Color swatch in swatches)
                {
                    Color captured = swatch;
                    NaiveColorSwatchChip chip = new(captured, interactive: true)
                    {
                        Width = 22.0,
                        Height = 22.0,
                        IsSelected = captured == _draftColor,
                    };
                    chip.Clicked += () => ApplySwatchSelection(captured);
                    swatchWrap.Add(chip);
                }

                root.Add(swatchWrap);
            }

            // 4. Optional Confirm / Clear footer actions or custom #action slot
            bool hasConfirm = (owner.Actions & NaiveColorPickerActions.Confirm) != 0;
            bool hasClear = (owner.Actions & NaiveColorPickerActions.Clear) != 0;
            if (hasConfirm || hasClear || owner.ActionContent is not null)
            {
                NaiveDivider divider = new() { Height = 1.0, Margin = new Thickness(0.0) };
                root.Add(divider);

                DockPanel footer = new() { LastChildFill = true };
                StackPanel actionBtns = new()
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8.0,
                    VerticalAlignment = VerticalAlignment.Center,
                };

                if (hasClear)
                {
                    NaiveButton clearBtn = new NaiveButton(NaiveI18n.Current.Clear).Size(
                        NaiveSize.Small
                    );
                    clearBtn.Click += () =>
                    {
                        _owner.CommitFromPopup(null, isConfirm: false, isComplete: true);
                        _owner.Close();
                    };
                    actionBtns.Add(clearBtn);
                }

                if (hasConfirm)
                {
                    NaiveButton confirmBtn = new NaiveButton(NaiveI18n.Current.Confirm)
                        .Size(NaiveSize.Small)
                        .Type(NaiveButtonType.Primary);
                    confirmBtn.Click += () =>
                    {
                        _owner.CommitFromPopup(_draftColor, isConfirm: true, isComplete: true);
                        _owner.Close();
                    };
                    actionBtns.Add(confirmBtn);
                }

                DockPanel.SetDock(actionBtns, Dock.Right);
                footer.Add(actionBtns);

                if (owner.ActionContent is not null)
                {
                    _customActionHost = new ContentControl
                    {
                        Content = owner.ActionContent,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    footer.Add(_customActionHost);
                }

                root.Add(footer);
            }

            Content = root;
        }

        /// <summary>
        /// Clears any reusable custom slot content before closing so reopening never hits stale-parent exceptions.
        /// </summary>
        public void DetachCustomSlots()
        {
            if (_customActionHost is not null)
            {
                _customActionHost.Content = null;
            }
        }

        /// <summary>
        /// Renders the elevated NaiveUI popover card surface with shadow and hairline border.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            double radius = NaiveTheme.Metrics.BorderRadius;
            context.DrawBoxShadow(Bounds, radius, 16.0, palette.ShadowColor, 0.0, 6.0);
            context.FillRoundedRectangle(Bounds, radius, radius, palette.PopoverBackground);
            context.DrawRoundedRectangle(
                Bounds,
                radius,
                radius,
                palette.Divider,
                1.0,
                strokeInset: true
            );
        }

        /// <summary>
        /// Synchronizes draft color, input text, preview chip, and immediate owner commits when MewUI's built-in <see cref="ColorPicker"/> changes.
        /// </summary>
        /// <param name="color">
        /// Newly selected color from MewUI's <see cref="ColorPicker"/>.
        /// </param>
        private void OnNativeColorChanged(Color color)
        {
            if (_syncing)
            {
                return;
            }

            _syncing = true;
            try
            {
                _draftColor = _owner.ShowAlpha ? color : color.WithAlpha(255);
                _spectrumCanvas.SetColor(_draftColor);
                _nativePicker.SelectedColor = _draftColor;
                _colorInput.Text = FormatColor(_draftColor, _owner.ActiveMode, _owner.ShowAlpha);
                if (_previewChip is not null)
                {
                    _previewChip.SwatchColor = _draftColor;
                }

                if ((_owner.Actions & NaiveColorPickerActions.Confirm) == 0)
                {
                    _owner.CommitFromPopup(_draftColor, isConfirm: false, isComplete: true);
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        /// <summary>
        /// Parses manually edited color strings and updates the spectrum canvas, native picker, and owner state.
        /// </summary>
        /// <param name="text">
        /// Current text inside <see cref="_colorInput"/>.
        /// </param>
        private void OnInputTextChanged(string text)
        {
            if (_syncing || !TryParseColor(text, out Color parsed))
            {
                return;
            }

            _syncing = true;
            try
            {
                _draftColor = _owner.ShowAlpha ? parsed : parsed.WithAlpha(255);
                _spectrumCanvas.SetColor(_draftColor);
                _nativePicker.SelectedColor = _draftColor;
                if (_previewChip is not null)
                {
                    _previewChip.SwatchColor = _draftColor;
                }

                if ((_owner.Actions & NaiveColorPickerActions.Confirm) == 0)
                {
                    _owner.CommitFromPopup(_draftColor, isConfirm: false, isComplete: true);
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        /// <summary>
        /// Applies a clicked preset swatch to the spectrum canvas, native picker, text box, and owner color.
        /// </summary>
        /// <param name="swatch">
        /// Clicked swatch color.
        /// </param>
        private void ApplySwatchSelection(Color swatch)
        {
            _syncing = true;
            try
            {
                _draftColor = _owner.ShowAlpha ? swatch : swatch.WithAlpha(255);
                _spectrumCanvas.SetColor(_draftColor);
                _nativePicker.SelectedColor = _draftColor;
                _colorInput.Text = FormatColor(_draftColor, _owner.ActiveMode, _owner.ShowAlpha);
                if (_previewChip is not null)
                {
                    _previewChip.SwatchColor = _draftColor;
                }

                if ((_owner.Actions & NaiveColorPickerActions.Confirm) == 0)
                {
                    _owner.CommitFromPopup(_draftColor, isConfirm: false, isComplete: true);
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        /// <summary>
        /// Advances <see cref="NaiveColorPicker.ActiveMode"/> to the next enabled format in <see cref="NaiveColorPicker.Modes"/>.
        /// </summary>
        private void CycleMode()
        {
            IReadOnlyList<NaiveColorMode> modes = _owner.Modes;
            if (modes.Count <= 1)
            {
                return;
            }

            int idx = 0;
            for (int i = 0; i < modes.Count; i++)
            {
                if (modes[i] == _owner.ActiveMode)
                {
                    idx = i;
                    break;
                }
            }

            NaiveColorMode nextMode = modes[(idx + 1) % modes.Count];
            _owner.ActiveMode = nextMode;
            _modeButton.Text = FormatModeLabel(nextMode);

            _syncing = true;
            try
            {
                _colorInput.Text = FormatColor(_draftColor, nextMode, _owner.ShowAlpha);
            }
            finally
            {
                _syncing = false;
            }
        }

        /// <summary>
        /// Formats a <see cref="NaiveColorMode"/> as a short uppercase pill label.
        /// </summary>
        /// <param name="mode">
        /// Color mode to format.
        /// </param>
        /// <returns>
        /// Uppercase short label.
        /// </returns>
        private static string FormatModeLabel(NaiveColorMode mode) =>
            mode switch
            {
                NaiveColorMode.Rgb => "RGB",
                NaiveColorMode.Hsl => "HSL",
                NaiveColorMode.Hsv => "HSV",
                _ => "HEX",
            };
    }

    /// <summary>
    /// Interactive hardware-accelerated inline 2D HSV Saturation-Value palette + Hue rainbow slider + Alpha opacity slider
    /// built on MewUI's <see cref="HsvColor"/> and <see cref="ImageSource.FromBgraPixels(int, int, byte[], bool)"/>.
    /// </summary>
    private sealed class NaiveColorSpectrumCanvas : Control
    {
        /// <summary>
        /// Height of the 2D Saturation-Value gradient square in DIPs.
        /// </summary>
        private const double SvHeight = 148.0;

        /// <summary>
        /// Height of the horizontal Hue and Alpha slider tracks in DIPs.
        /// </summary>
        private const double SliderHeight = 12.0;

        /// <summary>
        /// Vertical spacing between tracks in DIPs.
        /// </summary>
        private const double TrackGap = 10.0;

        /// <summary>
        /// Shared static Hue rainbow spectrum bitmap source.
        /// </summary>
        private static readonly ImageSource HueBarSource = BuildHueBarSource();

        /// <summary>
        /// Whether the alpha opacity slider is rendered.
        /// </summary>
        private readonly bool _showAlpha;

        /// <summary>
        /// Current hue angle in <c>[0, 360)</c>.
        /// </summary>
        private float _hue;

        /// <summary>
        /// Current saturation in <c>[0, 1]</c>.
        /// </summary>
        private float _sat;

        /// <summary>
        /// Current value/brightness in <c>[0, 1]</c>.
        /// </summary>
        private float _val;

        /// <summary>
        /// Current alpha opacity in <c>[0, 1]</c>.
        /// </summary>
        private float _alpha;

        /// <summary>
        /// Active drag target (<c>0</c> = none, <c>1</c> = SV square, <c>2</c> = Hue bar, <c>3</c> = Alpha bar).
        /// </summary>
        private int _dragTarget;

        /// <summary>
        /// Cached SV bitmap image for the current hue.
        /// </summary>
        private IImage? _svImage;

        /// <summary>
        /// Hue angle for which <see cref="_svImage"/> was generated.
        /// </summary>
        private float _cachedSvHue = -1f;

        /// <summary>
        /// Cached GPU image for <see cref="HueBarSource"/>.
        /// </summary>
        private IImage? _hueImage;

        /// <summary>
        /// Cached GPU image for the current RGB alpha ramp.
        /// </summary>
        private IImage? _alphaImage;

        /// <summary>
        /// RGB base color for which <see cref="_alphaImage"/> was generated.
        /// </summary>
        private Color _cachedAlphaRgb;

        /// <summary>
        /// Window currently holding mouse capture while dragging on the SV square or slider bars.
        /// </summary>
        private Window? _captureWindow;

        /// <summary>
        /// Occurs whenever the user drags on the SV square, Hue bar, or Alpha bar.
        /// </summary>
        public event Action<Color>? ColorChanged;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveColorSpectrumCanvas"/> class.
        /// </summary>
        /// <param name="initial">
        /// Initial color.
        /// </param>
        /// <param name="showAlpha">
        /// Whether to render the alpha slider.
        /// </param>
        public NaiveColorSpectrumCanvas(Color initial, bool showAlpha)
        {
            _showAlpha = showAlpha;
            Cursor = CursorType.Hand;
            SetColor(initial);
        }

        /// <summary>
        /// Synchronizes HSVA state from an external <see cref="Color"/>.
        /// </summary>
        /// <param name="color">
        /// Target color.
        /// </param>
        public void SetColor(Color color)
        {
            HsvColor hsv = HsvColor.FromColor(color);
            if (hsv.S > 0.001f)
            {
                _hue = hsv.H;
            }

            _sat = hsv.S;
            _val = hsv.V;
            _alpha = _showAlpha ? color.A / 255f : 1f;
            InvalidateVisual();
        }

        /// <summary>
        /// Measures the combined height of the SV square, Hue bar, and optional Alpha bar.
        /// </summary>
        /// <param name="availableSize">
        /// Available layout space.
        /// </param>
        /// <returns>
        /// Desired spectrum panel size in DIPs.
        /// </returns>
        protected override Size MeasureContent(Size availableSize)
        {
            double w = double.IsInfinity(availableSize.Width) ? 240.0 : availableSize.Width;
            double h =
                SvHeight + TrackGap + SliderHeight + (_showAlpha ? TrackGap + SliderHeight : 0.0);
            return new Size(w, h);
        }

        /// <summary>
        /// Renders the 2D SV gradient, Hue rainbow slider, optional Alpha slider, and crisp circular selection handles.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            IGraphicsFactory factory = GetGraphicsFactory();
            Rect svRect = new(Bounds.X, Bounds.Y, Bounds.Width, SvHeight);
            Rect hueRect = new(Bounds.X, svRect.Bottom + TrackGap, Bounds.Width, SliderHeight);
            Rect alphaRect = new(Bounds.X, hueRect.Bottom + TrackGap, Bounds.Width, SliderHeight);

            // 1. 2D Saturation-Value square
            EnsureSvImage(factory);
            if (_svImage is not null)
            {
                context.Save();
                context.SetClipRoundedRect(svRect, 3.0, 3.0);
                context.DrawImage(_svImage, svRect);
                context.Restore();
            }

            // SV handle circle
            double svX = svRect.X + _sat * svRect.Width;
            double svY = svRect.Y + (1.0 - _val) * svRect.Height;
            Rect svHandle = new(svX - 6.0, svY - 6.0, 12.0, 12.0);
            context.DrawEllipse(svHandle, Color.FromArgb(140, 0, 0, 0), 2.5);
            context.DrawEllipse(
                new Rect(svX - 5.0, svY - 5.0, 10.0, 10.0),
                Color.FromRgb(255, 255, 255),
                2.0
            );

            // 2. Hue rainbow slider
            _hueImage ??= HueBarSource.CreateImage(factory);
            context.Save();
            context.SetClipRoundedRect(hueRect, SliderHeight * 0.5, SliderHeight * 0.5);
            context.DrawImage(_hueImage, hueRect);
            context.Restore();

            double hueX = hueRect.X + Math.Clamp(_hue / 360.0, 0.0, 1.0) * hueRect.Width;
            DrawSliderThumb(context, hueX, hueRect.Y + hueRect.Height * 0.5);

            // 3. Optional Alpha opacity slider
            if (_showAlpha)
            {
                DrawCheckerboard(context, alphaRect, SliderHeight * 0.5, 4.0);
                Color pureRgb = HsvColor.HsvToRgb(_hue, _sat, _val);
                EnsureAlphaImage(factory, pureRgb);
                if (_alphaImage is not null)
                {
                    context.Save();
                    context.SetClipRoundedRect(alphaRect, SliderHeight * 0.5, SliderHeight * 0.5);
                    context.DrawImage(_alphaImage, alphaRect);
                    context.Restore();
                }

                double alphaX = alphaRect.X + Math.Clamp(_alpha, 0.0, 1.0) * alphaRect.Width;
                DrawSliderThumb(context, alphaX, alphaRect.Y + alphaRect.Height * 0.5);
            }
        }

        /// <summary>
        /// Begins dragging on the SV square, Hue bar, or Alpha bar.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (
                e.Button != MouseButton.Left
                || NaiveOverlayAnchorHelper.FindWindow(this) is not Window window
            )
            {
                return;
            }

            Point p = e.GetPosition(this);
            if (p.Y <= SvHeight + 3.0)
            {
                _dragTarget = 1;
            }
            else if (p.Y <= SvHeight + TrackGap + SliderHeight + 4.0)
            {
                _dragTarget = 2;
            }
            else if (_showAlpha)
            {
                _dragTarget = 3;
            }

            if (_dragTarget != 0)
            {
                _captureWindow = window;
                window.CaptureMouse(this);
                e.Handled = true;
                ApplyPointer(p);
            }
        }

        /// <summary>
        /// Updates live HSVA values while dragging.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragTarget != 0 && NaiveOverlayAnchorHelper.FindWindow(this) is not null)
            {
                e.Handled = true;
                ApplyPointer(e.GetPosition(this));
            }
        }

        /// <summary>
        /// Ends dragging on pointer release and releases mouse capture.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            ReleaseDragCapture();
            base.OnMouseUp(e);
        }

        /// <summary>
        /// Releases active mouse capture when detached from the visual tree.
        /// </summary>
        /// <param name="oldRoot">
        /// Previous visual root.
        /// </param>
        /// <param name="newRoot">
        /// New visual root, or <see langword="null"/> when detached.
        /// </param>
        protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
        {
            base.OnVisualRootChanged(oldRoot, newRoot);
            if (newRoot is null)
            {
                ReleaseDragCapture();
            }
        }

        /// <summary>
        /// Releases active mouse capture and cached GPU gradient bitmaps on disposal.
        /// </summary>
        protected override void OnDispose()
        {
            ReleaseDragCapture();
            _svImage?.Dispose();
            _hueImage?.Dispose();
            _alphaImage?.Dispose();
            _svImage = null;
            _hueImage = null;
            _alphaImage = null;
            base.OnDispose();
        }

        /// <summary>
        /// Ends any active spectrum drag gesture and releases window mouse capture.
        /// </summary>
        private void ReleaseDragCapture()
        {
            _dragTarget = 0;
            if (_captureWindow is not null)
            {
                _captureWindow.ReleaseMouseCapture();
                _captureWindow = null;
            }
        }

        /// <summary>
        /// Applies a local pointer position to the active drag track and emits <see cref="ColorChanged"/>.
        /// </summary>
        /// <param name="p">
        /// Control-local pointer coordinates.
        /// </param>
        private void ApplyPointer(Point p)
        {
            double w = Math.Max(1.0, Bounds.Width);
            double nx = Math.Clamp(p.X / w, 0.0, 1.0);

            if (_dragTarget == 1)
            {
                _sat = (float)nx;
                _val = (float)(1.0 - Math.Clamp(p.Y / SvHeight, 0.0, 1.0));
            }
            else if (_dragTarget == 2)
            {
                _hue = (float)(nx * 359.9);
            }
            else if (_dragTarget == 3)
            {
                _alpha = (float)nx;
            }

            InvalidateVisual();
            byte a = _showAlpha
                ? (byte)Math.Clamp(Math.Round(_alpha * 255.0), 0.0, 255.0)
                : (byte)255;
            Color next = HsvColor.HsvToRgb(_hue, _sat, _val).WithAlpha(a);
            ColorChanged?.Invoke(next);
        }

        /// <summary>
        /// Rebuilds the cached SV gradient bitmap whenever <see cref="_hue"/> changes.
        /// </summary>
        /// <param name="factory">
        /// Active graphics factory.
        /// </param>
        private void EnsureSvImage(IGraphicsFactory factory)
        {
            if (_svImage is not null && Math.Abs(_cachedSvHue - _hue) < 0.25f)
            {
                return;
            }

            _svImage?.Dispose();
            const int size = 64;
            byte[] bgra = new byte[size * size * 4];
            Color hueRgb = HsvColor.HueToRgb(_hue);

            for (int y = 0; y < size; y++)
            {
                float v = 1f - y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float s = x / (float)(size - 1);
                    float r = (255f + (hueRgb.R - 255f) * s) * v;
                    float g = (255f + (hueRgb.G - 255f) * s) * v;
                    float b = (255f + (hueRgb.B - 255f) * s) * v;
                    int idx = (y * size + x) * 4;
                    bgra[idx] = (byte)Math.Clamp((int)Math.Round(b), 0, 255);
                    bgra[idx + 1] = (byte)Math.Clamp((int)Math.Round(g), 0, 255);
                    bgra[idx + 2] = (byte)Math.Clamp((int)Math.Round(r), 0, 255);
                    bgra[idx + 3] = 255;
                }
            }

            using ImageSource src = ImageSource.FromBgraPixels(size, size, bgra, hasAlpha: false);
            _svImage = src.CreateImage(factory);
            _cachedSvHue = _hue;
        }

        /// <summary>
        /// Rebuilds the cached alpha gradient bitmap whenever the base RGB color changes.
        /// </summary>
        /// <param name="factory">
        /// Active graphics factory.
        /// </param>
        /// <param name="rgb">
        /// Current opaque RGB color.
        /// </param>
        private void EnsureAlphaImage(IGraphicsFactory factory, Color rgb)
        {
            if (_alphaImage is not null && _cachedAlphaRgb == rgb)
            {
                return;
            }

            _alphaImage?.Dispose();
            const int w = 64;
            byte[] bgra = new byte[w * 4];
            for (int x = 0; x < w; x++)
            {
                byte a = (byte)Math.Round(x * 255.0 / (w - 1));
                int idx = x * 4;
                bgra[idx] = rgb.B;
                bgra[idx + 1] = rgb.G;
                bgra[idx + 2] = rgb.R;
                bgra[idx + 3] = a;
            }

            using ImageSource src = ImageSource.FromBgraPixels(w, 1, bgra, hasAlpha: true);
            _alphaImage = src.CreateImage(factory);
            _cachedAlphaRgb = rgb;
        }

        /// <summary>
        /// Builds the static 360-degree horizontal Hue rainbow bitmap source.
        /// </summary>
        /// <returns>
        /// Decoded Hue rainbow <see cref="ImageSource"/>.
        /// </returns>
        private static ImageSource BuildHueBarSource()
        {
            const int w = 180;
            byte[] bgra = new byte[w * 4];
            for (int x = 0; x < w; x++)
            {
                Color c = HsvColor.HueToRgb(x * 360f / w);
                int idx = x * 4;
                bgra[idx] = c.B;
                bgra[idx + 1] = c.G;
                bgra[idx + 2] = c.R;
                bgra[idx + 3] = 255;
            }

            return ImageSource.FromBgraPixels(w, 1, bgra, hasAlpha: false);
        }

        /// <summary>
        /// Draws a crisp circular white slider thumb centered at <c>(cx, cy)</c>.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        /// <param name="cx">
        /// Center X coordinate.
        /// </param>
        /// <param name="cy">
        /// Center Y coordinate.
        /// </param>
        private static void DrawSliderThumb(IGraphicsContext context, double cx, double cy)
        {
            Rect thumb = new(cx - 6.0, cy - 6.0, 12.0, 12.0);
            context.FillEllipse(thumb, Color.FromRgb(255, 255, 255));
            context.DrawEllipse(thumb, Color.FromArgb(140, 0, 0, 0), 1.5);
        }
    }

    /// <summary>
    /// Lightweight swatch chip rendered in the preset grid and preview slot with alpha checkerboard support.
    /// </summary>
    private sealed class NaiveColorSwatchChip : Control
    {
        /// <summary>
        /// Backing field for <see cref="SwatchColor"/>.
        /// </summary>
        private Color _swatchColor;

        /// <summary>
        /// Indicates whether the chip responds to click events.
        /// </summary>
        private readonly bool _interactive;

        /// <summary>
        /// Occurs when an interactive swatch chip is clicked.
        /// </summary>
        public event Action? Clicked;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveColorSwatchChip"/> class.
        /// </summary>
        /// <param name="color">
        /// Swatch fill color.
        /// </param>
        /// <param name="interactive">
        /// Whether clicking this chip triggers <see cref="Clicked"/>.
        /// </param>
        public NaiveColorSwatchChip(Color color, bool interactive)
        {
            _swatchColor = color;
            _interactive = interactive;
            Cursor = interactive ? CursorType.Hand : CursorType.Arrow;
            Focusable = false;
        }

        /// <summary>
        /// Gets or sets the displayed swatch color.
        /// </summary>
        public Color SwatchColor
        {
            get => _swatchColor;
            set
            {
                if (_swatchColor != value)
                {
                    _swatchColor = value;
                    InvalidateVisual();
                }
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether this swatch shows an active selection outline.
        /// </summary>
        public bool IsSelected { get; set; }

        /// <summary>
        /// Renders the checkerboard backdrop, color fill, and hover/selection border.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            const double radius = 3.0;

            if (_swatchColor.A < 255)
            {
                DrawCheckerboard(context, Bounds, radius, 4.0);
            }

            context.FillRoundedRectangle(Bounds, radius, radius, _swatchColor);

            Color border =
                IsSelected || (_interactive && IsMouseOver) ? palette.Primary : palette.Border;
            double thickness = IsSelected ? 1.5 : 1.0;
            context.DrawRoundedRectangle(
                Bounds,
                radius,
                radius,
                border,
                thickness,
                strokeInset: true
            );
        }

        /// <summary>
        /// Invokes <see cref="Clicked"/> on left click when interactive.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_interactive && e.Button == MouseButton.Left)
            {
                e.Handled = true;
                Clicked?.Invoke();
            }
        }

        /// <summary>
        /// Repaints hover ring on pointer enter.
        /// </summary>
        protected override void OnMouseEnter()
        {
            base.OnMouseEnter();
            if (_interactive)
            {
                InvalidateVisual();
            }
        }

        /// <summary>
        /// Clears hover ring on pointer leave.
        /// </summary>
        protected override void OnMouseLeave()
        {
            base.OnMouseLeave();
            if (_interactive)
            {
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Transparent full-window click-away overlay backdrop hosting <see cref="NaiveColorPickerPopup"/>.
    /// </summary>
    private sealed class NaiveColorPickerBackdrop : UserControl
    {
        /// <summary>
        /// Dismiss callback invoked when clicking outside the popup card.
        /// </summary>
        private readonly Action _onDismiss;

        /// <summary>
        /// Hosted popup surface element.
        /// </summary>
        private readonly Element _popup;

        /// <summary>
        /// Initializes a new instance of the <see cref="NaiveColorPickerBackdrop"/> class.
        /// </summary>
        /// <param name="popup">
        /// Anchored popup element.
        /// </param>
        /// <param name="onDismiss">
        /// Callback invoked on outside click.
        /// </param>
        public NaiveColorPickerBackdrop(Element popup, Action onDismiss)
        {
            _popup = popup;
            _onDismiss = onDismiss;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            Content = popup;
        }

        /// <summary>
        /// Captures hits outside the popup card so clicking away closes the color picker cleanly.
        /// </summary>
        /// <param name="point">
        /// Pointer coordinates in window space.
        /// </param>
        /// <returns>
        /// Hit element inside the popup, or this backdrop for outside clicks.
        /// </returns>
        protected override UIElement? OnHitTest(Point point)
        {
            if (!Bounds.Contains(point))
            {
                return null;
            }

            return base.OnHitTest(point) ?? this;
        }

        /// <summary>
        /// Dismisses the popup when clicking outside the popup bounds.
        /// </summary>
        /// <param name="e">
        /// Mouse event arguments.
        /// </param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (NaiveOverlayAnchorHelper.FindWindow(this) is null)
            {
                return;
            }

            Point local = e.GetPosition(this);
            Point windowPt = new(Bounds.X + local.X, Bounds.Y + local.Y);
            if (!_popup.Bounds.Contains(windowPt))
            {
                e.Handled = true;
                _onDismiss();
            }
        }
    }
}
