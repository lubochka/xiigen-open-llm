// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The remainder of the acceptance of the transfer "the logits of a fixed reference model are computed
// once" (card 13-dpo-reference-cache.md, the correction of 27 October on line 80:
// "compare the random stream state by the fields of the header and of each record, not
// by the text record; to check the comparer, take copies of snapshots already
// taken, zero additional updates and forward passes").
//
// What is already closed by other checks and is NOT repeated here. The sensitivity
// of the comparer to substitutions INSIDE records and the measurement of the blindness of the former text
// comparison live in `Tests/DpoReferenceScoreCacheTests.cs`
// (`RandomStateFieldComparisonSensitivityTests`). The life cycle of the answer memory
// on a warmed-up owner (an accepted restoration, a rejected restoration and
// a failure of an already started restoration) lives in the same place; it has its own training dose of
// three steps, and it is not moved here.
//
// What is closed here and was not in any check.
//
// First: the header of a snapshot. The comparer compares it by six separate
// facts, but not a single check showed that it will really refuse when
// only the header is substituted. At the same time the boundary of the former defect is measured:
// the text record DID SEE the header, and it was blind precisely inside
// the records. Without this measurement it is easy to conclude that the former comparison saw
// nothing at all, and thereby to overestimate the finding.
//
// Second: the cost of comparing saved copies. The former cost checks counted it
// inside a warmed-up scenario with three training steps. Here the comparison of copies goes
// separately, on a cold owner, and its cost is read from the real
// counters of the product: the capacity and four counters of the answer memory, the optimizer
// step counter and the weight values of the trained model. Not a single training step and not a single
// forward pass is called here at all.
//
// Third: carrying the position of the random stream through saving and restoration,
// where there is a stream at all, and an honestly named limit where there is none.
//
// A product limit that is named directly here, not made up. With a zero
// dropout probability the stream position is neither stored nor restored:
// `00.TensorCore/Layers/Dropout.cs:33-41` returns, with `_p == 0f`,
// a fixed pair of zeros, and `00.TensorCore/Layers/Dropout.cs:43-51` with
// `_p == 0f` silently exits without restoring anything. That is why
// `10.LoRA/LoraLinear.cs:128-143` and `10.LoRA/LoraLinear.cs:145-171` carry
// a constant zero in such a configuration, and the model snapshot
// (`03.TransformerModel/LlmModel.cs:286-319`) gets a zero position for each
// record. The training harness of this transfer is created with exactly zero dropout
// (the card forbids switching dropout on for the sake of a claim), so there is nothing in it on which
// "the sequence is reproduced after restoration" could be observed. This
// property is checked on the owner of the stream itself with non-zero dropout, without
// a model and without training, and its scope is named in the check itself.
//
// The budget. Not a single training step, not a single forward pass through a model, not
// a single backward pass, not a single optimizer update. The third check
// takes randomness from the dropout layer directly: this is not a pass of the model.
//
// What this coverage does NOT prove. It does not measure the quality of training, does not
// claim that the random trajectories spent by two training runs are equal, does not
// check continuation from disk and says nothing about the hits of a warmed-up
// answer memory.

namespace LlmFromScratch.Tests.ExperimentFixes;

using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using TensorCore.Randomness;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

public sealed class DpoReferenceCacheSavedCopyComparisonCostTests
{
    // The smallest usable model: a byte vocabulary, a short context, one layer.
    private static readonly ModelConfig Config = new()
    {
        VocabSize = 256, ContextLen = 8, HiddenDim = 8,
        NumLayers = 1, NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 16
    };

    // The seed of the dropout stream of the third check: fixed so that the numbers are always the same.
    private const ulong StreamSeed = 20261113UL;

    // The number of values in the tensor of the third check: one dropout element is one number drawn.
    private const int StreamDraws = 64;

    // The output of the measurements goes into the run log and does not stay in the executor's head.
    private readonly ITestOutputHelper _output;

    public DpoReferenceCacheSavedCopyComparisonCostTests(ITestOutputHelper output) => _output = output;

    // The snapshot header: five substitutions, one header field each.
    //
    // The comparer must name exactly the substituted field. And the former text
    // comparison is measured separately: it did see the header, so the former defect
    // was blindness inside the records, not blindness in general. The snapshots are assembled
    // by hand, without a model and without a disk: the cost of this check is zero by construction.
    [Fact]
    public void HeaderSubstitutionsAreNamedByTheFieldComparisonAndTheOldTextComparisonSawExactlyThose()
    {
        // One source snapshot for all the header substitutions.
        var expected = HandBuiltSnapshot();
        // The heading of the measured table: one row for each header substitution.
        _output.WriteLine("| подмена заголовка | расхождений у сравнителя по полям | прежнее сравнение по тексту |");

        // Each substitution is checked separately: the field name in the reported mismatch must be the right one.
        foreach (var (name, field, mutated) in HeaderSubstitutions(expected))
        {
            // The field-by-field comparer must name at least one mismatch.
            var differences = RandomStateFieldAssertions.Differences(expected, mutated);
            Assert.NotEmpty(differences);
            // And moreover name exactly the substituted header field, not some other one.
            Assert.Contains(differences, difference => difference.Contains(field, StringComparison.Ordinal));
            // The asserting wrapper must refuse on this substitution by contract, not fail itself.
            var failure = Assert.ThrowsAny<Exception>(
                () => RandomStateFieldAssertions.AssertEqual(expected, mutated));
            // The refusal must be a refusal of precisely this comparison contract.
            Assert.StartsWith(
                "Состояние случайного потока различается по полям:", failure.Message, StringComparison.Ordinal);

            // Measurement of the former comparison: the text record prints the header fields,
            // so it was bound to notice a header substitution. The expectation is written out
            // from the record's printing rule, not taken from the observed output.
            var oldTextComparisonSawIt = !string.Equals(
                expected.ToString(), mutated.ToString(), StringComparison.Ordinal);
            Assert.True(
                oldTextComparisonSawIt,
                $"подмена «{name}»: прежнее сравнение по тексту её не заметило, запись измерения нужно поправить");
            // A row of the measured table goes into the run log.
            _output.WriteLine($"| {name} | {differences.Count} | заметило |");
        }

        // The contrast that is the boundary of the former defect: the same text record
        // does not see a substitution INSIDE a record, although it saw the header in all five cases.
        var cursorMutated = WithEntries(
            expected,
            expected.Entries[0] with { ConsumedCursor = expected.Entries[0].ConsumedCursor + 1 },
            expected.Entries[1]);
        // The former comparison considers such a snapshot to be the same: the records do not get into the text.
        Assert.Equal(expected.ToString(), cursorMutated.ToString());
        // But the field-by-field comparer names exactly the stream position.
        Assert.Contains(
            RandomStateFieldAssertions.Differences(expected, cursorMutated),
            difference => difference.Contains("израсходованная позиция потока", StringComparison.Ordinal));
        // The outcome of the measurement for the log: five header substitutions are visible, a substitution inside a record is not.
        _output.WriteLine("| изменена позиция потока внутри записи | 1 | пропустило |");
    }

    // Comparing saved copies: the product rejects the substituted ones, and it costs nothing.
    //
    // The negative examples taken are exactly those named in the card: everything
    // as before, one stream position changed; and separately, everything as before, one
    // header fact changed. Both are run through the product path of continuation
    // admission, not through the test harness. The cost is read from the real
    // counters of the product.
    [Fact]
    public void ComparingSavedCopiesRefusesTheMutatedOnesAndCostsNoForwardPassAndNoUpdate()
    {
        // The temporary results directories are cleaned up after the check.
        using var roots = new TempRoots();
        // A pair of models, adapters, seeds and a tokenizer of one small harness.
        var fixture = Fixture();
        // The training recipient is precisely the adapters of the trained model.
        var recipient = DpoProjectLoraRecipient.Capture(
            fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        // The fingerprint of the model shape: it binds the snapshot to this topology.
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        // The fingerprint of the adapter settings: it binds the snapshot to this fine-tuning configuration.
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        // The execution profile is taken from a real pair of exact material.
        var profile = DpoExecutionProfile.Capture(Batches(fixture.Tokenizer)[0].Batch, recipient.Bindings);

        // A saved copy of the random stream state: taken from a real model.
        var savedRandom = fixture.Policy.CaptureRandomState(topology, identity, 1);
        // A saved copy of the optimizer state of the same recipient.
        var savedOptimizer = SavedOptimizerSnapshot(recipient);
        // The continuation proof is issued for this pair of saved copies.
        var proof = DpoContinuationProof.IssueVerified(
            profile, savedOptimizer, savedRandom, "fix-lc-saved-copy-comparison-cost", () => true);

        // An owner with an assigned answer memory capacity and a real random state seam.
        var owner = DpoTrainer.CreateForProjectLora(
            fixture.Policy, fixture.Reference, roots.Next("saved-copy-cost"),
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient, profile, proof, null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            2);

        // The state before the comparison: capacity two and not a single access to the answer memory.
        Assert.Equal((2, 0, 0, 0, 0), owner.ReferenceScoreCacheCounters);
        // The optimizer step before the comparison: zero, because there was not a single update.
        Assert.Equal(0, owner.ExportOptimizerState().Step);
        // The optimizer bytes and the weight values are remembered for a comparison afterwards.
        var optimizerBefore = owner.ExportOptimizerState().ToBytes();
        var weightsBefore = Values(fixture.Policy);

        // The first copy: the same values in separate record instances. This is how
        // comparison by value is checked, not the coincidence of references to the set.
        var identicalCopy = savedRandom with
        {
            Entries = savedRandom.Entries.Select(entry => entry with { }).ToList()
        };
        // The second copy: everything as before, one stream position changed.
        var cursorCopy = savedRandom with
        {
            Entries = savedRandom.Entries
                .Select((entry, index) => index == 0
                    ? entry with { ConsumedCursor = entry.ConsumedCursor + 1 }
                    : entry)
                .ToList()
        };
        // The third copy: everything as before, one header fact changed, the snapshot step.
        var headerCopy = savedRandom with { RandomStateStep = savedRandom.RandomStateStep + 1 };

        // The comparison contract and the product admission are linked right here: first
        // the comparer names a mismatch, then the product must refuse on it.
        Assert.Empty(RandomStateFieldAssertions.Differences(savedRandom, identicalCopy));
        Assert.Contains(
            RandomStateFieldAssertions.Differences(savedRandom, cursorCopy),
            difference => difference.Contains("израсходованная позиция потока", StringComparison.Ordinal));
        Assert.Contains(
            RandomStateFieldAssertions.Differences(savedRandom, headerCopy),
            difference => difference.Contains("шаг снимка", StringComparison.Ordinal));

        // A copy with one changed stream position must be rejected by the admission.
        Assert.Throws<DpoMutationAdmissionException>(
            () => owner.TryRestoreContinuationState(cursorCopy, savedOptimizer));
        // A copy with one changed header fact must be rejected too.
        Assert.Throws<DpoMutationAdmissionException>(
            () => owner.TryRestoreContinuationState(headerCopy, savedOptimizer));

        // Both refusals happened before the mutation: the optimizer and the weights did not move.
        Assert.Equal(optimizerBefore, owner.ExportOptimizerState().ToBytes());
        Assert.Equal(weightsBefore, Values(fixture.Policy));

        // An unchanged copy must be accepted: otherwise the refusals above would distinguish
        // nothing and the check would be empty.
        Assert.True(owner.TryRestoreContinuationState(identicalCopy, savedOptimizer));
        // The accepted restoration carried over the step of the saved copy, and only it.
        Assert.Equal(savedOptimizer.Step, owner.ExportOptimizerState().Step);
        // Comparing the copies did not touch the weights of the trained model in any of the three cases.
        Assert.Equal(weightsBefore, Values(fixture.Policy));
        // The frozen reference stayed frozen: comparing the copies did not touch it.
        Assert.All(fixture.Reference.Parameters(), parameter => Assert.False(parameter.Value.RequiresGrad));

        // The main thing about the cost: the whole comparison of three copies did not cost a single access to
        // the reference answer memory. The counters of the product stayed exactly the same.
        Assert.Equal((2, 0, 0, 0, 0), owner.ReferenceScoreCacheCounters);
        // The measured cost goes into the run log as a human-readable line.
        _output.WriteLine(
            "цена сверки трёх сохранённых копий: обращений к памяти ответов 0, попаданий 0,"
            + " промахов 0, записей 0; учебных шагов не вызывалось, значит прямых проходов"
            + " и обновлений оптимизатора ноль");
    }

    // Carrying the random stream position: where there is a stream, and the limit where there is none.
    //
    // The scope of this check is named directly: this is the contract of the dropout layer itself,
    // which owns the stream, not a claim about the equality of the randomness spent
    // inside a training step. The model takes no part here, there is no training.
    [Fact]
    public void TheStreamPositionResumesWhereThereIsAStreamAndIsNotStoredWithoutDropout()
    {
        // A stream with non-zero dropout and a fixed seed: here the position really moves.
        var stream = new Dropout(0.25f, StreamSeed);
        // An input of ones: any change at the output is created only by dropout.
        var input = new Tensor(
            Enumerable.Repeat(1f, StreamDraws).ToArray(), new TensorShape(8, 8));

        // The first draw of randomness: this is exactly "the start of the stream".
        var firstDraw = stream.Forward(input, training: true).Data.ToArray();
        // A saved copy of the stream state exactly after the first draw.
        var saved = stream.CaptureDeterministicState();
        // The second draw: a continuation of the same stream, not its start.
        var secondDraw = stream.Forward(input, training: true).Data.ToArray();
        // The return to the saved copy of the state.
        stream.RestoreDeterministicState(saved);
        // The third draw after the return must repeat exactly the second one.
        var afterRestore = stream.Forward(input, training: true).Data.ToArray();

        // The main property: after restoration the sequence is reproduced.
        Assert.Equal(secondDraw, afterRestore);
        // And it differs from the start of the stream, otherwise "is reproduced" would be an empty phrase.
        Assert.NotEqual(firstDraw, secondDraw);
        // "Starts anew" is something else: a new stream of the same seed gives the first draw.
        var freshStream = new Dropout(0.25f, StreamSeed);
        Assert.Equal(firstDraw, freshStream.Forward(input, training: true).Data.ToArray());

        // The position is counted by the numbers drawn: one number for each input element.
        // The expectation is derived from the body of the layer, not taken from the observed output.
        Assert.Equal(new SplitMix64RandomState(StreamSeed, (ulong)StreamDraws), saved);
        // After the return and the third draw the position is again at two portions.
        Assert.Equal(
            new SplitMix64RandomState(StreamSeed, (ulong)(StreamDraws * 2)),
            stream.CaptureDeterministicState());

        // The named product limit: with zero dropout there is no position at all.
        var withoutDropout = new Dropout(0f, StreamSeed);
        // Taking the state gives a fixed pair of zeros, not a seed and a position.
        Assert.Equal(new SplitMix64RandomState(0, 0), withoutDropout.CaptureDeterministicState());
        // Restoring a non-zero position silently changes nothing.
        withoutDropout.RestoreDeterministicState(new SplitMix64RandomState(StreamSeed, 7UL));
        Assert.Equal(new SplitMix64RandomState(0, 0), withoutDropout.CaptureDeterministicState());

        // The same transfer harness is created with zero dropout, so in the snapshot
        // of a real model the position of each record is zero. This is a consequence of the limit
        // above, and here it is checked on a real snapshot, not assumed.
        var fixture = Fixture();
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        var snapshot = fixture.Policy.CaptureRandomState(topology, identity, 1);
        // There are as many records as installed adapters, and the list is not empty.
        Assert.NotEmpty(snapshot.Entries);
        // Each record has a zero stream position: there is nothing here that would spend the stream.
        Assert.All(snapshot.Entries, entry => Assert.Equal(0UL, entry.ConsumedCursor));
        // An observation for the log: the record seeds are printed as an observation, not as an expectation.
        foreach (var entry in snapshot.Entries)
            _output.WriteLine(
                $"запись «{entry.AdapterKey}»: область потока «{entry.StreamDomain}»,"
                + $" зерно установки {entry.InitializationSeed}, зерно отсева {entry.DropoutSeed},"
                + $" позиция потока {entry.ConsumedCursor} (наблюдение)");
    }

    /// <summary>A snapshot assembled by hand: a header and two records of two adapters.</summary>
    private static LlmModelRandomStateSnapshot HandBuiltSnapshot() => new(
        LlmModelRandomStateSnapshot.CurrentFormatVersion,
        LlmModelRandomStateSnapshot.CurrentAlgorithm,
        new List<LlmModelRandomStateEntry>
        {
            new("blocks.0.attn.q_proj", "policy.dropout", 11UL, 22UL, 33UL),
            new("blocks.0.attn.v_proj", "policy.dropout", 44UL, 55UL, 66UL)
        },
        "topology-sha256-of-the-fixture",
        "lora-configuration-sha256-of-the-fixture",
        2);

    /// <summary>The same snapshot with another set of records and the same header.</summary>
    private static LlmModelRandomStateSnapshot WithEntries(
        LlmModelRandomStateSnapshot source,
        params LlmModelRandomStateEntry[] entries)
        => source with { Entries = new List<LlmModelRandomStateEntry>(entries) };

    /// <summary>Five header substitutions: one header fact per case.</summary>
    private static IReadOnlyList<(string Name, string Field, LlmModelRandomStateSnapshot Mutated)>
        HeaderSubstitutions(LlmModelRandomStateSnapshot source) =>
    [
        ("изменена версия записи", "версия записи",
            source with { FormatVersion = source.FormatVersion + 1 }),
        ("изменено устройство потока", "устройство потока",
            source with { Algorithm = source.Algorithm + "-changed" }),
        ("изменён отпечаток топологии", "отпечаток топологии",
            source with { TopologySha256 = source.TopologySha256 + "-changed" }),
        ("изменён отпечаток настройки адаптеров", "отпечаток настройки адаптеров",
            source with { LoraConfigurationSha256 = source.LoraConfigurationSha256 + "-changed" }),
        ("изменён шаг снимка", "шаг снимка",
            source with { RandomStateStep = source.RandomStateStep + 1 })
    ];

    // A valid saved copy of the optimizer state of the same recipient:
    // a real binding key and a real parameter shape, the moments are zero.
    private static AdamWPortableState SavedOptimizerSnapshot(DpoProjectLoraRecipient recipient)
    {
        // The recipient's first binding: its key and shape are known to be valid.
        var binding = recipient.Bindings[0];
        // The length of the parameter data: both zero moments are created from it.
        var length = binding.Parameter.Value.Data.Length;
        // A snapshot of one parameter at step one.
        return new AdamWPortableState(
            AdamWPortableState.CurrentFormatVersion,
            1,
            [new AdamWPortableParameterState(
                binding.Key,
                binding.Parameter.Value.Shape.Dimensions,
                new float[length],
                new float[length])]);
    }

    // All the numbers of the model in declaration order as one flat list.
    private static List<float> Values(LlmModel model)
    {
        // The accumulator of the values of all the parameters.
        var values = new List<float>();
        // The values are added parameter by parameter.
        foreach (var parameter in model.Parameters())
            values.AddRange(parameter.Value.Data);
        return values;
    }

    // One small harness: a pair of models, adapters with zero dropout, seeds, a tokenizer.
    private sealed record ModelFixture(
        LlmModel Policy, LlmModel Reference, BpeTokenizer Tokenizer,
        LoraConfig Lora, LoraPairRandomSeedAuthority Seeds, IReadOnlyList<LoraLinear> Adapters);

    private static ModelFixture Fixture()
    {
        // The trained and the frozen models have the same size.
        var policy = PlainModel();
        var reference = PlainModel();
        // The adapter settings are exactly those in the neighbouring checks of this transfer.
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        // Fixed seeds: the pair of adapters is created reproducibly.
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        // Creating the pair of adapters is preparation, not training.
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy, reference, lora, seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain, seeds.ReferenceDropoutStreamDomain);
        // The reference is frozen: its parameters receive no gradient.
        foreach (var parameter in reference.Parameters())
            parameter.Value.RequiresGrad = false;
        return new(policy, reference, Tokenizer(), lora, seeds, applied.FirstModelAdapters);
    }

    // Two pairs of exact material: needed only for taking the execution profile.
    private static IReadOnlyList<DpoVectorBatch> Batches(BpeTokenizer tokenizer)
        => new (string Prompt, string Chosen, string Rejected)[] { ("a", "b", "cc"), ("d", "ee", "f") }
            .Select(row => new DpoVectorBatch(
                DpoExactPairMaterial.CreateBatch(
                    tokenizer, row.Prompt, row.Chosen, row.Rejected,
                    DpoTrainerPairCustoms.CreateAdmitted(
                        row.Prompt, row.Chosen, row.Rejected,
                        DpoPairSideAuthorKind.DeterministicGenerator,
                        DpoPairSideAuthorKind.DeterministicGenerator, "simulation").Admission),
                [1f, 0f]))
            .ToArray();

    // The tokenizer is trained on a tiny string: this is data preparation.
    private static BpeTokenizer Tokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return tokenizer;
    }

    // A small model with a reproducible fill of numbers.
    private static LlmModel PlainModel()
    {
        // Creating a model of the given configuration.
        var model = new LlmModel(Config);
        // A fixed seed: the same numbers in each run.
        var random = new Random(73);
        // Bias vectors are filled with ones, matrices with small numbers around zero.
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }

    // A server-issued permission in the test: a real external admission is not needed here.
    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        // The permission is issued as an ordinary releasable object.
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();

        // This issue has no resources of its own.
        public void Dispose()
        {
        }
    }

    // Temporary results directories that are cleaned up after the check.
    private sealed class TempRoots : IDisposable
    {
        // The common root of all the directories of one check.
        private readonly string _root =
            Path.Combine(Path.GetTempPath(), "fix-lc-cost-" + Guid.NewGuid().ToString("N"));

        // The next named directory inside the common root.
        public string Next(string name)
        {
            // The full path is assembled from the common root.
            var path = Path.Combine(_root, name);
            // The directory is created in advance: the trainer's creator may expect it to exist.
            Directory.CreateDirectory(path);
            return path;
        }

        // Cleaning up the common root after the check.
        public void Dispose()
        {
            try
            {
                // The root is deleted entirely together with all its content.
                if (Directory.Exists(_root))
                    Directory.Delete(_root, recursive: true);
            }
            catch (IOException)
            {
                // A temporary directory must not make the check fail.
            }
        }
    }
}
