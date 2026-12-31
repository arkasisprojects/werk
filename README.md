# Werk

Werk .NET solution.

## Repository layout

- `src/` contains production projects and `src/Werk.Analyzers/`.
- `tests/` contains test projects.
- `docs/` contains design documents, decision records, and runbooks.
- `resources/` contains non-code assets shared across projects.

## Toolchain and package management

- **Automatic roll-forward**: `global.json` sets `.NET 11.0.100` as the minimum
  SDK floor with `rollForward: "latestMajor"` (`allowPrerelease: false`),
  `Directory.Build.props` sets `LangVersion=preview`,
  `AnalysisLevel=latest-recommended`, and `RollForward=LatestMajor` for
  framework-dependent binaries, and `.config/dotnet-tools.json` enables
  roll-forward for local CLI tools (`dotnet-CycloneDX`).
- **Central Package Management**: Pin all NuGet package versions in
  `Directory.Packages.props` (`ManagePackageVersionsCentrally` and
  `CentralPackageTransitivePinningEnabled` are enabled with `NuGetAuditMode=all`
  and `nuget.org` package source mapping). Omit `Version` attributes on
  `<PackageReference>` items in `.csproj` files.
- **Testing**: `global.json` and `Directory.Build.props` configure
  `Microsoft.Testing.Platform` as the test runner. `xunit.v3` test projects
  under `tests/` declare `<OutputType>Exe</OutputType>`.

## Build configurations

Only `Debug` and `Release` are valid.
Any other configuration name fails the build.

- `-c Debug`: unoptimized, embedded PDB and sources, `DEBUG` symbol.
- `-c Release`: optimized, portable PDB next to the output, `RELEASE` symbol.
- `-c Release -p:InternalBuild=true`: optimized, embedded PDB and sources,
  `RELEASE` and `INTERNAL` symbols.

### Internal builds

Internal builds target internal testers and run the complete `Release` pipeline
(trimming, AOT compilation, ReadyToRun, and store packaging) with embedded
debug symbols and the `INTERNAL` compilation symbol:

```csharp
#if INTERNAL
services.AddSingleton<IStorageProtector, PlainTextStorageProtector>();
#else
services.AddSingleton<IStorageProtector, EncryptedStorageProtector>();
#endif
```

Internal and production builds share the `bin/Release` output folder.
Publish them to separate directories:

```shell
dotnet publish src/App/App.csproj -c Release -f net11.0-android \
  -o artifacts/production/android
dotnet publish src/App/App.csproj -c Release -f net11.0-android \
  -p:InternalBuild=true -o artifacts/internal/android
```

`InternalBuild` also works with `Debug` to debug internal-only code paths.
Values other than `true` and `false` fail the build.

## Code analysis

All compiler, MSBuild, `.NET` SDK, and code-style diagnostics run during build
as errors (`TreatWarningsAsErrors=true`, `MSBuildTreatWarningsAsErrors=true`).
`src/Werk.Analyzers/` attaches automatically to every project via
`src/Werk.Analyzers/Werk.Analyzers.targets`:

- **Universal rules** (`Rules/Style/` and `Rules/Safety/`): enforce canonical
  member ordering, `partial` type declarations, `sealed` concrete leaf classes
  and records, `Outer.Nested.cs` files for nested types, C# 14 `extension(...)`
  blocks (when targeting C# 14+), and forbid `internal` accessibility, the
  null-forgiving operator (`!`), `#pragma warning`, and unjustified or
  ineffective `[SuppressMessage]` attributes (compiler `CS*` and trim/AOT
  `IL2*`/`IL3*` IDs, which `[SuppressMessage]` cannot suppress).
- **Capability-activated rules**:
  - `Rules/DotNet/`: forbids `DateTime.Now`/`UtcNow`/`Today` and
    `DateTimeOffset.Now`/`UtcNow` in favor of `System.TimeProvider` on `net8.0+`
    projects; and forbids `[LoggerMessage]` when
    `Microsoft.Extensions.Logging` is referenced.
  - `Rules/Aot/`: forbids `[UnconditionalSuppressMessage]`, which silences trim
    and Native AOT warnings at publish, when
    `<IsAotCompatible>true</IsAotCompatible>` or
    `<PublishAot>true</PublishAot>` is set in the project file.
  - `Rules/Maui/`: forbids `.xaml` UI definitions and reflection or
    expression-tree data bindings when `<UseMaui>true</UseMaui>` is set.

### Suppressing diagnostics

Fix the code first. When a suppression is unavoidable, use the mechanism that
matches the diagnostic source:

- **Analyzer diagnostics** (`CA*`, `IDE*`, `WERK*`): apply
  `[SuppressMessage("Category", "Id", Justification = "...")]` to the narrowest
  symbol.
- **Compiler diagnostics** (`CS*` and `[Experimental]` IDs): `[SuppressMessage]`
  has no effect. Fix the code or add a project-wide exception.
- **Trim and Native AOT diagnostics** (`IL2*`, `IL3*`): fix the code.
  `[SuppressMessage]` is removed before publish, and
  `[UnconditionalSuppressMessage]` is forbidden in AOT-compatible projects.
- **Project-wide exceptions**: set `dotnet_diagnostic.<ID>.severity = none` in
  `.editorconfig` for analyzer policy decisions, or add the ID to `<NoWarn>` in
  the project file for compiler diagnostics. Precede each entry with a comment
  that explains why.

### Analyzer opt-outs

Set either property in a project's `<PropertyGroup>` when needed:

```xml
<PropertyGroup Label="Project Settings">
  <IsBindingProject>true</IsBindingProject>
</PropertyGroup>
```

- `<IsBindingProject>true</IsBindingProject>`: disables `Werk.Analyzers`,
  Roslyn analyzers, and build-time code-style enforcement for native binding
  projects.
- `<EnableWerkAnalyzers>false</EnableWerkAnalyzers>`: detaches
  `Werk.Analyzers` (for example, on legacy or third-party wrapper projects)
  while keeping compiler and SDK checks enabled.

## Platform-specific source files

A file suffix restricts a source file to matching platforms.
Excluded files stay visible in the IDE but are not compiled.
Suffixes are lowercase and case-sensitive on macOS and Linux.

- `.core.cs`: target frameworks without a target platform, such as `net11.0` or
  `netstandard2.0`.
- `.windows.cs`: `-windows` target frameworks.
- `.macos.cs`: `-macos` target frameworks.
- `.maccatalyst.cs`: `-maccatalyst` target frameworks.
- `.ios.cs`: `-ios` target frameworks.
- `.android.cs`: `-android` target frameworks.
- `.tizen.cs`: `-tizen` target frameworks.
- `.browser.cs`: `-browser` target frameworks.
- `.apple.cs`: iOS, Mac Catalyst, and macOS.
- `.desktop.cs`: Windows, macOS, and Mac Catalyst.
- `.mobile.cs`: Android and iOS.

The matching MSBuild properties are available to `PropertyGroup` and `ItemGroup`
conditions in multi-targeted project files (`<TargetFrameworks>`), and to
`ItemGroup` conditions in single-targeted project files (`<TargetFramework>`):
`IsCore`, `IsWindows`, `IsMacOS`, `IsMacCatalyst`, `IsIOS`, `IsAndroid`,
`IsTizen`, `IsBrowser`, `IsApple`, `IsDesktop`, and `IsMobile`.

```xml
<PropertyGroup Label="Windows Settings" Condition="'$(IsWindows)' == 'true'">
  <WindowsPackageType>None</WindowsPackageType>
</PropertyGroup>

<ItemGroup Label="Android Resources" Condition="'$(IsAndroid)' == 'true'">
  <AndroidResource Include="Platforms/Android/Extra/**" />
</ItemGroup>
```
