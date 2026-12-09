using System.Runtime.CompilerServices;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI;

/// <summary>
/// Central coordinator for applying NaiveUI Light/Dark themes, token overrides, and stylesheets to <see cref="Aprillz.MewUI"/>.
/// </summary>
/// <remarks>
/// Bridges NaiveUI's Sketch design tokens to <see cref="ThemeManager"/> and <see cref="Application.Current"/>.
/// Call <see cref="Apply(ThemeVariant, NaiveThemeOverrides?)"/> before <see cref="Application.Run(Window)"/> or at runtime
/// to dynamically switch Light/Dark modes and customize brand accents.
/// </remarks>
public static class NaiveTheme
{
    /// <summary>
    /// Synchronization lock protecting theme override and variant mutations.
    /// </summary>
    private static readonly object SyncRoot = new();

    /// <summary>
    /// Backing field for currently active theme overrides.
    /// </summary>
    private static NaiveThemeOverrides? _overrides;

    /// <summary>
    /// Backing field for the active Light mode palette with overrides applied.
    /// </summary>
    private static NaivePalette _lightPalette = NaivePalette.Light;

    /// <summary>
    /// Backing field for the active Dark mode palette with overrides applied.
    /// </summary>
    private static NaivePalette _darkPalette = NaivePalette.Dark;

    /// <summary>
    /// Backing field for the active metrics record with overrides applied.
    /// </summary>
    private static NaiveThemeMetrics _metrics = NaiveThemeMetrics.Default;

    /// <summary>
    /// Tracks the last configured theme variant when no <see cref="Application"/> loop is active (such as in unit tests).
    /// </summary>
    private static ThemeVariant _configuredVariant = ThemeVariant.Light;

    /// <summary>
    /// Occurs whenever NaiveUI theme mode or token overrides change.
    /// </summary>
    public static event Action<NaivePalette, NaiveThemeMetrics>? Changed;

    /// <summary>
    /// Gets the active Light mode <see cref="NaivePalette"/> including any configured overrides.
    /// </summary>
    public static NaivePalette LightPalette => _lightPalette;

    /// <summary>
    /// Gets the active Dark mode <see cref="NaivePalette"/> including any configured overrides.
    /// </summary>
    public static NaivePalette DarkPalette => _darkPalette;

    /// <summary>
    /// Gets the active <see cref="NaiveThemeMetrics"/> including any configured overrides.
    /// </summary>
    public static NaiveThemeMetrics Metrics => _metrics;

    /// <summary>
    /// Gets the currently applied <see cref="NaiveThemeOverrides"/>, or <c>null</c> when using pure NaiveUI defaults.
    /// </summary>
    public static NaiveThemeOverrides? Overrides => _overrides;

    /// <summary>
    /// Gets a value indicating whether Dark mode is currently active.
    /// </summary>
    public static bool IsDark
    {
        get
        {
            if (Application.IsRunning)
            {
                return Application.Current.Theme.IsDark;
            }

            return _configuredVariant == ThemeVariant.Dark;
        }
    }

    /// <summary>
    /// Gets the currently active <see cref="NaivePalette"/> matching the active Light or Dark theme.
    /// </summary>
    public static NaivePalette CurrentPalette => IsDark ? _darkPalette : _lightPalette;

    /// <summary>
    /// Resolves the appropriate <see cref="NaivePalette"/> for a specific MewUI <see cref="Theme"/>.
    /// </summary>
    /// <param name="theme">
    /// The MewUI theme instance, or <c>null</c> to use <see cref="CurrentPalette"/>.
    /// </param>
    /// <returns>
    /// The Light or Dark <see cref="NaivePalette"/> matching <paramref name="theme"/>.
    /// </returns>
    public static NaivePalette ResolvePalette(Theme? theme)
    {
        if (theme is null)
        {
            return CurrentPalette;
        }

        return theme.IsDark ? _darkPalette : _lightPalette;
    }

    /// <summary>
    /// Configures <see cref="ThemeManager"/> and, when running, <see cref="Application.Current"/> with NaiveUI themes and styles.
    /// </summary>
    /// <param name="variant">
    /// Initial or target theme variant (Light, Dark, or System).
    /// </param>
    /// <param name="overrides">
    /// Optional global token overrides for primary/semantic colors, corner radius, or typography.
    /// </param>
    public static void Apply(
        ThemeVariant variant = ThemeVariant.Light,
        NaiveThemeOverrides? overrides = null
    )
    {
        NaivePalette light;
        NaivePalette dark;
        NaiveThemeMetrics metrics;

        // Recompute derived palettes and metrics atomically under lock.
        lock (SyncRoot)
        {
            _overrides = overrides;
            _configuredVariant = variant;
            _lightPalette = NaivePalette.Light.WithOverrides(overrides);
            _darkPalette = NaivePalette.Dark.WithOverrides(overrides);
            _metrics = NaiveThemeMetrics.Default.WithOverrides(overrides);

            light = _lightPalette;
            dark = _darkPalette;
            metrics = _metrics;
        }

        // Apply changes via Application.Current when running; ThemeManager.Default* setters throw InvalidOperationException after startup.
        if (Application.IsRunning)
        {
            ApplyToRunningApplication(Application.Current, variant, light, dark);
        }
        else
        {
            ApplyToThemeManager(variant, light, dark, metrics);
        }

        Changed?.Invoke(CurrentPalette, metrics);
    }

    /// <summary>
    /// Applies NaiveUI's stylesheet and window surface styling to a specific <see cref="Window"/>.
    /// </summary>
    /// <param name="window">
    /// Target window instance.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="window"/> is <c>null</c>.
    /// </exception>
    public static void ApplyTo(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        // Clear any local background override so Window.EffectiveOpaqueBackground tracks Theme.Palette.WindowBackground
        // atomically during full-window retained repaints when switching Light/Dark modes.
        window.ClearLocalValue(Control.BackgroundProperty);
        window.StyleSheet = CreateStyleSheet();
    }

    /// <summary>
    /// Switches between Light and Dark mode while preserving active <see cref="Overrides"/>.
    /// </summary>
    /// <param name="isDark">
    /// <c>true</c> to activate Dark mode; <c>false</c> to activate Light mode.
    /// </param>
    public static void SwitchMode(bool isDark)
    {
        ThemeVariant targetVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        Apply(targetVariant, _overrides);
    }

    /// <summary>
    /// Toggles between Light and Dark modes while preserving active <see cref="Overrides"/>.
    /// </summary>
    public static void ToggleDarkMode() => SwitchMode(!IsDark);

    /// <summary>
    /// Updates global <see cref="NaiveThemeOverrides"/> dynamically while preserving the current Light/Dark mode.
    /// </summary>
    /// <param name="overrides">
    /// New override configuration, or <c>null</c> to restore pure NaiveUI Sketch defaults.
    /// </param>
    public static void UpdateOverrides(NaiveThemeOverrides? overrides)
    {
        ThemeVariant currentVariant = IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
        Apply(currentVariant, overrides);
    }

    /// <summary>
    /// Creates a fresh NaiveUI <see cref="StyleSheet"/> covering built-in controls and named NaiveUI variants.
    /// </summary>
    /// <returns>
    /// A populated <see cref="StyleSheet"/> instance.
    /// </returns>
    public static StyleSheet CreateStyleSheet() => NaiveStyleSheetBuilder.Build();

    /// <summary>
    /// Builds a MewUI <see cref="ThemeSeed"/> from a NaiveUI Light or Dark palette.
    /// </summary>
    /// <param name="palette">
    /// Source NaiveUI palette.
    /// </param>
    /// <returns>
    /// A <see cref="ThemeSeed"/> mapped to MewUI's base surface and error roles.
    /// </returns>
    public static ThemeSeed CreateThemeSeed(NaivePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);

        return new ThemeSeed
        {
            WindowBackground = palette.BodyBackground,
            WindowText = palette.Text2,
            // ThemeSeed.ControlBackground must stay fully opaque because MewUI derives popup, list, and menu surfaces from it.
            ControlBackground = palette.IsDark ? Color.FromHex("#242429") : palette.InputBackground,
            ButtonFace = palette.IsDark ? Color.FromHex("#242429") : palette.CardBackground,
            ButtonDisabledBackground = palette.InputDisabledBackground,
            Error = palette.Error,
        };
    }

    /// <summary>
    /// Pushes NaiveUI seeds, accent color, and metrics into <see cref="ThemeManager"/>.
    /// </summary>
    /// <param name="variant">
    /// Target theme variant.
    /// </param>
    /// <param name="light">
    /// Resolved Light palette.
    /// </param>
    /// <param name="dark">
    /// Resolved Dark palette.
    /// </param>
    /// <param name="metrics">
    /// Resolved structural metrics.
    /// </param>
    private static void ApplyToThemeManager(
        ThemeVariant variant,
        NaivePalette light,
        NaivePalette dark,
        NaiveThemeMetrics metrics
    )
    {
        NaivePalette activePalette = variant == ThemeVariant.Dark ? dark : light;

        ThemeManager.DefaultLightSeed = CreateThemeSeed(light);
        ThemeManager.DefaultDarkSeed = CreateThemeSeed(dark);
        ThemeManager.DefaultMetrics = metrics.ToMewUIMetrics();
        ThemeManager.DefaultAccentColor = activePalette.Primary;
        ThemeManager.Default = variant;
    }

    /// <summary>
    /// Updates a live <see cref="Application"/> instance with the requested NaiveUI variant, accent, and stylesheet.
    /// </summary>
    /// <param name="app">
    /// Running MewUI application.
    /// </param>
    /// <param name="variant">
    /// Target theme variant.
    /// </param>
    /// <param name="light">
    /// Resolved Light palette.
    /// </param>
    /// <param name="dark">
    /// Resolved Dark palette.
    /// </param>
    private static void ApplyToRunningApplication(
        Application app,
        ThemeVariant variant,
        NaivePalette light,
        NaivePalette dark
    )
    {
        // Clear any local Window.Background overrides BEFORE SetTheme so MewUI's retained backing surface
        // clears the full window client area with the new Theme.Palette.WindowBackground.
        foreach (Window window in app.AllWindows)
        {
            window.ClearLocalValue(Control.BackgroundProperty);
        }

        app.SetTheme(variant);

        NaivePalette activePalette = app.Theme.IsDark ? dark : light;
        app.SetAccent(activePalette.Primary, activePalette.PrimaryText);

        StyleSheet refreshedSheet = CreateStyleSheet();
        app.StyleSheet = refreshedSheet;

        foreach (Window window in app.AllWindows)
        {
            if (window.StyleSheet is not null)
            {
                window.StyleSheet = refreshedSheet;
            }

            ForceFullRetainedRepaint(window);
            window.Invalidate();
        }
    }

    /// <summary>
    /// Per-window weak map holding the reusable repaint sentinel used to force full-surface retained clears.
    /// </summary>
    private static readonly ConditionalWeakTable<
        Window,
        NaiveThemeRepaintSentinel
    > RepaintSentinels = new();

    /// <summary>
    /// Forces a full-surface retained repaint on <paramref name="window"/> so untouched background margins and
    /// padding are cleared with the new theme's window background color.
    /// </summary>
    /// <param name="window">
    /// Target window whose retained frame surface must be refreshed.
    /// </param>
    /// <remarks>
    /// <c>Aprillz.MewUI</c> 0.22.1 retains persistent window backing surfaces and erases only dirty control bounds
    /// unless the dirty region exceeds 85% of the client surface. Adding a transient, non-interactive full-bounds
    /// sentinel to <see cref="Window.OverlayLayer"/> expands the dirty region to 100% for a single frame without
    /// detaching <see cref="ContentControl.Content"/> or disturbing control focus/lifecycle events.
    /// </remarks>
    private static void ForceFullRetainedRepaint(Window window)
    {
        OverlayLayer overlayLayer = window.OverlayLayer;
        NaiveThemeRepaintSentinel sentinel = RepaintSentinels.GetOrCreateValue(window);
        if (overlayLayer.Contains(sentinel))
        {
            sentinel.InvalidateVisual();
            return;
        }

        overlayLayer.Add(sentinel);

        void CleanupAfterFrame()
        {
            window.FrameRendered -= CleanupAfterFrame;
            window.Closed -= CleanupAfterFrame;

            // Defer removal to the dispatcher queue so OverlayLayer is never mutated mid-RenderFrameCore.
            if (Application.IsRunning && Application.Current.Dispatcher is { } dispatcher)
            {
                dispatcher.BeginInvoke(() =>
                {
                    if (overlayLayer.Contains(sentinel))
                    {
                        overlayLayer.Remove(sentinel);
                    }
                });
            }
            else if (overlayLayer.Contains(sentinel))
            {
                overlayLayer.Remove(sentinel);
            }
        }

        window.FrameRendered += CleanupAfterFrame;
        window.Closed += CleanupAfterFrame;
    }

    /// <summary>
    /// Non-interactive, zero-alpha full-window overlay element that ensures MewUI clears the full retained
    /// backing surface on runtime Light/Dark theme switches.
    /// </summary>
    private sealed class NaiveThemeRepaintSentinel : FrameworkElement
    {
        /// <summary>
        /// Initializes a new non-interactive full-window repaint sentinel.
        /// </summary>
        public NaiveThemeRepaintSentinel()
        {
            IsHitTestVisible = false;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
        }

        /// <summary>
        /// Measures the sentinel to cover the full finite client viewport.
        /// </summary>
        /// <param name="availableSize">
        /// Available overlay bounds from <see cref="Window.OverlayLayer"/>.
        /// </param>
        /// <returns>
        /// The full available client size, or zero when unbounded.
        /// </returns>
        protected override Size MeasureContent(Size availableSize)
        {
            double width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0.0;
            double height = double.IsFinite(availableSize.Height) ? availableSize.Height : 0.0;
            return new Size(width, height);
        }

        /// <summary>
        /// Records a transparent full-bounds fill so MewUI's retained dirty region spans 100% of the window.
        /// </summary>
        /// <param name="context">
        /// Graphics context recording retained scene commands.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            if (Bounds.Width > 0.0 && Bounds.Height > 0.0)
            {
                context.FillRectangle(Bounds, Color.Transparent);
            }
        }
    }
}
