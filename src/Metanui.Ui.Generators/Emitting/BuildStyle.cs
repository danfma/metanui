namespace Metanui.Ui.Generators.Emitting;

/// <summary>The shape of the emitted <c>Build</c> (MSBuild property <c>MetanuiBuildStyle</c>).</summary>
internal enum BuildStyle
{
    /// <summary>Builder lambdas per element, as hand-written code does.</summary>
    Builder,

    /// <summary>Detached elements filled and appended, with no closure per static element.</summary>
    Flat,
}
