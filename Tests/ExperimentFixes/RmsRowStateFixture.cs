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

// The common harness of the acceptance of the transfer "LogSoftmax works faster along the last axis".
//
// Only what the transfer card names as common is here: the loader of the
// trained initial state, the reading of the saved data and the accounting of the expense.
// There are no copies of the kernel under check and no copies of the trainer here, and there must not be: the acceptance
// must go by the same product path as an ordinary caller.
//
// Two devices that define the design of this file.
// The first: the trained weights are not copied into the tests. The passport refers to one
// shared immutable trained start and fixes its bytes by fingerprints that
// are compared BEFORE any comparison of numbers. So a silent substitution of the donor is visible, and
// the repository does not grow by copies of weights of three hundred kilobytes for each check.
// The second: the comparison goes bit by bit and not by a tolerance. With a tolerance a divergence can be
// hidden by weakening the tolerance; with a comparison of the representations of numbers it cannot.

// One reading taken from the panel. The fields repeat those recorded by the donor and by the
// saved results of the experiment, so the comparison goes field by field.
internal sealed record RmsRowReadout(
    string Prompt,
    int GoldId,
    int PredictedId,
    bool Exact,
    double Nll,
    int GoldRank,
    int ArgmaxOrderRank,
    string LastLogitsBase64);

// The restored trained start together with everything that is needed for its check.
internal sealed record RmsRowRestoredStart(
    LlmModel Model,
    IReadOnlyList<AdamWParameterBinding> Bindings,
    AdamW Optimizer,
    Trainer Trainer,
    AdamWPortableState DonorOptimizerState,
    LlmModelRandomStateSnapshot DonorRandomState,
    string TopologySha256,
    string LoraConfigurationSha256,
    IReadOnlyList<Parameter> Trainable,
    IReadOnlyList<Parameter> Frozen,
    IReadOnlyList<int[]> TrainSequences);

internal static class RmsRowStateFixture
{
    // The identifying name of the passport of this acceptance.
    public const string FixtureId = "RmsRowReduce01";

    // ── The passport and the bytes of the donor ──────────────────────────────────

    // The passport lies in the repository, not in the build folder: the path does not depend on
    // where the run is launched from.
    public static JsonDocument OpenManifest()
    {
        var path = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", FixtureId, "manifest.json");
        if (!File.Exists(path))
            throw new FileNotFoundException("RMS_ROW_FIXTURE_MANIFEST_NOT_FOUND:" + path, path);
        return JsonDocument.Parse(File.ReadAllBytes(path));
    }

    // The donor stays in its place: the check reads it but does not duplicate it.
    // A mismatch of the fingerprint, an absent file or a pointer instead of the weights
    // is a concrete setup defect before the first pass of the model and not a reason
    // to pick another model.
    public static string VerifyDonorAndGetPath(JsonElement manifest)
    {
        var donor = Path.Combine(
            RepositoryRoot(),
            manifest.GetProperty("donor_relative_path").GetString()!
                .Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(donor))
            throw new DirectoryNotFoundException("RMS_ROW_DONOR_DIRECTORY_NOT_FOUND:" + donor);

        // Each fixed file is compared whole by its content.
        foreach (var pinned in manifest.GetProperty("whole_file_sha256").EnumerateObject())
        {
            var path = Path.Combine(donor, pinned.Name);
            if (!File.Exists(path))
                throw new FileNotFoundException("RMS_ROW_DONOR_FILE_NOT_FOUND:" + path, path);

            var bytes = File.ReadAllBytes(path);
            var actual = Sha256Hex(bytes);
            if (actual != pinned.Value.GetString())
            {
                throw new InvalidOperationException(
                    $"RMS_ROW_DONOR_FINGERPRINT_MISMATCH:{pinned.Name}:ожидался "
                    + $"{pinned.Value.GetString()}, прочитан {actual}");
            }
        }

        // The declared sizes are compared too: a large file storage pointer
        // instead of the real weights weighs differently and must be noticed.
        foreach (var declared in manifest.GetProperty("file_bytes").EnumerateObject())
        {
            var length = new FileInfo(Path.Combine(donor, declared.Name)).Length;
            if (length != declared.Value.GetInt64())
            {
                throw new InvalidOperationException(
                    $"RMS_ROW_DONOR_SIZE_MISMATCH:{declared.Name}:объявлено "
                    + $"{declared.Value.GetInt64()}, прочитано {length}");
            }
        }

        return donor;
    }

    // The sealed results of the experiment are the reference for the four training updates.
    // Their bytes are fixed too, otherwise the reference could be silently rewritten.
    public static JsonDocument OpenSealedArm(JsonElement manifest, string arm)
    {
        var gold = manifest.GetProperty("independent_gold_ru");
        var armEntry = gold.GetProperty("arms").GetProperty(arm);
        var path = Path.Combine(
            RepositoryRoot(),
            gold.GetProperty("experiment_results_relative_root").GetString()!
                .Replace('/', Path.DirectorySeparatorChar),
            armEntry.GetProperty("file").GetString()!.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(path))
            throw new FileNotFoundException("RMS_ROW_SEALED_ARM_NOT_FOUND:" + path, path);

        var bytes = File.ReadAllBytes(path);
        var actual = Sha256Hex(bytes);
        if (actual != armEntry.GetProperty("sha256").GetString())
        {
            throw new InvalidOperationException(
                $"RMS_ROW_SEALED_ARM_FINGERPRINT_MISMATCH:{arm}:ожидался "
                + $"{armEntry.GetProperty("sha256").GetString()}, прочитан {actual}");
        }

        return JsonDocument.Parse(bytes);
    }

    // The recorded panel by the identifying name of the field, laid out by the prompt.
    // The key is the prompt and not the number in the array: the order of the record must not silently
    // swap the rows.
    public static IReadOnlyDictionary<string, RmsRowReadout> RecordedPanel(
        JsonElement root, string field)
        => root.GetProperty(field).EnumerateArray().ToDictionary(
            row => row.GetProperty("prompt").GetString()!,
            row => new RmsRowReadout(
                row.GetProperty("prompt").GetString()!,
                row.GetProperty("gold_token_id").GetInt32(),
                row.GetProperty("predicted_token_id").GetInt32(),
                row.GetProperty("teacher_forced_exact").GetBoolean(),
                row.GetProperty("target_nll").GetDouble(),
                row.GetProperty("gold_rank").GetInt32(),
                row.GetProperty("argmax_order_rank").GetInt32(),
                Convert.ToBase64String(FloatBits(
                    row.GetProperty("last_logits").EnumerateArray()
                        .Select(value => value.GetSingle()).ToArray()))),
            StringComparer.Ordinal);

    // ── Restoring the assigned trained beginning ───────────────────────

    // The order of the steps is taken from the transfer card verbatim: construction with
    // a deterministic seed, attachment of the low-rank adapters in the
    // assigned random stream, loading of the trained weights, optimizer
    // bindings only for the actually attached parameters, import of the full
    // optimizer state with a requirement on the step number, restoring the
    // state of the random number generator and creating the trainer.
    public static RmsRowRestoredStart Restore(JsonElement manifest, string donorPath)
    {
        var model = BuildModel(manifest);
        var bindings = AdapterBindings(model, manifest);

        // The trained weights are read from the shared donor as a stream, without a copy into the check.
        using (var weights = new FileStream(
                   Path.Combine(donorPath, "S0.weights.bin"),
                   FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            weights.Position = 0;
            model.LoadCheckpoint(weights);
        }

        // The trainable and the frozen arrays are split before training by the same
        // sign as in the experiment's host: an empty set is impermissible.
        var trainable = model.Parameters().Where(p => p.Value.RequiresGrad).ToArray();
        var frozen = model.Parameters().Where(p => !p.Value.RequiresGrad).ToArray();
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("RMS_ROW_MISSING_TRAINABLE_OR_FROZEN_STATE");

        // The optimizer is created with the configuration declared by the donor and receives
        // the full saved state. A refusal of the import is an error and not a quiet start
        // with zero accumulated gradient estimates.
        var optimizerSettings = manifest.GetProperty("training_ru").GetProperty("optimizer");
        var optimizer = new AdamW(
            beta1: optimizerSettings.GetProperty("beta1").GetSingle(),
            beta2: optimizerSettings.GetProperty("beta2").GetSingle(),
            weightDecay: optimizerSettings.GetProperty("weightDecay").GetSingle(),
            eps: optimizerSettings.GetProperty("eps").GetSingle());

        var donorOptimizer = AdamWPortableState.FromBytes(
                File.ReadAllBytes(Path.Combine(donorPath, "S0.optimizer.bin")))
            ?? throw new InvalidOperationException("RMS_ROW_OPTIMIZER_STATE_UNREADABLE");

        var declaredStep = manifest.GetProperty("restored_state_ru")
            .GetProperty("optimizer_step").GetInt32();
        if (donorOptimizer.Step != declaredStep)
        {
            throw new InvalidOperationException(
                $"RMS_ROW_OPTIMIZER_STEP_MISMATCH:объявлен {declaredStep}, "
                + $"прочитан {donorOptimizer.Step}");
        }

        if (!optimizer.TryImportPortableState(bindings, donorOptimizer))
            throw new InvalidOperationException("RMS_ROW_OPTIMIZER_IMPORT_REFUSED");

        // The state of the random number generator is restored under the same
        // identification strings that the donor declared.
        var identity = manifest.GetProperty("identity_literals_ru");
        var topologySha = Sha256Text(identity.GetProperty("topology_literal").GetString()!);
        var loraSha = Sha256Text(identity.GetProperty("lora_literal").GetString()!);
        var donorRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes(Path.Combine(donorPath, "S0.rng.json")))
            ?? throw new InvalidOperationException("RMS_ROW_RANDOM_STATE_UNREADABLE");
        model.RestoreRandomState(donorRandom, new LlmModelRandomStateIdentity(topologySha, loraSha));

        // The trainer is assembled from the configuration declared by the passport: if the passport
        // is edited by hand, the actual training will change, and the recorded losses
        // will stop matching. The configuration cannot diverge from the check silently.
        var trainerSettings = manifest.GetProperty("training_ru").GetProperty("trainer");
        var trainer = new Trainer(new TrainingConfig
        {
            BatchSize = trainerSettings.GetProperty("BatchSize").GetInt32(),
            SeqLen = trainerSettings.GetProperty("SeqLen").GetInt32(),
            WarmupSteps = trainerSettings.GetProperty("WarmupSteps").GetInt32(),
            TotalSteps = trainerSettings.GetProperty("TotalSteps").GetInt32(),
            MaxLr = trainerSettings.GetProperty("MaxLr").GetSingle(),
            MinLr = trainerSettings.GetProperty("MinLr").GetSingle(),
            GradClipNorm = trainerSettings.GetProperty("GradClipNorm").GetSingle(),
            GradAccumSteps = trainerSettings.GetProperty("GradAccumSteps").GetInt32(),
            WeightDecay = trainerSettings.GetProperty("WeightDecay").GetSingle(),
        });

        // The training sequences are the bytes of the prompt and of the answer in a row, without
        // a separator and without an answer mask: the training goes over the whole sequence,
        // as in the original experiment.
        var rows = manifest.GetProperty("panel_rows_ru");
        var sequences = manifest.GetProperty("training_ru").GetProperty("call_order")
            .EnumerateArray()
            .Select(id => rows.GetProperty(id.GetString()!))
            .Select(row => Bytes(
                row.GetProperty("prompt").GetString()! + row.GetProperty("answer").GetString()!))
            .ToArray();

        return new RmsRowRestoredStart(
            model, bindings, optimizer, trainer, donorOptimizer, donorRandom,
            topologySha, loraSha, trainable, frozen, sequences);
    }

    // The model is built of exactly the structure that the donor declared. The deterministic
    // seed covers only the constructor: after the weights are loaded the seeds have no effect.
    private static LlmModel BuildModel(JsonElement manifest)
    {
        var model = manifest.GetProperty("model_ru");
        var seeds = manifest.GetProperty("seeds_ru");
        var lora = manifest.GetProperty("lora_ru");

        LlmModel built;
        using (Initializers.UseDeterministicSeed(seeds.GetProperty("construction_seed").GetUInt64()))
        {
            built = new LlmModel(new ModelConfig
            {
                VocabSize = model.GetProperty("VocabSize").GetInt32(),
                ContextLen = model.GetProperty("ContextLen").GetInt32(),
                HiddenDim = model.GetProperty("HiddenDim").GetInt32(),
                NumLayers = model.GetProperty("NumLayers").GetInt32(),
                NumHeads = model.GetProperty("NumHeads").GetInt32(),
                NumKvHeads = model.GetProperty("NumKvHeads").GetInt32(),
                FfnHiddenDim = model.GetProperty("FfnHiddenDim").GetInt32(),
                RopeTheta = model.GetProperty("RopeTheta").GetSingle(),
                RmsNormEps = model.GetProperty("RmsNormEps").GetSingle(),
            });
        }

        LoraApplicator.ApplySeeded(
            built,
            new LoraConfig
            {
                Rank = lora.GetProperty("Rank").GetInt32(),
                Alpha = lora.GetProperty("Alpha").GetSingle(),
                Dropout = lora.GetProperty("Dropout").GetSingle(),
                TargetModules = lora.GetProperty("TargetModules").EnumerateArray()
                    .Select(value => value.GetString()!).ToArray(),
            },
            seeds.GetProperty("lora_seed").GetUInt64(),
            seeds.GetProperty("stream_domain").GetString()!);

        return built;
    }

    // The bindings of the optimizer state are built only for the ACTUALLY
    // attached adapters of the assigned projections and by the identity of the references to their
    // parameters, while the keys are taken from the real checkpoint entries and
    // ordered by the order of characters. Taking all the parameters or another
    // order is not allowed: the import of the saved accumulated gradient estimates is tied
    // precisely to this set and order.
    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(
        LlmModel model, JsonElement manifest)
    {
        var targets = manifest.GetProperty("lora_ru").GetProperty("TargetModules")
            .EnumerateArray().Select(value => value.GetString()!).ToArray();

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
            throw new InvalidOperationException("RMS_ROW_ADAPTER_BINDINGS_EMPTY");

        return bindings;
    }

    // ── Reading one row of the panel ──────────────────────────────────────────

    // One diagnostic pass over the prompt without an update. The convention
    // repeats the experiment's host verbatim: the bytes of the prompt go in, the last
    // position is read, the largest value is taken by a strict comparison, and the sum
    // of the exponentials is computed in double precision. The precision is essential here:
    // if the sum is computed in single precision, the measure of error will diverge in the ninth digit with
    // the very same logits, and the comparison will become falsely red.
    public static RmsRowReadout Observe(LlmModel model, string prompt, string answer)
    {
        var ids = Bytes(prompt);
        var input = new Tensor(
            ids.Select(id => (float)id).ToArray(), new TensorShape(1, ids.Length));

        var logits = model.Forward(input, training: false);

        var vocab = model.Config.VocabSize;
        var offset = (ids.Length - 1) * vocab;
        var last = logits.Data.AsSpan(offset, vocab).ToArray();

        var max = double.NegativeInfinity;
        var best = 0;
        for (var id = 0; id < vocab; id++)
            if (last[id] > max) { max = last[id]; best = id; }

        double sum = 0;
        for (var id = 0; id < vocab; id++) sum += Math.Exp(last[id] - max);

        var gold = Bytes(answer)[0];
        var goldLogit = last[gold];
        var nll = max + Math.Log(sum) - goldLogit;

        // The strict rank counts only strictly greater values. The ordinal rank
        // additionally resolves ties by the smaller number, as the experiment recorded it.
        var goldRank = 1;
        var argmaxOrderRank = 1;
        for (var id = 0; id < vocab; id++)
        {
            var value = last[id];
            if (value > goldLogit) { goldRank++; argmaxOrderRank++; }
            else if (value == goldLogit && id < gold) argmaxOrderRank++;
        }

        return new RmsRowReadout(
            prompt, gold, best, best == gold, nll, goldRank, argmaxOrderRank,
            Convert.ToBase64String(FloatBits(last)));
    }

    // ── Accounting of the state ─────────────────────────────────────────────

    // The fingerprint of a set of parameters by the same rule as in the experiment's host: for
    // each parameter in the declared order the rank, then all the dimensions,
    // then all the values in binary form.
    public static string ParametersHash(IEnumerable<Parameter> parameters)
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

    // A receipt about the actually loaded product assemblies: the place, the fingerprint and
    // the assembly identifier. Without it one cannot say exactly which bytes computed
    // this result, and in a sensitivity check this is the main thing.
    // The assemblies are taken from the types actually used and not by a presumed name:
    // the name of a project directory and the simple name of an assembly are different things, and a search by
    // the directory name would silently give "not loaded" instead of a receipt.
    public static string NativeAssemblyReceipt()
    {
        var targets = new (string Human, System.Reflection.Assembly Assembly)[]
        {
            ("ядро тензоров, где находится проверяемое суммирование", typeof(TensorOps).Assembly),
            ("модель, которая вызывает нормализацию", typeof(LlmModel).Assembly),
            ("обучатель, который делает учебные обновления", typeof(Trainer).Assembly),
        };

        var parts = new List<string>();
        foreach (var (human, assembly) in targets)
        {
            var name = assembly.GetName().Name ?? "БЕЗ_ИМЕНИ";
            if (string.IsNullOrEmpty(assembly.Location))
            {
                parts.Add($"{human} ({name}): расположение недоступно, отпечаток файла снять нельзя");
                continue;
            }

            var hash = Sha256Hex(File.ReadAllBytes(assembly.Location));
            var moduleId = assembly.ManifestModule.ModuleVersionId;
            parts.Add(
                $"{human} ({name}): файл {assembly.Location}, отпечаток {hash}, "
                + $"опознаватель сборки {moduleId}");
        }

        return string.Join(Environment.NewLine, parts);
    }

    // ── Small helpers ───────────────────────────────────────────────────

    // The bytes of the text as token numbers: the UTF-8 encoding, without splitting into pieces,
    // without a start mark and an end mark.
    public static int[] Bytes(string text)
        => Encoding.UTF8.GetBytes(text).Select(value => (int)value).ToArray();

    // The bits of the numbers in the same order in which the donor and the experiment wrote them.
    public static byte[] FloatBits(IReadOnlyList<float> values)
    {
        var buffer = new byte[values.Count * 4];
        for (var index = 0; index < values.Count; index++)
            BitConverter.GetBytes(values[index]).CopyTo(buffer, index * 4);
        return buffer;
    }

    public static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The fingerprint of a string is computed without a byte order mark, as in the experiment's host.
    public static string Sha256Text(string literal)
        => Sha256Hex(new UTF8Encoding(false).GetBytes(literal));

    // The climb from the build folder to the repository root: the path does not depend on the place of launch.
    public static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("RMS_ROW_REPOSITORY_ROOT_NOT_FOUND");
    }
}
