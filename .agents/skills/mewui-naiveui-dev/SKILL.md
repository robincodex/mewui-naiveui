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
7. **Coordinate & Clipping Discipline**:
   - `OnRender` draws in window/surface coordinates (`Bounds`), while `e.GetPosition(this)` returns local `(0, 0)`-relative coordinates.
   - MewUI `Control` does not clip to `Bounds` by default — wrap full-bleed decorative graphics in `context.Save(); context.SetClip(Bounds); ... context.Restore();`, and inset bordered containers with full-bleed sub-surfaces (`NaiveCard` Cover/Action) by `1px` so children never paint over the 1px hairline border.
   - Use `PathGeometry` (`MoveTo`/`LineTo`/`Arc`/`Close`) whenever selective per-corner rounding is needed (`NaiveButtonGroup`, `NaiveCard` bottom Action bar).
8. **Input Padding & Native OS Dialogs**:
   - Always configure `Control.PaddingProperty` in both `CreateInputStyle<TControl>` and `CreateValidationInputStyle`; pill-rounded inputs (`NaiveRound`) need extra horizontal padding (`12–20px`) so the caret clears the rounded end arcs.
   - Native OS modal dialogs (`Window.ShowDialogAsync`) must suppress inner card `DrawBoxShadow`, fill flat edge-to-edge, dock footer buttons at the bottom, and use `WindowSize.FitContentHeight(width, maxHeight)` to avoid bottom blank space and inner-shadow artifacts.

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
