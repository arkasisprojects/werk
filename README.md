# Werk

Werk .NET solution.

## NuGet packaging

Projects default to `IsPackable=false`.
To publish a library package, set `<IsPackable>true</IsPackable>` and
`<Description>` in its `.csproj`.
`PackageId`, `Authors`, `MIT` license, SourceLink, Release `.snupkg` symbols,
and local project `README.md` (when present) apply automatically from
`Directory.Build.props` and `Directory.Build.targets`.

## Build configurations

Only `Debug` and `Release` are valid.
Any other configuration name fails the build.

- `-c Debug`: unoptimized, embedded PDB and sources, `DEBUG` symbol.
- `-c Release`: optimized, portable PDB next to the output, `RELEASE` symbol.
- `-c Release -p:InternalBuild=true`: optimized, embedded PDB and sources,
  `RELEASE` and `INTERNAL` symbols.

### Internal builds

Internal builds target internal testers and run the full `Release` pipeline
with embedded debug symbols and the `INTERNAL` compilation symbol.
Internal and production builds share `bin/Release`, so publish them to separate
output directories:

```shell
dotnet publish src/App/App.csproj -c Release -f net11.0-android -o artifacts/production/android
dotnet publish src/App/App.csproj -c Release -f net11.0-android -p:InternalBuild=true -o artifacts/internal/android
```

`InternalBuild` also works with `Debug` to test internal-only code paths.

## Analyzer opt-outs

Set either property in a project's `<PropertyGroup>` when needed:

- `<IsBindingProject>true</IsBindingProject>`: disables `Werk.Analyzers`, Roslyn
  analyzers, and build-time code-style enforcement for native binding projects.
- `<EnableWerkAnalyzers>false</EnableWerkAnalyzers>`: detaches `Werk.Analyzers`
  while keeping compiler and SDK checks enabled.

## Platform-specific source files

A lowercase, case-sensitive file suffix restricts a source file to matching
target frameworks while keeping excluded files visible in the IDE:

- `.core.cs`: target frameworks without a target platform (`net11.0`,
  `netstandard2.0`).
- `.windows.cs`, `.macos.cs`, `.maccatalyst.cs`, `.ios.cs`, `.android.cs`,
  `.tizen.cs`, `.browser.cs`: matching single platform.
- `.apple.cs`: iOS, Mac Catalyst, and macOS.
- `.desktop.cs`: Windows, macOS, and Mac Catalyst.
- `.mobile.cs`: Android and iOS.

Matching MSBuild properties (`IsCore`, `IsWindows`, `IsMacOS`, `IsMacCatalyst`,
`IsIOS`, `IsAndroid`, `IsTizen`, `IsBrowser`, `IsApple`, `IsDesktop`,
`IsMobile`) are available in `PropertyGroup` and `ItemGroup` conditions for
multi-targeted projects (`<TargetFrameworks>`), and in `ItemGroup` conditions
for single-targeted projects (`<TargetFramework>`).
