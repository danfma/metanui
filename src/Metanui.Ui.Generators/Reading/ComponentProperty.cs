using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Metanui.Ui.Generators.Reading;

/// <summary>A settable component property and how a call names and types it.</summary>
internal sealed class ComponentProperty(string name, bool isProp, string parameterType)
{
    private static readonly SymbolDisplayFormat TypeFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
                | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
        );

    public string Name { get; } = name;

    /// <summary>The camel-case parameter name of the call: <c>Label</c> is <c>label</c>.</summary>
    public string Parameter { get; } = char.ToLowerInvariant(name[0]) + name.Substring(1);

    /// <summary>
    /// <see cref="Parameter" /> as a C# identifier: a keyword gets an <c>@</c> (<c>Checked</c> is
    /// <c>@checked</c>).
    /// </summary>
    public string ParameterIdentifier =>
        SyntaxFacts.GetKeywordKind(Parameter) == SyntaxKind.None
        && SyntaxFacts.GetContextualKeywordKind(Parameter) == SyntaxKind.None
            ? Parameter
            : "@" + Parameter;

    /// <summary>The property is a <c>Prop&lt;T&gt;</c>, so a dynamic value becomes <c>Live(...)</c>.</summary>
    public bool IsProp { get; } = isProp;

    /// <summary>The stub parameter type: <c>T</c> for a <c>Prop&lt;T&gt;</c>, the property type otherwise.</summary>
    public string ParameterType { get; } = parameterType;

    public static ComponentProperty From(IPropertySymbol property)
    {
        var valueType = MetanuiSymbols.PropValueType(property.Type);
        var isProp = valueType is not null;

        return new ComponentProperty(
            property.Name,
            isProp,
            (valueType ?? property.Type).ToDisplayString(TypeFormat)
        );
    }
}
