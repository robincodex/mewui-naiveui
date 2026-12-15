using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace MewUI.NaiveUI.Gallery.Localization;

/// <summary>
/// Provides NativeAOT-compatible runtime string localization for the interactive NaiveUI Gallery demo.
/// </summary>
/// <remarks>
/// Resolves localized strings from embedded JSON catalogs synchronized with <see cref="NaiveI18n.Current"/>.
/// English (<c>en-US</c>) serves as the canonical source key and fallback when a custom locale or missing key
/// is encountered. JSON parsing uses <see cref="JsonDocument"/> directly with zero reflection.
/// </remarks>
internal static class GalleryI18n
{
    /// <summary>
    /// Embedded resource prefix for Gallery locale JSON files.
    /// </summary>
    private const string ResourcePrefix = "MewUI.NaiveUI.Gallery.Localization.";

    /// <summary>
    /// Shared empty lookup table used for English (<c>en-US</c>) and missing locale catalogs.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> EmptyCatalog = new Dictionary<
        string,
        string
    >(StringComparer.Ordinal);

    /// <summary>
    /// Lazy cache mapping normalized locale identifiers to parsed translation tables.
    /// </summary>
    private static readonly ConcurrentDictionary<
        string,
        IReadOnlyDictionary<string, string>
    > CatalogCache = new(StringComparer.Ordinal);

    /// <summary>
    /// Translates an English source string into the active <see cref="NaiveI18n.Current"/> locale.
    /// </summary>
    /// <param name="text">
    /// Canonical English text key.
    /// </param>
    /// <returns>
    /// Translated text when available for the active locale; otherwise <paramref name="text"/>.
    /// </returns>
    internal static string T(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        string localeName = NormalizeLocaleName(NaiveI18n.Current.Name);
        if (string.Equals(localeName, "en-US", StringComparison.Ordinal))
        {
            return text;
        }

        IReadOnlyDictionary<string, string> catalog = GetCatalog(localeName);
        return
            catalog.TryGetValue(text, out string? translated) && !string.IsNullOrEmpty(translated)
            ? translated
            : text;
    }

    /// <summary>
    /// Translates an English composite format template into the active locale and formats it with arguments.
    /// </summary>
    /// <param name="format">
    /// Canonical English composite format string (for example <c>"Selected: {0}"</c>).
    /// </param>
    /// <param name="args">
    /// Format arguments substituted into the localized template.
    /// </param>
    /// <returns>
    /// Formatted localized string, falling back to the English template if a translation contains invalid placeholders.
    /// </returns>
    internal static string F(string format, params object?[] args)
    {
        string template = T(format);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, args);
        }
        catch (FormatException)
        {
            return string.Format(CultureInfo.InvariantCulture, format, args);
        }
    }

    /// <summary>
    /// Returns the cached translation dictionary for the specified normalized locale name.
    /// </summary>
    /// <param name="localeName">
    /// Normalized BCP-47 locale identifier (for example <c>"zh-CN"</c>).
    /// </param>
    /// <returns>
    /// Read-only translation table, or <see cref="EmptyCatalog"/> when unavailable.
    /// </returns>
    internal static IReadOnlyDictionary<string, string> GetCatalog(string localeName)
    {
        string normalized = NormalizeLocaleName(localeName);
        if (string.Equals(normalized, "en-US", StringComparison.Ordinal))
        {
            return EmptyCatalog;
        }

        return CatalogCache.GetOrAdd(normalized, LoadCatalog);
    }

    /// <summary>
    /// Normalizes a BCP-47 or underscore-delimited locale name to one of the supported Gallery catalog keys.
    /// </summary>
    /// <param name="localeName">
    /// Raw locale identifier from <see cref="NaiveLocale.Name"/>.
    /// </param>
    /// <returns>
    /// Canonical Gallery locale key (<c>en-US</c>, <c>zh-CN</c>, <c>zh-TW</c>, <c>ja-JP</c>, <c>ko-KR</c>, or <c>ru-RU</c>).
    /// </returns>
    private static string NormalizeLocaleName(string? localeName)
    {
        if (string.IsNullOrWhiteSpace(localeName))
        {
            return "en-US";
        }

        string normalized = localeName.Trim().Replace('_', '-').ToLowerInvariant();
        if (
            normalized.StartsWith("zh-hant", StringComparison.Ordinal)
            || normalized.StartsWith("zh-tw", StringComparison.Ordinal)
            || normalized.StartsWith("zh-hk", StringComparison.Ordinal)
            || normalized.StartsWith("zh-mo", StringComparison.Ordinal)
        )
        {
            return "zh-TW";
        }

        if (normalized.StartsWith("zh", StringComparison.Ordinal))
        {
            return "zh-CN";
        }

        if (normalized.StartsWith("ja", StringComparison.Ordinal))
        {
            return "ja-JP";
        }

        if (normalized.StartsWith("ko", StringComparison.Ordinal))
        {
            return "ko-KR";
        }

        if (normalized.StartsWith("ru", StringComparison.Ordinal))
        {
            return "ru-RU";
        }

        return "en-US";
    }

    /// <summary>
    /// Loads and parses an embedded JSON translation catalog using <see cref="JsonDocument"/>.
    /// </summary>
    /// <param name="localeName">
    /// Normalized locale identifier matching the embedded JSON filename.
    /// </param>
    /// <returns>
    /// Parsed ordinal string dictionary, or <see cref="EmptyCatalog"/> if the resource is absent.
    /// </returns>
    private static IReadOnlyDictionary<string, string> LoadCatalog(string localeName)
    {
        Assembly assembly = typeof(GalleryI18n).Assembly;
        string resourceName = $"{ResourcePrefix}{localeName}.json";

        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return EmptyCatalog;
        }

        using JsonDocument document = JsonDocument.Parse(stream);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return EmptyCatalog;
        }

        Dictionary<string, string> map = new(StringComparer.Ordinal);
        foreach (JsonProperty entry in document.RootElement.EnumerateObject())
        {
            if (entry.Value.ValueKind == JsonValueKind.String)
            {
                string? value = entry.Value.GetString();
                if (!string.IsNullOrEmpty(value))
                {
                    map[entry.Name] = value;
                }
            }
        }

        return map;
    }
}
