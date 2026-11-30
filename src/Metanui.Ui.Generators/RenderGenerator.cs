using Metanui.Ui.Generators.Pipeline;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators;

/// <summary>
/// Emits <c>Build</c> for every <c>partial</c> component that overrides <c>Render</c>, plus the
/// stubs its <c>Render</c> needs to compile (one per component it calls as a function).
/// </summary>
/// <remarks>
/// One pipeline value per component declaration, compared by value: an edit that leaves a
/// component's generated source and diagnostics equal emits nothing.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class RenderGenerator : IIncrementalGenerator
{
    /// <summary>The tracking name of the per-component step, for incrementality tests.</summary>
    public const string RenderUnitsStep = "RenderUnits";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var units = context
            .SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => RenderUnitReader.MayRender(node),
                static (syntax, cancellation) =>
                    RenderUnitReader.Read(
                        (ClassDeclarationSyntax)syntax.Node,
                        syntax.SemanticModel,
                        cancellation
                    )
            )
            .Where(static unit => unit is not null)
            .WithTrackingName(RenderUnitsStep);

        context.RegisterSourceOutput(units, static (output, unit) => unit!.Emit(output));
    }
}
