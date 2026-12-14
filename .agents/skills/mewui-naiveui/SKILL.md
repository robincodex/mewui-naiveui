---
name: mewui-naiveui
description: >-
  Usage guide and API reference for building desktop UIs with MewUI.NaiveUI
  (NaiveUI theme pack and extended controls for Aprillz.MewUI). Use whenever
  creating, styling, theming, or debugging C# screens, forms, tables, modals,
  drawers, toasts, or Naive* components with MewUI.NaiveUI and Aprillz.MewUI.
---

# MewUI.NaiveUI Component Usage Guide

`MewUI.NaiveUI` provides a two-layer NaiveUI design system for `Aprillz.MewUI` (`0.22.1+`):

1. **Theme & StyleSheet Layer (`MewUI.NaiveUI`)**: Automatically skins built-in MewUI controls (`Button`, `TextBox`, `MultiLineTextBox`, `PasswordBox`, `NumericUpDown`, `ComboBox`, `CheckBox`, `RadioButton`, `ToggleSwitch`, `ProgressBar`, `Slider`) with Sketch-extracted Light/Dark tokens and fluent extensions.
2. **Extended Components (`MewUI.NaiveUI.Controls`)**: 35+ NativeAOT-compatible `Naive*` controls with zero runtime reflection and pure `PathGeometry` vector icons.

## Required Imports

```csharp
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI;
using MewUI.NaiveUI.Controls;
```

## Minimal Application Bootstrap

Follow this exact startup sequence when building an app with `Aprillz.MewUI` 0.22+ and `MewUI.NaiveUI`:

```csharp
using System.Runtime.InteropServices;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI;
using MewUI.NaiveUI.Controls;

[STAThread]
static void Main()
{
    // 1. Register platform host + graphics backend explicitly (required by MewUI 0.22+ for NativeAOT).
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    {
        Win32Platform.Register();
        Direct2DBackend.Register();
    }
    else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
    {
        MacOSPlatform.Register();
        MewVGMacOSBackend.Register();
    }
    else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
    {
        X11Platform.Register();
        MewVGX11Backend.Register();
    }

    // 2. Apply NaiveUI defaults BEFORE Application.Run(window).
    NaiveTheme.Apply(ThemeVariant.Light);

    // 3. Create window with .Resizable(w, h) or .Fixed(w, h) and attach NaiveUI stylesheet.
    Window window = new Window
    {
        Title = "My NaiveUI App",
        StartupLocation = WindowStartupLocation.CenterScreen,
    }.Resizable(1080, 720);

    window.UseNaiveTheme();

    window.Content = new NaiveCard("Welcome")
        .Body(new NaiveText("NaiveUI theme is active."));

    Application.Run(window);
}
```

## Critical MewUI 0.22+ & NaiveUI Gotchas

- **Explicit platform registration**: Never call `Application.Run(window)` without registering a platform (`Win32Platform` / `MacOSPlatform` / `X11Platform`) and backend (`Direct2DBackend` / `GdiBackend` / `MewVG*Backend`). Missing registration throws `InvalidOperationException: No platform host registered` (silently hidden in `WinExe` apps).
- **Runtime theme switching**: Always switch modes or accents at runtime via `NaiveTheme.SwitchMode(bool)`, `NaiveTheme.ToggleDarkMode()`, or `NaiveTheme.UpdateOverrides(...)`. Never mutate `ThemeManager.Default*` directly after `Application.IsRunning == true` (MewUI throws `InvalidOperationException`).
- **Window sizing**: Use `.Resizable(width, height)` or `.Fixed(width, height)`. `Window.Width` / `Window.Height` are read-only, and `.Size(w, h)` on `Window` is obsolete.
- **CheckBox / RadioButton labels**: Set `Content = new TextBlock { Text = "..." }`. `CheckBox.CheckedChanged` passes `bool?` (nullable for three-state support), so check `isChecked == true`.
- **ScrollViewer scrolling**: `ScrollViewer.VerticalOffset` is read-only; scroll programmatically via `scrollViewer.SetScrollOffsets(scrollViewer.HorizontalOffset, targetY)`.
- **Overlay-based components**: `NaiveMessage`, `NaiveNotification`, `NaiveModal` (`Overlay` mode), `NaiveDrawer`, `NaivePopover`, `NaiveTooltip`, `NaivePopconfirm`, `NaivePopselect`, `NaiveDropdown`, `NaiveSelect`, `NaiveTreeSelect`, `NaiveAutoComplete`, `NaiveSlider` (value tooltips), `NaiveDatePicker`, `NaiveTimePicker`, and `NaiveCascader` mount into `Window.OverlayLayer`. Anchored popups resolve the owning `Window` automatically from the visual tree (or accept an optional `Window? explicitWindow` parameter for unit tests).
- **Unit testing UI controls**: MewUI's `VisualTree` uses non-thread-safe UI-thread scratch buffers. Add `[assembly: CollectionBehavior(DisableTestParallelization = true)]` in xUnit test projects that instantiate MewUI controls.

## Component Quick Lookup & Detailed References

Load only the reference file needed for the controls you are building:

| Area | Controls & APIs | Reference Manual |
| --- | --- | --- |
| **Theme, i18n & Built-in Skins** | `NaiveTheme`, `NaivePalette`, `NaiveThemeMetrics`, `NaiveThemeOverrides`, `NaiveStyleNames`, `NaiveI18n`, `NaiveLocale` (`EnUS`, `ZhCN`, `ZhTW`, `JaJP`, `KoKR`, `RuRU`), fluent extensions for `Button`, `TextBox`, `PasswordBox`, `MultiLineTextBox`, `NumericUpDown`, `ComboBox`, `CheckBox`, `RadioButton`, `ToggleSwitch`, `Window` | [Theme & Built-in Skins](./references/theme-and-builtin.md) |
| **General & Navigation** | `NaiveButton`, `NaiveButtonGroup`, `NaiveIcon` / `NaiveIcons`, `NaiveTag`, `NaiveCard`, `NaiveDivider`, `NaiveAvatar`, `NaiveBadge`, `NaiveCollapse`, `NaiveSplit`, `NaiveText`, `NaiveHeading`, `NaiveGradientText`, `NaiveDropdown`, `NaivePageHeader`, `NaiveMenu`, `NaiveTabs`, `NaiveBreadcrumb`, `NaiveSteps`, `NaivePagination`, `NaiveBackTop` | [General & Navigation](./references/general-and-navigation.md) |
| **Data Entry & Display** | `NaiveInput`, `NaiveInputGroup` / `NaiveInputGroupLabel`, `NaiveInputNumber`, `NaiveColorPicker`, `NaivePopselect`, `NaiveSelect`, `NaiveTreeSelect`, `NaiveAutoComplete`, `NaiveSwitch`, `NaiveSlider`, `NaiveForm` / `NaiveFormItem`, `NaiveDatePicker`, `NaiveTimePicker`, `NaiveCascader`, `NaiveUpload`, `NaiveRate`, `NaiveTransfer`, `NaiveDynamicInput` / `NaiveDynamicInput<TItem>`, `NaiveDynamicTags`, `NaiveCarousel`, `NaiveDataTable<TItem>`, `NaiveTree`, `NaiveList` / `NaiveThing`, `NaiveMarquee`, `NaiveImage` / `NaiveImageGroup`, `NaiveStatistic`, `NaiveNumberAnimation`, `NaiveHighlight`, `NaiveHeatmap`, `NaiveTimeline`, `NaiveEmpty`, `NaiveCountdown`, `NaiveQrCode`, `NaiveWatermark` | [Data Entry & Display](./references/data-entry-and-display.md) |
| **Feedback & Overlays** | `NaiveAlert`, `NaiveSkeleton`, `NaiveSpin`, `NaiveProgress`, `NaiveMessage`, `NaiveNotification`, `NaiveModal`, `NaiveDrawer`, `NaivePopover`, `NaiveTooltip`, `NaivePopconfirm`, `NaiveResult` | [Feedback & Overlays](./references/feedback-and-overlays.md) |

## Verification Checklist

After building UI code using `MewUI.NaiveUI`:

1. Format and verify C# formatting: `csharpier format .` then `csharpier check .`
2. Build library and app targets cleanly: `dotnet build` (and `-c Release` to verify AOT/Trim analyzers).
3. Run unit tests: `dotnet test`.
4. Launch the sample app (`dotnet run --project samples/MewUI.NaiveUI.Gallery`) and verify both Light and Dark modes render cleanly.
