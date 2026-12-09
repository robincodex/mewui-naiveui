# MewUI 0.22.1 Internals, Rendering & Pitfalls

Distilled root-cause findings verified directly against `Aprillz.MewUI` `0.22.1` during the construction of `MewUI.NaiveUI`.

## 1. Infinite 2000+ FPS Idle Loop from `OnRender` Property Mutations

- **Symptom**: App burns >150% CPU while completely idle; FPS readout jumps to `1800–2400 FPS` with `0.0ms` frame time; `Window.IsMeasureDirty == true` persists after every frame.
- **Root Cause**:
  - `Win32PlatformHost.PumpLoop` only throttles with `WaitForFrameBudget` when `RenderLoopSettings.IsContinuous` is `true` (active `AnimationClock` or `Continuous == true`).
  - When `IsContinuous == false`, `WaitForMessagesOrRender` wakes immediately whenever any window has `NeedsRender == true`.
  - Assigning `FontWeight = ...` or `FontSize = ...` (which have `AffectsLayout | AffectsRender`) inside `OnRender` calls `Element.InvalidateMeasure()` -> `Window.RequestUpdatePass()` during scene capture, scheduling another frame immediately in a tight loop.
- **Proven Fix**:
  - Never mutate `FontSize`, `FontWeight`, `FontFamily`, `Padding`, etc. inside `OnRender` or `MeasureContent`.
  - Always call `NaiveTextDrawing.Draw(...)` / `NaiveTextDrawing.Measure(...)`, which build an immutable `TextRunStyle` via `baseStyle with { FontSize = ..., Weight = ... }` and invoke public `IGraphicsFactory.TextEngine.GetOrCreateLayout(...)` + `IGraphicsContext.Text.Draw(...)`.

## 2. Dark Mode White Strips on Retained Persistent Surfaces

- **Symptom**: Switching Light -> Dark leaves `#FFFFFF` strips around header padding, divider gaps, sidebar edges, and empty `ScrollViewer` areas (or dark strips when switching back to Light).
- **Root Cause**:
  - `Window.TryRenderFrameThroughRetainedSurface` reuses a persistent backing surface (`_retainedFrameSurface`).
  - `Window.UpdateRetainedScene` only triggers a full-surface `IGraphicsContext.Clear(EffectiveOpaqueBackground)` if `RenderScene.IsFullyDirty` is `true` OR `DirtyRegion.TotalArea >= WHOLE_FRAME_DIRTY_RATIO` (`0.85`).
  - `Window.BroadcastThemeChanged` does NOT call `RenderScene.MarkFullyDirty()` or `ReleaseRetainedScene()`, and a transparent root `DockPanel` records empty own bounds, so only dirty leaf controls get erased.
- **Proven Fix** (`NaiveTheme.cs`):
  - Clear local `Control.BackgroundProperty` on `Window` (`window.ClearLocalValue(Control.BackgroundProperty)`) so `Window.EffectiveOpaqueBackground` reads `Theme.Palette.WindowBackground`.
  - On runtime theme switch, add a reusable non-interactive `NaiveThemeRepaintSentinel` (`FrameworkElement`, `IsHitTestVisible = false`, `Stretch`/`Stretch`) to `window.OverlayLayer` whose `OnRender` calls `context.FillRectangle(Bounds, Color.Transparent)`.
  - `RenderDataRecorder.FillRectangle` records full-window bounds (`100% >= 85%`), guaranteeing a whole-frame clear on frame 1 with zero flicker and zero focus/lifecycle disruption; remove the sentinel via `Dispatcher.BeginInvoke` in a one-shot `FrameRendered` handler so it never intersects partial repaints later.

## 3. Translucent `ComboBox` / `ContextMenu` Popups in Dark Mode

- **Symptom**: `ComboBox` dropdown renders ~90% transparent in Dark Mode with zebra stripes alternating light/dark and underlying controls bleeding through.
- **Root Cause**:
  - `ComboBox` creates an internal `ListBox` with `StyleName = BuiltInStyles.ComboBoxPopup` (`"combobox-popup"`) and syncs `ComboBox.ZebraStriping` to it.
  - MewUI derives `ListBox`, `ComboBoxPopup`, and `ContextMenu` backgrounds from `ThemeSeed.ControlBackground`. Setting `ThemeSeed.ControlBackground = NaivePalette.Dark.InputBackground` (`Color.FromArgb(26, 255, 255, 255)`) produces a 10%-opaque popup.
- **Proven Fix**:
  - Keep `ThemeSeed.ControlBackground` fully opaque (`A == 255`, e.g., `#242429` in Dark Mode).
  - Explicitly define `ListBox`, `ContextMenu`, and `BuiltInStyles.ComboBoxPopup` in `NaiveStyleSheetBuilder` with opaque `NaivePalette.PopoverBackground` (`#FFFFFF` Light / `#48484E` Dark) and `ZebraStriping = false` (also set `ComboBox.ZebraStripingProperty = false` on `ComboBox`'s style).

## 4. Subclassed Control Stylesheet Leakage & Close Button Geometry

- **Symptom**: `Tiny` (`22px`) or `Small` (`28px`) `NaiveButton` instances (especially top-right `×` close buttons) render as tall `24×34` vertical rectangles; `Tiny/Small/Medium/Large` buttons inside `WrapPanel` all stretch to the same `40px` height.
- **Root Cause**:
  - `NaiveButton : Button` inherits `Button`'s stylesheet `MinHeight = 34.0` and default `VerticalAlignment = Stretch`.
  - Pure icon buttons were adding horizontal button padding (`pad.Left + pad.Right`) to `iconSize`, making width != height.
- **Proven Fix**:
  - In `NaiveButton()`, set `MinWidth = 0; MinHeight = 0; Padding = new Thickness(0); VerticalAlignment = VerticalAlignment.Center;`.
  - In `MeasureContent`, return `new Size(height, height)` when `IsCircle || (hasAnyIcon && !hasText)`.
  - Ensure all close buttons inside `DockPanel` rows set `VerticalAlignment = Center` or `Top`.

## 5. VSync Animation & Overlay Motion Patterns

- **Why `AnimationClock` over `DispatcherTimer`**:
  - Windows timers quantize to 15.625ms; `DispatcherTimer(16ms)` runs at ~31.25ms (~32 FPS). `AnimationClock` advances inside `Win32PlatformHost.RenderContinuousWindows` paced to display refresh rate (60Hz/120Hz).
- **Shared Spinner Clock (`NaiveSpinClock`)**:
  - One lazy `AnimationClock` (`RepeatCount = -1`) drives all active `NaiveSpin`, `NaiveButton(IsLoading)`, `NaiveSwitch(IsLoading)`, and `NaiveIcon(Loading)` controls.
  - Replicates NaiveUI's dual-phase `BaseLoading` arc: `1568.235ms` linear outer rotation + `1333ms` `cubic-bezier(0.4, 0, 0.2, 1)` `10°↔270°` breathing sweep with rounded caps.
- **Zero-Jitter Toast/Notification Sliding**:
  - Animating `Margin = new Thickness(0, offsetY, 0, -offsetY)` (vertical) or `new Thickness(offsetX, 0, -offsetX, 0)` (horizontal) preserves a constant layout slot (`top + bottom == 0`, `left + right == 0`) so sibling cards in a `StackPanel` (`ClipToBounds = false`) never jump during enter/leave transitions.
- **Edge-Docked Drawer Sliding**:
  - Override `ArrangeContent(Rect bounds)` on `NaiveDrawerOverlayHost` to offset the docked panel by `(1.0 - _progress) * panelSize` outward along `Left`/`Right`/`Top`/`Bottom`, while scaling mask scrim alpha in `OnRender`.
- **Headless Test Safety**:
  - Always check `if (!Application.IsRunning || !_isAttached)` and jump directly to final state + invoke completion callbacks synchronously so xUnit tests do not hang or leak timers.

## 6. Native OS Dialogs & Frame Telemetry

- **Native OS Dialog (`Window.ShowDialogAsync`)**:
  - Pass `isNativeDialog: true` to `NaiveModalCardSurface` to suppress `DrawBoxShadow`, stretch content with a `DockPanel` (header `Top`, footer `Bottom`), and size the window with `WindowSize.FitContentHeight(dialogWidth, 640.0)`.
- **FPS Telemetry**:
  - `Window.LastFramePerformanceStats.FrameMs` is only populated when DevTools profiling is enabled (`DevToolsGate.IsSupported`); otherwise it returns `0.0`. Fall back to `1000.0 / Math.Max(fps, 0.1)` and transition to `Idle` when no frames arrive for >1s.
- **Platform Registration & Sequential Tests**:
  - Always register OS platform + graphics backend (`Win32Platform.Register(); Direct2DBackend.Register();` etc.) before `Application.Run(window)`.
  - Keep `[assembly: CollectionBehavior(DisableTestParallelization = true)]` in test assemblies because MewUI's `VisualTree` uses non-thread-safe scratch lists.
