using System.Globalization;
using System.Text.Json.Serialization;
using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;
using Community.PowerToys.Run.Plugin.Update;
using Microsoft.PowerToys.Settings.UI.Library;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter
{
    public class Settings : IConversionSettings
    {
        public PluginUpdateSettings Update { get; set; } = new PluginUpdateSettings { ResultScore = 100 };

        public bool ShowWarningsInGlobal { get; set; }
        public int OutputStyle { get; set; } = (int)OutputStyleMode.Full;
        public int DecimalSeparator { get; set; }
        public int ConversionDirection { get; set; }
        public string LocalCurrency { get; set; } = DefaultLocalCurrency();
        public string[] Currencies { get; set; } = ["USD"];
        public double ConversionCacheDuration { get; set; } = 3;
        public int ConversionAPI { get; set; } = (int)ConverterSettingsApi.Default;
        public string ConversionAPIKey { get; set; } = string.Empty;

        [JsonIgnore]
        string[] IConversionSettings.Currencies => Currencies is { Length: > 0 } ? Currencies : ["USD"];

        [JsonIgnore]
        double IConversionSettings.ConversionCacheDuration => Math.Clamp(ConversionCacheDuration, 0.5, 24);

        private static string DefaultLocalCurrency()
        {
            try
            {
                return new RegionInfo(CultureInfo.CurrentCulture.Name).ISOCurrencySymbol;
            }
            catch (ArgumentException)
            {
                return "USD";
            }
        }

        protected internal IEnumerable<PluginAdditionalOption> GetAdditionalOptions()
        {
            List<PluginAdditionalOption> options = Update.GetAdditionalOptions().ToList();

            options.AddRange([
                new()
                {
                    Key = nameof(LocalCurrency),
                    DisplayLabel = "Local currency",
                    DisplayDescription = "Used for quick conversions (\"$$ 100\") and for amounts typed without a currency",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Textbox,
                    TextValue = LocalCurrency,
                },
                new()
                {
                    Key = nameof(Currencies),
                    DisplayLabel = "Quick conversion currencies",
                    DisplayDescription = "Comma separated, for example: USD, EUR, BTC",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Textbox,
                    TextValue = string.Join(", ", Currencies ?? []),
                },
                new()
                {
                    Key = nameof(ConversionDirection),
                    DisplayLabel = "Quick conversion direction",
                    DisplayDescription = "Which conversions are listed first",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Combobox,
                    ComboBoxItems =
                        [
                            new("Local currency to other currencies", "0"),
                            new("Other currencies to local currency", "1"),
                        ],
                    ComboBoxValue = ConversionDirection,
                },
                new()
                {
                    Key = nameof(DecimalSeparator),
                    DisplayLabel = "Decimal separator",
                    DisplayDescription = "Only decides numbers that read both ways, like \"1,234\". Following the region also offers the other reading as the last result",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Combobox,
                    ComboBoxItems =
                        [
                            new("Follow the region (show the other reading too)", "0"),
                            new("Always use dots for decimals", "1"),
                            new("Always use commas for decimals", "2"),
                        ],
                    ComboBoxValue = DecimalSeparator,
                },
                new()
                {
                    Key = nameof(OutputStyle),
                    DisplayLabel = "Result style",
                    DisplayDescription = "Full: 2 USD → 1.86 EUR, Short: 1.86 EUR",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Combobox,
                    ComboBoxItems =
                        [
                            new("Short", ((int)OutputStyleMode.Compact).ToString(CultureInfo.InvariantCulture)),
                            new("Full", ((int)OutputStyleMode.Full).ToString(CultureInfo.InvariantCulture)),
                        ],
                    ComboBoxValue = OutputStyle,
                },
                new()
                {
                    Key = nameof(ShowWarningsInGlobal),
                    DisplayLabel = "Show warnings in global results",
                    DisplayDescription = "Warnings are hidden by default when typing without the action keyword",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
                    Value = ShowWarningsInGlobal,
                },
                new()
                {
                    Key = nameof(ConversionCacheDuration),
                    DisplayLabel = "Rate cache duration (hours)",
                    DisplayDescription = "How long fetched rates are reused. Min: 0.5, Max: 24",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Numberbox,
                    NumberValue = ConversionCacheDuration,
                    NumberBoxMin = 0.5,
                    NumberBoxMax = 24,
                },
                new()
                {
                    Key = nameof(ConversionAPI),
                    DisplayLabel = "Conversion API",
                    DisplayDescription = "Default and Frankfurter are free and need no key. Read the README before choosing another one",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Combobox,
                    ComboBoxItems =
                        [
                            new("Default (fawazahmed0, fiat + crypto)", ((int)ConverterSettingsApi.Default).ToString(CultureInfo.InvariantCulture)),
                            new("Frankfurter (ECB, fiat only)", ((int)ConverterSettingsApi.Frankfurter).ToString(CultureInfo.InvariantCulture)),
                            new("ExchangeRate-API (key required)", ((int)ConverterSettingsApi.ExchangeRateAPI).ToString(CultureInfo.InvariantCulture)),
                            new("CurrencyAPI (key required)", ((int)ConverterSettingsApi.CurrencyAPI).ToString(CultureInfo.InvariantCulture)),
                            new("Twelve Data (key required)", ((int)ConverterSettingsApi.TwelveData).ToString(CultureInfo.InvariantCulture)),
                        ],
                    ComboBoxValue = ConversionAPI,
                },
                new()
                {
                    Key = nameof(ConversionAPIKey),
                    DisplayLabel = "Conversion API key",
                    DisplayDescription = "Only needed for ExchangeRate-API, CurrencyAPI and Twelve Data",
                    PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Textbox,
                    TextValue = ConversionAPIKey,
                },
            ]);

            return options;
        }

        protected internal void SetAdditionalOptions(IEnumerable<PluginAdditionalOption> additionalOptions)
        {
            if (additionalOptions == null)
            {
                return;
            }

            PluginAdditionalOption? Find(string key) => additionalOptions.FirstOrDefault(x => x.Key == key);

            ShowWarningsInGlobal = Find(nameof(ShowWarningsInGlobal))?.Value ?? false;
            DecimalSeparator = Find(nameof(DecimalSeparator))?.ComboBoxValue ?? 0;
            ConversionDirection = Find(nameof(ConversionDirection))?.ComboBoxValue ?? 0;
            OutputStyle = Find(nameof(OutputStyle))?.ComboBoxValue ?? (int)OutputStyleMode.Full;
            ConversionAPI = Find(nameof(ConversionAPI))?.ComboBoxValue ?? (int)ConverterSettingsApi.Default;
            ConversionAPIKey = Find(nameof(ConversionAPIKey))?.TextValue?.Trim() ?? string.Empty;
            ConversionCacheDuration = Math.Clamp(Find(nameof(ConversionCacheDuration))?.NumberValue ?? 3, 0.5, 24);

            string localCurrency = Find(nameof(LocalCurrency))?.TextValue?.Trim() ?? string.Empty;
            LocalCurrency = string.IsNullOrEmpty(localCurrency) ? DefaultLocalCurrency() : localCurrency;

            Currencies = (Find(nameof(Currencies))?.TextValue ?? string.Empty)
                .Split(',')
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrEmpty(x))
                .ToArray();

            Update.SetAdditionalOptions(additionalOptions);
        }
    }

    public enum OutputStyleMode
    {
        Compact = 0,
        Full = 1,
    }
}
