# MewUI.NaiveUI

[![NuGet Version](https://img.shields.io/nuget/v/MewUI.NaiveUI.svg)](https://www.nuget.org/packages/MewUI.NaiveUI)

**English** | [简体中文](README.zh-CN.md)

A **NaiveUI** design system theme pack and extended component library for [**Aprillz.MewUI**](https://github.com/aprillz/MewUI) — supporting Light & Dark modes, runtime theme overrides, 6 built-in locales, and NativeAOT.

## About

I personally really love [naive-ui](https://github.com/tusen-ai/naive-ui). When I tried creating a naive-ui theme for [MewUI](https://github.com/aprillz/MewUI), the result turned out surprisingly great — so I had AI use naive-ui as a reference to craft this full theme and component library.

`MewUI.NaiveUI` styles MewUI's built-in controls and adds 60+ `Naive*` components built purely in C# with zero reflection and zero external font/image assets.

## Gallery Preview

Want to try all 64 interactive component pages yourself?

- **Prebuilt binaries (no .NET runtime required)**: Download the latest self-contained single-file Gallery for **Windows (x64)**, **Linux (x64)**, or **macOS (Apple Silicon)** from [**GitHub Releases (`gallery-latest`)**](../../releases/tag/gallery-latest).
- **Or run from source**:

```powershell
dotnet run --project samples/MewUI.NaiveUI.Gallery
```

### Button (`NaiveButton` & `NaiveButtonGroup`)

![Button showcase in Light Mode](docs/images/gallery-button-en.png)

### Input (`NaiveInput` & `NaiveInputGroup`)

![Input showcase in Light Mode](docs/images/gallery-input-en.png)

### DataTable (`NaiveDataTable<TItem>` — Dark Mode)

![DataTable showcase in Dark Mode](docs/images/gallery-datatable-en.png)

### Modal (`NaiveModal` — Overlay Modal)

![Overlay Modal showcase](docs/images/gallery-modal-en.png)

## Highlights

- **Authentic Light & Dark Themes**: Palettes, typography, radii, shadows, and control sizes extracted directly from NaiveUI's Sketch design library (`design/naive-tokens.json`), with live `NaiveTheme.ToggleDarkMode()` and `NaiveThemeOverrides`.
- **60+ Extended Controls + Built-in Skins**: Skins MewUI's standard controls (`Button`, `TextBox`, `ComboBox`, `CheckBox`, `RadioButton`, `ToggleSwitch`, `Slider`, etc.) and adds rich `Naive*` controls from `NaiveDataTable` and `NaiveDatePicker` to `NaiveModal`, `NaiveDrawer`, and `NaiveCarousel`.
- **Built-in Internationalization (`NaiveI18n`)**: Ships with 6 built-in locales (`en-US`, `zh-CN`, `zh-TW`, `ja-JP`, `ko-KR`, `ru-RU`), instant runtime switching, and easy overrides via C# `with` expressions.
- **Smooth VSync Animations**: Powered by MewUI's `AnimationClock` with NaiveUI's canonical cubic-bezier curves.
- **NativeAOT & Cross-Platform Ready**: Multi-targets `net8.0` and `net10.0`, depends only on `Aprillz.MewUI.Core`, enables `IsAotCompatible` and `IsTrimmable`, and draws all 24 built-in icons with pure vector `PathGeometry`.

## Quick Start

Install the NuGet package:

```powershell
dotnet add package MewUI.NaiveUI
```

```csharp
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI;
using MewUI.NaiveUI.Controls;

// 1. Register host platform and rendering backend (Aprillz.MewUI 0.22+)
Win32Platform.Register();
Direct2DBackend.Register();

// 2. Apply NaiveUI theme defaults (and optional locale) before starting the app
NaiveTheme.Apply(ThemeVariant.Light);
NaiveI18n.SetLocale(NaiveLocale.EnUS); // EnUS, ZhCN, ZhTW, JaJP, KoKR, RuRU

Window window = new Window
{
    Title = "Hello MewUI.NaiveUI",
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

## Components

| Category | Components |
| --- | --- |
| **Theme & i18n** | `NaiveTheme`, `NaivePalette`, `NaiveThemeOverrides`, `NaiveI18n`, `NaiveLocale`, plus fluent styles for built-in MewUI controls |
| **General** | `NaiveAvatar`, `NaiveButton`, `NaiveButtonGroup`, `NaiveCard`, `NaiveDivider`, `NaiveDropdown`, `NaiveIcon`, `NaiveSplit`, `NaiveTag`, `NaiveText`, `NaiveHeading`, `NaiveGradientText` |
| **Data Entry** | `NaiveAutoComplete`, `NaiveCascader`, `NaiveColorPicker`, `NaiveDatePicker`, `NaiveDynamicInput`, `NaiveDynamicTags`, `NaiveForm` / `NaiveFormItem`, `NaiveInput` / `NaiveInputGroup`, `NaiveInputNumber`, `NaivePopselect`, `NaiveRate`, `NaiveSelect`, `NaiveSlider`, `NaiveSwitch`, `NaiveTimePicker`, `NaiveTransfer`, `NaiveTreeSelect`, `NaiveUpload` |
| **Data Display** | `NaiveBadge`, `NaiveCarousel`, `NaiveCollapse`, `NaiveCountdown`, `NaiveDataTable<TItem>`, `NaiveEmpty`, `NaiveHeatmap`, `NaiveHighlight`, `NaiveImage` / `NaiveImageGroup`, `NaiveList` / `NaiveThing`, `NaiveMarquee`, `NaiveNumberAnimation`, `NaiveQrCode`, `NaiveStatistic`, `NaiveTimeline`, `NaiveTree`, `NaiveWatermark` |
| **Navigation** | `NaiveBackTop`, `NaiveBreadcrumb`, `NaiveMenu`, `NaivePageHeader`, `NaivePagination`, `NaiveSteps`, `NaiveTabs` |
| **Feedback** | `NaiveAlert`, `NaiveDrawer`, `NaiveMessage`, `NaiveModal`, `NaiveNotification`, `NaivePopconfirm`, `NaivePopover`, `NaiveProgress`, `NaiveResult`, `NaiveSkeleton`, `NaiveSpin`, `NaiveTooltip` |

## Development Workflow

This library was built iteratively through an AI-assisted engineering workflow designed to keep visual fidelity, performance, and AOT safety consistent across dozens of components:

1. **Design Token Extraction**: We start from NaiveUI's official Sketch design library and run [`tools/extract_sketch_tokens.py`](tools/extract_sketch_tokens.py) to export structured Light/Dark color tokens, typography, metrics, and vector icon geometries into [`design/naive-tokens.json`](design/naive-tokens.json).
2. **Project Playbooks & AI Skills**: Hard-won `Aprillz.MewUI` rendering, layout, animation, and NativeAOT lessons are continuously documented in [`.agents/skills/mewui-naiveui-dev`](.agents/skills/mewui-naiveui-dev/SKILL.md) (for contributors/AI) and [`.agents/skills/mewui-naiveui`](.agents/skills/mewui-naiveui/SKILL.md) (for consumers), alongside repository standards in [`AGENTS.md`](AGENTS.md).
3. **Incremental Implementation & Live Gallery**: Each component is implemented with multi-targeting (`net8.0;net10.0`), zero-reflection AOT safety, `NaiveI18n` localization across all 6 languages, and an interactive showcase in `samples/MewUI.NaiveUI.Gallery`.
4. **Automated Tests & DPI-Aware Visual Verification**: Every change goes through headless xUnit tests (`tests/MewUI.NaiveUI.Tests`), CSharpier formatting, Debug + Release AOT/Trim builds, and DPI-aware Light/Dark screenshot checks before committing.

### Repository Layout

```text
MewUI.NaiveUI/
├── src/MewUI.NaiveUI/              # Core theme pack & 60+ Naive* controls (net8.0;net10.0, NativeAOT)
├── samples/MewUI.NaiveUI.Gallery/  # Interactive Gallery demo with 64 pages & 6-language i18n
├── tests/MewUI.NaiveUI.Tests/      # Headless xUnit test suite
├── design/naive-tokens.json        # Extracted NaiveUI design tokens & icon geometry snapshot
├── tools/extract_sketch_tokens.py  # Reproducible Sketch token extractor
└── .agents/skills/                 # Contributor playbook & consumer API skills
```

### Common Commands

```powershell
# Run the interactive Gallery demo
dotnet run --project samples/MewUI.NaiveUI.Gallery

# Format and verify code style with CSharpier
csharpier format .
csharpier check .

# Build Debug & Release (with AOT/Trim analyzers)
dotnet build MewUI.NaiveUI.slnx -c Debug
dotnet build MewUI.NaiveUI.slnx -c Release

# Run unit tests
dotnet test MewUI.NaiveUI.slnx

# Pack NuGet package
dotnet pack src/MewUI.NaiveUI/MewUI.NaiveUI.csproj -c Release -o artifacts/nupkg
```

## Credits & License

- Design system inspired by [**naive-ui**](https://github.com/tusen-ai/naive-ui).
- Built on top of [**Aprillz.MewUI**](https://github.com/aprillz/MewUI).
- Licensed under the [MIT License](LICENSE).
