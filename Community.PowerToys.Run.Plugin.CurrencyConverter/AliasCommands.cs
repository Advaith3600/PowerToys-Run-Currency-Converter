using System.IO;
using System.Text.RegularExpressions;
using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter
{
    /// <summary>
    /// Typed alias management, standing in for the Command Palette alias pages:
    /// "alias", "alias &lt;filter&gt;", "alias add &lt;name&gt; &lt;code&gt;", "alias remove &lt;name&gt;",
    /// "alias reset" and "alias export".
    /// </summary>
    internal sealed partial class AliasCommands
    {
        internal const string Keyword = "alias";
        internal const string AddCommand = "add";
        internal const string RemoveCommand = "remove";
        internal const string ResetCommand = "reset";
        internal const string ExportCommand = "export";

        private const int MaxListed = 50;

        private readonly AliasManager _aliases;
        private readonly Func<string> _iconPath;
        private readonly Func<string> _warningIconPath;
        private readonly Action<string> _changeQuery;
        private readonly Action<string, string> _showMessage;

        public AliasCommands(
            AliasManager aliases,
            Func<string> iconPath,
            Func<string> warningIconPath,
            Action<string> changeQuery,
            Action<string, string> showMessage)
        {
            _aliases = aliases;
            _iconPath = iconPath;
            _warningIconPath = warningIconPath;
            _changeQuery = changeQuery;
            _showMessage = showMessage;
        }

        [GeneratedRegex(@"^[\p{L}\p{N}_]{2,15}$")]
        private static partial Regex CurrencyCodeRegex();

        internal static bool IsAliasCommand(string search)
        {
            string trimmed = search.TrimStart();
            return trimmed.StartsWith(Keyword, StringComparison.OrdinalIgnoreCase)
                && (trimmed.Length == Keyword.Length || char.IsWhiteSpace(trimmed[Keyword.Length]));
        }

        public List<Result> GetResults(string search)
        {
            string[] words = search.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            string command = words.Length > 1 ? words[1].ToLowerInvariant() : string.Empty;
            string[] args = words.Length > 2 ? words[2..] : [];

            List<Result> results = command switch
            {
                AddCommand => Add(args),
                RemoveCommand => Remove(args),
                ResetCommand => [ResetResult()],
                ExportCommand => [ExportResult()],
                "" => [.. MaintenanceResults(), .. List(string.Empty)],
                _ => List(string.Join(' ', words[1..])),
            };

            for (int i = 0; i < results.Count; i++)
            {
                results[i].Score = 1000 - i;
            }

            return results;
        }

        public IEnumerable<Result> MaintenanceResults()
        {
            yield return new Result
            {
                Title = "Add an alias",
                SubTitle = $"Type: {Keyword} {AddCommand} <name> <currency code>, for example \"{Keyword} {AddCommand} bucks usd\"",
                IcoPath = _iconPath(),
                Action = _ =>
                {
                    _changeQuery($"{Keyword} {AddCommand} ");
                    return false;
                },
            };

            if (_aliases.FilePath is { } file)
            {
                yield return new Result
                {
                    Title = "Open the alias file",
                    SubTitle = "Edit alias.json in your default editor · Changes apply on save",
                    IcoPath = _iconPath(),
                    ContextData = new ResultContext { Copy = file },
                    Action = _ => Helper.OpenLink(file),
                };
            }

            yield return new Result
            {
                Title = "Export aliases",
                SubTitle = "Save a copy of your aliases to the Downloads folder",
                IcoPath = _iconPath(),
                Action = _ =>
                {
                    _changeQuery($"{Keyword} {ExportCommand}");
                    return false;
                },
            };

            yield return new Result
            {
                Title = "Reset aliases to defaults",
                SubTitle = "Asks for confirmation first",
                IcoPath = _iconPath(),
                Action = _ =>
                {
                    _changeQuery($"{Keyword} {ResetCommand}");
                    return false;
                },
            };
        }

        public Result InvalidAliasFileResult(Exception ex) => new()
        {
            Title = "The alias file could not be read",
            SubTitle = $"{ex.Message} Press Enter to open it",
            IcoPath = _warningIconPath(),
            ContextData = _aliases.FilePath is { } path ? new ResultContext { Link = path } : null,
            Action = _ => _aliases.FilePath is not { } path || Helper.OpenLink(path),
        };

        private List<Result> List(string filter)
        {
            IEnumerable<KeyValuePair<string, string>> aliases = _aliases.GetAllAliases()
                .OrderBy(a => a.Key, StringComparer.Ordinal);

            if (filter.Length > 0)
            {
                aliases = aliases.Where(a =>
                    a.Key.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    || a.Value.Contains(filter, StringComparison.OrdinalIgnoreCase));
            }

            List<KeyValuePair<string, string>> matches = [.. aliases];
            if (matches.Count == 0)
            {
                return
                [
                    new Result
                    {
                        Title = filter.Length == 0 ? "No aliases yet" : $"No alias matches \"{filter}\"",
                        SubTitle = $"Add one with: {Keyword} {AddCommand} <name> <currency code>",
                        IcoPath = _iconPath(),
                        Action = _ =>
                        {
                            _changeQuery($"{Keyword} {AddCommand} ");
                            return false;
                        },
                    },
                ];
            }

            List<Result> results = [.. matches.Take(MaxListed).Select(a => AliasResult(a.Key, a.Value))];
            if (matches.Count > MaxListed)
            {
                results.Add(new Result
                {
                    Title = $"{matches.Count - MaxListed} more aliases",
                    SubTitle = $"Narrow the list with: {Keyword} <text>",
                    IcoPath = _iconPath(),
                    Action = _ => false,
                });
            }

            return results;
        }

        private Result AliasResult(string key, string value) => new()
        {
            Title = $"{key} ⇒ {value.ToUpperInvariant()}",
            SubTitle = "Enter to copy the alias · Ctrl+Delete to remove it",
            IcoPath = CurrencyIconManager.For(value) ?? _iconPath(),
            ContextData = new ResultContext { Copy = key, RemoveAliasKey = key },
            Action = _ => Helper.Copy(key),
        };

        private List<Result> Add(string[] args)
        {
            if (args.Length < 2)
            {
                return
                [
                    new Result
                    {
                        Title = "Add an alias",
                        SubTitle = $"Type: {Keyword} {AddCommand} <name> <currency code>, for example \"{Keyword} {AddCommand} bucks usd\"",
                        IcoPath = _iconPath(),
                        Action = _ => false,
                    },
                ];
            }

            string key = args[0].ToLowerInvariant();
            string code = args[1].ToLowerInvariant();

            if (args.Length > 2 || !AliasManager.ValidateKeyFormat(key))
            {
                return [Problem("An alias name can only contain letters, currency symbols and _", "No spaces or digits, for example \"bucks\" or \"₿\"")];
            }

            if (!CurrencyCodeRegex().IsMatch(code))
            {
                return [Problem($"\"{args[1]}\" does not look like a currency code", "Use the code the conversion API knows, for example usd, eur or btc")];
            }

            if (_aliases.GetAlias(key) is { } existing)
            {
                return
                [
                    Problem(
                        $"\"{key}\" already points to {existing.ToUpperInvariant()}",
                        $"Remove it first with: {Keyword} {RemoveCommand} {key}"),
                ];
            }

            return
            [
                new Result
                {
                    Title = $"Add alias {key} ⇒ {code.ToUpperInvariant()}",
                    SubTitle = "Press Enter to save",
                    IcoPath = CurrencyIconManager.For(code) ?? _iconPath(),
                    Action = _ =>
                    {
                        _aliases.SetAlias(key, code);
                        _changeQuery($"{Keyword} {key}");
                        return false;
                    },
                },
            ];
        }

        private List<Result> Remove(string[] args)
        {
            if (args.Length == 0)
            {
                return [.. List(string.Empty).Select(r =>
                {
                    if (r.ContextData is ResultContext { RemoveAliasKey: { } key })
                    {
                        r.SubTitle = "Press Enter to choose this alias for removal";
                        r.Action = _ =>
                        {
                            _changeQuery($"{Keyword} {RemoveCommand} {key}");
                            return false;
                        };
                    }

                    return r;
                })];
            }

            string target = string.Join(' ', args).ToLowerInvariant();
            if (_aliases.GetAlias(target) is not { } value)
            {
                return [Problem($"There is no alias named \"{target}\"", $"See all aliases with: {Keyword}")];
            }

            return
            [
                new Result
                {
                    Title = $"Remove alias {target} ⇒ {value.ToUpperInvariant()}?",
                    SubTitle = "Press Enter to confirm. This cannot be undone",
                    IcoPath = _warningIconPath(),
                    Action = _ =>
                    {
                        _aliases.RemoveAlias(target);
                        _changeQuery($"{Keyword} ");
                        return false;
                    },
                },
            ];
        }

        private Result ResetResult()
        {
            int count = _aliases.GetAllAliases().Count;
            return new Result
            {
                Title = "Reset aliases to defaults?",
                SubTitle = $"Press Enter to confirm. Replaces all {count} aliases; your own aliases will be lost",
                IcoPath = _warningIconPath(),
                Action = _ =>
                {
                    _aliases.ResetToDefault();
                    _showMessage("Currency Converter", "Aliases were reset to the defaults");
                    _changeQuery($"{Keyword} ");
                    return false;
                },
            };
        }

        private Result ExportResult() => new()
        {
            Title = "Export aliases to the Downloads folder",
            SubTitle = "Press Enter to save currency_alias_export_<time>.json",
            IcoPath = _iconPath(),
            Action = _ =>
            {
                try
                {
                    string path = _aliases.ExportAliases();
                    _showMessage("Aliases exported", path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _showMessage("Could not export aliases", ex.Message);
                }

                return true;
            },
        };

        private Result Problem(string title, string subtitle) => new()
        {
            Title = title,
            SubTitle = subtitle,
            IcoPath = _warningIconPath(),
            Action = _ => false,
        };
    }
}
