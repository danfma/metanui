using Metano.Annotations;

namespace Metanui.Ui;

/// <summary>
/// Marks a member that only a component's <c>Render</c> override may call: the Metanui generator
/// rewrites the call into <c>Build</c>, and its analyzer reports a call anywhere else (MUI0007).
/// Such a member throws <see cref="RenderOnlyException" /> if it runs, and carries <c>[Ignore]</c>, so
/// Metano neither emits it nor accepts a call to it from transpiled code (MS0013).
/// </summary>
[Ignore]
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class RenderOnlyAttribute : Attribute;
