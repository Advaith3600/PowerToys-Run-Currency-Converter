using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter.Core;

/// <summary>
/// User-editable currency aliases ("dollar" → "usd"), stored as a flat JSON object. The file is
/// read once and reloaded when it changes on disk, so hand edits apply without a restart.
/// </summary>
internal sealed class AliasManager : IDisposable
{
    // Character class for currency/alias tokens in queries and forms.
    public const string KeyRegex = @"[\p{L}\p{Sc}_]*";

    private const string ValidationKeyRegex = @"^[\p{L}\p{Sc}_]+$";

    internal const string DefaultAliasResourceName = "Community.PowerToys.Run.Plugin.CurrencyConverter.alias.default.json";

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly object _gate = new();
    private readonly string? _filePath;
    private readonly Func<string>? _readDefaults;
    private FileSystemWatcher? _watcher;
    private Dictionary<string, string> _aliases;
    private bool _dirty = true;

    /// <summary>File-backed aliases. The file is created from <paramref name="readDefaults"/> when missing.</summary>
    public AliasManager(string filePath, Func<string> readDefaults)
    {
        _filePath = filePath;
        _readDefaults = readDefaults;
        _aliases = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    /// <summary>In-memory aliases, for tests.</summary>
    internal AliasManager(Dictionary<string, string> aliases)
    {
        _aliases = aliases.ToDictionary(kvp => NormalizeKey(kvp.Key), kvp => kvp.Value, StringComparer.Ordinal);
        _dirty = false;
    }

    public string? FilePath => _filePath;

    public static bool ValidateKeyFormat(string key) => !string.IsNullOrWhiteSpace(key) && Regex.IsMatch(key, ValidationKeyRegex);

    /// <summary>Reads the embedded default alias file.</summary>
    public static string ReadEmbeddedDefaults()
    {
        using Stream stream = typeof(AliasManager).Assembly.GetManifestResourceStream(DefaultAliasResourceName)
            ?? throw new FileNotFoundException("Resource not found: " + DefaultAliasResourceName);
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    /// <summary>Creates the alias file if needed and loads it. Throws when the file is not valid JSON.</summary>
    public void EnsureLoaded()
    {
        if (_filePath is null)
        {
            return;
        }

        lock (_gate)
        {
            if (!_dirty && File.Exists(_filePath))
            {
                return;
            }

            if (!File.Exists(_filePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                File.WriteAllText(_filePath, _readDefaults!());
            }

            _aliases = Parse(File.ReadAllText(_filePath));
            _dirty = false;
            StartWatching();
        }
    }

    private static Dictionary<string, string> Parse(string json)
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);
        using JsonDocument doc = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip,
        });

        if (doc.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The alias file must contain a JSON object");
        }

        foreach (JsonProperty property in doc.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String && property.Value.GetString() is { Length: > 0 } value)
            {
                result[NormalizeKey(property.Name)] = value.ToLowerInvariant();
            }
        }

        return result;
    }

    private void StartWatching()
    {
        if (_watcher is not null || _filePath is null)
        {
            return;
        }

        try
        {
            _watcher = new FileSystemWatcher(Path.GetDirectoryName(_filePath)!, Path.GetFileName(_filePath))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            };
            _watcher.Changed += (_, _) => _dirty = true;
            _watcher.Created += (_, _) => _dirty = true;
            _watcher.Deleted += (_, _) => _dirty = true;
            _watcher.Renamed += (_, _) => _dirty = true;
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception)
        {
            // Without a watcher, hand edits apply after a restart; nothing else depends on it.
            _watcher?.Dispose();
            _watcher = null;
        }
    }

    public bool HasAlias(string currencyCode)
    {
        lock (_gate)
        {
            return _aliases.ContainsKey(NormalizeKey(currencyCode));
        }
    }

    public string? GetAlias(string currencyCode)
    {
        lock (_gate)
        {
            return _aliases.TryGetValue(NormalizeKey(currencyCode), out string? alias) ? alias : null;
        }
    }

    public Dictionary<string, string> GetAllAliases()
    {
        lock (_gate)
        {
            return new Dictionary<string, string>(_aliases);
        }
    }

    public void SetAlias(string key, string currencyCode)
    {
        lock (_gate)
        {
            _aliases[NormalizeKey(key)] = currencyCode.Trim().ToLowerInvariant();
            Save();
        }
    }

    public bool RemoveAlias(string key)
    {
        lock (_gate)
        {
            bool removed = _aliases.Remove(NormalizeKey(key));
            if (removed)
            {
                Save();
            }

            return removed;
        }
    }

    public void ResetToDefault()
    {
        lock (_gate)
        {
            string defaults = _readDefaults is null ? ReadEmbeddedDefaults() : _readDefaults();
            _aliases = Parse(defaults);
            if (_filePath is not null)
            {
                File.WriteAllText(_filePath, defaults);
            }

            _dirty = false;
        }
    }

    public string ExportAliases(string? directory = null)
    {
        string fileName = $"currency_alias_export_{DateTime.UtcNow:yyyyMMddHHmmss}.json";
        directory ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(directory);
        string filePath = Path.Combine(directory, fileName);
        File.WriteAllText(filePath, GetAliasesJson());
        return filePath;
    }

    private void Save()
    {
        if (_filePath is null)
        {
            return;
        }

        File.WriteAllText(_filePath, GetAliasesJson());

        // Our own write fires the watcher; the in-memory copy is already current.
        _dirty = false;
    }

    private string GetAliasesJson()
    {
        lock (_gate)
        {
            SortedDictionary<string, string> ordered = new(_aliases, StringComparer.Ordinal);
            return JsonSerializer.Serialize(ordered, WriteOptions);
        }
    }

    private static string NormalizeKey(string key) => key.Trim().ToLowerInvariant();

    public void Dispose()
    {
        _watcher?.Dispose();
        _watcher = null;
    }
}
