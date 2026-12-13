# Feedback & Overlay Controls

All controls live in `MewUI.NaiveUI.Controls`. Overlay components mount into `Window.OverlayLayer` unless native `DialogWindow` mode is explicitly requested.

## Inline Feedback

### `NaiveAlert`

Supports semantic statuses, smooth VSync dismiss fade/collapse (`AnimateClose`), `BeforeClose` cancel guards, `AfterLeave`, `Restore()`, `Bordered(bool)`, and custom `#header` / `#icon` / body slots.

```csharp
var alert = new NaiveAlert(
    title: "Update Available",
    message: "Restart the application to apply the latest changes.",
    status: NaiveStatus.Info // Default, Info, Success, Warning, Error
)
    .WithIcon(true)
    .Bordered(true)
    .Closable();

alert.BeforeClose = () => true; // return false to abort close
alert.Closed += () => { /* dismissal triggered */ };
alert.AfterLeave += () => { /* fade/collapse animation finished */ };
alert.Restore(); // re-show after closing
```

### `NaiveSkeleton`

VSync breathing placeholder skeletons matching `<n-skeleton>` for multi-line text (auto-shortening the trailing line to 60%), circles, pills (`Round`), sharp rectangles (`Sharp`), repeated rows, and static/custom color overrides.

```csharp
var textLines = new NaiveSkeleton().SetText().SetRepeat(3);
var avatarSk  = new NaiveSkeleton().SetCircle().SetSize(48.0);
var pillSk    = new NaiveSkeleton().SetRound().SetSize(140.0, 34.0);
var staticSk  = new NaiveSkeleton().SetSharp().SetAnimated(false).SetSize(200.0, 24.0);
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

Supports horizontal linear bars (`Outside`, `Inside`, or `None` indicator, plus VSync `Processing` shimmer), circular rings (`Circle`), open-bottom dashboard gauges (`Dashboard` with `GapDegree`/`GapOffsetDegree`), concentric `MultipleCircle` rings, custom colors/radii, `Unit`, and `FormatIndicator`.

```csharp
// Linear bar with animated processing shimmer
var processing = new NaiveProgress(64.0, NaiveStatus.Info)
    .SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside)
    .SetProcessing(true);

// Open-bottom dashboard gauge
var dashboard = new NaiveProgress(75.0, NaiveStatus.Primary)
    .SetType(NaiveProgressType.Dashboard)
    .SetGap(gapDegree: 75.0);

// Concentric multiple-circle rings
var multi = new NaiveProgress()
    .SetMultipleCircles([85.0, 65.0, 45.0])
    .SetCircleMetrics(140.0, 7.0)
    .SetFormatIndicator(_ => "3 Rings");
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

### `NaivePopover`, `NaiveTooltip` & `NaivePopconfirm`

Anchored floating bubbles with directional pointer arrows (`ShowArrow = true` by default) pointing directly at the trigger control, exact post-layout 12-way placement (`NaivePopoverPlacement`) with automatic viewport-edge flipping, Click / Hover / Focus / Manual triggers, and hover delay / `KeepAliveOnHover` support.

```csharp
// Click / Hover / Focus / Manual popover with directional arrow
var popover = new NaivePopover(
    target: new NaiveButton("Details").Secondary(),
    text: "Click outside or press Escape to dismiss.",
    trigger: NaivePopoverTrigger.Click
)
    .SetPlacement(NaivePopoverPlacement.TopStart) // 12 placements
    .SetShowArrow(true);

// Dedicated dark tooltip (defaults: Hover, Top, ShowArrow = true, Delay = 100ms, KeepAliveOnHover = true)
var tooltip = new NaiveTooltip(
    target: new NaiveButton("Hover Me").Dashed(),
    text: "Compact dark NaiveUI tooltip with arrow",
    placement: NaivePopoverPlacement.Top,
    trigger: NaivePopoverTrigger.Hover
)
    .SetHoverTiming(delayMs: 100, durationMs: 100)
    .SetShowArrow(true);

// Inline confirmation bubble with directional arrow, exact placement, and custom slots
var popconfirm = new NaivePopconfirm(
    target: new NaiveButton("Delete").Type(NaiveButtonType.Error).Secondary(),
    message: "Permanently delete this item?"
)
    .SetStatus(NaiveStatus.Error)
    .SetPlacement(NaivePopconfirmPlacement.Top) // Top, Bottom, Left, Right (auto-flips)
    .SetShowArrow(true)
    .SetPositiveText("Delete")
    .SetNegativeText("Cancel"); // set null to hide button
popconfirm.BeforeConfirm = () => true;
popconfirm.Confirmed += () => { /* execute delete */ };
popconfirm.Cancelled += () => { /* cancelled */ };
```
