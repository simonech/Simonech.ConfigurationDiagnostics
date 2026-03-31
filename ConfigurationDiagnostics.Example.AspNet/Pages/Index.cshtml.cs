using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Simonech.ConfigurationDiagnostics;

namespace ConfigurationDiagnostics.Example.AspNet.Pages;

public class IndexModel : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;
    private readonly IServiceCollection _services;
    private readonly IOptions<AppOptions> _appOptions;

    public IndexModel(
        IConfiguration configuration,
        IServiceProvider serviceProvider,
        IServiceCollection services,
        IOptions<AppOptions> appOptions)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
        _services = services;
        _appOptions = appOptions;
    }

    [BindProperty(SupportsGet = true)]
    public string? Profile { get; set; }

    public string EffectiveProfile { get; private set; } = "full-app-diagnostics";

    public AppOptions LoadedAppOptions { get; private set; } = new();

    public IReadOnlyList<string> ProviderNames { get; private set; } = Array.Empty<string>();

    public IReadOnlyList<ProfileOption> ProfileOptions { get; private set; } = Array.Empty<ProfileOption>();

    public IReadOnlyList<DiagnosticGroup> Groups { get; private set; } = Array.Empty<DiagnosticGroup>();

    public void OnGet()
    {
        LoadedAppOptions = _appOptions.Value;

        var profiles = new Dictionary<string, ProfileDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["app-focused"] = new ProfileDefinition(
                "App-focused",
                "Shows practical app diagnostics only: excludes Microsoft options and hides defaults that are not configured.",
                () => new ConfigurationDiagnosticsBuilder()
                    .ExcludeMicrosoftOptions()
                    .HideUnconfiguredOptionDefaults()),
            ["full-app-diagnostics"] = new ProfileDefinition(
                "Full app diagnostics",
                "Shows app-level diagnostics with defaults included, while still excluding Microsoft options namespaces.",
                () => new ConfigurationDiagnosticsBuilder()
                    .ExcludeMicrosoftOptions()
                    .ShowUnconfiguredOptionDefaults()),
            ["full-diagnostics"] = new ProfileDefinition(
                "Full diagnostics",
                "Shows host and app providers and includes Microsoft options for maximum visibility.",
                () => new ConfigurationDiagnosticsBuilder()
                    .WithProviderSelection(all => all)
                    .IncludeMicrosoftOptions()
                    .ShowUnconfiguredOptionDefaults()),
            ["app-only"] = new ProfileDefinition(
                "App only",
                "Restricts providers and keys to App section semantics with custom provider naming.",
                () => new ConfigurationDiagnosticsBuilder()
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
                        : DefaultPresets.SectionNameFromOptionsType(type))),
        };

        ProfileOptions = profiles
            .Select(kvp => new ProfileOption(kvp.Key, kvp.Value.DisplayName, kvp.Value.Description))
            .ToList();

        var selected = Profile ?? EffectiveProfile;
        if (!profiles.TryGetValue(selected, out var profileDefinition))
        {
            selected = EffectiveProfile;
            profileDefinition = profiles[EffectiveProfile];
        }

        EffectiveProfile = selected;

        var root = (IConfigurationRoot)_configuration;
        var diagnostics = profileDefinition.Factory().Build(root, _services, _serviceProvider);

        ProviderNames = diagnostics.ProviderNames;

        var groups = new List<DiagnosticGroup>();
        foreach (var key in diagnostics.Entries.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            var entries = diagnostics.Entries[key];
            var final = entries.LastOrDefault(entry => entry.Value != null);

            var steps = entries
                .Select((entry, index) => new DiagnosticStep(index + 1, entry.Provider, entry.Value))
                .ToList();

            groups.Add(new DiagnosticGroup(
                key,
                final?.Provider ?? "none",
                final?.Value ?? "<null>",
                steps));
        }

        Groups = groups;
    }

    public sealed record DiagnosticGroup(
        string Key,
        string FinalProvider,
        string? FinalValue,
        IReadOnlyList<DiagnosticStep> Steps);

    public sealed record DiagnosticStep(int Order, string Provider, string? Value);

    public sealed record ProfileOption(string Key, string DisplayName, string Description);

    private sealed record ProfileDefinition(
        string DisplayName,
        string Description,
        Func<ConfigurationDiagnosticsBuilder> Factory);

}
