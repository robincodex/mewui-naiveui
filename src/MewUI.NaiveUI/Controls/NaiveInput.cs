using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Input presentation modes supported by <see cref="NaiveInput"/> matching NaiveUI <c>n-input</c>.
/// </summary>
public enum NaiveInputType
{
    /// <summary>
    /// Standard single-line text field (<c>type="text"</c>).
    /// </summary>
    Text,

    /// <summary>
    /// Masked password field with optional visibility toggle (<c>type="password"</c>).
    /// </summary>
    Password,

    /// <summary>
    /// Multi-line text area (<c>type="textarea"</c>).
    /// </summary>
    Textarea,
}

/// <summary>
/// Interaction trigger for revealing masked characters in <see cref="NaiveInputType.Password"/> mode,
/// matching NaiveUI <c>show-password-on</c>.
/// </summary>
public enum NaivePasswordRevealMode
{
    /// <summary>
    /// No password visibility toggle icon is displayed.
    /// </summary>
    None,

    /// <summary>
    /// Clicking the eye icon toggles password visibility on and off (<c>show-password-on="click"</c>).
    /// </summary>
    Click,

    /// <summary>
    /// Holding down the pointer on the eye icon reveals the password until released (<c>show-password-on="mousedown"</c>).
    /// </summary>
    MouseDown,
}

/// <summary>
/// NaiveUI full-featured text input control matching web <c>n-input</c> with <c>Text</c>, <c>Password</c> (with
/// click or press-and-hold reveal eye toggle), <c>Textarea</c>, and <c>Pair</c> modes, <c>Prefix</c>/<c>Suffix</c>
/// slots, <c>Clearable</c>, VSync <c>Loading</c> spinner, <c>MaxLength</c> &amp; <c>ShowCount</c>, live
/// <c>AllowInput</c> validation, pill <c>Round</c>, sizes, validation status, read-only/disabled states, and
/// seamless joining inside <see cref="NaiveInputGroup"/>.
/// </summary>
/// <remarks>
/// Wraps chromeless built-in MewUI <see cref="TextBox"/>, <see cref="PasswordBox"/>, and
/// <see cref="MultiLineTextBox"/> controls (<see cref="NaiveStyleNames.InputBare"/>) inside a single unified
/// NaiveUI frame so focus rings, prefix/suffix slots, counters, and clear/password/loading adornments never clip
/// or paint double borders.
/// </remarks>
public class NaiveInput : UserControl
{
    /// <summary>
    /// Primary single-line <see cref="TextBox"/> used in <c>Text</c>, revealed <c>Password</c>, and <c>Pair</c> start modes.
    /// </summary>
    private readonly TextBox _textBox;

    /// <summary>
    /// Secondary single-line <see cref="TextBox"/> used for the end half in <see cref="IsPair"/> mode.
    /// </summary>
    private readonly TextBox _pairEndBox;

    /// <summary>
    /// Masked <see cref="PasswordBox"/> used when <see cref="InputType"/> is <see cref="NaiveInputType.Password"/>
    /// and characters are hidden.
    /// </summary>
    private readonly PasswordBox _passwordBox;

    /// <summary>
    /// Multi-line editor used when <see cref="InputType"/> is <see cref="NaiveInputType.Textarea"/>.
    /// </summary>
    private readonly MultiLineTextBox _textArea;

    /// <summary>
    /// Separator label rendered between start and end inputs in <see cref="IsPair"/> mode.
    /// </summary>
    private readonly TextBlock _pairSeparatorText;

    /// <summary>
    /// Host container for the optional leading <see cref="Prefix"/> slot.
    /// </summary>
    private readonly ContentControl _prefixHost;

    /// <summary>
    /// Host container switching between single-line, password, textarea, and pair editors.
    /// </summary>
    private readonly ContentControl _editorHost;

    /// <summary>
    /// Trailing horizontal stack holding clear button, password eye toggle, loading spinner, count label, and suffix.
    /// </summary>
    private readonly StackPanel _trailingStack;

    /// <summary>
    /// Trailing circular clear (<c>×</c>) trigger.
    /// </summary>
    private readonly NaiveInputIconTrigger _clearButton;

    /// <summary>
    /// Trailing password reveal eye toggle trigger.
    /// </summary>
    private readonly NaiveInputIconTrigger _passwordToggle;

    /// <summary>
    /// Trailing VSync-animated loading spinner icon.
    /// </summary>
    private readonly NaiveIcon _loadingIcon;

    /// <summary>
    /// Character count readout (<c>len / max</c> or <c>len</c>) shown when <see cref="ShowCount"/> is enabled.
    /// </summary>
    private readonly TextBlock _countText;

    /// <summary>
    /// Host container for the optional trailing <see cref="Suffix"/> slot.
    /// </summary>
    private readonly ContentControl _suffixHost;

    /// <summary>
    /// Optional built-in prefix icon created via <see cref="SetPrefix(NaiveIconKind)"/> so its muted color tracks theme switches.
    /// </summary>
    private NaiveIcon? _builtInPrefixIcon;

    /// <summary>
    /// Optional built-in suffix icon created via <see cref="SetSuffix(NaiveIconKind)"/> so its muted color tracks theme switches.
    /// </summary>
    private NaiveIcon? _builtInSuffixIcon;

    /// <summary>
    /// Bottom bar hosting the character counter inside <see cref="NaiveInputType.Textarea"/> mode.
    /// </summary>
    private readonly DockPanel _textareaFooter;

    /// <summary>
    /// Root layout dock composing prefix, editor, trailing adornments, and optional textarea footer.
    /// </summary>
    private readonly DockPanel _rootDock;

    /// <summary>
    /// Backing field for <see cref="InputType"/>.
    /// </summary>
    private NaiveInputType _inputType = NaiveInputType.Text;

    /// <summary>
    /// Backing field for <see cref="ShowPasswordOn"/>.
    /// </summary>
    private NaivePasswordRevealMode _showPasswordOn = NaivePasswordRevealMode.None;

    /// <summary>
    /// Backing field for <see cref="InputSize"/>.
    /// </summary>
    private NaiveSize _inputSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="IsRound"/>.
    /// </summary>
    private bool _isRound;

    /// <summary>
    /// Backing field for <see cref="IsClearable"/>.
    /// </summary>
    private bool _isClearable;

    /// <summary>
    /// Backing field for <see cref="IsLoading"/>.
    /// </summary>
    private bool _isLoading;

    /// <summary>
    /// Backing field for <see cref="IsReadOnly"/>.
    /// </summary>
    private bool _isReadOnly;

    /// <summary>
    /// Backing field for <see cref="IsPair"/>.
    /// </summary>
    private bool _isPair;

    /// <summary>
    /// Backing field for <see cref="ShowCount"/>.
    /// </summary>
    private bool _showCount;

    /// <summary>
    /// Backing field for <see cref="MaxLength"/>.
    /// </summary>
    private int? _maxLength;

    /// <summary>
    /// Backing field for <see cref="Rows"/>.
    /// </summary>
    private int _rows = 3;

    /// <summary>
    /// Tracks whether masked password characters are currently revealed.
    /// </summary>
    private bool _isPasswordVisible;

    /// <summary>
    /// Tracks whether any inner editor currently holds keyboard focus.
    /// </summary>
    private bool _isFocused;

    /// <summary>
    /// Re-entrancy guard while synchronizing text across inner editors or reverting rejected <see cref="AllowInput"/> edits.
    /// </summary>
    private bool _suppressSync;

    /// <summary>
    /// Last accepted primary string value (used to revert disallowed edits from <see cref="AllowInput"/> or <see cref="MaxLength"/>).
    /// </summary>
    private string _value = string.Empty;

    /// <summary>
    /// Last accepted secondary string value in <see cref="IsPair"/> mode.
    /// </summary>
    private string _pairEndValue = string.Empty;

    /// <summary>
    /// Selective corner mask assigned by <see cref="NaiveInputGroup"/>.
    /// </summary>
    private NaiveButton.ButtonCornerMask _groupCornerMask = NaiveButton.ButtonCornerMask.All;

    /// <summary>
    /// Backing field for <see cref="FormatCount"/>.
    /// </summary>
    private Func<int, int?, string>? _formatCount;

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes.
    /// </summary>
    public event Action<string>? ValueChanged;

    /// <summary>
    /// Occurs whenever either side of <see cref="PairValue"/> changes in <see cref="IsPair"/> mode.
    /// </summary>
    public event Action<(string Start, string End)>? PairValueChanged;

    /// <summary>
    /// Occurs when the user clicks the inline clear button.
    /// </summary>
    public event Action? Cleared;

    /// <summary>
    /// Occurs when the user presses Enter in a single-line input.
    /// </summary>
    public event Action<string>? Submitted;

    /// <summary>
    /// Occurs when an inner editor gains keyboard focus.
    /// </summary>
    public event Action? InputFocused;

    /// <summary>
    /// Occurs when an inner editor loses keyboard focus.
    /// </summary>
    public event Action? InputBlurred;

    /// <summary>
    /// Explicit custom placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Explicit custom pair-end placeholder override, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPairEndPlaceholder;

    /// <summary>
    /// Tracks whether this input is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveInput"/> class.
    /// </summary>
    /// <param name="placeholder">
    /// Optional initial placeholder prompt text, or <see langword="null"/> to follow <see cref="NaiveI18n.Current"/>.
    /// </param>
    public NaiveInput(string? placeholder = null)
    {
        _customPlaceholder = placeholder;
        string initialPlaceholder = Placeholder;
        string initialPairEnd = PairEndPlaceholder;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;

        _textBox = CreateBareTextBox(initialPlaceholder);
        _pairEndBox = CreateBareTextBox(initialPairEnd);
        _passwordBox = CreateBarePasswordBox(initialPlaceholder);
        _textArea = CreateBareTextArea(initialPlaceholder);

        WireEditorEvents();

        _pairSeparatorText = new TextBlock
        {
            Text = "–",
            FontSize = 14.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0),
        };

        _prefixHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        };

        _editorHost = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _clearButton = new NaiveInputIconTrigger(
            NaiveIconKind.Close,
            iconSize: 10.0,
            isCircularBadge: true
        )
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _clearButton.Clicked += Clear;

        _passwordToggle = new NaiveInputIconTrigger(
            NaiveIconKind.EyeOff,
            iconSize: 15.0,
            isCircularBadge: false
        )
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _passwordToggle.Clicked += HandlePasswordToggleClick;
        _passwordToggle.PressedChanged += HandlePasswordTogglePressedChanged;

        _loadingIcon = new NaiveIcon(NaiveIconKind.Loading, 14.0)
        {
            IsSpinning = true,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _countText = new TextBlock
        {
            FontSize = 12.0,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _suffixHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _trailingStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
        };
        _trailingStack.Add(_clearButton);
        _trailingStack.Add(_passwordToggle);
        _trailingStack.Add(_loadingIcon);
        _trailingStack.Add(_countText);
        _trailingStack.Add(_suffixHost);

        _textareaFooter = new DockPanel
        {
            LastChildFill = false,
            IsVisible = false,
            Margin = new Thickness(0, 4, 0, 0),
        };

        _rootDock = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_prefixHost, Dock.Left);
        DockPanel.SetDock(_trailingStack, Dock.Right);
        DockPanel.SetDock(_textareaFooter, Dock.Bottom);
        _rootDock.Add(_textareaFooter);
        _rootDock.Add(_prefixHost);
        _rootDock.Add(_trailingStack);
        _rootDock.Add(_editorHost);

        Content = _rootDock;

        ApplySizeMetrics();
        RebuildActiveEditor();
        ApplyThemeVisuals(Theme);
        UpdateAdornments();
    }

    /// <summary>
    /// Gets or sets the input presentation type (<c>Text</c>, <c>Password</c>, or <c>Textarea</c>).
    /// </summary>
    public NaiveInputType InputType
    {
        get => _inputType;
        set
        {
            if (_inputType == value)
            {
                return;
            }

            _inputType = value;
            if (value != NaiveInputType.Password)
            {
                _isPasswordVisible = false;
            }

            if (value == NaiveInputType.Textarea)
            {
                _isPair = false;
            }

            ApplySizeMetrics();
            RebuildActiveEditor();
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets how password visibility can be toggled in <see cref="NaiveInputType.Password"/> mode
    /// (matches NaiveUI <c>show-password-on</c>).
    /// </summary>
    public NaivePasswordRevealMode ShowPasswordOn
    {
        get => _showPasswordOn;
        set
        {
            if (_showPasswordOn == value)
            {
                return;
            }

            _showPasswordOn = value;
            if (value == NaivePasswordRevealMode.None && _isPasswordVisible)
            {
                _isPasswordVisible = false;
                RebuildActiveEditor();
            }

            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets the current string value.
    /// </summary>
    public string Value
    {
        get => _value;
        set
        {
            string normalized = value ?? string.Empty;
            if (_maxLength.HasValue && normalized.Length > _maxLength.Value)
            {
                normalized = normalized[.._maxLength.Value];
            }

            if (string.Equals(_value, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _value = normalized;
            SyncEditorsFromValue();
            UpdateAdornments();
            ValueChanged?.Invoke(_value);
        }
    }

    /// <summary>
    /// Gets or sets the start/end value pair when <see cref="IsPair"/> is <c>true</c>.
    /// </summary>
    public (string Start, string End) PairValue
    {
        get => (_value, _pairEndValue);
        set
        {
            string start = value.Start ?? string.Empty;
            string end = value.End ?? string.Empty;
            if (
                string.Equals(_value, start, StringComparison.Ordinal)
                && string.Equals(_pairEndValue, end, StringComparison.Ordinal)
            )
            {
                return;
            }

            _value = start;
            _pairEndValue = end;
            SyncEditorsFromValue();
            UpdateAdornments();
            PairValueChanged?.Invoke((_value, _pairEndValue));
        }
    }

    /// <summary>
    /// Gets or sets placeholder text shown when empty (defaults to <see cref="NaiveLocale.InputPlaceholder"/> or
    /// <see cref="NaiveLocale.InputPairStartPlaceholder"/> in pair mode from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get =>
            _customPlaceholder
            ?? (
                _isPair
                    ? NaiveI18n.Current.InputPairStartPlaceholder
                    : NaiveI18n.Current.InputPlaceholder
            );
        set
        {
            _customPlaceholder = value ?? string.Empty;
            SyncPlaceholders();
        }
    }

    /// <summary>
    /// Gets or sets the second input placeholder in <see cref="IsPair"/> mode
    /// (defaults to <see cref="NaiveLocale.InputPairEndPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string PairEndPlaceholder
    {
        get => _customPairEndPlaceholder ?? NaiveI18n.Current.InputPairEndPlaceholder;
        set
        {
            _customPairEndPlaceholder = value ?? string.Empty;
            _pairEndBox.Placeholder = _customPairEndPlaceholder;
        }
    }

    /// <summary>
    /// Gets or sets the separator text rendered between both halves in <see cref="IsPair"/> mode (defaults to <c>"–"</c>).
    /// </summary>
    public string PairSeparator
    {
        get => _pairSeparatorText.Text;
        set => _pairSeparatorText.Text = string.IsNullOrEmpty(value) ? "–" : value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether this input renders as a dual-half range pair (<c>pair</c>).
    /// </summary>
    public bool IsPair
    {
        get => _isPair;
        set
        {
            if (_isPair == value)
            {
                return;
            }

            _isPair = value;
            if (value)
            {
                _inputType = NaiveInputType.Text;
            }

            SyncPlaceholders();
            ApplySizeMetrics();
            RebuildActiveEditor();
            UpdateAdornments();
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
            if (_inputSize == value)
            {
                return;
            }

            _inputSize = value;
            ApplySizeMetrics();
            InvalidateMeasure();
            InvalidateVisual();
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
            if (_status == value)
            {
                return;
            }

            _status = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether single-line input corners use full pill rounding (matches NaiveUI <c>round</c>).
    /// </summary>
    public bool IsRound
    {
        get => _isRound;
        set
        {
            if (_isRound == value)
            {
                return;
            }

            _isRound = value;
            ApplySizeMetrics();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hovering or focusing a populated input reveals a trailing clear button.
    /// </summary>
    public bool IsClearable
    {
        get => _isClearable;
        set
        {
            _isClearable = value;
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the trailing VSync loading spinner is shown.
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether user edits are prevented while keeping text selectable.
    /// </summary>
    public bool IsReadOnly
    {
        get => _isReadOnly;
        set
        {
            _isReadOnly = value;
            _textBox.IsReadOnly = value;
            _pairEndBox.IsReadOnly = value;
            _textArea.IsReadOnly = value;
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets the optional maximum character length (matches NaiveUI <c>maxlength</c>).
    /// </summary>
    public int? MaxLength
    {
        get => _maxLength;
        set
        {
            _maxLength = value.HasValue ? Math.Max(0, value.Value) : null;
            if (_maxLength.HasValue && _value.Length > _maxLength.Value)
            {
                Value = _value[.._maxLength.Value];
            }

            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether a live character counter is displayed (matches NaiveUI <c>show-count</c>).
    /// </summary>
    public bool ShowCount
    {
        get => _showCount;
        set
        {
            if (_showCount == value)
            {
                return;
            }

            _showCount = value;
            RebuildActiveEditor();
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets the visible row count in <see cref="NaiveInputType.Textarea"/> mode (defaults to <c>3</c>).
    /// </summary>
    public int Rows
    {
        get => _rows;
        set
        {
            _rows = Math.Clamp(value, 1, 20);
            ApplySizeMetrics();
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Gets or sets an optional leading element inside the input frame (matches NaiveUI <c>#prefix</c> slot).
    /// </summary>
    public Element? Prefix
    {
        get => _prefixHost.Content;
        set
        {
            _prefixHost.Content = value;
            _prefixHost.IsVisible = value is not null && _inputType != NaiveInputType.Textarea;
        }
    }

    /// <summary>
    /// Gets or sets an optional trailing element inside the input frame (matches NaiveUI <c>#suffix</c> slot).
    /// </summary>
    public Element? Suffix
    {
        get => _suffixHost.Content;
        set
        {
            _suffixHost.Content = value;
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Gets or sets a live predicate validating candidate input strings (matches NaiveUI <c>allow-input</c>);
    /// returning <c>false</c> rejects the edit and restores the previous valid value.
    /// </summary>
    public Func<string, bool>? AllowInput { get; set; }

    /// <summary>
    /// Gets or sets an optional custom formatter for the character count display receiving <c>(currentLength, maxLength)</c>.
    /// </summary>
    public Func<int, int?, string>? FormatCount
    {
        get => _formatCount;
        set
        {
            _formatCount = value;
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Configures <see cref="InputType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Target input presentation mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetType(NaiveInputType type)
    {
        InputType = type;
        return this;
    }

    /// <summary>
    /// Configures <see cref="NaiveInputType.Password"/> mode and <see cref="ShowPasswordOn"/> fluently.
    /// </summary>
    /// <param name="revealMode">
    /// Password visibility toggle interaction mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput AsPassword(NaivePasswordRevealMode revealMode = NaivePasswordRevealMode.Click)
    {
        InputType = NaiveInputType.Password;
        ShowPasswordOn = revealMode;
        return this;
    }

    /// <summary>
    /// Configures <see cref="NaiveInputType.Textarea"/> mode and visible <see cref="Rows"/> fluently.
    /// </summary>
    /// <param name="rows">
    /// Number of visible text rows.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput AsTextarea(int rows = 3)
    {
        Rows = rows;
        InputType = NaiveInputType.Textarea;
        return this;
    }

    /// <summary>
    /// Configures dual-input <see cref="IsPair"/> mode fluently.
    /// </summary>
    /// <param name="separator">
    /// Separator text rendered between both inputs.
    /// </param>
    /// <param name="startPlaceholder">
    /// Start half placeholder.
    /// </param>
    /// <param name="endPlaceholder">
    /// End half placeholder.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput AsPair(
        string separator = "–",
        string? startPlaceholder = null,
        string? endPlaceholder = null
    )
    {
        PairSeparator = separator;
        if (startPlaceholder is not null)
        {
            Placeholder = startPlaceholder;
        }

        if (endPlaceholder is not null)
        {
            PairEndPlaceholder = endPlaceholder;
        }

        IsPair = true;
        SyncPlaceholders();
        return this;
    }

    /// <summary>
    /// Configures <see cref="Value"/> fluently.
    /// </summary>
    /// <param name="value">
    /// Initial text value.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetValue(string value)
    {
        Value = value;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Placeholder text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetSize(NaiveSize size)
    {
        InputSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Desired validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRound"/> pill rounding fluently.
    /// </summary>
    /// <param name="round">
    /// Whether to use pill corners.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput Round(bool round = true)
    {
        IsRound = round;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClearable"/> fluently.
    /// </summary>
    /// <param name="clearable">
    /// Whether to display the trailing clear button.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput Clearable(bool clearable = true)
    {
        IsClearable = clearable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsLoading"/> fluently.
    /// </summary>
    /// <param name="loading">
    /// Whether to display the trailing loading spinner.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput Loading(bool loading = true)
    {
        IsLoading = loading;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsReadOnly"/> fluently.
    /// </summary>
    /// <param name="readOnly">
    /// Whether edits are blocked.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput ReadOnly(bool readOnly = true)
    {
        IsReadOnly = readOnly;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable input interaction; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        _textBox.IsEnabled = !disabled;
        _pairEndBox.IsEnabled = !disabled;
        _passwordBox.IsEnabled = !disabled;
        _textArea.IsEnabled = !disabled;
        UpdateAdornments();
        InvalidateVisual();
        return this;
    }

    /// <summary>
    /// Configures <see cref="MaxLength"/> fluently.
    /// </summary>
    /// <param name="maxLength">
    /// Maximum allowed character count, or <c>null</c> for unlimited.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetMaxLength(int? maxLength)
    {
        MaxLength = maxLength;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowCount"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to show the live character counter.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput ShowCounter(bool show = true)
    {
        ShowCount = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="AllowInput"/> live validation predicate fluently.
    /// </summary>
    /// <param name="predicate">
    /// Predicate returning <c>true</c> for permitted text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetAllowInput(Func<string, bool>? predicate)
    {
        AllowInput = predicate;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> with a custom <see cref="Element"/> fluently.
    /// </summary>
    /// <param name="element">
    /// Prefix element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetPrefix(Element? element)
    {
        _builtInPrefixIcon = null;
        Prefix = element;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> with a muted text label fluently.
    /// </summary>
    /// <param name="text">
    /// Prefix text (e.g. <c>"$"</c> or <c>"https://"</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetPrefix(string text)
    {
        _builtInPrefixIcon = null;
        Prefix = new NaiveText(text).SetDepth(NaiveTypographyDepth.Depth3);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> with a built-in <see cref="NaiveIcon"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Prefix icon kind.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetPrefix(NaiveIconKind icon)
    {
        _builtInPrefixIcon = new NaiveIcon(icon, 15.0)
        {
            ColorOverride = NaiveTheme.ResolvePalette(Theme).Text3,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Prefix = _builtInPrefixIcon;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> with a custom <see cref="Element"/> fluently.
    /// </summary>
    /// <param name="element">
    /// Suffix element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetSuffix(Element? element)
    {
        _builtInSuffixIcon = null;
        Suffix = element;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> with a muted text label fluently.
    /// </summary>
    /// <param name="text">
    /// Suffix text (e.g. <c>".com"</c> or <c>"USD"</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetSuffix(string text)
    {
        _builtInSuffixIcon = null;
        Suffix = new NaiveText(text).SetDepth(NaiveTypographyDepth.Depth3);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> with a built-in <see cref="NaiveIcon"/> fluently.
    /// </summary>
    /// <param name="icon">
    /// Suffix icon kind.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInput"/> instance.
    /// </returns>
    public NaiveInput SetSuffix(NaiveIconKind icon)
    {
        _builtInSuffixIcon = new NaiveIcon(icon, 15.0)
        {
            ColorOverride = NaiveTheme.ResolvePalette(Theme).Text3,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Suffix = _builtInSuffixIcon;
        return this;
    }

    /// <summary>
    /// Clears the current value (and both halves in <see cref="IsPair"/> mode) and raises <see cref="Cleared"/>.
    /// </summary>
    public void Clear()
    {
        if (!IsEffectivelyEnabled || _isReadOnly)
        {
            return;
        }

        bool hadAny = !string.IsNullOrEmpty(_value) || !string.IsNullOrEmpty(_pairEndValue);
        _value = string.Empty;
        _pairEndValue = string.Empty;
        SyncEditorsFromValue();
        UpdateAdornments();

        if (hadAny)
        {
            if (_isPair)
            {
                PairValueChanged?.Invoke((string.Empty, string.Empty));
            }
            else
            {
                ValueChanged?.Invoke(string.Empty);
            }
        }

        Cleared?.Invoke();
    }

    /// <summary>
    /// Moves keyboard focus to the currently active inner editor.
    /// </summary>
    public void FocusInput()
    {
        if (_inputType == NaiveInputType.Textarea)
        {
            _textArea.Focus();
        }
        else if (_inputType == NaiveInputType.Password && !_isPasswordVisible)
        {
            _passwordBox.Focus();
        }
        else
        {
            _textBox.Focus();
        }
    }

    /// <summary>
    /// Gets whether an inner input editor currently holds keyboard focus.
    /// </summary>
    internal bool IsInputFocused => _isFocused;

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
    /// Measures single-line inputs to NaiveUI's calibrated control height and textareas to <see cref="Rows"/> lines.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired input dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        Size contentSize = base.MeasureContent(availableSize);
        if (_inputType == NaiveInputType.Textarea)
        {
            double fontSize = NaiveTheme.Metrics.GetFontSize(_inputSize);
            double minTextAreaH = Math.Ceiling(fontSize * 1.5) * _rows + (_showCount ? 34.0 : 16.0);
            return new Size(contentSize.Width, Math.Max(minTextAreaH, contentSize.Height));
        }

        double h = NaiveTheme.Metrics.GetControlHeight(_inputSize);
        return new Size(contentSize.Width, h);
    }

    /// <summary>
    /// Renders the unified NaiveUI input background, hover/focus/status border, and translucent focus ring.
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

        double radius =
            _isRound && _inputType != NaiveInputType.Textarea
                ? rect.Height * 0.5
                : metrics.BorderRadius;

        Color accent = ResolveAccentColor(palette);
        Color bg = enabled ? palette.InputBackground : palette.InputDisabledBackground;
        Color border =
            !enabled ? palette.Divider
            : _isFocused ? accent
            : IsMouseOver ? ResolveHoverColor(palette)
            : _status is NaiveStatus.Warning or NaiveStatus.Error ? accent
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
    /// Updates hover border and clear button visibility when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        UpdateAdornments();
        InvalidateVisual();
    }

    /// <summary>
    /// Updates resting border and clear button visibility when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        UpdateAdornments();
        InvalidateVisual();
    }

    /// <summary>
    /// Focuses the inner editor when clicking empty padded regions inside the input frame.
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
    /// Updates palette-driven adornment colors on runtime theme changes.
    /// </summary>
    /// <param name="oldTheme">
    /// Previous theme.
    /// </param>
    /// <param name="newTheme">
    /// Active theme.
    /// </param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        ApplyThemeVisuals(newTheme);
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so default placeholders update live.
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

            SyncPlaceholders();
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
    /// Updates inner editor placeholders whenever the global locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => SyncPlaceholders();

    /// <summary>
    /// Synchronizes resolved start and end placeholders onto all underlying editor instances.
    /// </summary>
    private void SyncPlaceholders()
    {
        string ph = Placeholder;
        _textBox.Placeholder = ph;
        _passwordBox.Placeholder = ph;
        _textArea.Placeholder = ph;
        _pairEndBox.Placeholder = PairEndPlaceholder;
    }

    /// <summary>
    /// Creates a chromeless single-line <see cref="TextBox"/> configured with <see cref="NaiveStyleNames.InputBare"/>.
    /// </summary>
    /// <param name="placeholder">
    /// Initial placeholder text.
    /// </param>
    /// <returns>
    /// Configured <see cref="TextBox"/>.
    /// </returns>
    private static TextBox CreateBareTextBox(string placeholder) =>
        new()
        {
            StyleName = NaiveStyleNames.InputBare,
            Placeholder = placeholder ?? string.Empty,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };

    /// <summary>
    /// Creates a chromeless <see cref="PasswordBox"/> configured with <see cref="NaiveStyleNames.InputBare"/>.
    /// </summary>
    /// <param name="placeholder">
    /// Initial placeholder text.
    /// </param>
    /// <returns>
    /// Configured <see cref="PasswordBox"/>.
    /// </returns>
    private static PasswordBox CreateBarePasswordBox(string placeholder) =>
        new()
        {
            StyleName = NaiveStyleNames.InputBare,
            Placeholder = placeholder ?? string.Empty,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };

    /// <summary>
    /// Creates a chromeless <see cref="MultiLineTextBox"/> configured with <see cref="NaiveStyleNames.InputBare"/>.
    /// </summary>
    /// <param name="placeholder">
    /// Initial placeholder text.
    /// </param>
    /// <returns>
    /// Configured <see cref="MultiLineTextBox"/>.
    /// </returns>
    private static MultiLineTextBox CreateBareTextArea(string placeholder) =>
        new()
        {
            StyleName = NaiveStyleNames.InputBare,
            Placeholder = placeholder ?? string.Empty,
            Background = Color.Transparent,
            BorderBrush = Color.Transparent,
            BorderThickness = 0.0,
            MinHeight = 0.0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };

    /// <summary>
    /// Wires text, focus, and keyboard submit events across all inner editor controls.
    /// </summary>
    private void WireEditorEvents()
    {
        _textBox.TextChanged += text => HandlePrimaryTextChanged(text ?? string.Empty);
        _passwordBox.PasswordChanged += () =>
            HandlePrimaryTextChanged(_passwordBox.Password ?? string.Empty);
        _textArea.TextChanged += text => HandlePrimaryTextChanged(text ?? string.Empty);
        _pairEndBox.TextChanged += text => HandlePairEndTextChanged(text ?? string.Empty);

        _textBox.GotFocus += HandleEditorGotFocus;
        _pairEndBox.GotFocus += HandleEditorGotFocus;
        _passwordBox.GotFocus += HandleEditorGotFocus;
        _textArea.GotFocus += HandleEditorGotFocus;

        _textBox.LostFocus += HandleEditorLostFocus;
        _pairEndBox.LostFocus += HandleEditorLostFocus;
        _passwordBox.LostFocus += HandleEditorLostFocus;
        _textArea.LostFocus += HandleEditorLostFocus;

        _textBox.KeyDown += HandleSingleLineKeyDown;
        _pairEndBox.KeyDown += HandleSingleLineKeyDown;
        _passwordBox.KeyDown += HandleSingleLineKeyDown;
    }

    /// <summary>
    /// Validates and commits changes to the primary text value, reverting disallowed edits cleanly.
    /// </summary>
    /// <param name="candidate">
    /// Newly typed candidate text.
    /// </param>
    private void HandlePrimaryTextChanged(string candidate)
    {
        if (_suppressSync)
        {
            return;
        }

        if (_isReadOnly)
        {
            SyncEditorsFromValue();
            return;
        }

        if (_maxLength.HasValue && candidate.Length > _maxLength.Value)
        {
            SyncEditorsFromValue();
            return;
        }

        if (AllowInput is not null && !AllowInput(candidate))
        {
            SyncEditorsFromValue();
            return;
        }

        _value = candidate;
        UpdateAdornments();
        if (_isPair)
        {
            PairValueChanged?.Invoke((_value, _pairEndValue));
        }
        else
        {
            ValueChanged?.Invoke(_value);
        }
    }

    /// <summary>
    /// Validates and commits changes to the second half in <see cref="IsPair"/> mode.
    /// </summary>
    /// <param name="candidate">
    /// Newly typed end-half text.
    /// </param>
    private void HandlePairEndTextChanged(string candidate)
    {
        if (_suppressSync)
        {
            return;
        }

        if (
            _isReadOnly
            || (_maxLength.HasValue && candidate.Length > _maxLength.Value)
            || (AllowInput is not null && !AllowInput(candidate))
        )
        {
            SyncEditorsFromValue();
            return;
        }

        _pairEndValue = candidate;
        UpdateAdornments();
        PairValueChanged?.Invoke((_value, _pairEndValue));
    }

    /// <summary>
    /// Raises <see cref="Submitted"/> when Enter is pressed inside a single-line editor.
    /// </summary>
    /// <param name="e">
    /// Key event arguments.
    /// </param>
    private void HandleSingleLineKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Submitted?.Invoke(_value);
        }
    }

    /// <summary>
    /// Updates focus border ring and raises <see cref="InputFocused"/>.
    /// </summary>
    private void HandleEditorGotFocus()
    {
        if (!_isFocused)
        {
            _isFocused = true;
            UpdateAdornments();
            InvalidateVisual();
            InputFocused?.Invoke();
        }
    }

    /// <summary>
    /// Updates focus border ring and raises <see cref="InputBlurred"/> once no inner editor retains focus.
    /// </summary>
    private void HandleEditorLostFocus()
    {
        if (
            !_textBox.IsFocused
            && !_pairEndBox.IsFocused
            && !_passwordBox.IsFocused
            && !_textArea.IsFocused
        )
        {
            _isFocused = false;
            UpdateAdornments();
            InvalidateVisual();
            InputBlurred?.Invoke();
        }
    }

    /// <summary>
    /// Toggles password visibility when <see cref="ShowPasswordOn"/> is <see cref="NaivePasswordRevealMode.Click"/>.
    /// </summary>
    private void HandlePasswordToggleClick()
    {
        if (
            _inputType != NaiveInputType.Password
            || _showPasswordOn != NaivePasswordRevealMode.Click
            || !IsEffectivelyEnabled
        )
        {
            return;
        }

        _isPasswordVisible = !_isPasswordVisible;
        RebuildActiveEditor();
        UpdateAdornments();
        FocusInput();
    }

    /// <summary>
    /// Reveals password characters while the eye icon is held down in <see cref="NaivePasswordRevealMode.MouseDown"/> mode.
    /// </summary>
    /// <param name="pressed">
    /// Whether the pointer is currently pressed on the eye icon.
    /// </param>
    private void HandlePasswordTogglePressedChanged(bool pressed)
    {
        if (
            _inputType != NaiveInputType.Password
            || _showPasswordOn != NaivePasswordRevealMode.MouseDown
            || !IsEffectivelyEnabled
        )
        {
            return;
        }

        if (_isPasswordVisible != pressed)
        {
            _isPasswordVisible = pressed;
            RebuildActiveEditor();
            UpdateAdornments();
        }
    }

    /// <summary>
    /// Mounts the active inner editor (<see cref="TextBox"/>, <see cref="PasswordBox"/>,
    /// <see cref="MultiLineTextBox"/>, or dual pair panel) and positions the character counter.
    /// </summary>
    private void RebuildActiveEditor()
    {
        SyncEditorsFromValue();

        bool isTextarea = _inputType == NaiveInputType.Textarea;
        _prefixHost.IsVisible = _prefixHost.Content is not null && !isTextarea;
        _trailingStack.VerticalAlignment = isTextarea
            ? VerticalAlignment.Top
            : VerticalAlignment.Center;
        _editorHost.VerticalAlignment = isTextarea
            ? VerticalAlignment.Stretch
            : VerticalAlignment.Center;

        // Move _countText between trailing single-line stack and bottom-right textarea footer cleanly.
        _trailingStack.Remove(_countText);
        _textareaFooter.Clear();
        if (isTextarea)
        {
            _textareaFooter.IsVisible = _showCount;
            if (_showCount)
            {
                DockPanel.SetDock(_countText, Dock.Right);
                _textareaFooter.Add(_countText);
            }
        }
        else
        {
            _textareaFooter.IsVisible = false;
            // Insert count text right before _suffixHost inside _trailingStack.
            _trailingStack.Remove(_suffixHost);
            _trailingStack.Add(_countText);
            _trailingStack.Add(_suffixHost);
        }

        if (isTextarea)
        {
            _editorHost.Content = _textArea;
        }
        else if (_isPair)
        {
            _editorHost.Content = new NaiveInputPairLayout(
                _textBox,
                _pairSeparatorText,
                _pairEndBox
            );
        }
        else if (_inputType == NaiveInputType.Password && !_isPasswordVisible)
        {
            _editorHost.Content = _passwordBox;
        }
        else
        {
            _editorHost.Content = _textBox;
        }

        InvalidateMeasure();
    }

    /// <summary>
    /// Synchronizes all inner editor text properties from <see cref="_value"/> and <see cref="_pairEndValue"/>.
    /// </summary>
    private void SyncEditorsFromValue()
    {
        _suppressSync = true;
        try
        {
            if (!string.Equals(_textBox.Text, _value, StringComparison.Ordinal))
            {
                _textBox.Text = _value;
            }

            if (!string.Equals(_passwordBox.Password, _value, StringComparison.Ordinal))
            {
                _passwordBox.Password = _value;
            }

            if (!string.Equals(_textArea.Text, _value, StringComparison.Ordinal))
            {
                _textArea.Text = _value;
            }

            if (!string.Equals(_pairEndBox.Text, _pairEndValue, StringComparison.Ordinal))
            {
                _pairEndBox.Text = _pairEndValue;
            }
        }
        finally
        {
            _suppressSync = false;
        }
    }

    /// <summary>
    /// Refreshes clear button, password eye toggle, loading spinner, character counter, and suffix visibility.
    /// </summary>
    private void UpdateAdornments()
    {
        bool enabled = IsEffectivelyEnabled;
        bool hasContent =
            !string.IsNullOrEmpty(_value) || (_isPair && !string.IsNullOrEmpty(_pairEndValue));

        _clearButton.IsVisible =
            _isClearable && !_isReadOnly && enabled && hasContent && (IsMouseOver || _isFocused);

        bool showEye =
            _inputType == NaiveInputType.Password
            && _showPasswordOn != NaivePasswordRevealMode.None
            && enabled;
        _passwordToggle.IsVisible = showEye;
        _passwordToggle.SetIcon(_isPasswordVisible ? NaiveIconKind.Eye : NaiveIconKind.EyeOff);

        _loadingIcon.IsVisible = _isLoading;

        bool showCountNow = _showCount && !_isPair;
        _countText.IsVisible = showCountNow;
        if (showCountNow)
        {
            _countText.Text = _formatCount is not null
                ? _formatCount(_value.Length, _maxLength)
                : (
                    _maxLength.HasValue
                        ? $"{_value.Length} / {_maxLength.Value}"
                        : _value.Length.ToString(CultureInfo.InvariantCulture)
                );
        }

        _suffixHost.IsVisible =
            _suffixHost.Content is not null && _inputType != NaiveInputType.Textarea;

        bool anyTrailing =
            _clearButton.IsVisible
            || _passwordToggle.IsVisible
            || _loadingIcon.IsVisible
            || (_countText.IsVisible && _inputType != NaiveInputType.Textarea)
            || _suffixHost.IsVisible;
        _trailingStack.IsVisible = anyTrailing;
    }

    /// <summary>
    /// Applies NaiveUI padding and typography metrics for <see cref="InputSize"/>, <see cref="IsRound"/>, and <see cref="InputType"/>.
    /// </summary>
    private void ApplySizeMetrics()
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        double fontSize = metrics.GetFontSize(_inputSize);

        _textBox.FontSize = fontSize;
        _pairEndBox.FontSize = fontSize;
        _passwordBox.FontSize = fontSize;
        _textArea.FontSize = fontSize;
        _pairSeparatorText.FontSize = fontSize;

        if (_inputType == NaiveInputType.Textarea)
        {
            Padding = new Thickness(12, 8, 12, 8);
            Height = double.NaN;
        }
        else
        {
            double padX = _isRound ? Math.Round(metrics.GetControlHeight(_inputSize) * 0.45) : 12.0;
            Padding = new Thickness(padX, 0, Math.Max(10.0, padX - 2.0), 0);
            Height = metrics.GetControlHeight(_inputSize);
        }
    }

    /// <summary>
    /// Refreshes muted text and icon colors from the active NaiveUI palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _countText.Foreground = palette.Text3;
        _pairSeparatorText.Foreground = palette.Text3;
        _loadingIcon.ColorOverride = palette.Primary;
        if (_builtInPrefixIcon is not null)
        {
            _builtInPrefixIcon.ColorOverride = palette.Text3;
        }

        if (_builtInSuffixIcon is not null)
        {
            _builtInSuffixIcon.ColorOverride = palette.Text3;
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Resolves the active accent border color for focus rings and validation states.
    /// </summary>
    /// <param name="palette">
    /// Active palette.
    /// </param>
    /// <returns>
    /// Accent border color.
    /// </returns>
    private Color ResolveAccentColor(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.Primary,
        };

    /// <summary>
    /// Resolves the pointer hover border color for the active validation status.
    /// </summary>
    /// <param name="palette">
    /// Active palette.
    /// </param>
    /// <returns>
    /// Hover border color.
    /// </returns>
    private Color ResolveHoverColor(NaivePalette palette) =>
        _status switch
        {
            NaiveStatus.Warning => palette.Warning,
            NaiveStatus.Error => palette.Error,
            NaiveStatus.Success => palette.Success,
            _ => palette.PrimaryHover,
        };
}

/// <summary>
/// Subtle tinted text addon label designed to join seamlessly inside <see cref="NaiveInputGroup"/>
/// (matching NaiveUI <c>n-input-group-label</c>).
/// </summary>
public class NaiveInputGroupLabel : UserControl
{
    /// <summary>
    /// Inner label text block.
    /// </summary>
    private readonly TextBlock _label;

    /// <summary>
    /// Backing field for <see cref="LabelSize"/>.
    /// </summary>
    private NaiveSize _size = NaiveSize.Medium;

    /// <summary>
    /// Selective corner mask assigned by <see cref="NaiveInputGroup"/>.
    /// </summary>
    private NaiveButton.ButtonCornerMask _groupCornerMask = NaiveButton.ButtonCornerMask.All;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveInputGroupLabel"/> class.
    /// </summary>
    /// <param name="text">
    /// Addon text caption (for example <c>"https://"</c> or <c>".com"</c>).
    /// </param>
    public NaiveInputGroupLabel(string text = "")
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        Padding = new Thickness(12, 0, 12, 0);

        _label = new TextBlock
        {
            Text = text ?? string.Empty,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        Content = _label;

        ApplySizeMetrics();
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Gets or sets the addon label text.
    /// </summary>
    public string Text
    {
        get => _label.Text;
        set => _label.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the NaiveUI height tier matching adjacent inputs.
    /// </summary>
    public NaiveSize LabelSize
    {
        get => _size;
        set
        {
            if (_size != value)
            {
                _size = value;
                ApplySizeMetrics();
            }
        }
    }

    /// <summary>
    /// Configures <see cref="LabelSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputGroupLabel"/> instance.
    /// </returns>
    public NaiveInputGroupLabel SetSize(NaiveSize size)
    {
        LabelSize = size;
        return this;
    }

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
    /// Renders the opaque NaiveUI group-label background and 1px hairline border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Rect rect = GetSnappedBorderBounds(Bounds);
        double radius = NaiveTheme.Metrics.BorderRadius;

        Color bg = palette.IsDark ? Color.FromHex("#26262A") : Color.FromHex("#FAFAFC");
        NaiveInputShapeHelper.Fill(context, rect, radius, bg, _groupCornerMask);
        NaiveInputShapeHelper.DrawOutline(
            context,
            rect,
            radius,
            new Pen(palette.Border, NaiveTheme.Metrics.BorderThickness),
            _groupCornerMask
        );
    }

    /// <summary>
    /// Updates foreground typography color when theme changes.
    /// </summary>
    /// <param name="oldTheme">
    /// Previous theme.
    /// </param>
    /// <param name="newTheme">
    /// Active theme.
    /// </param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        ApplyThemeVisuals(newTheme);
    }

    /// <summary>
    /// Applies height and font size matching <see cref="LabelSize"/>.
    /// </summary>
    private void ApplySizeMetrics()
    {
        NaiveThemeMetrics metrics = NaiveTheme.Metrics;
        Height = metrics.GetControlHeight(_size);
        _label.FontSize = metrics.GetFontSize(_size);
    }

    /// <summary>
    /// Applies foreground color from the active NaiveUI palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _label.Foreground = palette.Text2;
        InvalidateVisual();
    }
}

/// <summary>
/// Joins adjacent <see cref="NaiveInput"/>, <see cref="NaiveInputNumber"/>, <see cref="NaiveSelect"/>,
/// <see cref="NaiveInputGroupLabel"/>, and <see cref="NaiveButton"/> controls horizontally with collapsed
/// 1px inner borders, outer-only corner rounding, and Z-elevation rendering for hovered, focused, or
/// validation-flagged members, matching NaiveUI <c>n-input-group</c>.
/// </summary>
public class NaiveInputGroup : UserControl
{
    /// <summary>
    /// Internal horizontal layout container with zero spacing and Z-elevation ordering across overlapping borders.
    /// </summary>
    private readonly NaiveGroupElevationStackPanel _stack;

    /// <summary>
    /// Ordered list of child controls owned by this input group.
    /// </summary>
    private readonly List<FrameworkElement> _children = [];

    /// <summary>
    /// Optional uniform size propagated across supported group members.
    /// </summary>
    private NaiveSize? _size;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveInputGroup"/> class.
    /// </summary>
    public NaiveInputGroup()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;

        _stack = new NaiveGroupElevationStackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 0.0,
        };
        Content = _stack;
    }

    /// <summary>
    /// Gets or sets an optional <see cref="NaiveSize"/> propagated to all supported child controls.
    /// </summary>
    public NaiveSize? GroupSize
    {
        get => _size;
        set
        {
            if (_size != value)
            {
                _size = value;
                SyncChildren();
            }
        }
    }

    /// <summary>
    /// Configures uniform <see cref="GroupSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Desired NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputGroup"/> instance.
    /// </returns>
    public NaiveInputGroup Size(NaiveSize size)
    {
        GroupSize = size;
        return this;
    }

    /// <summary>
    /// Appends a child control to the group and recalculates joined corner masks and 1px border overlap.
    /// </summary>
    /// <param name="element">
    /// Child control to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputGroup"/> instance.
    /// </returns>
    public NaiveInputGroup Add(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        _children.Add(element);
        _stack.Add(element);
        SyncChildren();
        return this;
    }

    /// <summary>
    /// Appends multiple child controls fluently.
    /// </summary>
    /// <param name="elements">
    /// Ordered sequence of controls.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveInputGroup"/> instance.
    /// </returns>
    public NaiveInputGroup AddRange(IEnumerable<FrameworkElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        foreach (FrameworkElement el in elements)
        {
            ArgumentNullException.ThrowIfNull(el);
            _children.Add(el);
            _stack.Add(el);
        }

        SyncChildren();
        return this;
    }

    /// <summary>
    /// Synchronizes corner masks, -1px overlap margins, and optional uniform size across all members.
    /// </summary>
    private void SyncChildren()
    {
        int count = _children.Count;
        for (int i = 0; i < count; i++)
        {
            FrameworkElement el = _children[i];
            if (_size.HasValue)
            {
                ApplySizeToMember(el, _size.Value);
            }

            NaiveButton.ButtonCornerMask mask =
                count == 1 ? NaiveButton.ButtonCornerMask.All
                : i == 0 ? NaiveButton.ButtonCornerMask.Left
                : i == count - 1 ? NaiveButton.ButtonCornerMask.Right
                : NaiveButton.ButtonCornerMask.None;

            ApplyCornerMaskToMember(el, mask);
            el.Margin = i == 0 ? new Thickness(0) : new Thickness(-1, 0, 0, 0);
        }
    }

    /// <summary>
    /// Applies uniform <paramref name="size"/> to known NaiveUI input-group member types.
    /// </summary>
    /// <param name="member">
    /// Group child control.
    /// </param>
    /// <param name="size">
    /// Target size tier.
    /// </param>
    private static void ApplySizeToMember(FrameworkElement member, NaiveSize size)
    {
        switch (member)
        {
            case NaiveInput input:
                input.InputSize = size;
                break;
            case NaiveInputNumber number:
                number.InputSize = size;
                break;
            case NaiveSelect select:
                select.SelectSize = size;
                break;
            case NaiveTreeSelect treeSelect:
                treeSelect.TreeSelectSize = size;
                break;
            case NaiveInputGroupLabel label:
                label.LabelSize = size;
                break;
            case NaiveButton button:
                button.ButtonSize = size;
                break;
        }
    }

    /// <summary>
    /// Applies selective corner rounding to known NaiveUI input-group member types.
    /// </summary>
    /// <param name="member">
    /// Group child control.
    /// </param>
    /// <param name="mask">
    /// Corner bitmask.
    /// </param>
    private static void ApplyCornerMaskToMember(
        FrameworkElement member,
        NaiveButton.ButtonCornerMask mask
    )
    {
        switch (member)
        {
            case NaiveInput input:
                input.SetGroupCornerMask(mask);
                break;
            case NaiveInputNumber number:
                number.SetGroupCornerMask(mask);
                break;
            case NaiveSelect select:
                select.SetGroupCornerMask(mask);
                break;
            case NaiveTreeSelect treeSelect:
                treeSelect.SetGroupCornerMask(mask);
                break;
            case NaiveInputGroupLabel label:
                label.SetGroupCornerMask(mask);
                break;
            case NaiveButton button:
                button.SetGroupCornerMask(mask);
                break;
        }
    }
}

/// <summary>
/// Shared selective-corner rounded rectangle geometry helper used by <see cref="NaiveInput"/>,
/// <see cref="NaiveInputNumber"/>, and <see cref="NaiveInputGroupLabel"/>.
/// </summary>
internal static class NaiveInputShapeHelper
{
    /// <summary>
    /// Fills a full or selectively rounded rectangle according to <paramref name="mask"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Bounding rectangle.
    /// </param>
    /// <param name="radius">
    /// Corner radius in DIPs.
    /// </param>
    /// <param name="fill">
    /// Fill color.
    /// </param>
    /// <param name="mask">
    /// Selective corner bitmask.
    /// </param>
    internal static void Fill(
        IGraphicsContext context,
        Rect rect,
        double radius,
        Color fill,
        NaiveButton.ButtonCornerMask mask
    )
    {
        if (mask == NaiveButton.ButtonCornerMask.All)
        {
            context.FillRoundedRectangle(rect, radius, radius, fill);
            return;
        }

        context.FillPath(BuildPath(rect, radius, mask), fill);
    }

    /// <summary>
    /// Strokes a full or selectively rounded rectangle outline according to <paramref name="mask"/>.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    /// <param name="rect">
    /// Bounding rectangle.
    /// </param>
    /// <param name="radius">
    /// Corner radius in DIPs.
    /// </param>
    /// <param name="pen">
    /// Outline stroke pen.
    /// </param>
    /// <param name="mask">
    /// Selective corner bitmask.
    /// </param>
    internal static void DrawOutline(
        IGraphicsContext context,
        Rect rect,
        double radius,
        Pen pen,
        NaiveButton.ButtonCornerMask mask
    )
    {
        if (mask == NaiveButton.ButtonCornerMask.All)
        {
            context.DrawRoundedRectangle(rect, radius, radius, pen);
            return;
        }

        context.DrawPath(BuildPath(rect, radius, mask), pen);
    }

    /// <summary>
    /// Builds a closed <see cref="PathGeometry"/> rounding only the corners set in <paramref name="mask"/>.
    /// </summary>
    /// <param name="rect">
    /// Bounding rectangle.
    /// </param>
    /// <param name="radius">
    /// Requested corner radius.
    /// </param>
    /// <param name="mask">
    /// Corner bitmask.
    /// </param>
    /// <returns>
    /// Closed path geometry.
    /// </returns>
    private static PathGeometry BuildPath(
        Rect rect,
        double radius,
        NaiveButton.ButtonCornerMask mask
    )
    {
        double maxR = Math.Min(rect.Width, rect.Height) * 0.5;
        double tl = mask.HasFlag(NaiveButton.ButtonCornerMask.TopLeft)
            ? Math.Min(radius, maxR)
            : 0.0;
        double tr = mask.HasFlag(NaiveButton.ButtonCornerMask.TopRight)
            ? Math.Min(radius, maxR)
            : 0.0;
        double br = mask.HasFlag(NaiveButton.ButtonCornerMask.BottomRight)
            ? Math.Min(radius, maxR)
            : 0.0;
        double bl = mask.HasFlag(NaiveButton.ButtonCornerMask.BottomLeft)
            ? Math.Min(radius, maxR)
            : 0.0;

        double left = rect.X;
        double top = rect.Y;
        double right = rect.Right;
        double bottom = rect.Bottom;

        PathGeometry path = new();
        path.MoveTo(left + tl, top);
        path.LineTo(right - tr, top);
        if (tr > 0.0)
        {
            path.Arc(right - tr, top + tr, tr, tr, -Math.PI * 0.5, 0.0, counterClockwise: false);
        }

        path.LineTo(right, bottom - br);
        if (br > 0.0)
        {
            path.Arc(right - br, bottom - br, br, br, 0.0, Math.PI * 0.5, counterClockwise: false);
        }

        path.LineTo(left + bl, bottom);
        if (bl > 0.0)
        {
            path.Arc(
                left + bl,
                bottom - bl,
                bl,
                bl,
                Math.PI * 0.5,
                Math.PI,
                counterClockwise: false
            );
        }

        path.LineTo(left, top + tl);
        if (tl > 0.0)
        {
            path.Arc(left + tl, top + tl, tl, tl, Math.PI, Math.PI * 1.5, counterClockwise: false);
        }

        path.Close();
        return path;
    }
}

/// <summary>
/// Compact non-focusable inline icon button used for clear (<c>×</c>), password reveal eye, and number stepper triggers.
/// </summary>
internal sealed class NaiveInputIconTrigger : Control
{
    /// <summary>
    /// Rendered icon kind.
    /// </summary>
    private NaiveIconKind _icon;

    /// <summary>
    /// Vector icon dimension in DIPs.
    /// </summary>
    private readonly double _iconSize;

    /// <summary>
    /// Whether to render NaiveUI's muted filled circle badge (used for clear <c>×</c>).
    /// </summary>
    private readonly bool _isCircularBadge;

    /// <summary>
    /// Tracks pointer pressed state for <see cref="PressedChanged"/> notifications.
    /// </summary>
    private bool _isPressed;

    /// <summary>
    /// Occurs when clicked with the primary mouse button.
    /// </summary>
    internal event Action? Clicked;

    /// <summary>
    /// Occurs when pointer press state changes (used by press-and-hold password reveal).
    /// </summary>
    internal event Action<bool>? PressedChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveInputIconTrigger"/> class.
    /// </summary>
    /// <param name="icon">
    /// Vector icon kind.
    /// </param>
    /// <param name="iconSize">
    /// Glyph size in DIPs.
    /// </param>
    /// <param name="isCircularBadge">
    /// Whether to draw a filled circular badge behind the icon.
    /// </param>
    internal NaiveInputIconTrigger(
        NaiveIconKind icon,
        double iconSize,
        bool isCircularBadge = false
    )
    {
        _icon = icon;
        _iconSize = iconSize;
        _isCircularBadge = isCircularBadge;
        Focusable = false;
        Cursor = CursorType.Hand;
    }

    /// <summary>
    /// Updates the displayed icon kind.
    /// </summary>
    /// <param name="icon">
    /// New icon kind.
    /// </param>
    internal void SetIcon(NaiveIconKind icon)
    {
        if (_icon != icon)
        {
            _icon = icon;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Measures the compact hit box for this trigger.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double box = _isCircularBadge ? 18.0 : 22.0;
        return new Size(box, box);
    }

    /// <summary>
    /// Renders either the circular clear badge or the hover-highlighted icon button.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        bool enabled = IsEffectivelyEnabled;
        Rect rect = Bounds;

        if (_isCircularBadge)
        {
            const double badge = 15.0;
            double bx = rect.X + (rect.Width - badge) * 0.5;
            double by = rect.Y + (rect.Height - badge) * 0.5;
            Color badgeFill =
                !enabled ? palette.TextDisabled
                : IsMouseOver ? palette.Text2
                : palette.Text3.WithAlpha(170);
            context.FillRoundedRectangle(
                new Rect(bx, by, badge, badge),
                badge * 0.5,
                badge * 0.5,
                badgeFill
            );

            Color glyphColor = palette.IsDark ? Color.FromHex("#18181C") : Color.FromHex("#FFFFFF");
            Rect iconRect = new(
                rect.X + (rect.Width - _iconSize) * 0.5,
                rect.Y + (rect.Height - _iconSize) * 0.5,
                _iconSize,
                _iconSize
            );
            NaiveIcons.Draw(context, _icon, iconRect, glyphColor);
            return;
        }

        if (enabled && IsMouseOver)
        {
            context.FillRoundedRectangle(rect, 3.0, 3.0, palette.HoverBackground);
        }

        Color fg =
            !enabled ? palette.TextDisabled
            : IsMouseOver ? palette.Primary
            : palette.Text3;
        Rect glyphRect = new(
            rect.X + (rect.Width - _iconSize) * 0.5,
            rect.Y + (rect.Height - _iconSize) * 0.5,
            _iconSize,
            _iconSize
        );
        NaiveIcons.Draw(context, _icon, glyphRect, fg);
    }

    /// <summary>
    /// Handles left mouse down without stealing keyboard focus from the sibling text editor.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left || !IsEffectivelyEnabled)
        {
            return;
        }

        e.Handled = true;
        _isPressed = true;
        PressedChanged?.Invoke(true);
        Clicked?.Invoke();
    }

    /// <summary>
    /// Releases pressed state on mouse up.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isPressed)
        {
            _isPressed = false;
            PressedChanged?.Invoke(false);
        }
    }

    /// <summary>
    /// Repaints hover state on pointer enter.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        Cursor = IsEffectivelyEnabled ? CursorType.Hand : null;
        InvalidateVisual();
    }

    /// <summary>
    /// Clears hover and pressed state on pointer leave.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_isPressed)
        {
            _isPressed = false;
            PressedChanged?.Invoke(false);
        }

        InvalidateVisual();
    }
}

/// <summary>
/// Equal-width horizontal panel arranging Start input, centered separator, and End input inside
/// <see cref="NaiveInput"/> when <see cref="NaiveInput.IsPair"/> is <c>true</c>.
/// </summary>
internal sealed class NaiveInputPairLayout : Panel
{
    /// <summary>
    /// Start input control.
    /// </summary>
    private readonly Element _start;

    /// <summary>
    /// Centered separator element.
    /// </summary>
    private readonly Element _separator;

    /// <summary>
    /// End input control.
    /// </summary>
    private readonly Element _end;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveInputPairLayout"/> class.
    /// </summary>
    /// <param name="start">
    /// Start input element.
    /// </param>
    /// <param name="separator">
    /// Center separator element.
    /// </param>
    /// <param name="end">
    /// End input element.
    /// </param>
    internal NaiveInputPairLayout(Element start, Element separator, Element end)
    {
        _start = start;
        _separator = separator;
        _end = end;
        Add(start);
        Add(separator);
        Add(end);
    }

    /// <summary>
    /// Measures the separator and divides remaining width evenly between both inputs.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired pair dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        _separator.Measure(new Size(double.PositiveInfinity, availableSize.Height));
        double sepW = _separator.DesiredSize.Width;
        double totalW = double.IsInfinity(availableSize.Width) ? 260.0 : availableSize.Width;
        double halfW = Math.Max(0.0, (totalW - sepW) * 0.5);

        _start.Measure(new Size(halfW, availableSize.Height));
        _end.Measure(new Size(halfW, availableSize.Height));

        double h = Math.Max(
            _separator.DesiredSize.Height,
            Math.Max(_start.DesiredSize.Height, _end.DesiredSize.Height)
        );
        return new Size(totalW, h);
    }

    /// <summary>
    /// Arranges Start input, separator, and End input evenly across <paramref name="bounds"/>.
    /// </summary>
    /// <param name="bounds">
    /// Assigned content rectangle.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        double sepW = _separator.DesiredSize.Width;
        double leftW = Math.Max(0.0, Math.Floor((bounds.Width - sepW) * 0.5));
        double rightW = Math.Max(0.0, bounds.Width - sepW - leftW);

        _start.Arrange(new Rect(bounds.X, bounds.Y, leftW, bounds.Height));
        _separator.Arrange(new Rect(bounds.X + leftW, bounds.Y, sepW, bounds.Height));
        _end.Arrange(new Rect(bounds.X + leftW + sepW, bounds.Y, rightW, bounds.Height));
    }
}
