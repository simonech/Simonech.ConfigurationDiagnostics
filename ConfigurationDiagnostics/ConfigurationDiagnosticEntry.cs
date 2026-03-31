namespace Simonech.ConfigurationDiagnostics;

/// <summary>
/// Represents a single value contribution for a key from a specific provider.
/// </summary>
/// <param name="Provider">The display name of the provider that supplied the value.</param>
/// <param name="Value">The value contributed by the provider for the key.</param>
public sealed record ConfigurationDiagnosticEntry(string Provider, string? Value);