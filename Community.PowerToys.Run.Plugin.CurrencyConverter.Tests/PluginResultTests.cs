using System.Globalization;
using Community.PowerToys.Run.Plugin.CurrencyConverter;
using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;
using PluginSettings = Community.PowerToys.Run.Plugin.CurrencyConverter.Settings;

namespace CurrencyConverterPlugin.Tests;

public class PluginResultTests
{
    private static ConversionOutcome Success() =>
        new(true, 100m, "usd", "inr", "8,000.00", 80m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
        {
            Title = "100.00 USD → 8,000.00 INR",
            SourceFormatted = "100.00 USD",
            Details =
            [
                new ConversionDetail("Unit rate", "1 USD = 80.0000 INR"),
                new ConversionDetail("Inverse rate", "1 INR = 0.01250 USD"),
                new ConversionDetail("Updated at", "1/1/2026 12:00 AM"),
            ],
        };

    [Fact]
    public void Build_Full_ShowsWholeConversionAndRateSubtitle()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var result = ResultBuilder.Build(Success(), new PluginSettings { OutputStyle = (int)OutputStyleMode.Full }, null, "icon.png", "warn.png");

        Assert.Equal("100.00 USD → 8,000.00 INR", result.Title);
        Assert.Equal("1 USD = 80.0000 INR · Updated 1/1/2026 12:00 AM", result.SubTitle);
        var context = Assert.IsType<ResultContext>(result.ContextData);
        Assert.Equal("8,000.00", context.Copy);
        Assert.Equal("8000.00", context.CopyPlain);
        Assert.Contains("Inverse rate: 1 INR = 0.01250 USD", result.ToolTipData.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_Short_PutsSourceInSubtitle_AndNoteWins()
    {
        var settings = new PluginSettings { OutputStyle = (int)OutputStyleMode.Compact };

        var plain = ResultBuilder.Build(Success(), settings, null, "icon.png", "warn.png");
        Assert.Equal("8,000.00 INR", plain.Title);
        Assert.StartsWith("from 100.00 USD · ", plain.SubTitle, StringComparison.Ordinal);

        var noted = ResultBuilder.Build(Success(), settings, "Read \"1 23\" as 123", "icon.png", "warn.png");
        Assert.Equal("Read \"1 23\" as 123", noted.SubTitle);
    }

    [Fact]
    public void Build_Failure_UsesWarningIconAndHelpLink()
    {
        var failure = new ConversionOutcome(false, 1m, "zzz", "usd", string.Empty)
        {
            Title = "ZZZ is not a valid currency",
            HelpUrl = "https://example.invalid/currencies",
        };

        var result = ResultBuilder.Build(failure, new PluginSettings(), null, "icon.png", "warn.png");

        Assert.Equal("ZZZ is not a valid currency", result.Title);
        Assert.Equal("warn.png", result.IcoPath);
        Assert.Equal(ResultBuilder.ErrorSubtitle, result.SubTitle);
        Assert.Equal("https://example.invalid/currencies", Assert.IsType<ResultContext>(result.ContextData).Link);
    }

    [Theory]
    [InlineData("alias", true)]
    [InlineData("alias add bucks usd", true)]
    [InlineData("  Alias remove x", true)]
    [InlineData("aliases", false)]
    [InlineData("100 alias", false)]
    public void IsAliasCommand(string search, bool expected)
    {
        Assert.Equal(expected, AliasCommands.IsAliasCommand(search));
    }

    private static (AliasCommands Commands, AliasManager Aliases, List<string> Queries) CreateCommands()
    {
        var aliases = new AliasManager(new Dictionary<string, string> { ["dollar"] = "usd", ["quid"] = "gbp" });
        List<string> queries = [];
        var commands = new AliasCommands(aliases, () => "icon.png", () => "warn.png", queries.Add, (_, _) => { });
        return (commands, aliases, queries);
    }

    [Fact]
    public void AliasList_ShowsMaintenanceThenAliases_AndFilters()
    {
        var (commands, _, _) = CreateCommands();

        var all = commands.GetResults("alias");
        Assert.Equal("Add an alias", all[0].Title);
        Assert.Contains(all, r => r.Title == "dollar ⇒ USD");
        Assert.Contains(all, r => r.Title == "quid ⇒ GBP");

        var filtered = commands.GetResults("alias gbp");
        Assert.Equal(["quid ⇒ GBP"], filtered.Select(r => r.Title).ToList());
    }

    [Fact]
    public void AliasAdd_ValidatesThenSaves()
    {
        var (commands, aliases, queries) = CreateCommands();

        Assert.Contains("already points to USD", commands.GetResults("alias add dollar eur")[0].Title, StringComparison.Ordinal);
        Assert.Contains("can only contain", commands.GetResults("alias add b1g usd")[0].Title, StringComparison.Ordinal);
        Assert.Contains("does not look like", commands.GetResults("alias add bucks $$")[0].Title, StringComparison.Ordinal);

        var add = commands.GetResults("alias add bucks usd").Single();
        Assert.Equal("Add alias bucks ⇒ USD", add.Title);
        add.Action(new Wox.Plugin.ActionContext());

        Assert.Equal("usd", aliases.GetAlias("bucks"));
        Assert.Equal(["alias bucks"], queries);
    }

    [Fact]
    public void AliasRemove_AsksThenRemoves()
    {
        var (commands, aliases, _) = CreateCommands();

        Assert.Contains("no alias named", commands.GetResults("alias remove nope")[0].Title, StringComparison.Ordinal);

        var confirm = commands.GetResults("alias remove quid").Single();
        Assert.Equal("Remove alias quid ⇒ GBP?", confirm.Title);
        Assert.Equal("gbp", aliases.GetAlias("quid"));

        confirm.Action(new Wox.Plugin.ActionContext());
        Assert.Null(aliases.GetAlias("quid"));
    }
}
