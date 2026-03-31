using Simonech.ConfigurationDiagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

// Host builder configures appsettings, environment settings, user secrets,
// environment variables, command line, DI, logging, and options plumbing.
var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection("App"));

using var host = builder.Build();

var appOptions = host.Services.GetRequiredService<IOptions<AppOptions>>().Value;
Console.WriteLine($"Loaded AppOptions: Name={appOptions.Name}, EnvironmentLabel={appOptions.EnvironmentLabel}");

var root = (IConfigurationRoot)builder.Configuration;

var profileName = GetProfileName(args) ?? "full-app-diagnostics";

var profiles = new Dictionary<string, Func<ConfigurationDiagnosticsBuilder>>(StringComparer.OrdinalIgnoreCase)
{
    // Example 1: practical app-facing output (recommended default)
    ["app-focused"] = () => new ConfigurationDiagnosticsBuilder()
        .ExcludeMicrosoftOptions()
        .HideUnconfiguredOptionDefaults(),

    // Example 2: include everything from host + app with default provider naming
    ["full-app-diagnostics"] = () => new ConfigurationDiagnosticsBuilder()
        .ExcludeMicrosoftOptions()
        .ShowUnconfiguredOptionDefaults(),

    // Example 2: include everything from host + app with default provider naming
    ["full-diagnostics"] = () => new ConfigurationDiagnosticsBuilder()
        .WithProviderSelection(all => all)
        .IncludeMicrosoftOptions()
        .ShowUnconfiguredOptionDefaults(),

    // Example 3: App section only, JSON/env/cmd providers, custom provider names
    ["app-only"] = () => new ConfigurationDiagnosticsBuilder()
        .WithProviderSelection(DefaultPresets.SelectAppProviders)
        .WithProviderFilter(provider =>
            provider.GetType().Name is "JsonConfigurationProvider"
            or "EnvironmentVariablesConfigurationProvider"
            or "CommandLineConfigurationProvider")
        .WithKeyFilter(key => key.StartsWith("App:", StringComparison.Ordinal))
        .WithOptionsTypeFilter(type => type == typeof(AppOptions))
        .ExcludeMicrosoftOptions()
        .HideUnconfiguredOptionDefaults()
        .WithProviderName(provider => $"CUSTOM::{DefaultPresets.ProviderDisplayName(provider)}")
        .WithSectionNameResolver(type => type == typeof(AppOptions)
            ? "App"
            : DefaultPresets.SectionNameFromOptionsType(type)),
};

if (!profiles.TryGetValue(profileName, out var profileFactory))
{
    Console.WriteLine($"Unknown profile '{profileName}'.");
    Console.WriteLine("Available profiles: " + string.Join(", ", profiles.Keys.OrderBy(k => k)));
    return;
}

Console.WriteLine($"Profile: {profileName}");

var provenance = profileFactory()
    .Build(root, builder.Services, host.Services);

foreach (var providerName in provenance.ProviderNames)
{
    Console.WriteLine($"Provider: {providerName}");
}

// Output everything
foreach (var key in provenance.Entries.Keys.OrderBy(k => k))
{
    Console.WriteLine($"\n=== {key} ===");

    foreach (var entry in provenance.Entries[key])
    {
        Console.WriteLine($"  {entry.Provider,-60} -> {entry.Value}");
    }

    // Final value = from the LAST provider with a non-null value
    var final = provenance.Entries[key].LastOrDefault(p => p.Value != null);
    if (final is null)
    {
        Console.WriteLine("  FINAL VALUE: <null>  (from none)");
        continue;
    }

    Console.WriteLine($"  FINAL VALUE: {final.Value}  (from {final.Provider})");
}

Console.WriteLine("\nDone.");

static string? GetProfileName(string[] args)
{
    const string prefix = "--profile=";
    var arg = args.FirstOrDefault(a => a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    return arg?[prefix.Length..];
}