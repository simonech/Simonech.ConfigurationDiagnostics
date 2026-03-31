# Simonech.ConfigurationDiagnostics

Inspect where each configuration key/value comes from across providers, plus optional options-default diagnostics.

## Features

- Fluent diagnostics builder with provider, key, options-type, and naming filters
- Defaults tuned for practical app diagnostics
- Optional include/exclude of Microsoft options namespaces
- Optional display of unconfigured option defaults
- Works with generic host and ASP.NET apps

## Projects

- `Simonech.ConfigurationDiagnostics`: reusable diagnostics library
- `ConfigurationDiagnostics.Example.Console`: runnable console example showing multiple filter profiles
- `ConfigurationDiagnostics.Example.AspNet`: runnable ASP.NET Razor Pages example rendering grouped diagnostics in a table

## Build

```bash
dotnet build ConfigurationDiagnostics.sln
```

## Installation

Reference the project from your app:

```xml
<ItemGroup>
  <ProjectReference Include="..\ConfigurationDiagnostics\ConfigurationDiagnostics.csproj" />
</ItemGroup>
```

For NuGet packaging, use `Simonech.ConfigurationDiagnostics` as package id.

## Quick Start

```csharp
using Simonech.ConfigurationDiagnostics;
using Microsoft.Extensions.Configuration;

var root = (IConfigurationRoot)builder.Configuration;

var results = new ConfigurationDiagnosticsBuilder()
    .ExcludeMicrosoftOptions()
    .HideUnconfiguredOptionDefaults()
    .Build(root, builder.Services, app.Services);
```

## Fluent API

- `WithProviderSelection(...)`
- `WithProviderFilter(...)`
- `WithKeyFilter(...)`
- `WithOptionsTypeFilter(...)`
- `IncludeMicrosoftOptions()` / `ExcludeMicrosoftOptions()`
- `ShowUnconfiguredOptionDefaults()` / `HideUnconfiguredOptionDefaults()`
- `WithProviderName(...)`
- `WithSectionNameResolver(...)`
- `Build(...)`

## Example Profiles

In `ConfigurationDiagnostics.Example.Console`, run with:

```bash
dotnet run --project ConfigurationDiagnostics.Example.Console/ConfigurationDiagnostics.Example.Console.csproj -- --profile=app-focused
```

Available profiles:

- `app-focused`: app-oriented output
- `full-app-diagnostics`: app providers + options defaults, excludes Microsoft options
- `full-diagnostics`: host + app, all defaults
- `app-only`: `App:*` keys with custom provider naming

In order to show also additional appsettings (the `Development` environment) an env-var override and the cmd line override, try this command.

```bash
dotnet run  DOTNET_ENVIRONMENT=Development App__EnvironmentLabel=env dotnet run -- "App:EnvironmentLabel=cmdline"
```

### Sample output

For each value it shows:

```bash
=== App:EnvironmentLabel ===
  OptionsDefault                                               -> DefaultEnv
  JsonConfigurationProvider (appsettings.json)                 -> Base
  JsonConfigurationProvider (appsettings.Development.json)     -> Development
  EnvironmentVariablesConfigurationProvider                    -> env
  CommandLineConfigurationProvider                             -> cmdline
  FINAL VALUE: cmdline  (from CommandLineConfigurationProvider)
```

## ASP.NET Example

Run the web sample:

```bash
dotnet run --project ConfigurationDiagnostics.Example.AspNet/ConfigurationDiagnostics.Example.AspNet.csproj
```

Then open the root page and optionally pass a profile via query string:

- `/?profile=app-focused`
- `/?profile=full-app-diagnostics`
- `/?profile=full-diagnostics`
- `/?profile=app-only`

The page groups diagnostics by key, shows a top final-value row, and lists provider steps below it.

![Sample Site](assets/output-sample.png)

## GitHub Actions

- CI workflow: `.github/workflows/ci.yml`
- Release workflow: `.github/workflows/release.yml` (tag `v*` to build, pack, and publish a GitHub release)

## Notes

- Provider order determines winner values.
- Host bootstrap providers can be included or excluded based on selection/filter strategy.
- Options defaults are constructor/initializer defaults, not bound final values.
