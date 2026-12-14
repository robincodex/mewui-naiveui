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

## 14. `-1px` Border Overlap Z-Elevation & Retained Compatibility Subtrees (`NaiveGroupElevationStackPanel`)

- **Symptom**: Inside `NaiveInputGroup` (`[ https:// ] [ www.naiveui ] [ .com ]`), focusing or hovering `www.naiveui` highlighted its left, top, and bottom borders cleanly, while `.com` on the right overpainted the right green border and right outward focus halo.
- **Root Cause**:
  - `NaiveInputGroup` and `NaiveButtonGroup` collapse shared 1px inner borders via `Margin = new Thickness(-1, 0, 0, 0)` (or `(0, -1, 0, 0)` vertically) inside a `StackPanel`. MewUI 0.22.1 has no `Panel.ZIndex` attached property, so `StackPanel` paints strictly in child index order (`0 .. Count - 1`), causing child `i + 1` to paint over child `i`'s right edge.
  - Furthermore, `UIElement.WriteComposition(CompositionPlanBuilder)` is `internal virtual`, whereas `UIElement.RenderSubtree(IGraphicsContext)` is `protected virtual`.
- **Proven Fix** (`NaiveGroupElevationStackPanel.cs`):
  - Subclass `StackPanel` and override `protected override void RenderSubtree(IGraphicsContext context)` **without** overriding `WriteComposition`. Per MewUI's `DeclaredComposition`, this automatically marks `SupportsDeclaredComposition == false` and records the panel as a single retained compatibility subtree keyed on `SubtreeContentVersion` (`CaptureKey`) with `SurfaceSubtreeBounds` covering the outward `1.5px` focus ring cleanly (clearing with zero stale pixels on blur).
  - Paint visible children (`child is not UIElement ui || ui.IsVisible`) with **zero per-frame heap allocations** in ascending tier order (`BaseTier = 0` -> `StatusTier = 1` (`Warning`/`Error`) -> `HoverTier = 2` -> `ActiveTier = 3` (`IsFocused || IsFocusWithin || IsInputFocused || IsOpen || IsGroupElevatedActive`)), using a single linear pass fast path when `maxTier == BaseTier`.
  - Keep static `NaiveInputGroupLabel` addons at `BaseTier` even on mouse-over so hovering a static label never covers an adjacent error/warning or active input border.
  - Register every new group-joinable or validatable control across all three places: `NaiveInputGroup` (`ApplySizeToMember` / `ApplyCornerMaskToMember`), `NaiveGroupElevationStackPanel.GetElevationTier`, and `NaiveFormItem.SetValidationError`.

## 15. Trigger-Pass-Through Backdrops, Reusable Popup Slots, Responsive Tags & MewUI 0.22.1 API Specifics (`NaiveSelect`, `NaiveInput`, `NaiveInputNumber`)

- **Trigger-Pass-Through Backdrop (`NaiveSelectOverlayBackdrop`)**:
  - Unlike pure text inputs (`NaiveAutoComplete`), `<n-select>` supports toggling closed by clicking the arrow/trigger AND typing in an inline chromeless filter box or clicking inline tag `×` buttons while open.
  - Override `OnHitTest(Point point)` on the stretched overlay backdrop to return `null` when `_triggerBoundsProvider().Contains(point)` (after `base.OnHitTest(point)` misses the popup surface), letting trigger clicks route directly to the trigger control while outside clicks still dismiss the popup cleanly.
- **Safe Close & Reopen of User Slot Elements (`#header` / `#action` / `#empty`)**:
  - Reopening a `NaiveSelect` with user-supplied `HeaderContent`, `ActionContent`, or `EmptyContent` elements crashes if the prior overlay removal left those controls attached to an orphaned `ContentControl` / `StackPanel`.
  - Inside `Close()`, ALWAYS clear `_activeHeaderHost.Content = null`, `_activeActionHost.Content = null`, `_activeEmptyHost.Content = null`, `_activePopupRootStack?.Clear()`, and `_activeScrollViewer.Content = null` before removing `_activeOverlay` from `Window.OverlayLayer`.
- **Responsive Tag Capacity & Exact Control Height Alignment**:
  - In single-row responsive multiple mode (`IsMaxTagCountResponsive`), match chip heights + vertical padding strictly to NaiveUI control heights (`Tiny`: `2+18+2 = 22px`, `Small`: `3+22+3 = 28px`, `Medium`: `5+24+5 = 34px`, `Large`: `6+28+6 = 40px`) and drive overflow computation from `protected override void ArrangeContent(Rect bounds)` coalesced via `Dispatcher.BeginInvoke` (never mutating visual children synchronously inside arrange).
- **Verified MewUI 0.22.1 Compiler & API Gotchas**:
  - Use `Key.Backspace` (MewUI does not define `Key.Back`).
  - `IsVisible`, `IsMouseOver`, `IsFocused`, and `IsFocusWithin` live on `UIElement`, not base `Element` (which `Panel.ChildrenList` yields).
  - `Element.OnBoundsChanged` and `Element.OnArrangeCompleted` are `internal` — subclasses must override `protected override void ArrangeContent(Rect bounds)` instead.
  - Naming a fluent method `.Tag(bool)` on a `FrameworkElement` subclass hides `FrameworkElement.Tag` (`CS0108`); add explicit `new` (or use a distinct name) and document intentionally.
  - Avoid XML `<see cref="..."/>` on internal MewUI members (like `UIElement.SubtreeContentVersion`) or derived-type inherited properties (like `ScrollViewer.Content` instead of `ContentControl.Content`), which emit `CS1574` during `<GenerateDocumentationFile>`.
  - Use `<InternalsVisibleTo Include="MewUI.NaiveUI.Tests" />` in `MewUI.NaiveUI.csproj` to unit-test internal helpers (e.g. `NaiveGroupElevationStackPanel.ComputeRenderOrder` or internal test hooks) without polluting the public API.

## 16. Exact Anchored Popup Measurement & `OverlayLayer` Re-Arrange Traps (`NaiveColorPicker`, `NaivePopconfirm`, `NaivePopover`)

- **Symptom 1 (Large Gap Above Trigger When Opening Upward)**: Opening `NaiveColorPicker` near the bottom of a window left an ~85px gap above the trigger, or measuring with an initial `Margin = (left, Bounds.Bottom + gap, 0, 0)` clamped the popup's first measured height to the tiny bottom strip (~58px).
  - **Root Cause**: Computing `top = Bounds.Y - estimatedH - gap` from a rough guess drifts whenever swatches/actions change card height; worse, starting with a downward margin during the first `window.PerformLayout()` constrains available height to `clientH - Bounds.Bottom`.
  - **Proven Fix**: Mount into `window.OverlayLayer` with `Margin = new Thickness(0.0)`, run `window.PerformLayout()` + `popup.Measure(new Size(maxW, double.PositiveInfinity))` to read the true unconstrained `DesiredSize`, compute exact `Top`/`Bottom`/`Left`/`Right` placement against **`window.ClientSize`** (never `window.Bounds`, which reports `Rect(0, 0, 0, 0)`!), then assign final `Margin`.
- **Symptom 2 (Popup Stuck at `(0.8, 0.8)` Even After Setting Final `Margin`)**: `NaivePopconfirm` calculated the exact `surfMargin = (728, 381.2)` and updated `DesiredSize`, yet `surfBounds` stayed at `Rect(0.8, 0.8, 276, 75.2)` in the top-left corner.
  - **Root Cause**: `NaiveAnchoredOverlayBackdrop : UserControl` had default border inset (`0.8` DIP = `1px` at 125% DPI) and unchanged full-window `Bounds` (`0, 0, clientW, clientH`) across the second `window.PerformLayout()`, causing `UserControl` arrange short-circuiting to skip re-arranging `surface`.
  - **Proven Fix** (`NaivePopover.cs`, `NaivePopconfirm.cs`): Set `BorderThickness = 0.0; Padding = new Thickness(0.0);` on `NaiveAnchoredOverlayBackdrop`, override `protected override void ArrangeContent(Rect bounds) => Content?.Arrange(bounds);`, and call `_activeOverlay?.InvalidateArrange(); surface.InvalidateArrange(); window.PerformLayout();` after updating `surface.Margin`.

## 17. Scrolling Performance: Viewport Culling, GPU Icon Transforms, Text Cache & Zero-Layout Telemetry

- **Symptom**: Scrolling a 67-row (`~3,100 DIP` tall) `NaiveMenu` inside a `ScrollViewer` in the Gallery felt noticeably sluggish; profiling showed `NaiveMenu.OnRender` consumed `0.74–0.90ms` steady (`21ms` cold) and allocated `67 KB/frame`, plus periodic mid-scroll full-window layout stutters.
- **Root Causes & Proven Fixes**:
  1. **Unculled Tall Rendering (`NaiveMenu.cs`)**: Inside `ScrollViewer`, MewUI scrolls by shifting child `Bounds.Y` while keeping `context.GetClipBoundsLocal()` (`Rect?`) anchored at the visible viewport. Cache flattened `_rows` (rebuilt only on option/expand/width/padding changes), cache `_selectedAncestorKeys` for O(1) active-branch checks, hoist `GetGraphicsFactory()`/`GetDpi()`/`GetTextRunStyle()` outside the loop, binary-search `FindFirstVisibleVerticalRow(clip.Y - Bounds.Y)`, and `break` once `row.LocalRect.Y > clip.Bottom - Bounds.Y`. Also binary-search `HitTestRow` (`O(log N)`) and guard redundant `Cursor` writes.
  2. **Per-Frame `PathGeometry.Transform` Allocations (`NaiveIcons.cs`)**: Calling `baseGeometry.Transform(matrix)` inside `Draw(...)` allocated a brand-new `PathGeometry` and forced Direct2D to recreate/destroy native `ID2D1PathGeometry` COM objects on every scroll frame. Switch to GPU context transforms (`context.Save(); Translate/Rotate/Scale; FillPath/DrawPath(baseGeometry, ...); Restore();`) with a static `RoundedStrokeStyle` and `double unscaledThickness = Math.Max(1.0 / scale, strokeWidth)` to preserve 1 DIP minimum hairlines with zero per-frame allocations.
  3. **`Transient = true` Text Draw Spikes (`NaiveTextDrawing.cs`)**: Keep `TextLayoutCachePolicy.Content` (`ManagedTextLayoutCache`, 256-entry content hash cache) for multi-label controls, but pass `Transient = false` to both `TextLayoutRequest` and `TextDrawOptions` (using `owner: null` for content-cached draws) to eliminate `1.7ms` peak draw spikes (`1.72ms -> 0.26ms`).
  4. **Mid-Scroll Full-Window Layout Thrashing (`Program.cs`)**: Updating `NaiveTag.Text` inside `window.FrameRendered` every 400ms invoked `InvalidateMeasure()` up to the root `DockPanel`, forcing a full-window layout pass mid-scroll. Use a fixed-size `GalleryTelemetryBadge : Control` whose `Update(...)` calls ONLY `InvalidateVisual()`.
- **Measured Result**: `NaiveMenu.OnRender` steady median dropped `0.744ms -> 0.202ms` (~3.7× faster), peak dropped `1.721ms -> 0.264ms` (~6.5× lower), per-frame allocation dropped `67.4 KB -> 15.7 KB` (-77%), and right-hand showcase `Measure`/`Render` counts remained `1` during continuous wheel scrolling.

## 18. Embedded Sealed Controls, Drag Splitters, Single-Child Tiling & Extra MewUI 0.22.1 Gotchas

- **Aligning Embedded Sealed Controls (`ColorPicker`)**: `Aprillz.MewUI.Controls.ColorPicker` is `sealed` (`DropDownBase`) and inherits stylesheet `MinHeight = 34` + generous padding. When hosting it in a compact row next to a preview swatch (`NaiveColorPicker`), explicitly set `MinHeight = 28.0; Height = 28.0; Padding = new Thickness(6, 4, 6, 4); VerticalAlignment = VerticalAlignment.Center;` and set `VerticalAlignment = VerticalAlignment.Center` on adjacent swatches/labels.
- **Draggable Split Panes (`NaiveSplit`)**: Host each pane in a clipped `UserControl` (`context.SetClip(Bounds)` in `RenderSubtree`) so nested horizontal/vertical splits never bleed across dividers; make the divider an interactive `UserControl` with at least a `9px` hit strip centered over the 3px visual bar, capture pointer via `window.CaptureMouse(divider)` / `capture.ReleaseMouseCapture()`, read local drag coordinates via `e.GetPosition(owner)` (MewUI `MouseEventArgs` has `GetPosition`, not `Position`), and release capture on `OnMouseUp`, `OnVisualRootChanged(..., null)`, and `OnDispose()`.
- **Single-Child Seamless Tiling (`NaiveMarquee`)**: Never try to mount the same `UIElement` twice in a panel for `AutoFill` scrolling; measure `Content` with `double.PositiveInfinity` width, arrange at its intrinsic width, clip to `Bounds` in `RenderSubtree`, and render translated copies via `context.Save(); context.Translate(x, 0); Content.Render(context); context.Restore();`. Accumulate wall-clock travel ONLY when `_isAttached && !IsEffectivelyPaused` so headless unit tests stay deterministic, and unsubscribe from `NaiveSpinClock` whenever paused or hovered.
- **Extra MewUI 0.22.1 API Specifics**:
  - `AnimationClock` exposes `TickCallback` and `CompletedCallback` properties (not C# events).
  - `MouseWheelEventArgs.Delta` is a `Vector` (`e.Delta.Y > 0` scrolls up).
  - `Control.CornerRadius` and `FrameworkElement.SizeChanged` already exist on base classes — avoid shadowing them without `new` (prefer `BorderRadiusOverride` / `SplitSizeChanged`).
  - `Bounds` is declared on `Element` (not `UIElement`); write `<see cref="Element.Bounds"/>` in XML docs to avoid `CS1574`.
  - When resetting a `ScrollViewer` on page switch, call `SetScrollOffsets(0.0, 0.0)` before replacing `Content`, immediately after replacing `Content`, and once more inside `Dispatcher.BeginInvoke` so stale viewport clamps never preserve old scroll offsets.

## 19. Repo-Wide Bug & Performance Audit Lessons (Lifecycle, Measure, Viewport Culling & Static Field Order)

Hard-won findings from auditing every control in `src/MewUI.NaiveUI/Controls/`:

- **Never Use `Window.Bounds` for Overlay Clamping (Audit Rule)**:
  - In MewUI 0.22.1, `window.Bounds` can be `Rect(0, 0, 0, 0)` while `window.ClientSize` holds the real DIP viewport size. Four separate controls (`NaiveSlider`, `NaiveSelect`, `NaiveAutoComplete`, `NaiveTreeSelect`) silently clamped tooltips/popups against `window.Bounds` until audited. Always grep-verify zero `window.Bounds` usage in overlay positioning.
- **Overlay Teardown, Reusable Slot Detachment & Pre-Base `GetPosition` (`NaivePopover`, `NaiveDropdown`, `NaiveSwitch`)**:
  - Any control mounting overlays into `Window.OverlayLayer` MUST close them in **both** `OnVisualRootChanged(Element? oldRoot, Element? newRoot)` (when `newRoot is null`) and `OnDispose()`, and MUST clear `.Content = null` on hosts holding caller-owned `UIElement`s (`PopoverContent`, `HeaderContent`, `ActionContent`, `EmptyContent`) in `Close()` so reopening never throws stale-parent exceptions.
  - Even simple interactive controls (`NaiveSwitch`) can be detached inside `base.OnMouseUp(e)` / click handlers — always guard with `_isAttached`, sample `e.GetPosition(this)` *before* `base.OnMouseUp(e)`, and re-check `_isAttached` afterward.
  - Headless xUnit tests call `Measure` without a graphics backend; wrap `MeasureEngineText` helpers (such as in `NaiveDropdownMenuList.MeasureContent`) in `try/catch (InvalidOperationException)` with an approximate width fallback.
- **Window-Scoped Service Timer Leaks & Duplicate-Close Races (`NaiveMessage`, `NaiveNotification`)**:
  - `ConditionalWeakTable<Window, Service>` services that manage `DispatcherTimer` auto-dismiss timers MUST subscribe `window.Closed += service.ClearAllImmediate` to stop/dispose all pending timers immediately on window close without launching leave animations.
  - Guard `RemoveToast` / `Close` with an idempotent state check so racing clicks and timer expirations never double-trigger leave animations or `Closed` events.
- **Missing `InvalidateMeasure()` on Row/Density Changes (`NaiveTree`, `NaiveDataTable`)**:
  - Calling only `InvalidateVisual()` in `SetItems`, `SetNodes`, `AddColumn`, `ExpandAll`, `CollapseAll`, `ToggleExpanded`, or `TableSize` leaves parent `StackPanel`/`ScrollViewer` extents stale until an unrelated resize. Always call `InvalidateMeasure()` whenever intrinsic size can change.
- **Viewport Culling Patterns Across All Scrollable Custom Controls**:
  - **Uniform-height controls (`NaiveDataTable`, `NaiveTree`, `NaiveTreeSelect`, `NaiveTimePicker`, `NaiveCascader`)**: compute visible `[firstRow, lastRow]` and `HitTestRow` in **O(1)** via arithmetic against `context.GetClipBoundsLocal()` (`Rect?`), dropping 60-row time columns or 1,000-row tables down to ~8–20 visible rows per frame without storing per-frame `_rowRects`.
  - **Variable-height controls (`NaiveMenu`, `NaiveSelect`, `NaiveAutoComplete`)**: cache `_rows`/`_entryRects` (`EnsureEntryRects`) and binary-search (`O(log N)`) both the first visible entry and pointer hit testing.
- **Eliminating Per-Frame Render Allocations & C# Static Field Ordering**:
  - Reuse scratch arrays (e.g., `_colWidths` in `NaiveDataTable`), eliminate LINQ (`Any`/`Select`) inside `OnRender` (`NaiveCascaderFilterList`), and guard `Cursor` property updates (`if (Cursor != next) Cursor = next;`) in `OnMouseMove`.
  - Replace per-frame `new StrokeStyle { ... }` (`NaiveSpinClock`, `NaiveProgress`, `NaiveButton`, `NaiveDivider`, `NaiveUpload`) with `private static readonly StrokeStyle` fields — and **always declare `DashPattern` / `DashedPattern` arrays *before* the `StrokeStyle` field that references them**, because C# executes static field initializers strictly in textual declaration order (declaring `DashedStrokeStyle` before `DashedPattern` silently sets `DashArray = null`).

## 20. Directional Popover Arrows, Hover-Bridge Backdrops & GPU Carousels (`NaivePopover`, `NaiveTooltip`, `NaivePopselect`, `NaiveCarousel`)

- **Keeping Directional Popover Arrows Inside `Bounds` (`NaivePopoverSurface`)**:
  - Drawing a triangular pointer protruding outside `NaivePopoverSurface.Bounds` risks retained-surface dirty-rect clipping or leftover pixels on dismiss.
  - **Proven Fix**: Measure the card first at `ArrowSide = None`, resolve 12-way placement and exact `arrowCenterOffset` (aligned to trigger center even when the card is clamped near a viewport edge), then call `surface.ConfigureArrow(arrowSide, arrowOffset)` which adds `ArrowHeight` (`6px`) to `Padding` on the arrow edge and compensates `surface.Margin` by `-ArrowHeight` on `Top`/`Left` sides, followed by `backdrop.InvalidateArrange(); surface.InvalidateMeasure(); surface.InvalidateArrange(); window.PerformLayout();`. Overlap the triangle base `1px` into `cardRect` to eliminate subpixel seams, cache fill/stroke `PathGeometry` keyed on `(cardRect, side, offset)`, and stroke only the two exposed diagonal legs via `context.DrawPath(path, new Pen(color, 1.25, ArrowBorderStrokeStyle))` so white Light-mode arrows stay crisp over white pages.
- **Hover Pass-Through Backdrops & `KeepAliveOnHover` (`NaiveAnchoredOverlayBackdrop`)**:
  - **Trap**: Setting `IsHitTestVisible = false` on a hover backdrop disables hit-testing for its child `NaivePopoverSurface` too, breaking `KeepAliveOnHover` and interactive buttons inside tooltips/popovers.
  - **Proven Fix**: Keep `IsHitTestVisible = true` and override `OnHitTest(Point)` returning `ReferenceEquals(hit, this) ? null : hit` when `!_captureBackdropClicks`. Outside pointers pass through transparently while the floating surface (and its arrow bridge!) remains hit-testable.
  - For `NaivePopoverTrigger.Focus`, wire `NaiveInput.InputFocused`/`InputBlurred` when wrapping a `NaiveInput` (whose focus lives on its inner `TextBox`) and `UIElement.GotFocus`/`LostFocus` for standard focusable triggers.
- **Zero-Layout GPU Carousel Transitions & Multi-Slide Math (`NaiveCarousel`)**:
  - Arrange visible slides at their resting window-space positions when idle so interactive controls inside slides hit-test accurately; during transitions/dragging, translate by `(targetOrigin - restingOrigin)` in `RenderSubtree` with zero per-frame layout passes, then call `InvalidateArrange()` once in `AnimationClock.CompletedCallback`. For `Fade`, mutate `UIElement.Opacity` ONLY inside `AnimationClock.TickCallback`, never inside `RenderSubtree`.
  - **Multi-slide wrap pivot**: symmetric wrapping at `count * 0.5` misplaces slide `2` to `-2` when `SlidesPerView = 3` and `count = 4`. Use `wrapPivot = Math.Max(GetEffectiveSlidesPerView(), count * 0.5)` for non-centered `Slide` layout while keeping `count * 0.5` in `ComputeShortestDelta`.
  - **3D `Card` corner budget**: ensure `CardExtentRatio * SideCardScale * 0.5 + CardOffsetRatio < 0.5` (`0.56 * 0.83 * 0.5 + 0.25 = 0.4824`) so flanking side cards keep their full rounded outer corners unclipped inside `Bounds`.

## 21. Hybrid Virtualized Data Tables, Native Embedded `ScrollBar` Direct-Jump & Loading Locks (`NaiveDataTable<TItem>`, `NaivePagination`)

- **Composite `UserControl` Default Border Inset & Hidden `StackPanel` Spacing**:
  - `UserControl` in MewUI 0.22.1 defaults to `BorderThickness = 1.0` (`+2px` total height/width). Composite wrappers like `NaiveDataTable` and `NaiveSpin` MUST explicitly set `BorderThickness = 0.0; Padding = new Thickness(0.0);` so `MaxHeightOverride` clamps accurately (`DesiredSize.Height <= maxHeight`).
  - Detach optional footer bars (`_paginationHost`) from `_rootStack` (and set `Spacing = 0.0`) when pagination is hidden so non-paginated tables don't carry an invisible 12px gap at the bottom.
- **Embedding Native MewUI `ScrollBar` with Seamless Edge-to-Edge Rows & Pinned-Column Hairlines**:
  - **Trap 1 (Visual mismatch)**: Custom-drawn `12px` solid-background track boxes + inner divider hairlines look abrupt and heavy next to MewUI's built-in `ScrollViewer` (which renders a sleek `4px` rounded pill inside a transparent `10px` `Theme.Metrics.ScrollBarHitThickness` strip).
  - **Trap 2 (Right-edge notch & overpainted pinned-column dividers)**: Clipping `RenderBody` to `contentW = rect.Width - barHit` leaves a `10px` vertical notch on striped/hovered rows and horizontal dividers behind the transparent `_vScrollBar`. Meanwhile, drawing row `r`'s horizontal divider at `rowY + rowH` gets overpainted by row `r + 1`'s opaque pinned-column (`Fixed = Left/Right`) fill starting at `rowY_next`.
  - **Proven Fix**: Mount real `Aprillz.MewUI.Controls.ScrollBar` instances (`_vScrollBar`, `_hScrollBar`) as children of the grid panel. Reserve `Theme.Metrics.ScrollBarHitThickness` from column widths (`contentW`) so right-aligned cells never collide with the thumb, but pass `fullWidth = rect.Width` into `RenderBody` so row fills, expanded areas, and horizontal dividers extend edge-to-edge behind the transparent scrollbar. Draw horizontal row dividers at `rowY + rowH + expH - 0.5` (inside row `r`'s own band) so row `r + 1`'s pinned-column background never erases them.
- **Direct Empty-Track Jump on Sealed `Aprillz.MewUI.Controls.ScrollBar` (10,000+ Rows)**:
  - **Root Cause**: `Aprillz.MewUI.Controls.ScrollBar` is `sealed` and its `OnMouseDown` steps only by `LargeChange` (1 viewport, e.g., `208px` out of `360,000px` for 10,000 rows — `0.07%` per click!). Furthermore, `ScrollBar.OnMouseDown` invokes `base.OnMouseDown(e)` (firing public `UIElement.MouseDown`) **before** its own track-click logic, and does **NOT** check `if (e.Handled) return;` afterward.
  - **Exact Internal Geometry (AOT-Safe via Public `Theme.Metrics`)**: `ScrollBar`'s track is symmetrically inset by `inset = Math.Max(0, (crossLen - ScrollBarThickness) * 0.5)` (`3px` at `HitThickness = 10`, `Thickness = 4`), with `trackLen = mainLen - inset * 2` and `thumbLen = Clamp(trackLen * (ViewportSize / (range + ViewportSize)), Min(trackLen, ScrollBarMinThumbLength), trackLen)`.
  - **Proven Fix**:
    - Hook `bar.MouseDown`: if the pointer hits the existing thumb (`[thumbStart, thumbStart + thumbLen]`), do nothing so native drag preserves exact grab offset; if it hits empty inner track (`[inset, mainLen - inset]`), set `bar.Value` so the thumb centers on the click coordinate and leave `e.Handled = false` — `ScrollBar.OnMouseDown` immediately finds the thumb *now under the pointer* across the entire cross-axis hit width and seamlessly enters native thumb drag!
    - In `OnHitTest`, route clicks inside the `3px` outer end-caps (`localPos < inset || localPos > mainLen - inset`) to the parent grid surface and handle them in parent `OnMouseDown` (jumping directly to `Minimum`/`Maximum` with `e.Handled = true`), preventing `ScrollBar.OnMouseDown` from firing a spurious `±LargeChange` bounce at `Value = 0`.
- **Locking External Pagination & Embedded ScrollBars During `Loading = true` & Sync Feedback Guard**:
  - Wrapping only `_gridSurface` inside `NaiveSpin` leaves sibling `_paginationHost` controls outside the spin mask clickable while `Loading = true`. Explicitly disable `_pagination.IsEnabled`, `_pageSizeButton.IsEnabled`, `_pageSizePicker.Disabled`, `_vScrollBar.IsEnabled`, and `_hScrollBar.IsEnabled` whenever `Loading` toggles, close active column filter popovers, guard `OnMouseDown`/`OnMouseWheel`/`HandleScrollBarTrackJump`, and dim the active page border in `NaivePagination` (`IsEffectivelyEnabled ? palette.Primary : palette.Border`).
  - Because `NaivePagination.Page`'s setter raises `PageChanged` whenever its value changes, wrap programmatic `_pagination.Page = _page` updates in a `_syncingPagination` flag (and wrap `_vScrollBar`/`_hScrollBar` sync in `_syncingScrollBars`) to prevent re-entrant fetch or layout loops.
- **Big-Data Performance & C#/MewUI Details (`10,000+` Rows)**:
  - Short-circuit `RebuildMountedElements()` in O(1) before iterating rows when no column defines `RenderCell` and `!HasExpandColumn`; combine with O(log N) binary-search `FindFirstVisibleRow` and `context.GetClipBoundsLocal()` intersection so 10,000–50,000 rows scroll smoothly at 60/120 FPS.
  - `GetTextRunStyle()` is defined on `Control`, not `Panel` (expose via an internal helper on the owning `UserControl`). Pass `in TextRunStyle` as an explicit parameter to local functions (capturing `in` parameters in local functions fails with `CS1628`).
  - In sortable/filterable header cells, compute text width as `cw - leftPad (12) - rightIconPad` rather than `cw - 24 - iconWidth` so narrow sortable columns (e.g., `No` at `56px`) don't truncate to `...`.

## 22. Deep Audit Hardening: Defensive Collections, Boundary Math, O(1) Indices & Complete Teardown

Distilled from the repository-wide correctness & performance review (`NaiveDataTable`, `NaiveTransfer`, `NaiveTreeSelect`, `NaiveSelect`, `NaiveCascader`, `NaiveHighlight`, `NaiveDatePicker`, `NaiveHeatmap`, `NaiveInputNumber`, `NaiveModal`, `NaiveDrawer`, `NaiveUpload`, `NaiveColorPicker`, `NaiveSpinClock`, `NaiveMenu`):

- **Self-Writeback & Deferred-Enumeration Corruption**:
  - **Bug**: Calling `_options.Clear(); _options.AddRange(options);` silently empties the control when a caller runs `ctrl.SetOptions(ctrl.Options)` or `ctrl.SetOptions(ctrl.Options.Where(...))`, and leaves the control empty if an iterator throws partway through.
  - **Fix**: Always materialize into `List<T> next = [.. incoming];` *before* mutating backing collections, and pass defensive snapshots (`[.. _targetKeyOrder]`) to event delegates so subsequent mutations never alter captured event arguments.
- **Collision-Free Default Keys, Virtualized `RenderCell` & Two-Pass Pinned Hit-Testing (`NaiveDataTable`)**:
  - **Bugs**: Falling back to `item?.ToString()` caused duplicate key collisions; `ToggleAllChecked` called `List.Remove` in a loop (`O(n²)`); `RenderCell` mounted every row eagerly on 10k-row tables; and horizontally scrolled center `RenderCell` controls sitting beneath a `Fixed = Left/Right` column intercepted clicks intended for the pinned column.
  - **Fixes**: Cache synthetic unique default keys (`_defaultRowKeys`) with per-pass duplicate disambiguation; replace looped `List.Remove` with `HashSet` + `RemoveAll` (`O(n)`); index mounted cell/expand hosts in `Dictionary` (`O(1)`); window-mount `RenderCell` elements to `[firstVisible - buffer, lastVisible + buffer]` when `MaxHeightOverride.HasValue && rows.Count > 64` (synced inside `SetScrollOffsets`); and in `OnHitTest`, test pinned-column regions first (returning `this` for pure-text pinned cells) before falling through to center `RenderCell` children.
- **O(1) Option Indexing, Cached Cascade Indeterminate State & In-Place Custom Highlight**:
  - Maintain ordinal `Dictionary<string, T>` indices rebuilt on `SetOptions`/`SetGroupedOptions`/`CompleteAsyncLoad`/`EnsureTagOptionMaterialized` (`NaiveTransfer`, `NaiveSelect`, `NaiveTreeSelect`) to eliminate `O(K × N)` lookups (dropping 5,000-item `SetValues` from multi-second stalls to ~20–70ms).
  - Precompute `_indeterminateKeys` in `NaiveTreeSelect.UpdateAncestorCascadeStates()` (one bottom-up pass) so `ComputeNodeCheckState` runs in O(1) during `OnRender` instead of walking subtrees per visible row.
  - Track `NaiveSelectCustomRowHost` instances in `_activeCustomRows` and call `host.SetHighlighted(bool)` in place on arrow-key navigation instead of rebuilding the entire custom option `StackPanel`.
  - In `NaiveMenu.RenderHorizontal`, cache horizontal `_rows` and `_horizontalDividers` via `EnsureHorizontalRows()` (matching `EnsureVerticalRows`) instead of clearing and re-measuring on every frame.
- **Boundary Arithmetic, ReDoS & Headless Exception Storms**:
  - **`DateOnly` (`NaiveDatePicker`, `NaiveHeatmap`)**: Compute ranges and 42-cell grids via clamped `DayNumber` (`SafeAddDays` / `TryComputeCalendarCellDate` returning `null` for out-of-range cells), clamp dual-month left panes (`9999-12 -> 9999-11`), and disable boundary navigation arrows at year `0001`/`9999`.
  - **`decimal` (`NaiveInputNumber`)**: Align `[Min, Max]` to `Precision` via integer/fractional split (avoiding decimal overflow near `decimal.MaxValue`) and verify headroom before `val ± Step`.
  - **ReDoS & Headless Per-Char Exceptions (`NaiveHighlight`)**: Pass `TimeSpan.FromMilliseconds(250)` to `Regex.Matches` and catch `RegexMatchTimeoutException`; resolve `GetGraphicsFactory()`/`GetDpi()`/`GetTextRunStyle()` **once** at the start of `LayoutTokens` (not per token — throwing `InvalidOperationException` per CJK char slows 2,000-char headless measurement >100×) and cache `LayoutTokens` keyed on `(maxWidth, dpi, fontFamily)`.
- **Complete Resource & Async Lifecycle Hygiene**:
  - **Never leave `TaskCompletionSource` hanging on window close**: `NaiveModal.ShowOverlayAsync` and `NaiveDrawer.Show` subscribe `owner.Closed` (unsubscribing in `Complete`/`FinalizeClose`) to cancel animations, detach overlays, and resolve the task; `NaiveDrawerOverlayHost` also stops its `AnimationClock` in `OnVisualRootChanged(..., null)`.
  - **Dispose every `DispatcherTimer`**: Always call `.Stop(); .Dispose();` (`NaiveCarousel`, `NaiveCountdown`, `NaivePopover`, `NaivePopselect`), not just `.Stop()`.
  - **Guard `async void` UI callbacks**: Wrap `await FileDialog.OpenFilesAsync(...)` in `NaiveUpload.BrowseFilesAsync` with `try/catch` and verify `!_isDisposed && IsEffectivelyEnabled` + visual attachment after `await`.
  - **Mouse capture & zero-alloc VSync**: Capture/release mouse on drag canvases (`NaiveColorSpectrumCanvas`) across `OnMouseDown`/`OnMouseUp`/`OnVisualRootChanged(..., null)`/`OnDispose()`; reuse a static `List<UIElement> TickSnapshot` buffer in `NaiveSpinClock.HandleFrameTick` (cleared in `finally`) to avoid per-frame array allocations without retaining closed controls.

## 23. NativeAOT Built-in Internationalization (`NaiveI18n` & `NaiveLocale`)

- **Architecture**:
  - `NaiveLocale` (`sealed record` in `src/MewUI.NaiveUI/Localization/NaiveLocale.cs`) holds all built-in strings, calendar arrays (`WeekdaysMin`, `WeekdaysShort`, `MonthsShort`, `QuartersShort`), and locale-aware formatters (`FormatPageSize`, `FormatTotalItems`, `FormatTransferCount` including Russian Slavic plural rules) with zero runtime reflection.
  - `NaiveI18n` (`src/MewUI.NaiveUI/Localization/NaiveI18n.cs`) exposes `Current` (default `NaiveLocale.EnUS`), `Changed`, `SetLocale(...)`, `UseSystemCulture()`, and `Reset()`, mirroring `NaiveTheme`.
  - Built-in presets cover 6 languages: `EnUS`, `ZhCN`, `ZhTW`, `JaJP`, `KoKR`, `RuRU` (`NaiveLocale.BuiltInLocales`), with `FromName` / `FromCulture` handling regional/script variants (`zh-Hans`/`zh-SG` -> `ZhCN`, `zh-Hant`/`zh-HK`/`zh-TW` -> `ZhTW`, underscore tags, fallback -> `EnUS`).
- **Property Override & Nullable-Hide Pattern**:
  - Standard strings (`Description`, `Placeholder`, `EmptyText`, `ButtonText`, etc.): store `private string? _customFoo;` and expose `get => _customFoo ?? NaiveI18n.Current.Foo;`. Parameterless constructors (and nullable optional parameters like `NaiveInput(string? placeholder = null)`, `NaiveSelect(string? placeholder = null)`, `NaivePopconfirm(Element target, string? message = null)`) leave `_customFoo == null` so controls track live locale switches automatically while preserving explicit overrides.
  - Nullable hide-button properties (`NaiveModalOptions.PositiveText`/`NegativeText`, `NaivePopconfirm.PositiveText`/`NegativeText`): track `private bool _hasCustomPositiveText;` alongside `private string? _positiveText;` so `NegativeText = null` still hides the Cancel button instead of falling back to `NaiveI18n.Current.Cancel`.
- **Leak-Free Live Updates & Multi-Language Layout Safety**:
  - Subscribe to `NaiveI18n.Changed` inside `OnVisualRootChanged` ONLY when `newRoot is not null` (idempotent via `_localeSubscribed`, immediately calling `ApplyLocale()` on attach in case the locale changed before mounting), and unsubscribe in BOTH `OnVisualRootChanged(..., null)` and `OnDispose()`.
  - Never hardcode English-width boxes for localized buttons or legends: Russian labels (`"Подтвердить"`, `"Очистить"`, `"Меньше"`, `"Больше"`) require dynamic width measurement (`NaiveTextDrawing.Measure` + horizontal padding, clamped to a minimum width) as implemented in `NaiveDatePicker.MeasureFooterButtonWidth` and `NaiveHeatmap.OnRender`.
  - Store locale-independent indices (such as `(int Column, int Month)` in `NaiveHeatmap._monthLabels`) rather than pre-formatted localized strings so runtime locale switches only need `InvalidateVisual()`.
  - In xUnit tests that call `NaiveI18n.SetLocale(...)`, always restore default state with `NaiveI18n.Reset()` inside `finally`.
