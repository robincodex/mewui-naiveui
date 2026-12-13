using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Defines label placement modes for <see cref="NaiveForm"/> and <see cref="NaiveFormItem"/>.
/// </summary>
public enum NaiveFormLabelPlacement
{
    /// <summary>
    /// Stacks labels above each form input.
    /// </summary>
    Top,

    /// <summary>
    /// Places labels to the left of each form input at a uniform width.
    /// </summary>
    Left,
}

/// <summary>
/// Represents a single labeled, validatable field row inside a <see cref="NaiveForm"/>.
/// </summary>
public class NaiveFormItem : UserControl
{
    /// <summary>
    /// Label text block.
    /// </summary>
    private readonly TextBlock _labelBlock;

    /// <summary>
    /// Required asterisk indicator text block.
    /// </summary>
    private readonly TextBlock _requiredStar;

    /// <summary>
    /// Container pairing label text and required asterisk.
    /// </summary>
    private readonly StackPanel _labelPanel;

    /// <summary>
    /// Host container for the input field control.
    /// </summary>
    private readonly ContentControl _fieldHost;

    /// <summary>
    /// Inline validation error message text block.
    /// </summary>
    private readonly TextBlock _errorBlock;

    /// <summary>
    /// Backing field for <see cref="LabelPlacement"/>.
    /// </summary>
    private NaiveFormLabelPlacement _labelPlacement = NaiveFormLabelPlacement.Top;

    /// <summary>
    /// Backing field for <see cref="LabelWidth"/>.
    /// </summary>
    private double _labelWidth = 110.0;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveFormItem"/> class.
    /// </summary>
    public NaiveFormItem()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _labelBlock = new TextBlock
        {
            FontSize = 14.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _requiredStar = new TextBlock
        {
            Text = "*",
            FontSize = 14.0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0),
            IsVisible = false,
        };

        _labelPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _labelPanel.Add(_labelBlock);
        _labelPanel.Add(_requiredStar);

        _fieldHost = new ContentControl { HorizontalAlignment = HorizontalAlignment.Stretch };

        _errorBlock = new TextBlock
        {
            FontSize = 12.0,
            Margin = new Thickness(0, 4, 0, 0),
            IsVisible = false,
        };

        RebuildLayout();
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveFormItem"/> class with label, input control, and optional validator.
    /// </summary>
    /// <param name="label">
    /// Field label text.
    /// </param>
    /// <param name="field">
    /// Input control hosted inside this row.
    /// </param>
    /// <param name="required">
    /// Whether to display the red required asterisk.
    /// </param>
    /// <param name="validator">
    /// Validation delegate returning an error message string on failure or <c>null</c> when valid.
    /// </param>
    public NaiveFormItem(
        string label,
        Element field,
        bool required = false,
        Func<string?>? validator = null
    )
        : this()
    {
        Label = label;
        Field = field;
        IsRequired = required;
        Validator = validator;
    }

    /// <summary>
    /// Gets or sets the field label text.
    /// </summary>
    public string Label
    {
        get => _labelBlock.Text;
        set => _labelBlock.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets a value indicating whether to render a red required asterisk beside the label.
    /// </summary>
    public bool IsRequired
    {
        get => _requiredStar.IsVisible;
        set => _requiredStar.IsVisible = value;
    }

    /// <summary>
    /// Gets or sets the hosted input control.
    /// </summary>
    public Element? Field
    {
        get => _fieldHost.Content;
        set => _fieldHost.Content = value;
    }

    /// <summary>
    /// Gets or sets the validation callback returning an error message or <c>null</c> when valid.
    /// </summary>
    public Func<string?>? Validator { get; set; }

    /// <summary>
    /// Gets the current validation error message, or <c>null</c> when valid.
    /// </summary>
    public string? ErrorMessage => _errorBlock.IsVisible ? _errorBlock.Text : null;

    /// <summary>
    /// Gets or sets the label placement mode (typically synchronized by parent <see cref="NaiveForm"/>).
    /// </summary>
    public NaiveFormLabelPlacement LabelPlacement
    {
        get => _labelPlacement;
        set
        {
            if (_labelPlacement != value)
            {
                _labelPlacement = value;
                RebuildLayout();
            }
        }
    }

    /// <summary>
    /// Gets or sets the fixed label column width used when <see cref="LabelPlacement"/> is <see cref="NaiveFormLabelPlacement.Left"/>.
    /// </summary>
    public double LabelWidth
    {
        get => _labelWidth;
        set
        {
            _labelWidth = Math.Max(40.0, value);
            if (_labelPlacement == NaiveFormLabelPlacement.Left)
            {
                _labelPanel.Width = _labelWidth;
            }
        }
    }

    /// <summary>
    /// Executes <see cref="Validator"/> and updates inline error display and supported input border status.
    /// </summary>
    /// <returns>
    /// <c>true</c> if validation succeeded; <c>false</c> if an error message was produced.
    /// </returns>
    public bool Validate()
    {
        string? error = Validator?.Invoke();
        SetValidationError(error);
        return string.IsNullOrEmpty(error);
    }

    /// <summary>
    /// Clears any active validation error feedback on this form item.
    /// </summary>
    public void ClearValidation() => SetValidationError(null);

    /// <summary>
    /// Sets or clears the validation error text and synchronizes border status on supported built-in controls.
    /// </summary>
    /// <param name="error">
    /// Error message to display, or <c>null</c> to clear.
    /// </param>
    public void SetValidationError(string? error)
    {
        bool hasError = !string.IsNullOrWhiteSpace(error);
        _errorBlock.Text = error ?? string.Empty;
        _errorBlock.IsVisible = hasError;

        NaiveStatus targetStatus = hasError ? NaiveStatus.Error : NaiveStatus.Default;
        switch (Field)
        {
            case TextBox tb:
                tb.NaiveStatus(targetStatus);
                break;
            case PasswordBox pb:
                pb.NaiveStatus(targetStatus);
                break;
            case NumericUpDown num:
                num.NaiveStatus(targetStatus);
                break;
            case ComboBox cb:
                cb.NaiveStatus(targetStatus);
                break;
            case MultiLineTextBox ml:
                ml.NaiveStatus(targetStatus);
                break;
            case NaiveAutoComplete ac:
                ac.Status = targetStatus;
                break;
            case NaiveColorPicker colorPicker:
                colorPicker.Status = targetStatus;
                break;
            case NaiveCascader cascader:
                cascader.Status = targetStatus;
                break;
            case NaiveDatePicker datePicker:
                datePicker.Status = targetStatus;
                break;
            case NaiveTimePicker timePicker:
                timePicker.Status = targetStatus;
                break;
            case NaiveTransfer transfer:
                transfer.Status = targetStatus;
                break;
            case NaiveDynamicInput dynamicInput:
                dynamicInput.Status = targetStatus;
                break;
            case NaiveDynamicTags dynamicTags:
                dynamicTags.Status = targetStatus;
                break;
            case NaiveInput naiveInput:
                naiveInput.Status = targetStatus;
                break;
            case NaiveInputNumber naiveInputNumber:
                naiveInputNumber.Status = targetStatus;
                break;
            case NaiveSelect naiveSelect:
                naiveSelect.Status = targetStatus;
                break;
            case NaiveSlider naiveSlider:
                naiveSlider.Status = targetStatus;
                break;
            case NaiveTreeSelect naiveTreeSelect:
                naiveTreeSelect.Status = targetStatus;
                break;
        }
    }

    /// <summary>
    /// Updates label and error foreground colors when the active theme changes.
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
    /// Reconstructs the item container for either Top or Left label alignment.
    /// </summary>
    private void RebuildLayout()
    {
        StackPanel fieldAndError = new() { Orientation = Orientation.Vertical, Spacing = 0 };
        fieldAndError.Add(_fieldHost);
        fieldAndError.Add(_errorBlock);

        if (_labelPlacement == NaiveFormLabelPlacement.Left)
        {
            _labelPanel.Width = _labelWidth;
            _labelPanel.Margin = new Thickness(0, 0, 12, 0);
            _labelPanel.VerticalAlignment = VerticalAlignment.Top;

            DockPanel row = new() { LastChildFill = true };
            DockPanel.SetDock(_labelPanel, Dock.Left);
            row.Add(_labelPanel);
            row.Add(fieldAndError);
            Content = row;
        }
        else
        {
            _labelPanel.Width = double.NaN;
            _labelPanel.Margin = new Thickness(0, 0, 0, 6);

            StackPanel col = new() { Orientation = Orientation.Vertical, Spacing = 0 };
            col.Add(_labelPanel);
            col.Add(fieldAndError);
            Content = col;
        }
    }

    /// <summary>
    /// Synchronizes label, asterisk, and error message colors with the active Light/Dark palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _labelBlock.Foreground = palette.Text2;
        _requiredStar.Foreground = palette.Error;
        _errorBlock.Foreground = palette.Error;
    }
}

/// <summary>
/// NaiveUI form layout and aggregate validation container managing a collection of <see cref="NaiveFormItem"/> rows.
/// </summary>
public class NaiveForm : UserControl
{
    /// <summary>
    /// Vertical stack hosting form items and optional footer controls.
    /// </summary>
    private readonly StackPanel _stack;

    /// <summary>
    /// Registered form items participating in <see cref="Validate"/>.
    /// </summary>
    private readonly List<NaiveFormItem> _items = [];

    /// <summary>
    /// Backing field for <see cref="LabelPlacement"/>.
    /// </summary>
    private NaiveFormLabelPlacement _labelPlacement = NaiveFormLabelPlacement.Top;

    /// <summary>
    /// Backing field for <see cref="LabelWidth"/>.
    /// </summary>
    private double _labelWidth = 110.0;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveForm"/> class.
    /// </summary>
    public NaiveForm()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 14.0 };
        Content = _stack;
    }

    /// <summary>
    /// Gets the read-only list of registered form items.
    /// </summary>
    public IReadOnlyList<NaiveFormItem> Items => _items;

    /// <summary>
    /// Gets or sets the label placement propagated to all child <see cref="NaiveFormItem"/> rows.
    /// </summary>
    public NaiveFormLabelPlacement LabelPlacement
    {
        get => _labelPlacement;
        set
        {
            _labelPlacement = value;
            foreach (NaiveFormItem item in _items)
            {
                item.LabelPlacement = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets the shared label column width propagated to child rows in Left placement mode.
    /// </summary>
    public double LabelWidth
    {
        get => _labelWidth;
        set
        {
            _labelWidth = Math.Max(40.0, value);
            foreach (NaiveFormItem item in _items)
            {
                item.LabelWidth = _labelWidth;
            }
        }
    }

    /// <summary>
    /// Appends a <see cref="NaiveFormItem"/> to the form fluently.
    /// </summary>
    /// <param name="item">
    /// Form item to register.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveForm"/> instance.
    /// </returns>
    public NaiveForm AddItem(NaiveFormItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.LabelPlacement = _labelPlacement;
        item.LabelWidth = _labelWidth;
        _items.Add(item);
        _stack.Add(item);
        return this;
    }

    /// <summary>
    /// Appends an arbitrary non-validated element (such as a submit action row) fluently.
    /// </summary>
    /// <param name="element">
    /// Element to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveForm"/> instance.
    /// </returns>
    public NaiveForm AddElement(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        _stack.Add(element);
        return this;
    }

    /// <summary>
    /// Validates every registered <see cref="NaiveFormItem"/> and returns <c>true</c> only if all pass.
    /// </summary>
    /// <returns>
    /// <c>true</c> when all fields are valid; otherwise <c>false</c>.
    /// </returns>
    public bool Validate()
    {
        bool allValid = true;
        foreach (NaiveFormItem item in _items)
        {
            if (!item.Validate())
            {
                allValid = false;
            }
        }

        return allValid;
    }

    /// <summary>
    /// Clears validation errors from every registered <see cref="NaiveFormItem"/>.
    /// </summary>
    public void ClearValidation()
    {
        foreach (NaiveFormItem item in _items)
        {
            item.ClearValidation();
        }
    }
}
