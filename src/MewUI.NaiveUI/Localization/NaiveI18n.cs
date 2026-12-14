using System.Globalization;

namespace MewUI.NaiveUI;

/// <summary>
/// Central coordinator managing the active <see cref="NaiveLocale"/> and broadcasting runtime locale changes
/// across all mounted <see cref="MewUI.NaiveUI"/> controls.
/// </summary>
/// <remarks>
/// Mirrors <see cref="NaiveTheme"/>'s global static architecture so applications can either select a locale
/// at startup (e.g. <c>NaiveI18n.SetLocale(NaiveLocale.ZhCN)</c> or <c>NaiveI18n.UseSystemCulture()</c>)
/// or switch languages live at runtime with immediate repaint and layout refresh.
/// </remarks>
public static class NaiveI18n
{
    /// <summary>
    /// Synchronization lock protecting updates to <see cref="_current"/>.
    /// </summary>
    private static readonly object SyncRoot = new();

    /// <summary>
    /// Backing field for <see cref="Current"/>, defaulting to <see cref="NaiveLocale.EnUS"/>.
    /// </summary>
    private static NaiveLocale _current = NaiveLocale.EnUS;

    /// <summary>
    /// Occurs whenever <see cref="Current"/> changes to a different <see cref="NaiveLocale"/>.
    /// </summary>
    public static event Action<NaiveLocale>? Changed;

    /// <summary>
    /// Gets the currently active <see cref="NaiveLocale"/>.
    /// </summary>
    public static NaiveLocale Current => _current;

    /// <summary>
    /// Activates <paramref name="locale"/> globally and notifies subscribed controls if the locale changed.
    /// </summary>
    /// <param name="locale">
    /// Target locale pack (built-in preset or customized record).
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="locale"/> is <see langword="null"/>.
    /// </exception>
    public static void SetLocale(NaiveLocale locale)
    {
        ArgumentNullException.ThrowIfNull(locale);

        bool changed;
        lock (SyncRoot)
        {
            changed = !Equals(_current, locale);
            if (changed)
            {
                _current = locale;
            }
        }

        if (changed)
        {
            Changed?.Invoke(locale);
        }
    }

    /// <summary>
    /// Activates the closest built-in <see cref="NaiveLocale"/> matching <paramref name="culture"/>.
    /// </summary>
    /// <param name="culture">
    /// Target <see cref="CultureInfo"/> (defaults to <see cref="NaiveLocale.EnUS"/> when <see langword="null"/> or unsupported).
    /// </param>
    public static void SetLocale(CultureInfo? culture) =>
        SetLocale(NaiveLocale.FromCulture(culture));

    /// <summary>
    /// Activates the closest built-in <see cref="NaiveLocale"/> matching the BCP-47 or underscore-delimited
    /// tag <paramref name="localeName"/> (for example <c>"zh-CN"</c>, <c>"ja-JP"</c>, or <c>"ru"</c>).
    /// </summary>
    /// <param name="localeName">
    /// Locale tag string.
    /// </param>
    public static void SetLocale(string? localeName) => SetLocale(NaiveLocale.FromName(localeName));

    /// <summary>
    /// Selects the closest built-in <see cref="NaiveLocale"/> matching <see cref="CultureInfo.CurrentUICulture"/>.
    /// </summary>
    public static void UseSystemCulture() => SetLocale(CultureInfo.CurrentUICulture);

    /// <summary>
    /// Resets the active locale back to the default <see cref="NaiveLocale.EnUS"/>.
    /// </summary>
    public static void Reset() => SetLocale(NaiveLocale.EnUS);
}
