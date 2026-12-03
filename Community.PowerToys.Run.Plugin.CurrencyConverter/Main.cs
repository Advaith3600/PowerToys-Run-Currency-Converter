using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Input;
using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;
using Community.PowerToys.Run.Plugin.Update;
using ManagedCommon;
using Microsoft.PowerToys.Settings.UI.Library;
using Wox.Infrastructure.Storage;
using Wox.Plugin;
using Wox.Plugin.Logger;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter
{
    public class Main : IPlugin, IContextMenu, ISettingProvider, IDisposable, IDelayedExecutionPlugin, ISavable
    {
        public static string PluginID => "EF1F634F20484459A3679B4DE7B07999";

        public string Name => "Currency Converter";

        public string Description => "Convert real and crypto currencies.";

        internal const string GithubReadmeURL = "https://github.com/Advaith3600/PowerToys-Run-Currency-Converter#readme";
        internal const string AlternativeReadingSubtitle = "Separator read the other way. Pick a fixed separator in settings to hide this";

        private const string AliasFileName = "alias.json";

        private PluginInitContext? _context;
        private bool _disposed;

        private string _iconPath = "images\\icon-black.png";
        private string _warningIconPath = "images\\warning.png";

        private readonly PluginJsonStorage<Settings> _storage;
        private readonly Settings _settings;
        private readonly PluginUpdateHandler _updater;
        private readonly AliasManager _aliases;
        private readonly Core.CurrencyConverter _converter;
        private readonly AliasCommands _aliasCommands;

        public Main()
        {
            _storage = new PluginJsonStorage<Settings>();
            _settings = _storage.Load();

            string aliasFile = Path.Combine(
                Wox.Plugin.Constant.DataDirectory,
                "Settings",
                "Plugins",
                Assembly.GetExecutingAssembly().GetName().Name!,
                AliasFileName);

            _aliases = new AliasManager(aliasFile, AliasManager.ReadEmbeddedDefaults);
            // Default credentials keep authenticating corporate proxies, as earlier versions did.
            _converter = new Core.CurrencyConverter(
                _settings,
                _aliases,
                new System.Net.Http.HttpClientHandler { UseDefaultCredentials = true, PreAuthenticate = true });
            _aliasCommands = new AliasCommands(_aliases, () => _iconPath, () => _warningIconPath, ChangeQuery, ShowMessage);

            _updater = new PluginUpdateHandler(_settings.Update);
            _updater.UpdateInstalling += OnUpdateInstalling;
            _updater.UpdateInstalled += OnUpdateInstalled;
            _updater.UpdateSkipped += OnUpdateSkipped;
        }

        public IEnumerable<PluginAdditionalOption> AdditionalOptions => _settings.GetAdditionalOptions();

        public void UpdateSettings(PowerLauncherPluginSettings settings) => _settings.SetAdditionalOptions(settings.AdditionalOptions);

        public void Save() => _storage.Save();

        public void Init(PluginInitContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _context.API.ThemeChanged += OnThemeChanged;
            UpdateIconPath(_context.API.GetCurrentTheme());

            _updater.Init(_context);
        }

        /// <summary>Instant pass: help, alias commands and a placeholder while the delayed pass converts.</summary>
        public List<Result> Query(Query query)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<Result> results = [];

            if (_updater.IsUpdateAvailable())
            {
                results.AddRange(_updater.GetResults());
            }

            if (string.IsNullOrEmpty(query.ActionKeyword))
            {
                return results;
            }

            string search = query.Search.Trim();
            if (search.Length == 0)
            {
                results.AddRange(GetHomeResults());
            }
            else if (AliasCommands.IsAliasCommand(search))
            {
                results.AddRange(GetAliasResults(search));
            }
            else if (search.Any(char.IsDigit))
            {
                results.Add(new Result
                {
                    Title = "Converting…",
                    SubTitle = search,
                    IcoPath = _iconPath,
                    Action = _ => false,
                });
            }

            return results;
        }

        /// <summary>Delayed pass: PowerToys Run debounces this and runs it off the UI thread.</summary>
        public List<Result> Query(Query query, bool delayedExecution)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<Result> results = [];

            if (_updater.IsUpdateAvailable())
            {
                results.AddRange(_updater.GetResults());
            }

            string search = query.Search.Trim();
            if (!delayedExecution || search.Length == 0)
            {
                return results;
            }

            bool isGlobal = string.IsNullOrEmpty(query.ActionKeyword);
            bool showWarnings = !isGlobal || _settings.ShowWarningsInGlobal;

            if (!isGlobal && AliasCommands.IsAliasCommand(search))
            {
                results.AddRange(GetAliasResults(search));
                return results;
            }

            try
            {
                List<Result> conversions = ConvertAsync(search, isGlobal, showWarnings).GetAwaiter().GetResult();
                results.AddRange(conversions);
            }
            catch (Exception ex)
            {
                Log.Exception("Currency conversion failed", ex, GetType());
                if (showWarnings)
                {
                    results.Add(Warning("Something went wrong while converting currencies", "Please try again"));
                }
            }

            return results;
        }

        private async Task<List<Result>> ConvertAsync(string search, bool isGlobal, bool showWarnings)
        {
            QueryParseResult parsed = QueryParser.Parse(search, _settings.DecimalSeparator);

            switch (parsed.Status)
            {
                case QueryParseStatus.NoMatch:
                    // Without the keyword most typing is not meant for us; with it, nudge the user.
                    return !isGlobal && search.Any(char.IsDigit)
                        ? [Warning("No conversion found", "Try something like \"100 usd to eur\"", GithubReadmeURL)]
                        : [];
                case QueryParseStatus.InvalidExpression:
                    return showWarnings
                        ? [Warning("Invalid expression provided", parsed.Problem ?? "Please check your mathematical expression")]
                        : [];
            }

            try
            {
                _aliases.EnsureLoaded();
            }
            catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
            {
                if (showWarnings)
                {
                    return [_aliasCommands.InvalidAliasFileResult(ex)];
                }
            }

            try
            {
                _converter.ValidateConversionAPI();
            }
            catch (InvalidOperationException ex)
            {
                return showWarnings
                    ? [Warning(ex.Message, "Press Enter to see how to set up the conversion API", GithubReadmeURL)]
                    : [];
            }

            List<ConversionOutcome> outcomes = await _converter.GetConversionOutcomesAsync(parsed.Query!.Value).ConfigureAwait(false);

            List<Result> results = [.. outcomes
                .Where(o => o.IsSuccess || showWarnings)
                .Select(o => ResultBuilder.Build(o, _settings, parsed.Note, _iconPath, _warningIconPath))];

            // "1,234" or "1.500" with the region as the only clue: offer the other reading last.
            if (parsed.Alternative is { } alternative)
            {
                ConversionOutcome? other = (await _converter.GetConversionOutcomesAsync(alternative).ConfigureAwait(false))
                    .FirstOrDefault(o => o.IsSuccess);
                if (other is not null)
                {
                    results.Add(ResultBuilder.Build(other, _settings, AlternativeReadingSubtitle, _iconPath, _warningIconPath));
                }
            }

            results = [.. results.GroupBy(r => new { r.Title, r.SubTitle }).Select(g => g.First())];

            // Keep the order the converter produced: PowerToys Run sorts by score.
            // In global mode this also lifts conversions above generic fallbacks like web search.
            for (int i = 0; i < results.Count; i++)
            {
                results[i].Score = 1000 - i;
            }

            return results;
        }

        private List<Result> GetHomeResults()
        {
            string keyword = _context?.CurrentPluginMetadata.ActionKeyword ?? "$$";

            List<Result> results =
            [
                new Result
                {
                    Title = "Start typing to convert currencies",
                    SubTitle = "Maths, shorthands like 5k or 2 lakh, many languages and crypto. Press Enter for the guide",
                    IcoPath = _iconPath,
                    Score = 1000,
                    ContextData = new ResultContext { Link = GithubReadmeURL },
                    Action = _ => Helper.OpenLink(GithubReadmeURL),
                },
            ];

            (string Example, string Description)[] examples =
            [
                ("100 USD to INR", "Convert 100 US dollars to Indian rupees"),
                ("$100 + 20 € in gbp", "Add up mixed currencies"),
                ("5k ₽", "Shorthands: k, m, bn, lakh, crore, mio, 万 …"),
            ];

            for (int i = 0; i < examples.Length; i++)
            {
                string example = examples[i].Example;
                results.Add(new Result
                {
                    Title = example,
                    SubTitle = examples[i].Description + " · Enter to try it",
                    IcoPath = _iconPath,
                    Score = 900 - i,
                    Action = _ =>
                    {
                        ChangeQuery(example);
                        return false;
                    },
                });
            }

            results.Add(new Result
            {
                Title = "Manage currency aliases",
                SubTitle = $"Add, remove, reset or export aliases with \"{keyword} alias\"",
                IcoPath = _iconPath,
                Score = 800,
                Action = _ =>
                {
                    ChangeQuery(AliasCommands.Keyword + " ");
                    return false;
                },
            });

            string helperLink = _converter.GetHelperLink();
            results.Add(new Result
            {
                Title = "All available currencies",
                SubTitle = "Open the currency list of the selected conversion API",
                IcoPath = _iconPath,
                Score = 700,
                ContextData = new ResultContext { Link = helperLink },
                Action = _ => Helper.OpenLink(helperLink),
            });

            return results;
        }

        private List<Result> GetAliasResults(string search)
        {
            try
            {
                _aliases.EnsureLoaded();
            }
            catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
            {
                return [_aliasCommands.InvalidAliasFileResult(ex), .. _aliasCommands.MaintenanceResults()];
            }

            return _aliasCommands.GetResults(search);
        }

        public List<ContextMenuResult> LoadContextMenus(Result selectedResult)
        {
            List<ContextMenuResult> results = _updater.GetContextMenuResults(selectedResult);

            if (selectedResult?.ContextData is not ResultContext context)
            {
                return results;
            }

            if (context.Copy is { } copy)
            {
                results.Add(new ContextMenuResult
                {
                    PluginName = Name,
                    Title = "Copy (Enter)",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    Glyph = "\xE8C8",
                    AcceleratorKey = Key.Enter,
                    Action = _ => Helper.Copy(copy),
                });
            }

            if (context.CopyPlain is { } plain && plain != context.Copy)
            {
                results.Add(new ContextMenuResult
                {
                    PluginName = Name,
                    Title = "Copy plain number (Ctrl + Enter)",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    Glyph = "\xF0E3",
                    AcceleratorKey = Key.Enter,
                    AcceleratorModifiers = ModifierKeys.Control,
                    Action = _ => Helper.Copy(plain),
                });
            }

            if (context.Link is { } link)
            {
                bool hasCopy = context.Copy is not null;
                results.Add(new ContextMenuResult
                {
                    PluginName = Name,
                    Title = hasCopy ? "Open (Ctrl + Shift + Enter)" : "Open (Enter)",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    Glyph = "\xE8A7",
                    AcceleratorKey = Key.Enter,
                    AcceleratorModifiers = hasCopy ? ModifierKeys.Control | ModifierKeys.Shift : ModifierKeys.None,
                    Action = _ => Helper.OpenLink(link),
                });
            }

            if (context.RemoveAliasKey is { } aliasKey)
            {
                results.Add(new ContextMenuResult
                {
                    PluginName = Name,
                    Title = "Remove alias (Ctrl + Delete)",
                    FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                    Glyph = "\xE74D",
                    AcceleratorKey = Key.Delete,
                    AcceleratorModifiers = ModifierKeys.Control,
                    Action = _ =>
                    {
                        ChangeQuery($"{AliasCommands.Keyword} {AliasCommands.RemoveCommand} {aliasKey}");
                        return false;
                    },
                });
            }

            return results;
        }

        private Result Warning(string title, string subtitle, string? link = null) => new()
        {
            Title = title,
            SubTitle = subtitle,
            IcoPath = _warningIconPath,
            ContextData = link is null ? null : new ResultContext { Link = link },
            Action = _ => link is null ? false : Helper.OpenLink(link),
        };

        private void ChangeQuery(string search)
        {
            string keyword = _context?.CurrentPluginMetadata.ActionKeyword ?? string.Empty;
            string text = string.IsNullOrEmpty(keyword) ? search : $"{keyword} {search}";
            _context?.API.ChangeQuery(text, true);
        }

        private void ShowMessage(string title, string message) => _context?.API.ShowMsg(title, message);

        private void UpdateIconPath(Theme theme)
        {
            _iconPath = theme == Theme.Light || theme == Theme.HighContrastWhite
                ? "images\\icon-white.png"
                : "images\\icon-black.png";
            _warningIconPath = "images\\warning.png";
        }

        private void OnThemeChanged(Theme currentTheme, Theme newTheme) => UpdateIconPath(newTheme);

        System.Windows.Controls.Control ISettingProvider.CreateSettingPanel() => throw new NotImplementedException();

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed || !disposing)
            {
                return;
            }

            if (_context?.API != null)
            {
                _context.API.ThemeChanged -= OnThemeChanged;
            }

            _updater.Dispose();
            _converter.Dispose();
            _aliases.Dispose();

            _disposed = true;
        }

        private void OnUpdateInstalling(object? sender, PluginUpdateEventArgs e)
        {
            Log.Info("UpdateInstalling: " + e.Version, GetType());
        }

        private void OnUpdateInstalled(object? sender, PluginUpdateEventArgs e)
        {
            Log.Info("UpdateInstalled: " + e.Version, GetType());
            _context?.API.ShowNotification($"{Name} {e.Version}", "Update installed");
        }

        private void OnUpdateSkipped(object? sender, PluginUpdateEventArgs e)
        {
            Log.Info("UpdateSkipped: " + e.Version, GetType());
            Save();
            _context?.API.ChangeQuery(_context.CurrentPluginMetadata.ActionKeyword, true);
        }
    }
}
