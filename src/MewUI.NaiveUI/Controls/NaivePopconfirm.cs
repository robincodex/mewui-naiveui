using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI inline confirmation popover wrapping a trigger element and presenting Confirm/Cancel actions before executing.
/// </summary>
/// <remarks>
/// Mirrors <c>反馈/弹出确认</c> from the Sketch design library with a leading warning icon, prompt text,
/// and compact NaiveUI positive/negative buttons.
/// </remarks>
public class NaivePopconfirm : UserControl
{
    /// <summary>
    /// Currently mounted overlay host while the confirmation bubble is visible.
    /// </summary>
    private NaiveAnchoredOverlayBackdrop? _activeOverlay;

    /// <summary>
    /// Host window owning the active overlay.
    /// </summary>
    private Window? _hostWindow;

    /// <summary>
    /// Occurs when the user clicks the positive confirmation button.
    /// </summary>
    public event Action? Confirmed;

    /// <summary>
    /// Occurs when the user clicks Cancel or dismisses the confirmation bubble.
    /// </summary>
    public event Action? Cancelled;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopconfirm"/> class.
    /// </summary>
    public NaivePopconfirm()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePopconfirm"/> class wrapping a trigger button or control.
    /// </summary>
    /// <param name="target">
    /// Trigger control (such as a <see cref="NaiveButton"/>).
    /// </param>
    /// <param name="message">
    /// Confirmation question text.
    /// </param>
    public NaivePopconfirm(Element target, string message)
        : this()
    {
        Message = message;
        Target = target;
    }

    /// <summary>
    /// Gets or sets the wrapped trigger element.
    /// </summary>
    public Element? Target
    {
        get => Content;
        set
        {
            if (Content is Button oldBtn)
            {
                oldBtn.Click -= HandleTriggerClick;
            }

            Content = value;

            if (value is Button newBtn)
            {
                newBtn.Click += HandleTriggerClick;
            }
        }
    }

    /// <summary>
    /// Gets or sets the confirmation question text.
    /// </summary>
    public string Message { get; set; } = "Are you sure?";

    /// <summary>
    /// Gets or sets the semantic status accent for the icon and positive button (defaults to <see cref="NaiveStatus.Warning"/>).
    /// </summary>
    public NaiveStatus Status { get; set; } = NaiveStatus.Warning;

    /// <summary>
    /// Gets or sets the confirm button label.
    /// </summary>
    public string PositiveText { get; set; } = "Confirm";

    /// <summary>
    /// Gets or sets the cancel button label.
    /// </summary>
    public string NegativeText { get; set; } = "Cancel";

    /// <summary>
    /// Gets a value indicating whether the confirmation bubble is currently open.
    /// </summary>
    public bool IsOpen => _activeOverlay is not null;

    /// <summary>
    /// Opens the anchored confirmation bubble inside the owning <see cref="Window"/>'s <see cref="OverlayLayer"/>.
    /// </summary>
    /// <param name="explicitWindow">
    /// Optional explicit host window for headless tests.
    /// </param>
    public void Open(Window? explicitWindow = null)
    {
        if (IsOpen)
        {
            return;
        }

        Window? window = explicitWindow ?? NaiveOverlayAnchorHelper.FindWindow(this);
        if (window is null)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);

        // Prompt row with semantic status icon.
        StackPanel promptRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        promptRow.Add(
            new NaiveIcon(NaiveIcons.FromStatus(Status), 18.0).SetColor(
                palette.GetSemanticColor(Status)
            )
        );
        promptRow.Add(
            new TextBlock
            {
                Text = Message,
                FontSize = 14.0,
                Foreground = palette.Text1,
                MaxWidth = 260.0,
                TextWrapping = TextWrapping.Wrap,
            }
        );

        // Action row with Cancel and Confirm buttons.
        NaiveButton cancelBtn = new NaiveButton(NegativeText).Size(NaiveSize.Tiny);
        cancelBtn.Click += () =>
        {
            Close();
            Cancelled?.Invoke();
        };

        NaiveButtonType confirmType = Status switch
        {
            NaiveStatus.Error => NaiveButtonType.Error,
            NaiveStatus.Info => NaiveButtonType.Info,
            NaiveStatus.Warning => NaiveButtonType.Warning,
            _ => NaiveButtonType.Primary,
        };
        NaiveButton confirmBtn = new NaiveButton(PositiveText)
            .Type(confirmType)
            .Size(NaiveSize.Tiny);
        confirmBtn.Click += () =>
        {
            Close();
            Confirmed?.Invoke();
        };

        StackPanel actionRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        actionRow.Add(cancelBtn);
        actionRow.Add(confirmBtn);

        StackPanel body = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        body.Add(promptRow);
        body.Add(actionRow);

        NaivePopoverSurface surface = new(body, isTooltipStyle: false)
        {
            Margin = NaiveOverlayAnchorHelper.ComputeBelowMargin(window, this, 300.0, 96.0),
        };

        _activeOverlay = new NaiveAnchoredOverlayBackdrop(surface, () =>
        {
            Close();
            Cancelled?.Invoke();
        });
        _hostWindow = window;
        window.OverlayLayer.Add(_activeOverlay);
    }

    /// <summary>
    /// Closes the confirmation bubble if currently open.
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
    /// Opens the confirmation bubble when a non-button trigger control is clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Content is not Button && e.Button == MouseButton.Left)
        {
            HandleTriggerClick();
        }
    }

    /// <summary>
    /// Opens the anchored confirmation bubble when the trigger activates.
    /// </summary>
    private void HandleTriggerClick() => Open();
}
