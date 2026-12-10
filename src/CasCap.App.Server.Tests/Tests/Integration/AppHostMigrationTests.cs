using CasCap.Extensions;
using System.Text.Json;

namespace CasCap.Tests;

/// <summary>Verifies configuration binding precedes migration-mode validation of invalid daemon roles.</summary>
[Trait("Category", "Integration")]
[Trait("Category", "Roles")]
public sealed class AppHostMigrationTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData(null, false)]
    [InlineData("", true)]
    [InlineData("", false)]
    [InlineData(" \t ", true)]
    [InlineData(" \t ", false)]
    [InlineData(" , ", true)]
    [InlineData(" , ", false)]
    [InlineData("unknown", true)]
    [InlineData("unknown", false)]
    [InlineData("Gateway,DbMigrator", true)]
    [InlineData("Gateway,DbMigrator", false)]
    public void InitializeConfiguration_ApplyMigrationOverride(string? selection, bool migrateArgument)
    {
        var environmentName = $"MigrationOverride-{Guid.NewGuid():N}";
        var settingsPath = Path.Combine(AppContext.BaseDirectory, $"appsettings.{environmentName}.json");
        File.WriteAllText(settingsPath, JsonSerializer.Serialize(new
        {
            CasCap = new { FeatureConfig = new { EnabledFeatures = selection } },
        }));

        try
        {
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
            {
                DisableDefaults = true,
                EnvironmentName = environmentName,
            });
            using var configuration = builder.Configuration;
            var (_, configured, _) = builder.InitializeConfiguration(typeof(object).Assembly);

            Assert.Equal(selection, configured.EnabledFeatures);
            if (migrateArgument)
                Assert.Equal([FeatureNames.DbMigrator], AppHost.ApplyMigrationOverride(configured, migrateArgument));
            else
                Assert.Throws<InvalidOperationException>(() => AppHost.ApplyMigrationOverride(configured, migrateArgument));

            Assert.Equal(selection, configured.EnabledFeatures);
        }
        finally
        {
            File.Delete(settingsPath);
        }
    }
}
