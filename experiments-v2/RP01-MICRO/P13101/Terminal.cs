using System.Text.Json.Nodes;

namespace P131;

// One terminal writer used by the real saved verifier and the artificial subprocess checks.
public static class Terminal
{
    public static int Complete(string output, JsonArray checks, bool readerComplete, bool buildSuccess,
        string? error, string report, object validation)
    {
        int exit = error is null ? Contract.FinalExit(checks, Contract.RequiredGates, readerComplete, buildSuccess) : 9;
        string status = exit == 0 ? "VALID" : "INVALID_MEASUREMENT";
        bool scientificConclusionAllowed = exit == 0;
        Contract.Write(Path.Combine(output, "validation.json"), validation);
        Contract.WriteText(Path.Combine(output, "report.md"), $"Целостность: {status}. Научный вывод допустим: {scientificConclusionAllowed}.\n\n" + report
            + (error is null ? "" : "\n\nОшибка: " + error));
        Contract.Write(Path.Combine(output, "status.json"), new { status, exitCode = exit, scientificConclusionAllowed, error });
        Contract.Write(Path.Combine(output, "exit.json"), new { exitCode = exit, status, scientificConclusionAllowed });
        return exit;
    }

    public static int FromArtificialReceipt(string input, string output)
    {
        Contract.Separate(input, output);
        Contract.Require(!Directory.Exists(output), "PROBE_OUTPUT_EXISTS");
        Directory.CreateDirectory(output);
        var before = Contract.Inventory(input);
        var checks = new JsonArray();
        bool reader = false, build = false;
        string? error = null;
        try
        {
            var receipt = Contract.ReadNode(Path.Combine(input, "receipt.json"));
            checks = receipt["checks"]!.AsArray();
            reader = receipt["readerComplete"]!.GetValue<bool>();
            build = receipt["buildSuccess"]!.GetValue<bool>();
        }
        catch (Exception e) { error = e.ToString(); }
        if (!Contract.SameInventory(before, Contract.Inventory(input))) error ??= "INPUT_CHANGED";
        int code = error is null ? Contract.FinalExit(checks, Contract.RequiredGates, reader, build) : 9;
        return Complete(output, checks, reader, build, error, "Искусственная проверка финализатора; 0 Train/Flow/Load.",
            new { exitCode = code, checks, inputUnchanged = Contract.SameInventory(before, Contract.Inventory(input)), error });
    }
}
