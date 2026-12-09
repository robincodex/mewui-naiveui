using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI dynamic row input list allowing users to add and remove text entries inline.
/// </summary>
/// <remarks>
/// Mirrors <c>数据录入/动态录入</c> from the Sketch design library with 34px input fields paired with circular <c>+</c> / <c>-</c> buttons.
/// </remarks>
public class NaiveDynamicInput : UserControl
{
    /// <summary>
    /// Vertical stack hosting all dynamic entry rows or the empty-state add button.
    /// </summary>
    private readonly StackPanel _rowsStack;

    /// <summary>
    /// Backing list of row text values.
    /// </summary>
    private readonly List<string> _values = [];

    /// <summary>
    /// Backing field for <see cref="Placeholder"/>.
    /// </summary>
    private string _placeholder = "Please enter value...";

    /// <summary>
    /// Backing field for <see cref="MinCount"/>.
    /// </summary>
    private int _minCount;

    /// <summary>
    /// Backing field for <see cref="MaxCount"/>.
    /// </summary>
    private int _maxCount = int.MaxValue;

    /// <summary>
    /// Occurs whenever rows are added, removed, or edited.
    /// </summary>
    public event Action<IReadOnlyList<string>>? ValuesChanged;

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
    /// Gets the read-only list of current entry values.
    /// </summary>
    public IReadOnlyList<string> Values => _values;

    /// <summary>
    /// Gets or sets placeholder text shown in empty row inputs.
    /// </summary>
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
            RebuildRows();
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
            _maxCount = Math.Max(1, value);
            RebuildRows();
        }
    }

    /// <summary>
    /// Replaces all entry values fluently.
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
        _values.Clear();
        _values.AddRange(values);
        RebuildRows();
        return this;
    }

    /// <summary>
    /// Appends or inserts a new entry row respecting <see cref="MaxCount"/>.
    /// </summary>
    /// <param name="value">
    /// Initial row value.
    /// </param>
    /// <param name="insertAt">
    /// Optional index at which to insert; appends at the end when <c>null</c>.
    /// </param>
    public void AddItem(string value = "", int? insertAt = null)
    {
        if (_values.Count >= _maxCount)
        {
            return;
        }

        if (insertAt.HasValue)
        {
            int idx = Math.Clamp(insertAt.Value, 0, _values.Count);
            _values.Insert(idx, value);
        }
        else
        {
            _values.Add(value);
        }

        RebuildRows();
        ValuesChanged?.Invoke(_values);
    }

    /// <summary>
    /// Removes the entry row at <paramref name="index"/> respecting <see cref="MinCount"/>.
    /// </summary>
    /// <param name="index">
    /// Zero-based row index.
    /// </param>
    public void RemoveItemAt(int index)
    {
        if (_values.Count <= _minCount || index < 0 || index >= _values.Count)
        {
            return;
        }

        _values.RemoveAt(index);
        RebuildRows();
        ValuesChanged?.Invoke(_values);
    }

    /// <summary>
    /// Reconstructs all visual input rows and add/remove circular icon buttons.
    /// </summary>
    private void RebuildRows()
    {
        _rowsStack.Clear();

        if (_values.Count == 0)
        {
            NaiveButton addEmptyBtn = new NaiveButton("Add Item")
                .Dashed()
                .SetIcon(NaiveIconKind.Plus);
            addEmptyBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            addEmptyBtn.Click += () => AddItem();
            _rowsStack.Add(addEmptyBtn);
            return;
        }

        bool canRemove = _values.Count > _minCount;
        bool canAdd = _values.Count < _maxCount;

        for (int i = 0; i < _values.Count; i++)
        {
            int index = i;
            DockPanel row = new() { LastChildFill = true };

            StackPanel actions = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8.0,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
            };

            NaiveButton removeBtn = new NaiveButton()
                .SetIcon(NaiveIconKind.Minus)
                .Circle()
                .Size(NaiveSize.Small);
            removeBtn.IsEnabled = canRemove;
            removeBtn.Click += () => RemoveItemAt(index);

            NaiveButton addBtn = new NaiveButton()
                .SetIcon(NaiveIconKind.Plus)
                .Circle()
                .Size(NaiveSize.Small);
            addBtn.IsEnabled = canAdd;
            addBtn.Click += () => AddItem(string.Empty, index + 1);

            actions.Add(removeBtn);
            actions.Add(addBtn);

            TextBox input = new()
            {
                Text = _values[index],
                Placeholder = _placeholder,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            input.TextChanged += text =>
            {
                if (index < _values.Count)
                {
                    _values[index] = text ?? string.Empty;
                    ValuesChanged?.Invoke(_values);
                }
            };

            DockPanel.SetDock(actions, Dock.Right);
            row.Add(actions);
            row.Add(input);
            _rowsStack.Add(row);
        }
    }
}
