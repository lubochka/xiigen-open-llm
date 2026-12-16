// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Reflection;
using System.Text.Json;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TransformerModel;
using TransformerModel.Config;

namespace LlmFromScratch.Tests;

// The tests fix the admission contract and the enabled trainer door: legacy data
// is read for the audit, but the trainer no longer trains without an admission passport.
public sealed class DpoTrainerPairAdmissionTests : IDisposable
{
    // A minimal model is needed for the regression of the old Step path without an expensive runtime.
    private static readonly ModelConfig SmallCfg = new()
    {
        VocabSize = 64,
        ContextLen = 8,
        HiddenDim = 16,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 32
    };

    private readonly string _checkpointDir = Path.Combine(
        Path.GetTempPath(),
        $"dpo-pair-admission-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_checkpointDir))
            Directory.Delete(_checkpointDir, recursive: true);
    }

    [Fact]
    public void CreateAdmitted_PreservesExactStringsAuthorsAndIssuer()
    {
        var question = "  question\r\nwith spaces  ";
        var chosen = "\tchosen answer\n";
        var rejected = "rejected answer  ";

        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            question,
            chosen,
            rejected,
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "translation-bridge");

        // Raw strings are checked for exact equality: the factory must not
        // trim or normalize the payload from which the fingerprint is built.
        Assert.Equal(question, admitted.Pair.Prompt);
        Assert.Equal(chosen, admitted.Pair.Chosen);
        Assert.Equal(rejected, admitted.Pair.Rejected);

        // The authorship of the sides is stored in the admission separately from the bare DpoPair.
        Assert.Equal(DpoPairSideAuthorKind.User, admitted.Admission.ChosenAuthor);
        Assert.Equal(
            DpoPairSideAuthorKind.OpenTeacher,
            admitted.Admission.RejectedAuthor);
        Assert.Equal("translation-bridge", admitted.Admission.IssuerName);
        Assert.False(admitted.Admission.HasPaidExternalModelSide);
    }

    [Fact]
    public void CreateAdmitted_KnownInputHasFixedContentFingerprint()
    {
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            "question",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.DeterministicGenerator,
            "unit-test-customs");

        // This is an independent fixed vector for the schema
        // DPO_TRAINER_PAIR_ADMISSION_CONTENT_SHA256_V1 with the UTF-8 length of every field.
        Assert.Equal(
            "1c87f0f936fbeeddca8df6e826d62b3b9118083ba4d6248ca8c552ebf56e7ea5",
            admitted.Admission.ContentFingerprintSha256);
    }

    [Fact]
    public void CreateAdmitted_TextFieldMutationsChangeFingerprintAndRepeatIsStable()
    {
        var baseline = DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.LocalModel,
            "unit-test-customs");
        var repeat = DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.LocalModel,
            "unit-test-customs");

        // The repeat proves the stability of the fingerprint for the same three raw strings.
        Assert.Equal(
            baseline.Admission.ContentFingerprintSha256,
            repeat.Admission.ContentFingerprintSha256);

        // Each role enters the hash separately: a mutation of prompt/chosen/rejected
        // must change the fingerprint and cannot get lost in the concatenation of strings.
        Assert.NotEqual(
            baseline.Admission.ContentFingerprintSha256,
            FingerprintFor("prompt!", "chosen", "rejected"));
        Assert.NotEqual(
            baseline.Admission.ContentFingerprintSha256,
            FingerprintFor("prompt", "chosen!", "rejected"));
        Assert.NotEqual(
            baseline.Admission.ContentFingerprintSha256,
            FingerprintFor("prompt", "chosen", "rejected!"));
    }

    [Fact]
    public void CreateAdmitted_PaidExternalModelOnEitherSideDerivesPaidFlag()
    {
        var chosenPaid = DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.PaidExternalModel,
            DpoPairSideAuthorKind.User,
            "unit-test-customs");
        var rejectedPaid = DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.OpenTeacher,
            DpoPairSideAuthorKind.PaidExternalModel,
            "unit-test-customs");
        var noPaidSide = DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.OpenTeacher,
            DpoPairSideAuthorKind.LocalModel,
            "unit-test-customs");

        // The calling code does not pass a separate bool: the admission derives
        // the paid side flag from the enum values of both sides.
        Assert.True(chosenPaid.Admission.HasPaidExternalModelSide);
        Assert.True(rejectedPaid.Admission.HasPaidExternalModelSide);
        Assert.False(noPaidSide.Admission.HasPaidExternalModelSide);
        Assert.Equal(
            "DPO_PAIR_ADMISSION_MISSING",
            DpoTrainerPairAdmission.MissingErrorCode);
        Assert.Equal(
            "DPO_PAIR_ADMISSION_PAID_MODEL_SIDE",
            DpoTrainerPairAdmission.PaidExternalModelSideErrorCode);
    }

    [Fact]
    public void DpoTrainerPairAdmission_ConstructorsDoNotExposeBooleanPaidSideParameter()
    {
        var constructors = typeof(DpoTrainerPairAdmission).GetConstructors(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        // Reflection also checks the internal friend path: neither the current assembly
        // nor ContinuousLearning must see a constructor with a manual bool flag.
        Assert.NotEmpty(constructors);
        Assert.DoesNotContain(
            constructors,
            constructor => constructor
                .GetParameters()
                .Any(parameter => parameter.ParameterType == typeof(bool)));
    }

    [Fact]
    public void InternalConstructor_DerivesPaidFlagFromAuthors()
    {
        var chosenPaid = new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.PaidExternalModel,
            DpoPairSideAuthorKind.User,
            "prompt",
            "chosen",
            "rejected",
            "unit-test-customs");
        var rejectedPaid = new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.OpenTeacher,
            DpoPairSideAuthorKind.PaidExternalModel,
            "prompt",
            "chosen",
            "rejected",
            "unit-test-customs");
        var noPaidSide = new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.OpenTeacher,
            DpoPairSideAuthorKind.LocalModel,
            "prompt",
            "chosen",
            "rejected",
            "unit-test-customs");

        // A direct internal call does not get a bool and cannot desynchronise
        // the flag: the constructor derives it only from the two authors.
        Assert.True(chosenPaid.HasPaidExternalModelSide);
        Assert.True(rejectedPaid.HasPaidExternalModelSide);
        Assert.False(noPaidSide.HasPaidExternalModelSide);
    }

    [Fact]
    public void InternalConstructor_RejectsUnknownAuthorsNullTextsAndBlankIssuer()
    {
        // A friend assembly must not bypass the public customs: the constructor itself
        // checks the authors, the source texts for the fingerprint and the issuer.
        Assert.Throws<ArgumentOutOfRangeException>(() => new DpoTrainerPairAdmission(
            (DpoPairSideAuthorKind)999,
            DpoPairSideAuthorKind.OpenTeacher,
            "prompt",
            "chosen",
            "rejected",
            "unit-test-customs"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.User,
            (DpoPairSideAuthorKind)999,
            "prompt",
            "chosen",
            "rejected",
            "unit-test-customs"));
        Assert.Throws<ArgumentNullException>(() => new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            null!,
            "chosen",
            "rejected",
            "unit-test-customs"));
        Assert.Throws<ArgumentNullException>(() => new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "prompt",
            null!,
            "rejected",
            "unit-test-customs"));
        Assert.Throws<ArgumentNullException>(() => new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "prompt",
            "chosen",
            null!,
            "unit-test-customs"));
        Assert.Throws<ArgumentNullException>(() => new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "prompt",
            "chosen",
            "rejected",
            null!));
        Assert.Throws<ArgumentException>(() => new DpoTrainerPairAdmission(
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "prompt",
            "chosen",
            "rejected",
            "   "));
    }

    [Fact]
    public void CreateAdmitted_NullTextRejectsBeforeFingerprinting()
    {
        // A null value differs from a deliberately empty string; therefore it is not admitted
        // to the fingerprint, so that the bridge does not mask the absence of a field.
        Assert.Throws<ArgumentNullException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            null!,
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "unit-test-customs"));
        Assert.Throws<ArgumentNullException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            null!,
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "unit-test-customs"));
        Assert.Throws<ArgumentNullException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            null!,
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "unit-test-customs"));
    }

    [Fact]
    public void CreateAdmitted_UnknownAuthorAndEmptyIssuerReject()
    {
        // An empty issuer fails closed: an admission without a signing boundary cannot
        // be linked with a later audit of the provenance.
        Assert.Throws<ArgumentException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "   "));
        Assert.Throws<ArgumentNullException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            null!));

        // An unknown enum is checked on each side separately: an integer cast must not
        // create a sixth undescribed author class.
        Assert.Throws<ArgumentOutOfRangeException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            (DpoPairSideAuthorKind)999,
            DpoPairSideAuthorKind.OpenTeacher,
            "unit-test-customs"));
        Assert.Throws<ArgumentOutOfRangeException>(() => DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            (DpoPairSideAuthorKind)999,
            "unit-test-customs"));
    }

    [Fact]
    public void DpoBatch_OptionalAdmissionRoundTripsWithoutTensorLoss()
    {
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            "prompt",
            "chosen",
            "rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "unit-test-customs");
        var batch = MakeBatch([1, 2, 3], [1, 4, 3]) with
        {
            Admission = admitted.Admission
        };
        var copied = batch with { };

        // The slot is carried through a record-copy as an ordinary init property, without
        // overwriting the tensor fields of the existing batch contract.
        Assert.Same(admitted.Admission, copied.Admission);
        Assert.Same(batch.ChosenIds, copied.ChosenIds);
        Assert.Same(batch.RejectedIds, copied.RejectedIds);
        Assert.Same(batch.ChosenMask, copied.ChosenMask);
        Assert.Same(batch.RejectedMask, copied.RejectedMask);
    }

    [Fact]
    public void LegacyThreeFieldDatasetAndOrdinaryTrainerStepFailsMissingAdmission()
    {
        var path = Path.GetTempFileName() + ".jsonl";
        try
        {
            File.WriteAllText(
                path,
                JsonSerializer.Serialize(new DpoPair
                {
                    Prompt = "legacy prompt",
                    Chosen = "legacy chosen",
                    Rejected = "legacy rejected"
                }));

            var dataset = DpoDataset.Load(path);
            var batch = MakeBatch([1, 2, 3], [1, 4, 3]);
            var trainer = CreateMutationAdmittedTrainer(
                new LlmModel(SmallCfg),
                new LlmModel(SmallCfg));

            // A legacy dataset stays readable, but the trainer door forbids
            // training on a batch without an admission even with a live mutation permit.
            Assert.Equal(1, dataset.Count);
            Assert.Equal("legacy prompt", dataset[0].Prompt);
            Assert.Null(batch.Admission);
            var exception = Assert.Throws<DpoMutationAdmissionException>(() =>
                trainer.Step(batch, step: 12));
            Assert.Equal(DpoTrainerPairAdmission.MissingErrorCode, exception.ErrorCode);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void DpoDatasetLoad_LegacyRowsPreserveExactPairsAndNullAdmission()
    {
        var first = new DpoPair
        {
            Prompt = " legacy prompt\r\n",
            Chosen = "\tlegacy chosen ",
            Rejected = "legacy rejected\n"
        };
        var second = new DpoPair
        {
            Prompt = "second prompt",
            Chosen = "second chosen",
            Rejected = "second rejected"
        };

        var dataset = LoadJsonl(
            JsonSerializer.Serialize(first),
            "   ",
            JsonSerializer.Serialize(second));

        // Legacy JSONL does not get a passport retroactively: the order, Count and
        // the bare indexer stay the same compatible contract.
        Assert.Equal(2, dataset.Count);
        Assert.Equal(first, dataset[0]);
        Assert.Equal(second, dataset[1]);
        Assert.Null(dataset.GetRow(0).Admission);
        Assert.Null(dataset.Rows[1].Admission);
    }

    [Fact]
    public void DpoDatasetRows_PublicRowsCannotDowncastAndMutatePrivateSnapshot()
    {
        var dataset = LoadJsonl(
            JsonSerializer.Serialize(new DpoPair
            {
                Prompt = "first prompt",
                Chosen = "first chosen",
                Rejected = "first rejected"
            }),
            JsonSerializer.Serialize(new DpoPair
            {
                Prompt = "second prompt",
                Chosen = "second chosen",
                Rejected = "second rejected"
            }));
        var rows = dataset.Rows;

        // Rows is needed for the audit sidecar, but it must not hand out a List:
        // otherwise the caller would be able to rearrange the pairs and admissions after loading.
        Assert.IsNotType<List<DpoDatasetRow>>(rows);
        Assert.Throws<NotSupportedException>(
            () => ((IList<DpoDatasetRow>)rows).RemoveAt(0));
        Assert.Equal(2, dataset.Count);
        Assert.Equal("first prompt", dataset[0].Prompt);
        Assert.Equal("second prompt", dataset.GetRow(1).Pair.Prompt);
    }

    [Fact]
    public void DpoDatasetLoad_AdmittedRowsCarryAuthorsIssuerAndFingerprint()
    {
        var row = JsonSerializer.Serialize(new
        {
            Prompt = "admitted prompt",
            Chosen = "admitted chosen",
            Rejected = "admitted rejected",
            chosenAuthor = nameof(DpoPairSideAuthorKind.User),
            rejectedAuthor = nameof(DpoPairSideAuthorKind.OpenTeacher),
            admissionIssuerName = "dataset-loader-test"
        });

        var dataset = LoadJsonl(row);
        var record = dataset.GetRow(0);
        var expected = DpoTrainerPairCustoms.CreateAdmitted(
            "admitted prompt",
            "admitted chosen",
            "admitted rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "dataset-loader-test");

        // The admission is built only through DpoTrainerPairCustoms, so the
        // fingerprint matches an independent customs-rebind of the same raw strings.
        Assert.Equal(expected.Pair, dataset[0]);
        Assert.NotNull(record.Admission);
        Assert.Equal(DpoPairSideAuthorKind.User, record.Admission.ChosenAuthor);
        Assert.Equal(
            DpoPairSideAuthorKind.OpenTeacher,
            record.Admission.RejectedAuthor);
        Assert.Equal("dataset-loader-test", record.Admission.IssuerName);
        Assert.Equal(
            expected.Admission.ContentFingerprintSha256,
            record.Admission.ContentFingerprintSha256);
    }

    [Fact]
    public void DpoDatasetLoad_DuplicateCoreAndAdmissionFieldsRejectClosed()
    {
        var duplicateRows = new[]
        {
            """{"Prompt":"p1","Prompt":"p2","Chosen":"c","Rejected":"r"}""",
            """{"Prompt":"p","Chosen":"c1","Chosen":"c2","Rejected":"r"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r1","Rejected":"r2"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r","chosenAuthor":"User","chosenAuthor":"OpenTeacher","rejectedAuthor":"User","admissionIssuerName":"dataset-loader-test"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r","chosenAuthor":"User","rejectedAuthor":"User","rejectedAuthor":"OpenTeacher","admissionIssuerName":"dataset-loader-test"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r","chosenAuthor":"User","rejectedAuthor":"OpenTeacher","admissionIssuerName":"dataset-loader-test","admissionIssuerName":"other-issuer"}"""
        };

        // JsonDocument keeps duplicate properties, so the loader must
        // enumerate the object itself and not trust the "last wins" of TryGetProperty.
        foreach (var row in duplicateRows)
            AssertLoadThrows<InvalidOperationException>(row);
    }

    [Fact]
    public void DpoDatasetLoad_WrongCaseCoreAndAdmissionFieldsRejectClosed()
    {
        var wrongCaseRows = new[]
        {
            """{"prompt":"p","Chosen":"c","Rejected":"r"}""",
            """{"Prompt":"p","chosen":"c","Rejected":"r"}""",
            """{"Prompt":"p","Chosen":"c","rejected":"r"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r","ChosenAuthor":"User","rejectedAuthor":"OpenTeacher","admissionIssuerName":"dataset-loader-test"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r","chosenAuthor":"User","RejectedAuthor":"OpenTeacher","admissionIssuerName":"dataset-loader-test"}""",
            """{"Prompt":"p","Chosen":"c","Rejected":"r","chosenAuthor":"User","rejectedAuthor":"OpenTeacher","AdmissionIssuerName":"dataset-loader-test"}"""
        };

        // The exact-case policy closes a silent downgrade: a similar field name is an
        // error of the data source, not unknown extension metadata.
        foreach (var row in wrongCaseRows)
            AssertLoadThrows<InvalidOperationException>(row);
    }

    [Fact]
    public void DpoDatasetLoad_WrongCaseAdmissionTrioCannotSilentlyBecomeLegacy()
    {
        const string row = """
            {"Prompt":"prompt","Chosen":"chosen","Rejected":"rejected","ChosenAuthor":"User","RejectedAuthor":"OpenTeacher","AdmissionIssuerName":"dataset-loader-test"}
            """;

        // All three admission fields in the wrong case look like a passport, so
        // the loader must refuse, not swallow them as unrelated legacy fields.
        AssertLoadThrows<InvalidOperationException>(row);
    }

    [Fact]
    public void DpoDatasetLoad_UnknownUnrelatedFieldsStayIgnored()
    {
        const string legacy = """
            {"Prompt":"legacy prompt","Chosen":"legacy chosen","Rejected":"legacy rejected","sourceNote":"audit-only"}
            """;
        const string admitted = """
            {"Prompt":"admitted prompt","Chosen":"admitted chosen","Rejected":"admitted rejected","chosenAuthor":"User","rejectedAuthor":"OpenTeacher","admissionIssuerName":"dataset-loader-test","sourceNote":"audit-only"}
            """;

        var dataset = LoadJsonl(legacy, admitted);

        // Unrelated extension fields do not break compatibility; what stays strict is
        // only the case/duplicate policy for the fields that affect the pair and the admission.
        Assert.Null(dataset.GetRow(0).Admission);
        Assert.NotNull(dataset.GetRow(1).Admission);
        Assert.Equal("legacy prompt", dataset[0].Prompt);
        Assert.Equal("admitted prompt", dataset[1].Prompt);
    }

    [Fact]
    public void DpoDatasetLoad_PartialUnknownAndCorruptAdmissionRowsRejectClosed()
    {
        var partial = JsonSerializer.Serialize(new
        {
            Prompt = "prompt",
            Chosen = "chosen",
            Rejected = "rejected",
            chosenAuthor = nameof(DpoPairSideAuthorKind.User)
        });
        var unknown = JsonSerializer.Serialize(new
        {
            Prompt = "prompt",
            Chosen = "chosen",
            Rejected = "rejected",
            chosenAuthor = "ClosedTeacherAlias",
            rejectedAuthor = nameof(DpoPairSideAuthorKind.User),
            admissionIssuerName = "dataset-loader-test"
        });
        var numeric = """
            {"Prompt":"prompt","Chosen":"chosen","Rejected":"rejected","chosenAuthor":1,"rejectedAuthor":"User","admissionIssuerName":"dataset-loader-test"}
            """;

        // Partial/unknown/numeric authorship fails before the admission is created:
        // the loader does not guess the author and does not migrate an old row automatically.
        AssertLoadThrows<InvalidOperationException>(partial);
        AssertLoadThrows<InvalidOperationException>(unknown);
        AssertLoadThrows<InvalidOperationException>(numeric);
        AssertLoadThrows<JsonException>("{");
        AssertLoadThrows<InvalidOperationException>("[]");
    }

    [Fact]
    public void DpoDatasetLoad_CountIndexerAndShuffleStayCompatibleWithAdmittedRows()
    {
        var rows = Enumerable.Range(0, 6)
            .Select(index => JsonSerializer.Serialize(new
            {
                Prompt = $"prompt-{index}",
                Chosen = $"chosen-{index}",
                Rejected = $"rejected-{index}",
                chosenAuthor = nameof(DpoPairSideAuthorKind.DeterministicGenerator),
                rejectedAuthor = nameof(DpoPairSideAuthorKind.DeterministicGenerator),
                admissionIssuerName = "dataset-loader-test"
            }))
            .ToArray();

        var dataset = LoadJsonl(rows);
        var order1 = dataset.Shuffle(seed: 127).Select(pair => pair.Prompt).ToArray();
        var order2 = dataset.Shuffle(seed: 127).Select(pair => pair.Prompt).ToArray();

        // Shuffle returns the former IEnumerable<DpoPair>; the sidecar admission
        // does not change the seed determinism and does not mutate the original order of the indexer.
        Assert.Equal(6, dataset.Count);
        Assert.Equal("prompt-0", dataset[0].Prompt);
        Assert.All(dataset.Rows, row => Assert.NotNull(row.Admission));
        Assert.Equal(order1, order2);
        Assert.Equal(
            Enumerable.Range(0, 6).Select(index => $"prompt-{index}").Order(),
            order1.Order());
        Assert.Equal("prompt-0", dataset[0].Prompt);
    }

    [Fact]
    public void DpoDatasetLoad_PaidExternalSideStaysReadableWithoutTrainableClaim()
    {
        var row = JsonSerializer.Serialize(new
        {
            Prompt = "paid prompt",
            Chosen = "paid chosen",
            Rejected = "paid rejected",
            chosenAuthor = nameof(DpoPairSideAuthorKind.PaidExternalModel),
            rejectedAuthor = nameof(DpoPairSideAuthorKind.User),
            admissionIssuerName = "dataset-loader-test"
        });

        var dataset = LoadJsonl(row);
        var admission = dataset.GetRow(0).Admission;

        // The paid side is available for audit/research, but the dataset row contains no
        // IsTrainable/Trainable flag and does not open the future trainer door.
        Assert.Equal("paid prompt", dataset[0].Prompt);
        Assert.NotNull(admission);
        Assert.True(admission.HasPaidExternalModelSide);
        Assert.DoesNotContain(
            typeof(DpoDatasetRow).GetProperties(),
            property => property.Name.Contains(
                "Trainable",
                StringComparison.OrdinalIgnoreCase));
    }

    private static string FingerprintFor(
        string prompt,
        string chosen,
        string rejected)
        => DpoTrainerPairCustoms
            .CreateAdmitted(
                prompt,
                chosen,
                rejected,
                DpoPairSideAuthorKind.User,
                DpoPairSideAuthorKind.LocalModel,
                "unit-test-customs")
            .Admission
            .ContentFingerprintSha256;

    private static DpoDataset LoadJsonl(params string[] lines)
    {
        var path = Path.GetTempFileName() + ".jsonl";
        try
        {
            File.WriteAllLines(path, lines);
            return DpoDataset.Load(path);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static void AssertLoadThrows<TException>(params string[] lines)
        where TException : Exception
    {
        var path = Path.GetTempFileName() + ".jsonl";
        try
        {
            File.WriteAllLines(path, lines);
            Assert.ThrowsAny<TException>(() => DpoDataset.Load(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static DpoBatch MakeBatch(int[] chosenIds, int[] rejectedIds)
    {
        var cIds = chosenIds.Select(id => (float)id).ToArray();
        var rIds = rejectedIds.Select(id => (float)id).ToArray();
        var cMask = Enumerable.Repeat(1f, chosenIds.Length).ToArray();
        var rMask = Enumerable.Repeat(1f, rejectedIds.Length).ToArray();

        return new DpoBatch
        {
            ChosenIds = new Tensor(cIds, new TensorShape(1, chosenIds.Length)),
            RejectedIds = new Tensor(rIds, new TensorShape(1, rejectedIds.Length)),
            ChosenMask = new Tensor(cMask, new TensorShape(1, chosenIds.Length)),
            RejectedMask = new Tensor(rMask, new TensorShape(1, rejectedIds.Length))
        };
    }

    private DpoTrainer CreateMutationAdmittedTrainer(
        LlmModel policy,
        LlmModel reference)
        => new(
            policy,
            reference,
            _checkpointDir,
            DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease()));

    // The lease issues only a mutation permission for the existing trainer door;
    // it does not replace the new admission of the pair, which is not yet applied in this phase.
    private sealed class TestDpoMutationAdmissionLease
        : IDpoMutationAdmissionIssuer
    {
        IDisposable IDpoMutationAdmissionIssuer.AcquireDpoTrainerMutationPermit()
            => new CancellationTokenSource();
    }
}
