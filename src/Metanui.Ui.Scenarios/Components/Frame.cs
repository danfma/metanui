using static Metanui.Ui.Flow;

namespace Metanui.Ui.Scenarios.Components;

/// <summary>Wrapper-less component framing a child between two sibling labels.</summary>
internal sealed class Frame : Component
{
    private Widget _content = Empty();

    internal Frame Content(Widget content)
    {
        _content = content;

        return this;
    }

    protected override Widget Build() => Group(new Label("before"), _content, new Label("after"));
}
