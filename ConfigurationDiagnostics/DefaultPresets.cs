using Microsoft.Extensions.Configuration;

namespace Simonech.ConfigurationDiagnostics;

/// <summary>
/// Provides reusable default filters and naming conventions for provenance collection.
/// </summary>
public static class DefaultPresets
{
    /// <summary>
    /// Selects providers that belong to app configuration by skipping host bootstrap providers
    /// before the first JSON provider.
    /// </summary>
    /// <param name="providers">All providers from the configuration root.</param>
    /// <returns>The providers considered part of app configuration.</returns>
    public static IEnumerable<IConfigurationProvider> SelectAppProviders(IReadOnlyList<IConfigurationProvider> providers)
    {
        var firstJsonIndex = providers.ToList().FindIndex(IsJsonProvider);
        return firstJsonIndex >= 0 ? providers.Skip(firstJsonIndex) : providers;
    }

    /// <summary>
    /// Determines whether a key represents a nested section key path.
    /// </summary>
    /// <param name="key">The configuration key to evaluate.</param>
    /// <returns><see langword="true"/> when the key contains a section separator and does not start with one.</returns>
    public static bool KeyHasSection(string key)
    {
        return key.Contains(":", StringComparison.Ordinal) && !key.StartsWith(':');
    }

    /// <summary>
    /// Creates a human-readable provider name, including JSON source path when available.
    /// </summary>
    /// <param name="provider">The provider to name.</param>
    /// <returns>A provider display name suitable for diagnostic output.</returns>
    public static string ProviderDisplayName(IConfigurationProvider provider)
    {
        if (!IsJsonProvider(provider))
        {
            return provider.GetType().Name;
        }

        var source = provider.GetType().GetProperty("Source")?.GetValue(provider);
        var path = source?.GetType().GetProperty("Path")?.GetValue(source) as string;

        return string.IsNullOrWhiteSpace(path)
            ? provider.GetType().Name
            : $"{provider.GetType().Name} ({path})";
    }

    /// <summary>
    /// Resolves the default configuration section name for an options type.
    /// </summary>
    /// <param name="optionsType">The options type to map to a section name.</param>
    /// <returns>The type name without the Options suffix when present; otherwise the type name.</returns>
    public static string SectionNameFromOptionsType(Type optionsType)
    {
        const string suffix = "Options";
        return optionsType.Name.EndsWith(suffix, StringComparison.Ordinal)
            ? optionsType.Name[..^suffix.Length]
            : optionsType.Name;
    }

    private static bool IsJsonProvider(IConfigurationProvider provider)
    {
        return string.Equals(provider.GetType().Name, "JsonConfigurationProvider", StringComparison.Ordinal);
    }
}