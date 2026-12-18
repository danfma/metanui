namespace Metanui.Ui.Scenarios;

/// <summary>Messages of the reactive and UI exceptions that cross-platform scenarios assert on.</summary>
public static class ExpectedUiMessages
{
    public const string SignalWriteInComputation =
        "Writing to a signal inside a computation is not allowed; move the write outside.";
}
