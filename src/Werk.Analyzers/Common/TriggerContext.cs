using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Werk.Analyzers.Common;

public readonly partial struct TriggerContext(Compilation compilation, AnalyzerOptions options)
{
    private const string IsNet8OrGreaterProperty = "build_property.IsNet8OrGreater";
    private const string IsAotCompatibleProperty = "build_property.IsAotCompatible";
    private const string PublishAotProperty = "build_property.PublishAot";
    private const string UseMauiProperty = "build_property.UseMaui";

    public bool IsNet8OrGreater => HasTrueBuildProperty(IsNet8OrGreaterProperty);

    public bool IsAotCompatible =>
        HasTrueBuildProperty(IsAotCompatibleProperty) || HasTrueBuildProperty(PublishAotProperty);

    public bool UseMaui => HasTrueBuildProperty(UseMauiProperty);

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
