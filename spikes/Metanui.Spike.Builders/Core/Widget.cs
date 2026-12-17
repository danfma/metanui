namespace Metanui.Spike.Builders.Core;

/// <summary>
/// A deferred UI node builder: constructs its native node(s) once when mounted into a
/// <see cref="MountContext" />, wiring reactive bindings directly to platform properties.
/// </summary>
public abstract class Widget
{
    public abstract void Mount(MountContext context);
}
