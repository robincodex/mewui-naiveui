using System.Diagnostics;
using System.Runtime.InteropServices;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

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

        Dictionary<string, Func<Element>> pageBuilders = new(StringComparer.Ordinal)
        {
            ["overview"] = () => GallerySections.BuildOverview(window),
            ["buttons"] = () => GallerySections.BuildButtons(window),
            ["tags"] = () => GallerySections.BuildTagsAndAvatars(window),
            ["cards"] = () => GallerySections.BuildCardsAndDividers(window),
            ["typography"] = GallerySections.BuildTypographyAndIcons,
            ["forms"] = GallerySections.BuildFormInputs,
            ["feedback"] = () => GallerySections.BuildFeedbackAndOverlays(window),
            ["navigation"] = () => GalleryPhase2Sections.BuildNavigation(window),
            ["data-display"] = GalleryPhase2Sections.BuildDataDisplay,
            ["data-widgets"] = () => GalleryPhase2Sections.BuildDataWidgetsShowcase(window),
            ["data-table"] = () => GalleryPhase2Sections.BuildDataTableAndTree(window),
            ["result"] = () => GalleryPhase2Sections.BuildResultShowcase(window),
            ["overlays"] = () => GalleryPhase3Sections.BuildOverlaysAndPopups(window),
            ["page-header"] = () =>
                GalleryPhase3Sections.BuildPageHeaderAndBackTop(window, contentScroll),
            ["advanced-inputs"] = GalleryPhase3Sections.BuildAdvancedInputs,
            ["slider"] = () => GalleryPhase4Sections.BuildSliderShowcase(window),
            ["tree-select"] = () => GalleryPhase4Sections.BuildTreeSelectShowcase(window),
            ["pickers"] = () => GalleryPhase4Sections.BuildPickersShowcase(window),
            ["form-upload"] = () => GalleryPhase4Sections.BuildUploadAndFormShowcase(window),
        };

        string activeKey = "overview";

        void SelectPage(string key)
        {
            if (!pageBuilders.TryGetValue(key, out Func<Element>? builder))
            {
                return;
            }

            activeKey = key;
            contentScroll.Content = builder();
        }

        // Top header bar with brand mark, rail collapse toggle, accent presets, and Light/Dark switch.
        DockPanel headerBar = new()
        {
            LastChildFill = true,
            Padding = new Thickness(20, 12, 20, 12),
        };

        // Sidebar navigation powered by our own NaiveMenu component.
        NaiveMenu sidebarMenu = new NaiveMenu()
            .SetOptions([
                new NaiveMenuOption("overview", "Overview", NaiveIconKind.Info),
                new NaiveMenuOption(
                    "grp-general",
                    "General",
                    NaiveIconKind.Check,
                    children:
                    [
                        new NaiveMenuOption("buttons", "Buttons"),
                        new NaiveMenuOption("tags", "Tags & Avatars"),
                        new NaiveMenuOption("cards", "Cards & Dividers"),
                        new NaiveMenuOption("typography", "Typography & Icons"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-forms",
                    "Input & Feedback",
                    NaiveIconKind.Warning,
                    children:
                    [
                        new NaiveMenuOption("forms", "Form Inputs"),
                        new NaiveMenuOption("slider", "Slider"),
                        new NaiveMenuOption("tree-select", "TreeSelect"),
                        new NaiveMenuOption("pickers", "Date, Time & Cascader"),
                        new NaiveMenuOption("form-upload", "Upload & Form Validation"),
                        new NaiveMenuOption("advanced-inputs", "Rate, Transfer & Dynamic"),
                        new NaiveMenuOption("feedback", "Feedback & Modals"),
                        new NaiveMenuOption("overlays", "Drawer, Notify & Popups"),
                        new NaiveMenuOption("result", "Result Pages"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-phase2",
                    "Navigation & Data",
                    NaiveIconKind.Search,
                    children:
                    [
                        new NaiveMenuOption("navigation", "Navigation"),
                        new NaiveMenuOption("page-header", "PageHeader & BackTop"),
                        new NaiveMenuOption("data-display", "Data Display"),
                        new NaiveMenuOption("data-widgets", "Empty, Countdown & QR"),
                        new NaiveMenuOption("data-table", "Data Table & Tree"),
                    ]
                ),
            ])
            .Expand("grp-general")
            .Expand("grp-forms")
            .Expand("grp-phase2");

        sidebarMenu.SelectedKey = activeKey;
        sidebarMenu.Selected += opt => SelectPage(opt.Key);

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

        // Real-time FPS and frame-time telemetry badge updated from Window.FrameRendered.
        NaiveTag fpsTag = new NaiveTag("Idle", NaiveStatus.Default)
            .SetSize(NaiveSize.Small)
            .Round();
        brandGroup.Add(fpsTag);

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

            fpsTag.Text = $"{Math.Round(fps):0} FPS · {frameMs:0.0}ms";
            fpsTag.Status =
                fps >= 55.0 ? NaiveStatus.Success
                : fps >= 30.0 ? NaiveStatus.Warning
                : NaiveStatus.Error;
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
                    fpsTag.Text = "Idle";
                    fpsTag.Status = NaiveStatus.Default;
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

        // Rebuild current showcase on runtime theme changes; Window background updates via ThemeSeed automatically.
        NaiveTheme.Changed += (_, _) => SelectPage(activeKey);

        SelectPage(activeKey);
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
}
