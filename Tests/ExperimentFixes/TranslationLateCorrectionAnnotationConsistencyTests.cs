// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the remainder of the transfer "the right tag is taken from the
// verified side" (the assignment FIX-P52-TAGS of section 4 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 105-late-learning-transfer-plan-2026-10-30.md, requirement D3 of the addendum of
// 1 November; the basis is the experiment about verb tense P52-PRIMARY-01, subcase P52.1).
//
// What is checked here, in human terms. The translator has a late lesson of the form
// "this source text here is parsed like this". When such a lesson fired,
// the sentence pattern and the signature of the memory record changed, while the training tags
// stayed from the former, wrong form. That is, the corrected answer wore
// the tags of its own past. Further on the search keys are assembled from these tags and
// the state snapshot is written, so the divergence spread:
//
//   * the normalized tags stayed the tags of the raw parse: for a
//     sentence in the present tense the past one stood there;
//   * the full key carried at once the false past from the raw parse and
//     the verified present from the training row, that is, it contradicted itself;
//   * the prefix and the structural keys were assembled by ANOTHER formula, without the
//     tags at all, although the raw parse puts the tags into both of these keys. So
//     the address that the reading presents did not match the address under which
//     the training had put the translation;
//   * the state snapshot did not store the tags or the record version at all, so a
//     fresh load could not restore either the right tags or the agreement
//     of the keys.
//
// What it became. A late correction has a consistent tag set of its own:
// the verified tense replaces the guess of the raw parse, the tags of gender and agreement that depend
// on the past tense are removed with the present tense. All
// the keys are assembled by one common formula from the pattern, the lexemes and exactly this
// set. The snapshot stores the set and the number of the record version, so the restored
// unit answers the same.
//
// What this remainder does NOT prove (the boundaries are stated directly):
//   * the base guess of the raw parser about the tense and the parts of speech is not fixed;
//     it is repaired by a separate work item. For an untrained text the former
//     inaccuracy stays visible: this is fixed by a separate check
//     of the neighbouring set `TranslationVerifiedRuleTagTests`;
//   * the text of the translation is not improved by this remainder: on the trained rows the exact
//     translation memory answers first, and 2 of 2 assigned texts are right both before
//     and after the change. What is proven here is the logical integrity of saving and
//     restoring and not a gain in the quality of translation;
//   * there is no generalisation to unseen sentences here: an already known
//     lesson is read.
//
// Sensitivity to a mutation. Each check below fails on the unchanged
// product code in substance: the tags of the corrected record do not correspond to the
// corrected answer, or a key is assembled as a mixture of the new pattern and the old
// tags, or the snapshot stores the old one after all. A separate control check
// swaps the verified tags in the training row and requires the set to
// follow the RECORDED lesson and not the text: this way it is visible that the check of the form does not
// take the reference from the sentence itself.

namespace LlmFromScratch.Tests;

using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using TranslationDomain;
using Xunit;

// A set of checks of the consistency of the training tags after a late correction.
public sealed class TranslationLateCorrectionAnnotationConsistencyTests
{
    // The assignment and the attempt: the evidence directory of this work is named by them.
    private const string FixId = "FIX-P52-TAGS";
    private const string AttemptId = "attempt-0001";

    // The direction of the transfer: from Russian to English, as in the experiment about verb tense.
    private const string SourceLanguage = "ru";
    private const string TargetLanguage = "en";

    // The source strings of the two training pairs assigned by the plan.
    private const string PastSource = "Он проверил файл";
    private const string PresentSource = "Он проверяет файл";

    // The tag of the past tense in the spelling of the raw parse.
    private const string RawPastTense = "RU:TENSE:PAST";

    // The tag of the present tense in the same spelling.
    private const string RawPresentTense = "RU:TENSE:PRESENT";

    // The beginning of the tense family in the spelling of the raw parse.
    private const string RawTenseFamily = "RU:TENSE:";

    // The settings of the evidence files: a readable indentation and Russian text as it is.
    private static readonly JsonSerializerOptions ReceiptJson = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // A panel row is a source text and an independent reference. The reference is read
    // ONLY by an assertion and only after the actual answer is received.
    private sealed record PanelRow(string Code, string Source, string? Gold);

    // The panel of four readings of section 4.3 of the plan with the references assigned there.
    // In the last two rows the punctuation differs from the training one: the key of the exact
    // translation memory removes punctuation marks, so their text is the same.
    // The plan promises nothing about their ANNOTATION, and it is not checked here:
    // only the retention of the text is checked.
    private static readonly PanelRow[] Panel =
    [
        new("e1", PastSource, "He checked the file"),
        new("e2", PresentSource, "He checks the file"),
        new("e3", PastSource + ".", "He checked the file"),
        new("e4", PresentSource + ".", "He checks the file")
    ];

    // Row t1 of section 4.3: the source is in the past tense, the rejected variant
    // deliberately claims the present tense.
    private static TranslationTrainReadyPair PastRow(IReadOnlyList<string>? verifiedRuleTags = null)
    {
        return new TranslationTrainReadyPair(
            Id: "P52-TAGS-t1",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: PastSource,
            Chosen: "He checked the file",
            Rejected: "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: verifiedRuleTags ?? ["TENSE_PAST"]);
    }

    // Row t2 of the same section: the source is in the present tense, the rejected
    // variant claims the past one.
    private static TranslationTrainReadyPair PresentRow(IReadOnlyList<string>? verifiedRuleTags = null)
    {
        return new TranslationTrainReadyPair(
            Id: "P52-TAGS-t2",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: PresentSource,
            Chosen: "He checks the file",
            Rejected: "He checked the file [WRONG: tense] [RULE: TENSE_PAST]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: verifiedRuleTags ?? ["TENSE_PRESENT"]);
    }

    // BuildBatch builds a training batch by the ordinary product constructor.
    private static TranslationLearningBatch BuildBatch(params TranslationTrainReadyPair[] pairs)
    {
        return TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "P52-TAGS-main-v1",
            pairs,
            signatureMode: TranslationSignatureMode.Structural);
    }

    // TrainSemanticUnit feeds the parser lessons to the same trained unit
    // that the product machine uses. There is no training of the executor and of the
    // verifier here: exactly the parser is observed.
    private static SemanticTokenizerUnit TrainSemanticUnit(TranslationLearningBatch batch)
    {
        var unit = new SemanticTokenizerUnit();
        foreach (var example in batch.Examples
            .Where(example => example.UnitId == TranslationUnitIds.SemanticTokenizer))
            unit.TrainOnExample(example);

        return unit;
    }

    // ── Check 1: the tags of the corrected record speak of the verified tense ─
    [Fact]
    public void TagsOfTheLateCorrection_StateTheVerifiedTense_NotTheOldGuess()
    {
        var unit = TrainSemanticUnit(BuildBatch(PastRow(), PresentRow()));

        // A sentence in the present tense: the verified training side said
        // "present". It is precisely this that must stand in the tags of the corrected record.
        var present = unit.Tokenize(PresentSource, SourceLanguage);
        Assert.Contains(RawPresentTense, present.RuleTags);
        Assert.DoesNotContain(RawPastTense, present.RuleTags);

        // The tags that make sense only with the past tense, the gender of the verb
        // and the agreement of the subject with a past form, cannot stay with the
        // present tense: they would contradict the record's own tense.
        Assert.DoesNotContain(
            present.RuleTags,
            tag => tag.Contains("VERB_GENDER", StringComparison.Ordinal) ||
                   tag.Contains("_PAST_", StringComparison.Ordinal));

        // A sentence in the past tense is not corrupted: its consistent set
        // of the past tense is preserved whole.
        var past = unit.Tokenize(PastSource, SourceLanguage);
        Assert.Contains(RawPastTense, past.RuleTags);
        Assert.DoesNotContain(RawPresentTense, past.RuleTags);
    }

    // ── Check 2: all four things describe one set of tags ──────────────
    [Fact]
    public void AllFourThingsOfTheLateCorrection_DescribeOneTagSet()
    {
        var unit = TrainSemanticUnit(BuildBatch(PastRow(), PresentRow()));

        foreach (var source in new[] { PastSource, PresentSource })
        {
            var sequence = unit.Tokenize(source, SourceLanguage);

            // Each returned tag must stand both in the full and in the
            // structural key: otherwise the key describes another answer than the tags do.
            foreach (var tag in sequence.RuleTags)
            {
                Assert.Contains(tag, sequence.Signature);
                Assert.Contains(tag, sequence.StructureSignature);
            }

            // By the formula of the raw parse the prefix key carries the first three tags.
            foreach (var tag in sequence.RuleTags.Take(3))
                Assert.Contains(tag, sequence.PrefixSignature);

            // The opposite tense has no right to stay in any key:
            // it is precisely such a mixture that was the defect.
            var tense = sequence.RuleTags.First(tag =>
                tag.StartsWith(RawTenseFamily, StringComparison.Ordinal));
            var oppositeTense = tense == RawPastTense ? RawPresentTense : RawPastTense;
            Assert.DoesNotContain(oppositeTense, sequence.Signature);
            Assert.DoesNotContain(oppositeTense, sequence.PrefixSignature);
            Assert.DoesNotContain(oppositeTense, sequence.StructureSignature);
        }
    }

    // ── Check 3: the presented address matches the address of the record ────────────
    [Fact]
    public void PrefixAndStructureKeys_OfTheLateCorrection_MatchTheAddressTrainingWrites()
    {
        // The training of the executor puts the learned translation under the prefix and
        // structural addresses of the RAW parse
        // (27.TranslationDomain/TranslationTrainedUnits.cs, ExecutorUnit.TrainOnExample,
        // two records of the nearest-neighbour memory). The reading presents the addresses
        // of the trained parser. For a row whose verified tense matches the
        // guess of the raw parse these addresses must match literally,
        // otherwise the learned translation is never found by two of the three tiers.
        var addressTrainingWrites = new TranslationSemanticTokenizer()
            .Tokenize(PastSource, SourceLanguage);

        var unit = TrainSemanticUnit(BuildBatch(PastRow(), PresentRow()));
        var addressReadingPresents = unit.Tokenize(PastSource, SourceLanguage);

        Assert.Equal(addressTrainingWrites.PrefixSignature, addressReadingPresents.PrefixSignature);
        Assert.Equal(addressTrainingWrites.StructureSignature, addressReadingPresents.StructureSignature);
    }

    // ── Check 4: the control of the swapped verified tags ───────────────
    [Fact]
    public void ControlWithSwappedVerifiedTags_FollowsTheRecordedLesson_NotTheText()
    {
        // ONLY the explicitly verified tags of the two training rows are swapped.
        // The texts, the rejected variants and everything else are not touched.
        var unit = TrainSemanticUnit(BuildBatch(
            PastRow(verifiedRuleTags: ["TENSE_PRESENT"]),
            PresentRow(verifiedRuleTags: ["TENSE_PAST"])));

        // About a sentence in the past tense the recorded lesson now says
        // "present". The set of tags must follow the recorded lesson.
        var past = unit.Tokenize(PastSource, SourceLanguage);
        Assert.Contains(RawPresentTense, past.RuleTags);
        Assert.DoesNotContain(RawPastTense, past.RuleTags);

        // And the other way round for the second row.
        var present = unit.Tokenize(PresentSource, SourceLanguage);
        Assert.Contains(RawPastTense, present.RuleTags);
        Assert.DoesNotContain(RawPresentTense, present.RuleTags);
    }

    // ── Check 5: the snapshot stores the corrected tags and a fresh load gives them ─
    //
    // The assigned expense of this check: one training batch by the ordinary path
    // (six lessons of the units), four readings of the ordinary flow after the training,
    // one save, one fresh load and four more readings of the flow.
    // The restoration of the unit from the snapshot contains no training.
    [Fact]
    public async Task SnapshotOfTheLateCorrection_IsRestoredByAFreshLoad_AsTheLiveObject()
    {
        // The ordinary product machine and not a constructor with a substituted flow.
        var machine = new TranslationMachine();

        var batch = BuildBatch(PastRow(), PresentRow());
        var train = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // Not one lesson of the batch is lost.
        Assert.Equal(batch.Examples.Count, train.Value!.RowsTrained);

        // ── Four readings of the ordinary flow after the training ─────────────────────
        var afterTraining = new Dictionary<string, (string Text, string AdapterId)>();
        foreach (var row in Panel)
            afterTraining[row.Code] = await ReadThroughOrdinaryFlowAsync(machine, row);

        // The snapshot of the live object and the snapshot restored from it.
        var liveSnapshot = SemanticTokenizerSnapshot(machine);
        var restoredUnit = new SemanticTokenizerUnit();
        restoredUnit.ImportCheckpoint(
            machine.ExportCheckpoint().Value!.SemanticTokenizer);

        var checkpointPath = Path.Combine(
            Path.GetTempPath(), $"p52-tags-{Guid.NewGuid():N}.json");
        try
        {
            var save = await machine.SaveCheckpointAsync(checkpointPath);
            Assert.True(save.IsSuccess, save.ErrorMessage);

            var load = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
            Assert.True(load.IsSuccess, load.ErrorMessage);
            var restoredMachine = load.Value!.Machine;
            Assert.NotSame(machine, restoredMachine);

            // ── Four readings of the same panel by the restored machine ──────────
            var afterFreshLoad = new Dictionary<string, (string Text, string AdapterId)>();
            foreach (var row in Panel)
                afterFreshLoad[row.Code] = await ReadThroughOrdinaryFlowAsync(restoredMachine, row);

            var restoredSnapshot = SemanticTokenizerSnapshot(restoredMachine);

            // The evidence is written BEFORE the decisive assertions, so that the detection log
            // is left by a red run too.
            WriteReceipt("snapshot-and-fresh-load-receipt.json", new
            {
                назначение = FixId,
                попытка = AttemptId,
                обучено_уроков_единиц = train.Value!.RowsTrained,
                партий_обучения = 1,
                чтений_потока = Panel.Length * 2,
                сохранений = 1,
                свежих_загрузок = 1,
                ответы_после_обучения = afterTraining.ToDictionary(
                    entry => entry.Key,
                    entry => new { текст = entry.Value.Text, переходник = entry.Value.AdapterId }),
                ответы_после_свежей_загрузки = afterFreshLoad.ToDictionary(
                    entry => entry.Key,
                    entry => new { текст = entry.Value.Text, переходник = entry.Value.AdapterId }),
                слепок_живого_объекта = liveSnapshot,
                слепок_после_свежей_загрузки = restoredSnapshot
            });

            // ── The retention of the texts of the two trained rows ──────────────────────
            // The reference is read only here, after the actual answers are received.
            foreach (var row in Panel.Where(row => row.Gold is not null))
            {
                Assert.Equal(row.Gold, afterTraining[row.Code].Text);
                Assert.Equal(row.Gold, afterFreshLoad[row.Code].Text);
            }

            // ── The snapshot must carry the corrected tags ─────────────────────
            // A sentence in the present tense: the verified present tense must stand
            // in the saved state. While there are no tags in the snapshot
            // at all, there is nothing to restore the agreement of the keys with.
            Assert.Contains(RawPresentTense, liveSnapshot);

            // ── A fresh load must give exactly the same state ───────────
            Assert.Equal(liveSnapshot, restoredSnapshot);

            // ── The unit restored from the snapshot answers the same ───────────
            // This is the check "a fresh load gives the same as the live
            // object" for all four things at once: if the snapshot does not store
            // the set of tags, the restored unit will return the guess of the raw
            // parse and this assertion will fail.
            var restoredPresent = restoredUnit.Tokenize(PresentSource, SourceLanguage);
            Assert.Contains(RawPresentTense, restoredPresent.RuleTags);
            Assert.DoesNotContain(RawPastTense, restoredPresent.RuleTags);
            foreach (var tag in restoredPresent.RuleTags)
            {
                Assert.Contains(tag, restoredPresent.Signature);
                Assert.Contains(tag, restoredPresent.StructureSignature);
            }
        }
        finally
        {
            if (File.Exists(checkpointPath)) File.Delete(checkpointPath);
        }
    }

    // ── Clean checks of the form: zero training ──────────────────────────────────
    //
    // These checks are counted SEPARATELY from the training expense: there are no batches, no lessons of units
    // and no readings of the flow in them, only data records are built.

    [Fact]
    public void Reconciliation_DropsTagsThatOnlyMakeSenseInThePastTense()
    {
        // The whole set of the raw parse of a past form: the gender of the subject, the tense,
        // the gender of the past verb form and the agreement of the subject with it.
        var rawPastSet = new[]
        {
            "RU:SUBJECT:MASC",
            RawPastTense,
            "RU:VERB_GENDER:MASC",
            "RU:AGREEMENT:SUBJECT_MASC_PAST_MASC"
        };

        var reconciled = TranslationVerifiedRuleTags.ReconcileTrainedTags(
            rawPastSet, ["TENSE=PRESENT"]);

        Assert.True(reconciled.IsSuccess, reconciled.ErrorMessage);

        // The verified present tense took the place of the guess of the past one.
        Assert.Contains(RawPresentTense, reconciled.Value!);
        Assert.DoesNotContain(RawPastTense, reconciled.Value!);

        // The gender of the past verb form and the agreement with it are not
        // preserved with the present tense: they would describe a form of the record that is no longer there.
        Assert.DoesNotContain("RU:VERB_GENDER:MASC", reconciled.Value!);
        Assert.DoesNotContain("RU:AGREEMENT:SUBJECT_MASC_PAST_MASC", reconciled.Value!);

        // A tag that does not depend on the tense stays in its place.
        Assert.Contains("RU:SUBJECT:MASC", reconciled.Value!);
    }

    [Fact]
    public void Reconciliation_KeepsThePastSet_WhenTheVerifiedTenseIsPast()
    {
        var rawPastSet = new[] { "RU:SUBJECT:MASC", RawPastTense, "RU:VERB_GENDER:MASC" };

        var reconciled = TranslationVerifiedRuleTags.ReconcileTrainedTags(
            rawPastSet, ["TENSE=PAST"]);

        Assert.True(reconciled.IsSuccess, reconciled.ErrorMessage);

        // The consistent set of the past tense is preserved whole and in the same order.
        Assert.Equal(rawPastSet, reconciled.Value!);
    }

    [Fact]
    public void Reconciliation_WithoutAVerifiedTense_LeavesTheRawSetAsItIs()
    {
        var rawPastSet = new[] { "RU:SUBJECT:MASC", RawPastTense };

        // The verified side said nothing about the tense: there is nothing to make up for it.
        var reconciled = TranslationVerifiedRuleTags.ReconcileTrainedTags(rawPastSet, []);

        Assert.True(reconciled.IsSuccess, reconciled.ErrorMessage);
        Assert.Equal(rawPastSet, reconciled.Value!);
    }

    [Fact]
    public void TrainedSetNamingTwoTenses_IsRefused()
    {
        var refusal = TranslationVerifiedRuleTags.ValidateTrainedAnnotation(
            [RawPastTense, RawPresentTense]);

        Assert.False(refusal.IsSuccess);
        Assert.Equal("TRAINED_RULE_TAG_TENSE_CONFLICT", refusal.ErrorCode);
    }

    [Fact]
    public void TrainedSetWithAnEmptyTag_IsRefused()
    {
        var refusal = TranslationVerifiedRuleTags.ValidateTrainedAnnotation([RawPastTense, "   "]);

        Assert.False(refusal.IsSuccess);
        Assert.Equal("TRAINED_RULE_TAG_EMPTY", refusal.ErrorCode);
    }

    [Theory]
    // An unknown record form: what its fields mean is not known to the reader.
    [InlineData(7, new[] { "RU:TENSE:PAST" }, "CHECKPOINT_TOKENIZER_ANNOTATION_VERSION_UNSUPPORTED")]
    // The former record form cannot carry a set of tags.
    [InlineData(0, new[] { "RU:TENSE:PAST" }, "CHECKPOINT_TOKENIZER_ANNOTATION_INVALID")]
    // A consistent record with two different tenses is that very mixture.
    [InlineData(1, new[] { "RU:TENSE:PAST", "RU:TENSE:PRESENT" }, "CHECKPOINT_TOKENIZER_ANNOTATION_INVALID")]
    public async Task SavedCorrectionWithABadAnnotation_IsRefusedBeforeAMachineIsBuilt(
        int annotationVersion,
        string[] ruleTags,
        string expectedErrorCode)
    {
        // The saved state of a COLD machine is taken: there is no training in this check.
        var cold = new TranslationMachine().ExportCheckpoint();
        Assert.True(cold.IsSuccess, cold.ErrorMessage);

        // One unfit correction of the parser is substituted into the state.
        var tampered = cold.Value! with
        {
            SemanticTokenizer = cold.Value!.SemanticTokenizer with
            {
                SignatureCorrections =
                [
                    new SemanticTokenizerSignatureCorrectionCheckpoint(
                        PresentSource,
                        SentencePattern.SOV,
                        "SOV|RU:TENSE:PRESENT",
                        ruleTags,
                        annotationVersion)
                ]
            }
        };

        var path = Path.Combine(Path.GetTempPath(), $"p52-tags-bad-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(
                path,
                JsonSerializer.Serialize(tampered, TranslationCheckpointJsonOptions.Standard));

            var load = await TranslationMachine.LoadCheckpointAsync(path);

            // The load must refuse and not give out a single machine.
            Assert.False(load.IsSuccess);
            Assert.Equal(expectedErrorCode, load.ErrorCode);
            Assert.Null(load.Value);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    // ReadThroughOrdinaryFlowAsync makes one ordinary reading of a translation: the same
    // orchestrator and the same flow that the user uses.
    private static async Task<(string Text, string AdapterId)> ReadThroughOrdinaryFlowAsync(
        TranslationMachine machine,
        PanelRow row)
    {
        // The orchestrator is taken from the machine itself: there are no roundabout paths.
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        var result = await orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"p52-tags-{row.Code}-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: row.Source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLanguage,
                ["target_language"] = TargetLanguage,
                ["topic_domain"] = "general"
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // The identifier of the adapter is read from the metrics of the flow and not guessed.
        var adapterId = result.Value!.FlowResult.Metrics.TryGetValue("adapter_id", out var id)
            ? id
            : "НЕ_СООБЩЁН";

        return (result.Value!.FinalHumanResult, adapterId);
    }

    // SemanticTokenizerSnapshot gives the saved state of the parser as text.
    // The comparison by text is needed because what is proven is precisely the COMPOSITION
    // of what is saved and not the reference equality of the objects.
    private static string SemanticTokenizerSnapshot(TranslationMachine machine)
    {
        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);

        return JsonSerializer.Serialize(
            export.Value!.SemanticTokenizer,
            TranslationCheckpointJsonOptions.Standard);
    }

    // EvidenceDirectory is the evidence directory of this attempt, permitted by the evidence sink.
    private static string EvidenceDirectory() => AllowedEvidenceDirectory.Value;

    // The root of the working tree: a climb from the build directory of the tests to the evidence directory.
    private static string? WorkingTreeRootOrNull()
    {
        // The root of the tree is looked for by a climb from the build directory of the tests.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "artifacts", "fbe")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }

    // Where this run is permitted to write the evidence. The decision is made by the common evidence
    // sink ONCE per run, by one fact: whether the repository tracks files
    // inside the assigned evidence directory. While the directory is not published, the run writes into it and
    // stays in the repository: this is a record of the observation. After the publication the same run
    // becomes a verification one and visibly moves to the ignored test results directory.
    private static readonly Lazy<string> AllowedEvidenceDirectory = new(() =>
    {
        var root = WorkingTreeRootOrNull();

        // The root is not found: the evidence is written next to the build, and this is visible by the path.
        if (root is null)
        {
            var fallback = Path.Combine(AppContext.BaseDirectory, FixId, AttemptId);
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        // The assigned evidence directory of this attempt.
        var declared = Path.Combine(root, "artifacts", "fbe", FixId, AttemptId);

        // The permitted directory is given by the sink, which also reports the kind of the run and the exact path.
        return ExperimentFixes.ExperimentEvidenceSink
            .ForDeclaredDirectory(root, declared)
            .EnsureWriteRootDirectory();
    });

    // WriteReceipt writes one evidence file in the UTF-8 encoding without a byte order
    // mark, only with a Unix line break and with exactly one at the end.
    private static void WriteReceipt(string fileName, object payload)
    {
        var path = Path.Combine(EvidenceDirectory(), fileName);

        var json = JsonSerializer.Serialize(payload, ReceiptJson)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }
}
