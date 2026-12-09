# Feedback & Overlay Controls

All controls live in `MewUI.NaiveUI.Controls`. Overlay components mount into `Window.OverlayLayer` unless native `DialogWindow` mode is explicitly requested.

## Inline Feedback

### `NaiveAlert`

```csharp
var alert = new NaiveAlert(
    title: "Update Available",
    message: "Restart the application to apply the latest changes.",
    status: NaiveStatus.Info // Default, Info, Success, Warning, Error
)
    .WithIcon(true)
    .Closable();

alert.Closed += () => { /* alert auto-hides itself before invoking Closed */ };
```

### `NaiveSpin`

Replicates NaiveUI's `<n-spin>` Material breathing arc spinner (`1568.235ms` outer rotation + `1333ms` cubic-bezier expand/contract arc) in both standalone and content-wrapping overlay modes.

```csharp
// Standalone spinner (Small=28px, Medium=34px, Large=40px, or numeric px)
var spin = new NaiveSpin()
    .SetSize(NaiveSize.Medium)
    .SetDescription("Loading...")
    .SetStroke(Color.FromHex("#18A058"))
    .SetStrokeWidth(3.5);

// Content overlay mode (masks & blocks clicks while Show == true)
var containerSpin = new NaiveSpin(
    content: new NaiveCard("Orders").Body(new NaiveText("Order rows...")),
    show: true,
    description: "Syncing..."
);

// Toggle loading mask dynamically
containerSpin.Show = false;
```

### `NaiveProgress`

Supports horizontal linear bars (`Outside`, `Inside`, or `None` indicator) and circular rings (`NaiveProgressType.Circle`).

```csharp
// Linear bar with outside indicator (shows semantic icon for Success/Warning/Error)
var line = new NaiveProgress(64.0, NaiveStatus.Default)
    .SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Outside);

// Linear bar with inside percentage label
var inside = new NaiveProgress(80.0, NaiveStatus.Success)
    .SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside);

// Circular ring (120px default diameter)
var circle = new NaiveProgress(72.0, NaiveStatus.Warning)
    .SetType(NaiveProgressType.Circle);
```

### `NaiveResult`

Supports semantic statuses (`Info`, `Success`, `Warning`, `Error`) and HTTP presets (`Http403`, `Http404`, `Http500`).

```csharp
var result = new NaiveResult(
    NaiveResultStatus.Http404,
    "404 Not Found",
    "The page you requested does not exist."
).SetFooter(new NaiveButton("Back Home").Type(NaiveButtonType.Primary));
```

---

## Global & Window Overlays

### `NaiveMessage`

Top-centered floating toast stack inside `window.OverlayLayer` with auto-dismissal via `DispatcherTimer`.

```csharp
NaiveMessage.Info(window, "Settings saved.");
NaiveMessage.Success(window, "Build succeeded!", durationMs: 3000, closable: true);
NaiveMessage.Warning(window, "Quota almost reached.");
NaiveMessage.Error(window, "Network request failed.");

// Persistent spinning loading toast dismissed programmatically
NaiveMessageHandle loading = NaiveMessage.Loading(window, "Syncing...", durationMs: 0);
// Later:
loading.Close();
```

### `NaiveNotification`

Rich 365px corner notification cards stacked independently across `TopRight`, `TopLeft`, `BottomRight`, and `BottomLeft`.

```csharp
NaiveNotificationHandle handle = NaiveNotification.Create(
    window,
    title: "Deployment Complete",
    content: "All net8.0 and net10.0 artifacts published cleanly.",
    status: NaiveStatus.Success,
    meta: "Just now",
    placement: NaiveNotificationPlacement.TopRight,
    durationMs: 4500 // 0 = persistent until user closes
);
```

### `NaiveModal`

Supports both in-window `OverlayLayer` mode (default, with translucent scrim, click-outside dismissal, and Escape key) and native OS modal window mode (`NaiveModalMode.DialogWindow` via `Window.ShowDialogAsync`).

```csharp
// Quick confirmation dialog
bool confirmed = await NaiveModal.ConfirmAsync(
    owner: window,
    title: "Delete Workspace?",
    message: "This action cannot be undone.",
    status: NaiveStatus.Error,
    positiveText: "Delete",
    negativeText: "Cancel",
    mode: NaiveModalMode.Overlay // or NaiveModalMode.DialogWindow
);

// Custom body modal
bool accepted = await NaiveModal.ShowAsync(
    window,
    new NaiveModalOptions
    {
        Title = "Edit Profile",
        Content = new TextBox { Placeholder = "Display name" },
        PositiveText = "Save",
        NegativeText = "Cancel",
        MaskClosable = true,
        Width = 520.0,
    }
);
```

### `NaiveDrawer`

Edge-docked slide-over panel (`Right`, `Left`, `Top`, `Bottom`) with scrollable body and optional footer.

```csharp
NaiveDrawerHandle? drawer = null;

var closeBtn = new NaiveButton("Close").Size(NaiveSize.Small);
closeBtn.Click += () => drawer?.Close();

drawer = NaiveDrawer.Show(
    window,
    new NaiveDrawerOptions
    {
        Title = "Inspector",
        Placement = NaiveDrawerPlacement.Right,
        Size = 380.0,
        Content = new NaiveText("Drawer body content"),
        Footer = closeBtn,
        MaskClosable = true,
    }
);

await drawer.ClosedTask;
```

### `NaivePopover` & `NaivePopconfirm`

Anchored floating bubbles wrapping a trigger button or element.

```csharp
// Click popover
var popover = new NaivePopover(
    target: new NaiveButton("Details").Secondary(),
    text: "Click outside or press Escape to dismiss.",
    trigger: NaivePopoverTrigger.Click
);

// Hover dark tooltip
var tooltip = new NaivePopover(
    target: new NaiveButton("Hover Me").Dashed(),
    text: "Compact dark NaiveUI tooltip",
    trigger: NaivePopoverTrigger.Hover
).TooltipStyle();

// Inline confirmation bubble
var popconfirm = new NaivePopconfirm(
    target: new NaiveButton("Delete").Type(NaiveButtonType.Error).Secondary(),
    message: "Permanently delete this item?"
)
{
    Status = NaiveStatus.Error,
    PositiveText = "Delete",
    NegativeText = "Cancel",
};
popconfirm.Confirmed += () => { /* execute delete */ };
popconfirm.Cancelled += () => { /* cancelled */ };
```
