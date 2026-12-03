using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;


namespace CurrencyConverterPlugin.Tests;

public class AliasManagerTests
{
    [Theory]
    [InlineData("usd")]
    [InlineData("euro")]
    [InlineData("$")]
    [InlineData("\u20AC")]
    [InlineData("\u20BD")]
    [InlineData("my_alias")]
    public void ValidateKeyFormat_AcceptsValidKeys(string key)
    {
        Assert.True(AliasManager.ValidateKeyFormat(key));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void ValidateKeyFormat_RejectsWhitespaceOrEmpty(string key)
    {
        Assert.False(AliasManager.ValidateKeyFormat(key));
    }

    [Theory]
    [InlineData("usd123")]
    [InlineData("!!!")]
    [InlineData("123")]
    [InlineData("ab cd")]
    public void ValidateKeyFormat_RejectsKeysWithInvalidCharacters(string key)
    {
        Assert.False(AliasManager.ValidateKeyFormat(key));
    }

    [Fact]
    public void HasAlias_And_GetAlias_WorkWithSeededDictionary()
    {
        var manager = new AliasManager(new Dictionary<string, string>
        {
            ["$"] = "usd",
            ["Euro"] = "eur",
        });

        Assert.True(manager.HasAlias("$"));
        Assert.Equal("usd", manager.GetAlias("$"));
        Assert.True(manager.HasAlias("euro"));
        Assert.Equal("eur", manager.GetAlias("euro"));
        Assert.False(manager.HasAlias("missing"));
        Assert.Null(manager.GetAlias("missing"));
    }

    [Fact]
    public void GetAllAliases_ReturnsSnapshotCopy()
    {
        var aliases = new Dictionary<string, string> { ["$"] = "usd" };
        var manager = new AliasManager(aliases);

        Dictionary<string, string> snapshot = manager.GetAllAliases();
        Assert.NotSame(aliases, snapshot);
        Assert.Equal("usd", snapshot["$"]);
    }

    [Fact]
    public void EmbeddedDefaults_AreValidAliases()
    {
        var manager = new AliasManager(new Dictionary<string, string>());
        manager.ResetToDefault();

        Assert.True(manager.GetAllAliases().Count > 100);
        Assert.Equal("usd", manager.GetAlias("$"));
        Assert.Equal("btc", manager.GetAlias("bitcoin"));
    }

    [Fact]
    public void FileBacked_CreatesFileFromDefaults_AndPersistsChanges()
    {
        string dir = Path.Combine(Path.GetTempPath(), "cc-alias-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(dir, "alias.json");
        try
        {
            using (var manager = new AliasManager(file, () => """{ "Dollar": "USD" }"""))
            {
                manager.EnsureLoaded();
                Assert.True(File.Exists(file));
                Assert.Equal("usd", manager.GetAlias("dollar"));

                manager.SetAlias("bucks", "USD");
                Assert.True(manager.RemoveAlias("dollar"));
                Assert.False(manager.RemoveAlias("missing"));
            }

            using var reloaded = new AliasManager(file, () => "{}");
            reloaded.EnsureLoaded();
            Assert.Equal("usd", reloaded.GetAlias("bucks"));
            Assert.Null(reloaded.GetAlias("dollar"));

            string export = reloaded.ExportAliases(dir);
            Assert.Contains("\"bucks\"", File.ReadAllText(export), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void FileBacked_KeepsUserFile_AndRejectsInvalidJson()
    {
        string dir = Path.Combine(Path.GetTempPath(), "cc-alias-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(dir, "alias.json");
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(file, """{ "quid": "gbp", }""");
            using (var manager = new AliasManager(file, () => """{ "x": "usd" }"""))
            {
                manager.EnsureLoaded();
                Assert.Equal("gbp", manager.GetAlias("quid"));
                Assert.Null(manager.GetAlias("x"));
            }

            File.WriteAllText(file, "not json");
            using var broken = new AliasManager(file, () => "{}");
            Assert.ThrowsAny<System.Text.Json.JsonException>(broken.EnsureLoaded);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}