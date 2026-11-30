using Metanui.Ui.Generators.Pipeline;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators;

/// <summary>
/// Emits the fluent node surface of every <c>[RenderNodes]</c> factory class: a no-argument node
/// factory per element factory and a node interface per element type. The surface exists for the C#
/// compiler only (everything is <c>[Ignore]</c>); <see cref="RenderGenerator" /> rewrites node chains in
/// <c>Render</c> into the builder form.
/// </summary>
/// <remarks>
/// Generators do not see each other's output within one compilation, so the surface is generated in
/// the platform assembly (<c>Metanui.Ui.Web</c>) and the render generator reads it as metadata in the
/// consuming project.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class NodeSurfaceGenerator : IIncrementalGenerator
{
    /// <summary>The tracking name of the per-class step, for incrementality tests.</summary>
    public const string SurfaceUnitsStep = "SurfaceUnits";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var units = context
            .SyntaxProvider.ForAttributeWithMetadataName(
                RuntimeNames.RenderNodesAttribute,
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntax, _) => SurfaceUnitReader.Read(syntax)
            )
            .WithTrackingName(SurfaceUnitsStep);

        context.RegisterSourceOutput(units, static (output, unit) => unit.Emit(output));
    }
}
