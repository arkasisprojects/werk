using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Werk.Analyzers.Common;

internal readonly partial struct TriggerContext(Compilation compilation, AnalyzerOptions options)
{
    private const string OutputTypeProperty = "build_property.OutputType";
    private const string AndroidApplicationProperty = "build_property.AndroidApplication";
    private const string IsAppExtensionProperty = "build_property.IsAppExtension";
    private const string ExeOutputType = "Exe";
    private const string WinExeOutputType = "WinExe";
    private const string AppContainerExeOutputType = "AppContainerExe";

    public bool IsExecutable =>
        HasTrueBuildProperty(AndroidApplicationProperty)
        || HasTrueBuildProperty(IsAppExtensionProperty)
        || (
            options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(
                OutputTypeProperty,
                out string? value
            ) && !string.IsNullOrWhiteSpace(value)
                ? string.Equals(value, ExeOutputType, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(value, WinExeOutputType, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(
                        value,
                        AppContainerExeOutputType,
                        StringComparison.OrdinalIgnoreCase
                    )
                : compilation.Options.OutputKind
                    is OutputKind.ConsoleApplication
                        or OutputKind.WindowsApplication
        );

    public bool HasCSharp14OrGreater =>
        compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp14 };

    public bool HasType(string fullyQualifiedMetadataName)
    {
        return compilation.GetTypeByMetadataName(fullyQualifiedMetadataName) is not null;
    }

    private bool HasTrueBuildProperty(string propertyName)
    {
        return options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(
                propertyName,
                out string? value
            ) && string.Equals(value, bool.TrueString, StringComparison.OrdinalIgnoreCase);
    }
}
