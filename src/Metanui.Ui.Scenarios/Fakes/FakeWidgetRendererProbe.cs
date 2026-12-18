using Metanui.Ui.Scenarios.RendererContract;

namespace Metanui.Ui.Scenarios.Fakes;

/// <summary>Probe exposing <see cref="FakeElement" /> and <see cref="FakeAnchor" /> to contract scenarios.</summary>
public sealed class FakeWidgetRendererProbe : IWidgetRendererProbe
{
    public object CreateParent() => new FakeElement("div");

    public int ChildCount(object parent) => ((FakeElement)parent).ChildCount;

    public object ChildAt(object parent, int index) => ((FakeElement)parent).ChildAt(index);

    public bool IsAnchor(object node) => node is FakeAnchor;

    public string LabelText(object label) => ((FakeElement)label).Text;

    public string ButtonText(object button) => ((FakeElement)button).Text;

    public bool ButtonDisabled(object button) => ((FakeElement)button).Disabled;

    public void TriggerClick(object button) => ((FakeElement)button).Click();

    public string InputValue(object input) => ((FakeElement)input).Value;

    public bool InputDisabled(object input) => ((FakeElement)input).Disabled;

    public void TriggerInput(object input, string value) => ((FakeElement)input).Type(value);

    public bool CheckboxChecked(object checkbox) => ((FakeElement)checkbox).Checked;

    public void TriggerCheckbox(object checkbox, bool isChecked) =>
        ((FakeElement)checkbox).Toggle(isChecked);

    public bool IsVisible(object element) => ((FakeElement)element).Visible;
}
