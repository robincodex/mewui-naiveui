# MewUI.NaiveUI

A **NaiveUI** design system theme pack and extended component library for [**Aprillz.MewUI**](https://github.com/aprillz/MewUI), extracted directly from `NaiveUI-Design-Library-zh-CN.sketch`.

## Highlights

- **Authentic Light & Dark Design Tokens** — Light (`#18A058`) and Dark (`#63E2B7`) palettes, typography scales, borders, shadows, and control heights extracted into a reproducible JSON snapshot (`design/naive-tokens.json`).
- **Runtime Theme Switching & Overrides** — Switch Light/Dark dynamically with `NaiveTheme.ToggleDarkMode()` and customize brand accents, corner radius, or font family via `NaiveThemeOverrides`.
- **Built-in Internationalization (i18n)** — Zero-reflection `NaiveI18n` & `NaiveLocale` localization covering built-in button labels, placeholders, empty states, calendar headers, and pluralized counts across 6 built-in languages (`EnUS`, `ZhCN`, `ZhTW`, `JaJP`, `KoKR`, `RuRU`) with live runtime switching and `with`-expression overrides.
- **Two-Layer Architecture** — Skins built-in MewUI controls (`Button`, `TextBox`, `MultiLineTextBox`, `PasswordBox`, `NumericUpDown`, `ComboBox`, `CheckBox`, `RadioButton`, `ToggleSwitch`, `ProgressBar`, `Slider`) via `StyleSheet` and fluent extensions, plus 35+ extended `Naive*` controls.
- **NativeAOT & Cross-Platform** — Multi-targets `net8.0;net10.0`, depends exclusively on `Aprillz.MewUI.Core`, enables `IsAotCompatible` and `IsTrimmable`, and renders all 24 built-in vector icons purely via `PathGeometry` with zero external font/image assets.

## Quick Start

```csharp
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI;
using MewUI.NaiveUI.Controls;

// 1. Register host platform and rendering backend required by Aprillz.MewUI 0.22+
Win32Platform.Register();
Direct2DBackend.Register();

// 2. Apply NaiveUI theme defaults (and optional locale) before starting the application loop
NaiveTheme.Apply(ThemeVariant.Light);
NaiveI18n.SetLocale(NaiveLocale.ZhCN); // EnUS, ZhCN, ZhTW, JaJP, KoKR, RuRU, or NaiveI18n.UseSystemCulture()

Window window = new Window
{
    Title = "Hello NaiveUI for MewUI",
    StartupLocation = WindowStartupLocation.CenterScreen,
}.Resizable(840, 560);

window.UseNaiveTheme();

NaiveButton toggleBtn = new NaiveButton("Toggle Dark Mode")
    .Type(NaiveButtonType.Primary)
    .SetIcon(NaiveIconKind.Moon);

toggleBtn.Click += () =>
{
    NaiveTheme.ToggleDarkMode();
    NaiveMessage.Success(window, NaiveTheme.IsDark ? "Dark Mode enabled" : "Light Mode enabled");
};

window.Content = new StackPanel
{
    Spacing = 14,
    Padding = new Thickness(24),
}.Children(
    new NaiveGradientText("MewUI.NaiveUI", NaiveStatus.Success),
    new NaiveAlert("Ready", "Built-in MewUI controls and Naive* components share one live theme.", NaiveStatus.Info),
    toggleBtn
);

Application.Run(window);
```

## Component Catalog

| Category | Components & Extensions |
| --- | --- |
| **Theme, i18n & Built-in Skins** | `NaiveTheme`, `NaivePalette`, `NaiveThemeMetrics`, `NaiveThemeOverrides`, `NaiveStyleNames`, `NaiveI18n`, `NaiveLocale` (`EnUS`, `ZhCN`, `ZhTW`, `JaJP`, `KoKR`, `RuRU`), fluent extensions for `Button`, `TextBox`, `PasswordBox`, `MultiLineTextBox`, `NumericUpDown`, `ComboBox`, `CheckBox`, `RadioButton`, `ToggleSwitch` |
| **General & Icons** | `NaiveIcon` / `NaiveIcons` (24 built-in vector icons + custom SVG Path), `NaiveButton` (Secondary, Tertiary, Quaternary, Ghost, Dashed, Text, Strong, Block, Custom Color, Left/Right Icon, Round, Circle, Loading, Click Wave), `NaiveButtonGroup`, `NaiveTag` (Primary/Semantic, Custom Color, Leading Icon & Avatar, Round, Strong, Borderless, Disabled, Closable + TriggerClickOnClose, Animated Checkable), `NaiveCard` (Cover, Header/Extra, Footer, Tinted Action, Hard/Soft Segmented, Embedded, Animated Hover), `NaiveDivider`, `NaiveAvatar`, `NaiveBadge` (numeric counters, `Max` overflow, string labels, `Dot`, `ShowZero`, `Show`, VSync `Processing` pulse ripple, custom colors & `Offset`), `NaiveCollapse`, `NaiveSplit` (Horizontal/Vertical draggable split panes, Ratio/Pixel units, Min/Max clamping, custom `#resize-trigger`, Disabled, nested splits), `NaiveDropdown`, `NaivePageHeader`, `NaiveText`, `NaiveHeading`, `NaiveGradientText` |
| **Navigation** | `NaiveMenu` (Vertical & Horizontal modes, Inverted `#001428` theme, Accordion submenus, Item Groups & Dividers, Extra badges, collapsed icon rail with floating popup submenus, `ShowOption`), `NaiveTabs` (Line / Bar / Segment / Card with VSync sliding active indicator, Top/Bottom/Left/Right placements, `JustifyContent`, `Prefix`/`Suffix` slots, `Addable` & `Closable`, `BeforeLeave` guard, sizes, icons), `NaiveBreadcrumb`, `NaiveSteps`, `NaivePagination`, `NaiveBackTop` |
| **Data Entry & Forms** | `NaiveInput`, `NaiveInputGroup` / `NaiveInputGroupLabel` (Text, Password with click/hold eye toggle, Textarea, Pair, Prefix/Suffix, Clearable, Loading, MaxLength & ShowCount, AllowInput, Round, sizes, validation status), `NaiveInputNumber` (nullable decimal, Min/Max/Step/Precision, Right/Both steppers, ShowButton, Clearable, Prefix/Suffix, custom Format/Parse & Validator, keyboard stepping, sizes, validation status), `NaiveColorPicker` (powered by MewUI's built-in `ColorPicker` in Panel/Wheel/Both modes, HEX/RGB/HSL/HSV live input, alpha channel & checkerboard, preset swatches, `ShowPreview`, Confirm/Clear actions, sizes, validation status), `NaivePopselect` (anchored popup option picker with single & multiple selection, grouped options, size tiers, scrollable overflow, directional pointer arrow, 12-way placement, `FormatLabel`/`RenderLabel`, `#header`/`#action`/`#empty` slots, keyboard navigation), `NaiveSelect` (single & multiple tags, `MaxTagCount` / responsive, grouped options, client & remote filtering, dynamic `Tag` creation, `FallbackOption`, custom `RenderLabel`/`RenderOption`/`RenderTag`, `#header`/`#action`/`#empty` slots, clearable, loading, checkmark toggle, sizes, validation status), `NaiveTreeSelect` (hierarchical tree dropdown with single/multiple tags, tri-state `Checkable` & `Cascade` checkboxes, `All`/`Parent`/`Child` check strategies, `ShowPath` & `Separator`, inline `Filterable` with auto-expanding ancestor paths, async lazy `OnLoad` with chevron spinner, `OverrideNodeClickBehavior`, `ShowLine`, `MaxTagCount` / responsive, `#header`/`#action`/`#empty` slots, sizes, validation status, `NaiveInputGroup` joining), `NaiveAutoComplete` (dynamic & grouped options, custom label/row renderers, `get-show`, `blur-after-select`, `clear-after-select`, prefix/suffix, clearable, loading, keyboard navigation), `NaiveSwitch` (rubber-band glide, sizes, square/pill, rail text, thumb icons, loading), `NaiveSlider` (single & dual-thumb range with smooth handle crossing, decimal `Step`, `Marks` with active dots & labels, `StepToMarks` (`step="mark"`), horizontal/vertical & `Reverse` orientations, scroll-aware overlay value tooltips with `FormatTooltip`/`ShowTooltip`/`TooltipPlacement`, keyboard stepping, `ThumbIcon` & custom `RenderThumb` (`#thumb`), `DragStarted`/`DragEnded` events, semantic validation status), `NaiveForm` & `NaiveFormItem`, `NaiveDatePicker` (Date, DateTime, dual-calendar DateRange & DateTimeRange, Month, Year, Quarter, Week, top editable Date + embedded `NaiveTimePicker` header bar with `TimePickerFormat`, shortcuts, disabled-date predicate, actions, inline Panel mode), `NaiveTimePicker` (stateless scrollable Hour/Minute/Second/AM-PM columns with auto-scroll, 12-hour mode, format-driven columns, custom steps/lists, per-unit disabled callbacks, actions, sizes, validation statuses), `NaiveCascader` (single/multiple with cascading tri-state checkboxes, `All`/`Parent`/`Child` check strategies, hover/click expand, path filtering, remote async lazy loading, `#action` footer, `ShowPath`, `MaxTagCount`), `NaiveUpload` (Button & Dragger modes), `NaiveRate` (whole & half stars), `NaiveTransfer` (modern NaiveUI unified split pane with instant source-checkbox sync, target remove `×` buttons, Select all / Clear headers, independent source/target search filters, custom label & source-list renderers, sizes, validation status), `NaiveDynamicInput` / `NaiveDynamicInput<TItem>` (Input & Pair presets, up/down sort buttons, custom row & action slots, `OnCreate`/`OnRemove` hooks, min/max bounds, sizes, validation status), `NaiveDynamicTags` (inline tag chips + dashed `+` trigger / inline editor, semantic types, custom colors, round/sizes, `Max`, `OnCreate`, custom `RenderTag`/`RenderTrigger`/`RenderInput` slots, validation status) |
| **Data Display** | `NaiveCarousel` (Slide / Fade / Card 3D focus effects, Horizontal/Vertical directions, multi-slide `SlidesPerView` + `SpaceBetween`, VSync `AnimationClock` transitions, autoplay with hover pause, mouse dragging, wheel & keyboard navigation, built-in arrows/dots, custom `RenderArrow`/`RenderDots` slots), `NaiveDataTable<TItem>` (AOT-safe typed columns, checkbox/radio row selection with tri-state Select All, multi-column priority sorting, anchored filter popovers, custom `RenderCell` elements, expandable `RenderExpand` rows, hierarchical `ChildrenSelector` tree data, 2-level grouped headers, interactive column resizing, sticky headers & fixed Left/Right columns with `MaxHeight`/`ScrollX`, summary row, `Loading` spin overlay, `SingleLine`/`SingleColumn`/`Striped`, integrated `NaivePagination` & size picker, `#empty` slot), `NaiveTree` (expand/collapse + cascading checkboxes), `NaiveList` / `NaiveListItem` / `NaiveThing` (bordered cards, header/footer, hoverable/clickable rows, prefix/suffix, indented rich items), `NaiveMarquee` (VSync continuous horizontal ticker with `AutoFill`, `Left`/`Right` direction, `Speed`, `PauseOnHover`, text or rich components), `NaiveImage` / `NaiveImageGroup` (object-fit modes, rounded corners, fallback/error states, fullscreen lightbox with zoom/rotate/flip/pan & gallery prev/next), `NaiveStatistic`, `NaiveNumberAnimation` (VSync numeric counter with precision, separators, affixes, Play/Reset), `NaiveHighlight` (multi-pattern literal/regex keyword highlight pills with line wrapping), `NaiveHeatmap` (calendar activity heatmap with 5 Light/Dark color themes, custom `ActiveColors`, hover tooltips, legend, loading skeleton), `NaiveTimeline`, `NaiveEmpty` (4 size tiers, minimalist tray vector icon, `#icon`/`#description`/`#extra` slots), `NaiveCountdown` (monotonic clock with `0..3` precision, VSync sub-second updates, pause/resume `Active`, `Reset()`, `Finished`, custom `RenderText`/`RenderContent`), `NaiveQrCode` (pure-C# NativeAOT ISO/IEC 18004 QR encoder Versions 1–40, UTF-8 byte mode, L/M/Q/H Reed-Solomon EC, custom colors/padding/corner radius, centered `IconImage`/`IconKind`/`IconText`/`RenderIcon` badges), `NaiveWatermark` (scoped & fullscreen `OverlayLayer` click-through tiled watermarks, multi-line text with `TextAlign`, `Cross` stagger, `Rotate`/`GlobalRotate`, raster `Image` & vector `IconKind`/`IconPathData`, `Debug` tile grid) |
| **Feedback & Overlays** | `NaiveAlert` (semantic banners, smooth VSync dismiss fade/collapse, `BeforeClose`/`AfterLeave`, `Restore`, `Bordered`, `#header`/`#icon` slots), `NaiveSkeleton` (VSync breathing shimmer placeholders for Text lines with 60% last line, Circle, Round, Sharp, Repeat), `NaiveSpin` (standalone & content overlay), `NaiveProgress` (Line with `Processing` shimmer, Circle, Dashboard gauge with `GapDegree`, concentric `MultipleCircle`, custom colors/radii/formatters), `NaiveMessage`, `NaiveNotification` (4 corners), `NaiveModal` (`OverlayLayer` + native `ShowDialogAsync`), `NaiveDrawer` (4 edges), `NaivePopover` (12-way placements, directional pointer arrow, Click/Hover/Focus/Manual triggers, hover delay/keep-alive, rich custom content), `NaiveTooltip` (dark inverted floating tooltip built on `NaivePopover` with directional arrow, 12-way placement, hover delay/duration & `KeepAliveOnHover`, Focus/Click/Manual triggers, custom `TooltipContent`), `NaivePopconfirm` (post-layout Top/Bottom/Left/Right placement with directional pointer arrow, `#icon`/`#action` slots, nullable buttons, `BeforeConfirm`), `NaiveResult` |

## Interactive Gallery Demo

Run the interactive Gallery sample (`samples/MewUI.NaiveUI.Gallery`) to explore every component, live Light/Dark mode switching, and primary accent overrides:

```powershell
dotnet run --project samples/MewUI.NaiveUI.Gallery
```

## Design Token Extraction

Re-extract tokens and vector icon geometries from a NaiveUI Sketch library file into `design/naive-tokens.json`:

```powershell
python tools/extract_sketch_tokens.py --sketch path/to/NaiveUI-Design-Library-zh-CN.sketch --output design/naive-tokens.json
```

## Development Commands

```powershell
# Format and check with CSharpier
csharpier format .
csharpier check .

# Build solution (Debug & Release with AOT/Trim analyzers)
dotnet build MewUI.NaiveUI.slnx
dotnet build src/MewUI.NaiveUI/MewUI.NaiveUI.csproj -c Release

# Run unit tests
dotnet test MewUI.NaiveUI.slnx

# Pack NuGet package
dotnet pack src/MewUI.NaiveUI/MewUI.NaiveUI.csproj -c Release -o artifacts/nupkg
```
