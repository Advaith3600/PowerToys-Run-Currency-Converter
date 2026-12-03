using System;
using System.Collections.Generic;
using System.IO;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter.Core;

/// <summary>
/// Resolves currency codes to bundled icons: crypto PNGs first, then fiat flags named by
/// ISO currency code. Returns null when no icon exists, so the caller can use the plugin icon.
/// Paths are absolute, because PowerToys Run resolves relative paths against its own folder.
/// </summary>
internal static class CurrencyIconManager
{
    private const string FlagsFolder = "images\\flags";
    private const string CryptoFolder = "images\\crypto";

    private static readonly object Gate = new();
    private static readonly Dictionary<string, string?> IconCache = new(StringComparer.OrdinalIgnoreCase);

    internal static string PluginDirectory { get; set; } =
        Path.GetDirectoryName(typeof(CurrencyIconManager).Assembly.Location) ?? AppContext.BaseDirectory;

    public static string? For(string? currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            return null;
        }

        string key = NormalizeKey(currencyCode);
        lock (Gate)
        {
            if (IconCache.TryGetValue(key, out string? cached))
            {
                return cached;
            }

            string? icon = ResolveIcon(key);
            IconCache[key] = icon;
            return icon;
        }
    }

    internal static string ToRelativeCryptoPath(string currencyCode) =>
        Path.Combine(CryptoFolder, $"{NormalizeKey(currencyCode)}.png");

    internal static string ToRelativeFlagPath(string currencyCode) =>
        Path.Combine(FlagsFolder, $"{NormalizeKey(currencyCode)}.png");

    private static string? ResolveIcon(string currencyCode)
    {
        foreach (string relative in new[] { ToRelativeCryptoPath(currencyCode), ToRelativeFlagPath(currencyCode) })
        {
            string fullPath = Path.Combine(PluginDirectory, relative);
            if (File.Exists(fullPath))
            {
                return fullPath;
            }
        }

        return null;
    }

    private static string NormalizeKey(string key) => key.Trim().ToLowerInvariant();
}
