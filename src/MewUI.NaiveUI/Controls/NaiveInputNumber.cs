using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Stepper button placement options for <see cref="NaiveInputNumber"/> matching NaiveUI <c>button-placement</c>.
/// </summary>
public enum NaiveInputNumberButtonPlacement
{
    /// <summary>
    /// Places both decrement (<c>−</c>) and increment (<c>+</c>) buttons on the right edge (<c>button-placement="right"</c>).
    /// </summary>
    Right,

    /// <summary>
    /// Places decrement (<c>−</c>) on the left edge and increment (<c>+</c>) on the right edge (<c>button-placement="both"</c>).
    /// </summary>
    Both,
}

/// <summary>
/// NaiveUI numeric input control matching web <c>n-input-number</c> with nullable <see cref="decimal"/> values,
/// <see cref="Min"/>/<see cref="Max"/>/<see cref="Step"/>/<see cref="Precision"/> constraints, <c>Right</c> or
/// <c>Both</c> stepper button placement (<see cref="ButtonPlacement"/>), optional <see cref="ShowButton"/>,
/// <see cref="IsClearable"/>, <see cref="Prefix"/>/<see cref="Suffix"/> slots, custom <see cref="Format"/> &amp;
/// <see cref="Parse"/> hooks, custom <see cref="Validator"/>, keyboard arrow stepping, sizes, validation status,
/// and seamless joining inside <see cref="NaiveInputGroup"/>.
/// </summary>
/// <remarks>
/// Wraps a chromeless <see cref="TextBox"/> (<see cref="NaiveStyleNames.InputBare"/>) inside a unified NaiveUI
/// input frame with hover/focus border rings and non-focusable <c>−</c>/<c>+</c> icon triggers so clicking steppers
/// updates values immediately without stealing keyboard focus or clipping focus halos.
/// </remarks>
public class NaiveInputNumber : UserControl
{
    /// <summary>
    /// Embedded chromeless <see cref="TextBox"/> displaying formatted numeric text and accepting keyboard input.
    /// </summary>
    private readonly TextBox _input;

    /// <summary>
    /// Left-docked decrement (<c>−</c>) stepper trigger used in <see cref="NaiveInputNumberButtonPlacement.Both"/> mode.
    /// </summary>
    private readonly NaiveInputIconTrigger _leftMinusBtn;

    /// <summary>
    /// Leading prefix slot host.
    /// </summary>
    private readonly ContentControl _prefixHost;

    /// <summary>
    /// Trailing clear (<c>×</c>) trigger shown when <see cref="IsClearable"/> is enabled and a value is present.
    /// </summary>
    private readonly NaiveInputIconTrigger _clearBtn;

    /// <summary>
    /// Trailing suffix slot host.
    /// </summary>
    private readonly ContentControl _suffixHost;

    /// <summary>
    /// Right-side decrement (<c>−</c>) stepper trigger used in <see cref="NaiveInputNumberButtonPlacement.Right"/> mode.
    /// </summary>
    private readonly NaiveInputIconTrigger _rightMinusBtn;

    /// <summary>
    /// Right-side increment (<c>+</c>) stepper trigger used in both <c>Right</c> and <c>Both</c> placements.
    /// </summary>
    private readonly NaiveInputIconTrigger _rightPlusBtn;

    /// <summary>
    /// Left horizontal stack holding left minus button (in <c>Both</c> placement) and optional prefix.
    /// </summary>
    private readonly StackPanel _leadingStack;

    /// <summary>
    /// Right horizontal stack holding clear button, suffix, and right stepper triggers.
    /// </summary>
    private readonly StackPanel _trailingStack;

    /// <summary>
    /// Backing field for <see cref="Value"/>.
    /// </summary>
    private decimal? _value;

    /// <summary>
    /// Backing field for <see cref="Min"/>.
    /// </summary>
    private decimal? _min;

    /// <summary>
    /// Backing field for <see cref="Max"/>.
    /// </summary>
    private decimal? _max;

    /// <summary>
    /// Backing field for <see cref="Step"/>.
    /// </summary>
    private decimal _step = 1m;

    /// <summary>
    /// Backing field for <see cref="Precision"/>.
    /// </summary>
    private int? _precision;

    /// <summary>
    /// Backing field for <see cref="InputSize"/>.
    /// </summary>
    private NaiveSize _inputSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="ButtonPlacement"/>.
    /// </summary>
    private NaiveInputNumberButtonPlacement _buttonPlacement =
        NaiveInputNumberButtonPlacement.Right;

    /// <summary>
    /// Backing field for <see cref="ShowButton"/>.
    /// </summary>
    private bool _showButton = true;

    /// <summary>
    /// Backing field for <see cref="IsClearable"/>.
    /// </summary>
    private bool _isClearable;

    /// <summary>
    /// Backing field for <see cref="IsReadOnly"/>.
    /// </summary>
    private bool _isReadOnly;

    /// <summary>
    /// Backing field for <see cref="Keyboard"/>.
    /// </summary>
    private bool _keyboard = true;

    /// <summary>
    /// Tracks whether the embedded <see cref="TextBox"/> currently holds keyboard focus.
    /// </summary>
    private bool _isFocused;

    /// <summary>
    /// Tracks whether the current raw text failed parsing or <see cref="Validator"/> checks while editing.
    /// </summary>
    private bool _hasInvalidInput;

    /// <summary>
    /// Re-entrancy guard suppressing feedback recursion when syncing formatted text into <see cref="_input"/>.
    /// </summary>
    private bool _suppressTextSync;

    /// <summary>
    /// Selective corner mask assigned by <see cref="NaiveInputGroup"/>.
    /// </summary>
    private NaiveButton.ButtonCornerMask _groupCornerMask = NaiveButton.ButtonCornerMask.All;

    /// <summary>
    /// Backing field for <see cref="Format"/>.
    /// </summary>
    private Func<decimal?, string>? _format;

    /// <summary>
    /// Backing field for <see cref="Parse"/>.
    /// </summary>
    private Func<string, decimal?>? _parse;

    /// <summary>
    /// Backing field for <see cref="Validator"/>.
    /// </summary>
    private Func<decimal, bool>? _validator;

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes.
    /// </summary>
    public event Action<decimal?>? ValueChanged;

    /// <summary>
    /// Occurs when the user clicks the inline clear button.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Tracks whether this numeric input is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveInputNumber"/> class.
    /// </summary>
    /// <param name="initialValue">
    /// Optional initial numeric value.
    /// </param>
    public NaiveInputNumber(decimal? initialValue = null)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        Width = 180.0;

        _input = new TextBox
        {
            StyleName = NaiveStyleNames.InputBare,
            Placeholder = Placeholder,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _input.TextChanged += HandleRawTextChanged;
        _input.GotFocus += HandleInputGotFocus;
        _input.LostFocus += HandleInputLostFocus;
        _input.KeyDown += HandleInputKeyDown;

        _leftMinusBtn = new NaiveInputIconTrigger(NaiveIconKind.Minus, 13.0)
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _leftMinusBtn.Clicked += Decrement;

        _prefixHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _leadingStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        };
        _leadingStack.Add(_leftMinusBtn);
        _leadingStack.Add(_prefixHost);

        _clearBtn = new NaiveInputIconTrigger(NaiveIconKind.Close, 10.0, isCircularBadge: true)
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _clearBtn.Clicked += Clear;

        _suffixHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _rightMinusBtn = new NaiveInputIconTrigger(NaiveIconKind.Minus, 13.0)
        {
            VerticalAlignment = VerticalAlignment.Center,
        };
        _rightMinusBtn.Clicked += Decrement;

        _rightPlusBtn = new NaiveInputIconTrigger(NaiveIconKind.Plus, 13.0)
        {
            VerticalAlignment = VerticalAlignment.Center,
        };
        _rightPlusBtn.Clicked += Increment;

        _trailingStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
        };
        _trailingStack.Add(_clearBtn);
        _trailingStack.Add(_suffixHost);
        _trailingStack.Add(_rightMinusBtn);
        _trailingStack.Add(_rightPlusBtn);

        DockPanel layout = new() { LastChildFill = true };
        DockPanel.SetDock(_leadingStack, Dock.Left);
        DockPanel.SetDock(_trailingStack, Dock.Right);
        layout.Add(_leadingStack);
        layout.Add(_trailingStack);
        layout.Add(_input);
        Content = layout;

        _value = initialValue;
        ApplySizeMetrics();
        SyncTextFromValue();
        UpdateControlsState();
    }

    /// <summary>
    /// Gets or sets the nullable numeric value (automatically clamped to <see cref="Min"/>/<see cref="Max"/> and
    /// rounded to <see cref="Precision"/> when set).
    /// </summary>
    public decimal? Value
    {
        get => _value;
        set
        {
            decimal? normalized = NormalizeValue(value);
            if (_value == normalized && !_hasInvalidInput)
            {
                return;
            }

            _hasInvalidInput = false;
            bool changed = _value != normalized;
            _value = normalized;
            SyncTextFromValue();
            UpdateControlsState();
            InvalidateVisual();

            if (changed)
            {
                ValueChanged?.Invoke(_value);
            }
        }
    }

    /// <summary>
    /// Gets or sets the optional minimum allowed value (matches NaiveUI <c>min</c>).
    /// </summary>
    public decimal? Min
    {
        get => _min;
        set
        {
            _min = value;
            if (_value.HasValue)
            {
                decimal? normalized = NormalizeValue(_value);
                if (normalized != _value)
                {
                    Value = normalized;
                    return;
                }
            }

            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets the optional maximum allowed value (matches NaiveUI <c>max</c>).
    /// </summary>
    public decimal? Max
    {
        get => _max;
        set
        {
            _max = value;
            if (_value.HasValue)
            {
                decimal? normalized = NormalizeValue(_value);
                if (normalized != _value)
                {
                    Value = normalized;
                    return;
                }
            }

            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets the increment/decrement step amount (defaults to <c>1</c>).
    /// </summary>
    public decimal Step
    {
        get => _step;
        set
        {
            _step = value > 0m ? value : 1m;
            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets the optional fixed decimal precision (matches NaiveUI <c>precision</c>).
    /// </summary>
    public int? Precision
    {
        get => _precision;
        set
        {
            _precision = value.HasValue ? Math.Clamp(value.Value, 0, 12) : null;
            decimal? previous = _value;
            if (_value.HasValue)
            {
                _value = NormalizeValue(_value);
            }

            SyncTextFromValue();
            UpdateControlsState();
            InvalidateVisual();

            if (previous != _value)
            {
                ValueChanged?.Invoke(_value);
            }
        }
    }

    /// <summary>
    /// Gets or sets placeholder text shown when <see cref="Value"/> is <c>null</c>
    /// (defaults to <see cref="NaiveLocale.InputPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.InputPlaceholder;
        set
        {
            _customPlaceholder = value ?? string.Empty;
            _input.Placeholder = _customPlaceholder;
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI height and typography size tier.
    /// </summary>
    public NaiveSize InputSize
    {
        get => _inputSize;
        set
        {
            if (_inputSize != value)
            {
                _inputSize = value;
                ApplySizeMetrics();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the validation status border color (<c>Default</c>, <c>Success</c>, <c>Warning</c>, or <c>Error</c>).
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
    /// Gets or sets whether stepper buttons sit on the <c>Right</c> or on <c>Both</c> sides
    /// (matches NaiveUI <c>button-placement</c>).
    /// </summary>
    public NaiveInputNumberButtonPlacement ButtonPlacement
    {
        get => _buttonPlacement;
        set
        {
            if (_buttonPlacement != value)
            {
                _buttonPlacement = value;
                UpdateControlsState();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether increment/decrement stepper buttons are visible (matches NaiveUI <c>show-button</c>).
    /// </summary>
    public bool ShowButton
    {
        get => _showButton;
        set
        {
            if (_showButton != value)
            {
                _showButton = value;
                UpdateControlsState();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hovering or focusing a populated value reveals a clear button.
    /// </summary>
    public bool IsClearable
    {
        get => _isClearable;
        set
        {
            _isClearable = value;
            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether edits and stepping are blocked while keeping the value selectable.
    /// </summary>
    public bool IsReadOnly
    {
        get => _isReadOnly;
        set
        {
            _isReadOnly = value;
            _input.IsReadOnly = value;
            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether Up/Down keyboard arrows step the value (defaults to <c>true</c>).
    /// </summary>
    public bool Keyboard
    {
        get => _keyboard;
        set => _keyboard = value;
    }

    /// <summary>
    /// Gets or sets an optional leading prefix element (matches NaiveUI <c>#prefix</c> slot).
    /// </summary>
    public Element? Prefix
    {
        get => _prefixHost.Content;
        set
        {
            _prefixHost.Content = value;
            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets an optional trailing suffix element (matches NaiveUI <c>#suffix</c> slot).
    /// </summary>
    public Element? Suffix
    {
        get => _suffixHost.Content;
        set
        {
            _suffixHost.Content = value;
            UpdateControlsState();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom display formatter converting <see cref="Value"/> to text (matches NaiveUI <c>format</c>).
    /// </summary>
    public Func<decimal?, string>? Format
    {
        get => _format;
        set
        {
            _format = value;
            SyncTextFromValue();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom parser converting raw user input to a <see cref="decimal"/> (matches NaiveUI <c>parse</c>).
    /// </summary>
    public Func<string, decimal?>? Parse
    {
        get => _parse;
        set => _parse = value;
    }

    /// <summary>
    /// Gets or sets an optional custom validation predicate returning <c>true</c> for permitted numeric values
    /// (matches NaiveUI <c>validator</c>).
    /// </summary>
    public Func<decimal, bool>? Validator
    {
        get => _validator;
        set
        {
            _validator = value;
            UpdateControlsState();
        }
    }

    /// <summary>
    /// Configures <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Target numeric value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetValue(decimal? value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Min"/> and <see cref="Max"/> bounds fluently.
    /// </summary>
    /// <param name="min">
    /// Minimum allowed value.
    /// </param>
    /// <param name="max">
    /// Maximum allowed value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetRange(decimal? min, decimal? max)
    {
        _min = min;
        _max = max;
        if (_value.HasValue)
        {
            Value = NormalizeValue(_value);
        }
        else
        {
            UpdateControlsState();
        }

        return this;
    }

    /// <summary>
    /// Configures <see cref="Step"/> fluently.
    /// </summary>
    /// <param name="step">
    /// Positive step increment.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetStep(decimal step)
    {
        Step = step;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Precision"/> fluently.
    /// </summary>
    /// <param name="precision">
    /// Fixed decimal places, or <c>null</c> for automatic formatting.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetPrecision(int? precision)
    {
        Precision = precision;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ButtonPlacement"/> fluently.
    /// </summary>
    /// <param name="placement">
    /// <c>Right</c> or <c>Both</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetButtonPlacement(NaiveInputNumberButtonPlacement placement)
    {
        ButtonPlacement = placement;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowButton"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether stepper buttons are visible.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber ShowButtons(bool show = true)
    {
        ShowButton = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether the inline clear button is enabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> with a muted text label fluently.
    /// </summary>
    /// <param name="text">
    /// Prefix text (for example <c>"$"</c> or <c>"¥"</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetPrefix(string text)
    {
        Prefix = new NaiveText(text).SetDepth(NaiveTypographyDepth.Depth3);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> with a custom element fluently.
    /// </summary>
    /// <param name="element">
    /// Prefix element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetPrefix(Element? element)
    {
        Prefix = element;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> with a muted text label fluently.
    /// </summary>
    /// <param name="text">
    /// Suffix unit label (for example <c>"%"</c> or <c>"kg"</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetSuffix(string text)
    {
        Suffix = new NaiveText(text).SetDepth(NaiveTypographyDepth.Depth3);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> with a custom element fluently.
    /// </summary>
    /// <param name="element">
    /// Suffix element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetSuffix(Element? element)
    {
        Suffix = element;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Format"/> and <see cref="Parse"/> hooks fluently.
    /// </summary>
    /// <param name="format">
    /// Display formatter.
    /// </param>
    /// <param name="parse">
    /// Raw input parser.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetFormatAndParse(
        Func<decimal?, string>? format,
        Func<string, decimal?>? parse
    )
    {
        _parse = parse;
        Format = format;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Validator"/> fluently.
    /// </summary>
    /// <param name="validator">
    /// Validation predicate receiving candidate numeric values.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetValidator(Func<decimal, bool>? validator)
    {
        Validator = validator;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetSize(NaiveSize size)
    {
        InputSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsReadOnly"/> fluently.
    /// </summary>
    /// <param name="readOnly">
    /// Whether edits are blocked.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber ReadOnly(bool readOnly = true)
    {
        IsReadOnly = readOnly;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable all interaction; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputNumber"/> instance.
    /// </returns>
    public NaiveInputNumber Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        _input.IsEnabled = !disabled;
        UpdateControlsState();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Increments <see cref="Value"/> by <see cref="Step"/> respecting <see cref="Max"/> and <see cref="Validator"/>.
    /// </summary>
    public void Increment()
    {
        if (!IsEffectivelyEnabled || _isReadOnly)
        {
            return;
        }

        decimal next = ComputeNextSteppedValue(+1);
        if (CanAccept(next))
        {
            Value = next;
        }
    }

    /// <summary>
    /// Decrements <see cref="Value"/> by <see cref="Step"/> respecting <see cref="Min"/> and <see cref="Validator"/>.
    /// </summary>
    public void Decrement()
    {
        if (!IsEffectivelyEnabled || _isReadOnly)
        {
            return;
        }

        decimal next = ComputeNextSteppedValue(-1);
        if (CanAccept(next))
        {
            Value = next;
        }
    }

    /// <summary>
    /// Clears <see cref="Value"/> to <c>null</c> and raises <see cref="Cleared"/>.
    /// </summary>
    public void Clear()
    {
        if (!IsEffectivelyEnabled || _isReadOnly)
        {
            return;
        }

        Value = null;
        Cleared?.Invoke();
    }

    /// <summary>
    /// Moves keyboard focus to the inner text input.
    /// </summary>
    public void FocusInput() => _input.Focus();

    /// <summary>
    /// Returns the formatted display string for the current <see cref="Value"/>.
    /// </summary>
    /// <returns>
    /// Formatted numeric string, or empty string when <see cref="Value"/> is <c>null</c>.
    /// </returns>
    public string GetFormattedText()
    {
        if (_format is not null)
        {
            return _format(_value) ?? string.Empty;
        }

        if (!_value.HasValue)
        {
            return string.Empty;
        }

        return _precision.HasValue
            ? _value.Value.ToString($"F{_precision.Value}", CultureInfo.InvariantCulture)
            : _value.Value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Gets whether the embedded numeric editor currently holds keyboard focus.
    /// </summary>
    internal bool IsInputFocused => _isFocused;

    /// <summary>
    /// Gets whether the control is currently rendering a warning or error validation border.
    /// </summary>
    internal bool HasElevatedValidationStatus =>
        _hasInvalidInput || _status is NaiveStatus.Warning or NaiveStatus.Error;

    /// <summary>
    /// Sets which corners remain rounded when joined inside a <see cref="NaiveInputGroup"/>.
    /// </summary>
    /// <param name="mask">
    /// Corner bitmask.
    /// </param>
    internal void SetGroupCornerMask(NaiveButton.ButtonCornerMask mask)
    {
        if (_groupCornerMask != mask)
        {
            _groupCornerMask = mask;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so default placeholders refresh live.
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
        if (newRoot is not null)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            if (_customPlaceholder is null)
            {
                _input.Placeholder = Placeholder;
            }
        }
        else if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }
    }

    /// <summary>
    /// Unsubscribes from <see cref="NaiveI18n.Changed"/> on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        base.OnDispose();
    }

    /// <summary>
    /// Updates the embedded input placeholder whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _)
    {
        if (_customPlaceholder is null)
        {
            _input.Placeholder = Placeholder;
        }
    }

    /// <summary>
    /// Measures the control to NaiveUI's calibrated height for <see cref="InputSize"/>.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        Size contentSize = base.MeasureContent(availableSize);
        double h = NaiveTheme.Metrics.GetControlHeight(_inputSize);
        double w = !double.IsNaN(Width) && Width > 0 ? Width : Math.Max(140.0, contentSize.Width);
        return new Size(w, h);
    }

    /// <summary>
    /// Renders the unified NaiveUI numeric input frame, hover/focus/status border, and focus halo.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Rect rect = GetSnappedBorderBounds(Bounds);
        bool enabled = IsEffectivelyEnabled;
        double radius = metrics.BorderRadius;

        NaiveStatus effectiveStatus = _hasInvalidInput ? NaiveStatus.Error : _status;
        Color accent = effectiveStatus switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.Primary,
        };
        Color hoverBorder = effectiveStatus switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.PrimaryHover,
        };

        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border =
            !enabled ? palette.Divider
            : _isFocused ? accent
            : IsMouseOver ? hoverBorder
            : effectiveStatus is NaiveStatus.Warning or NaiveStatus.Error ? accent
            : palette.Border;

        if (enabled && _isFocused)
        {
            Rect ring = new(rect.X - 1.5, rect.Y - 1.5, rect.Width + 3.0, rect.Height + 3.0);
            NaiveInputShapeHelper.DrawOutline(
                context,
                ring,
                radius + 1.5,
                new Pen(accent.WithAlpha(51), 2.0),
                _groupCornerMask
            );
        }

        NaiveInputShapeHelper.Fill(context, rect, radius, bg, _groupCornerMask);
        NaiveInputShapeHelper.DrawOutline(
            context,
            rect,
            radius,
            new Pen(border, metrics.BorderThickness),
            _groupCornerMask
        );
    }

    /// <summary>
    /// Refreshes hover border and clear button visibility on pointer enter.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        UpdateControlsState();
        InvalidateVisual();
    }

    /// <summary>
    /// Refreshes resting border and clear button visibility on pointer leave.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        UpdateControlsState();
        InvalidateVisual();
    }

    /// <summary>
    /// Focuses the inner text editor when clicking empty padded regions inside the frame.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButton.Left && IsEffectivelyEnabled && !e.Handled)
        {
            FocusInput();
        }
    }

    /// <summary>
    /// Parses live typed text, updating <see cref="Value"/> when valid or flagging invalid syntax until blur.
    /// </summary>
    /// <param name="raw">
    /// Current raw text inside <see cref="_input"/>.
    /// </param>
    private void HandleRawTextChanged(string raw)
    {
        if (_suppressTextSync)
        {
            return;
        }

        if (_isReadOnly)
        {
            SyncTextFromValue();
            return;
        }

        string trimmed = (raw ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            _hasInvalidInput = false;
            if (_value.HasValue)
            {
                _value = null;
                UpdateControlsState();
                ValueChanged?.Invoke(null);
            }

            InvalidateVisual();
            return;
        }

        if (TryParseRawText(trimmed, out decimal? parsed))
        {
            if (parsed.HasValue && !CanAccept(parsed.Value))
            {
                _hasInvalidInput = true;
                InvalidateVisual();
                return;
            }

            _hasInvalidInput = false;
            decimal? normalized = NormalizeValue(parsed);
            if (_value != normalized)
            {
                _value = normalized;
                UpdateControlsState();
                ValueChanged?.Invoke(_value);
            }

            InvalidateVisual();
        }
        else
        {
            // Allow transient typing states such as "-" or "12." without overwriting the caret until blur.
            bool isTransient = trimmed is "-" or "+" or "." or "-.";
            _hasInvalidInput = !isTransient;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Updates focus border ring when the inner editor gains focus.
    /// </summary>
    private void HandleInputGotFocus()
    {
        _isFocused = true;
        UpdateControlsState();
        InvalidateVisual();
    }

    /// <summary>
    /// Commits or restores canonical formatted text when the inner editor loses focus.
    /// </summary>
    private void HandleInputLostFocus()
    {
        _isFocused = false;
        _hasInvalidInput = false;
        SyncTextFromValue();
        UpdateControlsState();
        InvalidateVisual();
    }

    /// <summary>
    /// Handles Up/Down keyboard stepping and Enter commit.
    /// </summary>
    /// <param name="e">
    /// Key event arguments.
    /// </param>
    private void HandleInputKeyDown(KeyEventArgs e)
    {
        if (!IsEffectivelyEnabled || _isReadOnly)
        {
            return;
        }

        if (_keyboard && e.Key == Key.Up)
        {
            e.Handled = true;
            Increment();
        }
        else if (_keyboard && e.Key == Key.Down)
        {
            e.Handled = true;
            Decrement();
        }
        else if (e.Key == Key.Enter)
        {
            _hasInvalidInput = false;
            SyncTextFromValue();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Attempts to parse <paramref name="raw"/> via <see cref="Parse"/> or invariant numeric parsing.
    /// </summary>
    /// <param name="raw">
    /// Trimmed user text.
    /// </param>
    /// <param name="result">
    /// Parsed decimal value when successful.
    /// </param>
    /// <returns>
    /// <c>true</c> if parsing succeeded; otherwise <c>false</c>.
    /// </returns>
    private bool TryParseRawText(string raw, out decimal? result)
    {
        if (_parse is not null)
        {
            try
            {
                result = _parse(raw);
                return result.HasValue || string.IsNullOrWhiteSpace(raw);
            }
            catch
            {
                result = null;
                return false;
            }
        }

        if (
            decimal.TryParse(
                raw,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal parsed
            )
        )
        {
            result = parsed;
            return true;
        }

        result = null;
        return false;
    }

    /// <summary>
    /// Computes the next stepped value for direction <c>+1</c> or <c>-1</c>, initializing cleanly from <c>0</c> or bounds when unset.
    /// </summary>
    /// <param name="direction">
    /// <c>+1</c> for increment or <c>-1</c> for decrement.
    /// </param>
    /// <returns>
    /// Clamped and precision-rounded candidate value.
    /// </returns>
    private decimal ComputeNextSteppedValue(int direction)
    {
        decimal baseline;
        if (_value.HasValue)
        {
            // Check decimal headroom before stepping to avoid OverflowException near MinValue/MaxValue or with huge Step.
            if (direction > 0)
            {
                baseline =
                    _value.Value > decimal.MaxValue - _step
                        ? decimal.MaxValue
                        : _value.Value + _step;
            }
            else
            {
                baseline =
                    _value.Value < decimal.MinValue + _step
                        ? decimal.MinValue
                        : _value.Value - _step;
            }
        }
        else if (direction > 0)
        {
            baseline = _min ?? 0m;
        }
        else
        {
            baseline = _max ?? 0m;
        }

        return NormalizeValue(baseline) ?? 0m;
    }

    /// <summary>
    /// Checks whether <paramref name="candidate"/> satisfies <see cref="Min"/>, <see cref="Max"/>, and <see cref="Validator"/>.
    /// </summary>
    /// <param name="candidate">
    /// Candidate value.
    /// </param>
    /// <returns>
    /// <c>true</c> if accepted; otherwise <c>false</c>.
    /// </returns>
    private bool CanAccept(decimal candidate)
    {
        if (_min.HasValue && candidate < _min.Value)
        {
            return false;
        }

        if (_max.HasValue && candidate > _max.Value)
        {
            return false;
        }

        return _validator is null || _validator(candidate);
    }

    /// <summary>
    /// Clamps <paramref name="raw"/> to <see cref="Min"/>/<see cref="Max"/> and applies <see cref="Precision"/> rounding.
    /// </summary>
    /// <param name="raw">
    /// Raw nullable decimal value.
    /// </param>
    /// <returns>
    /// Normalized nullable decimal value.
    /// </returns>
    private decimal? NormalizeValue(decimal? raw)
    {
        if (!raw.HasValue)
        {
            return null;
        }

        decimal v = raw.Value;

        if (!_precision.HasValue)
        {
            if (_min.HasValue && v < _min.Value)
            {
                v = _min.Value;
            }

            if (_max.HasValue && v > _max.Value)
            {
                v = _max.Value;
            }

            return v;
        }

        int precision = _precision.Value;
        decimal? alignedMin = _min.HasValue ? RoundUpToPrecision(_min.Value, precision) : null;
        decimal? alignedMax = _max.HasValue ? RoundDownToPrecision(_max.Value, precision) : null;

        // If no value at the requested precision exists inside [Min, Max], fall back to strict [Min, Max] clamping.
        if (
            (_min.HasValue && !alignedMin.HasValue)
            || (_max.HasValue && !alignedMax.HasValue)
            || (alignedMin.HasValue && alignedMax.HasValue && alignedMin.Value > alignedMax.Value)
        )
        {
            if (_min.HasValue && v < _min.Value)
            {
                v = _min.Value;
            }

            if (_max.HasValue && v > _max.Value)
            {
                v = _max.Value;
            }

            return v;
        }

        v = Math.Round(v, precision, MidpointRounding.AwayFromZero);

        if (alignedMin.HasValue && v < alignedMin.Value)
        {
            v = alignedMin.Value;
        }

        if (alignedMax.HasValue && v > alignedMax.Value)
        {
            v = alignedMax.Value;
        }

        return v;
    }

    /// <summary>
    /// Computes <c>10^precision</c> as a <see cref="decimal"/> for precision values in <c>0..12</c>.
    /// </summary>
    /// <param name="precision">
    /// Decimal digit count in <c>0..12</c>.
    /// </param>
    /// <returns>
    /// Power of ten scaling factor.
    /// </returns>
    private static decimal Pow10(int precision)
    {
        decimal factor = 1m;
        for (int i = 0; i < precision; i++)
        {
            factor *= 10m;
        }

        return factor;
    }

    /// <summary>
    /// Returns the smallest <see cref="decimal"/> representable at <paramref name="precision"/> decimal places that is greater than or equal to <paramref name="value"/>.
    /// </summary>
    /// <param name="value">
    /// Lower bound value.
    /// </param>
    /// <param name="precision">
    /// Decimal digit count in <c>0..12</c>.
    /// </param>
    /// <returns>
    /// Rounded-up bound, or <c>null</c> if rounding up would overflow <see cref="decimal.MaxValue"/>.
    /// </returns>
    private static decimal? RoundUpToPrecision(decimal value, int precision)
    {
        decimal intPart = Math.Truncate(value);
        decimal frac = value - intPart;
        if (frac == 0m)
        {
            return value;
        }

        decimal scale = Pow10(precision);
        decimal ceilFrac = Math.Ceiling(frac * scale) / scale;
        if (ceilFrac > 0m && intPart > decimal.MaxValue - ceilFrac)
        {
            return null;
        }

        return intPart + ceilFrac;
    }

    /// <summary>
    /// Returns the largest <see cref="decimal"/> representable at <paramref name="precision"/> decimal places that is less than or equal to <paramref name="value"/>.
    /// </summary>
    /// <param name="value">
    /// Upper bound value.
    /// </param>
    /// <param name="precision">
    /// Decimal digit count in <c>0..12</c>.
    /// </param>
    /// <returns>
    /// Rounded-down bound, or <c>null</c> if rounding down would underflow <see cref="decimal.MinValue"/>.
    /// </returns>
    private static decimal? RoundDownToPrecision(decimal value, int precision)
    {
        decimal intPart = Math.Truncate(value);
        decimal frac = value - intPart;
        if (frac == 0m)
        {
            return value;
        }

        decimal scale = Pow10(precision);
        decimal floorFrac = Math.Floor(frac * scale) / scale;
        if (floorFrac < 0m && intPart < decimal.MinValue - floorFrac)
        {
            return null;
        }

        return intPart + floorFrac;
    }

    /// <summary>
    /// Writes <see cref="GetFormattedText"/> into <see cref="_input"/> without triggering recursive parsing.
    /// </summary>
    private void SyncTextFromValue()
    {
        string formatted = GetFormattedText();
        if (string.Equals(_input.Text, formatted, StringComparison.Ordinal))
        {
            return;
        }

        _suppressTextSync = true;
        try
        {
            _input.Text = formatted;
        }
        finally
        {
            _suppressTextSync = false;
        }
    }

    /// <summary>
    /// Updates stepper button placement, enabled states, clear button visibility, and leading/trailing stack visibility.
    /// </summary>
    private void UpdateControlsState()
    {
        bool enabled = IsEffectivelyEnabled && !_isReadOnly;
        bool canDecrement =
            enabled && (!_value.HasValue || !_min.HasValue || _value.Value > _min.Value);
        bool canIncrement =
            enabled && (!_value.HasValue || !_max.HasValue || _value.Value < _max.Value);

        if (canDecrement && _validator is not null && _value.HasValue)
        {
            canDecrement = _validator(ComputeNextSteppedValue(-1));
        }

        if (canIncrement && _validator is not null && _value.HasValue)
        {
            canIncrement = _validator(ComputeNextSteppedValue(+1));
        }

        bool isBoth = _buttonPlacement == NaiveInputNumberButtonPlacement.Both;

        _leftMinusBtn.IsVisible = _showButton && isBoth;
        _leftMinusBtn.IsEnabled = canDecrement;

        _rightMinusBtn.IsVisible = _showButton && !isBoth;
        _rightMinusBtn.IsEnabled = canDecrement;

        _rightPlusBtn.IsVisible = _showButton;
        _rightPlusBtn.IsEnabled = canIncrement;

        _clearBtn.IsVisible =
            _isClearable && enabled && _value.HasValue && (IsMouseOver || _isFocused);

        _prefixHost.IsVisible = _prefixHost.Content is not null;
        _suffixHost.IsVisible = _suffixHost.Content is not null;

        _leadingStack.IsVisible = _leftMinusBtn.IsVisible || _prefixHost.IsVisible;
        _trailingStack.IsVisible =
            _clearBtn.IsVisible
            || _suffixHost.IsVisible
            || _rightMinusBtn.IsVisible
            || _rightPlusBtn.IsVisible;
    }

    /// <summary>
    /// Applies NaiveUI height, padding, and font metrics for <see cref="InputSize"/>.
    /// </summary>
    private void ApplySizeMetrics()
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Height = metrics.GetControlHeight(_inputSize);
        _input.FontSize = metrics.GetFontSize(_inputSize);
        Padding = new Thickness(10, 0, 8, 0);
    }
}
