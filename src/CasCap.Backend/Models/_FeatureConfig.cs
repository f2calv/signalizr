namespace CasCap.Models;

/// <summary>Strongly-typed configuration for the comma-separated feature-flag string.</summary>
/// <remarks>
/// Binds from <c>CasCap:FeatureConfig:EnabledFeatures</c>, which arrives identically from
/// <c>appsettings.json</c>, a mounted file, a projected ConfigMap key or the
/// <c>CasCap__FeatureConfig__EnabledFeatures</c> environment variable.
/// </remarks>
public sealed record FeatureConfig
{
    /// <summary>Configuration section name used for options binding.</summary>
    public static string ConfigurationSectionName => $"{nameof(CasCap)}:{nameof(FeatureConfig)}";

    /// <summary>Comma-separated list of enabled feature names.</summary>
    [Required]
    public required string EnabledFeatures { get; init; }

    /// <summary>Parses <see cref="EnabledFeatures"/> into a case-insensitive set of feature names.</summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="EnabledFeatures"/> is null, empty or contains a value not present in
    /// <see cref="FeatureNames.ValidNames"/>.
    /// </exception>
    public HashSet<string> GetEnabledFeatures()
    {
        if (string.IsNullOrWhiteSpace(EnabledFeatures))
            throw new InvalidOperationException(
                $"No features are enabled. Valid names: {string.Join(", ", FeatureNames.ValidNames)}.");

        var features = EnabledFeatures
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (features.Count == 0)
            throw new InvalidOperationException(
                $"No features are enabled. Valid names: {string.Join(", ", FeatureNames.ValidNames)}.");

        var unknown = features.Where(f => !FeatureNames.ValidNames.Contains(f)).ToList();
        if (unknown.Count > 0)
            throw new InvalidOperationException(
                $"Unrecognised feature name(s): {string.Join(", ", unknown)}. " +
                $"Valid names: {string.Join(", ", FeatureNames.ValidNames)}.");

        if (features.Contains(FeatureNames.Mcp)
            && (!features.Contains(FeatureNames.Gateway) || !features.Contains(FeatureNames.Receiver)))
            throw new InvalidOperationException(
                "The Mcp role requires Gateway and Receiver in the same process for resolved groups and live subscriber counts.");

        if (features.Contains(FeatureNames.Comms) && features.Count > 1)
            throw new InvalidOperationException(
                "The Comms role runs alone: it subscribes to a gateway as a client and must not share a process with another role.");

        if (features.Contains(FeatureNames.DbMigrator) && features.Count > 1)
            throw new InvalidOperationException(
                "The finite DbMigrator role cannot be combined with daemon roles.");

        return features;
    }
}
