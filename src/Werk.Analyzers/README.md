# Werk.Analyzers

Roslyn analyzer `DevelopmentDependency` package enforcing Werk C#, `.NET`,
Native AOT, and `.NET MAUI` conventions at build time.
The bundled `buildTransitive` targets activate automatically on installation.

## Opt-outs

- Set `<EnableWerkAnalyzers>false</EnableWerkAnalyzers>` to detach
  `Werk.Analyzers` from a project while keeping SDK and compiler checks.
- Set `<IsBindingProject>true</IsBindingProject>` to disable analyzers and
  build-time code-style enforcement for native binding projects.
- Override individual `WERK*` rule severities via `.editorconfig`
  (`dotnet_diagnostic.WERKxxxx.severity`).
