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

## 7. Structural Hairline Dividers & Fractional-DPI Flush Alignment

- **Symptom**: `NaiveCard` showed an ~8px dark gap between its horizontal Action divider and the tinted `#252529`/`#FAFAFC` bottom Action bar; structural dividers in `NaiveDrawer`, `NaiveTransfer`, and Gallery chrome consumed extra vertical/horizontal space.
- **Root Cause**:
  - Standalone `NaiveDivider.MeasureContent` returns `16×16` (horizontal) or `9×16` (vertical) to provide document-flow breathing room and centers its 1px stroke at `Bounds.Y + 8`.
  - Additionally, drawing a 1px divider with `Math.Round(Bounds.Y + Bounds.Height * 0.5) + 0.5` overflows a `Height = 1.0` divider by 1px, while `Math.Floor(Bounds.Y) + 0.5` drifts upward and leaves a 1px physical gap on fractional 125%/150% Windows DPI scaling.
- **Proven Fix**:
  - Set `Height = 1.0` (horizontal) or `Width = 1.0` (vertical) with `Margin = new Thickness(0)` on all structural container dividers (`NaiveCard`, `NaiveDrawer`, `NaiveTransfer`, `NaiveCascader`, Gallery shell).
  - In `NaiveDivider.OnRender`, when `Bounds.Height <= 2.0` (or `Bounds.Width <= 2.0`), draw at `Bounds.Y + Bounds.Height * 0.5` (or `Bounds.X + Bounds.Width * 0.5`) so 1px hairlines sit flush against adjacent surfaces at every DPI scale.

## 8. Composite Input Popups (`NaiveAutoComplete`) & `ScrollViewer` Clipping

- **Symptom 1 (Double Border & Focus Race)**: Embedding a default `TextBox` inside a custom input container draws a second inner border on hover/focus; wrapping an autocomplete popup in `NaiveAnchoredOverlayBackdrop` blocks typing/caret clicks, while naive `LostFocus => Close()` destroys the popup before an option's `MouseDown` fires.
- **Proven Fix 1**:
  - Apply `StyleName = NaiveStyleNames.InputBare` (transparent background, 0 border, 0 min-height, no hover/focus border triggers) to inner `TextBox` controls (`NaiveAutoComplete`, `NaiveCascader` search box).
  - Mount input-attached popups directly in `Window.OverlayLayer` without a full-window backdrop, set `Focusable = false` on popup items and inline clear buttons, guard option clicks with a transient `_selectingFromPopup` flag, and defer `LostFocus` close via `Dispatcher.BeginInvoke` checking `!_selectingFromPopup && !_isInputFocused && _activePopup?.IsMouseOver != true` (allowing scrollbar dragging without closing).
- **Symptom 2 (Missing Scrollbar & Clipped Bottom Options)**: Estimating dropdown height from `count * 34` underestimated custom `RenderOption` stacks (`~255px` actual vs `226px` estimated), causing `ScrollViewer` to lock `Height = 226` with `VerticalScroll = ScrollMode.Disabled` and slice the last option in half.
- **Proven Fix 2**:
  - Always set `VerticalScroll = ScrollMode.Auto` and `MaxHeight = effectiveMaxHeight` (never disable scroll or hardcode `Height` from an estimate).
  - Measure real content via `content.Measure(new Size(innerWidth, double.PositiveInfinity))` (wrapped in `try/catch (InvalidOperationException)` for headless tests), clamp `effectiveMaxHeight` to the remaining window space above/below the anchor (flipping direction when the opposite side has more room), and set `HorizontalAlignment = HorizontalAlignment.Stretch` on the inner list so scrollbars never overlap trailing tags.

## 9. Vector Icon Proportions, Avatar Contrast & Text Trimming Pitfalls

- **24×24 ViewBox Inset**: `NaiveIcons` filled circles span `[2, 22]` (`83.3%` of box) and `Close` spans `[6, 18]` (`50%` of box). Give tag leading icons `15/18/20px` and close icons `12/13/15px` (`Tiny/Small`, `Medium`, `Large`) so their visual weight matches typography.
- **Dark Mode Avatar Foreground Contrast**: `NaivePalette.Dark.PrimaryText` is `#000000` (for bright mint `#63E2B7`), which becomes unreadable on saturated `#18A058`, `#2080F0`, or `#722ED1` circular avatars. Compute luminance (`0.299*R + 0.587*G + 0.114*B > 165 ? #101014 : #FFFFFF`) whenever custom foreground is omitted, and scale two-letter initials to `0.38 × diameter` (single letter `0.48 × diameter`).
- **Ellipsis Breathing Room**: Always reserve `+4 DIP` horizontal slack in `MeasureContent` when rendering with `TextTrimming.CharacterEllipsis`, preventing Direct2D sub-pixel hinting from spuriously truncating unconstrained tags or menu labels.
- **Minor MewUI API Gotchas**:
  - `TextBlock` has `Margin` (not `Padding`).
  - `TextChanged` is declared on `TextBase` (use `<see cref="TextBase.TextChanged"/>` in XML docs to avoid `CS1574`).
  - Always wire new form-entry controls (`NaiveAutoComplete`, `NaiveCascader`, `NaiveDatePicker`, `NaiveTimePicker`, `NaiveTransfer`, `NaiveDynamicInput`, `NaiveDynamicTags`) into `NaiveFormItem.SetValidationError` so `NaiveForm.Validate()` automatically toggles error borders.
  - Marshal async remote callbacks (`NaiveCascader.OnLoad`) back to `Application.Current.Dispatcher.BeginInvoke` when `Application.IsRunning`, falling back synchronously in headless unit tests.

## 10. Overlay Button Detach Crashes, Sticky Picker Columns & Initial Scroll Sync

- **Symptom 1 (Crash on Overlay `OK` / `Now` / Close Click)**: Clicking a `NaiveButton` whose `Click` handler closes an overlay (`NaiveTimePicker` `Now`/`OK`, `NaiveModal`, `NaiveDrawer`, `NaivePopconfirm`) crashed with `InvalidOperationException: The visual is not connected to a window` at `MouseEventArgs.GetPosition(this)`.
  - **Root Cause**: `Button.OnMouseUp(e)` fires `Click` synchronously, which removes the overlay from `Window.OverlayLayer` and detaches the button (`_isAttached = false`); calling `e.GetPosition(this)` *after* `base.OnMouseUp(e)` fails because `this` has no visual root.
  - **Proven Fix** (`NaiveButton.cs`): Capture `e.GetPosition(this)` *before* `base.OnMouseUp(e)` (only when `_isAttached`), then re-check `_isAttached` after `base.OnMouseUp(e)` before calling `TriggerWave()`.
- **Symptom 2 (Multiple Stale Highlighted Pills in Time Columns)**: Earlier `NaiveTimePicker` instantiated 144 focusable `NaiveButton`s across 3 columns; clicking different rows left previous buttons stuck in gray focus/hover states alongside the green active item.
  - **Proven Fix** (`NaiveTimePicker.cs`): Replace button columns with stateless `Focusable = false` `NaiveTimeColumnList : Control` rendered via `NaiveTextDrawing`, tracking a single `_hoveredIndex` (cleared in `OnMouseLeave`) and reading the unique selected value directly from the panel.
- **Symptom 3 (Overlay `ScrollViewer` Opens at Offset 0 Instead of Active Value)**: Calling `scroll.SetScrollOffsets(0, targetY)` via `Dispatcher.BeginInvoke` immediately after `OverlayLayer.Add(...)` was clamped to `0` because the `ScrollViewer` had not been laid out yet (`ExtentHeight == 0`).
  - **Proven Fix**: Call `hostWindow?.PerformLayout()` right before `scroll.SetScrollOffsets(0, targetY)` so `ExtentHeight` is populated before centering the selected time.
- **Date Range & Week Calendar Conventions (`NaiveDatePicker.cs`)**:
  - Range triggers (`DateRange` / `DateTimeRange`) render `NaiveIconKind.ArrowRight` (`→`) by default with horizontally centered Start/End halves (`TextAlignment.Center`), falling back to custom text only when `Separator` is explicitly overridden.
  - `Week` pickers use Monday-first column headers (`Mo..Su`, `leadingDays = ((int)DayOfWeek + 6) % 7`) so each ISO-8601 week highlights as a single unbroken horizontal row.

## 11. Nested Overlays, Premature Blur Detach & The `FindVisualRoot()` Trap

- **Symptom 1 (Crash Selecting an Option in `NaiveAutoComplete` Hosted Inside `NaiveDynamicTags`)**: Clicking a dropdown item in `NaiveAutoComplete` when its parent unmounts it on `InputBlurred` crashed with `InvalidOperationException: The visual is not connected to a window` inside `NaiveAutoCompleteMenuList.OnMouseDown` at `e.GetPosition(this)`.
  - **Root Cause**: `WindowInputRouter.MouseButton` clears focus from the trigger `TextBox` *before* dispatching `RaiseMouseDown` to the clicked overlay menu item. Firing `InputBlurred?.Invoke()` synchronously in `HandleInputLostFocus()` let the parent (`NaiveDynamicTags`) unmount `NaiveAutoComplete` and detach its overlay *mid-click*, right before `OnMouseDown` ran.
  - **Proven Fix** (`NaiveAutoComplete.cs`): Whenever `_activePopup is not null`, defer **both** `Close()` and `InputBlurred?.Invoke()` via `Dispatcher.BeginInvoke` (checking `_selectingFromPopup || _isInputFocused || !_isAttached`), so the in-flight overlay `OnMouseDown` -> `SelectOption` -> `OptionSelected` completes first.
- **Symptom 2 (`FindVisualRoot() is not Window` Silently Swallows All Overlay Clicks)**:
  - **Root Cause**: Elements hosted inside `Window.OverlayLayer` have `OverlayLayer` (not `Window`) as their `FindVisualRoot()`. Guarding `OnMouseDown` with `FindVisualRoot() is not Window` silently aborts every click inside an overlay!
  - **Proven Fix**: Always guard overlay pointer handlers with `NaiveOverlayAnchorHelper.FindWindow(this) is null` (which walks `Parent ?? LogicalParent` to the hosting `Window`).
- **Symptom 3 (Newly Mounted Inline `NaiveAutoComplete` Anchors Popup at `(0, 0)`)**:
  - **Root Cause**: Calling `autoComplete.FocusInput()` immediately after `_wrapPanel.Add(editor)` opens the dropdown while `editor.Bounds` is still `(0, 0, 0, 0)`.
  - **Proven Fix** (`NaiveDynamicTags.cs`): Call `NaiveOverlayAnchorHelper.FindWindow(this)?.PerformLayout()` immediately after adding the inline editor and *before* calling `Focus()` / `FocusInput()`.
- **Nested Popup Composition (`NaiveDatePicker` + Embedded `NaiveTimePicker`)**:
  - Embedding a real `NaiveTimePicker` inside `NaiveDatePickerCompositePanel`'s top Date+Time header bar works seamlessly in `Window.OverlayLayer` because the child time overlay pushes on top of the calendar overlay; dismissing or confirming the time popup leaves the calendar open underneath.
  - Always expose `CloseNestedPopups()` on composite panels and call it in the parent's `Close()` and `OnDispose()`, and use `Padding = new Thickness(1)` on popup/inline surfaces so flush 1px dividers meet the outer border cleanly without overpainting it.

## 12. `UserControl` Hit-Testing, Vertical `NaiveDivider` & `NumericUpDown` Gotchas

- **Interactive `UserControl` Without `Content` Drops Clicks**:
  - **Symptom**: Clicking default text rows in `NaiveTransferRow : UserControl` (where `Content == null` and `Background` is transparent, drawing stateless text via `NaiveTextDrawing`) hit-tested straight through to the parent `StackPanel`.
  - **Proven Fix**: Override `OnHitTest(Point point)` on interactive `UserControl`s that paint directly without child content: return `null` outside `Bounds`, else `_hasCustomLabel ? (base.OnHitTest(point) ?? this) : this`.
- **Vertical `NaiveDivider` Renders Only ~20px Tall in Split Panels**:
  - **Root Cause**: `NaiveDivider` initializes `VerticalAlignment = VerticalAlignment.Center` for horizontal flow. Inside a custom split panel (`NaiveTransferSplitPanel`), arranging it into full height centers a tiny ~16–20px line unless stretched.
  - **Proven Fix**: Explicitly set `VerticalAlignment = VerticalAlignment.Stretch` and `Width = 1.0` on vertical structural `NaiveDivider`s.
- **`NumericUpDown` Object Initializer Clamping**:
  - Assigning `Value = 10` *before* `Minimum = 0, Maximum = 100` in a C# object initializer clamps `Value` to MewUI's default range before `Maximum` is applied. Always set `Minimum` and `Maximum` *before* `Value`.

## 13. Modern NaiveUI Web Component Conventions (`Transfer`, `DynamicInput`, `DynamicTags`)

- **Modern `<n-transfer>` (`NaiveTransfer.cs`)**: Unified rounded split container (`50% | 1px | 50%`) without middle arrow buttons — Source checkboxes immediately toggle items into/out of Target, Target rows render trailing `×` close buttons (sampling `e.GetPosition(this)` before callback removal!), header bars use opaque subtle tints (`#FAFAFC` Light / `#222226` Dark) with `Select all`/`Unselect all` and `Clear`, and toggling updates Source `NaiveTransferRow.IsChecked` **in place** without clearing `_sourceListStack` so scroll position is preserved.
- **Joined `<n-dynamic-input>` Actions (`NaiveDynamicInput.cs`)**: Place row action buttons (`-`, `+`, optional `↑`, `↓`) inside a `NaiveButtonGroup` with `.Circle()` buttons so outer ends form a seamless pill-rounded group with `-1px` shared inner hairlines rather than detached circles.
- **Equal-Height `<n-dynamic-tags>` Sizing (`NaiveDynamicTags.cs`)**: Map `NaiveTag` size tiers (`Small` 22px / `Medium` 28px / `Large` 34px) to `NaiveButton`/`TextBox` size tiers (`Tiny` / `Small` / `Medium`) so tags, dashed `+` trigger, and active inline `TextBox` align to the exact same pixel height with zero line jump.
