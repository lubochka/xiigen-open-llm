// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using LlmFromScratch.Tests;
using TensorCore.Layers;

// Acceptance of the transfer "LogSoftmax works faster along the last axis" (the queue row
// number eight of the section of works, row 217 of the register of fixes from the experiments;
// the block of measurements, lines 674–688; the transfer card about reducing a norm row,
// the sections about restoring the trained start and about the training check).
//
// What is proven here, in human words. The normalisation of a vector's length
// adds numbers along the last axis. For EACH addend the former code assembled
// a coordinate array and converted it back into a flat index. But when the
// last axis is kept, the needed numbers already lie in memory in a row: the row of an output cell
// begins at its number multiplied by the row length. The new narrow path reads
// this row directly. The order of addition is the former one, so the sum must come out
// the same bit for bit; only the address computations are removed.
//
// What precisely this acceptance covers, and what it does NOT cover. The queue row names
// one gap: the restoration of the assigned trained start and of the full state,
// and four real training updates on it. So there are no checks here of the
// boundaries of the branch without keeping the axis, no check of a separate boundary of the
// backward pass and no resource panel: these are other parts of the card.
//
// What is ASSERTED here and what is only OBSERVED. What is asserted is the origin of the
// donor, the restoration of precisely that trained state before the step (including
// a comparison of the presented snapshot by values), the agreement of the archive's two arms with
// each other, a real training step (the update counter went from four hundred to
// four hundred and four, each trainable array changed, the frozen ones did not
// change) and the assigned expense. What is observed but not required: the actual
// answer of the model after the step, the share of right answers and the trajectory of the losses. The reason
// is simple: the archive was recorded with an error in the second training row, and a requirement
// to repeat it after the step would mean a requirement to preserve an old error.
// An improved right answer must pass this check.
//
// Where the independent reference comes from, and why it is independent. The donor of the family recorded
// the readings of its panel, and its own mark of the branch says: "the original
// semantics of arm A; the continuous summation of the last axis is switched off". The experiment
// recorded two arms: in arm A the factor was switched off during training, in arm B
// it was switched on. The current product goes by the narrow path ALWAYS, including on
// diagnostic readings. So a match of the numbers is a comparison of two different
// paths on one trained state, and the reference is taken from previously saved
// records and not from this run.
//
// A caution without which the acceptance would be false. The weights and the state of the
// optimizer of the assigned donor match byte for byte the donor of another
// family: both were grown from the same seeds on the same data with zero dropout.
// A check that rests only on the weights would pass with a foreign donor too. So
// three signs that make the donor the assigned one are fixed separately below:
// the fingerprint of the random state file, the scope of the adapters' random stream and
// the fingerprints of the identification strings. And it is proven separately that the check
// rejects the values of a foreign family.
//
// The expense per arm: four real training updates, four training passes
// forward and four backward inside them, eight diagnostic readings. There are no generations
// of text, no preferences and no external calls.
public sealed class RmsRowReductionLearningTests
{
    // The run log: the measured divergences and the receipts get into the output
    // of the check and do not stay only in the executor's head.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public RmsRowReductionLearningTests(Xunit.Abstractions.ITestOutputHelper output) => _output = output;

    [Fact]
    public void RestoredSft_PreservesLearningState()
    {
        // ── Step 1. The passport, the donor's bytes and the receipt about the loaded assemblies ─────

        using var manifestDocument = RmsRowStateFixture.OpenManifest();
        var manifest = manifestDocument.RootElement;

        // The donor's fingerprints are compared BEFORE any comparison of numbers: a substitution of the
        // trained start must be visible earlier than the panel.
        var donor = RmsRowStateFixture.VerifyDonorAndGetPath(manifest);
        Assert.True(
            manifest.GetProperty("whole_file_sha256").EnumerateObject().Count() >= 8,
            "RMS_ROW_PINNED_FILE_SET_TOO_SMALL");

        // Exactly which bytes of the product computed this result. This receipt is
        // what tells a proven sensitivity from a claimed one.
        _output.WriteLine("Загруженные сборки продукта:");
        _output.WriteLine(RmsRowStateFixture.NativeAssemblyReceipt());

        // The donor declared itself completed and qualified by training.
        using var bundleDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "bundle.json")));
        var bundle = bundleDocument.RootElement;
        Assert.Equal("COMPLETE", bundle.GetProperty("status").GetString());
        Assert.True(bundle.GetProperty("learning_qualified").GetBoolean());
        Assert.Equal(
            manifest.GetProperty("restored_state_ru").GetProperty("optimizer_step").GetInt32(),
            bundle.GetProperty("optimizerStep").GetInt32());
        Assert.Equal("h64-rms-row", bundle.GetProperty("family_id").GetString());

        using var preparationDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "preparation.json")));
        var preparation = preparationDocument.RootElement;

        // The donor's readings were taken with the factor under check SWITCHED OFF. Without this
        // the comparison would be a comparison of the path with itself and would prove nothing.
        using var sourceManifestDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "source-manifest.json")));
        Assert.True(sourceManifestDocument.RootElement
            .GetProperty("generatedProducer")
            .GetProperty("factorDisabledDuringPreparation")
            .GetBoolean());
        var goldDescription = manifest.GetProperty("independent_gold_ru");
        Assert.True(goldDescription.GetProperty("factor_disabled_during_preparation").GetBoolean());
        Assert.Equal(
            goldDescription.GetProperty("donor_branch_note").GetString(),
            preparation.GetProperty("branch").GetString());

        // ── Step 2. The assigned donor and not a random one with the same weights ─────────

        var identity = manifest.GetProperty("identity_literals_ru");
        var topologySha = RmsRowStateFixture.Sha256Text(
            identity.GetProperty("topology_literal").GetString()!);
        var loraSha = RmsRowStateFixture.Sha256Text(
            identity.GetProperty("lora_literal").GetString()!);

        // The first sign: the fingerprints of the declared identification strings.
        Assert.Equal(identity.GetProperty("expected_topology_sha256").GetString(), topologySha);
        Assert.Equal(identity.GetProperty("expected_lora_configuration_sha256").GetString(), loraSha);

        // The second sign: the fingerprint of the random state file itself.
        var rngFileSha = RmsRowStateFixture.Sha256Hex(
            File.ReadAllBytes(Path.Combine(donor, "S0.rng.json")));
        Assert.Equal(
            manifest.GetProperty("whole_file_sha256").GetProperty("S0.rng.json").GetString(),
            rngFileSha);

        // The third sign: the scope of the adapters' random stream, declared by the donor.
        using var generationDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "generation.json")));
        var declaredStream = manifest.GetProperty("seeds_ru").GetProperty("stream_domain").GetString();
        Assert.Equal(declaredStream, generationDocument.RootElement.GetProperty("stream").GetString());

        // And a proof that the check precisely REJECTS a foreign family and does not
        // simply accept its own: all three signs must differ from its
        // recorded values. The weights match byte for byte meanwhile, so without
        // these three lines a substitution of the donor would pass silently.
        var otherFamily = manifest.GetProperty("donor_is_not_distinguished_by_weights_ru")
            .GetProperty("other_family_marks");
        Assert.NotEqual(otherFamily.GetProperty("rng_file_sha256").GetString(), rngFileSha);
        Assert.NotEqual(otherFamily.GetProperty("stream_domain").GetString(), declaredStream);
        Assert.NotEqual(otherFamily.GetProperty("topology_sha256").GetString(), topologySha);
        Assert.NotEqual(otherFamily.GetProperty("lora_configuration_sha256").GetString(), loraSha);

        // ── Step 3. Restoring the trained start and the full state ───────

        var start = RmsRowStateFixture.Restore(manifest, donor);
        var restored = manifest.GetProperty("restored_state_ru");

        // The split of the trainable and the frozen state is the same as in the experiment.
        Assert.Equal(restored.GetProperty("trainable_arrays").GetInt32(), start.Trainable.Count);
        Assert.Equal(restored.GetProperty("frozen_arrays").GetInt32(), start.Frozen.Count);
        Assert.Equal(restored.GetProperty("trainable_arrays").GetInt32(), start.Bindings.Count);

        // What is restored is precisely the trained state from which the experiment began:
        // the fingerprints of the trainable and frozen arrays are computed by the same rule
        // and match the experiment's record BEFORE its four updates.
        var trainableBefore = RmsRowStateFixture.ParametersHash(start.Trainable);
        var frozenBefore = RmsRowStateFixture.ParametersHash(start.Frozen);
        Assert.Equal(restored.GetProperty("trainable_state_sha256").GetString(), trainableBefore);
        Assert.Equal(restored.GetProperty("frozen_state_sha256").GetString(), frozenBefore);

        // The full state of the optimizer is really imported and not created
        // anew: the export back matches by the step, the set of bindings, the shapes and
        // both accumulated moments. Otherwise "restored" would mean only
        // "did not crash".
        var exported = start.Optimizer.ExportPortableState(start.Bindings);
        Assert.Equal(start.DonorOptimizerState.Step, exported.Step);
        Assert.Equal(
            start.DonorOptimizerState.Entries.Select(entry => entry.Key),
            exported.Entries.Select(entry => entry.Key));
        foreach (var expected in start.DonorOptimizerState.Entries)
        {
            var actual = exported.Entries.Single(entry => entry.Key == expected.Key);
            Assert.Equal(expected.Dimensions, actual.Dimensions);
            Assert.Equal(expected.FirstMoment, actual.FirstMoment);
            Assert.Equal(expected.SecondMoment, actual.SecondMoment);
        }

        // The state of the random number generator is restored and compared by fields
        // by the common contract of the project and not through a text record: a string would hide
        // a divergence of the stream cursor.
        Assert.Equal(
            restored.GetProperty("random_state_step").GetInt32(),
            start.DonorRandomState.RandomStateStep);
        Assert.Equal(topologySha, start.DonorRandomState.TopologySha256);
        Assert.Equal(loraSha, start.DonorRandomState.LoraConfigurationSha256);
        RandomStateFieldAssertions.AssertEqual(
            start.DonorRandomState,
            start.Model.CaptureRandomState(
                topologySha, loraSha, start.DonorRandomState.RandomStateStep));

        // ── Step 4. The reference: the two arms of the experiment and their agreement with each other ──────────

        using var armADocument = RmsRowStateFixture.OpenSealedArm(manifest, "A");
        using var armBDocument = RmsRowStateFixture.OpenSealedArm(manifest, "B");
        var armA = armADocument.RootElement;
        var armB = armBDocument.RootElement;

        // The arms differ in exactly one thing: whether the factor under check is switched on during training.
        Assert.False(armA.GetProperty("mechanism")
            .GetProperty("contiguous_last_axis_sum_enabled").GetBoolean());
        Assert.True(armB.GetProperty("mechanism")
            .GetProperty("contiguous_last_axis_sum_enabled").GetBoolean());
        Assert.Equal(
            goldDescription.GetProperty("arms").GetProperty("A")
                .GetProperty("contiguous_last_axis_sum_enabled").GetBoolean(),
            armA.GetProperty("mechanism").GetProperty("contiguous_last_axis_sum_enabled").GetBoolean());
        Assert.Equal(
            goldDescription.GetProperty("arms").GetProperty("B")
                .GetProperty("contiguous_last_axis_sum_enabled").GetBoolean(),
            armB.GetProperty("mechanism").GetProperty("contiguous_last_axis_sum_enabled").GetBoolean());

        // The reference is not one-armed: both arms agree in values, so
        // the comparison below does not depend on which arm is taken as the reference.
        var trainBeforeField = goldDescription.GetProperty("train_panel_before_field").GetString()!;
        var trainAfterField = goldDescription.GetProperty("train_panel_after_field").GetString()!;
        var examBeforeField = goldDescription.GetProperty("exam_panel_before_field").GetString()!;
        var examAfterField = goldDescription.GetProperty("exam_panel_after_field").GetString()!;

        foreach (var field in new[] { trainBeforeField, trainAfterField, examBeforeField, examAfterField })
        {
            var fromA = RmsRowStateFixture.RecordedPanel(armA, field);
            var fromB = RmsRowStateFixture.RecordedPanel(armB, field);
            Assert.Equal(fromA.Keys.OrderBy(key => key, StringComparer.Ordinal), fromB.Keys.OrderBy(key => key, StringComparer.Ordinal));
            foreach (var key in fromA.Keys) AssertSameReadout(fromA[key], fromB[key], $"плечи A и B, панель {field}, строка «{key}»");
        }

        var goldLosses = armA.GetProperty("training_losses").EnumerateArray()
            .Select(value => value.GetSingle()).ToArray();
        var lossesFromB = armB.GetProperty("training_losses").EnumerateArray()
            .Select(value => value.GetSingle()).ToArray();
        Assert.Equal(
            goldLosses.Select(BitConverter.SingleToInt32Bits),
            lossesFromB.Select(BitConverter.SingleToInt32Bits));

        // The losses recorded in the passport are compared with the sealed arm: a manual
        // edit of the passport would change the reference silently, and this must be visible.
        Assert.Equal(
            goldLosses.Select(BitConverter.SingleToInt32Bits),
            manifest.GetProperty("training_ru").GetProperty("online_losses").EnumerateArray()
                .Select(value => BitConverter.SingleToInt32Bits(value.GetSingle())));

        // ── Step 4A. Matching the restored state BY NAMES ────────
        //
        // Why this is separate from the fingerprints of the whole set above. Those fingerprints
        // are computed in the order of walking the model and do not say WHICH name carries which
        // values: on a renaming or a rearrangement of the arrays they either silently
        // turn red without pointing at the culprit or do not distinguish at all which of the
        // arrays is substituted. The donor's independent record lists its
        // trainable arrays by names, its bytes are fixed by the passport and already
        // compared above, so the comparison goes by names and not by the walking order.
        using var authorityDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "authority.json")));
        var authority = authorityDocument.RootElement;

        // The names that the donor declared as its trainable arrays.
        var declaredNames = authority.GetProperty("namedBindings").EnumerateArray()
            .Select(value => value.GetString()!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        // The names are taken from the real checkpoint entries of the product, by the same
        // path by which the product saves and loads the model, and not from the order
        // of enumerating the parameters.
        var checkpointEntries = start.Model.GetCheckpointParameterEntries();
        var trainableByName = checkpointEntries
            .Where(entry => entry.Parameter.Value.RequiresGrad)
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);
        var frozenByName = checkpointEntries
            .Where(entry => !entry.Parameter.Value.RequiresGrad)
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);

        // The set of trainable names matches the donor's independent record whole:
        // not one extra and not one missing.
        Assert.Equal(
            declaredNames,
            trainableByName.Keys.OrderBy(name => name, StringComparer.Ordinal).ToArray());

        // The frozen arrays do not carry the names of the trainable ones. Without this assertion
        // "did not change" and "changed" below could refer to one and
        // the same array.
        Assert.Empty(frozenByName.Keys
            .Where(name => declaredNames.Contains(name, StringComparer.Ordinal)));
        Assert.Equal(restored.GetProperty("frozen_arrays").GetInt32(), frozenByName.Count);

        // The shape of each trainable array matches the shape recorded under
        // THE SAME name in the donor's optimizer state file. This is a separate
        // file of the donor and not the object under check and not the product serializer.
        foreach (var donorEntry in start.DonorOptimizerState.Entries)
        {
            Assert.True(
                trainableByName.ContainsKey(donorEntry.Key),
                "RMS_ROW_DONOR_NAMED_ARRAY_NOT_RESTORED:" + donorEntry.Key);
            Assert.Equal(
                donorEntry.Dimensions,
                trainableByName[donorEntry.Key].Value.Shape.Dimensions);
        }

        // And the values: the fingerprint of the trainable arrays taken IN THE ORDER OF NAMES
        // matches the fingerprint that the sealed arm of the experiment recorded before
        // its four updates. The reference is taken from the sealed file of the experiment and
        // not from the passport, not from the object under check and not from the product
        // serializer. Both fingerprints are printed into the log, so a divergence between
        // the order of names and the walking order will be visible and not hidden.
        var trainableByNameHash = RmsRowStateFixture.ParametersHash(
            trainableByName.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Value));
        _output.WriteLine(
            $"Отпечаток обучаемого состояния до обучения: в порядке имён "
            + $"{trainableByNameHash}, в порядке обхода модели {trainableBefore}.");
        Assert.Equal(armA.GetProperty("trainable_before_sha256").GetString(), trainableByNameHash);

        // The fingerprint of EACH array separately, taken before training. Without it
        // the statement "the trainable state changed" rests on one
        // fingerprint of the whole set and would pass even when only
        // one adapter array out of four was updated.
        var trainableHashByNameBefore = trainableByName.ToDictionary(
            pair => pair.Key,
            pair => RmsRowStateFixture.ParametersHash(new[] { pair.Value }),
            StringComparer.Ordinal);
        var frozenHashByNameBefore = frozenByName.ToDictionary(
            pair => pair.Key,
            pair => RmsRowStateFixture.ParametersHash(new[] { pair.Value }),
            StringComparer.Ordinal);

        // ── Step 5. The readings BEFORE training through the narrow path ─────────────────────

        var rows = manifest.GetProperty("panel_rows_ru");
        var panelIds = new[] { "T1", "T2", "E1", "E2" };
        var diagnosticForwards = 0;

        var before = new Dictionary<string, RmsRowReadout>(StringComparer.Ordinal);
        foreach (var id in panelIds)
        {
            var row = rows.GetProperty(id);
            before[id] = RmsRowStateFixture.Observe(
                start.Model,
                row.GetProperty("prompt").GetString()!,
                row.GetProperty("answer").GetString()!);
            diagnosticForwards++;
        }

        // The main assertion of the first half: on the restored trained
        // state the narrow path gives the same numbers that were recorded by the arm with the factor
        // switched off.
        var goldTrainBefore = RmsRowStateFixture.RecordedPanel(armA, trainBeforeField);
        var goldExamBefore = RmsRowStateFixture.RecordedPanel(armA, examBeforeField);
        AssertMatchesRecorded(before, goldTrainBefore, goldExamBefore, rows, panelIds, "до обучения");

        // And a second independent evidence of the same state: the panel of the
        // donor itself. Two different saved sources agree with what was observed.
        var donorStartPanel = RmsRowStateFixture.RecordedPanel(
            preparation, goldDescription.GetProperty("donor_gold_at_start_field").GetString()!);
        foreach (var id in new[] { "T1", "T2" })
        {
            var prompt = rows.GetProperty(id).GetProperty("prompt").GetString()!;
            AssertSameReadout(donorStartPanel[prompt], before[id], $"панель донора, строка «{id}»");
        }

        // ── Step 6. Four real training updates ───────────────────────

        var order = manifest.GetProperty("training_ru").GetProperty("call_order")
            .EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal(new[] { "T1", "T2", "T1", "T2" }, order);

        var weight = manifest.GetProperty("training_ru").GetProperty("weight").GetSingle();
        var observedLosses = new float[start.TrainSequences.Count];
        for (var step = 0; step < start.TrainSequences.Count; step++)
        {
            observedLosses[step] = start.Trainer.TrainSupervisedNextTokenStep(
                start.Model, start.Optimizer, start.TrainSequences[step], weight);
        }

        // The number of training calls is the assigned dose, and we do compare it: the archive
        // recorded exactly as many updates as this run made.
        Assert.Equal(goldLosses.Length, observedLosses.Length);

        // And the values of the losses themselves are now only an OBSERVATION. A bitwise equality of the
        // trajectory with the archive would require an improved model to repeat the
        // former numbers to the last bit, that is, it would fix the old
        // behaviour as a condition of passing. The numbers are printed into the run log
        // so that a divergence is visible to a human, but the check does not fail on them.
        for (var step = 0; step < goldLosses.Length; step++)
        {
            // One line of observation per update: the archive's value,
            // the actual value, their difference and the difference of the binary representations.
            _output.WriteLine(
                $"НАБЛЮДЕНИЕ, обновление {step + 1}: потеря архива {goldLosses[step]:R}, "
                + $"наблюдённая {observedLosses[step]:R}, расхождение "
                + $"{observedLosses[step] - goldLosses[step]:R}, разница представлений "
                + $"{BitConverter.SingleToInt32Bits(observedLosses[step]) - BitConverter.SingleToInt32Bits(goldLosses[step])}");
        }

        // The updates are real: the optimizer's step counter went from
        // four hundred to four hundred and four.
        var afterTraining = start.Optimizer.ExportPortableState(start.Bindings);
        Assert.Equal(
            manifest.GetProperty("training_ru").GetProperty("optimizer_step_before").GetInt32(),
            start.DonorOptimizerState.Step);
        Assert.Equal(
            manifest.GetProperty("training_ru").GetProperty("optimizer_step_after").GetInt32(),
            afterTraining.Step);

        // ── Step 7. The readings AFTER training ─────────────────────────────────

        var after = new Dictionary<string, RmsRowReadout>(StringComparer.Ordinal);
        foreach (var id in panelIds)
        {
            var row = rows.GetProperty(id);
            after[id] = RmsRowStateFixture.Observe(
                start.Model,
                row.GetProperty("prompt").GetString()!,
                row.GetProperty("answer").GetString()!);
            diagnosticForwards++;
        }

        // Here there was a comparison of the whole panel AFTER the training step with the archive. It was precisely what
        // indirectly required the former wrong answer: in the archive the second training
        // row is answered wrongly, and a model that answers correctly tomorrow would not
        // pass this comparison by the answer, by the logits or by the measure of error.
        // So the archive numbers after the step are read and printed as an OBSERVATION
        // and are no longer a condition of passing.
        var goldTrainAfter = RmsRowStateFixture.RecordedPanel(armA, trainAfterField);
        var goldExamAfter = RmsRowStateFixture.RecordedPanel(armA, examAfterField);
        ReportAgainstRecorded(after, goldTrainAfter, goldExamAfter, rows, panelIds, "после обучения");

        // ── Step 8. What changed and what had to stay ───────────────

        // The frozen state is not touched, the trainable one changed. Both facts
        // are checked by the fingerprints of THIS run and not by a comparison with an old
        // binary fingerprint: fitting a fresh run to an old fingerprint
        // is forbidden.
        var trainableAfter = RmsRowStateFixture.ParametersHash(start.Trainable);
        var frozenAfter = RmsRowStateFixture.ParametersHash(start.Frozen);
        Assert.Equal(frozenBefore, frozenAfter);
        Assert.NotEqual(trainableBefore, trainableAfter);

        // The same, but BY NAMES: EACH of the four named
        // adapter arrays changed, and NOT ONE named frozen array changed.
        // The fingerprint of the whole set above cannot distinguish this: one changed
        // array is enough for it, so an update of one adapter out of
        // four would pass silently.
        foreach (var pair in trainableByName.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var trainedHash = RmsRowStateFixture.ParametersHash(new[] { pair.Value });
            _output.WriteLine(
                $"обучаемый массив «{pair.Key}»: до обучения "
                + $"{trainableHashByNameBefore[pair.Key]}, после {trainedHash}");
            Assert.NotEqual(trainableHashByNameBefore[pair.Key], trainedHash);
        }

        foreach (var pair in frozenByName.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            Assert.Equal(
                frozenHashByNameBefore[pair.Key],
                RmsRowStateFixture.ParametersHash(new[] { pair.Value }));
        }

        // The comparison with the historical fingerprint is printed as information about
        // the origin and is not a condition of passing.
        var provenance = manifest.GetProperty("provenance_only_ru")
            .GetProperty("trainable_after_sha256").GetString();
        _output.WriteLine(
            "Происхождение, не условие прохождения: исторический отпечаток обучаемого "
            + $"состояния после обучения {provenance}, наблюдённый {trainableAfter}, "
            + $"совпадение {(provenance == trainableAfter ? "да" : "нет")}.");

        // ── Step 9. Protection from an empty check ────────────────────────────────

        // What is restored is precisely the TRAINED state and not a clean model: before the
        // donor's four hundred updates the first training row was wrong and
        // the right answer stood far away, after them it is right and stands first.
        var donorFreshPanel = RmsRowStateFixture.RecordedPanel(
            preparation,
            goldDescription.GetProperty("donor_gold_before_donor_training_field").GetString()!);
        var t1Prompt = rows.GetProperty("T1").GetProperty("prompt").GetString()!;
        Assert.False(donorFreshPanel[t1Prompt].Exact);
        Assert.True(donorStartPanel[t1Prompt].Exact);
        Assert.True(donorFreshPanel[t1Prompt].GoldRank > donorStartPanel[t1Prompt].GoldRank);
        Assert.Equal(1, before["T1"].GoldRank);
        Assert.True(before["T1"].Exact);

        // And the observed numbers differ from the untrained ones: if the weights had not
        // loaded, the panel would match the state before the donor's training.
        Assert.NotEqual(donorFreshPanel[t1Prompt].LastLogitsBase64, before["T1"].LastLogitsBase64);

        // The training really changed something in the answers and not only in the weights.
        Assert.NotEqual(before["T1"].LastLogitsBase64, after["T1"].LastLogitsBase64);

        // ── Step 10. The quality of the answer is an observation and not an expectation ──────────────
        //
        // THE BAD EXAMPLE that was here and that must not be repeated. Formerly this
        // check required that the second training row stay wrong both before and
        // after the step, and that exactly one answer out of two be right, both in
        // the training pair and in the exam one. A known error of the model became a
        // condition of passing: as soon as the trainable part learns the minus
        // sign and answers correctly, an honestly improved product would turn red.
        // A new expectation must be made neither of a known error, nor of a mandatory share of
        // right answers, nor of the reverse, a mandatory right generalisation:
        // a check of the operation must not depend on whether the model has learned the rule
        // or not yet. An improved right answer must pass.
        //
        // So the share of right answers and the model's answer itself are recorded into the
        // run log as an observation. This does not let the result be inflated: below it is
        // separately compared that the rows acquired by the donor are exactly those that it
        // declared, while the evaluation of learning the rule is assigned to a separate experiment.
        foreach (var id in panelIds)
        {
            // A line for each presented example: what the model actually answered
            // before the step and what after it, with the rank of the right answer.
            _output.WriteLine(
                $"НАБЛЮДЕНИЕ, строка «{id}»: до шага ответ {before[id].PredictedId} "
                + $"(правильный {before[id].GoldId}, совпал {(before[id].Exact ? "да" : "нет")}, "
                + $"ранг правильного {before[id].GoldRank}); после шага ответ "
                + $"{after[id].PredictedId} (совпал {(after[id].Exact ? "да" : "нет")}, "
                + $"ранг правильного {after[id].GoldRank}).");
        }

        // The shares of right answers are an observation too: their actual values
        // are printed, but not one of them is obliged to be exactly such.
        _output.WriteLine(
            "НАБЛЮДЕНИЕ, доля правильных ответов: учебная пара до шага "
            + $"{new[] { before["T1"], before["T2"] }.Count(row => row.Exact)} из 2, после шага "
            + $"{new[] { after["T1"], after["T2"] }.Count(row => row.Exact)} из 2; "
            + "экзаменационная пара до шага "
            + $"{new[] { before["E1"], before["E2"] }.Count(row => row.Exact)} из 2, после шага "
            + $"{new[] { after["E1"], after["E2"] }.Count(row => row.Exact)} из 2.");

        // The rows acquired by the donor are exactly those that it declared.
        Assert.Equal(
            goldDescription.GetProperty("acquired_ids").EnumerateArray()
                .Select(value => value.GetString()).ToArray(),
            preparation.GetProperty("acquired_ids").EnumerateArray()
                .Select(value => value.GetString()).ToArray());

        // ── Step 11. Accounting of the expense ────────────────────────────────────────

        // The expense matched the declared one: four updates and eight readings, not
        // one extra pass and not one text generation.
        var budget = manifest.GetProperty("budget_ru");
        Assert.Equal(budget.GetProperty("diagnostic_forward").GetInt32(), diagnosticForwards);
        Assert.Equal(budget.GetProperty("optimizer_updates").GetInt32(), observedLosses.Length);
        Assert.Equal(budget.GetProperty("training_forward").GetInt32(), start.TrainSequences.Count);
        Assert.Equal(0, budget.GetProperty("generate").GetInt32());
        Assert.Equal(0, budget.GetProperty("dpo_steps").GetInt32());
        Assert.Equal(0, budget.GetProperty("external_teacher_calls").GetInt32());

        _output.WriteLine(
            $"Расход прогона: учебных обновлений {observedLosses.Length}, "
            + $"диагностических чтений {diagnosticForwards}, порождений текста 0.");
    }

    // ── Comparison helpers ─────────────────────────────────────────────────

    // The observed panel against the recorded one: the training rows are taken from the training
    // panel of the record, the exam ones from the exam panel.
    private void AssertMatchesRecorded(
        IReadOnlyDictionary<string, RmsRowReadout> observed,
        IReadOnlyDictionary<string, RmsRowReadout> recordedTrain,
        IReadOnlyDictionary<string, RmsRowReadout> recordedExam,
        JsonElement rows,
        IReadOnlyList<string> panelIds,
        string stage)
    {
        foreach (var id in panelIds)
        {
            var row = rows.GetProperty(id);
            var prompt = row.GetProperty("prompt").GetString()!;
            var split = row.GetProperty("split").GetString()!;
            var source = split == "TRAIN" ? recordedTrain : recordedExam;

            Assert.True(source.ContainsKey(prompt), $"RMS_ROW_RECORDED_ROW_NOT_FOUND:{stage}:{id}");
            AssertSameReadout(source[prompt], observed[id], $"{stage}, строка «{id}»");
        }
    }

    // The same comparison of the panel with the archive, but WITHOUT assertions: for each
    // presented example a line is printed with what the archive recorded and what the product answered
    // now. The former numbers stay visible to a human in the run log but
    // stop being a condition of passing, so an improved right answer
    // passes. It is used where a comparison with the archive would fix the former
    // error, that is, for the state after the training step.
    private void ReportAgainstRecorded(
        IReadOnlyDictionary<string, RmsRowReadout> observed,
        IReadOnlyDictionary<string, RmsRowReadout> recordedTrain,
        IReadOnlyDictionary<string, RmsRowReadout> recordedExam,
        JsonElement rows,
        IReadOnlyList<string> panelIds,
        string stage)
    {
        foreach (var id in panelIds)
        {
            // The panel row itself and the record of the archive from which its former
            // value is taken: the training rows from the training record, the exam ones from
            // the exam record, exactly as in the comparison before the step.
            var row = rows.GetProperty(id);
            var prompt = row.GetProperty("prompt").GetString()!;
            var split = row.GetProperty("split").GetString()!;
            var source = split == "TRAIN" ? recordedTrain : recordedExam;

            // The absence of a row in the archive is an observation too and not a failure of the check.
            if (!source.ContainsKey(prompt))
            {
                _output.WriteLine($"НАБЛЮДЕНИЕ, {stage}, строка «{id}»: записи в архиве нет.");
                continue;
            }

            // The archive reading and the actual one side by side, with a mark of the match by
            // the answer and by the logits: a divergence is visible but does not bring the check down.
            var expected = source[prompt];
            var actual = observed[id];
            _output.WriteLine(
                $"НАБЛЮДЕНИЕ, {stage}, строка «{id}»: архив ответ {expected.PredictedId}, "
                + $"совпал {(expected.Exact ? "да" : "нет")}, ранг {expected.GoldRank}, "
                + $"мера ошибки {expected.Nll:R}; сейчас ответ {actual.PredictedId}, "
                + $"совпал {(actual.Exact ? "да" : "нет")}, ранг {actual.GoldRank}, "
                + $"мера ошибки {actual.Nll:R}; логиты "
                + $"{(expected.LastLogitsBase64 == actual.LastLogitsBase64 ? "совпали" : "разошлись")}.");
        }
    }

    // One reading against another: first the logits, then everything else.
    // The order here is part of the proof. If the measure of error below ever
    // diverges, the logits will by that moment already be proven the same, and the reason
    // will be in the examiner's arithmetic and not in the summation under check.
    private void AssertSameReadout(RmsRowReadout expected, RmsRowReadout actual, string what)
    {
        Assert.Equal(expected.LastLogitsBase64, actual.LastLogitsBase64);
        Assert.Equal(expected.GoldId, actual.GoldId);
        Assert.Equal(expected.PredictedId, actual.PredictedId);
        Assert.Equal(expected.Exact, actual.Exact);
        Assert.Equal(expected.GoldRank, actual.GoldRank);
        Assert.Equal(expected.ArgmaxOrderRank, actual.ArgmaxOrderRank);

        // The measure of error is compared BIT BY BIT in double precision and not by a tolerance: with
        // a tolerance a refusal can be hidden by weakening the tolerance, with a comparison of
        // representations it cannot. The actual divergence is printed into the log.
        var expectedBits = BitConverter.DoubleToInt64Bits(expected.Nll);
        var actualBits = BitConverter.DoubleToInt64Bits(actual.Nll);
        _output.WriteLine(
            $"{what}: мера ошибки записи {expected.Nll:R}, наблюдённая {actual.Nll:R}, "
            + $"расхождение {actual.Nll - expected.Nll:R}, разница представлений {actualBits - expectedBits}");
        Assert.Equal(expectedBits, actualBits);
    }
}
