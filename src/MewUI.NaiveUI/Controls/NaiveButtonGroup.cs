using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Joins adjacent <see cref="NaiveButton"/> controls horizontally or vertically with collapsed inner
/// borders, outer-only corner rounding, and Z-elevation rendering for hovered, focused, or active buttons,
/// matching NaiveUI <c>n-button-group</c>.
/// </summary>
public class NaiveButtonGroup : UserControl
{
    /// <summary>
    /// Internal stack panel arranging grouped buttons with 1px border overlap and Z-elevation paint ordering.
    /// </summary>
    private readonly NaiveGroupElevationStackPanel _stack;

    /// <summary>
    /// Ordered list of buttons owned by this group.
    /// </summary>
    private readonly List<NaiveButton> _buttons = [];

    /// <summary>
    /// Layout orientation (horizontal or vertical).
    /// </summary>
    private Orientation _orientation = Orientation.Horizontal;

    /// <summary>
    /// Optional uniform size applied to all buttons added to the group.
    /// </summary>
    private NaiveSize? _size;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveButtonGroup"/> class.
    /// </summary>
    /// <param name="orientation">
    /// Initial layout orientation (defaults to <see cref="Orientation.Horizontal"/>).
    /// </param>
    public NaiveButtonGroup(Orientation orientation = Orientation.Horizontal)
    {
        _orientation = orientation;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;

        _stack = new NaiveGroupElevationStackPanel { Orientation = orientation, Spacing = 0.0 };
        Content = _stack;
    }

    /// <summary>
    /// Gets or sets whether buttons join horizontally or vertically.
    /// </summary>
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation != value)
            {
                _orientation = value;
                _stack.Orientation = value;
                SyncChildEdges();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional <see cref="NaiveSize"/> propagated to all child buttons.
    /// </summary>
    public NaiveSize? ButtonSize
    {
        get => _size;
        set
        {
            if (_size != value)
            {
                _size = value;
                SyncChildEdges();
            }
        }
    }

    /// <summary>
    /// Gets the read-only list of buttons currently in this group.
    /// </summary>
    public IReadOnlyList<NaiveButton> Buttons => _buttons;

    /// <summary>
    /// Configures vertical stacking fluently.
    /// </summary>
    /// <returns>
    /// The current <see cref="NaiveButtonGroup"/> instance.
    /// </returns>
    public NaiveButtonGroup Vertical()
    {
        Orientation = Orientation.Vertical;
        return this;
    }

    /// <summary>
    /// Configures uniform <see cref="ButtonSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Size tier applied to all child buttons.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButtonGroup"/> instance.
    /// </returns>
    public NaiveButtonGroup Size(NaiveSize size)
    {
        ButtonSize = size;
        return this;
    }

    /// <summary>
    /// Appends a <see cref="NaiveButton"/> to the group and recalculates joined corner masks and border overlap.
    /// </summary>
    /// <param name="button">
    /// Button to add.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButtonGroup"/> instance.
    /// </returns>
    public NaiveButtonGroup Add(NaiveButton button)
    {
        ArgumentNullException.ThrowIfNull(button);
        _buttons.Add(button);
        _stack.Add(button);
        SyncChildEdges();
        return this;
    }

    /// <summary>
    /// Appends multiple <see cref="NaiveButton"/> instances fluently.
    /// </summary>
    /// <param name="buttons">
    /// Sequence of buttons to append.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveButtonGroup"/> instance.
    /// </returns>
    public NaiveButtonGroup AddRange(IEnumerable<NaiveButton> buttons)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        foreach (NaiveButton button in buttons)
        {
            ArgumentNullException.ThrowIfNull(button);
            _buttons.Add(button);
            _stack.Add(button);
        }

        SyncChildEdges();
        return this;
    }

    /// <summary>
    /// Removes all buttons from the group and restores standalone corner rounding on removed items.
    /// </summary>
    public void Clear()
    {
        foreach (NaiveButton button in _buttons)
        {
            button.SetGroupCornerMask(NaiveButton.ButtonCornerMask.All);
            button.Margin = new Thickness(0);
        }

        _buttons.Clear();
        _stack.Clear();
    }

    /// <summary>
    /// Synchronizes corner masks, -1px hairline overlap margins, alignment, and optional size across all grouped buttons.
    /// </summary>
    private void SyncChildEdges()
    {
        int count = _buttons.Count;
        bool isVertical = _orientation == Orientation.Vertical;

        for (int i = 0; i < count; i++)
        {
            NaiveButton btn = _buttons[i];
            if (_size.HasValue)
            {
                btn.ButtonSize = _size.Value;
            }

            if (isVertical)
            {
                btn.HorizontalAlignment = HorizontalAlignment.Stretch;
            }

            if (count == 1)
            {
                btn.SetGroupCornerMask(NaiveButton.ButtonCornerMask.All);
                btn.Margin = new Thickness(0);
                continue;
            }

            bool isFirst = i == 0;
            bool isLast = i == count - 1;

            NaiveButton.ButtonCornerMask mask = isVertical
                ? (
                    isFirst ? NaiveButton.ButtonCornerMask.Top
                    : isLast ? NaiveButton.ButtonCornerMask.Bottom
                    : NaiveButton.ButtonCornerMask.None
                )
                : (
                    isFirst ? NaiveButton.ButtonCornerMask.Left
                    : isLast ? NaiveButton.ButtonCornerMask.Right
                    : NaiveButton.ButtonCornerMask.None
                );

            btn.SetGroupCornerMask(mask);

            // Collapse adjacent 1px hairline borders by overlapping subsequent buttons by 1px along the flow axis.
            btn.Margin = isFirst
                ? new Thickness(0)
                : (isVertical ? new Thickness(0, -1, 0, 0) : new Thickness(-1, 0, 0, 0));
        }
    }
}
