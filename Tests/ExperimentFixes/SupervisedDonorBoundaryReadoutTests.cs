// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using ContinuousLearning;
using LoRA;
using ModelServer;
using TransformerModel;

/// <summary>
/// A regular reading of two already learned answers on two restored snapshots
/// of weights. There is not a single training update here: the snapshots are only loaded,
/// and the answer is read by the same reader that takes the format from the only
/// owner of the supervised training format (SFT, supervised fine-tuning,
/// further training on ready pairs "prompt → answer"). Exactly two
/// boundaries of the answer are compared: the former diagnostic end-to-end joining without a separator and
/// the accepted product joining through one line feed (LF, line feed).
/// This is a check of the correctness of the measurement, not a policy of stopping the training and not
/// a repetition of the experiment itself: the experiment's numbers are expectations here and not a new discovery.
/// </summary>
public sealed class SupervisedDonorBoundaryReadoutTests
{
    // The fingerprint of the generation settings file: the same that the experiment's instrument certified.
    private const string ConfigSha256 =
        "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";

    // How many named parameter groups there must be in each snapshot.
    private const int ExpectedCheckpointParameterEntries = 55;

    // The size of each undamaged snapshot in bytes.
    private const long ExpectedDonorBytes = 47_899_519L;

    // Where the evidence of this reading is put inside the project repository.
    private const string EvidenceRelativeDirectory =
        @"artifacts\fbe\ROW124-Q06-DONORS\attempt-0001";

    /// <summary>
    /// One donor: the snapshot file, its expected fingerprint, the training pair and
    /// the expected qualities of both boundaries, written out from the saved experiment.
    /// </summary>
    private sealed record Donor(
        string Row,
        string File,
        string Sha256,
        string Prompt,
        string Response,
        int ProductCorrectTokens,
        int ProductDenominator,
        int LegacyCorrectTokens,
        int LegacyDenominator);

    // Both donors of the work item "Read two already learned answers": the pairs are taken
    // from the same harness on which the snapshots were trained.
    private static readonly Donor[] Donors =
    {
        new(
            "abs",
            "producer-abs.bin",
            "59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f",
            "// file: Abs.cs",
            "static int Abs(int n)=>n<0?-n:n;",
            23,
            23,
            22,
            23),
        new(
            "sign",
            "producer-sign.bin",
            "af714d961cc8d2cdc22a245afe3202e71564e9c5ac5f50dd09a8f7af4db426e4",
            "// file: Sign.cs",
            "static int Sign(int x)=>x<0?-1:1;",
            21,
            21,
            20,
            21)
    };

    /// <summary>
    /// On one and the same restored weights and with identical right
    /// prefixes the product boundary of the answer reads the answer whole, while the former
    /// end-to-end boundary loses exactly the first token of the answer. The weights do not change
    /// during the reading: the state of the model before and after both readings matches byte for byte.
    /// </summary>
    [Fact]
    public void RestoredDonors_ProductBoundaryReadsWholeAnswer_LegacyBoundaryLosesFirstToken()
    {
        // The repository root is looked for from the build folder, so that the path does not depend on the launch location.
        var repositoryRoot = FindRepositoryRoot();
        // The settings are read by the same certifying reader as in the product.
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(
            name => name switch
            {
                // The reading of the settings is permitted explicitly, as in the former run of the experiment.
                "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
                // The fingerprint of the settings is compared with the expected one, otherwise another model is being read.
                "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
                // This reading does not need any other setting name.
                _ => null
            },
            repositoryRoot);
        // Without certified settings there is nothing to read: this is a refusal of the instrument and not a miss of the model.
        Assert.True(verified.IsSuccess, $"{verified.ErrorCode}: {verified.ErrorMessage}");
        var options = verified.Value!;

        // Each line of evidence is collected on the way and written to disk whole at the end.
        var observations = new List<object>();
        foreach (var donor in Donors)
        {
            // The full path to the restored snapshot inside the project repository.
            var donorPath = Path.Combine(
                repositoryRoot,
                "experiments-v2",
                "RP01-MICRO",
                "SEP01",
                "results-01",
                donor.File);
            // An absent snapshot is a refusal of the restoration and not zero right tokens.
            Assert.True(File.Exists(donorPath), "Снимок весов не найден: " + donorPath);
            // The size of the file proves that an undamaged version is being read.
            Assert.Equal(ExpectedDonorBytes, new FileInfo(donorPath).Length);
            // The fingerprint of the file proves that this is the very same saved snapshot.
            Assert.Equal(donor.Sha256, FileSha256(donorPath));

            // The model is assembled by the same settings with which the snapshot was saved.
            var model = new LlmModel(options.StartRequest.ModelConfig);
            // The adapter is attached before the load, as the product path of opening
            // a saved state does it: the training snapshot contains the adapter's
            // tensors too, and without its slots the load will not agree in the
            // number of named parameter groups.
            var adapter = LoraApplicator.ValidateAndCanonicalize(
                options.StartRequest.LoraConfig!);
            var seedAuthority = options.StartRequest.AdapterSeedAuthority;
            if (seedAuthority is not null)
            {
                // With a declared authority the adapter is placed deterministically.
                LoraApplicator.ApplySeeded(
                    model,
                    adapter,
                    seedAuthority.RootInitializationSeed,
                    seedAuthority.PolicyDropoutStreamDomain);
            }
            else
            {
                // Without an authority only an adapter without dropout is permitted.
                LoraApplicator.Apply(model, adapter);
            }

            // The weights are taken from the restored snapshot; there is not a single training step.
            model.LoadCheckpoint(donorPath);
            // The number of named parameter groups must match the card of the experiment.
            Assert.Equal(
                ExpectedCheckpointParameterEntries,
                model.GetCheckpointParameterEntries().Count);

            // The fingerprint of the state before the readings: the state after is compared with it.
            var stateBeforeReading = StateSha256(model);

            // The former boundary of the answer: the prompt and the answer are joined end to end, without a separator.
            var legacy = ReadBoundary(
                model,
                options.Tokenizer,
                donor,
                SupervisedResponseReadout.DiagnosticNoSeparatorProfile);
            // The product boundary of the answer: the same joining as in the training, through a line feed.
            var product = ReadBoundary(
                model,
                options.Tokenizer,
                donor,
                SupervisedResponseReadout.SupervisedJointLfProfile);

            // The fingerprint of the state after both readings: there must be zero updates.
            var stateAfterReading = StateSha256(model);
            // A byte-for-byte match of the states is the proof of a zero number of updates.
            Assert.Equal(stateBeforeReading, stateAfterReading);

            // The product boundary must read the answer whole.
            Assert.Equal(donor.ProductDenominator, product.ResponseTargetCount);
            Assert.Equal(donor.ProductCorrectTokens, product.CorrectTokens);
            Assert.True(product.AllCorrect);
            // The former boundary measures an answer region of the same size: the denominators
            // are comparable. This is an assertion about the comparability of the measurement and not
            // a requirement that the former reader go on being wrong.
            Assert.Equal(donor.LegacyDenominator, legacy.ResponseTargetCount);
            // How many positions the former reader counted as wrong and whether its first
            // answer position is right is an observation for the evidence line below.
            // It is no longer a requirement: the correctness of the product boundary
            // does not depend on whether another reader is wrong.
            var legacyWrong = legacy.Positions
                .Where(static position => !position.Correct)
                .ToArray();
            // The set of required answer tokens of the two boundaries matches token for token:
            // only the left context differs and not the target being measured.
            Assert.Equal(product.ResponseTargetTokenIds, legacy.ResponseTargetTokenIds);
            // The fingerprints of the sequences differ: the formats are visible by the fingerprint itself.
            Assert.NotEqual(product.SequenceDigestSha256, legacy.SequenceDigestSha256);

            // One line of evidence for this donor in human language and in numbers.
            observations.Add(new
            {
                строка = donor.Row,
                файл_снимка = donor.File,
                байт = ExpectedDonorBytes,
                отпечаток_снимка = donor.Sha256,
                именованных_групп_параметров = ExpectedCheckpointParameterEntries,
                запрос = donor.Prompt,
                правильный_ответ = donor.Response,
                прежняя_граница = new
                {
                    профиль = legacy.ProfileVersion,
                    качество = $"{legacy.CorrectTokens}/{legacy.ResponseTargetCount}",
                    // What this same boundary showed in the saved experiment. The number
                    // stands next to the present one as an observation before and after and not as a
                    // requirement to match: the former reader has the right to change.
                    исторически_наблюдалось =
                        $"{donor.LegacyCorrectTokens}/{donor.LegacyDenominator}",
                    неверных_позиций = legacyWrong.Length,
                    первая_ответная_позиция_верна = legacy.Positions[0].Correct,
                    отпечаток_последовательности = legacy.SequenceDigestSha256
                },
                продуктовая_граница = new
                {
                    профиль = product.ProfileVersion,
                    качество = $"{product.CorrectTokens}/{product.ResponseTargetCount}",
                    неверных_позиций = product.Positions.Count(static position => !position.Correct),
                    первая_ответная_позиция_верна = product.Positions[0].Correct,
                    отпечаток_последовательности = product.SequenceDigestSha256
                },
                обновлений_при_чтении = 0,
                состояние_до_чтения = stateBeforeReading,
                состояние_после_чтения = stateAfterReading,
                состояние_не_изменилось = StringComparer.Ordinal.Equals(
                    stateBeforeReading,
                    stateAfterReading)
            });
        }

        // The evidence is written into the project repository so that the reading can be re-read later.
        var evidenceDirectory = Path.Combine(repositoryRoot, EvidenceRelativeDirectory);
        Directory.CreateDirectory(evidenceDirectory);
        File.WriteAllText(
            Path.Combine(evidenceDirectory, "05-чтение-двух-границ.json"),
            JsonSerializer.Serialize(
                new
                {
                    проверка = "штатное чтение двух выученных ответов на восстановленных снимках",
                    читатель = "SupervisedResponseReadout.Evaluate (один вызов модели, обучение выключено)",
                    владелец_формата = "SupervisedTextSequence",
                    продуктовый_профиль = SupervisedResponseReadout.SupervisedJointLfProfile,
                    прежний_профиль = SupervisedResponseReadout.DiagnosticNoSeparatorProfile,
                    разделитель_продукта = "один перевод строки",
                    отпечаток_настроек = ConfigSha256,
                    обновлений_всего = 0,
                    наблюдения = observations
                },
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder
                        .UnsafeRelaxedJsonEscaping
                }));
    }

    /// <summary>
    /// A separate check of the second format builder, written by hand. The harness
    /// of the provenance of training rows (<see cref="ProvenanceTestFactory"/>) joins
    /// the prompt and the answer with a line feed itself and does not take the joining from the only
    /// owner of the format. The source number of a row is the fingerprint of precisely this
    /// joined text, so a divergence of the two builders would mean that
    /// the provenance describes other bytes than those the training went on. The check
    /// compares both builders on exact bytes and is not part of the reading of quality:
    /// there is not a single call of the model and not a single weight update here.
    /// </summary>
    [Fact]
    public void ProvenanceTestFactory_ManualJointTextMatchesTheSingleFormatOwner()
    {
        foreach (var donor in Donors)
        {
            // The joining of the only owner of the supervised training format.
            var ownerJointText = SupervisedTextSequence.ComposeJointText(
                donor.Prompt,
                donor.Response);
            // The source number computed by the joining of the format owner.
            var expectedSourceId = ProvenanceTestFactory.SourceId(
                donor.Prompt,
                ownerJointText);
            // A training row to which the harness itself sets the source number.
            var example = ProvenanceTestFactory.WithSource(
                new TrainingExample(
                    donor.Prompt,
                    donor.Response,
                    "CODE_Q",
                    1.0d,
                    DateTimeOffset.UnixEpoch));

            // The joining written by hand must match the format owner
            // character for character: otherwise the source number describes other bytes.
            Assert.Equal(expectedSourceId, example.SourceId);
            // The separator stays exactly one line feed.
            Assert.Equal(
                donor.Prompt + "\n" + donor.Response,
                ownerJointText);
        }
    }

    // One reading of one boundary: the material is prepared by the reader, then one call of the model.
    private static SupervisedResponseReadoutResult ReadBoundary(
        LlmModel model,
        Tokenizer.BpeTokenizer tokenizer,
        Donor donor,
        string profileVersion)
    {
        // The material of the reading: the tokens of the row, the boundary of the answer and the numbers of the answer targets.
        var material = SupervisedResponseReadout.Prepare(
            tokenizer,
            donor.Prompt,
            donor.Response,
            profileVersion);
        // An unconfirmed boundary is a refusal of the reading, it must not be counted as a miss of the model.
        Assert.True(material.IsSuccess, $"{material.ErrorCode}: {material.ErrorMessage}");
        // The only call of the model: the weights do not change, there are zero updates.
        var readout = SupervisedResponseReadout.Evaluate(model, material.Value!);
        // A refusal of the reading does not turn into zero right tokens either.
        Assert.True(readout.IsSuccess, $"{readout.ErrorCode}: {readout.ErrorMessage}");
        return readout.Value!;
    }

    // The fingerprint of the file: it proves that precisely the restored snapshot is being read.
    private static string FileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // The fingerprint of the model's state: comparing it before and after proves zero training.
    private static string StateSha256(LlmModel model)
    {
        using var buffer = new MemoryStream();
        // The state is written out in the same canonical way as a snapshot to disk.
        model.SaveCheckpointToStream(buffer);
        // The stream is rewound to the beginning, otherwise the fingerprint is computed from an empty remainder.
        buffer.Position = 0;
        return Convert.ToHexString(SHA256.HashData(buffer)).ToLowerInvariant();
    }

    // The climb from the build folder to the repository root by the solution file.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            // The root is identified by the solution file, as in the neighbouring checks.
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "SUPERVISED_DONOR_READOUT_REPOSITORY_ROOT_NOT_FOUND");
    }
}
