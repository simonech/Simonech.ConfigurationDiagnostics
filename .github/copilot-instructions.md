# Copilot Instructions

## Purpose

Keep this repository focused on a reusable configuration diagnostics library plus clear runnable examples.

## Naming

- Use `Simonech.ConfigurationDiagnostics` namespace for library code.
- Favor explicit public API names around diagnostics and filtering.
- Keep builder methods fluent and composable.

## API Design

- Prefer additive fluent options over hardcoded behavior.
- Preserve sensible defaults while allowing override via lambdas.
- Keep output models immutable/read-only from consumer perspective.

## Quality Bar

- Update XML docs whenever public APIs change.
- Keep example profiles in `ConfigurationDiagnostics.Example.Console` aligned with new features.
- Keep ASP.NET example output and table grouping aligned with console semantics.
- Validate with `dotnet build ConfigurationDiagnostics.sln` after changes.

## Scope Discipline

- Library project should not contain console formatting logic.
- Console and ASP.NET example projects can own rendering/printing concerns.
- Avoid coupling diagnostics internals to app-specific options types.
