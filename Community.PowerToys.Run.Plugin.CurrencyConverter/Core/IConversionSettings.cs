namespace Community.PowerToys.Run.Plugin.CurrencyConverter.Core;

public interface IConversionSettings
{
    int DecimalSeparator { get; }
    string LocalCurrency { get; }
    string[] Currencies { get; }
    double ConversionCacheDuration { get; }
    int ConversionAPI { get; }
    string ConversionAPIKey { get; }

    /// <summary>0: local currency → others first; 1: others → local currency first.</summary>
    int ConversionDirection => 0;
}
