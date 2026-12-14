using System.Diagnostics;
using System.Runtime.InteropServices;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;
using MewUI.NaiveUI.Controls;
using MewUI.NaiveUI.Gallery.Pages;

namespace MewUI.NaiveUI.Gallery;

/// <summary>
/// Application entry point for the interactive NaiveUI Gallery demo.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Preset primary accent colors available in the top theme customizer bar.
    /// </summary>
    private static readonly (string Label, Color? Primary)[] AccentPresets =
    [
        ("Default", null),
        ("Ocean", Color.FromHex("#2080F0")),
        ("Purple", Color.FromHex("#722ED1")),
        ("Rose", Color.FromHex("#EB2F96")),
        ("Amber", Color.FromHex("#FA8C16")),
    ];

    /// <summary>
    /// Initializes NaiveUI theming and launches the interactive Gallery window.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        // Register the host platform and graphics backend required by Aprillz.MewUI 0.22+.
        RegisterPlatformAndBackend();

        // Configure NaiveUI Light theme defaults before starting the MewUI application loop.
        NaiveTheme.Apply(ThemeVariant.Light);

        Window window = new Window
        {
            Title = "MewUI.NaiveUI Gallery — NaiveUI Design System for Aprillz.MewUI",
            StartupLocation = WindowStartupLocation.CenterScreen,
        }.Resizable(1200, 800);

        window.UseNaiveTheme();

        // Main scrollable content host switched by the NaiveMenu sidebar.
        ScrollViewer contentScroll = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
        };

        // Dedicated route table mapping every individual component key to its standalone showcase page builder.
        Dictionary<string, Func<Element>> pageBuilders = new(StringComparer.Ordinal)
        {
            ["overview"] = () => GeneralPages.BuildOverview(window),

            // General (9 components)
            ["avatar"] = GeneralPages.BuildAvatar,
            ["button"] = () => GeneralPages.BuildButton(window),
            ["card"] = () => GeneralPages.BuildCard(window),
            ["divider"] = GeneralPages.BuildDivider,
            ["dropdown"] = () => GeneralPages.BuildDropdown(window),
            ["icon"] = GeneralPages.BuildIcon,
            ["split"] = GeneralPages.BuildSplit,
            ["tag"] = () => GeneralPages.BuildTag(window),
            ["typography"] = GeneralPages.BuildTypography,

            // Data Entry (18 components)
            ["auto-complete"] = DataEntryBasicPages.BuildAutoComplete,
            ["cascader"] = () => DataEntryAdvancedPages.BuildCascader(window),
            ["color-picker"] = () => DataEntryAdvancedPages.BuildColorPicker(window),
            ["date-picker"] = DataEntryAdvancedPages.BuildDatePicker,
            ["dynamic-input"] = DataEntryAdvancedPages.BuildDynamicInput,
            ["dynamic-tags"] = DataEntryAdvancedPages.BuildDynamicTags,
            ["form"] = () => DataEntryAdvancedPages.BuildForm(window),
            ["input"] = DataEntryBasicPages.BuildInput,
            ["input-number"] = DataEntryBasicPages.BuildInputNumber,
            ["popselect"] = () => DataEntryBasicPages.BuildPopselect(window),
            ["rate"] = DataEntryBasicPages.BuildRate,
            ["select"] = DataEntryBasicPages.BuildSelect,
            ["slider"] = () => DataEntryBasicPages.BuildSlider(window),
            ["switch"] = DataEntryBasicPages.BuildSwitch,
            ["time-picker"] = DataEntryAdvancedPages.BuildTimePicker,
            ["transfer"] = DataEntryAdvancedPages.BuildTransfer,
            ["tree-select"] = () => DataEntryAdvancedPages.BuildTreeSelect(window),
            ["upload"] = DataEntryAdvancedPages.BuildUpload,
            ["builtin-inputs"] = DataEntryBasicPages.BuildBuiltInInputs,

            // Data Display (17 components)
            ["badge"] = DataDisplayPages.BuildBadge,
            ["carousel"] = DataDisplayPages.BuildCarousel,
            ["collapse"] = () => DataDisplayPages.BuildCollapse(window),
            ["countdown"] = () => DataDisplayPages.BuildCountdown(window),
            ["data-table"] = () => DataDisplayPages.BuildDataTable(window),
            ["empty"] = () => DataDisplayPages.BuildEmpty(window),
            ["heatmap"] = () => DataDisplayPages.BuildHeatmap(window),
            ["highlight"] = DataDisplayPages.BuildHighlight,
            ["image"] = () => DataDisplayPages.BuildImage(window),
            ["list"] = () => DataDisplayPages.BuildList(window),
            ["marquee"] = DataDisplayPages.BuildMarquee,
            ["number-animation"] = () => DataDisplayPages.BuildNumberAnimation(window),
            ["qr-code"] = DataDisplayPages.BuildQrCode,
            ["statistic"] = DataDisplayPages.BuildStatistic,
            ["timeline"] = DataDisplayPages.BuildTimeline,
            ["tree"] = () => DataDisplayPages.BuildTree(window),
            ["watermark"] = () => DataDisplayPages.BuildWatermark(window),

            // Navigation (7 components)
            ["back-top"] = () => NavigationPages.BuildBackTop(window, contentScroll),
            ["breadcrumb"] = () => NavigationPages.BuildBreadcrumb(window),
            ["menu"] = () => NavigationPages.BuildMenu(window),
            ["page-header"] = () => NavigationPages.BuildPageHeader(window),
            ["pagination"] = NavigationPages.BuildPagination,
            ["steps"] = NavigationPages.BuildSteps,
            ["tabs"] = () => NavigationPages.BuildTabs(window),

            // Feedback (12 components)
            ["alert"] = () => FeedbackPages.BuildAlert(window),
            ["drawer"] = () => FeedbackPages.BuildDrawer(window),
            ["message"] = () => FeedbackPages.BuildMessage(window),
            ["modal"] = () => FeedbackPages.BuildModal(window),
            ["notification"] = () => FeedbackPages.BuildNotification(window),
            ["popconfirm"] = () => FeedbackPages.BuildPopconfirm(window),
            ["popover"] = FeedbackPages.BuildPopover,
            ["progress"] = FeedbackPages.BuildProgress,
            ["result"] = () => FeedbackPages.BuildResult(window),
            ["skeleton"] = FeedbackPages.BuildSkeleton,
            ["spin"] = FeedbackPages.BuildSpin,
            ["tooltip"] = () => FeedbackPages.BuildTooltip(window),
        };

        string activeKey = "overview";

        void SelectPage(string key, bool resetScroll = true)
        {
            if (!pageBuilders.TryGetValue(key, out Func<Element>? builder))
            {
                return;
            }

            double preservedOffsetY = contentScroll.VerticalOffset;
            activeKey = key;

            if (resetScroll)
            {
                // Reset scroll offset immediately before swapping content so the new page opens at the top.
                contentScroll.SetScrollOffsets(0.0, 0.0);
            }

            contentScroll.Content = builder();

            if (resetScroll)
            {
                // Apply again synchronously and after the next layout pass to guard against stale viewport clamps.
                contentScroll.SetScrollOffsets(0.0, 0.0);
                if (Application.IsRunning)
                {
                    Application.Current.Dispatcher?.BeginInvoke(() =>
                        contentScroll.SetScrollOffsets(0.0, 0.0)
                    );
                }
            }
            else if (Application.IsRunning && preservedOffsetY > 0.0)
            {
                Application.Current.Dispatcher?.BeginInvoke(() =>
                    contentScroll.SetScrollOffsets(0.0, preservedOffsetY)
                );
            }
        }

        // Top header bar with brand mark, rail collapse toggle, accent presets, and Light/Dark switch.
        DockPanel headerBar = new()
        {
            LastChildFill = true,
            Padding = new Thickness(20, 12, 20, 12),
        };

        // Sidebar navigation powered by NaiveMenu, grouped by NaiveUI's 5 component categories.
        NaiveMenu sidebarMenu = new NaiveMenu()
            .SetOptions([
                new NaiveMenuOption("overview", "Overview", NaiveIconKind.Info),
                new NaiveMenuOption(
                    "grp-general",
                    "General",
                    NaiveIconKind.Check,
                    children:
                    [
                        new NaiveMenuOption("avatar", "Avatar"),
                        new NaiveMenuOption("button", "Button"),
                        new NaiveMenuOption("card", "Card"),
                        new NaiveMenuOption("divider", "Divider"),
                        new NaiveMenuOption("dropdown", "Dropdown"),
                        new NaiveMenuOption("icon", "Icon"),
                        new NaiveMenuOption("split", "Split"),
                        new NaiveMenuOption("tag", "Tag"),
                        new NaiveMenuOption("typography", "Typography"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-data-entry",
                    "Data Entry",
                    NaiveIconKind.Plus,
                    children:
                    [
                        new NaiveMenuOption("auto-complete", "AutoComplete"),
                        new NaiveMenuOption("cascader", "Cascader"),
                        new NaiveMenuOption("color-picker", "ColorPicker"),
                        new NaiveMenuOption("date-picker", "DatePicker"),
                        new NaiveMenuOption("dynamic-input", "DynamicInput"),
                        new NaiveMenuOption("dynamic-tags", "DynamicTags"),
                        new NaiveMenuOption("form", "Form"),
                        new NaiveMenuOption("input", "Input"),
                        new NaiveMenuOption("input-number", "InputNumber"),
                        new NaiveMenuOption("popselect", "Popselect"),
                        new NaiveMenuOption("rate", "Rate"),
                        new NaiveMenuOption("select", "Select"),
                        new NaiveMenuOption("slider", "Slider"),
                        new NaiveMenuOption("switch", "Switch"),
                        new NaiveMenuOption("time-picker", "TimePicker"),
                        new NaiveMenuOption("transfer", "Transfer"),
                        new NaiveMenuOption("tree-select", "TreeSelect"),
                        new NaiveMenuOption("upload", "Upload"),
                        new NaiveMenuOption("builtin-inputs", "Built-in Inputs"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-data-display",
                    "Data Display",
                    NaiveIconKind.Calendar,
                    children:
                    [
                        new NaiveMenuOption("badge", "Badge"),
                        new NaiveMenuOption("carousel", "Carousel"),
                        new NaiveMenuOption("collapse", "Collapse"),
                        new NaiveMenuOption("countdown", "Countdown"),
                        new NaiveMenuOption("data-table", "DataTable"),
                        new NaiveMenuOption("empty", "Empty"),
                        new NaiveMenuOption("heatmap", "Heatmap"),
                        new NaiveMenuOption("highlight", "Highlight"),
                        new NaiveMenuOption("image", "Image"),
                        new NaiveMenuOption("list", "List"),
                        new NaiveMenuOption("marquee", "Marquee"),
                        new NaiveMenuOption("number-animation", "NumberAnimation"),
                        new NaiveMenuOption("qr-code", "QRCode"),
                        new NaiveMenuOption("statistic", "Statistic"),
                        new NaiveMenuOption("timeline", "Timeline"),
                        new NaiveMenuOption("tree", "Tree"),
                        new NaiveMenuOption("watermark", "Watermark"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-navigation",
                    "Navigation",
                    NaiveIconKind.Search,
                    children:
                    [
                        new NaiveMenuOption("back-top", "BackTop"),
                        new NaiveMenuOption("breadcrumb", "Breadcrumb"),
                        new NaiveMenuOption("menu", "Menu"),
                        new NaiveMenuOption("page-header", "PageHeader"),
                        new NaiveMenuOption("pagination", "Pagination"),
                        new NaiveMenuOption("steps", "Steps"),
                        new NaiveMenuOption("tabs", "Tabs"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-feedback",
                    "Feedback",
                    NaiveIconKind.Warning,
                    children:
                    [
                        new NaiveMenuOption("alert", "Alert"),
                        new NaiveMenuOption("drawer", "Drawer"),
                        new NaiveMenuOption("message", "Message"),
                        new NaiveMenuOption("modal", "Modal"),
                        new NaiveMenuOption("notification", "Notification"),
                        new NaiveMenuOption("popconfirm", "Popconfirm"),
                        new NaiveMenuOption("popover", "Popover"),
                        new NaiveMenuOption("progress", "Progress"),
                        new NaiveMenuOption("result", "Result"),
                        new NaiveMenuOption("skeleton", "Skeleton"),
                        new NaiveMenuOption("spin", "Spin"),
                        new NaiveMenuOption("tooltip", "Tooltip"),
                    ]
                ),
            ])
            .Expand("grp-general")
            .Expand("grp-data-entry")
            .Expand("grp-data-display")
            .Expand("grp-navigation")
            .Expand("grp-feedback");

        sidebarMenu.SelectedKey = activeKey;
        sidebarMenu.Selected += opt => SelectPage(opt.Key, resetScroll: true);

        ScrollViewer sidebarScroll = new()
        {
            Width = 256.0,
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
            Content = sidebarMenu,
        };

        StackPanel brandGroup = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };

        NaiveButton collapseMenuBtn = new NaiveButton()
            .SetIcon(NaiveIconKind.ChevronLeft)
            .Size(NaiveSize.Small)
            .Quaternary();
        collapseMenuBtn.Width = 28.0;
        collapseMenuBtn.Click += () =>
        {
            sidebarMenu.IsCollapsed = !sidebarMenu.IsCollapsed;
            sidebarScroll.Width = sidebarMenu.IsCollapsed ? 68.0 : 256.0;
            collapseMenuBtn.Icon = sidebarMenu.IsCollapsed
                ? NaiveIconKind.ChevronRight
                : NaiveIconKind.ChevronLeft;
        };

        brandGroup.Add(collapseMenuBtn);
        brandGroup.Add(new NaiveGradientText("NaiveUI", NaiveStatus.Success) { FontSize = 20.0 });
        brandGroup.Add(new NaiveTag("MewUI", NaiveStatus.Info).SetSize(NaiveSize.Small).Round());

        // Fixed-width FPS telemetry pill that repaints in-place via InvalidateVisual without triggering window layout.
        GalleryTelemetryBadge fpsBadge = new();
        brandGroup.Add(fpsBadge);

        Stopwatch fpsWindow = Stopwatch.StartNew();
        Stopwatch lastFrameWatch = Stopwatch.StartNew();
        int framesInWindow = 0;
        bool showingIdle = true;

        window.FrameRendered += () =>
        {
            lastFrameWatch.Restart();
            showingIdle = false;
            framesInWindow++;
            double elapsedSec = fpsWindow.Elapsed.TotalSeconds;
            if (elapsedSec < 0.4)
            {
                return;
            }

            double fps = framesInWindow / elapsedSec;
            double profiledMs = window.LastFramePerformanceStats.FrameMs;
            double frameMs = profiledMs > 0.0 ? profiledMs : (1000.0 / Math.Max(fps, 0.1));
            framesInWindow = 0;
            fpsWindow.Restart();

            NaiveStatus status =
                fps >= 55.0 ? NaiveStatus.Success
                : fps >= 30.0 ? NaiveStatus.Warning
                : NaiveStatus.Error;
            fpsBadge.Update($"{Math.Round(fps):0} FPS · {frameMs:0.0}ms", status);
        };

        // Transition telemetry badge to Idle when no frames render for over 1 second (avoids stale FPS).
        DispatcherTimer? idleTimer = null;
        window.FirstFrameRendered += () =>
        {
            idleTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(600));
            idleTimer.Tick += () =>
            {
                if (!showingIdle && lastFrameWatch.Elapsed.TotalSeconds > 1.0)
                {
                    showingIdle = true;
                    framesInWindow = 0;
                    fpsWindow.Restart();
                    fpsBadge.Update("Idle", NaiveStatus.Default);
                }
            };
            idleTimer.Start();
        };
        window.Closed += () =>
        {
            idleTimer?.Stop();
            idleTimer?.Dispose();
            idleTimer = null;
        };

        StackPanel themeControls = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };

        foreach ((string label, Color? primaryColor) in AccentPresets)
        {
            NaiveButton presetBtn = new NaiveButton(label).Size(NaiveSize.Small).Quaternary();
            presetBtn.Click += () =>
            {
                NaiveThemeOverrides? nextOverrides = primaryColor.HasValue
                    ? new NaiveThemeOverrides { PrimaryColor = primaryColor.Value }
                    : null;
                NaiveTheme.UpdateOverrides(nextOverrides);
                NaiveMessage.Info(window, $"Theme accent: {label}");
            };
            themeControls.Add(presetBtn);
        }

        NaiveSelect localeSelect = new NaiveSelect()
            .SetSize(NaiveSize.Small)
            .SetOptions(
                NaiveLocale.BuiltInLocales.Select(l => new NaiveSelectOption(l.NativeName, l.Name))
            )
            .SetValue(NaiveI18n.Current.Name);
        localeSelect.Width = 118.0;
        localeSelect.ValueChanged += (val, _) =>
        {
            if (!string.IsNullOrWhiteSpace(val))
            {
                NaiveI18n.SetLocale(val);
                NaiveMessage.Info(
                    window,
                    $"Locale: {NaiveI18n.Current.NativeName} ({NaiveI18n.Current.Name})"
                );
            }
        };
        themeControls.Add(localeSelect);

        NaiveButton darkModeBtn = new NaiveButton("Dark Mode")
            .Size(NaiveSize.Small)
            .SetIcon(NaiveIconKind.Moon);
        darkModeBtn.Click += () =>
        {
            NaiveTheme.ToggleDarkMode();
            bool dark = NaiveTheme.IsDark;
            darkModeBtn.Text = dark ? "Light Mode" : "Dark Mode";
            darkModeBtn.Icon = dark ? NaiveIconKind.Sun : NaiveIconKind.Moon;
            NaiveMessage.Success(window, dark ? "Switched to Dark Mode" : "Switched to Light Mode");
        };
        themeControls.Add(darkModeBtn);

        DockPanel.SetDock(themeControls, Dock.Right);
        headerBar.Add(themeControls);
        headerBar.Add(brandGroup);

        NaiveDivider headerDivider = new() { Height = 1.0, Margin = new Thickness(0) };
        NaiveDivider sidebarDivider = new NaiveDivider().Vertical();
        sidebarDivider.Width = 1.0;

        DockPanel bodyShell = new() { LastChildFill = true };
        DockPanel.SetDock(sidebarScroll, Dock.Left);
        DockPanel.SetDock(sidebarDivider, Dock.Left);
        bodyShell.Add(sidebarScroll);
        bodyShell.Add(sidebarDivider);
        bodyShell.Add(contentScroll);

        DockPanel rootLayout = new() { LastChildFill = true };
        DockPanel.SetDock(headerBar, Dock.Top);
        DockPanel.SetDock(headerDivider, Dock.Top);
        rootLayout.Add(headerBar);
        rootLayout.Add(headerDivider);
        rootLayout.Add(bodyShell);

        // Keep VSync enabled on the render loop so animations pace smoothly to monitor refresh rate.
        window.Loaded += () =>
        {
            if (Application.IsRunning)
            {
                Application.Current.RenderLoopSettings.VSyncEnabled = true;
            }
        };

        // Rebuild current showcase on runtime theme changes while keeping the user's current scroll position.
        NaiveTheme.Changed += (_, _) => SelectPage(activeKey, resetScroll: false);

        SelectPage(activeKey, resetScroll: true);
        window.Content = rootLayout;

        Application.Run(window);
    }

    /// <summary>
    /// Registers the active operating system's MewUI platform host and default hardware-accelerated graphics backend.
    /// </summary>
    /// <remarks>
    /// Aprillz.MewUI 0.22+ requires explicit platform and backend registration for NativeAOT trimming compatibility.
    /// </remarks>
    private static void RegisterPlatformAndBackend()
    {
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
    }

    /// <summary>
    /// Fixed-width rounded telemetry pill that updates text and semantic color via <see cref="UIElement.InvalidateVisual"/>
    /// without invalidating parent window layout during scrolling or animations.
    /// </summary>
    private sealed class GalleryTelemetryBadge : Control
    {
        /// <summary>
        /// Current telemetry readout string.
        /// </summary>
        private string _text = "Idle";

        /// <summary>
        /// Current semantic status color tier.
        /// </summary>
        private NaiveStatus _status = NaiveStatus.Default;

        /// <summary>
        /// Initializes a new instance of the <see cref="GalleryTelemetryBadge"/> class.
        /// </summary>
        public GalleryTelemetryBadge()
        {
            Width = 114.0;
            Height = 22.0;
            FontSize = 12.0;
            VerticalAlignment = VerticalAlignment.Center;
        }

        /// <summary>
        /// Updates the displayed telemetry text and status tint without triggering a layout pass.
        /// </summary>
        /// <param name="text">
        /// Formatted telemetry readout.
        /// </param>
        /// <param name="status">
        /// Semantic status tier.
        /// </param>
        public void Update(string text, NaiveStatus status)
        {
            if (string.Equals(_text, text, StringComparison.Ordinal) && _status == status)
            {
                return;
            }

            _text = text;
            _status = status;
            InvalidateVisual();
        }

        /// <summary>
        /// Renders the pill background, subtle semantic border, and centered telemetry text.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            double radius = Bounds.Height * 0.5;
            Color bg;
            Color border;
            Color fg;

            if (_status == NaiveStatus.Default)
            {
                bg = palette.ActionBackground;
                border = palette.Border;
                fg = palette.Text2;
            }
            else
            {
                Color accent = palette.GetSemanticColor(_status);
                bg = accent.WithAlpha(palette.IsDark ? (byte)38 : (byte)26);
                border = accent.WithAlpha(palette.IsDark ? (byte)92 : (byte)76);
                fg = accent;
            }

            Rect rect = GetSnappedBorderBounds(Bounds);
            context.FillRoundedRectangle(rect, radius, radius, bg);
            context.DrawRoundedRectangle(rect, radius, radius, border, 1.0, strokeInset: true);

            TextRunStyle style = GetTextRunStyle();
            TextLayoutRequest req = new()
            {
                Text = _text.AsMemory(),
                Dpi = GetDpi(),
                DefaultStyle = style,
                Paragraph = new TextParagraphStyle
                {
                    MaxWidth = Math.Max(0.0, Bounds.Width - 12.0),
                    MaxHeight = Bounds.Height,
                    Wrapping = TextWrapping.NoWrap,
                    Trimming = TextTrimming.CharacterEllipsis,
                    Alignment = TextAlignment.Center,
                },
                Transient = false,
            };

            ITextLayout layout = GetGraphicsFactory()
                .TextEngine.GetOrCreateLayout(req, TextLayoutCachePolicy.Content, null);
            double textH =
                layout.ContentHeight > 0.0 ? layout.ContentHeight : layout.MeasuredSize.Height;
            double originY = Bounds.Y + (Bounds.Height - textH) * 0.5;
            TextDrawOptions drawOptions = new(
                fg,
                ReadOnlyMemory<TextPaintSpan>.Empty,
                ReadOnlyMemory<TextOverlay>.Empty,
                null,
                false
            );
            context.Text.Draw(layout, new Point(Bounds.X + 6.0, originY), in drawOptions);
        }
    }
}
