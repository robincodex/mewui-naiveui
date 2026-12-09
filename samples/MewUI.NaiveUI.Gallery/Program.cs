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
        }.Resizable(1140, 760);

        window.UseNaiveTheme();

        // Main scrollable content host switched by the left navigation rail.
        ScrollViewer contentScroll = new()
        {
            VerticalScroll = ScrollMode.Auto,
            HorizontalScroll = ScrollMode.Disabled,
        };

        (string Title, Func<Element> Builder)[] navItems =
        [
            ("Overview", () => GallerySections.BuildOverview(window)),
            ("Buttons", () => GallerySections.BuildButtons(window)),
            ("Tags & Avatars", () => GallerySections.BuildTagsAndAvatars(window)),
            ("Cards & Dividers", () => GallerySections.BuildCardsAndDividers(window)),
            ("Typography & Icons", GallerySections.BuildTypographyAndIcons),
            ("Form Inputs", GallerySections.BuildFormInputs),
            ("Feedback & Overlays", () => GallerySections.BuildFeedbackAndOverlays(window)),
        ];

        List<NaiveButton> navButtons = [];
        int activeIndex = 0;

        void SelectSection(int index)
        {
            activeIndex = index;
            contentScroll.Content = navItems[index].Builder();

            for (int i = 0; i < navButtons.Count; i++)
            {
                bool selected = i == index;
                navButtons[i].IsSecondary = selected;
                navButtons[i].IsQuaternary = !selected;
                navButtons[i].ButtonType = selected
                    ? NaiveButtonType.Primary
                    : NaiveButtonType.Default;
            }
        }

        // Top header bar with brand mark, accent override chips, and Light/Dark toggle.
        DockPanel headerBar = new()
        {
            LastChildFill = true,
            Padding = new Thickness(20, 12, 20, 12),
        };

        StackPanel brandGroup = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        brandGroup.Add(new NaiveGradientText("NaiveUI", NaiveStatus.Success) { FontSize = 20.0 });
        brandGroup.Add(new NaiveTag("MewUI", NaiveStatus.Info).SetSize(NaiveSize.Small).Round());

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

        // Left navigation sidebar.
        StackPanel sidebarStack = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 6.0,
            Width = 216.0,
            Padding = new Thickness(12, 16, 12, 16),
        };

        for (int i = 0; i < navItems.Length; i++)
        {
            int capturedIndex = i;
            NaiveButton navBtn = new NaiveButton(navItems[i].Title)
                .Size(NaiveSize.Medium)
                .Quaternary();
            navBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            navBtn.Click += () => SelectSection(capturedIndex);
            navButtons.Add(navBtn);
            sidebarStack.Add(navBtn);
        }

        NaiveDivider headerDivider = new() { Margin = new Thickness(0) };
        NaiveDivider sidebarDivider = new NaiveDivider().Vertical();

        DockPanel bodyShell = new() { LastChildFill = true };
        DockPanel.SetDock(sidebarStack, Dock.Left);
        DockPanel.SetDock(sidebarDivider, Dock.Left);
        bodyShell.Add(sidebarStack);
        bodyShell.Add(sidebarDivider);
        bodyShell.Add(contentScroll);

        DockPanel rootLayout = new() { LastChildFill = true };
        DockPanel.SetDock(headerBar, Dock.Top);
        DockPanel.SetDock(headerDivider, Dock.Top);
        rootLayout.Add(headerBar);
        rootLayout.Add(headerDivider);
        rootLayout.Add(bodyShell);

        // Keep window surface and current showcase synchronized on runtime theme changes.
        NaiveTheme.Changed += (_, _) =>
        {
            window.Background = NaiveTheme.CurrentPalette.BodyBackground;
            SelectSection(activeIndex);
        };

        SelectSection(0);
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
