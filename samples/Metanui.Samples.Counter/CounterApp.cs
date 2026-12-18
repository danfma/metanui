using Metanui.Reactive;
using Metanui.Ui;
using Metanui.Ui.Web;
using Metanui.Ui.Web.Dom;

namespace Metanui.Samples.Counter;

/// <summary>Root counter sample app exercising builders, bindings, layout, and HTML escape hatches.</summary>
public static class CounterApp
{
    public static IDisposable Start(HTMLElement container) => WebApp.Mount(Build(), container);

    public static Widget Build()
    {
        var name = Reactivity.Signal("Solo");

        return new VStack(spacing: 16)
            .Padding(24)
            .Html(el => el.SetAttribute("data-testid", "app-root"))
            .Children(
                new Label("Metanui counters").FontSize(24).Bold(),
                new TextInput("Counter label")
                    .BindValue(name)
                    .HtmlInput(el => el.SetAttribute("autocomplete", "off")),
                new Counter().BindLabel(name),
                new Border()
                    .Padding(12)
                    .CornerRadius(8)
                    .BorderWidth(1)
                    .BorderColor("#ccc")
                    .Child(new CounterList()),
                new HtmlElement("details").Children(
                    new HtmlElement("summary").Text("Raw HTML escape hatch"),
                    new Label("Native details inside VStack")
                ),
                Html.Element<HTMLCanvasElement>("canvas", canvas =>
                {
                    canvas.Width = 200;
                    canvas.Height = 60;
                    canvas.SetAttribute("data-kind", "chart");
                })
            );
    }
}
