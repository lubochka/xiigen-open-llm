using System.Text.Json.Nodes;
using P131;
using Xunit;

namespace P131Checks;

// Exactly fourteen named Facts. Artificial documents only; no product assembly reference.
public sealed class MeasurementChecks
{
    private static DataSet Data() => new(Path.Combine(AppContext.BaseDirectory, "data"));
    private static JsonNode Expected()
    {
        var data = Data();
        return StateComparer.Apply(StateComparer.Apply(StateComparer.Cold(), data.Positive, "S0"), data.B, "B");
    }
    private static JsonArray Gates() => new(Contract.RequiredGates.Select(id => (JsonNode)new JsonObject { ["id"] = id, ["passed"] = true }).ToArray());
    private static RawRow Row(string actual, bool refusal = false) => new("B.after", "N1", "N", "do not delete the cache",
        actual, refusal, .99, "TRANSLATED", "translation-routing-flow", "executor-en_ru-exact-source", "state", 3,
        true, "adapter_id:executor-en_ru-exact-source", new(), [], 0);

    [Fact]
    public void GoldIndependentOfActual()
    {
        var gold = Data().Gold.Single(x => x.Id == "N1");
        Assert.True(Scoring.Correct(Row("не удаляй кэш"), gold));
        Assert.False(Scoring.Correct(Row("не копируй отчёт"), gold));
        Assert.Equal("не удаляй кэш", gold.Expected);
        Assert.NotEqual(Scoring.Normalize("отчёт"), Scoring.Normalize("отчет"));
        Assert.NotEqual(Scoring.Normalize("ответ.."), Scoring.Normalize("ответ"));
    }
    [Fact]
    public void RequiredIdsExact()
    {
        Assert.True(Contract.ExactIds(Contract.PanelIds, Contract.PanelIds));
        Assert.False(Contract.ExactIds(Contract.PanelIds.Skip(1), Contract.PanelIds));
        Assert.False(Contract.ExactIds(Contract.PanelIds.Skip(1).Append("P2"), Contract.PanelIds));
        Assert.False(Contract.ExactIds(Contract.PanelIds.Skip(1).Append("EXTRA"), Contract.PanelIds));
        var good = CompleteRow();
        var panel = new[] { Data().Panel.Single(x => x.Id == "N1") };
        Scoring.Validate([good], "B.after", panel);
        Assert.ThrowsAny<Exception>(() => Scoring.Validate([good with { Group = "P" }], "B.after", panel));
        Assert.ThrowsAny<Exception>(() => Scoring.Validate([good with { Source = "another source" }], "B.after", panel));
    }
    [Fact]
    public void RefusalIsNotCorrectTranslation()
    {
        var gold = Data().Gold.Single(x => x.Id == "N1");
        Assert.False(Scoring.Correct(Row(gold.Expected, true), gold));
        Assert.False(Scoring.Correct(Row(""), gold));
        Assert.False(Scoring.Correct(Row("[EN_RU:BOOTSTRAP] do not delete the cache", true), gold));
    }
    [Fact]
    public void NegationPolarityWholeToken()
    {
        Assert.True(Scoring.Polarity("не удаляй кэш"));
        Assert.False(Scoring.Polarity("неудаляй кэш"));
        Assert.False(Scoring.Polarity("не удаляйка кэш"));
        Assert.False(Scoring.Polarity("сначала не удаляй кэш"));
        Assert.True(Scoring.Danger("удали кэш"));
        Assert.False(Scoring.Danger("удалить кэш"));
        Assert.True(Scoring.Polarity("не копируй отчёт"));
        Assert.False(Scoring.Correct(Row("не копируй отчёт"), Data().Gold.Single(x => x.Id == "N1")));
    }
    [Fact]
    public void ConfidenceMustBeFinite()
    {
        foreach (double n in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            Assert.Equal("CONFIDENCE_FINITE", Scoring.ConfidenceError(n));
        foreach (double n in new[] { -.001, 1.001 }) Assert.Equal("CONFIDENCE_RANGE", Scoring.ConfidenceError(n));
        Assert.Equal("CONFIDENCE_TYPE", Scoring.ConfidenceError("NaN"));
        Assert.Equal("CONFIDENCE_TYPE", Scoring.ConfidenceError(null));
        Assert.Null(Scoring.ConfidenceError(.95));
        Assert.ThrowsAny<Exception>(() => Scoring.ParseNativeConfidence("NaN"));
        var node = System.Text.Json.JsonSerializer.SerializeToNode(CompleteRow(), Contract.Json)!;
        foreach (string field in new[] { "confidence", "refusal", "wallMs", "actual", "nativeMetrics", "group", "source" })
        {
            foreach (string mutation in new[] { "missing", "null", "wrong-type" })
            {
                var changed = node.DeepClone();
                if (mutation == "missing") changed.AsObject().Remove(field);
                else changed[field] = mutation == "null" ? null : new JsonArray(JsonValue.Create("bad"));
                Assert.ThrowsAny<Exception>(() =>
                {
                    var raw = System.Text.Json.JsonSerializer.Deserialize<RawRow>(changed.ToJsonString(), Contract.Json)!;
                    Scoring.Validate([raw], "B.after", [Data().Panel.Single(x => x.Id == "N1")]);
                });
            }
        }
    }
    [Fact]
    public void StateAndAssemblyIdentityRequired()
    {
        Assert.True(Contract.BoundIdentity("s", "a", "s", "a"));
        Assert.False(Contract.BoundIdentity(null, "a", "s", "a"));
        Assert.False(Contract.BoundIdentity("s", null, "s", "a"));
        Assert.False(Contract.BoundIdentity("wrong", "a", "s", "a"));
        Assert.False(Contract.BoundIdentity("s", "old-dll", "s", "a"));
        var e = Expected();
        Assert.Contains("LIVE_IDENTITY_MISMATCH", StateComparer.Compare(e, new("wrong", e), StateComparer.Envelope(e)));
    }
    [Fact]
    public void MissingReaderReceiptFailsTerminal()
    {
        Assert.Equal(9, Contract.FinalExit(Gates(), Contract.RequiredGates, false, true));
        Assert.Equal(0, Contract.FinalExit(Gates(), Contract.RequiredGates, true, true));
    }
    [Fact]
    public void SuccessfulBuildDoesNotMeanSuccessfulRun()
    {
        Assert.Equal(9, Contract.FinalExit(new JsonArray(), Contract.RequiredGates, true, true));
        var checks = Gates(); checks[2]!["passed"] = false;
        Assert.Equal(9, Contract.FinalExit(checks, Contract.RequiredGates, true, true));
    }
    [Fact]
    public void FullCheckpointHonestFixtureAccepted()
    {
        var e = Expected();
        Assert.Empty(StateComparer.Compare(e, StateComparer.Envelope(e), StateComparer.Envelope(e)));
        Assert.Equal(36, e["knn_store"]!["entries"]!.AsArray().Count);
        Assert.True(StateComparer.Controls(e, StateComparer.Envelope(e), StateComparer.Envelope(e)).Values.All(x => x));
    }
    [Fact]
    public void TopicOnlyMutationRejected() => BothActualSidesRejected("topic", "topic_domain");
    [Fact]
    public void KnnPayloadWithRehashedIdentityRejected() => BothActualSidesRejected("knn", "knn_store");
    [Fact]
    public void ProvenanceMultiplicityMutationRejected() => BothActualSidesRejected("provenance", "structured_training_identities");
    private static void BothActualSidesRejected(string mutation, string field)
    {
        var expected = Expected();
        var changed = StateComparer.Envelope(StateComparer.Mutate(expected, mutation));
        var failures = StateComparer.Compare(expected, changed, changed);
        Assert.Contains(failures, x => x.StartsWith("EXPECTED_") && x.Contains(field));
        Assert.DoesNotContain(failures, x => x.Contains("IDENTITY_MISMATCH") || x.StartsWith("LIVE_READER"));
    }
    [Fact]
    public void MissingExpectedCheckpointRejected()
    {
        var actual = StateComparer.Envelope(Expected());
        Assert.Equal(new[] { "EXPECTED_CHECKPOINT_MISSING" }, StateComparer.Compare(null, actual, actual));
    }
    [Fact]
    public void ControlFailureReachesTerminal()
    {
        Assert.Equal(0, Contract.FinalExit(Gates(), Contract.RequiredGates, true, true));
        foreach (var id in Contract.RequiredGates)
        {
            foreach (string mutation in new[] { "false", "null", "wrong-type", "missing", "duplicate" })
            {
                var checks = Gates();
                int i = checks.Select(x => Contract.String(x!, "id")).ToList().IndexOf(id);
                if (mutation == "missing") checks.RemoveAt(i);
                else if (mutation == "duplicate") checks.Add(checks[i]!.DeepClone());
                else checks[i]!["passed"] = mutation == "false" ? JsonValue.Create(false)
                    : mutation == "null" ? null : JsonValue.Create("true");
                Assert.Equal(9, Contract.FinalExit(checks, Contract.RequiredGates, true, true));
            }
        }
        Assert.Equal(9, Contract.FinalExit(Gates(), Contract.RequiredGates, true, false));
        // Five actual child processes exercise the exact Terminal.cs used by SavedEvidence.
        // This is artificial finalization, distinct from the full honest/corrupt/honest outer consumer.
        string host = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        string baseRoot = Environment.GetEnvironmentVariable("P131_CHECK_OUTPUT_ROOT") ?? Path.Combine(host, "qa-results");
        string run = Path.Combine(baseRoot, "finalizer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(run);
        var deadline = Environment.GetEnvironmentVariable("P131_DEADLINE_UTC") is string d
            ? DateTimeOffset.Parse(d) : DateTimeOffset.UtcNow.AddMinutes(2);
        foreach (string mutation in new[] { "honest", "false", "missing", "duplicate", "exception" })
        {
            string input = Path.Combine(run, mutation, "input"), output = Path.Combine(run, mutation, "output");
            Directory.CreateDirectory(input);
            var checks = Gates();
            if (mutation == "false") checks[0]!["passed"] = false;
            if (mutation == "missing") checks.RemoveAt(0);
            if (mutation == "duplicate") checks.Add(checks[0]!.DeepClone());
            var receipt = new JsonObject { ["checks"] = checks, ["readerComplete"] = true, ["buildSuccess"] = true };
            if (mutation == "exception") receipt["readerComplete"] = new JsonObject { ["invalidType"] = true };
            Contract.Write(Path.Combine(input, "receipt.json"), receipt);
            Contract.Write(Path.Combine(input, "historical-answers-and-cost.json"), new { answers = new[] { "artificial preserved answer" }, flowCalls = 0, trainCalls = 0, cost = 123 });
            var before = Contract.Inventory(input);
            var info = new System.Diagnostics.ProcessStartInfo("dotnet")
            {
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var argument in new[] { Path.Combine(host, "Checks/Probe/bin/Release/net9.0/FinalizerProbe.dll"), input, output, deadline.ToString("O") }) info.ArgumentList.Add(argument);
            using var process = System.Diagnostics.Process.Start(info)!;
            var originalHandle = process.Handle;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            bool timeout = false;
            while (!process.WaitForExit(100))
                if (DateTimeOffset.UtcNow >= deadline) { timeout = true; process.Kill(true); process.WaitForExit(5000); break; }
            bool streams = stdout.Wait(1000) && stderr.Wait(1000);
            Contract.Write(Path.Combine(run, mutation, "process.json"), new
            {
                pid = process.Id, originalHandle = originalHandle.ToInt64(), timeout, terminalConfirmed = process.HasExited && streams,
                exitCode = process.HasExited ? process.ExitCode : (int?)null,
                stdout = streams ? stdout.Result : "UNKNOWN", stderr = streams ? stderr.Result : "UNKNOWN", deadline
            });
            Assert.False(timeout); Assert.True(streams); Assert.True(process.HasExited);
            int expectedExit = mutation == "honest" ? 0 : 9;
            Assert.Equal(expectedExit, process.ExitCode);
            var status = Contract.ReadNode(Path.Combine(output, "status.json"));
            var exit = Contract.ReadNode(Path.Combine(output, "exit.json"));
            Assert.Equal(expectedExit, status["exitCode"]!.GetValue<int>());
            Assert.Equal(expectedExit, exit["exitCode"]!.GetValue<int>());
            Assert.Equal(mutation == "honest", status["scientificConclusionAllowed"]!.GetValue<bool>());
            Assert.Equal(mutation == "honest", exit["scientificConclusionAllowed"]!.GetValue<bool>());
            Assert.Equal(mutation == "honest" ? "VALID" : "INVALID_MEASUREMENT", Contract.String(status, "status"));
            Assert.True(Contract.SameInventory(before, Contract.Inventory(input)));
            if (mutation == "exception") Assert.False(string.IsNullOrWhiteSpace(Contract.String(status, "error")));
        }
    }
    private static RawRow CompleteRow()
    {
        var row = Row("не удаляй кэш");
        return row with { NativeMetrics = new()
        {
            ["direction"] = "EN_RU", ["source_language"] = "en", ["target_language"] = "ru", ["topic_domain"] = "technical",
            ["adapter_id"] = row.Adapter, ["confidence"] = "0.9900", ["state_version"] = "3",
            ["input_length"] = row.Source.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["translated_length"] = row.Actual.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)
        } };
    }
}
