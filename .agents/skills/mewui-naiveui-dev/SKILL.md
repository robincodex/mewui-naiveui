---
name: mewui-naiveui-dev
description: Engineering playbook and hard-won lessons for developing, styling, animating, debugging, and visually verifying controls and themes inside the MewUI.NaiveUI repository on Aprillz.MewUI 0.22+. Read before adding, modifying, or troubleshooting any Naive* control, stylesheet, theme hook, or Gallery showcase.
---

# MewUI.NaiveUI Contributor & Component Development Playbook

Use this skill whenever developing, refactoring, styling, animating, or debugging components inside `E:\github\native-ui-mewui` (`src/MewUI.NaiveUI`, `samples/MewUI.NaiveUI.Gallery`, `tests/MewUI.NaiveUI.Tests`).

> For **consuming** `MewUI.NaiveUI` APIs in an application, see the companion consumer skill [mewui-naiveui](../mewui-naiveui/SKILL.md).

## Non-Negotiable Architecture & Rendering Rules

1. **NEVER mutate `MewProperty` (`FontSize`, `FontWeight`, `FontFamily`, `Padding`, etc.) inside `OnRender` or `MeasureContent`**:
   - Assigning `FontWeight = ...` or `FontSize = ...` inside `OnRender` invokes `InvalidateMeasure()` on every frame, forcing MewUI's non-continuous Win32 message pump into an uncapped **2000+ FPS / 160% CPU** infinite loop.
   - Always render multi-weight or multi-size text with **`NaiveTextDrawing.Draw(...)`** and **`NaiveTextDrawing.Measure(...)`** (`src/MewUI.NaiveUI/Controls/NaiveTextDrawing.cs`), which derive an immutable `TextRunStyle` via `ITextEngine` + `ITextRenderContext` with zero layout invalidation.
2. **Guard `GetGraphicsFactory()` in `MeasureContent` for headless unit tests**:
   - In xUnit tests without a registered graphics backend, `GetGraphicsFactory()` throws `InvalidOperationException`.
   - Wrap text measurement inside a helper that catches `InvalidOperationException` and falls back to `text.Length * fontSize * 0.65`.
3. **Clear inherited stylesheet defaults when subclassing built-in MewUI controls**:
   - Subclasses like `NaiveButton : Button` inherit `Button`'s stylesheet `MinHeight = 34`, `Padding`, etc., silently inflating `Tiny (22px)` / `Small (28px)` buttons into tall vertical rectangles.
   - Explicitly reset `MinWidth = 0; MinHeight = 0; Padding = new Thickness(0); VerticalAlignment = VerticalAlignment.Center;` in the derived control's constructor.
   - Pure icon buttons (`hasIcon && !hasText`) MUST measure as `1:1` squares (`new Size(height, height)`), and top-right close buttons in `DockPanel` headers MUST set `VerticalAlignment = Center` or `Top` (never default `Stretch`).
4. **Keep `ThemeSeed.ControlBackground` 100% opaque (`A == 255`)**:
   - MewUI derives `BuiltInStyles.ComboBoxPopup`, `ListBox`, and `ContextMenu` popup surfaces from `ThemeSeed.ControlBackground`. Translucent Dark Mode input tokens (`rgba(255,255,255,0.1)`, `A = 26`) make dropdown menus 90% transparent and break zebra striping.
   - Keep `ThemeSeed.ControlBackground` opaque (`#242429` in Dark Mode) and explicitly define `BuiltInStyles.ComboBoxPopup`, `ListBox`, and `ContextMenu` in `NaiveStyleSheetBuilder` with opaque `PopoverBackground` and `ZebraStriping = false`.
5. **Respect MewUI's retained persistent surface on Light/Dark switches**:
   - Never mutate `ThemeManager.Default*` once `Application.IsRunning == true` (throws `InvalidOperationException`).
   - Never assign local `window.Background = ...` during runtime theme switches; let `Window.EffectiveOpaqueBackground` track `ThemeSeed`, and rely on `NaiveTheme.ForceFullRetainedRepaint(window)` (one-shot zero-alpha overlay sentinel) to clear untouched margins/padding across the full retained surface.
6. **Use `AnimationClock`, never `DispatcherTimer(16ms)`, for smooth UI motion**:
   - Windows OS timers quantize to 15.625ms ticks (a 16ms timer drops to ~32 FPS). MewUI's `AnimationClock` syncs directly to the VSync render loop (60Hz/120Hz).
   - Match NaiveUI's canonical CSS curves via `Easing.CubicBezier`:
     - Standard (Switch, Button loading slot, Card hover): `(0.4, 0.0, 0.2, 1.0)`
     - Enter (Drawer, Message, Notification, Button wave): `(0.0, 0.0, 0.2, 1.0)`
     - Leave (Drawer, Message, Notification): `(0.4, 0.0, 1.0, 1.0)`
   - Always short-circuit animations synchronously when `!Application.IsRunning || !_isAttached` so unit tests stay deterministic, and stop/unsubscribe all clocks in both `OnVisualRootChanged(..., null)` and `OnDispose()`.
7. **Coordinate, Detach & Clipping Discipline**:
   - `OnRender` draws in window/surface coordinates (`Bounds`), while `e.GetPosition(this)` returns local `(0, 0)`-relative coordinates.
   - **NEVER call `e.GetPosition(this)` after `base.OnMouseUp(e)` or any `Click`/event callback that may remove the control from `Window.OverlayLayer`** — calling `GetPosition` on a detached control crashes with `InvalidOperationException: The visual is not connected to a window.` Always sample `e.GetPosition(this)` *before* `base.OnMouseUp(e)` and re-check `_isAttached` afterward.
   - MewUI `Control` does not clip to `Bounds` by default — wrap full-bleed decorative graphics in `context.Save(); context.SetClip(Bounds); ... context.Restore();`, and inset bordered containers with full-bleed sub-surfaces (`NaiveCard` Cover/Action) by `1px` so children never paint over the 1px hairline border.
   - Use `PathGeometry` (`MoveTo`/`LineTo`/`Arc`/`Close`) whenever selective per-corner rounding is needed (`NaiveButtonGroup`, `NaiveCard` bottom Action bar).
8. **Input Padding, Chromeless Inner Inputs & Native OS Dialogs**:
   - Always configure `Control.PaddingProperty` in both `CreateInputStyle<TControl>` and `CreateValidationInputStyle`; pill-rounded inputs (`NaiveRound`) need extra horizontal padding (`12–20px`) so the caret clears the rounded end arcs.
   - Composite controls hosting an editable `TextBox` inside a custom NaiveUI frame (`NaiveAutoComplete`, `NaiveCascader` filter box) MUST use `StyleName = NaiveStyleNames.InputBare` so the inner `TextBox` never paints a double border or secondary focus ring.
   - Native OS modal dialogs (`Window.ShowDialogAsync`) must suppress inner card `DrawBoxShadow`, fill flat edge-to-edge, dock footer buttons at the bottom, and use `WindowSize.FitContentHeight(width, maxHeight)` to avoid bottom blank space and inner-shadow artifacts.
9. **Structural Hairline Dividers, Icon Proportions & Contrast**:
   - Standalone `NaiveDivider` defaults to `16px` height (`9px` vertical width); ALWAYS set explicit `Height = 1.0` (or `Width = 1.0`) for structural dividers inside cards, drawers, transfer panes, and cascader columns to eliminate unintended 8px gaps.
   - Built-in `NaiveIcons` use a `24×24` viewBox with `[2, 22]` circles (`83%`) and `[6, 18]` close strokes (`50%`) — size icon boxes generously (`15/18/20px` for tags, `12/13/15px` for close `×`) so glyph weight matches text cap height.
   - Never assume `palette.PrimaryText` (`#000000` in Dark Mode) works on arbitrary saturated badge/avatar backgrounds — compute perceived luminance (`0.299*R + 0.587*G + 0.114*B > 165`) to pick dark vs white foreground automatically.
10. **Floating Popup `ScrollViewer`s, Non-Blocking Input Overlays & Stateless Picker Columns**:
    - Never hardcode `ScrollViewer.Height` or toggle `VerticalScroll = ScrollMode.Disabled` from an estimated row height; always keep `VerticalScroll = ScrollMode.Auto`, use `MaxHeight` clamped to remaining window space (with upward/downward flip), and set `HorizontalAlignment = HorizontalAlignment.Stretch` on the inner list so scrollbars never clip bottom items or overlap right-edge badges.
    - When auto-scrolling a newly added overlay `ScrollViewer` (e.g., centering the active `12:30:00` in `NaiveTimePicker`), invoke `window.PerformLayout()` before `SetScrollOffsets(...)` so `ExtentHeight` is computed instead of clamping to `0`.
    - Input-driven popups (`NaiveAutoComplete`) where users continue typing must mount directly in `Window.OverlayLayer` without a click-blocking backdrop, use `Focusable = false` on popup items/clear buttons, and **defer both `Close()` AND public `InputBlurred` notifications** via `Dispatcher.BeginInvoke` whenever a popup is open so in-flight menu `OnMouseDown` / `OptionSelected` runs before any host unmounts the control.
    - Inside overlay controls, guard `e.GetPosition(this)` with `NaiveOverlayAnchorHelper.FindWindow(this) is null` — **NEVER** `FindVisualRoot() is not Window` (elements inside `Window.OverlayLayer` resolve `FindVisualRoot()` to `OverlayLayer`, silently swallowing all clicks!).
    - Never build scrollable picker/cascader columns from `NaiveButton` lists (focus/hover state leaks leave multiple stale gray pills); build dedicated stateless `Focusable = false` `Control`s using `NaiveTextDrawing`, use `NaiveIconKind.ArrowRight` with centered pair text for date-range inputs, start ISO `Week` calendars on Monday, and wire every form-entry control into `NaiveFormItem.SetValidationError`.
11. **Nested Overlays, Inline Editor Focus Layout, `UserControl` Hit-Testing & Vertical Dividers**:
    - Hosting a child popup trigger (e.g., `NaiveTimePicker` inside `NaiveDatePickerCompositePanel`) works cleanly in `Window.OverlayLayer` (higher Z-order), provided the parent calls `CloseNestedPopups()` in `Close()` and `OnDispose()`.
    - When dynamically inserting an inline editor that opens an anchored popup on focus (e.g., `NaiveAutoComplete` inside `NaiveDynamicTags`), call `NaiveOverlayAnchorHelper.FindWindow(this)?.PerformLayout()` **before** `Focus()` / `FocusInput()` so the popup anchors below real bounds instead of `(0, 0)`.
    - Interactive `UserControl` rows with `Content == null` and transparent `Background` (e.g., `NaiveTransferRow`) MUST override `OnHitTest(Point)` returning `base.OnHitTest(point) ?? this` inside `Bounds`, or MewUI will ignore all hover/click input.
    - Vertical `NaiveDivider`s inside split panels MUST explicitly set `VerticalAlignment = VerticalAlignment.Stretch` (constructor defaults to `Center`), and `NumericUpDown` object initializers MUST assign `Minimum`/`Maximum` **before** `Value` so initial values don't clamp to `[0, 1]`.
12. **`-1px` Overlap Group Z-Elevation, Pass-Through Overlay Backdrops, Slot Detachment & Responsive Width Rebuilds**:
    - Joined `-1px` border groups (`NaiveInputGroup`, `NaiveButtonGroup`) MUST use `NaiveGroupElevationStackPanel` (overriding `protected override void RenderSubtree` without overriding MewUI's internal `WriteComposition` so the retained engine captures a single compatibility subtree invalidated on `SubtreeContentVersion`) with zero-allocation tier ordering (`Base -> Status -> Hover -> Active`), keeping static `NaiveInputGroupLabel` addons at `BaseTier` so hovering a label never occludes an adjacent error/active input border. Every new group-joinable or form-validatable control MUST be registered in `NaiveInputGroup`, `NaiveGroupElevationStackPanel`, and `NaiveFormItem.SetValidationError`.
    - Overlay controls supporting inline typing or trigger chip interaction while open (`NaiveSelect`) should wrap the popup in a trigger-pass-through backdrop (`OnHitTest` returning `null` inside the trigger bounds) and MUST clear `.Content = null` on reusable user-slot hosts (`#header`, `#action`, `#empty`) inside `Close()` so reopening never throws stale-parent exceptions.
    - Because `Element.OnBoundsChanged` and `OnArrangeCompleted` are `internal` in MewUI 0.22.1, observe arranged width changes in `protected override void ArrangeContent(Rect bounds)` and coalesce child-tree rebuilds via `Dispatcher.BeginInvoke` (never mutate children synchronously inside arrange).
    - Verified MewUI 0.22.1 API specifics: `Key.Backspace` (not `Key.Back`), `IsVisible`/`IsMouseOver`/`IsFocusWithin` live on `UIElement` (not `Element`), fluent `.Tag(...)` methods shadow `FrameworkElement.Tag` (use `new` or a distinct name), and avoid `<see cref="..."/>` on internal MewUI members or derived-type inherited properties (`CS1574`).
13. **Exact Anchored Popup Measurement & `OverlayLayer` Re-Arrange (`NaiveColorPicker`, `NaivePopconfirm`, `NaivePopover`)**:
    - ALWAYS clamp overlay popups against **`window.ClientSize`** (never `window.Bounds`, which can be `(0, 0, 0, 0)`).
    - For upward/four-way popups, mount at `Margin = new Thickness(0.0)` first, call `window.PerformLayout()` + `popup.Measure(new Size(maxW, double.PositiveInfinity))` to obtain true unconstrained `DesiredSize` (never hardcode `estimatedH` or measure with a near-bottom margin that clamps height), then compute final placement.
    - Full-window `UserControl` overlay backdrops (`NaiveAnchoredOverlayBackdrop`) must set `BorderThickness = 0.0; Padding = new Thickness(0.0);`, override `ArrangeContent(Rect bounds) => Content?.Arrange(bounds);`, and callers must call `backdrop.InvalidateArrange(); surface.InvalidateArrange(); window.PerformLayout();` after updating `surface.Margin` so the second layout pass never short-circuits and leaves the popup stuck at `(0.8, 0.8)`.
14. **Scroll Performance, Viewport Culling, GPU Icon Transforms & Zero-Allocation Render (`NaiveMenu`, `NaiveDataTable`, `NaiveTree`, `NaiveSelect`, `NaiveIcons`, `NaiveTextDrawing`)**:
    - Every scrollable custom list/table/tree/picker inside `ScrollViewer` MUST cull off-screen rows against `context.GetClipBoundsLocal()` (`Rect?`):
      - **Uniform row height** (`NaiveDataTable`, `NaiveTree`, `NaiveTreeSelect`, `NaiveTimePicker`, `NaiveCascader`): compute `firstRow`/`lastRow` and `HitTestRow` in **O(1)** via arithmetic (`(clipLocalTop - headerH) / rowH`), avoiding per-frame `_rowRects` lists.
      - **Variable row height** (`NaiveMenu`, `NaiveSelect`, `NaiveAutoComplete`): cache `_rows`/`_entryRects` (rebuilt only on structure/width/padding changes) and use **O(log N)** binary search for both culling and hit testing.
    - Hoist `GetGraphicsFactory()`, `GetDpi()`, and `GetTextRunStyle()` outside row loops, reuse scratch arrays (`_colWidths`), avoid LINQ (`Any`/`Select`) inside `OnRender`, and guard `Cursor` writes (`if (Cursor != next) Cursor = next;`) in `OnMouseMove`.
    - **NEVER call `PathGeometry.Transform(matrix)` or `new StrokeStyle { ... }` inside `OnRender`**: keep one cached `baseGeometry` with GPU context transforms (`Save`/`Translate`/`Rotate`/`Scale`/`Restore`) and `private static readonly StrokeStyle` fields. **Static initialization order**: always declare `DashPattern`/`DashedPattern` arrays *before* any `static readonly StrokeStyle` field that references them, or `DashArray` silently becomes `null`.
    - In `NaiveTextDrawing.Draw`, keep `TextLayoutCachePolicy.Content` for multi-label controls with `Transient = false` (and `owner: null` for content-cached draws), and never mutate `AffectsLayout` properties (e.g., `NaiveTag.Text`) inside `Window.FrameRendered` — use a fixed-size `Control` calling only `InvalidateVisual()`.
15. **Embedded Built-in Controls, Drag Capture, Infinite Tiling & Extra MewUI 0.22.1 Gotchas**:
    - Sealed built-in controls like `ColorPicker` (`DropDownBase`) inherit stylesheet `MinHeight = 34`; when aligning inside compact rows alongside swatches/labels, explicitly normalize `MinHeight`/`Height`/`Padding` and set `VerticalAlignment = VerticalAlignment.Center` on all siblings.
    - Drag handles (`NaiveSplit`, `NaiveSlider`) use `window.CaptureMouse(element)` / `capture.ReleaseMouseCapture()`, sample coordinates with `e.GetPosition(owner)` (not `e.Position`), expose a `>= 9px` hit strip over thin 3px dividers, clip panes in `RenderSubtree`, and release capture on `OnMouseUp`, `OnVisualRootChanged(..., null)`, and `OnDispose()`.
    - Single-child infinite tiling (`NaiveMarquee`) measures at infinite width and translate-renders copies inside `SetClip(Bounds)` without duplicating visual children; only advance wall-clock travel when `_isAttached && !IsEffectivelyPaused` and unsubscribe from `NaiveSpinClock` whenever paused/detached.
    - Additional MewUI 0.22.1 gotchas: `AnimationClock` uses `TickCallback`/`CompletedCallback` properties (not events); `MouseWheelEventArgs.Delta` is a `Vector` (`Delta.Y`); avoid shadowing `Control.CornerRadius` or `FrameworkElement.SizeChanged`; `Bounds` is declared on `Element` (`<see cref="Element.Bounds"/>`); reset `ScrollViewer` on page swap synchronously before/after content replacement and once via `Dispatcher.BeginInvoke`.
16. **Lifecycle, Measure Invalidation & Window-Service Audit Checklist**:
    - **Never use `window.Bounds` for overlay clamping**: always use `window.ClientSize` (`NaiveSlider`, `NaiveSelect`, `NaiveAutoComplete`, `NaiveTreeSelect`, `NaiveColorPicker`, `NaivePopover`).
    - **Dual overlay teardown + reusable slot detachment**: every overlay-owning control (`NaivePopover`, `NaiveDropdown`, etc.) MUST close overlays in BOTH `OnVisualRootChanged(..., null)` AND `OnDispose()`, and MUST detach caller-owned `UIElement` slots (`host.Content = null`) in `Close()` so reopening never hits a stale visual parent.
    - **Window-scoped toast/notification timers (`NaiveMessage`, `NaiveNotification`)**: hook `window.Closed += service.ClearAllImmediate` to stop/dispose all pending `DispatcherTimer`s immediately on window close, and guard close methods against duplicate/racing close calls (`×` click vs auto-dismiss timer) so leave animations never run twice.
    - **Measure invalidation on row/density mutations (`NaiveTree`, `NaiveDataTable`)**: every method that changes row count, expansion state, or row density (`SetItems`, `SetNodes`, `AddColumn`, `ExpandAll`/`CollapseAll`, `ToggleExpanded`, `TableSize`) MUST call `InvalidateMeasure()` alongside `InvalidateVisual()` so parent `StackPanel`/`ScrollViewer` extents update immediately.
17. **Directional Popover Arrows, Hover Pass-Through Backdrops & GPU Carousels (`NaivePopover`, `NaiveTooltip`, `NaivePopselect`, `NaiveCarousel`)**:
    - Render directional popover arrows **strictly inside `NaivePopoverSurface.Bounds`** by expanding `Padding` by `ArrowHeight` (`6px`) on the resolved arrow edge and shifting `Margin` by `-ArrowHeight` on `Top`/`Left` sides (overlapping `1px` into `cardRect` for zero seam, plus a subtle two-leg contour stroke in Light Mode via `context.DrawPath(path, new Pen(color, thickness, strokeStyle))`).
    - Non-capturing hover overlay backdrops (`KeepAliveOnHover`) MUST keep `IsHitTestVisible = true` and override `OnHitTest` returning `ReferenceEquals(hit, this) ? null : hit` — setting `IsHitTestVisible = false` blocks hit-testing of the child popup surface too. For `Trigger = Focus`, wire `NaiveInput.InputFocused`/`InputBlurred` when wrapping `NaiveInput`.
    - Carousels (`NaiveCarousel`) arrange resting slides at real window positions for accurate idle hit-testing, animate transitions purely via GPU `Translate`/`Scale` in `RenderSubtree` (committing one `InvalidateArrange()` on `AnimationClock.CompletedCallback`), update `Fade` `Opacity` ONLY inside `TickCallback`, use `wrapPivot = Math.Max(perView, count * 0.5)` for non-centered multi-slide looping, and keep 3D `Card` geometry within `CardExtentRatio * SideCardScale * 0.5 + CardOffsetRatio < 0.5` so side cards never clip their outer corners.
18. **Hybrid Virtualized Grids, Dedicated Scrollbar Tracks & Loading Locks (`NaiveDataTable<TItem>`, `NaivePagination`)**:
    - Explicitly set `BorderThickness = 0.0; Padding = new Thickness(0.0);` on composite `UserControl` wrappers (`NaiveDataTable`, `NaiveSpin`) so MewUI's default 1px `UserControl` border doesn't add `+2px` inset, and detach hidden footer bars from `StackPanel` when `Spacing > 0`.
    - Custom scrollbars inside virtualized grids MUST reserve a dedicated clickable `12px` track lane from `contentViewportW` (never float over cell text), share one `Get*ScrollbarMetrics` helper across render/hover/hit-test/drag, intercept track clicks in `OnHitTest`, and on empty-track click immediately jump the thumb to center on the click coordinate before starting `window.CaptureMouse(this)` drag.
    - When `Loading = true`, explicitly disable sibling pagination/size-picker controls (not just the grid wrapped in `NaiveSpin`), close open filter popovers, dim disabled active page borders, and wrap programmatic `_pagination.Page` sync in a `_syncingPagination` guard so syncing never re-fires `PageChanged`.
    - For 10,000+ pure-text rows, short-circuit `RebuildMountedElements()` in O(1) when no column uses `RenderCell` and `!HasExpandColumn`; remember `GetTextRunStyle()` is on `Control` (not `Panel`), pass `in TextRunStyle` explicitly to local functions (`CS1628`), and avoid double-subtracting right padding in narrow sortable header cells.

## Workflow for Adding or Upgrading Any Component

1. **Check NaiveUI Web + Sketch Tokens**: Verify exact dimensions, colors, curves, states (Hover/Pressed/Focused/Disabled/Loading), and Dark Mode contrast against `design/naive-tokens.json` and the NaiveUI web docs.
2. **Implement with AOT/Trim Safety & XML Docs**: Keep `src/MewUI.NaiveUI` dependent only on `Aprillz.MewUI.Core` (zero reflection, `net8.0;net10.0`). Document every member (including `private`/`internal`) with multi-line `<summary>` / `<remarks>` per `AGENTS.md`.
3. **Sync Gallery, Docs & Consumer Skill**: Add or update the interactive showcase in `samples/MewUI.NaiveUI.Gallery/`, update `README.md`, and update `.agents/skills/mewui-naiveui/`.
4. **Write Headless xUnit Tests**: Add tests in `tests/MewUI.NaiveUI.Tests/` covering properties, measurement, edge states, and interaction guards (remember `[assembly: CollectionBehavior(DisableTestParallelization = true)]` is already configured).
5. **Visually Verify in Light & Dark Modes**: Capture DPI-aware screenshots (including mid-animation frames for animated controls) to the scratch directory and inspect every PNG visually before declaring done.
6. **Format, Build, Test & Commit**:
   - `csharpier format .` then `csharpier check .` (CSharpier 1.x exposes global command `csharpier`)
   - `dotnet build MewUI.NaiveUI.slnx -c Debug` and `-c Release` (0 warnings, 0 errors)
   - `dotnet test MewUI.NaiveUI.slnx`
   - Commit incrementally with concise English commit messages (no AI trailers) per `AGENTS.md`.

## Deep-Dive References

Read the relevant reference when diagnosing tricky rendering, layout, animation, or visual capture issues:

- [MewUI 0.22.1 Internals, Rendering & Pitfalls](./references/mewui-rendering-and-pitfalls.md) — Exact root causes and proven workarounds for retained surfaces, `PumpLoop` CPU spins, `TextEngine` stateless rendering, `BuiltInStyles`, `AnimationClock` patterns, and zero-jitter overlay transitions.
- [DPI-Aware Visual Verification Workflow](./references/visual-verification-workflow.md) — Recipes for capturing Light/Dark screenshots, mid-animation frames, native dialogs, and top-level OS popups (`PrintWindow` vs `CopyFromScreen`, `PER_MONITOR_AWARE_V2`).
