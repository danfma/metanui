using System.Collections.Immutable;
using Metanui.Ui.Generators.Reading;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Metanui.Ui.Generators.Analysis;

/// <summary>
/// MUI0007: a <c>[RenderOnly]</c> member (a text shortcut, <c>KeyedBy</c>, a generated component
/// stub) called or converted to a delegate anywhere but a component's <c>Render</c> override, where it
/// would throw at run time.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RenderOnlyCallAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [GeneratorDiagnostics.RenderOnlyCall];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(RegisterWhenRuntimeIsReferenced);
    }

    private static void RegisterWhenRuntimeIsReferenced(CompilationStartAnalysisContext start)
    {
        if (start.Compilation.GetTypeByMetadataName(RuntimeNames.RenderOnlyAttribute) is null)
        {
            return;
        }

        start.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        start.RegisterOperationAction(AnalyzeMethodReference, OperationKind.MethodReference);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context) =>
        ReportOutsideRender(context, ((IInvocationOperation)context.Operation).TargetMethod);

    private static void AnalyzeMethodReference(OperationAnalysisContext context) =>
        ReportOutsideRender(context, ((IMethodReferenceOperation)context.Operation).Method);

    private static void ReportOutsideRender(OperationAnalysisContext context, IMethodSymbol method)
    {
        var needsReport =
            MetanuiSymbols.IsRenderOnly(method.OriginalDefinition)
            && !IsInRender(context.ContainingSymbol);

        if (!needsReport)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(
                GeneratorDiagnostics.RenderOnlyCall,
                context.Operation.Syntax.GetLocation(),
                method.Name
            )
        );
    }

    private static bool IsInRender(ISymbol container) =>
        container is IMethodSymbol method && MetanuiSymbols.IsRenderOverride(method);
}
