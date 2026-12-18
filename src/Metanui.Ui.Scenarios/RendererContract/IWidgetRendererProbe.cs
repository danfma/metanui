namespace Metanui.Ui.Scenarios.RendererContract;

/// <summary>
/// Read-only probe allowing <see cref="RendererContractScenarios" /> to inspect native nodes
/// created by an <see cref="IWidgetRenderer" /> and trigger control events without platform UI APIs.
/// </summary>
public interface IWidgetRendererProbe
{
    object CreateParent();

    int ChildCount(object parent);

    object ChildAt(object parent, int index);

    bool IsAnchor(object node);

    string LabelText(object label);

    string ButtonText(object button);

    bool ButtonDisabled(object button);

    void TriggerClick(object button);

    string InputValue(object input);

    bool InputDisabled(object input);

    void TriggerInput(object input, string value);

    bool CheckboxChecked(object checkbox);

    void TriggerCheckbox(object checkbox, bool isChecked);

    bool IsVisible(object element);
}
