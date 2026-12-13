using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents an action item or hairline divider inside a <see cref="NaiveDropdown"/> menu.
/// </summary>
/// <param name="Key">
/// Unique option identifier.
/// </param>
/// <param name="Label">
/// Display text.
/// </param>
/// <param name="Icon">
/// Optional leading vector icon.
/// </param>
/// <param name="Disabled">
/// Whether this option is disabled.
/// </param>
/// <param name="IsDivider">
/// When <c>true</c>, renders a horizontal divider line instead of a clickable option.
/// </param>
public sealed record NaiveDropdownOption(
    string Key,
    string Label,
    NaiveIconKind Icon = NaiveIconKind.None,
    bool Disabled = false,
    bool IsDivider = false
)
{
    /// <summary>
    /// Creates a separator divider option for dropdown menus.
    /// </summary>
    /// <returns>
    /// A divider <see cref="NaiveDropdownOption"/>.
    /// </returns>
    public static NaiveDropdownOption Divider() =>
        new("__divider__", string.Empty, IsDivider: true);
}

/// <summary>
/// Floating menu list renderer hosted inside <see cref="NaiveDropdown"/>'s overlay surface.
/// </summary>
internal sealed class NaiveDropdownMenuList : Control
{
    /// <summary>
    /// Standard dropdown item row height in DIPs from Sketch (<c>34px</c>).
    /// </summary>
    private const double ItemHeight = 34.0;

    /// <summary>
    /// Divider row height in DIPs.
    /// </summary>
    private const double DividerHeight = 9.0;

    /// <summary>
    /// Options rendered by this menu list.
    /// </summary>
    private readonly IReadOnlyList<NaiveDropdownOption> _options;

    /// <summary>
    /// Selection callback invoked when an enabled item is clicked.
    /// </summary>
    private readonly Action<NaiveDropdownOption> _onSelect;

    /// <summary>
    /// Cached local hit rectangles aligned with <see cref="_options"/>.
    /// </summary>
    private readonly List<Rect> _itemRects = [];

    /// <summary>
    /// Currently hovered option index, or <c>-1</c>.
    /// </summary>
    private int _hoveredIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDropdownMenuList"/> class.
    /// </summary>
    /// <param name="options">
    /// Dropdown options to display.
    /// </param>
    /// <param name="onSelect">
    /// Callback invoked on item selection.
    /// </param>
    internal NaiveDropdownMenuList(
        IReadOnlyList<NaiveDropdownOption> options,
        Action<NaiveDropdownOption> onSelect
    )
    {
        _options = options;
        _onSelect = onSelect;
        FontSize = 14.0;
    }

    /// <summary>
    /// Measures menu dimensions across all options, icons, and dividers.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired menu size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        double maxWidth = 148.0;
        double totalHeight = 0;

        foreach (NaiveDropdownOption opt in _options)
        {
            if (opt.IsDivider)
            {
                totalHeight += DividerHeight;
                continue;
            }

            totalHeight += ItemHeight;
            double textWidth;
            try
            {
                Size textSize = MeasureEngineText(
                    opt.Label.AsSpan(),
                    double.PositiveInfinity,
                    TextWrapping.NoWrap,
                    transient: true
                );
                textWidth = Math.Ceiling(textSize.Width);
            }
            catch (InvalidOperationException)
            {
                textWidth = opt.Label.Length * 8.5;
            }

            double iconExtra = opt.Icon != NaiveIconKind.None ? 22.0 : 0.0;
            maxWidth = Math.Max(maxWidth, textWidth + iconExtra + 28.0);
        }

        return new Size(maxWidth, Math.Max(ItemHeight, totalHeight));
    }

    /// <summary>
    /// Renders dropdown items, leading icons, hover pills, and divider lines.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        _itemRects.Clear();
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double cursorY = 0;

        for (int i = 0; i < _options.Count; i++)
        {
            NaiveDropdownOption opt = _options[i];
            if (opt.IsDivider)
            {
                _itemRects.Add(default);
                double lineY = Bounds.Y + cursorY + DividerHeight * 0.5;
                context.DrawLine(
                    new Point(Bounds.X, lineY),
                    new Point(Bounds.X + Bounds.Width, lineY),
                    palette.Divider,
                    1.0,
                    pixelSnap: true
                );
                cursorY += DividerHeight;
                continue;
            }

            Rect localRect = new(0, cursorY, Bounds.Width, ItemHeight);
            Rect drawRect = new(Bounds.X, Bounds.Y + cursorY, Bounds.Width, ItemHeight);
            _itemRects.Add(localRect);

            if (i == _hoveredIndex && !opt.Disabled)
            {
                context.FillRoundedRectangle(drawRect, 3.0, 3.0, palette.HoverBackground);
            }

            Color fg = opt.Disabled ? palette.TextDisabled : palette.Text2;
            double textX = drawRect.X + 10.0;

            if (opt.Icon != NaiveIconKind.None)
            {
                Rect iconRect = new(textX, drawRect.Y + (ItemHeight - 15.0) * 0.5, 15.0, 15.0);
                NaiveIcons.Draw(context, opt.Icon, iconRect, fg);
                textX += 22.0;
            }

            Rect textRect = new(
                textX,
                drawRect.Y,
                Math.Max(0, drawRect.X + drawRect.Width - textX - 10.0),
                ItemHeight
            );
            DrawEngineText(
                context,
                opt.Label.AsSpan(),
                textRect,
                fg,
                TextAlignment.Left,
                TextAlignment.Center,
                TextWrapping.NoWrap,
                TextTrimming.CharacterEllipsis,
                owner: this,
                transient: true
            );

            cursorY += ItemHeight;
        }
    }

    /// <summary>
    /// Updates hovered option index and hand cursor feedback.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitTestOption(e.GetPosition(this));
        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            Cursor = hit >= 0 && !_options[hit].Disabled ? CursorType.Hand : null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Clears hover state when pointer exits the menu list.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            Cursor = null;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Selects the clicked enabled option.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left)
        {
            return;
        }

        int hit = HitTestOption(e.GetPosition(this));
        if (hit >= 0 && !_options[hit].Disabled && !_options[hit].IsDivider)
        {
            e.Handled = true;
            _onSelect(_options[hit]);
        }
    }

    /// <summary>
    /// Locates the option index containing <paramref name="localPos"/>, or <c>-1</c>.
    /// </summary>
    /// <param name="localPos">
    /// Pointer coordinates relative to this list.
    /// </param>
    /// <returns>
    /// Matching option index or <c>-1</c>.
    /// </returns>
    private int HitTestOption(Point localPos)
    {
        for (int i = 0; i < _itemRects.Count; i++)
        {
            if (_itemRects[i].Width > 0 && _itemRects[i].Contains(localPos))
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>
/// NaiveUI dropdown menu trigger hosting an anchored floating option list in <see cref="OverlayLayer"/>.
/// </summary>
/// <remarks>
/// Mirrors <c>通用/下拉菜单</c> from the Sketch design library with icons, dividers, disabled items, and outside-click dismissal.
/// </remarks>
public class NaiveDropdown : UserControl
{
    /// <summary>
    /// Configured menu options.
    /// </summary>
    private readonly List<NaiveDropdownOption> _options = [];

    /// <summary>
    /// Active overlay host while the dropdown menu is open.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Owner window currently displaying the overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Occurs when the user selects a dropdown option.
    /// </summary>
    public event Action<NaiveDropdownOption>? OptionSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDropdown"/> class.
    /// </summary>
    public NaiveDropdown()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDropdown"/> class wrapping a trigger control.
    /// </summary>
    /// <param name="target">
    /// Trigger control (such as a <see cref="NaiveButton"/>).
    /// </param>
    public NaiveDropdown(Element target)
        : this()
    {
        Target = target;
    }

    /// <summary>
    /// Gets the read-only list of dropdown options.
    /// </summary>
    public IReadOnlyList<NaiveDropdownOption> Options => _options;

    /// <summary>
    /// Gets a value indicating whether the dropdown menu is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Gets or sets the trigger element that opens the dropdown menu.
    /// </summary>
    public Element? Target
    {
        get => Content;
        set
        {
            if (Content is Button oldBtn)
            {
                oldBtn.Click -= Toggle;
            }

            Content = value;

            if (value is Button newBtn)
            {
                newBtn.Click += Toggle;
            }
        }
    }

    /// <summary>
    /// Appends a dropdown option fluently.
    /// </summary>
    /// <param name="key">
    /// Option key.
    /// </param>
    /// <param name="label">
    /// Display text.
    /// </param>
    /// <param name="icon">
    /// Optional leading icon.
    /// </param>
    /// <param name="disabled">
    /// Whether the option is disabled.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDropdown"/> instance.
    /// </returns>
    public NaiveDropdown AddOption(
        string key,
        string label,
        NaiveIconKind icon = NaiveIconKind.None,
        bool disabled = false
    )
    {
        _options.Add(new NaiveDropdownOption(key, label, icon, disabled));
        return this;
    }

    /// <summary>
    /// Appends a hairline divider fluently.
    /// </summary>
    /// <returns>
    /// The current <see cref="NaiveDropdown"/> instance.
    /// </returns>
    public NaiveDropdown AddDivider()
    {
        _options.Add(NaiveDropdownOption.Divider());
        return this;
    }

    /// <summary>
    /// Opens the dropdown menu anchored below this trigger in the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window for headless tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen || _options.Count == 0)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        NaiveDropdownMenuList list = new(_options, option =>
        {
            Close();
            OptionSelected?.Invoke(option);
        });

        double estimatedHeight = _options.Sum(o => o.IsDivider ? 9.0 : 34.0) + 12.0;
        NaivePopoverSurface surface = new(list, isTooltipStyle: false)
        {
            Padding = new Thickness(5, 5, 5, 5),
            Margin = NaiveOverlayAnchorHelper.ComputeBelowMargin(
                window,
                this,
                200.0,
                estimatedHeight
            ),
        };

        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, Close);
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);
    }

    /// <summary>
    /// Closes the dropdown menu if currently open.
    /// </summary>
    public void Close()
    {
        if (_activeOverlay is null)
        {
            return;
        }

        _hostWindow?.OverlayLayer.Remove(_activeOverlay);
        _activeOverlay = null;
        _hostWindow = null;
    }

    /// <summary>
    /// Toggles the dropdown menu between open and closed states.
    /// </summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// Closes any open dropdown overlay when this trigger is detached from its visual tree.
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
        if (newRoot is null)
        {
            Close();
        }
    }

    /// <summary>
    /// Ensures any open dropdown overlay is removed on disposal.
    /// </summary>
    protected override void OnDispose()
    {
        Close();
        base.OnDispose();
    }

    /// <summary>
    /// Toggles the dropdown when a non-button trigger element is clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Content is not Button && e.Button == MouseButton.Left)
        {
            Toggle();
        }
    }
}
