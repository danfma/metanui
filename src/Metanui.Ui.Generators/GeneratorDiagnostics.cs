using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators;

/// <summary>What the generator reports instead of emitting code that would run wrong.</summary>
internal static class GeneratorDiagnostics
{
    public static readonly DiagnosticDescriptor UnsupportedStatement = new(
        "MUI0001",
        "Statement not supported in Render",
        "A '{0}' that builds nodes is not supported in Render; use foreach or if",
        "Metanui.Render",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor UnnamedComponentArgument = new(
        "MUI0002",
        "Component argument must name a property",
        "Every argument of a call to '{0}' must be named after one of its settable properties",
        "Metanui.Render",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor NotPartial = new(
        "MUI0003",
        "Component with Render must be partial",
        "'{0}' overrides Render, so it must be partial for the generator to add Build",
        "Metanui.Render",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );
}
