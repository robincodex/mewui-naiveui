using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Built-in row layout presets for <see cref="NaiveDynamicInput"/> matching NaiveUI <c>n-dynamic-input</c>.
/// </summary>
public enum NaiveDynamicInputPreset
{
    /// <summary>
    /// Single text input field per row (<c>preset="input"</c>).
    /// </summary>
    Input,

    /// <summary>
    /// Equal-width Key / Value text input pair per row (<c>preset="pair"</c>).
    /// </summary>
    Pair,
}

/// <summary>
/// Represents one key-value pair entry managed by <see cref="NaiveDynamicInput"/> in
/// <see cref="NaiveDynamicInputPreset.Pair"/> mode.
/// </summary>
/// <param name="Key">
/// Pair key string.
/// </param>
/// <param name="Value">
/// Pair value string.
/// </param>
public sealed record NaiveDynamicInputPair(string Key, string Value);

/// <summary>
/// Row rendering context passed to <see cref="NaiveDynamicInput{TItem}.RenderItem"/> for building custom row editors.
/// </summary>
/// <typeparam name="TItem">
/// Strongly typed item model.
/// </typeparam>
/// <param name="Index">
/// Zero-based row index.
/// </param>
/// <param name="Value">
/// Current item value for this row.
/// </param>
/// <param name="UpdateValue">
/// Callback committing an updated <typeparamref name="TItem"/> value back to the list without rebuilding rows.
/// </param>
public sealed record NaiveDynamicInputItemContext<TItem>(
    int Index,
    TItem Value,
    Action<TItem> UpdateValue
);

/// <summary>
/// Action slot context passed to custom <c>RenderAction</c> callbacks on <see cref="NaiveDynamicInput"/> and
/// <see cref="NaiveDynamicInput{TItem}"/> (matching NaiveUI's <c>#action</c> scoped slot).
/// </summary>
/// <param name="Index">
/// Zero-based row index.
/// </param>
/// <param name="Count">
/// Total number of rows currently in the list.
/// </param>
/// <param name="CanRemove">
/// Whether this row can currently be removed without violating <c>MinCount</c> or disabled state.
/// </param>
/// <param name="CanAdd">
/// Whether a new row can currently be inserted without violating <c>MaxCount</c> or disabled state.
/// </param>
/// <param name="CanMoveUp">
/// Whether this row can be moved upward (<c>Index &gt; 0</c> and enabled).
/// </param>
/// <param name="CanMoveDown">
/// Whether this row can be moved downward (<c>Index &lt; Count - 1</c> and enabled).
/// </param>
/// <param name="Create">
/// Callback inserting a new row at the requested index (or after this row when <c>null</c>).
/// </param>
/// <param name="Remove">
/// Callback removing the row at the requested index.
/// </param>
/// <param name="Move">
/// Callback shifting this row by a signed index delta (<c>-1</c> for up, <c>+1</c> for down).
/// </param>
public sealed record NaiveDynamicInputActionContext(
    int Index,
    int Count,
    bool CanRemove,
    bool CanAdd,
    bool CanMoveUp,
    bool CanMoveDown,
    Action<int?> Create,
    Action<int> Remove,
    Action<int> Move
);

/// <summary>
/// NaiveUI dynamic row input list matching web <c>n-dynamic-input</c> with <c>Input</c> and <c>Pair</c> presets,
/// optional up/down sort buttons (<see cref="ShowSortButton"/>), <see cref="MinCount"/>/<see cref="MaxCount"/> bounds,
/// custom item creation (<see cref="OnCreateValue"/> / <see cref="OnCreatePair"/>) and removal guards
/// (<see cref="OnRemove"/>), custom <see cref="RenderAction"/> slot, sizes, disabled state, and form validation status.
/// </summary>
/// <remarks>
/// Mirrors both Sketch <c>数据录入/动态录入</c> and NaiveUI web <c>n-dynamic-input</c>. For arbitrary custom object rows
/// (such as checkbox + numeric input + select combinations), use the strongly typed AOT-safe generic
/// <see cref="NaiveDynamicInput{TItem}"/>.
/// </remarks>
public class NaiveDynamicInput : UserControl
{
    /// <summary>
    /// Vertical stack hosting all dynamic entry rows or the full-width dashed empty-state button.
    /// </summary>
    private readonly StackPanel _rowsStack;

    /// <summary>
    /// Backing list of string values used in <see cref="NaiveDynamicInputPreset.Input"/> mode.
    /// </summary>
    private readonly List<string> _values = [];

    /// <summary>
    /// Backing list of key-value pairs used in <see cref="NaiveDynamicInputPreset.Pair"/> mode.
    /// </summary>
    private readonly List<NaiveDynamicInputPair> _pairs = [];

    /// <summary>
    /// Backing field for <see cref="Preset"/>.
    /// </summary>
    private NaiveDynamicInputPreset _preset = NaiveDynamicInputPreset.Input;

    /// <summary>
    /// Explicit custom single-row placeholder, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customPlaceholder;

    /// <summary>
    /// Explicit custom pair-key placeholder, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customKeyPlaceholder;

    /// <summary>
    /// Explicit custom pair-value placeholder, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customValuePlaceholder;

    /// <summary>
    /// Explicit custom empty-state button label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customCreateButtonText;

    /// <summary>
    /// Tracks whether this dynamic input is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="MinCount"/>.
    /// </summary>
    private int _minCount;

    /// <summary>
    /// Backing field for <see cref="MaxCount"/>.
    /// </summary>
    private int _maxCount = int.MaxValue;

    /// <summary>
    /// Backing field for <see cref="ShowSortButton"/>.
    /// </summary>
    private bool _showSortButton;

    /// <summary>
    /// Backing field for <see cref="InputSize"/>.
    /// </summary>
    private NaiveSize _inputSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="RenderAction"/>.
    /// </summary>
    private Func<NaiveDynamicInputActionContext, Element>? _renderAction;

    /// <summary>
    /// Occurs whenever rows are added, removed, reordered, or edited in <see cref="NaiveDynamicInputPreset.Input"/> mode.
    /// </summary>
    public event Action<IReadOnlyList<string>>? ValuesChanged;

    /// <summary>
    /// Occurs whenever rows are added, removed, reordered, or edited in <see cref="NaiveDynamicInputPreset.Pair"/> mode.
    /// </summary>
    public event Action<IReadOnlyList<NaiveDynamicInputPair>>? PairsChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDynamicInput"/> class.
    /// </summary>
    public NaiveDynamicInput()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _rowsStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 10.0 };
        Content = _rowsStack;
        RebuildRows();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDynamicInput"/> class with a specific <see cref="NaiveDynamicInputPreset"/>.
    /// </summary>
    /// <param name="preset">
    /// Initial row preset (<c>Input</c> or <c>Pair</c>).
    /// </param>
    public NaiveDynamicInput(NaiveDynamicInputPreset preset)
        : this()
    {
        Preset = preset;
    }

    /// <summary>
    /// Gets or sets the active built-in layout preset (<c>Input</c> or <c>Pair</c>).
    /// </summary>
    public NaiveDynamicInputPreset Preset
    {
        get => _preset;
        set
        {
            if (_preset == value)
            {
                return;
            }

            _preset = value;
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets the read-only list of current string entry values (used in <c>Input</c> preset).
    /// </summary>
    public IReadOnlyList<string> Values => _values;

    /// <summary>
    /// Gets the read-only list of current key-value pair entries (used in <c>Pair</c> preset).
    /// </summary>
    public IReadOnlyList<NaiveDynamicInputPair> Pairs => _pairs;

    /// <summary>
    /// Gets the active item count for the current <see cref="Preset"/>.
    /// </summary>
    public int Count => _preset == NaiveDynamicInputPreset.Pair ? _pairs.Count : _values.Count;

    /// <summary>
    /// Gets or sets placeholder text shown in empty row inputs in <c>Input</c> preset
    /// (defaults to <see cref="NaiveLocale.DynamicInputPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string Placeholder
    {
        get => _customPlaceholder ?? NaiveI18n.Current.DynamicInputPlaceholder;
        set
        {
            _customPlaceholder = value ?? string.Empty;
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets placeholder text for the Key field in <c>Pair</c> preset (matches NaiveUI <c>key-placeholder</c>,
    /// defaulting to <see cref="NaiveLocale.DynamicInputKeyPlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string KeyPlaceholder
    {
        get => _customKeyPlaceholder ?? NaiveI18n.Current.DynamicInputKeyPlaceholder;
        set
        {
            _customKeyPlaceholder = value ?? string.Empty;
            if (_preset == NaiveDynamicInputPreset.Pair)
            {
                RebuildRows();
            }
        }
    }

    /// <summary>
    /// Gets or sets placeholder text for the Value field in <c>Pair</c> preset (matches NaiveUI <c>value-placeholder</c>,
    /// defaulting to <see cref="NaiveLocale.DynamicInputValuePlaceholder"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string ValuePlaceholder
    {
        get => _customValuePlaceholder ?? NaiveI18n.Current.DynamicInputValuePlaceholder;
        set
        {
            _customValuePlaceholder = value ?? string.Empty;
            if (_preset == NaiveDynamicInputPreset.Pair)
            {
                RebuildRows();
            }
        }
    }

    /// <summary>
    /// Gets or sets the caption displayed on the empty-state dashed create button
    /// (defaults to <see cref="NaiveLocale.Add"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string CreateButtonText
    {
        get => _customCreateButtonText ?? NaiveI18n.Current.Add;
        set
        {
            _customCreateButtonText = string.IsNullOrEmpty(value) ? null : value;
            if (Count == 0)
            {
                RebuildRows();
            }
        }
    }

    /// <summary>
    /// Gets or sets the minimum number of rows allowed (disables removal when reached).
    /// </summary>
    public int MinCount
    {
        get => _minCount;
        set
        {
            _minCount = Math.Max(0, value);
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets the maximum number of rows allowed (disables addition when reached).
    /// </summary>
    public int MaxCount
    {
        get => _maxCount;
        set
        {
            _maxCount = Math.Max(0, value);
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether each row displays circular up/down reorder buttons
    /// (matches NaiveUI <c>show-sort-button</c>).
    /// </summary>
    public bool ShowSortButton
    {
        get => _showSortButton;
        set
        {
            if (_showSortButton == value)
            {
                return;
            }

            _showSortButton = value;
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier applied to row inputs and action buttons.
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
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets the validation status border tint propagated onto row inputs.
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
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets vertical spacing between consecutive entry rows in DIPs.
    /// </summary>
    public double RowSpacing
    {
        get => _rowsStack.Spacing;
        set => _rowsStack.Spacing = Math.Max(0.0, value);
    }

    /// <summary>
    /// Gets or sets an optional factory creating default string values when the user clicks <c>+</c> in <c>Input</c> mode
    /// (matches NaiveUI <c>on-create</c>).
    /// </summary>
    public Func<int, string>? OnCreateValue { get; set; }

    /// <summary>
    /// Gets or sets an optional factory creating default pairs when the user clicks <c>+</c> in <c>Pair</c> mode
    /// (matches NaiveUI <c>on-create</c>).
    /// </summary>
    public Func<int, NaiveDynamicInputPair>? OnCreatePair { get; set; }

    /// <summary>
    /// Gets or sets an optional removal guard callback invoked with the target row index; return <c>false</c> to cancel removal.
    /// </summary>
    public Func<int, bool>? OnRemove { get; set; }

    /// <summary>
    /// Gets or sets an optional custom row action slot renderer replacing the default circular action buttons
    /// (matches NaiveUI <c>#action</c>).
    /// </summary>
    public Func<NaiveDynamicInputActionContext, Element>? RenderAction
    {
        get => _renderAction;
        set
        {
            _renderAction = value;
            RebuildRows();
        }
    }

    /// <summary>
    /// Configures <see cref="Preset"/> fluently.
    /// </summary>
    /// <param name="preset">
    /// Target preset (<c>Input</c> or <c>Pair</c>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetPreset(NaiveDynamicInputPreset preset)
    {
        Preset = preset;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Placeholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Input placeholder text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetPlaceholder(string placeholder)
    {
        Placeholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="KeyPlaceholder"/> and <see cref="ValuePlaceholder"/> fluently for <c>Pair</c> preset.
    /// </summary>
    /// <param name="keyPlaceholder">
    /// Key input placeholder.
    /// </param>
    /// <param name="valuePlaceholder">
    /// Value input placeholder.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetPairPlaceholders(string keyPlaceholder, string valuePlaceholder)
    {
        KeyPlaceholder = keyPlaceholder;
        ValuePlaceholder = valuePlaceholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowSortButton"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display up/down sort buttons on each row.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput ShowSortButtons(bool show = true)
    {
        ShowSortButton = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="MinCount"/> and <see cref="MaxCount"/> fluently.
    /// </summary>
    /// <param name="minCount">
    /// Minimum row count.
    /// </param>
    /// <param name="maxCount">
    /// Maximum row count.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetRange(int minCount, int maxCount)
    {
        _minCount = Math.Max(0, minCount);
        _maxCount = Math.Max(_minCount, maxCount);
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Configures <see cref="CreateButtonText"/> fluently.
    /// </summary>
    /// <param name="text">
    /// Empty-state button caption.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetCreateButtonText(string text)
    {
        CreateButtonText = text;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetSize(NaiveSize size)
    {
        InputSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Target validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable all rows and buttons; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Configures <see cref="OnCreateValue"/> fluently.
    /// </summary>
    /// <param name="factory">
    /// Factory receiving the insertion index and returning the new string entry.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetOnCreate(Func<int, string>? factory)
    {
        OnCreateValue = factory;
        return this;
    }

    /// <summary>
    /// Configures <see cref="OnCreatePair"/> fluently.
    /// </summary>
    /// <param name="factory">
    /// Factory receiving the insertion index and returning the new key-value pair.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetOnCreatePair(Func<int, NaiveDynamicInputPair>? factory)
    {
        OnCreatePair = factory;
        return this;
    }

    /// <summary>
    /// Configures <see cref="OnRemove"/> fluently.
    /// </summary>
    /// <param name="guard">
    /// Guard predicate receiving the row index; return <c>false</c> to prevent removal.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetOnRemove(Func<int, bool>? guard)
    {
        OnRemove = guard;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderAction"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom action slot renderer.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetRenderAction(
        Func<NaiveDynamicInputActionContext, Element>? renderer
    )
    {
        RenderAction = renderer;
        return this;
    }

    /// <summary>
    /// Replaces all entry values in <see cref="NaiveDynamicInputPreset.Input"/> mode fluently.
    /// </summary>
    /// <param name="values">
    /// Initial row values.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetValues(IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        // Materialize incoming sequence before clearing _values so self-writeback or deferred LINQ preserves data.
        List<string> nextValues = [.. values];
        _preset = NaiveDynamicInputPreset.Input;
        _values.Clear();
        _values.AddRange(nextValues);
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Replaces all key-value pairs and switches to <see cref="NaiveDynamicInputPreset.Pair"/> mode fluently.
    /// </summary>
    /// <param name="pairs">
    /// Initial key-value pairs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput"/> instance.
    /// </returns>
    public NaiveDynamicInput SetPairs(IEnumerable<NaiveDynamicInputPair> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        List<NaiveDynamicInputPair> nextPairs = [.. pairs];
        _preset = NaiveDynamicInputPreset.Pair;
        _pairs.Clear();
        _pairs.AddRange(nextPairs);
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Appends or inserts a new string entry row respecting <see cref="MaxCount"/>.
    /// </summary>
    /// <param name="value">
    /// Initial row value.
    /// </param>
    /// <param name="insertAt">
    /// Optional index at which to insert; appends at the end when <c>null</c>.
    /// </param>
    public void AddItem(string value = "", int? insertAt = null)
    {
        if (_preset == NaiveDynamicInputPreset.Pair)
        {
            AddPair(value, string.Empty, insertAt);
            return;
        }

        if (_values.Count >= _maxCount)
        {
            return;
        }

        int idx = insertAt.HasValue ? Math.Clamp(insertAt.Value, 0, _values.Count) : _values.Count;
        _values.Insert(idx, value ?? string.Empty);
        RebuildRows();
        ValuesChanged?.Invoke(_values);
    }

    /// <summary>
    /// Appends or inserts a new key-value pair row in <see cref="NaiveDynamicInputPreset.Pair"/> mode respecting <see cref="MaxCount"/>.
    /// </summary>
    /// <param name="key">
    /// Initial pair key.
    /// </param>
    /// <param name="value">
    /// Initial pair value.
    /// </param>
    /// <param name="insertAt">
    /// Optional index at which to insert; appends at the end when <c>null</c>.
    /// </param>
    public void AddPair(string key = "", string value = "", int? insertAt = null)
    {
        if (_pairs.Count >= _maxCount)
        {
            return;
        }

        int idx = insertAt.HasValue ? Math.Clamp(insertAt.Value, 0, _pairs.Count) : _pairs.Count;
        _pairs.Insert(idx, new NaiveDynamicInputPair(key ?? string.Empty, value ?? string.Empty));
        RebuildRows();
        PairsChanged?.Invoke(_pairs);
    }

    /// <summary>
    /// Creates and inserts a new row using <see cref="OnCreateValue"/> or <see cref="OnCreatePair"/> (or defaults).
    /// </summary>
    /// <param name="insertAt">
    /// Target insertion index, or <c>null</c> to append at the end.
    /// </param>
    public void CreateAt(int? insertAt = null)
    {
        if (Count >= _maxCount)
        {
            return;
        }

        if (_preset == NaiveDynamicInputPreset.Pair)
        {
            int idx = insertAt.HasValue
                ? Math.Clamp(insertAt.Value, 0, _pairs.Count)
                : _pairs.Count;
            NaiveDynamicInputPair created = OnCreatePair?.Invoke(idx)
                ?? new NaiveDynamicInputPair(string.Empty, string.Empty);
            _pairs.Insert(idx, created);
            RebuildRows();
            PairsChanged?.Invoke(_pairs);
        }
        else
        {
            int idx = insertAt.HasValue
                ? Math.Clamp(insertAt.Value, 0, _values.Count)
                : _values.Count;
            string created = OnCreateValue?.Invoke(idx) ?? string.Empty;
            _values.Insert(idx, created);
            RebuildRows();
            ValuesChanged?.Invoke(_values);
        }
    }

    /// <summary>
    /// Removes the entry row at <paramref name="index"/> respecting <see cref="MinCount"/> and <see cref="OnRemove"/>.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void RemoveItemAt(int index)
    {
        int total = Count;
        if (total <= _minCount || index < 0 || index >= total)
        {
            return;
        }

        if (OnRemove is not null && !OnRemove(index))
        {
            return;
        }

        if (_preset == NaiveDynamicInputPreset.Pair)
        {
            _pairs.RemoveAt(index);
            RebuildRows();
            PairsChanged?.Invoke(_pairs);
        }
        else
        {
            _values.RemoveAt(index);
            RebuildRows();
            ValuesChanged?.Invoke(_values);
        }
    }

    /// <summary>
    /// Moves the row at <paramref name="index"/> by <paramref name="delta"/> positions (e.g. <c>-1</c> up, <c>+1</c> down).
    /// </summary>
    /// <param name="index">
    /// Current zero-based row index.
    /// </param>
    /// <param name="delta">
    /// Signed offset to shift the row.
    /// </param>
    public void MoveItem(int index, int delta)
    {
        int total = Count;
        int target = index + delta;
        if (delta == 0 || index < 0 || index >= total || target < 0 || target >= total)
        {
            return;
        }

        if (_preset == NaiveDynamicInputPreset.Pair)
        {
            (_pairs[index], _pairs[target]) = (_pairs[target], _pairs[index]);
            RebuildRows();
            PairsChanged?.Invoke(_pairs);
        }
        else
        {
            (_values[index], _values[target]) = (_values[target], _values[index]);
            RebuildRows();
            ValuesChanged?.Invoke(_values);
        }
    }

    /// <summary>
    /// Moves the row at <paramref name="index"/> up by one position.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void MoveUp(int index) => MoveItem(index, -1);

    /// <summary>
    /// Moves the row at <paramref name="index"/> down by one position.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void MoveDown(int index) => MoveItem(index, 1);

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so default placeholders and create button update live.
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

            RebuildRows();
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
    /// Rebuilds rows whenever the active locale changes so un-customized labels refresh immediately.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => RebuildRows();

    /// <summary>
    /// Reconstructs all visual input rows and circular action buttons (or the empty-state dashed button).
    /// </summary>
    private void RebuildRows()
    {
        _rowsStack.Clear();
        bool enabled = IsEnabled;
        int total = Count;

        if (total == 0)
        {
            NaiveButton addEmptyBtn = new NaiveButton(CreateButtonText)
                .Dashed()
                .Block()
                .Size(_inputSize)
                .SetIcon(NaiveIconKind.Plus);
            addEmptyBtn.IsEnabled = enabled && _maxCount > 0;
            addEmptyBtn.Click += () => CreateAt(0);
            _rowsStack.Add(addEmptyBtn);
            return;
        }

        bool canRemove = enabled && total > _minCount;
        bool canAdd = enabled && total < _maxCount;

        for (int i = 0; i < total; i++)
        {
            int index = i;
            bool canMoveUp = enabled && index > 0;
            bool canMoveDown = enabled && index < total - 1;

            Element editor =
                _preset == NaiveDynamicInputPreset.Pair
                    ? BuildPairEditor(index, enabled)
                    : BuildSingleEditor(index, enabled);

            Element actions = BuildRowActions(
                index,
                total,
                canRemove,
                canAdd,
                canMoveUp,
                canMoveDown
            );

            DockPanel row = new() { LastChildFill = true };
            DockPanel.SetDock(actions, Dock.Right);
            row.Add(actions);
            row.Add(editor);
            _rowsStack.Add(row);
        }
    }

    /// <summary>
    /// Builds a single <see cref="TextBox"/> editor for <see cref="NaiveDynamicInputPreset.Input"/> mode.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    /// <param name="enabled">
    /// Whether the control is enabled.
    /// </param>
    /// <returns>
    /// Configured <see cref="TextBox"/>.
    /// </returns>
    private TextBox BuildSingleEditor(int index, bool enabled)
    {
        TextBox input = new TextBox
        {
            Text = _values[index],
            Placeholder = Placeholder,
            IsEnabled = enabled,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        }
            .NaiveSize(_inputSize)
            .NaiveStatus(_status);

        input.TextChanged += text =>
        {
            if (index < _values.Count)
            {
                _values[index] = text ?? string.Empty;
                ValuesChanged?.Invoke(_values);
            }
        };
        return input;
    }

    /// <summary>
    /// Builds an equal-width Key / Value <see cref="TextBox"/> pair row for <see cref="NaiveDynamicInputPreset.Pair"/> mode.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    /// <param name="enabled">
    /// Whether the control is enabled.
    /// </param>
    /// <returns>
    /// Configured pair editor container.
    /// </returns>
    private Element BuildPairEditor(int index, bool enabled)
    {
        NaiveDynamicInputPair current = _pairs[index];
        TextBox keyBox = new TextBox
        {
            Text = current.Key,
            Placeholder = KeyPlaceholder,
            IsEnabled = enabled,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        }
            .NaiveSize(_inputSize)
            .NaiveStatus(_status);

        TextBox valueBox = new TextBox
        {
            Text = current.Value,
            Placeholder = ValuePlaceholder,
            IsEnabled = enabled,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        }
            .NaiveSize(_inputSize)
            .NaiveStatus(_status);

        keyBox.TextChanged += text =>
        {
            if (index < _pairs.Count)
            {
                _pairs[index] = _pairs[index] with { Key = text ?? string.Empty };
                PairsChanged?.Invoke(_pairs);
            }
        };

        valueBox.TextChanged += text =>
        {
            if (index < _pairs.Count)
            {
                _pairs[index] = _pairs[index] with { Value = text ?? string.Empty };
                PairsChanged?.Invoke(_pairs);
            }
        };

        return new NaiveDynamicInputPairPanel(keyBox, valueBox, gap: 8.0);
    }

    /// <summary>
    /// Builds either the custom <see cref="RenderAction"/> element or NaiveUI's joined pill-rounded
    /// <see cref="NaiveButtonGroup"/> (<c>-</c>, <c>+</c>, and optional <c>↑</c>/<c>↓</c>).
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    /// <param name="total">
    /// Total row count.
    /// </param>
    /// <param name="canRemove">
    /// Whether removal is permitted.
    /// </param>
    /// <param name="canAdd">
    /// Whether insertion is permitted.
    /// </param>
    /// <param name="canMoveUp">
    /// Whether upward reordering is permitted.
    /// </param>
    /// <param name="canMoveDown">
    /// Whether downward reordering is permitted.
    /// </param>
    /// <returns>
    /// Action bar element docked to the right of the row.
    /// </returns>
    private Element BuildRowActions(
        int index,
        int total,
        bool canRemove,
        bool canAdd,
        bool canMoveUp,
        bool canMoveDown
    )
    {
        if (_renderAction is not null)
        {
            NaiveDynamicInputActionContext ctx = new(
                index,
                total,
                canRemove,
                canAdd,
                canMoveUp,
                canMoveDown,
                insertAt => CreateAt(insertAt ?? index + 1),
                RemoveItemAt,
                delta => MoveItem(index, delta)
            );
            return new ContentControl
            {
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Content = _renderAction(ctx),
            };
        }

        return NaiveDynamicInputActionBuilder.BuildDefaultActions(
            _inputSize,
            _showSortButton,
            canRemove,
            canAdd,
            canMoveUp,
            canMoveDown,
            onRemove: () => RemoveItemAt(index),
            onAdd: () => CreateAt(index + 1),
            onMoveUp: () => MoveUp(index),
            onMoveDown: () => MoveDown(index)
        );
    }
}

/// <summary>
/// Strongly typed, NativeAOT-safe generic NaiveUI dynamic input matching web <c>n-dynamic-input</c> with
/// custom row templates (<see cref="RenderItem"/>), custom item factories (<see cref="OnCreate"/>),
/// optional up/down sorting (<see cref="ShowSortButton"/>), <see cref="MinCount"/>/<see cref="MaxCount"/> bounds,
/// and custom <see cref="RenderAction"/> slots.
/// </summary>
/// <typeparam name="TItem">
/// Strongly typed row data model.
/// </typeparam>
public class NaiveDynamicInput<TItem> : UserControl
{
    /// <summary>
    /// Vertical stack hosting custom rows or the empty-state dashed create button.
    /// </summary>
    private readonly StackPanel _rowsStack;

    /// <summary>
    /// Backing list of strongly typed row items.
    /// </summary>
    private readonly List<TItem> _items = [];

    /// <summary>
    /// Explicit custom empty-state button label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customCreateButtonText;

    /// <summary>
    /// Tracks whether this dynamic input is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Backing field for <see cref="MinCount"/>.
    /// </summary>
    private int _minCount;

    /// <summary>
    /// Backing field for <see cref="MaxCount"/>.
    /// </summary>
    private int _maxCount = int.MaxValue;

    /// <summary>
    /// Backing field for <see cref="ShowSortButton"/>.
    /// </summary>
    private bool _showSortButton;

    /// <summary>
    /// Backing field for <see cref="InputSize"/>.
    /// </summary>
    private NaiveSize _inputSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="RenderItem"/>.
    /// </summary>
    private Func<NaiveDynamicInputItemContext<TItem>, Element>? _renderItem;

    /// <summary>
    /// Backing field for <see cref="RenderAction"/>.
    /// </summary>
    private Func<NaiveDynamicInputActionContext, Element>? _renderAction;

    /// <summary>
    /// Occurs whenever items are added, removed, reordered, or updated via
    /// <see cref="NaiveDynamicInputItemContext{TItem}.UpdateValue"/>.
    /// </summary>
    public event Action<IReadOnlyList<TItem>>? ItemsChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDynamicInput{TItem}"/> class.
    /// </summary>
    public NaiveDynamicInput()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _rowsStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 10.0 };
        Content = _rowsStack;
        RebuildRows();
    }

    /// <summary>
    /// Gets the read-only list of current row items.
    /// </summary>
    public IReadOnlyList<TItem> Items => _items;

    /// <summary>
    /// Gets or sets the caption displayed on the empty-state dashed create button
    /// (defaults to <see cref="NaiveLocale.Add"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string CreateButtonText
    {
        get => _customCreateButtonText ?? NaiveI18n.Current.Add;
        set
        {
            _customCreateButtonText = string.IsNullOrEmpty(value) ? null : value;
            if (_items.Count == 0)
            {
                RebuildRows();
            }
        }
    }

    /// <summary>
    /// Gets or sets the minimum number of rows allowed.
    /// </summary>
    public int MinCount
    {
        get => _minCount;
        set
        {
            _minCount = Math.Max(0, value);
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets the maximum number of rows allowed.
    /// </summary>
    public int MaxCount
    {
        get => _maxCount;
        set
        {
            _maxCount = Math.Max(0, value);
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether each row displays circular up/down reorder buttons.
    /// </summary>
    public bool ShowSortButton
    {
        get => _showSortButton;
        set
        {
            if (_showSortButton == value)
            {
                return;
            }

            _showSortButton = value;
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets the NaiveUI size tier applied to default action buttons and the empty-state create button.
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
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets vertical spacing between consecutive rows in DIPs.
    /// </summary>
    public double RowSpacing
    {
        get => _rowsStack.Spacing;
        set => _rowsStack.Spacing = Math.Max(0.0, value);
    }

    /// <summary>
    /// Gets or sets the factory creating new <typeparamref name="TItem"/> instances when the user clicks <c>+</c>
    /// (matches NaiveUI <c>on-create</c>).
    /// </summary>
    public Func<int, TItem>? OnCreate { get; set; }

    /// <summary>
    /// Gets or sets an optional removal guard callback; return <c>false</c> to cancel removal.
    /// </summary>
    public Func<int, bool>? OnRemove { get; set; }

    /// <summary>
    /// Gets or sets the custom row editor renderer (matches NaiveUI <c>#default</c> slot).
    /// </summary>
    public Func<NaiveDynamicInputItemContext<TItem>, Element>? RenderItem
    {
        get => _renderItem;
        set
        {
            _renderItem = value;
            RebuildRows();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom row action slot renderer (matches NaiveUI <c>#action</c> slot).
    /// </summary>
    public Func<NaiveDynamicInputActionContext, Element>? RenderAction
    {
        get => _renderAction;
        set
        {
            _renderAction = value;
            RebuildRows();
        }
    }

    /// <summary>
    /// Replaces all items fluently.
    /// </summary>
    /// <param name="items">
    /// Initial row items.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> SetItems(IEnumerable<TItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        List<TItem> nextItems = [.. items];
        _items.Clear();
        _items.AddRange(nextItems);
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Configures <see cref="OnCreate"/> fluently.
    /// </summary>
    /// <param name="factory">
    /// Factory invoked with the insertion index.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> SetOnCreate(Func<int, TItem> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        OnCreate = factory;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderItem"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom row editor factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> SetRenderItem(
        Func<NaiveDynamicInputItemContext<TItem>, Element> renderer
    )
    {
        ArgumentNullException.ThrowIfNull(renderer);
        RenderItem = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderAction"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom row action slot factory.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> SetRenderAction(
        Func<NaiveDynamicInputActionContext, Element>? renderer
    )
    {
        RenderAction = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="ShowSortButton"/> fluently.
    /// </summary>
    /// <param name="show">
    /// Whether to display up/down sort buttons on each row.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> ShowSortButtons(bool show = true)
    {
        ShowSortButton = show;
        return this;
    }

    /// <summary>
    /// Configures <see cref="MinCount"/> and <see cref="MaxCount"/> fluently.
    /// </summary>
    /// <param name="minCount">
    /// Minimum row count.
    /// </param>
    /// <param name="maxCount">
    /// Maximum row count.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> SetRange(int minCount, int maxCount)
    {
        _minCount = Math.Max(0, minCount);
        _maxCount = Math.Max(_minCount, maxCount);
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> SetSize(NaiveSize size)
    {
        InputSize = size;
        return this;
    }

    /// <summary>
    /// Configures the disabled state fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable all interactions; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicInput{TItem}"/> instance.
    /// </returns>
    public NaiveDynamicInput<TItem> Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Appends or inserts a specific <paramref name="item"/> respecting <see cref="MaxCount"/>.
    /// </summary>
    /// <param name="item">
    /// Item to insert.
    /// </param>
    /// <param name="insertAt">
    /// Optional zero-based insertion index; appends when <c>null</c>.
    /// </param>
    public void AddItem(TItem item, int? insertAt = null)
    {
        if (_items.Count >= _maxCount)
        {
            return;
        }

        int idx = insertAt.HasValue ? Math.Clamp(insertAt.Value, 0, _items.Count) : _items.Count;
        _items.Insert(idx, item);
        RebuildRows();
        ItemsChanged?.Invoke(_items);
    }

    /// <summary>
    /// Creates and inserts a new item via <see cref="OnCreate"/> (or <c>default!</c> when unset).
    /// </summary>
    /// <param name="insertAt">
    /// Optional zero-based insertion index; appends when <c>null</c>.
    /// </param>
    public void CreateItemAt(int? insertAt = null)
    {
        if (_items.Count >= _maxCount)
        {
            return;
        }

        int idx = insertAt.HasValue ? Math.Clamp(insertAt.Value, 0, _items.Count) : _items.Count;
        TItem created = OnCreate is not null ? OnCreate(idx) : default!;
        _items.Insert(idx, created);
        RebuildRows();
        ItemsChanged?.Invoke(_items);
    }

    /// <summary>
    /// Removes the item at <paramref name="index"/> respecting <see cref="MinCount"/> and <see cref="OnRemove"/>.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void RemoveItemAt(int index)
    {
        if (_items.Count <= _minCount || index < 0 || index >= _items.Count)
        {
            return;
        }

        if (OnRemove is not null && !OnRemove(index))
        {
            return;
        }

        _items.RemoveAt(index);
        RebuildRows();
        ItemsChanged?.Invoke(_items);
    }

    /// <summary>
    /// Moves the item at <paramref name="index"/> by <paramref name="delta"/> positions.
    /// </summary>
    /// <param name="index">
    /// Current zero-based row index.
    /// </param>
    /// <param name="delta">
    /// Signed shift delta (<c>-1</c> up, <c>+1</c> down).
    /// </param>
    public void MoveItem(int index, int delta)
    {
        int target = index + delta;
        if (
            delta == 0
            || index < 0
            || index >= _items.Count
            || target < 0
            || target >= _items.Count
        )
        {
            return;
        }

        (_items[index], _items[target]) = (_items[target], _items[index]);
        RebuildRows();
        ItemsChanged?.Invoke(_items);
    }

    /// <summary>
    /// Moves the item at <paramref name="index"/> up by one position.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void MoveUp(int index) => MoveItem(index, -1);

    /// <summary>
    /// Moves the item at <paramref name="index"/> down by one position.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void MoveDown(int index) => MoveItem(index, 1);

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so the empty-state create button updates live.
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

            if (_items.Count == 0)
            {
                RebuildRows();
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
    /// Rebuilds the empty-state create button whenever the active locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _)
    {
        if (_items.Count == 0)
        {
            RebuildRows();
        }
    }

    /// <summary>
    /// Reconstructs all custom rows and action buttons.
    /// </summary>
    private void RebuildRows()
    {
        _rowsStack.Clear();
        bool enabled = IsEnabled;

        if (_items.Count == 0)
        {
            NaiveButton addEmptyBtn = new NaiveButton(CreateButtonText)
                .Dashed()
                .Block()
                .Size(_inputSize)
                .SetIcon(NaiveIconKind.Plus);
            addEmptyBtn.IsEnabled = enabled && _maxCount > 0;
            addEmptyBtn.Click += () => CreateItemAt(0);
            _rowsStack.Add(addEmptyBtn);
            return;
        }

        bool canRemove = enabled && _items.Count > _minCount;
        bool canAdd = enabled && _items.Count < _maxCount;

        for (int i = 0; i < _items.Count; i++)
        {
            int index = i;
            bool canMoveUp = enabled && index > 0;
            bool canMoveDown = enabled && index < _items.Count - 1;

            NaiveDynamicInputItemContext<TItem> itemCtx = new(index, _items[index], updated =>
            {
                if (index < _items.Count)
                {
                    _items[index] = updated;
                    ItemsChanged?.Invoke(_items);
                }
            });

            Element editor = _renderItem?.Invoke(itemCtx)
                ?? new NaiveText(_items[index]?.ToString() ?? string.Empty)
                {
                    VerticalAlignment = VerticalAlignment.Center,
                };

            Element actions;
            if (_renderAction is not null)
            {
                NaiveDynamicInputActionContext actionCtx = new(
                    index,
                    _items.Count,
                    canRemove,
                    canAdd,
                    canMoveUp,
                    canMoveDown,
                    insertAt => CreateItemAt(insertAt ?? index + 1),
                    RemoveItemAt,
                    delta => MoveItem(index, delta)
                );
                actions = new ContentControl
                {
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Content = _renderAction(actionCtx),
                };
            }
            else
            {
                actions = NaiveDynamicInputActionBuilder.BuildDefaultActions(
                    _inputSize,
                    _showSortButton,
                    canRemove,
                    canAdd,
                    canMoveUp,
                    canMoveDown,
                    onRemove: () => RemoveItemAt(index),
                    onAdd: () => CreateItemAt(index + 1),
                    onMoveUp: () => MoveUp(index),
                    onMoveDown: () => MoveDown(index)
                );
            }

            DockPanel row = new() { LastChildFill = true };
            DockPanel.SetDock(actions, Dock.Right);
            row.Add(actions);
            row.Add(editor);
            _rowsStack.Add(row);
        }
    }
}

/// <summary>
/// Shared helper constructing NaiveUI's joined pill-rounded <see cref="NaiveButtonGroup"/> row actions
/// (<c>-</c>, <c>+</c>, and optional <c>↑</c>/<c>↓</c>).
/// </summary>
internal static class NaiveDynamicInputActionBuilder
{
    /// <summary>
    /// Builds the joined horizontal <see cref="NaiveButtonGroup"/> aligned to the right of a dynamic input row,
    /// matching NaiveUI web <c>n-dynamic-input</c>.
    /// </summary>
    /// <param name="size">
    /// Row input size tier controlling button height and width.
    /// </param>
    /// <param name="showSortButtons">
    /// Whether to append Up and Down sort buttons to the group.
    /// </param>
    /// <param name="canRemove">
    /// Whether the Remove button is enabled.
    /// </param>
    /// <param name="canAdd">
    /// Whether the Add button is enabled.
    /// </param>
    /// <param name="canMoveUp">
    /// Whether the Move Up button is enabled.
    /// </param>
    /// <param name="canMoveDown">
    /// Whether the Move Down button is enabled.
    /// </param>
    /// <param name="onRemove">
    /// Click handler for Remove.
    /// </param>
    /// <param name="onAdd">
    /// Click handler for Add.
    /// </param>
    /// <param name="onMoveUp">
    /// Click handler for Move Up.
    /// </param>
    /// <param name="onMoveDown">
    /// Click handler for Move Down.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveButtonGroup"/>.
    /// </returns>
    internal static NaiveButtonGroup BuildDefaultActions(
        NaiveSize size,
        bool showSortButtons,
        bool canRemove,
        bool canAdd,
        bool canMoveUp,
        bool canMoveDown,
        Action onRemove,
        Action onAdd,
        Action onMoveUp,
        Action onMoveDown
    )
    {
        NaiveButtonGroup group = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
        };

        NaiveButton removeBtn = new NaiveButton().SetIcon(NaiveIconKind.Minus).Circle().Size(size);
        removeBtn.IsEnabled = canRemove;
        removeBtn.Click += onRemove;

        NaiveButton addBtn = new NaiveButton().SetIcon(NaiveIconKind.Plus).Circle().Size(size);
        addBtn.IsEnabled = canAdd;
        addBtn.Click += onAdd;

        group.Add(removeBtn);
        group.Add(addBtn);

        if (showSortButtons)
        {
            NaiveButton upBtn = new NaiveButton()
                .SetIcon(NaiveIconKind.ArrowUp)
                .Circle()
                .Size(size);
            upBtn.IsEnabled = canMoveUp;
            upBtn.Click += onMoveUp;

            NaiveButton downBtn = new NaiveButton()
                .SetIcon(NaiveIconKind.ArrowDown)
                .Circle()
                .Size(size);
            downBtn.IsEnabled = canMoveDown;
            downBtn.Click += onMoveDown;

            group.Add(upBtn);
            group.Add(downBtn);
        }

        return group;
    }
}

/// <summary>
/// Equal-width two-column layout panel hosting Key and Value <see cref="TextBox"/> editors in
/// <see cref="NaiveDynamicInputPreset.Pair"/> mode.
/// </summary>
internal sealed class NaiveDynamicInputPairPanel : Panel
{
    /// <summary>
    /// Left Key input element.
    /// </summary>
    private readonly Element _left;

    /// <summary>
    /// Right Value input element.
    /// </summary>
    private readonly Element _right;

    /// <summary>
    /// Horizontal gap between Key and Value inputs in DIPs.
    /// </summary>
    private readonly double _gap;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDynamicInputPairPanel"/> class.
    /// </summary>
    /// <param name="left">
    /// Key input element.
    /// </param>
    /// <param name="right">
    /// Value input element.
    /// </param>
    /// <param name="gap">
    /// Gap in DIPs between the two inputs.
    /// </param>
    internal NaiveDynamicInputPairPanel(Element left, Element right, double gap)
    {
        _left = left;
        _right = right;
        _gap = gap;
        Add(left);
        Add(right);
    }

    /// <summary>
    /// Measures both inputs at equal half-width.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired pair row dimensions in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double totalW = double.IsInfinity(availableSize.Width) ? 320.0 : availableSize.Width;
        double halfW = Math.Max(0.0, Math.Floor((totalW - _gap) * 0.5));
        double rightW = Math.Max(0.0, totalW - _gap - halfW);

        _left.Measure(new Size(halfW, availableSize.Height));
        _right.Measure(new Size(rightW, availableSize.Height));

        double h = Math.Max(_left.DesiredSize.Height, _right.DesiredSize.Height);
        return new Size(totalW, h);
    }

    /// <summary>
    /// Arranges both inputs side-by-side at equal width.
    /// </summary>
    /// <param name="bounds">
    /// Assigned content rectangle.
    /// </param>
    protected override void ArrangeContent(Rect bounds)
    {
        double leftW = Math.Max(0.0, Math.Floor((bounds.Width - _gap) * 0.5));
        double rightW = Math.Max(0.0, bounds.Width - _gap - leftW);

        _left.Arrange(new Rect(bounds.X, bounds.Y, leftW, bounds.Height));
        _right.Arrange(new Rect(bounds.X + leftW + _gap, bounds.Y, rightW, bounds.Height));
    }
}
