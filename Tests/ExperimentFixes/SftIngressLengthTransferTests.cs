// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using ContinuousLearning;
using Microsoft.Extensions.DependencyInjection;
using ModelServer;
using Tokenizer;
using Xunit.Abstractions;

namespace LlmFromScratch.Tests.ExperimentFixes;

// Admission/HTTP coverage plus one bounded native publication and cold replay (two updates total).
public sealed class SftIngressLengthTransferTests(ITestOutputHelper output)
{
    private const string Domain = "csharp-code-documentation";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task OrdinaryNativeBatchPublishesAndColdReplays()
    {
        var evidenceRoot = Environment.GetEnvironmentVariable("XIIGEN_SFT_INGRESS_EVIDENCE_ROOT")
            ?? throw new InvalidOperationException("The assigned runner must supply a unique evidence root.");
        RepositoryOwnedSupervisedLessonRow[] rows =
            [Row("shortA", "a", "b"), Row("long", "a", new string('a', 64)), Row("shortB", "c", "d")];
        var fixture = new SftOptimizerContinuationContractTests.Fixture(evidenceRoot, rows);
        output.WriteLine("retainedFixture=" + fixture.Root);
        foreach (var type in new[] { typeof(SftIngressLengthTransferTests), typeof(Program), typeof(IncrementalTrainer), typeof(TrainingLoop.Trainer) })
            output.WriteLine("loadedAssembly=" + type.Assembly.Location + ";sha256=" + Hash(File.ReadAllBytes(type.Assembly.Location)));
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(File.ReadAllBytes(fixture.ParentWeights)));
        SetOrderedBatch(fixture, rows);
        using var grant = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(fixture.Root, "catalog-0", "grant.json")));
        var datasetHash = grant.RootElement.GetProperty("sealedDatasetManifestSha256").GetString();
        var dataset = RepositoryOwnedSupervisedDatasetManifest.CreateDatasetAddress(fixture.Root, Domain,
            SftOptimizerContinuationContractTests.Fixture.Pattern, "v1").Value!;
        var originalDataset = Snapshot(dataset.DatasetRoot);
        var dpoBefore = Snapshot(fixture.DpoRoot);
        var updates = 0;
        var sessions = 0;
        var accepted = 0;
        var first = await CallFreshHost(expectedUpdates: 2);
        Assert.Equal("TrainedAndPublished", first.Outcome);
        Assert.Equal(1, first.PublishedCheckpointCount);
        Assert.Equal(2, first.Execution!.CompletedUpdateCount);
        Assert.Equal(new[] { "shortA", "shortB" }, first.Execution.CompletedRowIds);
        Assert.Empty(first.Execution.NotReachedRowIds);
        Assert.Contains("PublishCheckpoint", first.CompletedSteps!);
        Assert.Equal((3, 2, 1), (first.PresentedLessonCount, first.AdmittedLessonCount, first.DeferredLessonCount));
        Assert.Equal(rows.Select(row => row.RowId), first.Admission!.PresentedRowIds);
        Assert.Equal(new[] { "shortA", "shortB" }, first.Admission.AdmittedRowIds);
        var deferred = Assert.Single(first.Admission.DeferredLessons);
        Assert.Equal("long", deferred.RowId);
        Assert.Equal(rows[1].Lesson.SourceId, deferred.SourceId);
        Assert.Equal(1, deferred.SourceIndex);
        Assert.Equal(66, deferred.EncodedLength);
        Assert.Equal(SupervisedContextAdmission.LongerThanContextReason, deferred.Reason);
        Assert.Equal(0, first.Admission.Cursor);
        Assert.Equal(datasetHash, first.Admission.SealedDatasetManifestSha256);
        var digest = RepositoryOwnedSupervisedTrainingAdmission.ComputeAdmittedBatchSha256(
            new[] { 0, 2 }.Select(index => (rows[index].RowId,
                RepositoryOwnedSupervisedTrainingAdmission.ComputeLessonContentSha256(rows[index].Lesson).Value!,
                index, 3)).ToArray(), SupervisedTargetMode.AllTargets);
        Assert.True(digest.IsSuccess, digest.ErrorMessage);
        Assert.Equal(digest.Value, first.Admission.AdmittedBatchSha256);

        var transaction = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(fixture.Root, Domain,
            SftOptimizerContinuationContractTests.Fixture.Pattern, SftOptimizerContinuationContractTests.Fixture.ModelId,
            "v1", "tiny-sft-tx-0").Value!;
        using var reservation = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(transaction.TransactionLeafRoot,
            FileSupervisedTrainingTransactionStore.ReservationFileName)));
        Assert.Equal("xiigen.supervised-training-transaction-reservation.v3", reservation.RootElement.GetProperty("schemaVersion").GetString());
        var identity = reservation.RootElement.GetProperty("orderedBatch").Deserialize<RepositoryOwnedSupervisedBatchIdentity>()!;
        Assert.True(identity.IsValid(requireDecisions: true));
        Assert.Equal(rows.Select(row => row.RowId), identity.Rows.Select(row => row.RowId));
        Assert.Equal(rows.Select(row => row.Lesson.SourceId), identity.Rows.Select(row => row.SourceId));
        Assert.Equal(rows.Select(row => RepositoryOwnedSupervisedTrainingAdmission.ComputeLessonContentSha256(row.Lesson).Value),
            identity.Rows.Select(row => row.ContentSha256));
        Assert.Equal(new[] { 0, 1, 2 }, identity.Decisions!.Select(row => row.SourceIndex));
        Assert.Equal(new[] { 3, 66, 3 }, identity.Decisions.Select(row => row.EncodedLength));
        Assert.Equal(new[] { true, false, true }, identity.Decisions.Select(row => row.Admitted));
        Assert.Equal(deferred.Reason, identity.Decisions[1].Reason);
        Assert.Null(identity.Decisions[1].TokenSha256);
        Assert.Equal(digest.Value, identity.AdmittedBatchSha256);
        Assert.Equal(datasetHash, identity.SealedDatasetManifestSha256);
        Assert.Equal(0, identity.StartCursor);
        string childManifest;
        using (var published = fixture.OpenPublished(2))
        {
            childManifest = published.Manifest.ManifestSha256;
            Assert.Equal(fixture.ParentManifest, published.Manifest.ParentManifestSha256);
            Assert.Equal(datasetHash, published.Manifest.SupervisedDatasetManifestSha256);
            Assert.Equal(datasetHash, published.Manifest.Continuation.SealedDatasetManifestSha256);
            Assert.Equal(3, published.Manifest.Continuation.Cursor);
            Assert.Equal(2, published.Manifest.Continuation.OptimizerStep);
        }
        var acceptedState = Snapshot(transaction.TransactionLeafRoot);
        var modelDirectories = Directory.GetDirectories(fixture.ModelRoot).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(2, modelDirectories.Length); // One initial parent and exactly one published child.
        var replay = await CallFreshHost(expectedUpdates: 0); // The first host is stopped and disposed before this starts.
        Assert.Equal("AlreadyPublished", replay.Outcome);
        Assert.Equal(0, replay.PublishedCheckpointCount);
        Assert.Equal(first.ChildCheckpointStep, replay.ChildCheckpointStep);
        Assert.Equal(first.Cursor, replay.Cursor);
        Assert.Equal(JsonSerializer.Serialize(first.Admission, Json), JsonSerializer.Serialize(replay.Admission, Json));
        Assert.Null(replay.Execution); // Saved admission decisions are not a new execution report.
        Assert.Contains("VerifyPublishedCheckpoint", replay.CompletedSteps!);
        Assert.DoesNotContain("CreateSession", replay.CompletedSteps!);
        Assert.DoesNotContain("TrainSupervisedTransaction", replay.CompletedSteps!);
        Assert.Equal(acceptedState, Snapshot(transaction.TransactionLeafRoot));
        Assert.Equal(modelDirectories, Directory.GetDirectories(fixture.ModelRoot).Order(StringComparer.Ordinal));
        using (var reopened = fixture.OpenPublished(2)) Assert.Equal(childManifest, reopened.Manifest.ManifestSha256);
        Assert.Equal(originalDataset, Snapshot(dataset.DatasetRoot));
        Assert.Equal(dpoBefore, Snapshot(fixture.DpoRoot));
        Assert.Equal(2, updates);
        Assert.Equal(1, sessions);
        Assert.Equal(1, accepted);
        output.WriteLine("ordinaryHttpCalls=2; freshHosts=2; admission=3/2/1; completedRows=shortA,shortB; notReached=0; optimizer=0->2; cursor=0->3; nativeUpdates=2; publishedChildren=1; coldReplayUpdates=0; coldReplaySessions=0; BpeTrain=0; diagnosticForward=0");

        async Task<CodeDocumentationSupervisedContinuationResponseV1> CallFreshHost(int expectedUpdates)
        {
            await using var app = Program.CreateLocalLoopbackHostCore([], fixture.ReadEnvironment, fixture.Root);
            var owner = app.Services.GetRequiredService<CodeDocumentationSupervisedContinuationComposition>();
            Assert.Null(owner.StepExecutorForTesting); // Only the production executor trains this batch.
            var createdThisCall = 0;
            var updatesThisCall = 0;
            owner.SessionCreatedForTesting = session =>
            {
                createdThisCall++; sessions++;
                Assert.Equal(new[] { 3, 66, 3 }, rows.Select(row =>
                    SupervisedTextSequence.EncodeJointLf(session.Tokenizer, row.Lesson.Prompt, row.Lesson.Response).Count));
                Assert.Equal(0, session.Optimizer.ReadPortableMetadata(session.Model.GetCheckpointParameterEntries()
                    .Select(entry => new TrainingLoop.Optimizers.AdamWParameterBinding(entry.Key, entry.Parameter)).ToArray()).Value!.Step);
            };
            owner.CandidateAcceptedForTesting = _ => accepted++;
            await app.StartAsync();
            try
            {
                Assert.NotNull(owner.Coordinator);
                owner.Coordinator!.TrainingCompletedForTesting = trained =>
                {
                    updatesThisCall += trained.PerformedSupervisedUpdateCount;
                    updates += trained.PerformedSupervisedUpdateCount;
                    Assert.Equal(0, trained.OptimizerStepBeforeTraining);
                    Assert.Equal(2, trained.OptimizerStepAfterTraining);
                    Assert.Equal(0, trained.Cursor);
                    output.WriteLine($"nativeCompletion: updates={trained.PerformedSupervisedUpdateCount}; optimizer={trained.OptimizerStepBeforeTraining}->{trained.OptimizerStepAfterTraining}");
                };
                using var client = new HttpClient { BaseAddress = Program.ResolveStartedLoopbackAddress(app) };
                using var response = await client.PostAsJsonAsync(CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                    new { selector = fixture.Selector });
                var body = await response.Content.ReadAsStringAsync();
                output.WriteLine(body);
                Assert.True(response.StatusCode == HttpStatusCode.OK, body);
                var receipt = JsonSerializer.Deserialize<CodeDocumentationSupervisedContinuationResponseV1>(body, Json)!;
                Assert.True(receipt.IsSuccess);
                Assert.Equal(expectedUpdates, receipt.PerformedSupervisedUpdateCount);
                Assert.Equal(expectedUpdates, updatesThisCall);
                Assert.Equal(expectedUpdates == 0 ? 0 : 1, createdThisCall);
                Assert.Equal(1, receipt.ParentCheckpointStep);
                Assert.Equal(2, receipt.ChildCheckpointStep);
                Assert.Equal(3, receipt.Cursor);
                Assert.Equal(0, receipt.OpenedPreferenceTransactionCount);
                return receipt;
            }
            finally { await app.StopAsync(); }
        }
    }

    [Fact]
    public void AdmissionContracts()
    {
        // Five exact length boundaries use an injected encoder, independent of vocabulary framing.
        foreach (var length in new[] { 0, 1, 2, 65, 66 })
        {
            var row = Row("boundary-" + length, "a", "b");
            var tokenIds = Enumerable.Range(17, length).ToArray();
            var result = RepositoryOwnedSupervisedTrainingAdmission.Admit(Grant([row]), [row],
                (_, _) => tokenIds, out var report);
            if (length < 2)
            {
                Assert.Equal(RepositoryOwnedSupervisedTrainingAdmission.LessonTooShortCode, result.ErrorCode);
                Assert.Null(report);
            }
            else
            {
                Assert.NotNull(report);
                Assert.Equal(1, report.PresentedCount);
                Assert.Equal(length == 66 ? 0 : 1, report.AdmittedCount);
                Assert.Equal(length == 66 ? 1 : 0, report.DeferredCount);
                Assert.Equal(length != 66, result.IsSuccess);
                if (length is 2 or 65) Assert.Equal(tokenIds, Assert.Single(result.Value!.AdmittedLessons).TokenIds);
                if (length == 66)
                {
                    Assert.Equal("DEFERRED_ONLY", result.ErrorCode);
                    Assert.Null(result.Value);
                    Assert.Null(report.AdmittedBatchSha256);
                    Assert.Equal(66, Assert.Single(report.DeferredLessons).EncodedLength);
                }
            }
        }

        // Sixth case: the real N63IL source schedule, encoded by the frozen byte vocabulary without Train.
        var root = FindRepositoryRoot();
        var bytes = File.ReadAllBytes(Path.Combine(root, "Tests/Fixtures/ExperimentFixes/v1/Mc01/tiny-byte-tokenizer.json"));
        Assert.Equal("3bba3bc0d53fb07a5de4d28839f14c2b296b8034de37e5d561b123a9dcf95bf4", Hash(bytes));
        using var stream = new MemoryStream(bytes, writable: false);
        var tokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(stream, 256);
        var fixtureBytes = File.ReadAllBytes(Path.Combine(root, "experiments-v2/RP01-MICRO/N63IL/fixtures/ingress-length.json"));
        Assert.Equal("640eee3d89c1ce3907489bdd27ffffaf5a4651315722369293b7d859231084d6", Hash(fixtureBytes));
        using var fixture = JsonDocument.Parse(fixtureBytes);
        var originals = fixture.RootElement.GetProperty("Train").EnumerateArray().ToArray();
        var rows = Enumerable.Range(0, 100).SelectMany(repetition => originals.Select(row =>
            Row(row.GetProperty("FileName").GetString()! + "#" + repetition,
                "// file: " + row.GetProperty("FileName").GetString(), row.GetProperty("Source").GetString()!))).ToArray();
        var admitted = RepositoryOwnedSupervisedTrainingAdmission.Admit(Grant(rows, tokenizer.ComputeStateSha256()), rows,
            (prompt, response) => SupervisedTextSequence.EncodeJointLf(tokenizer, prompt, response), out var actual);
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        Assert.NotNull(actual);
        Assert.Equal((300, 200, 100), (actual.PresentedCount, actual.AdmittedCount, actual.DeferredCount));
        Assert.Equal(rows.Select(row => row.RowId), actual.PresentedRowIds);
        Assert.Equal(rows.Where((_, index) => index % 3 != 2).Select(row => row.RowId), actual.AdmittedRowIds);
        Assert.Equal(rows.Where((_, index) => index % 3 == 2).Select(row => row.RowId), actual.DeferredLessons.Select(row => row.RowId));
        Assert.Equal(300, actual.PresentedSourceManifest.SourceIds.Count);
        Assert.Equal(200, admitted.Value!.AdmittedSourceManifest.SourceIds.Count);
        Assert.Equal(admitted.Value.AdmittedBatchSha256, actual.AdmittedBatchSha256);
        Assert.Equal(0, admitted.Value.PerformedSupervisedUpdateCount);
        foreach (var lesson in admitted.Value.AdmittedLessons) Assert.Same(rows[lesson.SourceIndex].Lesson, lesson.Lesson);

        // Seventh case: duplicate identity refuses the whole request before any encoding.
        var calls = 0;
        var duplicateSource = new RepositoryOwnedSupervisedLessonRow("different-row-id", rows[0].Lesson);
        var duplicate = RepositoryOwnedSupervisedTrainingAdmission.Admit(Grant([rows[0], duplicateSource]), [rows[0], duplicateSource],
            (_, _) => { calls++; return [1, 2]; }, out var invalidReport);
        Assert.False(duplicate.IsSuccess);
        Assert.Null(invalidReport);
        Assert.Equal(0, calls);
        // Invalid material behind a long row must also fail before the partition can hide it.
        var invalid = new RepositoryOwnedSupervisedLessonRow("invalid", rows[1].Lesson! with { Domain = "foreign" });
        var invalidInput = new[] { rows[2], invalid };
        var invalidResult = RepositoryOwnedSupervisedTrainingAdmission.Admit(Grant(invalidInput), invalidInput,
            (_, _) => { calls++; return new int[66]; }, out invalidReport);
        Assert.Equal(RepositoryOwnedSupervisedTrainingAdmission.LessonInvalidCode, invalidResult.ErrorCode);
        Assert.Null(invalidReport);
        Assert.Equal(0, calls);
        output.WriteLine("boundaryCases=5; orderedSchedule=300/200/100; duplicateControl=1; completedModelUpdates=0; BpeTrain=0; scope=admission-only; NativeAdmissionWiring=NOT_RUN");
    }

    [Fact]
    public async Task AllDeferredDoesNotPublish()
    {
        var evidenceRoot = Environment.GetEnvironmentVariable("XIIGEN_SFT_INGRESS_EVIDENCE_ROOT")
            ?? throw new InvalidOperationException("The assigned runner must supply a unique evidence root.");
        var longRow = Row("context66", "a", new string('a', 64));
        var fixture = new SftOptimizerContinuationContractTests.Fixture(evidenceRoot, [longRow]);
        output.WriteLine("retainedFixture=" + fixture.Root);
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(File.ReadAllBytes(fixture.ParentWeights)));
        SetOrderedBatch(fixture, [longRow]);
        var grantPath = Path.Combine(fixture.Root, "catalog-0", "grant.json");
        var secondGrant = JsonNode.Parse(File.ReadAllBytes(grantPath))!.AsObject();
        secondGrant["selector"] = "second-deferred-selector";
        secondGrant["transactionId"] = "second-deferred-tx";
        File.WriteAllText(Path.Combine(fixture.Root, "catalog-0", "second.json"), secondGrant.ToJsonString());
        var modelBefore = Snapshot(fixture.ModelRoot);
        var dpoBefore = Snapshot(fixture.DpoRoot);
        await using var app = Program.CreateLocalLoopbackHostCore([], fixture.ReadEnvironment, fixture.Root);
        await app.StartAsync();
        try
        {
            var owner = app.Services.GetRequiredService<CodeDocumentationSupervisedContinuationComposition>();
            Assert.NotNull(owner.Coordinator);
            var sessions = new List<IncrementalTrainingSession>();
            var completedUpdates = 0;
            var acceptedCandidates = 0;
            owner.SessionCreatedForTesting = sessions.Add;
            owner.Coordinator!.TrainingCompletedForTesting = trained => completedUpdates += trained.PerformedSupervisedUpdateCount;
            owner.CandidateAcceptedForTesting = _ => acceptedCandidates++;
            using var client = new HttpClient { BaseAddress = Program.ResolveStartedLoopbackAddress(app) };
            foreach (var selector in new[] { fixture.Selector, "second-deferred-selector", fixture.Selector })
            {
                using var response = await client.PostAsJsonAsync(CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                    new { selector });
                var body = await response.Content.ReadAsStringAsync();
                output.WriteLine(body);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var receipt = JsonSerializer.Deserialize<CodeDocumentationSupervisedContinuationResponseV1>(body, Json)!;
                Assert.True(receipt.IsSuccess);
                Assert.Equal("DEFERRED_ONLY", receipt.Outcome);
                Assert.Equal(1, receipt.PresentedLessonCount);
                Assert.Equal(0, receipt.AdmittedLessonCount);
                Assert.Equal(1, receipt.DeferredLessonCount);
                Assert.Equal(0, receipt.PerformedSupervisedUpdateCount);
                Assert.Equal(0, receipt.PublishedCheckpointCount);
                Assert.Equal(0, receipt.Cursor);
                Assert.Null(receipt.ChildCheckpointStep);
                Assert.Equal("context66", Assert.Single(receipt.Admission!.DeferredLessons).RowId);
                Assert.Equal(66, receipt.Admission.DeferredLessons[0].EncodedLength);
                Assert.DoesNotContain("TrainSupervisedTransaction", receipt.CompletedSteps!);
                Assert.DoesNotContain("AcceptCandidate", receipt.CompletedSteps!);
                Assert.DoesNotContain("PublishCheckpoint", receipt.CompletedSteps!);
                var address = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(fixture.Root,
                    SftOptimizerContinuationContractTests.Fixture.Domain, SftOptimizerContinuationContractTests.Fixture.Pattern,
                    SftOptimizerContinuationContractTests.Fixture.ModelId, "v1", "tiny-sft-tx-0").Value!;
                Assert.False(Directory.Exists(address.TransactionLeafRoot));
                var secondAddress = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(fixture.Root,
                    SftOptimizerContinuationContractTests.Fixture.Domain, SftOptimizerContinuationContractTests.Fixture.Pattern,
                    SftOptimizerContinuationContractTests.Fixture.ModelId, "v1", "second-deferred-tx").Value!;
                Assert.False(Directory.Exists(secondAddress.TransactionLeafRoot));
            }
            Assert.Equal(3, sessions.Count);
            Assert.All(sessions, session => Assert.Equal(0, session.Optimizer.ReadPortableMetadata(
                session.Model.GetCheckpointParameterEntries().Select(entry => new TrainingLoop.Optimizers.AdamWParameterBinding(entry.Key, entry.Parameter)).ToArray()).Value!.Step));
            Assert.Equal(0, completedUpdates);
            Assert.Equal(0, acceptedCandidates);
            Assert.Equal(modelBefore, Snapshot(fixture.ModelRoot));
            Assert.Equal(dpoBefore, Snapshot(fixture.DpoRoot));
            output.WriteLine("ordinaryHttpCalls=3; distinctSelectors=2; admission=1/0/1; cursor=0; modelUpdates=0; reservations=0; acceptedCandidates=0; publishedCheckpoints=0; BpeTrain=0; unchangedModelAndDpo=true");
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task NativeAdmissionWiring()
    {
        var evidenceRoot = Environment.GetEnvironmentVariable("XIIGEN_SFT_INGRESS_EVIDENCE_ROOT")
            ?? throw new InvalidOperationException("A unique evidence root is required.");
        var root = FindRepositoryRoot();
        using var fixtureJson = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, "experiments-v2/RP01-MICRO/N63IL/fixtures/ingress-length.json")));
        var originals = fixtureJson.RootElement.GetProperty("Train").EnumerateArray().ToArray();
        var rows = Enumerable.Range(0, 100).SelectMany(repetition => originals.Select(row =>
            Row(row.GetProperty("FileName").GetString()! + "#" + repetition,
                "// file: " + row.GetProperty("FileName").GetString(), row.GetProperty("Source").GetString()!))).ToArray();
        var fixture = new SftOptimizerContinuationContractTests.Fixture(evidenceRoot, rows);
        output.WriteLine("retainedFixture=" + fixture.Root);
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(File.ReadAllBytes(fixture.ParentWeights)));
        SetOrderedBatch(fixture, rows);
        var beforeModel = Snapshot(fixture.ModelRoot);
        var beforeDpo = Snapshot(fixture.DpoRoot);
        await using var app = Program.CreateLocalLoopbackHostCore([], fixture.ReadEnvironment, fixture.Root);
        var composition = app.Services.GetRequiredService<CodeDocumentationSupervisedContinuationComposition>();
        var spy = new InspectSeriesWithoutTraining(rows.Where((_, index) => index % 3 != 2).ToArray());
        composition.StepExecutorForTesting = spy;
        await app.StartAsync();
        try
        {
            Assert.NotNull(composition.Coordinator);
            using var client = new HttpClient { BaseAddress = Program.ResolveStartedLoopbackAddress(app) };
            using var response = await client.PostAsJsonAsync(CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                new { selector = fixture.Selector });
            var text = await response.Content.ReadAsStringAsync();
            output.WriteLine(text);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var receipt = JsonSerializer.Deserialize<CodeDocumentationSupervisedContinuationResponseV1>(text, Json)!;
            Assert.False(receipt.IsSuccess); // The spy does not manufacture trained-and-published success.
            Assert.Equal(SupervisedTransactionTrainingReceipt.StepFailedCode, receipt.ErrorCode);
            Assert.Equal((300, 200, 100), (receipt.PresentedLessonCount, receipt.AdmittedLessonCount, receipt.DeferredLessonCount));
            Assert.Equal(0, receipt.Cursor);
            Assert.Equal(0, receipt.PerformedSupervisedUpdateCount);
            Assert.Equal(0, receipt.PublishedCheckpointCount);
            Assert.Null(receipt.ChildCheckpointStep);
            Assert.Equal(1, spy.SeriesCalls);
            Assert.Equal(200, spy.InspectedRows);
            Assert.Equal(rows.Select(row => row.RowId), receipt.Admission!.PresentedRowIds);
            Assert.Equal(rows.Where((_, index) => index % 3 != 2).Select(row => row.RowId), receipt.Admission.AdmittedRowIds);
            Assert.Equal(rows.Where((_, index) => index % 3 == 2).Select(row => row.RowId), receipt.Admission.DeferredLessons.Select(row => row.RowId));
            Assert.Equal(receipt.Admission.AdmittedRowIds, receipt.Execution!.NotReachedRowIds);
            Assert.Empty(receipt.Execution.CompletedRowIds);
            var address = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(fixture.Root, Domain,
                SftOptimizerContinuationContractTests.Fixture.Pattern, SftOptimizerContinuationContractTests.Fixture.ModelId, "v1", "tiny-sft-tx-0").Value!;
            var reservationPath = Path.Combine(address.TransactionLeafRoot, FileSupervisedTrainingTransactionStore.ReservationFileName);
            using var reservation = JsonDocument.Parse(File.ReadAllBytes(reservationPath));
            var identity = reservation.RootElement.GetProperty("orderedBatch").Deserialize<RepositoryOwnedSupervisedBatchIdentity>()!;
            Assert.True(identity.IsValid(true));
            Assert.Equal(receipt.Admission.AdmittedBatchSha256, identity.AdmittedBatchSha256);
            Assert.Equal(300, identity.Rows.Count);
            Assert.Equal(200, identity.Decisions!.Count(row => row.Admitted));
            Assert.Equal(receipt.Admission.DeferredLessons.Select(row => row.RowId), identity.ToReport().Value!.DeferredLessons.Select(row => row.RowId));
            var store = new FileSupervisedTrainingTransactionStore(new SystemSupervisedTrainingTransactionClock());
            var request = new SupervisedTrainingTransactionRequest(fixture.Root, Domain,
                SftOptimizerContinuationContractTests.Fixture.Pattern, SftOptimizerContinuationContractTests.Fixture.ModelId,
                "v1", "tiny-sft-tx-0", 1, fixture.ParentManifest, Hash(File.ReadAllBytes(fixture.ParentWeights)),
                identity.SealedDatasetManifestSha256, identity.MaterialFraming, identity.TargetMode, batchIdentity: identity);
            Assert.True(store.ReadExisting(request).IsSuccess);
            // Stored decisions are read strictly, including null entries and duplicate properties.
            var corrupt = JsonNode.Parse(File.ReadAllBytes(reservationPath))!.AsObject();
            corrupt["orderedBatch"]!["Decisions"]![0] = null;
            File.WriteAllText(reservationPath, corrupt.ToJsonString());
            Assert.Equal(FileSupervisedTrainingTransactionStore.ReservationInvalidCode, store.ReadExisting(request).ErrorCode);
            Assert.Equal(beforeModel, Snapshot(fixture.ModelRoot));
            Assert.Equal(beforeDpo, Snapshot(fixture.DpoRoot));

            // The real accounting producer receives completion from the shared series seam.
            // Substitute callbacks exercise failure before step zero and after step zero; no model calls occur.
            foreach (var failAt in new[] { 0, 1 })
            {
                var progress = new SupervisedTrainingExecutionProgress(["first", "second"]);
                ISupervisedTrainingStepExecutor executor = new FailAtStep(failAt);
                Assert.Throws<InvalidOperationException>(() => executor.ExecuteSeries(null!,
                    [new([1, 2], 1), new([2, 3], 1)], [], CancellationToken.None,
                    stepCompleted: progress.StepCompleted));
                Assert.Equal(failAt, progress.Snapshot().CompletedUpdateCount);
                Assert.Equal(2 - failAt, progress.Snapshot().NotReachedRowIds.Count);
            }
            output.WriteLine("ordinaryInput=300; nativeSeriesInspected=200; deferred=100; completedNativeUpdates=0; Forward=0; Backward=0; BpeTrain=0; callbackFailureAccounting=0/1; publication=0");
        }
        finally { await app.StopAsync(); }
    }

    private sealed class InspectSeriesWithoutTraining(IReadOnlyList<RepositoryOwnedSupervisedLessonRow> expected) : ISupervisedTrainingStepExecutor
    {
        internal int SeriesCalls { get; private set; }
        internal int InspectedRows { get; private set; }
        public float Execute(IncrementalTrainingSession session, IReadOnlyList<int> tokens, float weight,
            IReadOnlyList<TensorCore.Layers.Parameter> parameters) => throw new InvalidOperationException("No individual model step is permitted.");
        public float[] ExecuteSeries(IncrementalTrainingSession session, IReadOnlyList<TrainingLoop.SupervisedTokenStep> series,
            IReadOnlyList<TensorCore.Layers.Parameter> parameters, CancellationToken token, Func<IDisposable>? acquireStepMutationPermit = null,
            Action<int, float>? stepCompleted = null)
        {
            SeriesCalls++;
            Assert.Equal(expected.Count, series.Count);
            for (var index = 0; index < series.Count; index++)
            {
                Assert.Equal(SupervisedTextSequence.EncodeJointLf(session.Tokenizer, expected[index].Lesson.Prompt,
                    expected[index].Lesson.Response), series[index].TokenIds);
                Assert.Equal((float)expected[index].Lesson.Weight, series[index].Weight);
                InspectedRows++;
            }
            throw new InvalidOperationException("Structural spy stops before any native update.");
        }
    }

    private sealed class FailAtStep(int failAt) : ISupervisedTrainingStepExecutor
    {
        private int _calls;
        public float Execute(IncrementalTrainingSession session, IReadOnlyList<int> tokens, float weight,
            IReadOnlyList<TensorCore.Layers.Parameter> parameters)
            => _calls++ == failAt ? throw new InvalidOperationException("Assigned callback failure.") : 0;
    }

    private static void SetOrderedBatch(SftOptimizerContinuationContractTests.Fixture fixture, IReadOnlyList<RepositoryOwnedSupervisedLessonRow> rows)
    {
        var path = Path.Combine(fixture.Root, "catalog-0", "grant.json");
        var grant = JsonNode.Parse(File.ReadAllBytes(path))!.AsObject();
        grant["schemaVersion"] = CodeDocumentationSupervisedContinuationConfiguration.BatchGrantSchemaVersionName;
        grant["admissionProfile"] = CodeDocumentationSupervisedContinuationConfiguration.DeferOverContextProfileName;
        grant["maximumLessonsPerCall"] = rows.Count;
        grant.Remove("nextLesson");
        grant["orderedLessons"] = JsonSerializer.SerializeToNode(rows.Select(row => new { rowId = row.RowId, weight = row.Lesson.Weight, learningRateBudget = .001f }));
        File.WriteAllText(path, grant.ToJsonString());
    }

    private static RepositoryOwnedSupervisedLessonRow Row(string id, string prompt, string response)
        => new(id, new TrainingExample(prompt, response, Domain, 1, DateTimeOffset.UnixEpoch,
            TrainingSourceProvenance.CreateSourceId("fixture/" + id, response)));

    private static RepositoryOwnedSupervisedTrainingGrant Grant(IReadOnlyList<RepositoryOwnedSupervisedLessonRow> rows, string? tokenizerSha = null)
        => new(RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind, RepositoryOwnedSupervisedContinuationMode.NewSftEpoch,
            Domain, SupervisedTargetMode.AllTargets, 64, 0, rows.Count, new string('1', 64), new string('2', 64),
            tokenizerSha ?? new string('3', 64), new string('4', 64), rows.Select(row => new RepositoryOwnedSupervisedGrantRow(
                row.RowId, row.Lesson!.SourceId, RepositoryOwnedSupervisedTrainingAdmission.ComputeLessonContentSha256(row.Lesson).Value)).ToArray());

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string[] Snapshot(string root) => Directory.GetFiles(root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
        .Select(path => Path.GetRelativePath(root, path) + "|" + Hash(File.ReadAllBytes(path))).ToArray();
    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root is required by the assigned fixture.");
    }
}
