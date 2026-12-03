using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;

namespace CurrencyConverterPlugin.Tests;

public class CurrencyIconManagerTests
{
    [Fact]
    public void ToRelativeCryptoPath_UsesCryptoFolder()
    {
        Assert.Equal(@"images\crypto\btc.png", CurrencyIconManager.ToRelativeCryptoPath("BTC"));
    }

    [Fact]
    public void ToRelativeFlagPath_UsesCurrencyIsoCode()
    {
        Assert.Equal(@"images\flags\usd.png", CurrencyIconManager.ToRelativeFlagPath("USD"));
        Assert.Equal(@"images\flags\eur.png", CurrencyIconManager.ToRelativeFlagPath("eur"));
    }

    [Fact]
    public void For_ReturnsNull_ForNullOrEmpty()
    {
        Assert.Null(CurrencyIconManager.For(null));
        Assert.Null(CurrencyIconManager.For(""));
        Assert.Null(CurrencyIconManager.For("   "));
    }

    [Fact]
    public void For_FindsBundledFlagAndCryptoIcons()
    {
        string? usd = CurrencyIconManager.For("USD");
        string? btc = CurrencyIconManager.For("btc");

        Assert.NotNull(usd);
        Assert.True(File.Exists(usd));
        Assert.EndsWith(@"images\flags\usd.png", usd, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(btc);
        Assert.EndsWith(@"images\crypto\btc.png", btc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void For_ReturnsNull_WhenNoAssetExists()
    {
        Assert.Null(CurrencyIconManager.For("zzzznotacurrency"));
    }
}
