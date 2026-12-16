// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

// Targeted acceptance of the transfer "the transposition of the attention axes is performed directly"
// (card 45, edit code FIX-ATS, work item 10 of the transfer registry).
//
// What this file closes and what is deliberately not in it.
//
// The mechanism already stands in the product: for one form, rank four with the middle axes,
// the write position is computed directly from the four sizes, and the coordinate array is not
// built at all, while the general branch builds it for every element. The numeric
// contract of this transposition is already checked by a separate set next to it
// (AttentionTransposeStrideTests, nine checks). What is closed here is exactly two
// uncovered sections of its own panel plus four contract cases that are not in that
// set: duplicating what is covered is forbidden.
//
// First: the training leg. The transfer must not break training, and not only
// arithmetic. Therefore the assigned trained start is restored, and on it
// four real weight updates are performed by the same product path that
// an ordinary caller takes.
//
// Second: the resource claim of the transfer. It is measured, not promised, and
// it is measured relatively: the narrow path against the general one with an EQUAL number of elements.
// The historical percentages of the original experiment are not pinned here as expected:
// the card directly forbids it.
//
// Two devices that set the structure of this file.
//
// Device one: the expected values are written out by hand below as constants. Not one
// of them is taken from the object being checked, from the product serializer or
// from the output of the run itself. The comparison "exported and right away loaded from the same
// file" is closed on itself and proves nothing.
//
// Device two, and it is more important than the first. The trained weights of the assigned donor
// match the weights of five more families of the same size BYTE FOR BYTE, and the state
// of the optimizer is also one and the same for all six. A check that rests on the weights
// would pass with any foreign donor and would not notice a substitution. Therefore the fact that the donor
// is the assigned one is proven by three separate signs, and a separate check below
// requires that the product precisely REJECT a foreign family. Without it the acceptance is blind
// in exactly the place about which the card warns.
public sealed class AttentionTransposeStrideTransferTests
{
    private readonly ITestOutputHelper _output;

    public AttentionTransposeStrideTransferTests(ITestOutputHelper output)
        => _output = output;

    // ── Constants written out by hand ────────────────────────────────────────
    //
    // This is the whole recipe of section 4 of the card, transferred here letter by letter, not
    // read from the passport. The passport fixes only the identity of the donor: if
    // the recipe lay in it, a manual edit of the passport would silently shift the expected.

    // The assigned trained start. Exactly this one, by the name of the family.
    private const string DonorRelativePath =
        "experiments-v2/RP01-MICRO/_shared-learned-starts/h64-attn-transpose/v1";

    // The identifying fingerprints of the assigned donor, written out from the card.
    // The product compares them itself when restoring the generator state and
    // refuses to work on a divergence.
    private const string ExpectedTopologySha256 =
        "af80aff08cd28ec5c050f9fc17a02b55049bb263a096be9c7b86b8d2c78e9813";
    private const string ExpectedLoraConfigurationSha256 =
        "a963de9112c1a01dc2acc026734c0b5bfbc8b5b688b30c7caaf24dc7b2c2655a";

    // The scope of the adapters' random stream, declared by the donor. The attachment
    // of the adapters goes in this stream and BEFORE the trained weights are loaded.
    private const string ExpectedStreamDomain = "attention-transpose-probe-v1";

    // The seeds: the first covers only the construction of the model, the second covers the adapters.
    private const ulong ConstructionSeed = 62001;
    private const ulong LoraSeed = 62002;

    // The optimizer step numbers: the donor performed four hundred real updates,
    // the acceptance adds its own four.
    private const int OptimizerStepBefore = 400;
    private const int OptimizerStepAfter = 404;

    // How many arrays are trained and how many are frozen with this structure.
    private const int ExpectedTrainableArrays = 4;
    private const int ExpectedFrozenArrays = 12;

    // The right answers of the panel as byte numbers: "plus" is 43, "minus" is 45.
    private const int PlusByteId = 43;
    private const int MinusByteId = 45;

    // Two training rows. There are no exam ones here: the assigned gap does not
    // require them, and extra model passes would be an expense without an assertion.
    private const string FirstTrainPrompt = "C# result sign: 9-4 =";
    private const string FirstTrainAnswer = "+";
    private const string SecondTrainPrompt = "C# result sign: 4-9 =";
    private const string SecondTrainAnswer = "-";

    // The names of the four trainable arrays, declared by the donor in a separate record.
    private static readonly string[] ExpectedTrainableNames =
    [
        "lora.block_0000.q_proj.lora_a",
        "lora.block_0000.q_proj.lora_b",
        "lora.block_0000.v_proj.lora_a",
        "lora.block_0000.v_proj.lora_b",
    ];

    // Five foreign families with the same weights and the same optimizer state.
    public static TheoryData<string> NeighbourFamiliesWithIdenticalWeights()
        => new("h64-causal-scores", "h64-rms-coordinate", "h64-rms-row",
               "h64-rope-table", "h64-silu");

    // ── 1. The training leg: four real updates on the trained start ────

    [Fact]
    public void RestoredTrainedStart_SurvivesFourUpdates_AndEveryAdapterArrayMoves()
    {
        // Step 1. The donor's bytes are compared BEFORE the first model pass: a substitution of
        // the trained start must be visible earlier than any numbers.
        using var manifestDocument = OpenManifest();
        var manifest = manifestDocument.RootElement;
        var donor = VerifyDonorBytes(manifest);

        // Which bytes of the product exactly computed this result. Without this receipt it
        // cannot be said what was checked, and when sensitivity is being proven
        // this is the main thing.
        _output.WriteLine("Загруженные сборки продукта:");
        _output.WriteLine(NativeAssemblyReceipt());

        // Step 2. The donor declared itself completed and qualified by training.
        // This is its own record, not an assertion of the acceptance.
        using var bundleDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "bundle.json")));
        var bundle = bundleDocument.RootElement;
        Assert.Equal("h64-attn-transpose", bundle.GetProperty("family_id").GetString());
        Assert.Equal("COMPLETE", bundle.GetProperty("status").GetString());
        Assert.True(bundle.GetProperty("learning_qualified").GetBoolean());
        Assert.Equal(OptimizerStepBefore, bundle.GetProperty("optimizerStep").GetInt32());

        // Step 3. The donor's readings were taken with the factor being checked SWITCHED OFF, while
        // the current product always goes by the narrow path, including on reads. Without
        // this line the comparison below would be a comparison of the path with itself.
        using var sourceManifestDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "source-manifest.json")));
        Assert.True(sourceManifestDocument.RootElement
            .GetProperty("generatedProducer")
            .GetProperty("factorDisabledDuringPreparation")
            .GetBoolean());

        using var preparationDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "preparation.json")));
        var preparation = preparationDocument.RootElement;
        Assert.Equal(
            "original A semantics; attention transpose offsets disabled",
            preparation.GetProperty("branch").GetString());

        // Step 4. Restoring the assigned trained start by the product path.
        var start = RestoreAssignedStart(donor);

        // The split of the trainable and the frozen state is the same as in the experiment.
        // An empty set on either side would make the assertions below meaningless.
        Assert.Equal(ExpectedTrainableArrays, start.Trainable.Count);
        Assert.Equal(ExpectedFrozenArrays, start.Frozen.Count);
        Assert.Equal(ExpectedTrainableArrays, start.Bindings.Count);

        // The optimizer state is really IMPORTED, not created anew:
        // the reverse export matches by the step number, the set of names, the shapes and both
        // accumulated moments. Otherwise "restored" would mean "did not crash".
        var exported = start.Optimizer.ExportPortableState(start.Bindings);
        Assert.Equal(OptimizerStepBefore, start.DonorOptimizerState.Step);
        Assert.Equal(OptimizerStepBefore, exported.Step);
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

        // The step number of the donor's random state is the same four hundredth.
        Assert.Equal(
            OptimizerStepBefore,
            preparation.GetProperty("randomStateStep").GetInt32());
        Assert.Equal(OptimizerStepBefore, start.DonorRandomState.RandomStateStep);

        // Step 5. Matching the restored state BY the parameter NAMES.
        //
        // Why separately from the fingerprint of the whole set. The fingerprint of the set is computed in
        // the order of walking the model and does not say WHICH name carries which values: when
        // arrays are renamed or permuted, it either turns red without pointing to
        // the culprit or does not distinguish the substitution at all. The donor's independent record
        // lists its trainable arrays by names; its bytes are fixed
        // by the passport and already compared above, and the record itself is not the object
        // being checked. The names are taken from the real checkpoint entries of the product,
        // by the same path by which the product saves and loads the model.
        using var authorityDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(donor, "authority.json")));
        var authority = authorityDocument.RootElement;

        var declaredNames = authority.GetProperty("namedBindings").EnumerateArray()
            .Select(value => value.GetString()!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        // The donor's record matches the set of names written out by hand. This is a comparison of
        // an independent record with a constant, not of a record with itself.
        Assert.Equal(ExpectedTrainableNames, declaredNames);

        // The same scope of the random stream that the donor declared in its record.
        Assert.Equal(
            ExpectedStreamDomain,
            authority.GetProperty("randomStateStreamDomain").GetString());

        var checkpointEntries = start.Model.GetCheckpointParameterEntries();
        var trainableByName = checkpointEntries
            .Where(entry => entry.Parameter.Value.RequiresGrad)
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);
        var frozenByName = checkpointEntries
            .Where(entry => !entry.Parameter.Value.RequiresGrad)
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);

        // The set of trainable names matches the declared one in full: not a single extra one
        // and not a single missing one.
        Assert.Equal(
            declaredNames,
            trainableByName.Keys.OrderBy(name => name, StringComparer.Ordinal).ToArray());

        // The frozen arrays do not carry the names of the trainable ones. Without this line
        // "changed" and "did not change" below could refer to one and the same array.
        Assert.Empty(frozenByName.Keys
            .Where(name => declaredNames.Contains(name, StringComparer.Ordinal)));
        Assert.Equal(ExpectedFrozenArrays, frozenByName.Count);

        // The shape of every trainable array matches the shape recorded under THE SAME
        // name in the donor's optimizer state file. This is a separate file
        // of the donor, not the object being checked and not the product serializer.
        foreach (var donorEntry in start.DonorOptimizerState.Entries)
        {
            Assert.True(
                trainableByName.ContainsKey(donorEntry.Key),
                "ATS_DONOR_NAMED_ARRAY_NOT_RESTORED:" + donorEntry.Key);
            Assert.Equal(
                donorEntry.Dimensions,
                trainableByName[donorEntry.Key].Value.Shape.Dimensions);
        }

        // The fingerprint of EVERY array separately, taken before training. Without it
        // the assertion "the trainable state changed" would rest on one
        // fingerprint of the whole set and would pass even when only
        // one adapter array out of four was updated.
        var trainableHashBefore = trainableByName.ToDictionary(
            pair => pair.Key,
            pair => ParametersHash([pair.Value]),
            StringComparer.Ordinal);
        var frozenHashBefore = frozenByName.ToDictionary(
            pair => pair.Key,
            pair => ParametersHash([pair.Value]),
            StringComparer.Ordinal);

        // Step 6. The input is fit: the learned row is already right BEFORE our updates.
        //
        // This is a pre-check of the quality of the input, not a result of the acceptance. If the weights
        // had not loaded, there would be an untrained answer here, and then everything below
        // would measure emptiness. The absence of a learned row is a concrete defect
        // of the setup, not a reason to quietly train the model further.
        var firstBefore = Observe(start.Model, FirstTrainPrompt, FirstTrainAnswer);
        var secondBefore = Observe(start.Model, SecondTrainPrompt, SecondTrainAnswer);
        var diagnosticReads = 2;

        Assert.Equal(PlusByteId, firstBefore.GoldId);
        Assert.Equal(MinusByteId, secondBefore.GoldId);
        Assert.True(
            firstBefore.Exact,
            "ATS_RESTORED_START_IS_NOT_THE_LEARNED_ONE: усвоенная учебная строка "
            + "неверна до обучения, значит восстановлен не обученный старт");
        Assert.Equal(1, firstBefore.GoldRank);

        // And the same by the donor's independent record: before its four hundred
        // updates the row was wrong and the right answer stood far away, while at the point
        // of the start it is right and stands first. This is second independent evidence of the same
        // state, from a file that the acceptance did not create.
        var donorFresh = RecordedPanelById(preparation, "w0_panel");
        var donorAtStart = RecordedPanelById(preparation, "s0_panel");
        Assert.False(donorFresh["T1"].Exact);
        Assert.True(donorAtStart["T1"].Exact);
        Assert.True(donorFresh["T1"].GoldRank > donorAtStart["T1"].GoldRank);
        Assert.Equal(PlusByteId, donorAtStart["T1"].GoldId);
        Assert.Equal(1, donorAtStart["T1"].GoldRank);

        // Step 7. Four real weight updates in the assigned order.
        var sequences = new[]
        {
            Bytes(FirstTrainPrompt + FirstTrainAnswer),
            Bytes(SecondTrainPrompt + SecondTrainAnswer),
            Bytes(FirstTrainPrompt + FirstTrainAnswer),
            Bytes(SecondTrainPrompt + SecondTrainAnswer),
        };

        var losses = new float[sequences.Length];

        // A clock for the four updates. The time of these four steps is labelled
        // SEPARATELY from the local saving of allocations, which is measured by the resource
        // check below: these are two different observations on two different windows, and
        // a saving of memory on one call of the axis transposition promises nothing about
        // the duration of the whole training.
        var fourUpdatesClock = System.Diagnostics.Stopwatch.StartNew();
        for (var step = 0; step < sequences.Length; step++)
        {
            losses[step] = start.Trainer.TrainSupervisedNextTokenStep(
                start.Model, start.Optimizer, sequences[step], weight: 1f);
            _output.WriteLine($"обновление {step + 1}: потеря {losses[step]:R}");
        }

        // The clock is stopped right after the last update: the panel reads below are
        // not part of this window.
        fourUpdatesClock.Stop();

        // The updates are real, not empty calls: the optimizer step counter
        // went from four hundred to four hundred and four.
        var afterTraining = start.Optimizer.ExportPortableState(start.Bindings);
        Assert.Equal(OptimizerStepAfter, afterTraining.Step);

        // The losses are finite and positive. The exact values are NOT pinned here:
        // this is not a two-stage run, and fitting a fresh run to old bytes
        // is forbidden.
        foreach (var loss in losses)
        {
            Assert.True(float.IsFinite(loss), "ATS_LOSS_NOT_FINITE");
            Assert.True(loss > 0f, "ATS_LOSS_NOT_POSITIVE");
        }

        // Step 8. What changed and what had to stay.
        //
        // Both facts are checked by the fingerprints of THIS run, not by a comparison with an old
        // binary fingerprint.
        foreach (var pair in trainableByName.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var trained = ParametersHash([pair.Value]);
            _output.WriteLine(
                $"обучаемый массив «{pair.Key}»: до {trainableHashBefore[pair.Key]}, "
                + $"после {trained}");
            Assert.NotEqual(trainableHashBefore[pair.Key], trained);
        }

        foreach (var pair in frozenByName.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            Assert.Equal(frozenHashBefore[pair.Key], ParametersHash([pair.Value]));
        }

        // Step 9. Training changed not only the weights but also the answers.
        var firstAfter = Observe(start.Model, FirstTrainPrompt, FirstTrainAnswer);
        var secondAfter = Observe(start.Model, SecondTrainPrompt, SecondTrainAnswer);
        diagnosticReads += 2;
        Assert.NotEqual(firstBefore.LastLogitsBase64, firstAfter.LastLogitsBase64);

        // Step 10. The actual answers and the fraction of right ones are an OBSERVATION, not
        // an assertion.
        //
        // What is no longer here and why. The former edition required that the second
        // training row stay WRONG both before and after training, and that
        // exactly one answer out of two be right. This way a known error of the student
        // became a contract of the acceptance: had the model learned the right
        // sign, the check would have turned red precisely on an improvement. The criterion of this
        // transfer is the right mapping of indices when the axes are transposed, not
        // someone's former error, so the actual answer of each row and the fraction
        // of right answers are now printed to the output of the run and to the evidence file and
        // require nothing.
        //
        // A bad example for any future edit of this place: making into a new
        // expectation (1) a known error, (2) a mandatory fraction of right
        // answers, (3) a mandatory right generalisation. Any of the three breaks
        // the acceptance on an improved student, that is, it punishes precisely for success.
        //
        // What remained a requirement: the retention of the already learned row. This is parity
        // of the training state, and it does not hinder an improved student: the right
        // answer on the first row stays right.
        Assert.True(
            firstAfter.Exact,
            "ATS_LEARNED_ROW_LOST_AFTER_UPDATES: усвоенная учебная строка перестала "
            + "быть верной после четырёх обновлений, значит учебное состояние не "
            + "удержано");

        // The observation for each row: what the model answered before and after training and
        // whether it matched the right answer. None of these quantities is
        // checked: they are saved so that a change in behaviour is visible.
        foreach (var (rowName, rowBefore, rowAfter) in new[]
                 {
                     ("T1", firstBefore, firstAfter),
                     ("T2", secondBefore, secondAfter),
                 })
        {
            _output.WriteLine(
                $"наблюдение строки {rowName}: правильный ответ — номер байта "
                + $"{rowBefore.GoldId}; до обучения модель ответила "
                + $"{rowBefore.PredictedId} (совпало: {rowBefore.Exact}, ранг "
                + $"правильного {rowBefore.GoldRank}); после обучения ответила "
                + $"{rowAfter.PredictedId} (совпало: {rowAfter.Exact}, ранг "
                + $"правильного {rowAfter.GoldRank}).");
        }

        // The observation of the fraction of right answers before and after. This number is not
        // a condition of the acceptance: both the former fraction and a grown one are permissible.
        var exactBefore = new[] { firstBefore, secondBefore }.Count(row => row.Exact);
        var exactAfter = new[] { firstAfter, secondAfter }.Count(row => row.Exact);
        _output.WriteLine(
            $"наблюдение доли правильных ответов: до обучения {exactBefore} из 2, "
            + $"после обучения {exactAfter} из 2. Это наблюдение, а не утверждение: "
            + "улучшившийся ответ ученика обязан проходить приёмку.");

        // Step 11. Accounting of the expense: four updates and four reads, not a single
        // extra pass and not a single text generation.
        Assert.Equal(4, losses.Length);
        Assert.Equal(4, diagnosticReads);
        _output.WriteLine(
            $"Расход прогона: учебных обновлений {losses.Length}, учебных проходов "
            + $"вперёд {sequences.Length}, обратных {sequences.Length}, "
            + $"диагностических чтений {diagnosticReads}, порождений текста 0.");

        // A separate label of the time of the four steps. This is an observation of one cold
        // process on one machine. It is NOT a resource claim of this
        // transfer and is not derived from the measurement of allocations: the local saving
        // of memory on the axis transposition is measured by a separate check, on its own
        // window, and a speed-up of the whole training does not follow from it.
        _output.WriteLine(
            "Наблюдение времени четырёх обновлений: "
            + $"{fourUpdatesClock.Elapsed.TotalMilliseconds:F3} мс, один холодный "
            + "процесс. Подписано отдельно от локальных выделений ресурсной "
            + "проверки; это наблюдение, а не утверждение.");
    }

    // ── 2. The mandatory negative control: a foreign donor is rejected ─────

    [Theory]
    [MemberData(nameof(NeighbourFamiliesWithIdenticalWeights))]
    public void ANeighbourDonorWithIdenticalWeightsIsRefused(string neighbourFamily)
    {
        // Why this check is mandatory and not additional. The trained weights and
        // the optimizer state of the assigned donor match byte for byte those of five
        // foreign families of the same size: all six were grown from the same seeds on
        // the same data with zero dropout. So a check that rests on the weights
        // would pass with any of them. The card warns about this directly.
        //
        // Separately: the scope of the random stream is not unique either, two foreign
        // families share the same one. What identifies the donor is exactly the fingerprint
        // of the random state file and the fingerprints of the identification strings.
        using var manifestDocument = OpenManifest();
        var manifest = manifestDocument.RootElement;
        var donor = VerifyDonorBytes(manifest);

        var neighbour = Path.Combine(RepositoryRoot(),
            manifest.GetProperty("donor_is_not_distinguished_by_weights_ru")
                .GetProperty("neighbour_families_that_must_be_refused")
                .GetProperty(neighbourFamily)
                .GetProperty("relative_path").GetString()!
                .Replace('/', Path.DirectorySeparatorChar));
        Assert.True(Directory.Exists(neighbour), "ATS_NEIGHBOUR_DONOR_NOT_FOUND:" + neighbour);

        // First: the weights and the optimizer state match BYTE FOR BYTE. This is the very
        // reason why a refusal is needed further on.
        var ourWeights = Sha256Hex(File.ReadAllBytes(Path.Combine(donor, "S0.weights.bin")));
        var theirWeights = Sha256Hex(File.ReadAllBytes(Path.Combine(neighbour, "S0.weights.bin")));
        var ourOptimizer = Sha256Hex(File.ReadAllBytes(Path.Combine(donor, "S0.optimizer.bin")));
        var theirOptimizer = Sha256Hex(File.ReadAllBytes(Path.Combine(neighbour, "S0.optimizer.bin")));
        Assert.Equal(ourWeights, theirWeights);
        Assert.Equal(ourOptimizer, theirOptimizer);

        // Second: the fingerprint of the random state file differs, and this is one of
        // the three real identifying signs.
        var ourRandomFile = Sha256Hex(File.ReadAllBytes(Path.Combine(donor, "S0.rng.json")));
        var theirRandomFile = Sha256Hex(File.ReadAllBytes(Path.Combine(neighbour, "S0.rng.json")));
        Assert.NotEqual(ourRandomFile, theirRandomFile);

        _output.WriteLine(
            $"семейство «{neighbourFamily}»: веса {theirWeights} — те же, состояние "
            + $"оптимизатора {theirOptimizer} — то же, файл случайного состояния "
            + $"{theirRandomFile} — другой.");

        // Third, and this is the assertion of the check: the product REFUSES to restore
        // a foreign snapshot under the identity of the assigned donor. The refusal is recognised by
        // the divergence of the identification strings, not by luck.
        var model = BuildModelWithAdapters();
        var foreignSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes(Path.Combine(neighbour, "S0.rng.json")))
            ?? throw new InvalidOperationException("ATS_NEIGHBOUR_RANDOM_STATE_UNREADABLE");

        var refusal = Assert.Throws<InvalidOperationException>(
            () => model.RestoreRandomState(
                foreignSnapshot,
                new LlmModelRandomStateIdentity(
                    ExpectedTopologySha256, ExpectedLoraConfigurationSha256)));
        Assert.Contains("DPO_RANDOM_STATE_IDENTITY_MISMATCH", refusal.Message, StringComparison.Ordinal);

        // And the very same call with OUR snapshot passes. Without this line the refusal
        // above could mean that everything is rejected altogether.
        var ourSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes(Path.Combine(donor, "S0.rng.json")))
            ?? throw new InvalidOperationException("ATS_RANDOM_STATE_UNREADABLE");
        model.RestoreRandomState(
            ourSnapshot,
            new LlmModelRandomStateIdentity(
                ExpectedTopologySha256, ExpectedLoraConfigurationSha256));
    }

    // ── 3. The resource panel of its own row ───────────────────────────────────

    [Fact]
    public void NarrowPathAllocatesFarLessThanTheGeneralPathForTheSameWork()
    {
        // What exactly this check proves and what it does NOT prove.
        //
        // It proves the product property of the transfer: the narrow path does not build the coordinate
        // array, while the general one builds it for every element. Therefore with an EQUAL
        // number of elements the narrow path must allocate substantially less memory.
        //
        // It does NOT prove: a gain in time, a percentage on a large model and
        // the historical numbers of the original experiment. A hard byte threshold is not
        // pinned here: the card directly forbids pinning −8.67% as
        // expected. The claim is relative: "substantially less for equal
        // work", and the observed numbers are printed as they are.
        //
        // The only distinguishing sign between the two measurements is the rank, that
        // is, exactly the chosen branch. The shape "batch 2 × heads 4 × positions 64 ×
        // width 16" is the real attention shape of this model: 8192 elements.
        // The control shape adds a fifth axis of length one: the number of elements and
        // the transposed axes are the same, the transposition is mathematically the same, but the rank
        // is five, so the general branch works.
        int[] narrowDims = [2, 4, 64, 16];
        int[] generalDims = [2, 4, 64, 16, 1];

        var narrowInput = Filled(narrowDims, seed: 17);
        var generalInput = Filled(generalDims, seed: 17);
        Assert.Equal(
            narrowInput.Shape.TotalElements,
            generalInput.Shape.TotalElements);

        // Both transpositions give the same numbers in the same order.
        // This proves that one and the same work is compared, not two different ones.
        var narrowOnce = TensorOps.Transpose(narrowInput, 1, 2);
        var generalOnce = TensorOps.Transpose(generalInput, 1, 2);
        Assert.Equal(narrowOnce.Data.Length, generalOnce.Data.Length);
        for (var i = 0; i < narrowOnce.Data.Length; i++)
        {
            Assert.Equal(
                BitConverter.SingleToInt32Bits(narrowOnce.Data[i]),
                BitConverter.SingleToInt32Bits(generalOnce.Data[i]));
        }

        // What is inside the counter: exactly the transposition calls, repeated an equal
        // number of times. What is outside: the creation of the inputs, the warm-up and the comparison itself.
        const int Repeats = 20;
        var narrowBytes = MeasureAllocations(
            () => TensorOps.Transpose(narrowInput, 1, 2), Repeats);
        var generalBytes = MeasureAllocations(
            () => TensorOps.Transpose(generalInput, 1, 2), Repeats);

        // A second observation of the general branch, even closer to the narrow one: the same rank
        // four and the same number of elements, but the axes are not the middle ones, so the branch is general.
        // The mapping is different here, so there is no comparison of numbers for it, only
        // the expense.
        var rank4GeneralBytes = MeasureAllocations(
            () => TensorOps.Transpose(narrowInput, 0, 2), Repeats);

        var elements = narrowInput.Shape.TotalElements;
        _output.WriteLine(
            $"число элементов {elements}, повторов {Repeats}, прогрев выполнен.");
        _output.WriteLine(
            $"узкий путь (ранг 4, оси 1 и 2): выделено {narrowBytes} байт, "
            + $"{narrowBytes / (double)Repeats:F0} байт на вызов.");
        _output.WriteLine(
            $"общая ветвь (ранг 5, оси 1 и 2, то же число элементов): выделено "
            + $"{generalBytes} байт, {generalBytes / (double)Repeats:F0} байт на вызов.");
        _output.WriteLine(
            $"общая ветвь (ранг 4, оси 0 и 2, то же число элементов): выделено "
            + $"{rank4GeneralBytes} байт, {rank4GeneralBytes / (double)Repeats:F0} байт на вызов.");
        _output.WriteLine(
            $"отношение общая к узкой: ранг 5 — {generalBytes / (double)narrowBytes:F2}, "
            + $"ранг 4 вне средних осей — {rank4GeneralBytes / (double)narrowBytes:F2}.");

        // The assertion. The margin is deliberately taken wide: the expected difference is one
        // coordinate array per element against none, that is, a quantity
        // much larger than the jitter of the garbage collector at this size. If this
        // ever becomes unstable, the honest way is to say so, not
        // to weaken the threshold.
        Assert.True(
            narrowBytes > 0,
            "ATS_NARROW_ALLOCATION_NOT_MEASURED: счётчик выделений ничего не "
            + "показал, значит измерение недействительно, а не улучшение бесконечно");
        Assert.True(
            generalBytes > narrowBytes * 3,
            $"ATS_NARROW_PATH_DID_NOT_SAVE_ALLOCATIONS: узкий путь {narrowBytes}, "
            + $"общая ветвь {generalBytes} при равном числе элементов {elements}");
        Assert.True(
            rank4GeneralBytes > narrowBytes * 3,
            $"ATS_RANK4_GENERAL_PATH_DID_NOT_COST_MORE: узкий путь {narrowBytes}, "
            + $"общая ветвь того же ранга {rank4GeneralBytes}");
    }

    // ── 4. Four contract cases that are not in the neighbouring set ────────────

    [Fact]
    public void Rank4ButNotTheMiddleAxesKeepsTheGeneralMapping()
    {
        // The boundary of the narrow branch condition. The rank is four, but the axes are the zeroth and the second,
        // so the general branch must work. The neighbouring set checks rank five and
        // rank three, but not this form, exactly rank four outside the middle axes, and
        // this is the most dangerous gap: the branch condition checks BOTH the rank AND the axes.
        const int A = 2, B = 3, C = 4, D = 5;
        var x = Filled([A, B, C, D], seed: 211);
        var moved = TensorOps.Transpose(x, 0, 2);

        Assert.Equal([C, B, A, D], moved.Shape.Dimensions);

        // An independent answer written out by hand: the element with the places (a, b, c, d)
        // becomes the element with the places (c, b, a, d).
        for (var a = 0; a < A; a++)
        for (var b = 0; b < B; b++)
        for (var c = 0; c < C; c++)
        for (var d = 0; d < D; d++)
        {
            var source = (((((a * B) + b) * C) + c) * D) + d;
            var destination = (((((c * B) + b) * A) + a) * D) + d;
            Assert.Equal(x.Data[source], moved.Data[destination]);
        }
    }

    [Fact]
    public void TheMiddleAxesResultDoesNotShareMemoryWithTheInput()
    {
        // The second half of the case "a round trip without aliasing". The neighbouring set
        // checks that a double transposition returns the same bits, but does not
        // check that the returned array is separate memory. If the narrow
        // path ever returned a wrapper over the input, the round trip would still agree,
        // while a write into the result would silently spoil the training input.
        var x = Filled([2, 7, 3, 8], seed: 97);
        var before = x.Data.ToArray();

        var moved = TensorOps.Transpose(x, 1, 2);
        Assert.NotSame(x.Data, moved.Data);

        // An edit of the result does not reach the input.
        moved.Data[0] = 123.5f;
        Assert.Equal(before, x.Data);

        // And the other way round: an edit of the input does not reach an already returned result.
        var movedBefore = moved.Data.ToArray();
        x.Data[0] = -77.25f;
        Assert.Equal(movedBefore, moved.Data);
    }

    [Fact]
    public void AnAlreadyCancelledRequestRefusesBeforeAnyWork()
    {
        // The case "a token cancelled in advance". The neighbouring set cancels the work at
        // the first progress message, that is, already inside the kernel. A refusal at the entry
        // of the method is another branch of the same contract: a cancelled token must
        // stop the call before the output memory is allocated and before
        // even one element is written.
        var x = Filled([2, 4, 64, 16], seed: 131);
        var before = x.Data.ToArray();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(
            () => TensorOps.Transpose(x, 1, 2, cancellation.Token));

        // The input is untouched, and a partially filled result did not get out.
        Assert.Equal(before, x.Data);
    }

    [Fact]
    public void GraphFlagsFollowTheSameRulesOnBothPaths()
    {
        // The graph flags, which are not in the neighbouring set at all. The narrow path must not
        // differ from the general one in how it attaches the result to the graph:
        // trainability is carried over, the input becomes a child of the result, and for
        // a non-trainable input no graph is created at all. If the narrow path lost
        // the child, the arithmetic would stay right while the gradient would stop reaching
        // the weights, and not a single numeric check would see it.
        var trainableNarrow = Filled([2, 3, 4, 5], seed: 149);
        trainableNarrow.RequiresGrad = true;
        var narrow = TensorOps.Transpose(trainableNarrow, 1, 2);
        Assert.True(narrow.RequiresGrad);
        Assert.Same(trainableNarrow, Assert.Single(narrow.Children));

        var trainableGeneral = Filled([2, 3, 4, 5], seed: 149);
        trainableGeneral.RequiresGrad = true;
        var general = TensorOps.Transpose(trainableGeneral, 0, 2);
        Assert.True(general.RequiresGrad);
        Assert.Same(trainableGeneral, Assert.Single(general.Children));

        // A non-trainable input: there is no graph on either of the two paths.
        var frozenNarrow = Filled([2, 3, 4, 5], seed: 151);
        var frozenNarrowResult = TensorOps.Transpose(frozenNarrow, 1, 2);
        Assert.False(frozenNarrowResult.RequiresGrad);
        Assert.Empty(frozenNarrowResult.Children);

        var frozenGeneral = Filled([2, 3, 4, 5], seed: 151);
        var frozenGeneralResult = TensorOps.Transpose(frozenGeneral, 0, 2);
        Assert.False(frozenGeneralResult.RequiresGrad);
        Assert.Empty(frozenGeneralResult.Children);
    }

    // ── Harness: the passport, the donor's bytes, the restore ────────────────────

    // One reading taken from the panel.
    private sealed record PanelReadout(
        string Prompt, int GoldId, int PredictedId, bool Exact,
        int GoldRank, string LastLogitsBase64);

    // The restored trained start together with everything that the check needs.
    private sealed record RestoredStart(
        LlmModel Model,
        IReadOnlyList<AdamWParameterBinding> Bindings,
        AdamW Optimizer,
        Trainer Trainer,
        AdamWPortableState DonorOptimizerState,
        LlmModelRandomStateSnapshot DonorRandomState,
        IReadOnlyList<Parameter> Trainable,
        IReadOnlyList<Parameter> Frozen);

    // The passport lies in the repository, not in the build folder: the path does not depend on
    // where the run is launched from.
    private static JsonDocument OpenManifest()
    {
        var path = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1",
            "AttentionTranspose01", "manifest.json");
        if (!File.Exists(path))
            throw new FileNotFoundException("ATS_FIXTURE_MANIFEST_NOT_FOUND:" + path, path);
        return JsonDocument.Parse(File.ReadAllBytes(path));
    }

    // The donor stays in its place: the acceptance reads it but does not duplicate it.
    // A fingerprint mismatch, an absent file or a large file storage
    // pointer instead of the weights is a concrete defect of the setup before the first model
    // pass, not a reason to pick another model.
    private static string VerifyDonorBytes(JsonElement manifest)
    {
        var donor = Path.Combine(
            RepositoryRoot(),
            manifest.GetProperty("donor_relative_path").GetString()!
                .Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(donor))
            throw new DirectoryNotFoundException("ATS_DONOR_DIRECTORY_NOT_FOUND:" + donor);

        foreach (var pinned in manifest.GetProperty("whole_file_sha256").EnumerateObject())
        {
            var path = Path.Combine(donor, pinned.Name);
            if (!File.Exists(path))
                throw new FileNotFoundException("ATS_DONOR_FILE_NOT_FOUND:" + path, path);

            var actual = Sha256Hex(File.ReadAllBytes(path));
            if (actual != pinned.Value.GetString())
            {
                throw new InvalidOperationException(
                    $"ATS_DONOR_FINGERPRINT_MISMATCH:{pinned.Name}:ожидался "
                    + $"{pinned.Value.GetString()}, прочитан {actual}");
            }
        }

        // The declared sizes are also compared: a pointer instead of the real weights
        // has a different size and must be noticed.
        foreach (var declared in manifest.GetProperty("file_bytes").EnumerateObject())
        {
            var length = new FileInfo(Path.Combine(donor, declared.Name)).Length;
            if (length != declared.Value.GetInt64())
            {
                throw new InvalidOperationException(
                    $"ATS_DONOR_SIZE_MISMATCH:{declared.Name}:объявлено "
                    + $"{declared.Value.GetInt64()}, прочитано {length}");
            }
        }

        return donor;
    }

    // A model of the structure that the donor declared, with attached adapters.
    // The deterministic seed covers only the constructor: after the weights are loaded
    // the seeds do not affect the values. The adapters are attached in the assigned
    // random stream and BEFORE the checkpoint is loaded, as the card sets.
    private static LlmModel BuildModelWithAdapters()
    {
        LlmModel built;
        using (Initializers.UseDeterministicSeed(ConstructionSeed))
        {
            built = new LlmModel(new ModelConfig
            {
                VocabSize = 256,
                ContextLen = 64,
                HiddenDim = 64,
                NumLayers = 1,
                NumHeads = 4,
                NumKvHeads = 2,
                FfnHiddenDim = 176,
                RopeTheta = 10000f,
                RmsNormEps = 1e-5f,
            });
        }

        LoraApplicator.ApplySeeded(
            built,
            new LoraConfig
            {
                Rank = 4,
                Alpha = 8f,
                Dropout = 0f,
                TargetModules = ["q_proj", "v_proj"],
            },
            LoraSeed,
            ExpectedStreamDomain);

        return built;
    }

    // The order of the steps is taken from the card verbatim: construction with a deterministic
    // seed, attachment of the adapters in the assigned stream, loading of the trained
    // weights, optimizer bindings only for the actually attached
    // parameters, import of the full optimizer state with a requirement on the step number,
    // restoring the generator state and creating the trainer.
    private static RestoredStart RestoreAssignedStart(string donorPath)
    {
        var model = BuildModelWithAdapters();
        var bindings = AdapterBindings(model);

        // The trained weights are read from the shared donor by a stream, without a copy into the acceptance.
        using (var weights = new FileStream(
                   Path.Combine(donorPath, "S0.weights.bin"),
                   FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            weights.Position = 0;
            model.LoadCheckpoint(weights);
        }

        // The trainable and the frozen arrays are split by the same sign as in
        // the experiment's host: an empty set on either side is impermissible.
        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("ATS_MISSING_TRAINABLE_OR_FROZEN_STATE");

        // The optimizer is created with the donor's configuration and gets the full saved
        // state. A refusal of the import is an error, not a silent start with zero
        // accumulated gradient estimates.
        var optimizer = new AdamW(
            beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);

        var donorOptimizer = AdamWPortableState.FromBytes(
                File.ReadAllBytes(Path.Combine(donorPath, "S0.optimizer.bin")))
            ?? throw new InvalidOperationException("ATS_OPTIMIZER_STATE_UNREADABLE");

        if (donorOptimizer.Step != OptimizerStepBefore)
        {
            throw new InvalidOperationException(
                $"ATS_OPTIMIZER_STEP_MISMATCH:ожидался {OptimizerStepBefore}, "
                + $"прочитан {donorOptimizer.Step}");
        }

        if (!optimizer.TryImportPortableState(bindings, donorOptimizer))
            throw new InvalidOperationException("ATS_OPTIMIZER_IMPORT_REFUSED");

        // The generator state is restored under the donor's identity written out by
        // hand. The product itself compares the identification strings and will refuse on
        // a divergence: the negative control above rests on this.
        var donorRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes(Path.Combine(donorPath, "S0.rng.json")))
            ?? throw new InvalidOperationException("ATS_RANDOM_STATE_UNREADABLE");
        model.RestoreRandomState(
            donorRandom,
            new LlmModelRandomStateIdentity(
                ExpectedTopologySha256, ExpectedLoraConfigurationSha256));

        // The trainer is assembled from the donor's configuration written out by hand.
        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = 64,
            WarmupSteps = 0,
            TotalSteps = OptimizerStepAfter,
            MaxLr = 0.001f,
            MinLr = 0.001f,
            GradClipNorm = 1f,
            GradAccumSteps = 1,
            WeightDecay = 0f,
        });

        return new RestoredStart(
            model, bindings, optimizer, trainer, donorOptimizer, donorRandom,
            trainable, frozen);
    }

    // The bindings of the optimizer state are built only for the ACTUALLY
    // attached adapters of the assigned projections and by the identity of the references to their
    // parameters, while the keys are taken from the real checkpoint entries and
    // ordered by the order of characters. Taking all the model parameters or another
    // order is forbidden: the import of the saved moments is bound precisely to this set.
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel model)
    {
        string[] targets = ["q_proj", "v_proj"];

        var attached = Enumerable.Range(0, model.Blocks.Count)
            .SelectMany(block => targets
                .Select(target => model.GetAttachedProjectionAdapter(block, target)))
            .OfType<LoraLinear>()
            .ToArray();

        var allowed = attached
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);

        var bindings = model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();

        if (bindings.Length == 0)
            throw new InvalidOperationException("ATS_ADAPTER_BINDINGS_EMPTY");

        return bindings;
    }

    // ── Reading one row of the panel ─────────────────────────────────────────

    // One diagnostic pass over the prompt without an update. The convention
    // repeats the experiment's host: the bytes of the prompt go in, the last
    // position is read, the largest is taken by strict comparison. The right answer
    // is not passed to the predictor: it is taken already after the answer.
    private static PanelReadout Observe(LlmModel model, string prompt, string answer)
    {
        var ids = Bytes(prompt);
        var input = new Tensor(
            ids.Select(id => (float)id).ToArray(), new TensorShape(1, ids.Length));

        var logits = model.Forward(input, training: false);

        var vocab = model.Config.VocabSize;
        var offset = (ids.Length - 1) * vocab;
        var last = logits.Data.AsSpan(offset, vocab).ToArray();

        var max = float.NegativeInfinity;
        var best = 0;
        for (var id = 0; id < vocab; id++)
            if (last[id] > max) { max = last[id]; best = id; }

        var gold = Bytes(answer)[0];
        var goldLogit = last[gold];

        // The strict rank counts only strictly larger values.
        var goldRank = 1;
        for (var id = 0; id < vocab; id++)
            if (last[id] > goldLogit) goldRank++;

        return new PanelReadout(
            prompt, gold, best, best == gold, goldRank,
            Convert.ToBase64String(FloatBits(last)));
    }

    // The panel recorded by the donor, laid out by the identification name of the row.
    // The key is the name of the row, not the number in the array: the order of the record must not silently
    // swap the rows.
    private static IReadOnlyDictionary<string, PanelReadout> RecordedPanelById(
        JsonElement root, string field)
        => root.GetProperty(field).EnumerateArray().ToDictionary(
            row => row.GetProperty("id").GetString()!,
            row => new PanelReadout(
                row.GetProperty("prompt").GetString()!,
                row.GetProperty("gold_token_id").GetInt32(),
                row.GetProperty("predicted_token_id").GetInt32(),
                row.GetProperty("exact").GetBoolean(),
                row.GetProperty("target_rank").GetInt32(),
                string.Empty),
            StringComparer.Ordinal);

    // ── Measuring the memory expense ───────────────────────────────────────────

    // The allocations around one call, repeated a given number of times. The warm-up
    // is performed before the counter, so that the one-time preparation of the execution paths does not
    // get into the measurement. The thread counter counts all the allocations made by this
    // thread, and garbage collection does not reset it, so what is measured is precisely the expense,
    // not the remainder in memory.
    private static long MeasureAllocations(Func<Tensor> call, int repeats)
    {
        for (var i = 0; i < repeats; i++) call();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < repeats; i++) call();
        var after = GC.GetAllocatedBytesForCurrentThread();

        return after - before;
    }

    // ── Small helpers ───────────────────────────────────────────────────

    // An input tensor with reproducible but uneven values: equal
    // values would hide a mapping that carries an element to the wrong place.
    private static Tensor Filled(int[] dims, int seed)
    {
        var shape = new TensorShape(dims);
        var data = new float[shape.TotalElements];
        for (var i = 0; i < data.Length; i++)
            data[i] = -0.5f + (0.011f * ((i + seed) % 197));
        return new Tensor(data, shape);
    }

    // The fingerprint of a parameter set by the same rule as in the experiment's host: for
    // each parameter the rank, then all the dimensions, then all the values.
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank);
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }

        writer.Flush();
        return Sha256Hex(stream.ToArray());
    }

    // A receipt of the actually loaded assemblies of the product: the place, the file fingerprint
    // and the assembly identifier. The assemblies are taken from the used types themselves, not by
    // an assumed directory name.
    private static string NativeAssemblyReceipt()
    {
        var targets = new (string Human, System.Reflection.Assembly Assembly)[]
        {
            ("ядро тензоров, где находится проверяемая перестановка осей", typeof(TensorOps).Assembly),
            ("модель, которая эту перестановку вызывает во внимании", typeof(LlmModel).Assembly),
            ("обучатель, который делает учебные обновления", typeof(Trainer).Assembly),
        };

        var parts = new List<string>();
        foreach (var (human, assembly) in targets)
        {
            var name = assembly.GetName().Name ?? "БЕЗ_ИМЕНИ";
            if (string.IsNullOrEmpty(assembly.Location))
            {
                parts.Add($"{human} ({name}): расположение недоступно, отпечаток снять нельзя");
                continue;
            }

            var hash = Sha256Hex(File.ReadAllBytes(assembly.Location));
            parts.Add(
                $"{human} ({name}): файл {assembly.Location}, отпечаток {hash}, "
                + $"опознаватель сборки {assembly.ManifestModule.ModuleVersionId}");
        }

        return string.Join(Environment.NewLine, parts);
    }

    // The bytes of the text as token numbers: the UTF-8 encoding, without splitting into pieces,
    // without a start mark and an end mark.
    private static int[] Bytes(string text)
        => Encoding.UTF8.GetBytes(text).Select(value => (int)value).ToArray();

    // The bits of the numbers in the same order in which the experiment wrote them.
    private static byte[] FloatBits(IReadOnlyList<float> values)
    {
        var buffer = new byte[values.Count * 4];
        for (var index = 0; index < values.Count; index++)
            BitConverter.GetBytes(values[index]).CopyTo(buffer, index * 4);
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
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("ATS_REPOSITORY_ROOT_NOT_FOUND");
    }
}
