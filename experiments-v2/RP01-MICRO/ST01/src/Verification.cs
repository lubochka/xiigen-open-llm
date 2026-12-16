using System.Text.Json;
using System.Text.Json.Nodes;

namespace ScopedExpressionExperiment;

// Evaluation-only code. It cannot construct or mutate a predictor and has no Train/Predict callback.
internal static class Verification
{
    internal static Finding[] Scope(MaterialEvidence actual, string fixtureId, string variant, short fileId)
    {
        var errors = new List<Finding>();
        void Require(bool ok, string reason, string field, object expected, object observed)
        {
            if (!ok) errors.Add(new("SCOPE", reason, field, expected.ToString() ?? "null", observed.ToString() ?? "null"));
        }
        var f = Contract.Get(fixtureId);
        Require(actual.FixtureId == fixtureId && actual.Variant == variant && actual.FileId == fileId,
            "MATERIAL_ID_MISMATCH", "identity", $"{fixtureId}/{variant}/{fileId}", $"{actual.FixtureId}/{actual.Variant}/{actual.FileId}");
        Require(actual.SourceText == f.Source && actual.SourceSha256 == Contract.Hash(f.Source),
            "SOURCE_MISMATCH", "source", Contract.Hash(f.Source), actual.SourceSha256);
        Require(actual.ProjectionVersion == "outer-body-syntax/v1", "PROJECTION_VERSION", "projection", "outer-body-syntax/v1", actual.ProjectionVersion);
        var expectedKeys = Enumerable.Range(0, f.Methods.Length).Select(i => $"{fileId}:{i}").ToArray();
        Require(Contract.SetEqual(actual.TargetKeys, expectedKeys), "TARGET_KEYSET", "TargetKeys", string.Join(';', expectedKeys), string.Join(';', actual.TargetKeys));
        Require(actual.Methods.Length == f.Methods.Length, "METHOD_COUNT", "Methods", f.Methods.Length, actual.Methods.Length);
        if (actual.Methods.Length != f.Methods.Length) return errors.ToArray();
        for (var i = 0; i < f.Methods.Length; i++)
        {
            var spec = f.Methods[i];
            var m = actual.Methods[i];
            var prefix = $"{fixtureId}/{fileId}/{i}";
            var span = f.Source.IndexOf(spec.Fragment, StringComparison.Ordinal);
            var payloadStart = f.Source.IndexOf(spec.Payload, span, StringComparison.Ordinal);
            Require(m.Packed.FileId == fileId && m.Packed.IndexInFile == i, "METHOD_ID_MISMATCH", prefix, $"{fileId}:{i}", $"{m.Packed.FileId}:{m.Packed.IndexInFile}");
            Require(m.Owner == f.Owner && m.Symbol == $"{f.Owner}.{spec.Name}", "OWNER_SYMBOL_MISMATCH", prefix, $"{f.Owner}.{spec.Name}", $"{m.Owner}/{m.Symbol}");
            Require(m.SpanStart == span && m.SpanLength == spec.Fragment.Length, "METHOD_SPAN_MISMATCH", prefix, $"{span}:{spec.Fragment.Length}", $"{m.SpanStart}:{m.SpanLength}");
            Require(m.BodyKind == spec.BodyKind && m.Payload == spec.Payload && m.PayloadStart == payloadStart && m.PayloadLength == spec.Payload.Length,
                "PAYLOAD_MISMATCH", prefix, $"{spec.BodyKind}/{payloadStart}/{spec.Payload}", $"{m.BodyKind}/{m.PayloadStart}/{m.Payload}");
            Require(Contract.SetEqual(m.Packed.KindBag, spec.Ordinary), "ORDINARY_KIND_MISMATCH", prefix, string.Join(',', spec.Ordinary), string.Join(',', m.Packed.KindBag));
            var expected = variant == "B" ? spec.ScopeB : spec.ScopeA;
            Require(Contract.SetEqual(m.TargetBag, expected), "TARGET_KIND_MISMATCH", prefix + "/TargetBag", string.Join(',', expected), string.Join(',', m.TargetBag));
            var excluded = fixtureId switch
            {
                "S1" => new[] { "async()=>await R()" },
                "S2" => new[] { "int Local(){try{return 1;}catch{return 0;}}" },
                _ => Array.Empty<string>()
            };
            Require(Contract.SetEqual(m.ExcludedCallableFragments, excluded), "CALLABLE_BOUNDARY_MISMATCH", prefix, string.Join(';', excluded), string.Join(';', m.ExcludedCallableFragments));
            var rootKind = spec.BodyKind == "block" ? "Block" : fixtureId switch
            {
                "T1" => "AwaitExpression", "T3" => "InvocationExpression", "S1" => "ParenthesizedLambdaExpression", _ => "UNKNOWN"
            };
            Require(m.RootKind == rootKind, "ROOT_KIND_MISMATCH", prefix, rootKind, m.RootKind);
        }
        return errors.ToArray();
    }

    internal static bool PackedEqual(PackedEvidence x, PackedEvidence y) => x.PackedString == y.PackedString
        && x.FileId == y.FileId && x.IndexInFile == y.IndexInFile && Contract.SetEqual(x.KindBag, y.KindBag);
    internal static bool FidelityEqual(MaterialEvidence native, MaterialEvidence copy) =>
        native.FileId == copy.FileId && native.ProjectionVersion == copy.ProjectionVersion
        && Contract.SetEqual(native.TargetKeys, copy.TargetKeys) && native.Methods.Length == copy.Methods.Length
        && native.Methods.Zip(copy.Methods).All(p => PackedEqual(p.First.Packed, p.Second.Packed)
            && Contract.SetEqual(p.First.TargetBag, p.Second.TargetBag));

    internal static Check[] Evaluate(RunEvidence raw, string inputRoot)
    {
        var checks = new List<Check>();
        void Add(string id, bool pass, string consumer, string predicate, string expected, string observed, IEnumerable<Finding>? findings = null) =>
            checks.Add(new(id, Contract.CheckType(id), pass, consumer, predicate, expected, observed, findings?.ToArray() ?? []));
        var sourceProblems = new List<Finding>();
        var allMaterials = raw.Fidelity.SelectMany(x => new[] { x.Native, x.CopiedA, x.CopiedB }).Concat(raw.Arms.SelectMany(x => x.Materials)).ToArray();
        foreach (var material in allMaterials)
        {
            var full = Path.GetFullPath(Path.Combine(inputRoot, material.SourcePath));
            var inside = full.StartsWith(Path.GetFullPath(inputRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            if (!inside || !File.Exists(full) || Contract.Hash(File.ReadAllBytes(full)) != material.SourceSha256)
                sourceProblems.Add(new("SOURCE", "SOURCE_BYTES_MISMATCH", material.SourcePath, material.SourceSha256, "outside/missing/different bytes"));
        }
        var identityOk = raw.ExperimentId == Contract.Id && raw.AttemptId == Contract.Attempt && raw.SourcePin == Contract.Pin
            && raw.Stage == "READOUT_COMPLETE" && raw.FinishedUtc >= raw.StartedUtc && raw.Errors.Count == 0
            && raw.SourceFileSha256.Length == 64 && raw.CardSha256.Length == 64
            && raw.ExecutedAssemblySha256.Length == 64 && raw.NativeAssemblySha256.Length == 64
            && raw.CompileInputs.Count > 0 && raw.CompileInputs.All(x => x.Sha256.Length == 64)
            && raw.CompileInputs.Any(x => x.Path.Replace('\\', '/').EndsWith("/12.SemanticCompiler/Prediction/MethodKnn.cs", StringComparison.OrdinalIgnoreCase)
                && x.Sha256 == raw.SourceFileSha256)
            && new[] { "Program.cs", "ScopedExpressionSeam.cs", "Verification.cs", "Contract.cs" }.All(name =>
                raw.CompileInputs.Any(x => Path.GetFileName(x.Path) == name));
        for (var i = 0; i < Contract.Exams.Length; i++)
        {
            var exams = raw.Exams.Where(x => x.Id == $"E{i + 1}").ToArray();
            var relative = $"inputs/exam/E{i + 1}.cs";
            var path = Path.Combine(inputRoot, relative);
            if (exams.Length != 1 || exams[0].SourceText != Contract.Exams[i] || exams[0].SourcePath != relative
                || exams[0].SourceSha256 != Contract.Hash(Contract.Exams[i])
                || !File.Exists(path) || Contract.Hash(File.ReadAllBytes(path)) != Contract.Hash(Contract.Exams[i]))
                sourceProblems.Add(new("SOURCE", "EXAM_SOURCE_BINDING", $"E{i + 1}", Contract.Hash(Contract.Exams[i]), "missing/different source"));
        }
        identityOk &= raw.Exams.Count == 4;
        Add("SOURCE_BINDING", identityOk && sourceProblems.Count == 0, "Verification.Evaluate", "exact identity/stage and actual source bytes", "one terminal Q130 source-bound run", $"{raw.Stage}; errors={raw.Errors.Count}", sourceProblems);

        var expectedFixtureIds = Contract.Fixtures.Select(x => x.Id).ToArray();
        var fidelityOk = Contract.SetEqual(raw.Fidelity.Select(x => x.Native.FixtureId).ToArray(), expectedFixtureIds)
            && raw.Fidelity.All(x => FidelityEqual(x.Native, x.CopiedA)
                && x.Native.Methods.Zip(x.CopiedB.Methods).All(p => PackedEqual(p.First.Packed, p.Second.Packed)));
        Add("COPY_A_NATIVE_FIDELITY", fidelityOk, "pre-Train admission / Verification.Evaluate", "all six native/copied A methods, target keys and sets equal; B ordinary methods equal", "T1–T4,S1,S2 exact parity", $"fixtures={raw.Fidelity.Count}");

        var scopeProblems = new List<Finding>();
        foreach (var f in Contract.Fixtures)
        {
            var rows = raw.Fidelity.Where(x => x.Native.FixtureId == f.Id).ToArray();
            if (rows.Length != 1) { scopeProblems.Add(new("SCOPE", "FIXTURE_SET", f.Id, "1", rows.Length.ToString())); continue; }
            var row = rows[0];
            var fid = (short)Array.IndexOf(Contract.Fixtures, f);
            scopeProblems.AddRange(Scope(row.Native, f.Id, "A", fid));
            scopeProblems.AddRange(Scope(row.CopiedA, f.Id, "A", fid));
            scopeProblems.AddRange(Scope(row.CopiedB, f.Id, "B", fid));
        }
        var armSetOk = Contract.SetEqual(raw.Arms.Select(x => x.Id).ToArray(), Contract.Arms);
        foreach (var armId in Contract.Arms)
        {
            var candidates = raw.Arms.Where(x => x.Id == armId).ToArray();
            if (candidates.Length != 1) { scopeProblems.Add(new("SCOPE", "ARM_SET", armId, "1", candidates.Length.ToString())); continue; }
            var arm = candidates[0];
            var k = armId.EndsWith("k1", StringComparison.Ordinal) ? 1 : 5;
            var copies = k == 1 ? 1 : 3;
            if (arm.K != k || arm.Variant != armId[..1] || arm.Materials.Count != 4 * copies)
                scopeProblems.Add(new("SCOPE", "PANEL_SHAPE", armId, $"k={k}; rows={4 * copies}", $"k={arm.K}; rows={arm.Materials.Count}"));
            for (var i = 0; i < arm.Materials.Count; i++)
            {
                if (i >= 4 * copies) break;
                scopeProblems.AddRange(Scope(arm.Materials[i], $"T{i / copies + 1}", armId[..1], (short)i));
            }
        }
        Add("SCOPE_TARGET", armSetOk && scopeProblems.Count == 0, "pre-Train Scope / native TrainWithTargetScope / Verification.Evaluate", "independent literal source/owner/span/payload/kinds and exact panel multiplicity", "four families; k5 three copies per family; outer-only target", $"scope problems={scopeProblems.Count}", scopeProblems);

        var calibration = raw.ScopeCalibration;
        var calibrationOk = false;
        if (calibration is not null)
        {
            var honest = Scope(calibration.Honest, "T1", "B", 0);
            var corrupt = Scope(calibration.Corrupt, "T1", "B", 0);
            var expectedCorrupt = Clone(calibration.Honest);
            expectedCorrupt.Methods[1] = expectedCorrupt.Methods[1] with { TargetBag = ["Call"] };
            calibrationOk = honest.Length == 0 && corrupt.Length == 1 && corrupt[0].Stage == "SCOPE"
                && corrupt[0].Reason == "TARGET_KIND_MISMATCH" && corrupt[0].Field == "T1/0/1/TargetBag"
                && JsonSerializer.Serialize(expectedCorrupt, Contract.Json) == JsonSerializer.Serialize(calibration.Corrupt, Contract.Json)
                && calibration.ExpectedStage == "SCOPE" && calibration.ExpectedReason == "TARGET_KIND_MISMATCH"
                && JsonSerializer.Serialize(honest) == JsonSerializer.Serialize(calibration.HonestFindings)
                && JsonSerializer.Serialize(corrupt) == JsonSerializer.Serialize(calibration.CorruptFindings);
        }
        Add("SCOPE_CONTROL", calibrationOk, "Scope used by pre-Train admission and saved verifier", "same predicate accepts honest T1/B and rejects only its removed Await", "SCOPE/TARGET_KIND_MISMATCH after unchanged IDs/source/counts", calibrationOk ? "expected branch reached" : "missing or wrong control");

        var pairProblems = new List<Finding>();
        var queryOk = armSetOk;
        var answerOk = armSetOk;
        var retainedOk = armSetOk;
        foreach (var arm in raw.Arms)
        {
            var expectedCount = arm.Id.EndsWith("k1", StringComparison.Ordinal) ? 4 : 12;
            if (arm.BeforePairs.Length != 0 || arm.AfterPairs.Length != expectedCount || arm.Materials.Count != expectedCount
                || arm.NativeBeforeTrainingPairs != 0 || arm.NativeAfterTrainingPairs != expectedCount
                || arm.TrainSucceeded != true || arm.TrainReturnedPairs != expectedCount)
                pairProblems.Add(new("NATIVE_MEMORY", "PAIR_COUNT_OR_TRAIN", arm.Id, expectedCount.ToString(), arm.AfterPairs.Length.ToString()));
            for (var i = 0; i < Math.Min(arm.AfterPairs.Length, arm.Materials.Count); i++)
            {
                var m = arm.Materials[i].Methods;
                if (m.Length != 2) continue;
                var pair = arm.AfterPairs[i];
                var next = m[1].Packed with { KindBag = m[1].TargetBag };
                if (!PackedEqual(pair.Current, m[0].Packed) || !PackedEqual(pair.Next, next)
                    || pair.Current.FileId != i || pair.Next.FileId != i || pair.Current.IndexInFile != 0 || pair.Next.IndexInFile != 1)
                    pairProblems.Add(new("NATIVE_MEMORY", "ACTUAL_NEXT_BINDING", $"{arm.Id}/{i}", "native pair equals its source Current/projected Next", JsonSerializer.Serialize(pair)));
            }
            var expectedAnswerKeys = new[] { "cold", "post" }.SelectMany(phase => Enumerable.Range(1, 4).Select(i => $"{phase}/E{i}")).ToArray();
            answerOk &= Contract.SetEqual(arm.Answers.Select(x => $"{x.Phase}/{x.Id}").ToArray(), expectedAnswerKeys)
                && arm.Answers.All(x => !string.IsNullOrWhiteSpace(x.Value) && (x.WallMs is null || double.IsFinite(x.WallMs.Value) && x.WallMs > 0));
            foreach (var answer in arm.Answers)
            {
                if (!int.TryParse(answer.Id.AsSpan(1), out var n) || n < 1 || n > 4) { queryOk = false; continue; }
                queryOk &= Contract.SetEqual(answer.Query.KindBag, Contract.Fixtures[n - 1].Methods[0].Ordinary)
                    && answer.Query.FileId == 0 && answer.Query.IndexInFile == 0
                    && raw.Exams.Count(x => x.Id == answer.Id && PackedEqual(x.Query, answer.Query)) == 1;
            }
            // These are assigned learned block controls, not a requirement that B win the hypothesis.
            retainedOk &= arm.Answers.Count(x => x.Phase == "post" && x.Id == "E2" && x.Value == "Async") == 1
                && arm.Answers.Count(x => x.Phase == "post" && x.Id == "E4" && x.Value == "Simple") == 1;
        }
        Add("CURRENT_QUERY_UNCHANGED", queryOk, "native Predict", "every recorded query equals frozen Current features", "four unchanged exam feature sets", "exact bags and IDs compared");
        Add("ACTUAL_NATIVE_PAIRS", armSetOk && pairProblems.Count == 0, "native Predict -> _pairs.Next.KindBag", "read-only actual memory equals every admitted adjacent pair, including multiplicity", "empty before; 4/12 pairs after", $"problems={pairProblems.Count}", pairProblems);
        Add("ANSWER_COMPLETENESS", answerOk, "scientific scorer", "all eight answers per arm present exactly once; nonempty finite timing", "32 complete native outputs", raw.Arms.Sum(x => x.Answers.Count).ToString());
        Add("LEARNED_BLOCK_CONTROLS", retainedOk, "learning acceptance / common finalizer", "post E2=Async and E4=Simple; complete wrong answer means learning OPEN, not invalid measurement", "2/2 assigned learned controls per arm", retainedOk ? "preserved" : "learning goal OPEN: learned-control loss");
        var doseOk = armSetOk && raw.Arms.Select(x => x.InstanceId).Distinct().Count() == 4
            && raw.Arms.All(x => Guid.TryParse(x.InstanceId, out _) && x.TrainCalls == 1 && x.PredictCalls == 8
                && x.PairPresentations == (x.Id.EndsWith("k1", StringComparison.Ordinal) ? 4 : 12))
            && raw.Arms.Sum(x => x.TrainCalls) == 4 && raw.Arms.Sum(x => x.PairPresentations) == 32
            && raw.Arms.Sum(x => x.PredictCalls) == 32;
        Add("DOSE", doseOk, "common finalizer / outer runner", "exact four fresh objects and physical call counters", "4 Train / 32 presentations / 32 Predict", $"{raw.Arms.Sum(x => x.TrainCalls)}/{raw.Arms.Sum(x => x.PairPresentations)}/{raw.Arms.Sum(x => x.PredictCalls)}");
        var resourceOk = raw.Resources.Count(x => x.Operation == "native_train") == 4
            && raw.Resources.Count(x => x.Operation == "extraction") == 54 && raw.Resources.Count(x => x.Operation == "observer") == 58
            && raw.Resources.Count == 116
            && Contract.SetEqual(raw.Resources.Where(x => x.Operation == "native_train").Select(x => x.Identity).ToArray(), Contract.Arms)
            && raw.Resources.All(x => (x.WallMs is null || double.IsFinite(x.WallMs.Value) && x.WallMs > 0) && x.AllocatedBytes >= 0
                && (x.CpuMs is null || double.IsFinite(x.CpuMs.Value) && x.CpuMs > 0));
        Add("MEASUREMENTS", resourceOk, "report resource comparison", "all assigned measurement windows; sub-resolution wall/CPU null", "54 extraction, 4 native Train, 58 observer windows; 32 Predict wall in answers", $"samples={raw.Resources.Count}");
        return checks.ToArray();
    }

    // Required IDs belong to the trusted executable contract, never to the supplied receipt.
    internal static Verdict Finalize(IEnumerable<Check> input)
    {
        var checks = input.ToArray();
        var reasons = new List<string>();
        if (!Contract.SetEqual(checks.Select(x => x.Id).ToArray(), Contract.RequiredChecks)) reasons.Add("REQUIRED_CHECK_SET");
        foreach (var check in checks)
            if (check.Type != Contract.CheckType(check.Id) || check.Passed is null
                || check.Type == "procedure_integrity" && check.Passed != true)
                reasons.Add($"MANDATORY:{check.Id}:{check.Type}:{check.Passed?.ToString() ?? "UNKNOWN"}");
        var learning = checks.Count(x => x.Id == "LEARNED_BLOCK_CONTROLS" && x.Type == "learning_control" && x.Passed == true) == 1
            ? "PRESERVED" : "OPEN";
        return new(reasons.Count == 0 ? "VALID" : "INVALID", learning, reasons.Count == 0 ? 0 : 9, reasons.ToArray(), checks);
    }

    internal static T Clone<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Contract.Json), Contract.Json)!;
    internal static FinalizerControl[] FinalizerControls(Check[] honest)
    {
        var observations = new List<FinalizerControl>();
        void Record(string id, string mutation, IEnumerable<Check> values, int expected)
        {
            var actual = Finalize(values);
            observations.Add(new(id, mutation, expected, actual.ExitCode, actual.LearningControls));
        }
        Record("ALL", "honest-before", honest, 0);
        foreach (var id in Contract.RequiredChecks)
        {
            Record(id, "false", honest.Select(x => x.Id == id ? x with { Passed = false } : x), Contract.CheckType(id) == "learning_control" ? 0 : 9);
            Record(id, "unknown", honest.Select(x => x.Id == id ? x with { Passed = null } : x), 9);
            Record(id, "missing", honest.Where(x => x.Id != id), 9);
            Record(id, "duplicate", honest.Append(honest.Single(x => x.Id == id)), 9);
            Record(id, "wrong-type", honest.Select(x => x.Id == id ? x with { Type = "untrusted" } : x), 9);
        }
        Record("ALL", "honest-after", honest, 0);
        return observations.ToArray();
    }
    internal static CounterfactualControl[] CounterfactualControls(RunEvidence honest, string inputRoot)
    {
        // Synthetic verifier inputs, never measured model outputs and never written into raw.
        var noGain = Clone(honest);
        foreach (var k in new[] { 1, 5 })
        {
            var a = noGain.Arms.Single(x => x.Id == $"A-k{k}");
            var b = noGain.Arms.Single(x => x.Id == $"B-k{k}");
            for (var i = 0; i < b.Answers.Count; i++)
                if (b.Answers[i].Phase == "post")
                    b.Answers[i] = b.Answers[i] with { Value = a.Answers.Single(x => x.Phase == "post" && x.Id == b.Answers[i].Id).Value };
        }
        var controlLoss = Clone(honest);
        foreach (var arm in controlLoss.Arms)
            for (var i = 0; i < arm.Answers.Count; i++)
                if (arm.Answers[i].Phase == "post" && arm.Answers[i].Id == "E2") arm.Answers[i] = arm.Answers[i] with { Value = "Mixed" };
        var missingAnswer = Clone(honest);
        missingAnswer.Arms[0].Answers.RemoveAll(x => x.Phase == "post" && x.Id == "E2");
        CounterfactualControl Record(string id, RunEvidence values, int expected, string learning)
        {
            var verdict = Finalize(Evaluate(values, inputRoot));
            return new(id, "SYNTHETIC_SAVED_VERIFIER_CONTROL_NOT_MODEL_OUTPUT", expected, verdict.ExitCode, learning, verdict.LearningControls, verdict.Checks);
        }
        return [Record("lawful-no-gain", noGain, 0, "ANY"), Record("complete-control-loss", controlLoss, 0, "OPEN"),
            Record("missing-control-answer", missingAnswer, 9, "OPEN")];
    }
    internal static SchemaControl[] SchemaControls(RunEvidence honest)
    {
        var observations = new List<SchemaControl>();
        void Record(string field, Action<JsonObject> mutate, bool accepted)
        {
            var json = JsonNode.Parse(JsonSerializer.Serialize(honest, Contract.Json))!.AsObject();
            mutate(json);
            var actual = false;
            var stage = "SCHEMA";
            var detail = "";
            try
            {
                _ = JsonSerializer.Deserialize<RunEvidence>(json.ToJsonString(), Contract.Json)
                    ?? throw new JsonException("Null root");
                actual = true;
                stage = "DESERIALIZED";
            }
            catch (JsonException error) { detail = error.Message; }
            observations.Add(new(field, accepted ? "DESERIALIZED" : "SCHEMA", stage, accepted, actual, detail));
        }
        foreach (var field in new[] { "ExperimentId", "AttemptId", "SourcePin", "Stage", "StartedUtc", "FinishedUtc" })
            Record(field, x => x.Remove(field), false);
        Record("Arms[0].BeforePairs", x => x["Arms"]![0]!.AsObject().Remove("BeforePairs"), false);
        Record("Arms[0].AfterPairs[0].Current.FileId", x => x["Arms"]![0]!["AfterPairs"]![0]!["Current"]!.AsObject().Remove("FileId"), false);
        Record("Resources[0].CpuMs=explicit-null", x => x["Resources"]![0]!["CpuMs"] = null, true);
        return observations.ToArray();
    }
}
