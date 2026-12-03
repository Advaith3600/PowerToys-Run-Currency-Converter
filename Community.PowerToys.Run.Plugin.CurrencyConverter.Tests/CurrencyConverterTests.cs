using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;
using CurrencyConverterPlugin.Tests.Fakes;
using System.Globalization;
using System.Net;

namespace CurrencyConverterPlugin.Tests;

public class CurrencyConverterTests
{
    private static string DefaultUsdRatesJson() =>
        """{"date":"2024-01-01","usd":{"inr":80,"eur":0.9,"gbp":0.8}}""";

    private static MockHttpMessageHandler CreateDefaultHandler(Action? onRequest = null)
    {
        return new MockHttpMessageHandler(request =>
        {
            onRequest?.Invoke();
            string path = request.RequestUri?.AbsolutePath ?? "";
            if (path.Contains("/currencies/usd", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("/usd", StringComparison.OrdinalIgnoreCase))
            {
                return MockHttpMessageHandler.Json(HttpStatusCode.OK, DefaultUsdRatesJson());
            }

            if (path.Contains("/currencies/eur", StringComparison.OrdinalIgnoreCase))
            {
                return MockHttpMessageHandler.Json(HttpStatusCode.OK, """{"date":"2024-01-01","eur":{"usd":1.1,"inr":88}}""");
            }

            return MockHttpMessageHandler.Json(HttpStatusCode.NotFound, "{}");
        });
    }

    private static CurrencyConverter CreateConverter(
        FakeConversionSettings? settings = null,
        AliasManager? aliasManager = null,
        HttpMessageHandler? handler = null)
    {
        settings ??= new FakeConversionSettings();
        aliasManager ??= new AliasManager(new Dictionary<string, string> { ["$"] = "usd", ["euro"] = "eur" });
        handler ??= CreateDefaultHandler();
        return new CurrencyConverter(settings, aliasManager, handler);
    }

    [Fact]
    public async Task GetConversionOutcomes_SinglePair_ReturnsFullTitle()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentCulture = culture;

        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        Assert.Contains("INR", results[0].Title, StringComparison.Ordinal);
        Assert.Contains("USD", results[0].Title, StringComparison.Ordinal);
        Assert.Contains("\u2192", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConversionOutcomes_ResolvesAliases()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(100m, "$", "euro", TestContext.Current.CancellationToken);

        Assert.Single(results);
        Assert.Contains("USD", results[0].Title, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("EUR", results[0].Title, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\u2192", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConversionOutcomes_SameCurrency_ReturnsEmpty()
    {
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(100m, "usd", "usd", TestContext.Current.CancellationToken);

        Assert.Empty(results);
    }

    [Fact]
    public async Task GetConversionOutcomes_UsesCacheOnSecondCall()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        int requests = 0;
        var handler = CreateDefaultHandler(() => requests++);
        using var converter = CreateConverter(handler: handler);

        _ = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);
        _ = await converter.GetConversionOutcomesAsync(200m, "usd", "eur", TestContext.Current.CancellationToken);

        Assert.Equal(1, requests);
    }

    [Fact]
    public async Task GetConversionOutcomes_UnknownTargetAfterBaseFetch_DoesNotRefetch()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        int requests = 0;
        var handler = CreateDefaultHandler(() => requests++);
        using var converter = CreateConverter(handler: handler);

        _ = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);
        var unknown = await converter.GetConversionOutcomesAsync(100m, "usd", "zzz", TestContext.Current.CancellationToken);

        Assert.Equal(1, requests);
        Assert.Single(unknown);
        Assert.False(unknown[0].IsSuccess);
        Assert.Contains("ZZZ", unknown[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TryConvertFromCache_AfterFetch_FormatsWithoutHttp()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        int requests = 0;
        var handler = CreateDefaultHandler(() => requests++);
        using var converter = CreateConverter(handler: handler);

        _ = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);

        bool hit = converter.TryConvertFromCache(300m, "usd", "inr", out ConversionOutcome? outcome);

        Assert.True(hit);
        Assert.NotNull(outcome);
        Assert.True(outcome!.IsSuccess);
        Assert.Contains("USD", outcome.Title, StringComparison.Ordinal);
        Assert.Contains("INR", outcome.Title, StringComparison.Ordinal);
        Assert.Contains("\u2192", outcome.Title, StringComparison.Ordinal);
        Assert.Equal(1, requests);
    }

    [Fact]
    public void TryConvertFromCache_Miss_ReturnsFalse()
    {
        using var converter = CreateConverter();

        bool hit = converter.TryConvertFromCache(100m, "usd", "inr", out ConversionOutcome? outcome);

        Assert.False(hit);
        Assert.Null(outcome);
    }

    [Fact]
    public async Task GetConversionOutcomes_Success_IncludesConversionDetails()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        var outcome = results[0];
        Assert.Equal($"{100m:N} USD", outcome.SourceFormatted);

        var details = outcome.Details;
        Assert.Equal(["Unit rate", "Inverse rate", "Updated at"], details.Select(d => d.Key).ToList());
        Assert.Equal("1 USD = 80.0000 INR", details[0].Text);
        Assert.Matches(@"^1 INR = 0\.01250* USD$", details[1].Text);
        Assert.NotEqual("—", details[2].Text);
    }

    [Fact]
    public async Task GetConversionOutcomes_NotFound_ReturnsErrorItem()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var handler = new MockHttpMessageHandler(_ =>
            MockHttpMessageHandler.Json(HttpStatusCode.NotFound, "{}"));
        using var converter = CreateConverter(handler: handler);

        var results = await converter.GetConversionOutcomesAsync(100m, "zzz", "usd", TestContext.Current.CancellationToken);

        Assert.Single(results);
        Assert.Contains("ZZZ", results[0].Title, StringComparison.Ordinal);
        Assert.Contains("not a valid currency", results[0].Title, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(results[0].Details);
        Assert.NotNull(results[0].HelpUrl);
    }

    [Fact]
    public void FormatRate_SmallValues_UsesExtraPrecision()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

        string formatted = CurrencyConverter.FormatRate(0.00001234m);

        Assert.Contains("0.000012", formatted, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConversionOutcomes_Non404ThenFallbackSucceeds()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        int calls = 0;
        var handler = new MockHttpMessageHandler(_ =>
        {
            calls++;
            if (calls == 1)
            {
                return MockHttpMessageHandler.Json(HttpStatusCode.InternalServerError, "{}");
            }

            return MockHttpMessageHandler.Json(HttpStatusCode.OK, DefaultUsdRatesJson());
        });
        using var converter = CreateConverter(handler: handler);

        var results = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        Assert.Equal(2, calls);
        Assert.Contains("INR", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConversionOutcomes_BothCurrenciesSet_ReturnsSingleResult()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(50m, "usd", "eur", TestContext.Current.CancellationToken);

        Assert.Single(results);
    }

    [Fact]
    public async Task GetConversionOutcomes_EmptyTo_ConvertsToLocalAndList()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var settings = new FakeConversionSettings
        {
            LocalCurrency = "gbp",
            Currencies = ["eur", "inr"],
        };

        // Need rates for usd that include gbp/eur/inr
        var handler = new MockHttpMessageHandler(_ =>
            MockHttpMessageHandler.Json(HttpStatusCode.OK, """{"date":"2024-01-01","usd":{"gbp":0.8,"eur":0.9,"inr":80}}"""));
        using var converter = CreateConverter(settings, handler: handler);

        var results = await converter.GetConversionOutcomesAsync(100m, "usd", "", TestContext.Current.CancellationToken);

        // local + eur + inr (local conversion first)
        Assert.Equal(3, results.Count);
    }

    [Fact]
    public async Task GetConversionOutcomes_EmptyFrom_ProducesBothWays()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var settings = new FakeConversionSettings
        {
            LocalCurrency = "usd",
            Currencies = ["eur"],
        };

        var handler = new MockHttpMessageHandler(request =>
        {
            string path = request.RequestUri?.AbsolutePath ?? "";
            if (path.Contains("/usd", StringComparison.OrdinalIgnoreCase))
            {
                return MockHttpMessageHandler.Json(HttpStatusCode.OK, """{"date":"2024-01-01","usd":{"eur":0.9}}""");
            }

            return MockHttpMessageHandler.Json(HttpStatusCode.OK, """{"date":"2024-01-01","eur":{"usd":1.1}}""");
        });
        using var converter = CreateConverter(settings, handler: handler);

        var results = await converter.GetConversionOutcomesAsync(100m, "", "", TestContext.Current.CancellationToken);

        // usd->eur and eur->usd
        Assert.Equal(2, results.Count);
    }

    [Fact]
    public async Task GetConversionOutcomes_EmptyFromWithTo_ConvertsLocalToTarget()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var settings = new FakeConversionSettings
        {
            LocalCurrency = "usd",
            Currencies = ["eur", "gbp"],
        };

        using var converter = CreateConverter(settings);

        var results = await converter.GetConversionOutcomesAsync(100m, "", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        Assert.Contains("INR", results[0].Title, StringComparison.Ordinal);
        Assert.Contains("USD", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public void CalculateConvertedAmount_UsesCurrencyDecimalDigits()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        (decimal amount, int precision) = CurrencyConverter.CalculateConvertedAmount(100m, 1.2345m);

        Assert.Equal(2, precision);
        Assert.Equal(123.45m, amount);
    }

    [Fact]
    public void CalculateConvertedAmount_IncreasesPrecisionForSmallValues()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        (decimal amount, int precision) = CurrencyConverter.CalculateConvertedAmount(1m, 0.00123m);

        Assert.Equal(4, precision);
        Assert.Equal(0.0012m, amount);
    }

    [Fact]
    public async Task GetConversionOutcomes_DeDE_OutputUsesCommaDecimalAndDotGroupSeparator()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(1000m, "usd", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        // de-DE formats 80000 as "80.000,00" (dot group sep, comma decimal sep)
        Assert.Contains("80.000,00", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConversionOutcomes_JaJP_OutputUsesZeroDecimalDigits()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        // ja-JP has 0 CurrencyDecimalDigits, so 8000 with no decimal portion
        Assert.Contains("8,000 INR", results[0].Title, StringComparison.Ordinal);
        Assert.DoesNotContain("8,000.00", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetConversionOutcomes_DeDE_FullTitleFormatsCorrectly()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(1000m, "usd", "inr", TestContext.Current.CancellationToken);

        Assert.Single(results);
        // Both sides should use de-DE formatting
        Assert.Contains("1.000,00", results[0].Title, StringComparison.Ordinal);
        Assert.Contains("80.000,00", results[0].Title, StringComparison.Ordinal);
    }

    [Fact]
    public void CalculateConvertedAmount_JaJP_ReturnsZeroPrecision()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
        (decimal amount, int precision) = CurrencyConverter.CalculateConvertedAmount(100m, 1.2345m);

        Assert.Equal(0, precision);
        Assert.Equal(123m, amount);
    }

    [Fact]
    public void CalculateConvertedAmount_DeDE_ReturnsTwoDecimalPrecision()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        (decimal amount, int precision) = CurrencyConverter.CalculateConvertedAmount(100m, 1.2345m);

        Assert.Equal(2, precision);
        Assert.Equal(123.45m, amount);
    }

    [Fact]
    public void ValidateConversionAPI_ThrowsWhenKeyMissingForPaidApi()
    {
        using var converter = CreateConverter(new FakeConversionSettings
        {
            ConversionAPI = (int)ConverterSettingsApi.ExchangeRateAPI,
            ConversionAPIKey = "",
        });

        Assert.Throws<InvalidOperationException>(() => converter.ValidateConversionAPI());
    }

    [Fact]
    public async Task InvalidateCacheForFromCurrency_ForcesRefetchForThatBaseOnly()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        int requests = 0;
        var handler = CreateDefaultHandler(() => requests++);
        using var converter = CreateConverter(handler: handler);

        _ = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);
        _ = await converter.GetConversionOutcomesAsync(100m, "eur", "usd", TestContext.Current.CancellationToken);
        Assert.Equal(2, requests);

        converter.InvalidateCacheForFromCurrency("usd");

        _ = await converter.GetConversionOutcomesAsync(100m, "usd", "eur", TestContext.Current.CancellationToken);
        Assert.Equal(3, requests);

        // EUR base still warm — no extra request.
        _ = await converter.GetConversionOutcomesAsync(50m, "eur", "inr", TestContext.Current.CancellationToken);
        Assert.Equal(3, requests);
    }

    private static ParsedQuery ParseQuery(string search) => QueryParser.Parse(search, decimalSeparatorMode: 1).Query!.Value;

    [Fact]
    public async Task GetConversionOutcomes_MixedQuery_TotalsInTarget()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(ParseQuery("100 usd + 10 eur to inr"), TestContext.Current.CancellationToken);

        ConversionOutcome outcome = Assert.Single(results);
        Assert.True(outcome.IsSuccess);
        Assert.True(outcome.IsComposite);
        Assert.Equal("8,880.00", outcome.ToFormatted);
        Assert.Equal($"{100m:N} USD + {10m:N} EUR → 8,880.00 INR", outcome.Title);
    }

    [Fact]
    public async Task GetConversionOutcomes_MixedQuery_TargetMatchingAComponentUsesUnitRate()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(ParseQuery("$100 - 10 euro to usd"), TestContext.Current.CancellationToken);

        Assert.Equal("89.00", Assert.Single(results).ToFormatted);
    }

    [Fact]
    public async Task GetConversionOutcomes_MixedQueryWithoutTarget_UsesLocalAndGlobals()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter(new FakeConversionSettings { LocalCurrency = "usd", Currencies = ["eur", "inr"] });

        var results = await converter.GetConversionOutcomesAsync(ParseQuery("100 usd + 10 eur"), TestContext.Current.CancellationToken);

        Assert.Equal(["usd", "eur", "inr"], results.Select(r => r.ToCurrency));
        Assert.All(results, r => Assert.True(r.IsComposite));
    }

    [Fact]
    public async Task GetConversionOutcomes_MixedQueryWithUnknownCurrency_ReturnsFailure()
    {
        using var converter = CreateConverter();

        var results = await converter.GetConversionOutcomesAsync(ParseQuery("100 usd + 10 zzz to inr"), TestContext.Current.CancellationToken);

        ConversionOutcome outcome = Assert.Single(results);
        Assert.False(outcome.IsSuccess);
        Assert.Contains("ZZZ", outcome.Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TryConvertFromCache_MixedQuery_HitsOnlyWhenEveryRateIsCached()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var handler = CreateDefaultHandler();
        using var converter = CreateConverter(handler: handler);
        ParsedQuery query = ParseQuery("100 usd + 10 eur to inr");

        Assert.False(converter.TryConvertFromCache(query, out _));

        _ = await converter.GetConversionOutcomesAsync(100m, "usd", "inr", TestContext.Current.CancellationToken);
        Assert.False(converter.TryConvertFromCache(query, out _));

        _ = await converter.GetConversionOutcomesAsync(query, TestContext.Current.CancellationToken);
        int requests = handler.RequestCount;

        Assert.True(converter.TryConvertFromCache(query, out ConversionOutcome? cached));
        Assert.Equal("8,880.00", cached!.ToFormatted);
        Assert.Equal(requests, handler.RequestCount);
    }

    [Fact]
    public async Task GetConversionOutcomes_MixedQueryWithBareAmount_UsesLocalCurrency()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var converter = CreateConverter(new FakeConversionSettings { LocalCurrency = "usd" });

        var results = await converter.GetConversionOutcomesAsync(ParseQuery("100 usd + 10 + 10 eur to inr"), TestContext.Current.CancellationToken);

        ConversionOutcome outcome = Assert.Single(results);
        Assert.Equal("9,680.00", outcome.ToFormatted);
        Assert.Equal($"{100m:N} USD + {10m:N} USD + {10m:N} EUR \u2192 9,680.00 INR", outcome.Title);
    }
}
