using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace Simonech.ConfigurationDiagnostics;

/// <summary>
/// Builds provenance output for configuration keys with customizable filtering and naming.
/// </summary>
public sealed class ConfigurationDiagnosticsBuilder
{
    private Func<IReadOnlyList<IConfigurationProvider>, IEnumerable<IConfigurationProvider>> _providerSelection =
        DefaultPresets.SelectAppProviders;

    private Func<IConfigurationProvider, bool> _providerFilter = _ => true;
    private Func<string, bool> _keyFilter = DefaultPresets.KeyHasSection;
    private Func<Type, bool> _optionsTypeFilter = _ => true;
    private bool _includeMicrosoftOptions = true;
    private bool _showUnconfiguredOptionDefaults = true;
    private Func<IConfigurationProvider, string> _providerName = DefaultPresets.ProviderDisplayName;
    private Func<Type, string> _sectionNameResolver = DefaultPresets.SectionNameFromOptionsType;

    /// <summary>
    /// Sets provider selection for the initial provider sequence.
    /// </summary>
    /// <param name="providerSelection">A function that selects providers from the full provider list.</param>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder WithProviderSelection(
        Func<IReadOnlyList<IConfigurationProvider>, IEnumerable<IConfigurationProvider>> providerSelection)
    {
        _providerSelection = providerSelection;
        return this;
    }

    /// <summary>
    /// Sets a predicate used to filter providers after selection.
    /// </summary>
    /// <param name="providerFilter">Predicate determining whether each provider is included.</param>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder WithProviderFilter(Func<IConfigurationProvider, bool> providerFilter)
    {
        _providerFilter = providerFilter;
        return this;
    }

    /// <summary>
    /// Sets a predicate used to filter configuration keys.
    /// </summary>
    /// <param name="keyFilter">Predicate determining whether each discovered key is included.</param>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder WithKeyFilter(Func<string, bool> keyFilter)
    {
        _keyFilter = keyFilter;
        return this;
    }

    /// <summary>
    /// Sets a predicate used to filter discovered options types.
    /// </summary>
    /// <param name="optionsTypeFilter">Predicate determining whether an options type is included.</param>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder WithOptionsTypeFilter(Func<Type, bool> optionsTypeFilter)
    {
        _optionsTypeFilter = optionsTypeFilter;
        return this;
    }

    /// <summary>
    /// Includes options types in Microsoft namespaces during options discovery.
    /// </summary>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder IncludeMicrosoftOptions()
    {
        _includeMicrosoftOptions = true;
        return this;
    }

    /// <summary>
    /// Excludes options types in Microsoft namespaces during options discovery.
    /// </summary>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder ExcludeMicrosoftOptions()
    {
        _includeMicrosoftOptions = false;
        return this;
    }

    /// <summary>
    /// Includes default option values even when no provider entry exists for the key.
    /// </summary>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder ShowUnconfiguredOptionDefaults()
    {
        _showUnconfiguredOptionDefaults = true;
        return this;
    }

    /// <summary>
    /// Hides default option values for keys that are not present in provider entries.
    /// </summary>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder HideUnconfiguredOptionDefaults()
    {
        _showUnconfiguredOptionDefaults = false;
        return this;
    }

    /// <summary>
    /// Sets a function to format provider display names.
    /// </summary>
    /// <param name="providerName">Function that maps a provider to a display name.</param>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder WithProviderName(Func<IConfigurationProvider, string> providerName)
    {
        _providerName = providerName;
        return this;
    }

    /// <summary>
    /// Sets a function that maps an options type to a configuration section name.
    /// </summary>
    /// <param name="sectionNameResolver">Function that resolves section names for options types.</param>
    /// <returns>The current builder instance.</returns>
    public ConfigurationDiagnosticsBuilder WithSectionNameResolver(Func<Type, string> sectionNameResolver)
    {
        _sectionNameResolver = sectionNameResolver;
        return this;
    }

    /// <summary>
    /// Builds provenance data from configuration providers and registered options.
    /// </summary>
    /// <param name="configurationRoot">The configuration root to inspect.</param>
    /// <param name="services">The service registrations used to discover configured options types.</param>
    /// <param name="serviceProvider">The built service provider used for options resolution.</param>
    /// <returns>A <see cref="ConfigurationDiagnosticResults"/> containing provider names and key provenance entries.</returns>
    public ConfigurationDiagnosticResults Build(
        IConfigurationRoot configurationRoot,
        IServiceCollection services,
        IServiceProvider serviceProvider)
    {
        var entries = new Dictionary<string, List<ConfigurationDiagnosticEntry>>(StringComparer.OrdinalIgnoreCase);
        var providerNames = new List<string>();

        var allProviders = configurationRoot.Providers.ToList();
        var selectedProviders = _providerSelection(allProviders).Where(_providerFilter).ToList();

        foreach (var provider in selectedProviders)
        {
            var providerName = _providerName(provider);
            providerNames.Add(providerName);

            foreach (var key in EnumerateKeys(provider))
            {
                if (!_keyFilter(key))
                {
                    continue;
                }

                provider.TryGet(key, out var value);

                if (!entries.TryGetValue(key, out var values))
                {
                    values = new List<ConfigurationDiagnosticEntry>();
                    entries[key] = values;
                }

                values.Add(new ConfigurationDiagnosticEntry(providerName, value));
            }
        }

        AddRegisteredOptionsToEntries(services, serviceProvider, entries);

        var readOnlyEntries = entries.ToDictionary(
            kvp => kvp.Key,
            kvp => (IReadOnlyList<ConfigurationDiagnosticEntry>)kvp.Value,
            StringComparer.OrdinalIgnoreCase);

        return new ConfigurationDiagnosticResults(readOnlyEntries, providerNames);
    }

    private void AddRegisteredOptionsToEntries(
        IServiceCollection services,
        IServiceProvider serviceProvider,
        Dictionary<string, List<ConfigurationDiagnosticEntry>> entries)
    {
        var optionTypes = services
            .Where(d => d.ServiceType.IsGenericType)
            .Where(d => d.ServiceType.GetGenericTypeDefinition() == typeof(IConfigureOptions<>))
            .Select(d => d.ServiceType.GetGenericArguments()[0])
            .Where(type => _includeMicrosoftOptions || !IsMicrosoftOptionsType(type))
            .Where(_optionsTypeFilter)
            .Distinct();

        foreach (var optionType in optionTypes)
        {
            object? optionsInstance;

            try
            {
                optionsInstance = Activator.CreateInstance(optionType);
            }
            catch
            {
                continue;
            }

            if (optionsInstance is null)
            {
                continue;
            }

            var sectionName = _sectionNameResolver(optionType);

            foreach (var defaultEntry in EnumerateDefaultEntries(optionsInstance, sectionName))
            {
                var key = defaultEntry.Key;
                var value = defaultEntry.Value;

                if (!_showUnconfiguredOptionDefaults && !entries.ContainsKey(key))
                {
                    continue;
                }

                if (!entries.TryGetValue(key, out var values))
                {
                    values = new List<ConfigurationDiagnosticEntry>();
                    entries[key] = values;
                }

                values.Insert(0, new ConfigurationDiagnosticEntry("OptionsDefault", value));
            }
        }
    }

    private static bool IsMicrosoftOptionsType(Type type)
    {
        return type.Namespace?.StartsWith("Microsoft.", StringComparison.Ordinal) ?? false;
    }

    private static IEnumerable<KeyValuePair<string, string?>> EnumerateDefaultEntries(object instance, string prefix)
    {
        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var entry in EnumerateDefaultEntriesCore(instance, prefix, visited))
        {
            yield return entry;
        }
    }

    private static IEnumerable<KeyValuePair<string, string?>> EnumerateDefaultEntriesCore(
        object instance,
        string prefix,
        HashSet<object> visited)
    {
        if (!visited.Add(instance))
        {
            yield break;
        }

        foreach (var property in instance.GetType().GetProperties())
        {
            if (!property.CanRead || property.GetIndexParameters().Length != 0)
            {
                continue;
            }

            var key = ConfigurationPath.Combine(prefix, property.Name);
            object? value;

            try
            {
                value = property.GetValue(instance);
            }
            catch
            {
                continue;
            }

            if (value is null)
            {
                yield return new KeyValuePair<string, string?>(key, null);
                continue;
            }

            var valueType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            if (IsLeafType(valueType))
            {
                yield return new KeyValuePair<string, string?>(key, value.ToString());
                continue;
            }

            if (value is System.Collections.IEnumerable enumerable && value is not string)
            {
                // Enumerate only concrete list-like collections to avoid lazy/unbounded enumerables.
                if (value is not System.Collections.IList list)
                {
                    yield return new KeyValuePair<string, string?>(key, value.ToString());
                    continue;
                }

                for (var index = 0; index < list.Count; index++)
                {
                    var item = list[index];
                    var itemKey = ConfigurationPath.Combine(key, index.ToString(CultureInfo.InvariantCulture));

                    if (item is null)
                    {
                        yield return new KeyValuePair<string, string?>(itemKey, null);
                        continue;
                    }

                    var itemType = item.GetType();
                    if (IsLeafType(itemType) || !ShouldRecurseIntoType(itemType))
                    {
                        yield return new KeyValuePair<string, string?>(itemKey, item.ToString());
                        continue;
                    }

                    foreach (var child in EnumerateDefaultEntriesCore(item, itemKey, visited))
                    {
                        yield return child;
                    }
                }

                continue;
            }

            // Recurse only into likely app POCOs. For framework/system objects,
            // keep a compact leaf representation to prevent very deep graphs.
            if (!ShouldRecurseIntoType(valueType))
            {
                yield return new KeyValuePair<string, string?>(key, value.ToString());
                continue;
            }

            foreach (var child in EnumerateDefaultEntriesCore(value, key, visited))
            {
                yield return child;
            }
        }

        visited.Remove(instance);
    }

    private static bool IsLeafType(Type type)
    {
        return type.IsPrimitive
               || type.IsEnum
               || type == typeof(string)
               || type == typeof(decimal)
               || type == typeof(DateTime)
               || type == typeof(DateTimeOffset)
               || type == typeof(TimeSpan)
               || type == typeof(Guid);
    }

    private static bool ShouldRecurseIntoType(Type type)
    {
        var ns = type.Namespace;
        if (string.IsNullOrEmpty(ns))
        {
            return true;
        }

        return !ns.StartsWith("System", StringComparison.Ordinal)
            && !ns.StartsWith("Microsoft", StringComparison.Ordinal);
    }

    private static IEnumerable<string> EnumerateKeys(IConfigurationProvider provider)
    {
        var queue = new Queue<string?>();
        queue.Enqueue(null);

        while (queue.Count > 0)
        {
            var prefix = queue.Dequeue();
            foreach (var segment in provider.GetChildKeys(Enumerable.Empty<string>(), prefix).Distinct())
            {
                var fullKey = prefix is null ? segment : ConfigurationPath.Combine(prefix, segment);
                queue.Enqueue(fullKey);

                if (provider.TryGet(fullKey, out _))
                {
                    yield return fullKey;
                }
            }
        }
    }
}