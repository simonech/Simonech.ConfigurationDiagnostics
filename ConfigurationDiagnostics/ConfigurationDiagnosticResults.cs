namespace Simonech.ConfigurationDiagnostics;

/// <summary>
/// Contains collected provenance entries and provider names for a configuration snapshot.
/// </summary>
public sealed class ConfigurationDiagnosticResults
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationDiagnosticResults"/> class.
    /// </summary>
    /// <param name="entries">Collected entries grouped by configuration key.</param>
    /// <param name="providerNames">Provider display names in evaluation order.</param>
    public ConfigurationDiagnosticResults(
        IReadOnlyDictionary<string, IReadOnlyList<ConfigurationDiagnosticEntry>> entries,
        IReadOnlyList<string> providerNames)
    {
        Entries = entries;
        ProviderNames = providerNames;
    }

    /// <summary>
    /// Gets collected provenance entries grouped by configuration key.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<ConfigurationDiagnosticEntry>> Entries { get; }

    /// <summary>
    /// Gets provider display names in the order they were evaluated.
    /// </summary>
    public IReadOnlyList<string> ProviderNames { get; }
}