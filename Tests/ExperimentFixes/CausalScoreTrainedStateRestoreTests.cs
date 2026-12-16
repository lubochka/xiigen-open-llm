// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LlmFromScratch.Tests;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

// Acceptance of the transfer "causal attention does not compute the forbidden half
// of the matrix" (the registry row at address R07, file row 203 of the registry of fixes
// by experiments; the measurement block at rows 629–643; the transfer card of the measured
// neural changes, the section on only causally visible scores).
//
// What is proven here, in human words. In causal attention a word
// may look only backwards. Therefore half of the score table, the one above
// the main diagonal, is at once replaced by the mask with minus infinity, and its
// values are never read. The narrow kernel computes only the visible cells.
//
// The level of the separate kernel is already covered by the neighbouring check: proven there are the bitwise
// equality of the visible cells to the full product, identical probabilities and
// context after the mask, identical gradients and a refusal on a rectangular block.
// Something ELSE is covered here, and it is exactly what the queue row names:
// restoring a real TRAINED initial state and the full state,
// and checking that on this trained state the narrow path gives the same answers.
//
// Where the independent reference comes from. The donor of the causal score family recorded the readings
// of its panel before training and after four hundred real updates. The deciding
// circumstance: it took them with the factor being checked SWITCHED OFF, that is,
// by the full product. The current product always goes by the narrow triangle. So
// a match of the numbers is a comparison of two different paths on one trained
// state, and the reference is taken from a previously saved source, not from this
// run.
//
// The expense: four diagnostic forward passes, zero backward ones, zero updates.
// This is a restore and a reading, not training.
public sealed class CausalScoreTrainedStateRestoreTests
{
    // The run log: the measured divergences get into the output of the check and do not
    // remain only in the executor's head.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public CausalScoreTrainedStateRestoreTests(Xunit.Abstractions.ITestOutputHelper output) => _output = output;

    // The strings over which the donor computed the fingerprints of the topology and of the adapter configuration.
    private const string TopologyLiteral = "CS01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "CS01|alpha8|dropout0|seed62002|frozen-transpose-probe-v1";

    // The construction seed and the adapter seed, and the scope of the donor's random stream.
    private const ulong ConstructionSeed = 62001UL;
    private const ulong LoraSeed = 62002UL;
    private const string StreamDomain = "frozen-transpose-probe-v1";

    // The donor performed exactly four hundred real updates.
    private const int DonorStep = 400;

    [Fact]
    public void RestoredTrainedStartReproducesTheRecordedPanelThroughTheTriangle()
    {
        // ── Step 1. The acceptance passport and the donor's bytes ────────────────────────────

        var manifestPath = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1",
            "CausalScoreTrainedStart01", "manifest.json");
        using var manifestDocument = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var manifest = manifestDocument.RootElement;

        // The donor lies in its place and is not duplicated into the tests: the trained
        // weights weigh three hundred and twenty kilobytes, there is no need to copy them.
        var donor = Path.Combine(
            RepositoryRoot(),
            manifest.GetProperty("donor_relative_path").GetString()!.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(Directory.Exists(donor), "DONOR_START_DIRECTORY_NOT_FOUND:" + donor);

        // Every donor file that is read is compared with a pinned fingerprint:
        // a silent substitution of the trained start must be visible.
        foreach (var pinned in manifest.GetProperty("whole_file_sha256").EnumerateObject())
        {
            var path = Path.Combine(donor, pinned.Name);
            Assert.True(File.Exists(path), "DONOR_FILE_NOT_FOUND:" + path);
            Assert.Equal(pinned.Value.GetString(), Sha256Hex(File.ReadAllBytes(path)));
        }

        // The donor declared itself completed and qualified by training.
        using var bundleDocument = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(donor, "bundle.json")));
        Assert.Equal("COMPLETE", bundleDocument.RootElement.GetProperty("status").GetString());
        Assert.True(bundleDocument.RootElement.GetProperty("learning_qualified").GetBoolean());
        Assert.Equal(DonorStep, bundleDocument.RootElement.GetProperty("optimizerStep").GetInt32());

        using var preparationDocument = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(donor, "preparation.json")));
        var preparation = preparationDocument.RootElement;

        // The donor's readings were taken with the factor being checked switched off: without this
        // the comparison would be a comparison of the path with itself and would prove nothing.
        using var sourceManifestDocument = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(donor, "source-manifest.json")));
        Assert.True(sourceManifestDocument.RootElement
            .GetProperty("generatedProducer")
            .GetProperty("factorDisabledDuringPreparation")
            .GetBoolean());
        Assert.True(manifest.GetProperty("independent_gold_ru")
            .GetProperty("factor_disabled_during_preparation").GetBoolean());

        // ── Step 2. Building exactly the same model as the donor's ──────────────

        // The deterministic seed covers only the constructor, as in the experiment's
        // host: after the weights are loaded no seeds are applied any more.
        LlmModel model;
        using (Initializers.UseDeterministicSeed(ConstructionSeed))
            model = new LlmModel(DonorConfig());
        var adapters = LoraApplicator.ApplySeeded(model, DonorLora(), LoraSeed, StreamDomain);

        // The four trainable adapter arrays and their real checkpoint keys.
        var checkpointEntries = model.GetCheckpointParameterEntries();
        var bindings = new List<AdamWParameterBinding>();
        foreach (var parameter in adapters.SelectMany(adapter => adapter.AdapterParameters.Select(pair => pair.Parameter)))
        {
            var entry = checkpointEntries.FirstOrDefault(candidate => ReferenceEquals(candidate.Parameter, parameter));
            Assert.NotNull(entry);
            bindings.Add(new AdamWParameterBinding(entry!.Key, parameter));
        }

        Assert.Equal(
            manifest.GetProperty("restored_state_ru").GetProperty("trainable_arrays").GetInt32(),
            bindings.Count);

        // ── Step 3. Restoring the trained weights and comparing all the arrays ─────

        using (var weights = new FileStream(
                   Path.Combine(donor, "S0.weights.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            weights.Position = 0;
            model.LoadCheckpoint(weights);
        }

        // ALL the named weights are compared: the key, the shape and the bits themselves. The matches
        // must be one-to-one, otherwise a part of the state would remain
        // unchecked and would silently differ.
        var expectedWeights = preparation.GetProperty("weight_state_snapshot")
            .GetProperty("entries").EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("key").GetString()!, entry => entry);
        var loadedWeights = model.GetCheckpointParameterEntries()
            .Select(entry => (
                entry.Key,
                Shape: entry.Parameter.Value.Shape.Dimensions,
                Bits: FloatBits(entry.Parameter.Value.Data)))
            .ToList();

        Assert.Equal(
            preparation.GetProperty("weight_state_snapshot").GetProperty("entry_count").GetInt32(),
            loadedWeights.Count);
        Assert.Equal(expectedWeights.Count, loadedWeights.Count);
        foreach (var weight in loadedWeights)
        {
            Assert.True(expectedWeights.TryGetValue(weight.Key, out var expected), "WEIGHT_KEY_NOT_IN_DONOR:" + weight.Key);
            Assert.Equal(
                expected.GetProperty("shape").EnumerateArray().Select(value => value.GetInt32()).ToArray(),
                weight.Shape);
            Assert.Equal(
                Convert.FromBase64String(expected.GetProperty("float_bits_base64").GetString()!),
                weight.Bits);
        }

        // The overall fingerprint of the whole named state is computed by the same rule
        // as at the donor and must match the recorded one.
        Assert.Equal(
            preparation.GetProperty("weight_state_snapshot").GetProperty("combined_sha256").GetString(),
            Sha256Hex(Encoding.UTF8.GetBytes(string.Join(
                "|",
                loadedWeights.Select(weight => weight.Key + ":" + Sha256Hex(weight.Bits))))));

        // ── Step 4. Restoring the full state: the optimizer and the generator ──

        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var savedOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Path.Combine(donor, "S0.optimizer.bin")));
        Assert.NotNull(savedOptimizer);
        // The step number equals four hundred: this is the trained state, not a clean one.
        Assert.Equal(DonorStep, savedOptimizer!.Step);
        Assert.True(optimizer.TryImportPortableState(bindings, savedOptimizer));

        // The reverse export must match by fields: the step, the set of bindings, the shapes and
        // both moments. Without this "restored" would mean only "did not crash".
        var exportedOptimizer = optimizer.ExportPortableState(bindings);
        Assert.Equal(savedOptimizer.Step, exportedOptimizer.Step);
        Assert.Equal(
            savedOptimizer.Entries.Select(entry => entry.Key),
            exportedOptimizer.Entries.Select(entry => entry.Key));
        foreach (var expected in savedOptimizer.Entries)
        {
            var actual = exportedOptimizer.Entries.Single(entry => entry.Key == expected.Key);
            Assert.Equal(expected.Dimensions, actual.Dimensions);
            Assert.Equal(expected.FirstMoment, actual.FirstMoment);
            Assert.Equal(expected.SecondMoment, actual.SecondMoment);
        }

        // The fingerprints of the topology and of the adapter configuration: they are compared both with the
        // donor's passport and with the fingerprints of the declared strings. This proves that the model
        // is assembled with precisely the structure under which the trained state was taken.
        var identity = manifest.GetProperty("identity_literals_ru");
        var topologySha = Sha256Hex(Encoding.UTF8.GetBytes(TopologyLiteral));
        var loraSha = Sha256Hex(Encoding.UTF8.GetBytes(LoraLiteral));
        Assert.Equal(identity.GetProperty("expected_topology_sha256").GetString(), topologySha);
        Assert.Equal(identity.GetProperty("expected_lora_configuration_sha256").GetString(), loraSha);

        var savedRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(donor, "S0.rng.json")));
        Assert.NotNull(savedRandom);
        Assert.Equal(DonorStep, savedRandom!.RandomStateStep);
        Assert.Equal(topologySha, savedRandom.TopologySha256);
        Assert.Equal(loraSha, savedRandom.LoraConfigurationSha256);

        model.RestoreRandomState(savedRandom, new LlmModelRandomStateIdentity(topologySha, loraSha));

        // The generator state is compared by the fields of the entries with the shared contract of the project,
        // not through a text form: the string would hide the divergence of a cursor.
        RandomStateFieldAssertions.AssertEqual(
            savedRandom,
            model.CaptureRandomState(topologySha, loraSha, DonorStep));

        // ── Step 5. Reading the panel through the narrow triangle ─────────────────────

        // The donor recorded its panel over the TRAINING rows; there are no exam readings
        // in it, and a reference must not be invented for them. Therefore the compared
        // rows are taken from the donor's panel itself, and its composition is pinned: if
        // the donor ever records a different set, the check will notice it and not
        // silently compare fewer rows.
        var goldAfter = Panel(preparation.GetProperty("s0_panel"));
        var goldBefore = Panel(preparation.GetProperty("w0_panel"));
        var comparedIds = goldAfter.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "T1", "T2" }, comparedIds);
        Assert.Equal(comparedIds, goldBefore.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray());

        // One diagnostic pass per row of the panel. The right answer
        // is not passed to the predictor: the examiner takes it already after the answer.
        var rows = manifest.GetProperty("panel_rows_ru");
        var observed = new Dictionary<string, PanelReadout>(StringComparer.Ordinal);
        foreach (var id in comparedIds)
        {
            var row = rows.GetProperty(id);
            observed[id] = Read(
                model,
                row.GetProperty("prompt").GetString()!,
                row.GetProperty("answer").GetString()![0],
                DonorConfig().VocabSize);
        }

        // The expense of reading equals the number of rows recorded by the donor and no more.
        Assert.Equal(
            manifest.GetProperty("budget_ru").GetProperty("forward").GetInt32(),
            observed.Count);

        // The main assertion: on the restored trained state the narrow
        // triangle gives the same numbers that the donor recorded with the full product.
        foreach (var id in comparedIds)
        {
            var expected = goldAfter[id];
            var actual = observed[id];

            Assert.Equal(expected.GoldId, actual.GoldId);
            Assert.Equal(expected.PredictedId, actual.PredictedId);
            Assert.Equal(expected.Exact, actual.Exact);
            Assert.Equal(expected.StrictRank, actual.StrictRank);
            Assert.Equal(expected.TieOrderedRank, actual.TieOrderedRank);

            // The logits are compared FIRST and bitwise, not approximately. The order
            // here is a part of the proof: if the error measure below ever diverges,
            // the logits are by that moment already proven identical, and the cause
            // will be in the examiner's arithmetic, not in the product.
            Assert.Equal(expected.LastLogitsBase64, actual.LastLogitsBase64);
            // The fingerprint of the logits of all positions: a mask error on an early row does not
            // have to be visible at the last position, so all of them are read.
            Assert.Equal(expected.AllLogitsSha256, actual.AllLogitsSha256);

            // The error measure is compared BITWISE in double precision, not with a tolerance.
            // This way agreeing the precision with the donor cannot be replaced by a weakening:
            // with any tolerance a refusal could be hidden, with a bitwise
            // comparison it cannot. The actual divergence is printed to the log.
            var expectedBits = BitConverter.DoubleToInt64Bits(expected.Nll);
            var actualBits = BitConverter.DoubleToInt64Bits(actual.Nll);
            _output.WriteLine(
                $"строка {id}: мера ошибки донора {expected.Nll:R}, наблюдённая {actual.Nll:R}, "
                + $"расхождение {actual.Nll - expected.Nll:R}, разница представлений {actualBits - expectedBits}");
            Assert.Equal(expectedBits, actualBits);
        }

        // ── Step 6. Protection from an empty check ────────────────────────────────

        // What is restored is precisely the TRAINED state, not a clean model: before
        // training the first training row was wrong and the right answer stood
        // in the two hundred and twenty-ninth place, after training it is right and first.
        Assert.False(goldBefore["T1"].Exact);
        Assert.True(goldAfter["T1"].Exact);
        Assert.True(goldBefore["T1"].StrictRank > goldAfter["T1"].StrictRank);
        Assert.Equal(1, observed["T1"].StrictRank);
        Assert.True(observed["T1"].Exact);
        // And the observed numbers differ from the untrained ones: if the weights had not
        // loaded, the panel would match the state before training.
        Assert.NotEqual(goldBefore["T1"].LastLogitsBase64, observed["T1"].LastLogitsBase64);

        // The donor's exam rows stay as they are and are not declared
        // a success: one training row is learned, this is not a general rule of the sign.
        Assert.Equal(
            manifest.GetProperty("independent_gold_ru").GetProperty("acquired_ids")
                .EnumerateArray().Select(value => value.GetString()).ToArray(),
            preparation.GetProperty("acquired_ids").EnumerateArray().Select(value => value.GetString()).ToArray());

        // ── Step 7. The rectangular path of the past cache is not taken over by the triangle ──

        // The queue row directly forbids changing the rectangular path. The narrow kernel
        // must refuse a block where there are more keys of the past than queries:
        // there the main diagonal is no longer the boundary of visibility, and such a block stays
        // on the former full product.
        var square = Spread(1, 2, 4, 4, seed: 0);
        var pastKeys = TensorOps.Transpose(Spread(1, 2, 6, 4, seed: 5), -2, -1);
        Assert.Throws<ArgumentException>(() => TensorOps.CausalScores(square, pastKeys));
    }

    // The four real names of the trainable adapter arrays, derived by hand from
    // the donor's structure: one layer, low-rank adapters on the query and
    // value projections, each with an input and an output matrix. These names are written here
    // as expected constants, not read from the object being checked.
    private static readonly string[] ExpectedAdapterKeys =
    [
        "lora.block_0000.q_proj.lora_a",
        "lora.block_0000.q_proj.lora_b",
        "lora.block_0000.v_proj.lora_a",
        "lora.block_0000.v_proj.lora_b",
    ];

    // The expected shapes of the same four arrays, derived by hand from the structure
    // of the donor: hidden dimension 64, rank 4, and for the value projection the output equals
    // two key heads of sixteen each, that is, 32. The element counts 256, 256,
    // 256 and 128 follow from these shapes and are checked separately.
    private static readonly Dictionary<string, int[]> ExpectedAdapterShapes = new(StringComparer.Ordinal)
    {
        ["lora.block_0000.q_proj.lora_a"] = [4, 64],
        ["lora.block_0000.q_proj.lora_b"] = [64, 4],
        ["lora.block_0000.v_proj.lora_a"] = [4, 64],
        ["lora.block_0000.v_proj.lora_b"] = [32, 4],
    };

    // This check closes the second half of the work named by the queue:
    // restoring the FULL state, not only the weights.
    //
    // What is proven here, in human words. The neighbouring check above reads
    // the donor's panel and proves that on the restored weights the narrow triangle
    // gives the same numbers. But the "full state" is also the optimizer moments and
    // the number of its step. The former check compared them only with themselves: what was
    // exported was loaded from one and the same binary file. Such a comparison
    // would not have noticed that the state is laid out not by the real parameter names but
    // by the order of walking. Here the expected is taken from ANOTHER, previously recorded
    // source, the donor's preparation readings, and is compared BY NAME.
    //
    // The second part being closed is the typed check, assigned by the contract,
    // of the full checkpoint against an explicitly declared adapter structure. Earlier
    // the weights were loaded without it, that is, nobody compared the declared structure.
    //
    // The expense: zero forward passes, zero backward ones, zero optimizer updates.
    // This is a reading and a restore, not training.
    [Fact]
    public void RestoredFullStateMatchesTheDonorIndependentRecordByParameterName()
    {
        // ── Step 1. The passport and the donor's bytes under the same pinned fingerprints ──

        var manifestPath = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1",
            "CausalScoreTrainedStart01", "manifest.json");
        using var manifestDocument = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var manifest = manifestDocument.RootElement;

        // The donor is read from its place: the trained weights are not copied into the check.
        var donor = Path.Combine(
            RepositoryRoot(),
            manifest.GetProperty("donor_relative_path").GetString()!.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(Directory.Exists(donor), "DONOR_START_DIRECTORY_NOT_FOUND:" + donor);

        // A silent substitution of the donor must be visible to this check too.
        foreach (var pinned in manifest.GetProperty("whole_file_sha256").EnumerateObject())
        {
            var path = Path.Combine(donor, pinned.Name);
            Assert.True(File.Exists(path), "DONOR_FILE_NOT_FOUND:" + path);
            Assert.Equal(pinned.Value.GetString(), Sha256Hex(File.ReadAllBytes(path)));
        }

        // ── Step 2. The assigned typed check of the full checkpoint ──

        // The declared adapter structure is taken from the constants derived by hand:
        // rank four and exactly two targets, the query and the value projections.
        var declaredTopology = new FullCheckpointLoraTopology(4, ["q_proj", "v_proj"]);
        var weightBytes = File.ReadAllBytes(Path.Combine(donor, "S0.weights.bin"));

        using (var admissionStream = new MemoryStream(weightBytes, writable: false))
        {
            // The real product path of accepting an artifact: it compares the number of entries,
            // their names, the shapes, the finiteness of the values and the exact end of the file.
            var admitted = LlmModel.ValidateFullCheckpointArtifact(
                admissionStream, DonorConfig(), declaredTopology, admissionStream.Length);
            Assert.True(admitted.IsSuccess, admitted.ErrorCode + ": " + admitted.ErrorMessage);
            Assert.True(admitted.Value);
            // The stream must be read exactly to the end: an extra tail would mean
            // that nobody compared a part of the artifact.
            Assert.Equal(admissionStream.Length, admissionStream.Position);
        }

        // Two negative controls: without them "green" would mean nothing, because
        // a check that accepts any structure does not check the structure.
        using (var wrongRankStream = new MemoryStream(weightBytes, writable: false))
        {
            // A different rank must be rejected precisely by a shape mismatch.
            var wrongRank = LlmModel.ValidateFullCheckpointArtifact(
                wrongRankStream, DonorConfig(), new FullCheckpointLoraTopology(3, ["q_proj", "v_proj"]),
                wrongRankStream.Length);
            Assert.False(wrongRank.IsSuccess);
            Assert.Equal("LLM_CHECKPOINT_PARAMETER_SHAPE_MISMATCH", wrongRank.ErrorCode);
        }

        using (var wrongTargetsStream = new MemoryStream(weightBytes, writable: false))
        {
            // Different adapter targets must be rejected by a name mismatch.
            var wrongTargets = LlmModel.ValidateFullCheckpointArtifact(
                wrongTargetsStream, DonorConfig(), new FullCheckpointLoraTopology(4, ["k_proj", "o_proj"]),
                wrongTargetsStream.Length);
            Assert.False(wrongTargets.IsSuccess);
            Assert.Equal("LLM_CHECKPOINT_PARAMETER_KEY_MISMATCH", wrongTargets.ErrorCode);
        }

        // ── Step 3. The same donor model and the bindings by real names ──────────

        // The deterministic seed covers only the constructor, as in the experiment's host.
        LlmModel model;
        using (Initializers.UseDeterministicSeed(ConstructionSeed))
            model = new LlmModel(DonorConfig());
        var adapters = LoraApplicator.ApplySeeded(model, DonorLora(), LoraSeed, StreamDomain);

        // The binding "real checkpoint key / trainable array". The key is taken
        // from the model, but the expected SET of keys is set by hand above.
        var checkpointEntries = model.GetCheckpointParameterEntries();
        var bindings = new List<AdamWParameterBinding>();
        foreach (var parameter in adapters.SelectMany(adapter => adapter.AdapterParameters.Select(pair => pair.Parameter)))
        {
            var entry = checkpointEntries.FirstOrDefault(candidate => ReferenceEquals(candidate.Parameter, parameter));
            Assert.NotNull(entry);
            bindings.Add(new AdamWParameterBinding(entry!.Key, parameter));
        }

        // The set of bound names must match the expected set derived by hand.
        Assert.Equal(
            ExpectedAdapterKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            bindings.Select(binding => binding.Key).OrderBy(key => key, StringComparer.Ordinal).ToArray());
        Assert.Equal(ExpectedAdapterKeys.Length, bindings.Count);

        // The trained weights are loaded by the same product path as in the neighbouring check.
        using (var weights = new MemoryStream(weightBytes, writable: false))
            model.LoadCheckpoint(weights);

        // ── Step 4. The independent reference of the full optimizer state ─────────

        // The donor's preparation readings are ANOTHER source, recorded before this acceptance.
        // That is exactly why a comparison with it is a comparison, not a tautology.
        using var preparationDocument = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(donor, "preparation.json")));
        var preparation = preparationDocument.RootElement;
        var goldOptimizer = preparation.GetProperty("optimizer_state");

        // The step number equals four hundred in the constant derived by hand and must
        // match the independent record: the donor performed four hundred updates.
        Assert.Equal(DonorStep, goldOptimizer.GetProperty("step").GetInt32());
        Assert.Equal(DonorStep, preparation.GetProperty("completed_updates").GetInt32());

        // The independent reference is laid out by the NAME of the parameter, not by position.
        var goldByName = goldOptimizer.GetProperty("entries").EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("key").GetString()!, entry => entry, StringComparer.Ordinal);
        Assert.Equal(
            ExpectedAdapterKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            goldByName.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray());

        // The restore goes by the real product path: parsing the portable
        // state and entering it into the optimizer by the bindings.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var savedOptimizer = AdamWPortableState.FromBytes(File.ReadAllBytes(Path.Combine(donor, "S0.optimizer.bin")));
        Assert.NotNull(savedOptimizer);
        Assert.True(optimizer.TryImportPortableState(bindings, savedOptimizer!));

        // The export is compared with the independent reference BY NAME: the step, the shape and both
        // moments bitwise. There is deliberately no tolerance here: with a tolerance a refusal could
        // be hidden, with a bitwise comparison it cannot.
        var exported = optimizer.ExportPortableState(bindings);
        Assert.Equal(DonorStep, exported.Step);
        Assert.Equal(ExpectedAdapterKeys.Length, exported.Entries.Count);

        foreach (var entry in exported.Entries)
        {
            Assert.True(goldByName.TryGetValue(entry.Key, out var gold), "OPTIMIZER_KEY_NOT_IN_DONOR_RECORD:" + entry.Key);

            // The shape is compared both with the constant derived by hand and with the independent record.
            Assert.Equal(ExpectedAdapterShapes[entry.Key], entry.Dimensions);
            Assert.Equal(
                gold.GetProperty("dimensions").EnumerateArray().Select(value => value.GetInt32()).ToArray(),
                entry.Dimensions);

            // The number of elements must follow from the shape: otherwise a part of the state
            // would remain uncompared and would silently differ.
            var expectedCount = ExpectedAdapterShapes[entry.Key][0] * ExpectedAdapterShapes[entry.Key][1];
            Assert.Equal(expectedCount, entry.FirstMoment.Count);
            Assert.Equal(expectedCount, entry.SecondMoment.Count);

            // Both moments are compared bitwise against the bytes recorded by the donor.
            Assert.Equal(
                Convert.FromBase64String(gold.GetProperty("first_moment_bits_base64").GetString()!),
                FloatBits(entry.FirstMoment));
            Assert.Equal(
                Convert.FromBase64String(gold.GetProperty("second_moment_bits_base64").GetString()!),
                FloatBits(entry.SecondMoment));
        }

        // ── Step 5. The control "by name, not by the order of walking" ───────────────

        // If the restore lays out the state by order and not by name, then
        // with a reversed order of bindings the moments will land on foreign parameters. Then
        // the export in the original order will diverge from the independent reference, and for
        // the value projection even the length will diverge: 128 elements against 256.
        var permutedBindings = bindings.AsEnumerable().Reverse().ToList();
        Assert.NotEqual(
            bindings.Select(binding => binding.Key).ToArray(),
            permutedBindings.Select(binding => binding.Key).ToArray());

        var permutedOptimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var permutedSaved = AdamWPortableState.FromBytes(File.ReadAllBytes(Path.Combine(donor, "S0.optimizer.bin")));
        Assert.NotNull(permutedSaved);
        Assert.True(permutedOptimizer.TryImportPortableState(permutedBindings, permutedSaved!));

        // The export is requested in the ORIGINAL order of bindings after the reversed entry.
        var afterPermutedImport = permutedOptimizer.ExportPortableState(bindings);
        Assert.Equal(DonorStep, afterPermutedImport.Step);
        foreach (var entry in afterPermutedImport.Entries)
        {
            var gold = goldByName[entry.Key];
            // The same numbers on the same names: the order of the bindings does not affect the result.
            Assert.Equal(
                Convert.FromBase64String(gold.GetProperty("first_moment_bits_base64").GetString()!),
                FloatBits(entry.FirstMoment));
            Assert.Equal(
                Convert.FromBase64String(gold.GetProperty("second_moment_bits_base64").GetString()!),
                FloatBits(entry.SecondMoment));
        }

        // ── Step 6. The generator step number against the independent record ───────────

        // Earlier the generator step number was compared only with its own file.
        // Here it is compared with a separate record of the donor's preparation.
        Assert.Equal(DonorStep, preparation.GetProperty("randomStateStep").GetInt32());

        var savedRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(donor, "S0.rng.json")));
        Assert.NotNull(savedRandom);
        Assert.Equal(preparation.GetProperty("randomStateStep").GetInt32(), savedRandom!.RandomStateStep);

        // The generator is restored by the same product path and under the same
        // fingerprints of the structure and of the adapter configuration.
        var topologySha = Sha256Hex(Encoding.UTF8.GetBytes(TopologyLiteral));
        var loraSha = Sha256Hex(Encoding.UTF8.GetBytes(LoraLiteral));
        model.RestoreRandomState(savedRandom, new LlmModelRandomStateIdentity(topologySha, loraSha));
        RandomStateFieldAssertions.AssertEqual(
            savedRandom,
            model.CaptureRandomState(topologySha, loraSha, DonorStep));

        // The run log: the observed numbers get into the output of the check and do not
        // remain only in the executor's head.
        _output.WriteLine(
            $"полное состояние: шаг {exported.Step}, обучаемых массивов {exported.Entries.Count}, "
            + $"имена сверены с независимой записью донора, прямых проходов 0");
    }

    // ── Reading one row of the panel ──────────────────────────────────────────

    // One diagnostic pass over the prompt, without an update. The convention is the
    // same as in the experiment's host: the input is the bytes of the prompt, the last
    // position is read, ties are resolved by the smaller number.
    private static PanelReadout Read(LlmModel model, string prompt, char answer, int vocab)
    {
        var promptTokens = Encoding.UTF8.GetBytes(prompt).Select(value => (int)value).ToArray();
        var input = new Tensor(
            promptTokens.Select(token => (float)token).ToArray(),
            new TensorShape(1, promptTokens.Length));

        var logits = model.Forward(input, training: false);

        var positions = promptTokens.Length;
        var all = new float[positions * vocab];
        Array.Copy(logits.Data, 0, all, 0, all.Length);
        var last = new float[vocab];
        Array.Copy(logits.Data, (positions - 1) * vocab, last, 0, vocab);

        var gold = (int)(byte)answer;
        var best = 0;
        for (var id = 1; id < vocab; id++)
            if (last[id] > last[best]) best = id;

        // The precision is essential here and repeats the donor's convention verbatim:
        // the maximum is taken in DOUBLE precision. If it is left single, then
        // the subtraction inside the sum is rounded differently and the error measure diverges in
        // the ninth digit with the very same logits.
        double max = last.Max();
        double sumExp = last.Sum(value => Math.Exp(value - max));
        double logSumExp = max + Math.Log(sumExp);
        var nll = logSumExp - last[gold];

        var strict = 1 + last.Count(value => value > last[gold]);
        var tieOrdered = strict;
        for (var id = 0; id < gold; id++)
            if (last[id] == last[gold]) tieOrdered++;

        return new PanelReadout(
            gold, best, best == gold, nll, strict, tieOrdered,
            Convert.ToBase64String(FloatBits(last)),
            Sha256Hex(FloatBits(all)));
    }

    // The panel recorded by the donor, by the identification name of the row.
    private static Dictionary<string, PanelReadout> Panel(JsonElement panel)
        => panel.EnumerateArray().ToDictionary(
            row => row.GetProperty("id").GetString()!,
            row => new PanelReadout(
                row.GetProperty("gold_id").GetInt32(),
                row.GetProperty("predicted_id").GetInt32(),
                row.GetProperty("exact").GetBoolean(),
                row.GetProperty("nll").GetDouble(),
                row.GetProperty("strict_gold_rank").GetInt32(),
                row.GetProperty("tie_ordered_gold_rank").GetInt32(),
                row.GetProperty("last_position_logits_base64").GetString()!,
                row.GetProperty("all_positions_logits_sha256").GetString()!),
            StringComparer.Ordinal);

    // ── The donor's structure ───────────────────────────────────────────────────

    private static ModelConfig DonorConfig() => new()
    {
        VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1,
        NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
        RopeTheta = 10_000f, RmsNormEps = 1e-5f,
    };

    private static LoraConfig DonorLora() => new()
    {
        Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"],
    };

    // ── Small helpers ────────────────────────────────────────────────────

    // A deterministic input for checking the refusal on a rectangular block.
    private static Tensor Spread(int batch, int heads, int time, int depth, int seed)
    {
        var data = new float[batch * heads * time * depth];
        for (var i = 0; i < data.Length; i++)
            data[i] = -0.2f + (0.007f * ((i + seed) % 211));
        return new Tensor(data, new TensorShape([batch, heads, time, depth]));
    }

    // The bits of the numbers in the same order in which the donor wrote them.
    private static byte[] FloatBits(IReadOnlyList<float> values)
    {
        var buffer = new byte[values.Count * 4];
        for (var i = 0; i < values.Count; i++)
            BitConverter.GetBytes(values[i]).CopyTo(buffer, i * 4);
        return buffer;
    }

    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The climb from the build folder to the repository root: the path does not depend on the place of launch.
    private static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("CAUSAL_SCORE_TRAINED_START_REPOSITORY_ROOT_NOT_FOUND");
    }

    // One reading taken from the panel.
    private sealed record PanelReadout(
        int GoldId,
        int PredictedId,
        bool Exact,
        double Nll,
        int StrictRank,
        int TieOrderedRank,
        string LastLogitsBase64,
        string AllLogitsSha256);
}
