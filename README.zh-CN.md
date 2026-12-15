# MewUI.NaiveUI

[![NuGet Version](https://img.shields.io/nuget/v/MewUI.NaiveUI.svg)](https://www.nuget.org/packages/MewUI.NaiveUI)

[English](README.md) | **简体中文**

基于 [**Aprillz.MewUI**](https://github.com/aprillz/MewUI) 的 **NaiveUI** 设计系统主题包与扩展组件库——支持浅色/深色实时切换、主题色覆写、6 种内置语言国际化与 NativeAOT。

## 项目介绍

我个人非常喜欢 [naive-ui](https://github.com/tusen-ai/naive-ui) ，当我尝试为 [MewUI](https://github.com/aprillz/MewUI) 制作 naive-ui 主题时发现效果非常好，于是我让AI参考 naive-ui 进行了此主题的制作。

`MewUI.NaiveUI` 不仅为 MewUI 的内置控件提供了 NaiveUI 风格主题，还使用纯 C# 实现了 60+ 个 `Naive*` 扩展组件——零反射、零外部字体/图片资源依赖，开箱即用。

## Gallery 效果预览

想亲自体验全部 64 个交互式组件演示页？

- **直接下载运行（无需安装 .NET 运行时）**：前往 [**GitHub Releases（`gallery-latest`）**](../../releases/tag/gallery-latest) 下载最新的自包含单文件版本（支持 **Windows x64**、**Linux x64**、**macOS Apple Silicon**），解压即可运行。
- **或从源码运行**：

```powershell
dotnet run --project samples/MewUI.NaiveUI.Gallery
```

### Button（按钮：`NaiveButton` & `NaiveButtonGroup`）

![按钮示例（浅色模式）](docs/images/gallery-button-zh.png)

### Input（输入框：`NaiveInput` & `NaiveInputGroup`）

![输入框示例（浅色模式）](docs/images/gallery-input-zh.png)

### DataTable（数据表格：`NaiveDataTable<TItem>` — 深色模式）

![数据表格示例（深色模式）](docs/images/gallery-datatable-zh.png)

### Modal（对话框：`NaiveModal` — 触发 Overlay 浮层弹窗）

![浮层对话框示例](docs/images/gallery-modal-zh.png)

## 核心特性

- **还原度高的浅色与深色主题**：色板、字号、圆角、阴影与控件尺寸提取自 NaiveUI 官方 Sketch 设计库（`design/naive-tokens.json`），支持 `NaiveTheme.ToggleDarkMode()` 实时切换与 `NaiveThemeOverrides` 品牌色自定义。
- **60+ 扩展组件 + 内置控件换肤**：同时美化 MewUI 原生控件（`Button`、`TextBox`、`ComboBox`、`CheckBox`、`RadioButton`、`ToggleSwitch`、`Slider` 等），并补充 `NaiveDataTable`、`NaiveDatePicker`、`NaiveModal`、`NaiveDrawer`、`NaiveCarousel` 等丰富组件。
- **开箱即用的国际化（`NaiveI18n`）**：内置 6 种语言（简体中文、繁體中文、English、日本語、한국어、Русский），支持运行时热切换与 C# `with` 表达式局部覆写文案。
- **丝滑的 VSync 动画**：基于 MewUI 的 `AnimationClock` 实现，匹配 NaiveUI 标准贝塞尔缓动曲线。
- **NativeAOT 与跨平台兼容**：同时面向 `net8.0` 与 `net10.0`，核心库仅依赖 `Aprillz.MewUI.Core`，开启 `IsAotCompatible` 与 `IsTrimmable`，24 个内置图标全部使用纯矢量 `PathGeometry` 绘制。

## 快速开始

安装 NuGet 包：

```powershell
dotnet add package MewUI.NaiveUI
```

```csharp
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI;
using MewUI.NaiveUI.Controls;

// 1. 注册宿主平台与渲染后端（Aprillz.MewUI 0.22+）
Win32Platform.Register();
Direct2DBackend.Register();

// 2. 启动前应用 NaiveUI 主题与语言
NaiveTheme.Apply(ThemeVariant.Light);
NaiveI18n.SetLocale(NaiveLocale.ZhCN); // 支持 EnUS、ZhCN、ZhTW、JaJP、KoKR、RuRU

Window window = new Window
{
    Title = "你好 MewUI.NaiveUI",
    StartupLocation = WindowStartupLocation.CenterScreen,
}.Resizable(840, 560);

window.UseNaiveTheme();

NaiveButton toggleBtn = new NaiveButton("切换深色模式")
    .Type(NaiveButtonType.Primary)
    .SetIcon(NaiveIconKind.Moon);

toggleBtn.Click += () =>
{
    NaiveTheme.ToggleDarkMode();
    NaiveMessage.Success(window, NaiveTheme.IsDark ? "已切换到深色模式" : "已切换到浅色模式");
};

window.Content = new StackPanel
{
    Spacing = 14,
    Padding = new Thickness(24),
}.Children(
    new NaiveGradientText("MewUI.NaiveUI", NaiveStatus.Success),
    new NaiveAlert("就绪", "MewUI 内置控件与 Naive* 扩展组件共享同一套实时主题。", NaiveStatus.Info),
    toggleBtn
);

Application.Run(window);
```

## 组件一览

| 分类 | 包含组件 |
| --- | --- |
| **主题与国际化** | `NaiveTheme`、`NaivePalette`、`NaiveThemeOverrides`、`NaiveI18n`、`NaiveLocale`，以及 MewUI 内置控件样式扩展 |
| **通用组件** | `NaiveAvatar`、`NaiveButton`、`NaiveButtonGroup`、`NaiveCard`、`NaiveDivider`、`NaiveDropdown`、`NaiveIcon`、`NaiveSplit`、`NaiveTag`、`NaiveText`、`NaiveHeading`、`NaiveGradientText` |
| **数据录入** | `NaiveAutoComplete`、`NaiveCascader`、`NaiveColorPicker`、`NaiveDatePicker`、`NaiveDynamicInput`、`NaiveDynamicTags`、`NaiveForm` / `NaiveFormItem`、`NaiveInput` / `NaiveInputGroup`、`NaiveInputNumber`、`NaivePopselect`、`NaiveRate`、`NaiveSelect`、`NaiveSlider`、`NaiveSwitch`、`NaiveTimePicker`、`NaiveTransfer`、`NaiveTreeSelect`、`NaiveUpload` |
| **数据展示** | `NaiveBadge`、`NaiveCarousel`、`NaiveCollapse`、`NaiveCountdown`、`NaiveDataTable<TItem>`、`NaiveEmpty`、`NaiveHeatmap`、`NaiveHighlight`、`NaiveImage` / `NaiveImageGroup`、`NaiveList` / `NaiveThing`、`NaiveMarquee`、`NaiveNumberAnimation`、`NaiveQrCode`、`NaiveStatistic`、`NaiveTimeline`、`NaiveTree`、`NaiveWatermark` |
| **导航组件** | `NaiveBackTop`、`NaiveBreadcrumb`、`NaiveMenu`、`NaivePageHeader`、`NaivePagination`、`NaiveSteps`、`NaiveTabs` |
| **反馈组件** | `NaiveAlert`、`NaiveDrawer`、`NaiveMessage`、`NaiveModal`、`NaiveNotification`、`NaivePopconfirm`、`NaivePopover`、`NaiveProgress`、`NaiveResult`、`NaiveSkeleton`、`NaiveSpin`、`NaiveTooltip` |

## 开发流程

这个项目采用了面向 AI 协作的系统化迭代流程，确保几十个组件在视觉细节、运行性能与 NativeAOT 兼容性上始终保持一致：

1. **提取官方设计令牌（Design Tokens）**：使用 [`tools/extract_sketch_tokens.py`](tools/extract_sketch_tokens.py) 解析 NaiveUI 官方 Sketch 设计库，将浅/深色色板、字体层级、圆角间距与矢量图标路径导出为可复现的 [`design/naive-tokens.json`](design/naive-tokens.json)。
2. **沉淀工程规范与 AI Skill**：将开发过程中踩过的 `Aprillz.MewUI` 渲染、布局、动画、暗色模式重绘与 AOT 坑点持续整理进 [`.agents/skills/mewui-naiveui-dev`](.agents/skills/mewui-naiveui-dev/SKILL.md)（开发者手册）与 [`.agents/skills/mewui-naiveui`](.agents/skills/mewui-naiveui/SKILL.md)（使用文档），配合 [`AGENTS.md`](AGENTS.md) 约束每次改动。
3. **分批实现组件并同步 Gallery**：对照 NaiveUI 官方文档和设计令牌逐批开发组件，同步完善 `net8.0;net10.0` 多目标支持、6 种语言 `NaiveI18n` 本地化，并在 `samples/MewUI.NaiveUI.Gallery` 中添加可交互演示页。
4. **自动化测试 + 高 DPI 视觉验收**：每完成一个功能单元，都会依次执行无头 xUnit 单元测试（`tests/MewUI.NaiveUI.Tests`）、CSharpier 格式化检查、Debug/Release（含 AOT/Trim 分析器）构建，并截取浅/深色高 DPI 实机画面逐项检查细节后自动提交。

### 目录结构

```text
MewUI.NaiveUI/
├── src/MewUI.NaiveUI/              # 核心主题包与 60+ Naive* 控件库（net8.0;net10.0，NativeAOT）
├── samples/MewUI.NaiveUI.Gallery/  # 交互式组件展厅（64 个组件页面 + 6 语言切换）
├── tests/MewUI.NaiveUI.Tests/      # 无头 xUnit 单元测试套件
├── design/naive-tokens.json        # 从 Sketch 提取的 NaiveUI 设计令牌与图标路径快照
├── tools/extract_sketch_tokens.py  # 可复现的 Sketch 设计令牌提取脚本
└── .agents/skills/                 # 开发者工程手册与组件使用 Skill 文档
```

### 常用命令

```powershell
# 运行交互式 Gallery 示例
dotnet run --project samples/MewUI.NaiveUI.Gallery

# 使用 CSharpier 格式化与校验代码风格
csharpier format .
csharpier check .

# 构建 Debug 与 Release（启用 AOT/Trim 分析器）
dotnet build MewUI.NaiveUI.slnx -c Debug
dotnet build MewUI.NaiveUI.slnx -c Release

# 运行单元测试
dotnet test MewUI.NaiveUI.slnx

# 打包 NuGet 包
dotnet pack src/MewUI.NaiveUI/MewUI.NaiveUI.csproj -c Release -o artifacts/nupkg
```

## 致谢与开源协议

- 设计语言与组件规范参考自 [**naive-ui**](https://github.com/tusen-ai/naive-ui)。
- 底层 UI 框架基于 [**Aprillz.MewUI**](https://github.com/aprillz/MewUI)。
- 本项目基于 [MIT License](LICENSE) 开源。
