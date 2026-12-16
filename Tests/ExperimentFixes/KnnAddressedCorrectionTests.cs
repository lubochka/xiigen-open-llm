// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the ADDRESSED DELIVERY of a correcting lesson to the chosen owner of the memory
// (a narrow slice of the twelfth transfer row of the register of fixes from the experiments, identifier FIX-KDP;
// the child owner of the requirement is the card "a correction teaches the chosen owner, another's memory
// stays as before").
//
// What is checked here, in human terms. A user corrected an answer. The correcting lesson must reach
// exactly the trained unit that gave this answer, and no other. Four things
// are checked, each with its own decisive check:
//   1) the binding of the domain, the model and its version: the lesson carries which domain, which model and which
//      version of it the lesson refers to, and the delivery COMPARES this and does not take it on trust;
//   2) the chosen writer: the lesson is applied precisely to the unit object that answered; this
//      is proved by the member ACTUALLY called with the actual object, not by a record in fields;
//   3) restoration: after the mark is raised from disk the addressed delivery goes on working;
//   4) durable deduplication AFTER a successful application: the same lesson repeated is not applied
//      a second time, the sign of this lives on disk, and with a FAILED application no mark appears,
//      that is, the lesson stays applicable.
//
// What was broken in the experimental prototype. The set of deliveries (HashSet) was filled already at the decision, BEFORE
// training. So a failed delivery was still considered to have taken place: the lesson was lost silently. This
// prototype is DELIBERATELY not transferred here, and the check "no mark on failure" guards exactly this.
//
// What these checks are NOT, named directly. This is NOT a general admission of domain ranking functions: no
// catalogue of principles is created or switched on here. This is NOT a measurement of the benefit of training: no
// accuracy is improved or claimed here. This is NOT proof that the state is preserved byte for
// byte: the state identity is only carried over and compared. The writer behind the training boundary is
// a fake composition of THESE checks; the product's admitted writer belongs to its own owner and
// is absent from this slice.
//
// What the binding of a repeat to the material added. A repeat is recognised by the UNCHANGING material, not by
// the composite key alone, and the outcome of an already completed training is saved as a separate record:
//   5) an exact repeat returns the former receipt, and the binding to the material in it is the same;
//   6) the same key with ANOTHER correction material gets a named conflict before training, and
//      the former accepted record stays unchanged on disk;
//   7) a publication refusal AFTER a paid training saves the observed outcome, and a repeat of the same
//      material no longer pays for training a second time;
//   8) a receipt of the FIRST record kind, which has no binding field at all, is read, but there is nothing to check
//      the exactness of the repeat by: a named refusal before training, the former application mark
//      is not deleted and the binding is not completed from the new request.
//
// Native preparation is lazy: selecting only stub methods performs no native Train.
// The expense of native training. The shared unchanging preparation trains two owners (2 native
// trainings). Each of the two native checks adds exactly one training of the corrected candidate,
// 4 native trainings in total, exactly the local limit assigned by the card. The other checks are
// pure: 0 native trainings, 0 accesses to the model; they count accesses to the FAKE training
// boundary with a separate counter, and that is not a native training of the model.
//
// Numeric comparisons. All the assertions here are EXACT: string equality of answers, equality of object
// references, equality of call counters, equality of identities. There is not a single comparison with a tolerance,
// so the question "is the value distinguishable against the tolerance" does not apply to this file.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Xunit;

// A fake unit without a model. Needed by the pure checks: they judge the coordinator, not the training,
// so native training is not required for them at all.
internal sealed class StubAddressedCorrectionUnit : ILogicalUnit<string, string>
{
    // The answer that this fake unit gives for any input.
    private readonly string _answer;

    // A fake unit is created from one answer: it has no trained state of its own.
    internal StubAddressedCorrectionUnit(string answer) => _answer = answer;

    // Whether this call had the key of the actual features. Needed to observe the ordinary flow.
    internal bool SawPredicateKey { get; private set; }

    // The feature carrier that the flow really gave to the unit. This is not a copy of the ledger.
    internal object? SeenPredicateCarrier { get; private set; }

    // Giving the answer in the project's common envelope, as the real unit does.
    public Task<OperationResult<LogicalUnitResult<string>>> ExecuteAsync(
        LogicalUnitRequest<string> request,
        CancellationToken cancellationToken = default)
    {
        // First remember the carrier that came into this call, then answer.
        object? seenCarrier = null;
        // The key is absent until reading the metadata finds it.
        var sawPredicateKey = false;
        // Reading the key does not replace an unsupported carrier and does not turn null into an array.
        if (request.Metadata is not null &&
            request.Metadata.TryGetValue("predicate_ids", out var carrier))
        {
            // The key was there. The value may be an empty array, a sequence or a foreign type.
            sawPredicateKey = true;
            // The very object that was passed is saved, not a new copy.
            seenCarrier = carrier;
        }

        // The fields stay visible to the check after the answer is returned.
        SawPredicateKey = sawPredicateKey;
        // No key means no carrier. If there is a key, this is its original value, including null.
        SeenPredicateCarrier = seenCarrier;
        // The answer does not depend on the carrier: this unit is not trained and does not refuse on its behalf.
        return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Ok(
            new LogicalUnitResult<string>(
                request.UnitId,
                request.UnitRole,
                request.DomainTag,
                _answer,
                1.0,
                [],
                [request.DomainTag],
                [],
                [])));
    }
}

// Capturing the argument and the return of Record in the ordinary flow. The ledger itself stays the product one.
internal sealed class FlowRecordCapturingLedger : IAnsweredDeliveryLedger<string>
{
    // The product ledger into which the record goes. Search and confirmation go to it as well.
    private readonly KnnAnsweredDeliveryLedger<string> _inner;

    // The wrapper only remembers the boundary of Record. It does not replace the behaviour of the ledger.
    internal FlowRecordCapturingLedger(KnnAnsweredDeliveryLedger<string> inner) => _inner = inner;

    // The same product ledger, so that the check reads the saved row, not a copy in the wrapper.
    internal KnnAnsweredDeliveryLedger<string> Inner => _inner;

    // The array that the flow passed to Record. For an honest sequence this is one snapshot.
    internal string[]? ArgumentPassedToRecord { get; private set; }

    // The output that Record returned to the caller. Its array is deliberately corrupted below.
    internal AnsweredDelivery<string>? ReturnedByRecord { get; private set; }

    // Record the output and keep both the argument and the returned object.
    public OperationResult<AnsweredDelivery<string>> RecordDelivery(
        string runId,
        string deliveryId,
        ILogicalUnit<string, string> selectedUnit,
        string answeredUnitId,
        string answeredUnitRole,
        string answeredDomainTag,
        string originalQuery,
        string unitAnswer,
        string shownText,
        string[]? inputPredicateIds)
    {
        // The argument is remembered by the very reference the flow gave.
        ArgumentPassedToRecord = inputPredicateIds;
        // The product ledger records the output by its own rules.
        var recorded = _inner.RecordDelivery(
            runId,
            deliveryId,
            selectedUnit,
            answeredUnitId,
            answeredUnitRole,
            answeredDomainTag,
            originalQuery,
            unitAnswer,
            shownText,
            inputPredicateIds);
        // A successful return is saved so that the check can corrupt precisely its array.
        if (recorded.IsSuccess && recorded.Value is not null)
            ReturnedByRecord = recorded.Value;
        // The flow receives the same envelope that the product ledger returned.
        return recorded;
    }
}

// A fake owner directory. It lets the checks set exactly the live identity that
// the coordinator judges, and substitute it between two accesses.
internal sealed class StubAddressedCorrectionDirectory : IAddressedCorrectionOwnerDirectory<string>
{
    // The directory entries by model identity: the owner's description and its executable object.
    private readonly Dictionary<string, ResolvedLogicalUnitRegistryEntry<string, string>> _entries = new(StringComparer.Ordinal);

    // A counter of accesses: it shows that the coordinator reads the live identity twice, before training and
    // before publication.
    internal int ResolveCalls { get; private set; }

    // Substituting an entry between accesses: this is how the case "another writer replaced the owner" is checked.
    internal Action<int>? BeforeResolve { get; set; }

    // A transient lookup failure preserves the stored owner for the next call.
    internal int? RefuseOnResolveCall { get; set; }

    // Put an owner into the directory or replace its entry.
    internal void Put(LogicalUnitDescriptor descriptor, ILogicalUnit<string, string> unit)
        => _entries[descriptor.UnitId] = new ResolvedLogicalUnitRegistryEntry<string, string>(descriptor, unit);

    // Reading the latest version of an owner by the model identity.
    public OperationResult<ResolvedLogicalUnitRegistryEntry<string, string>> ResolveLatestOwnerById(string unitId)
    {
        // The access number is increased before the substitution so that the check knows which access is under way.
        ResolveCalls++;
        // The check can substitute the entry right before the needed access.
        BeforeResolve?.Invoke(ResolveCalls);
        if (ResolveCalls == RefuseOnResolveCall)
            return OperationResult<ResolvedLogicalUnitRegistryEntry<string, string>>.Fail(
                "Owner lookup temporarily unavailable.", "STUB_OWNER_LOOKUP_UNAVAILABLE");
        // An absent owner is returned as a refusal in the same envelope as in the product registry.
        return _entries.TryGetValue(unitId, out var entry)
            ? OperationResult<ResolvedLogicalUnitRegistryEntry<string, string>>.Ok(entry)
            : OperationResult<ResolvedLogicalUnitRegistryEntry<string, string>>.Fail(
                $"No logical unit registered for exact id '{unitId}'.",
                "LOGICAL_UNIT_ID_NOT_FOUND");
    }
}

// A fake training and publication boundary for the pure checks. It does not perform a single native
// training: it only RECORDS what exactly was passed to it and refuses on the check's order.
internal sealed class StubAddressedCorrectionWriter : IAddressedCorrectionWriter<string>
{
    // How many times the coordinator asked to train a candidate. Zero means a refusal BEFORE training.
    internal int TrainCalls { get; private set; }
    // How many times the coordinator asked to publish a candidate.
    internal int PublishCalls { get; private set; }
    // The unit object that the coordinator passed for training. This is the proof of addressing.
    internal ILogicalUnit<string, string>? HandedOverUnit { get; private set; }
    // The check's order "training failed".
    internal bool FailTraining { get; set; }
    // The check's order "publication failed AFTER a paid training".
    internal bool FailPublication { get; set; }
    // The identity of the owner that the fake writer will declare published.
    internal AddressedCorrectionOwnerIdentity? PublishAs { get; set; }

    // The original training example of the output that the coordinator passed to the writer. The reason for editing the harness:
    // the contract of the training boundary now brings the material of the completed output to the lesson writer.
    internal AddressedCorrectionAnsweredMaterial<string>? HandedOverMaterial { get; private set; }

    // The actual input context of the output that the coordinator passed for training.
    // Its own array: a later edit of the request's array does not change this evidence. null means the context was not passed.
    internal string[]? HandedOverInputPredicateIds { get; private set; }

    // Training a candidate: the owner object and the material are remembered, the model is not called.
    public OperationResult<AddressedCorrectionCandidate<string>> TrainCorrectedOwner(
        ILogicalUnit<string, string> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<string> answeredMaterial,
        string correctedExampleId,
        string correctedAnswer,
        CancellationToken cancellationToken)
    {
        // The training counter grows only here: by it the checks judge "BEFORE training".
        TrainCalls++;
        // The passed object is remembered by exactly the reference that was given.
        HandedOverUnit = selectedUnit;
        // The output material is remembered in the same way: it shows that it reached the writer.
        HandedOverMaterial = answeredMaterial;
        // The output context is remembered as its own copy so that the check sees precisely the input that was passed.
        if (answeredMaterial.InputPredicateIds is null)
        {
            // A context that was not passed stays unknown, not an empty array.
            HandedOverInputPredicateIds = null;
        }
        else
        {
            // Its own array of the same length, including a separate empty array for a known empty context.
            var copiedContext = new string[answeredMaterial.InputPredicateIds.Length];
            // The same features that the coordinator gave to the training boundary are carried over into the copy.
            Array.Copy(answeredMaterial.InputPredicateIds, copiedContext, copiedContext.Length);
            // From here on the check reads this copy, not the request's array.
            HandedOverInputPredicateIds = copiedContext;
        }
        // An ordered training refusal is returned in the common envelope.
        if (FailTraining)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                "Подставное обучение отказано по приказу проверки.",
                "STUB_TRAINING_REFUSED");

        // The candidate is returned as a fake unit with the corrected answer.
        return OperationResult<AddressedCorrectionCandidate<string>>.Ok(
            new AddressedCorrectionCandidate<string>(
                owner,
                new StubAddressedCorrectionUnit(correctedAnswer),
                "v2"));
    }

    // Publishing a candidate: on the check's order it refuses AFTER a paid training.
    public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<string> candidate,
        CancellationToken cancellationToken)
    {
        // The publication counter grows only here.
        PublishCalls++;
        // An ordered publication refusal is returned in the common envelope.
        if (FailPublication)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(
                "Подставная публикация отказана по приказу проверки.",
                "STUB_PUBLICATION_REFUSED");

        // The published identity is either set by the check or is the same owner with a new version.
        return OperationResult<AddressedCorrectionOwnerIdentity>.Ok(
            PublishAs ?? candidate.Owner with
            {
                Version = candidate.NextVersion,
                RegistrationOrder = candidate.Owner.RegistrationOrder + 1,
                TrainedStateIdentity = $"{candidate.Owner.UnitId}@{candidate.NextVersion}"
            });
    }
}

// The training and publication boundary on the REAL native nearest-neighbour training block
// (KNN: K-Nearest Neighbours).
//
// It owns the full training set of each owner, replaces the row being corrected IN IT and
// trains a new candidate by real native training. Publication goes through the real product
// unit registry. This is a fake COMPOSITION of the checks: the product's admitted writer belongs
// to another owner of the transfer and is not created in this slice.
internal sealed class NativeKnnAddressedCorrectionWriter : IAddressedCorrectionWriter<string>
{
    // The real product registry: the corrected owner is published into it.
    private readonly InMemoryLogicalUnitRegistry _registry;
    // The owners' full training sets by model identity. The writer owns them.
    private readonly Dictionary<string, LogicalKnnTrainingExample<string, string>[]> _corpora;

    // How many times NATIVE training of a corrected candidate was performed. It is part of the expense accounting.
    internal int NativeTrainCalls { get; private set; }
    // The unit object that the coordinator passed for training. The proof of addressing.
    internal ILogicalUnit<string, string>? HandedOverUnit { get; private set; }

    // The writer is assembled from the registry and the owners' training sets.
    internal NativeKnnAddressedCorrectionWriter(
        InMemoryLogicalUnitRegistry registry,
        Dictionary<string, LogicalKnnTrainingExample<string, string>[]> corpora)
    {
        _registry = registry;
        _corpora = corpora;
    }

    // The original training example of the output that the coordinator passed to the writer. The reason for editing the harness:
    // the contract of the training boundary now brings the material of the completed output to the lesson writer.
    internal AddressedCorrectionAnsweredMaterial<string>? HandedOverMaterial { get; private set; }

    // Train the corrected candidate on the full set of the CHOSEN owner.
    public OperationResult<AddressedCorrectionCandidate<string>> TrainCorrectedOwner(
        ILogicalUnit<string, string> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<string> answeredMaterial,
        string correctedExampleId,
        string correctedAnswer,
        CancellationToken cancellationToken)
    {
        // The passed object is remembered by exactly the reference that was given.
        HandedOverUnit = selectedUnit;
        // The output material is remembered in the same way: it shows that it reached the writer.
        HandedOverMaterial = answeredMaterial;
        // The set taken is the set of PRECISELY this owner: another's set must not be trained on.
        if (!_corpora.TryGetValue(owner.UnitId, out var corpus))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                $"Учебного набора владельца '{owner.UnitId}' у писателя нет.",
                "OWNED_CORPUS_MISSING");

        // In the copy of the set exactly one assigned lesson row is replaced.
        var corrected = corpus
            .Select(row => string.Equals(row.ExampleId, correctedExampleId, StringComparison.Ordinal)
                ? row with { Output = correctedAnswer }
                : row)
            .ToArray();

        // The row being corrected must exist: otherwise the lesson corrects emptiness.
        if (!corrected.Any(row => string.Equals(row.ExampleId, correctedExampleId, StringComparison.Ordinal)))
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(
                $"Строки урока '{correctedExampleId}' в наборе владельца '{owner.UnitId}' нет.",
                "CORRECTED_ROW_MISSING");

        // Native training: the same training block, the same vector sizes and the same number of neighbours.
        NativeTrainCalls++;
        var trained = KnnLogicalUnit<string, string>.Train(
            owner.UnitId,
            owner.UnitRole,
            owner.DomainTag,
            corrected,
            input => input,
            vectorDimensions: 32,
            k: 1);

        // A refusal of native training is returned as it is, together with its code.
        if (!trained.IsSuccess)
            return OperationResult<AddressedCorrectionCandidate<string>>.Fail(trained.ErrorMessage, trained.ErrorCode);

        // The corrected set becomes the owner's set only together with the trained candidate.
        _corpora[owner.UnitId] = corrected;

        // The candidate is returned still NOT published: publication is a separate step.
        return OperationResult<AddressedCorrectionCandidate<string>>.Ok(
            new AddressedCorrectionCandidate<string>(owner, trained.Value!, "v2"));
    }

    // Publish ONLY the chosen owner with a new version in the real registry.
    public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<string> candidate,
        CancellationToken cancellationToken)
    {
        // Registering a new version goes by the registry's product path, not by substituting an entry.
        var registered = _registry.Register<string, string>(
            candidate.Owner.UnitId,
            candidate.Owner.UnitRole,
            candidate.Owner.DomainTag,
            candidate.NextVersion,
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            candidate.CorrectedUnit);

        // A registry refusal is returned as it is.
        if (!registered.IsSuccess)
            return OperationResult<AddressedCorrectionOwnerIdentity>.Fail(registered.ErrorMessage, registered.ErrorCode);

        // The state identity is DECLARED by the writer. This is not a fingerprint of the state's bytes: the full
        // carrier of the state belongs to its own owner and is not created here.
        return OperationResult<AddressedCorrectionOwnerIdentity>.Ok(candidate.Owner with
        {
            Version = registered.Value!.Version,
            RegistrationOrder = registered.Value.RegistrationOrder,
            TrainedStateIdentity = $"{candidate.Owner.UnitId}@{registered.Value.Version}"
        });
    }
}

// The shared unchanging preparation of NATIVE training: two owners, the same query text, different
// answers. It is trained ONCE for the whole class of checks: 2 native trainings.
public sealed class AddressedCorrectionNativePanel
{
    // The domain of both owners. It is one: the address is the model identity, not the domain.
    internal const string Domain = "credit-domain";
    // The role of both owners. It is one: a role is the place that the owner takes, not its address.
    internal const string Role = "credit-writer";
    // The identity of the first model, the owner that answers "review".
    internal const string OwnerOneId = "unit-credit-owner-one";
    // The identity of the second model, the owner that answers "archive".
    internal const string OwnerTwoId = "unit-credit-owner-two";
    // The query text that is the same for both owners: it is exactly what cannot be the address.
    internal const string SharedPrompt = "approve report";
    // The identity of the lesson row being corrected. It is the same for both: the rows belong to different sets.
    internal const string CorrectedRowId = "row-approve-report";

    // The training set of the first owner: the row being corrected plus an explicitly different row.
    internal LogicalKnnTrainingExample<string, string>[] OwnerOneCorpus { get; }
    // The training set of the second owner, of the same form.
    internal LogicalKnnTrainingExample<string, string>[] OwnerTwoCorpus { get; }
    // Native preparation runs only when a native test reads a unit, never for stub-only tests.
    private readonly Lazy<(KnnLogicalUnit<string, string> One, KnnLogicalUnit<string, string> Two)> _units;
    // Both native tests reuse the same two trained units.
    internal KnnLogicalUnit<string, string> OwnerOneUnit => _units.Value.One;
    internal KnnLogicalUnit<string, string> OwnerTwoUnit => _units.Value.Two;

    // Creating the fixture stores examples and a factory; it performs no native training.
    public AddressedCorrectionNativePanel()
    {
        // The set of the first owner: on the shared query it is trained to answer "review".
        OwnerOneCorpus =
        [
            new LogicalKnnTrainingExample<string, string>(
                CorrectedRowId, SharedPrompt, "review", ["APPROVAL"], [Domain], [CorrectedRowId]),
            new LogicalKnnTrainingExample<string, string>(
                "row-archive-ticket", "archive closed ticket", "close", ["ARCHIVE"], [Domain], ["row-archive-ticket"])
        ];

        // The set of the second owner: on THE SAME shared query it is trained to answer "archive".
        OwnerTwoCorpus =
        [
            new LogicalKnnTrainingExample<string, string>(
                CorrectedRowId, SharedPrompt, "archive", ["APPROVAL"], [Domain], [CorrectedRowId]),
            new LogicalKnnTrainingExample<string, string>(
                "row-archive-ticket", "archive closed ticket", "close", ["ARCHIVE"], [Domain], ["row-archive-ticket"])
        ];

        _units = new Lazy<(KnnLogicalUnit<string, string>, KnnLogicalUnit<string, string>)>(TrainOwners);
    }

    // Only native-unit access reaches the two existing training calls.
    private (KnnLogicalUnit<string, string>, KnnLogicalUnit<string, string>) TrainOwners()
    {
        // The first native training of the preparation.
        var one = KnnLogicalUnit<string, string>.Train(
            OwnerOneId, Role, Domain, OwnerOneCorpus, input => input, vectorDimensions: 32, k: 1);
        // A failure of the preparation must be visible at once and not turn into an unclear refusal later.
        Assert.True(one.IsSuccess, one.ErrorMessage);

        // The second native training of the preparation.
        var two = KnnLogicalUnit<string, string>.Train(
            OwnerTwoId, Role, Domain, OwnerTwoCorpus, input => input, vectorDimensions: 32, k: 1);
        Assert.True(two.IsSuccess, two.ErrorMessage);
        return (one.Value!, two.Value!);
    }
}

// Decisive checks of the addressed delivery of a correcting lesson.
public sealed class KnnAddressedCorrectionTests : IClassFixture<AddressedCorrectionNativePanel>
{
    // The shared unchanging preparation of native training.
    private readonly AddressedCorrectionNativePanel _panel;

    // The checks receive the preparation once per class: there are no repeated trainings of the preparation.
    public KnnAddressedCorrectionTests(AddressedCorrectionNativePanel panel) => _panel = panel;

    // The folder of the durable marks of this check. Each check has its own, so that the checks do not interfere with each other.
    private static string NewJournalRoot(string name)
        => Path.Combine(
            Environment.GetEnvironmentVariable("XIIGEN_ADDRESSED_CORRECTION_EVIDENCE_ROOT") ?? Path.GetTempPath(),
            "llm-addressed-correction-journal",
            $"{name}-{Guid.NewGuid():N}");

    // Retain raw receipts only when the explicitly selected evidence run supplies a root.
    private static void FinishJournal(string journalRoot)
    {
        if (Environment.GetEnvironmentVariable("XIIGEN_ADDRESSED_CORRECTION_EVIDENCE_ROOT") is null)
            Directory.Delete(journalRoot, recursive: true);
    }

    // The owner's description for the fake owner directory.
    private static LogicalUnitDescriptor Descriptor(string unitId, string version, long order)
        => new(
            unitId,
            AddressedCorrectionNativePanel.Role,
            AddressedCorrectionNativePanel.Domain,
            version,
            LogicalUnitTrustState.Trusted,
            IsLearned: true,
            typeof(string),
            typeof(string),
            order);

    // The owner's identity assembled from its description.
    private static AddressedCorrectionOwnerIdentity Owner(LogicalUnitDescriptor descriptor)
        => new(
            descriptor.DomainTag,
            descriptor.DomainTag,
            descriptor.UnitId,
            descriptor.UnitRole,
            descriptor.Version,
            descriptor.RegistrationOrder,
            $"{descriptor.UnitId}@{descriptor.Version}");

    // The identity of the actual answer of THE SAME owner in the same run.
    private static AddressedCorrectionResponseEvidence EvidenceOf(
        string runId,
        AddressedCorrectionOwnerIdentity owner)
        => new(
            runId,
            owner.UnitId,
            owner.DomainTag,
            owner.Version,
            owner.RegistrationOrder,
            owner.TrainedStateIdentity);

    // The original training example of a completed output: the question, the unit's raw answer and the text shown.
    //
    // The reason this composition appeared: the contract of the training boundary now brings the output material to
    // the lesson writer, so a request for addressed delivery must name it. The owner's former answer
    // is supplied with the same shared query text on which both owners of the panel are trained.
    private static AddressedCorrectionAnsweredMaterial<string> MaterialOf(
        AddressedCorrectionOwnerIdentity owner,
        string unitAnswer,
        string[]? inputPredicateIds)
        => new(
            $"delivery-of-{owner.UnitId}",
            AddressedCorrectionNativePanel.SharedPrompt,
            unitAnswer,
            // The text shown to a human differs from the raw answer by a formatting explanation: it is exactly
            // this difference that makes the two fields separate.
            unitAnswer + " (показано пользователю)",
            // The actual input of the output. null here is an unknown context, an empty array is a known empty one.
            inputPredicateIds);

    // A request for addressed delivery assembled from the owner's identity and its actual answer.
    private static AddressedCorrection<string> Request(
        string runId,
        string feedbackId,
        AddressedCorrectionOwnerIdentity owner,
        string correctedAnswer,
        AddressedCorrectionResponseEvidence? evidence = null,
        string previousUnitAnswer = "review",
        string[]? inputPredicateIds = null,
        bool omitInputContext = false)
        => new(
            runId,
            feedbackId,
            owner,
            evidence ?? EvidenceOf(runId, owner),
            // An ordinary request of this harness carries an explicitly empty context. Omitting the context is a separate flag.
            MaterialOf(owner, previousUnitAnswer, omitInputContext ? null : inputPredicateIds ?? []),
            AddressedCorrectionNativePanel.CorrectedRowId,
            correctedAnswer);

    // One ordinary question to a trained unit with the shared query text.
    private static async Task<string> AskAsync(ILogicalUnit<string, string> unit, string unitId)
    {
        // The question is asked with the same shared text on which both owners are trained.
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-credit-readout",
            unitId,
            AddressedCorrectionNativePanel.Role,
            AddressedCorrectionNativePanel.Domain,
            AddressedCorrectionNativePanel.SharedPrompt,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        // A failure of an ordinary reading must be visible at once.
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        // The answer itself is given out: it is what is compared as an exact string.
        return answer.Value!.Output;
    }

    // Assemble the real registry with both trained owners and return their live descriptions.
    private (InMemoryLogicalUnitRegistry Registry, LogicalUnitDescriptor One, LogicalUnitDescriptor Two) NewNativeRegistry()
    {
        // The real product unit registry. Each check has its own: the order is not inherited.
        var registry = new InMemoryLogicalUnitRegistry();
        // The first owner is registered first: this is that very "first registered" one
        // that the faulty prototype always chose.
        var one = registry.Register<string, string>(
            AddressedCorrectionNativePanel.OwnerOneId,
            AddressedCorrectionNativePanel.Role,
            AddressedCorrectionNativePanel.Domain,
            "v1",
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            _panel.OwnerOneUnit);
        Assert.True(one.IsSuccess, one.ErrorMessage);
        // The second owner is registered second.
        var two = registry.Register<string, string>(
            AddressedCorrectionNativePanel.OwnerTwoId,
            AddressedCorrectionNativePanel.Role,
            AddressedCorrectionNativePanel.Domain,
            "v1",
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            _panel.OwnerTwoUnit);
        Assert.True(two.IsSuccess, two.ErrorMessage);
        // The registry and both live descriptions are given to the check.
        return (registry, one.Value!, two.Value!);
    }

    // CREDIT-SELECTED. Requirement 2: the lesson is applied to the CHOSEN owner, another's memory is as before.
    // Native training: 1 corrected candidate. Ordinary readings: 4.
    [Fact]
    public async Task CorrectionChangesSelectedOwnerOnly()
    {
        // The real registry with both trained owners.
        var (registry, one, two) = NewNativeRegistry();
        // The original answers are read BEFORE the correction: they are the "before".
        Assert.Equal("review", await AskAsync(_panel.OwnerOneUnit, one.UnitId));
        Assert.Equal("archive", await AskAsync(_panel.OwnerTwoUnit, two.UnitId));

        // The writer owns the full sets of both owners.
        var writer = new NativeKnnAddressedCorrectionWriter(registry, new()
        {
            [one.UnitId] = _panel.OwnerOneCorpus,
            [two.UnitId] = _panel.OwnerTwoCorpus
        });
        // The coordinator is assembled on the real registry through the product adapter of the owner directory.
        var journalRoot = NewJournalRoot("credit-selected");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(
            new LogicalUnitRegistryAddressedCorrectionDirectory<string>(registry),
            writer,
            journalRoot);

        // The correction is addressed to the SECOND owner: it answered "archive".
        var applied = await coordinator.ApplyAsync(
            Request("run-credit-01", "feedback-credit-01", Owner(two), "archive then notify"));
        // The delivery must take place.
        Assert.True(applied.IsSuccess, applied.ErrorMessage);

        // Native training is performed exactly once: one lesson, one training.
        Assert.Equal(1, writer.NativeTrainCalls);
        // The proof of addressing: the object ACTUALLY passed to the writer is the one that answered.
        Assert.Same(_panel.OwnerTwoUnit, writer.HandedOverUnit);

        // The receipt must name separately the version that ANSWERED and the version that
        // is PUBLISHED: if they are mixed, the transition of versions becomes invisible.
        Assert.Equal("v1", applied.Value!.SelectedVersion);
        Assert.Equal("v2", applied.Value.PublishedVersion);
        Assert.True(applied.Value.PublishedRegistrationOrder > applied.Value.SelectedRegistrationOrder);
        // The receipt names precisely the chosen owner.
        Assert.Equal(two.UnitId, applied.Value.UnitId);

        // The chosen owner is read from the registry anew and answers with the CORRECTED answer.
        var correctedTwo = registry.ResolveLatestById<string, string>(two.UnitId);
        Assert.True(correctedTwo.IsSuccess, correctedTwo.ErrorMessage);
        Assert.Equal("archive then notify", await AskAsync(correctedTwo.Value!.Unit, two.UnitId));

        // Another's memory stayed as before: the first owner still answers "review".
        var untouchedOne = registry.ResolveLatestById<string, string>(one.UnitId);
        Assert.True(untouchedOne.IsSuccess, untouchedOne.ErrorMessage);
        Assert.Equal("v1", untouchedOne.Value!.Descriptor.Version);
        Assert.Equal(one.RegistrationOrder, untouchedOne.Value.Descriptor.RegistrationOrder);
        Assert.Equal("review", await AskAsync(untouchedOne.Value.Unit, one.UnitId));

        // The folder of this check's marks is deleted: the check leaves no temporary folders of its own.
        Directory.Delete(journalRoot, recursive: true);
    }

    // CREDIT-PARITY. Requirement 2: choosing the FIRST registered owner is legitimate too.
    // This is a positive control: the right address does not have to be "not the first".
    // Native training: 1 corrected candidate. Ordinary readings: 2.
    [Fact]
    public async Task FirstSelectedOwnerRemainsValid()
    {
        // The real registry with both trained owners.
        var (registry, one, two) = NewNativeRegistry();
        // The writer owns the full sets of both owners.
        var writer = new NativeKnnAddressedCorrectionWriter(registry, new()
        {
            [one.UnitId] = _panel.OwnerOneCorpus,
            [two.UnitId] = _panel.OwnerTwoCorpus
        });
        // The coordinator is assembled on the real registry.
        var journalRoot = NewJournalRoot("credit-parity");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(
            new LogicalUnitRegistryAddressedCorrectionDirectory<string>(registry),
            writer,
            journalRoot);

        // The correction is addressed to the FIRST owner: it answered "review".
        var applied = await coordinator.ApplyAsync(
            Request("run-credit-02", "feedback-credit-02", Owner(one), "review then notify"));
        Assert.True(applied.IsSuccess, applied.ErrorMessage);
        // Native training is performed exactly once.
        Assert.Equal(1, writer.NativeTrainCalls);
        // The writer was passed the actual object of the first owner.
        Assert.Same(_panel.OwnerOneUnit, writer.HandedOverUnit);

        // The first owner answers with the corrected answer.
        var correctedOne = registry.ResolveLatestById<string, string>(one.UnitId);
        Assert.True(correctedOne.IsSuccess, correctedOne.ErrorMessage);
        Assert.Equal("review then notify", await AskAsync(correctedOne.Value!.Unit, one.UnitId));

        // The second owner stayed as before: another's memory did not change.
        var untouchedTwo = registry.ResolveLatestById<string, string>(two.UnitId);
        Assert.True(untouchedTwo.IsSuccess, untouchedTwo.ErrorMessage);
        Assert.Equal("archive", await AskAsync(untouchedTwo.Value!.Unit, two.UnitId));

        // The check deletes its own temporary folder.
        Directory.Delete(journalRoot, recursive: true);
    }

    // CREDIT-MISSING. Requirement 1: an unknown owner and a foreign domain are rejected BEFORE training.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task UnknownOrForeignBindingRefusesBeforeFit()
    {
        // A fake owner directory: only the second owner lives in it.
        var directory = new StubAddressedCorrectionDirectory();
        var twoDescriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(twoDescriptor, new StubAddressedCorrectionUnit("archive"));
        // The fake writer counts trainings and publications.
        var writer = new StubAddressedCorrectionWriter();
        var journalRoot = NewJournalRoot("credit-missing");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The first case: the directory has no owner with such a model identity at all.
        var missingOwner = Owner(Descriptor("unit-credit-owner-missing", "v1", 9));
        var missing = await coordinator.ApplyAsync(
            Request("run-credit-03", "feedback-credit-03", missingOwner, "review then notify"));
        // The refusal must be precisely "unknown chosen owner".
        Assert.False(missing.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.UnknownSelectedOwnerErrorCode,
            missing.ErrorCode);

        // The second case: the owner exists, but the lesson is addressed to a FOREIGN domain.
        var foreignDomainOwner = Owner(twoDescriptor) with { DomainTag = "other-domain", Profile = "other-domain" };
        var foreign = await coordinator.ApplyAsync(Request(
            "run-credit-03",
            "feedback-credit-04",
            foreignDomainOwner,
            "archive then notify"));
        // The refusal must be precisely "foreign owner domain".
        Assert.False(foreign.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.ForeignOwnerDomainErrorCode,
            foreign.ErrorCode);

        // The third case: the domain is right, but the profile of the ranking rules catalogue is foreign.
        var foreignProfileOwner = Owner(twoDescriptor) with { Profile = "other-profile" };
        var foreignProfile = await coordinator.ApplyAsync(Request(
            "run-credit-03",
            "feedback-credit-05",
            foreignProfileOwner,
            "archive then notify"));
        Assert.False(foreignProfile.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.ForeignOwnerProfileErrorCode,
            foreignProfile.ErrorCode);

        // Not a single training and not a single publication: all three refusals happened BEFORE training.
        Assert.Equal(0, writer.TrainCalls);
        Assert.Equal(0, writer.PublishCalls);
        // No application marks appeared on disk: there is no journal folder at all.
        Assert.False(Directory.Exists(journalRoot));
    }

    // Requirements 1 and 2: a correction whose answer identity names ANOTHER owner is rejected.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task CorrectionWhoseEvidenceNamesAnotherOwnerIsRefused()
    {
        // Both owners live in the directory.
        var directory = new StubAddressedCorrectionDirectory();
        var oneDescriptor = Descriptor(AddressedCorrectionNativePanel.OwnerOneId, "v1", 1);
        var twoDescriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(oneDescriptor, new StubAddressedCorrectionUnit("review"));
        directory.Put(twoDescriptor, new StubAddressedCorrectionUnit("archive"));
        var writer = new StubAddressedCorrectionWriter();
        var journalRoot = NewJournalRoot("credit-evidence");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The lesson is addressed to the second owner, while the answer identity names the FIRST.
        var crossed = await coordinator.ApplyAsync(Request(
            "run-credit-04",
            "feedback-credit-06",
            Owner(twoDescriptor),
            "archive then notify",
            EvidenceOf("run-credit-04", Owner(oneDescriptor))));
        // The refusal must be precisely "foreign answer identity".
        Assert.False(crossed.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.ForeignResponseEvidenceErrorCode,
            crossed.ErrorCode);

        // An answer of ANOTHER run is not corrected by this feedback either.
        var otherRun = await coordinator.ApplyAsync(Request(
            "run-credit-04",
            "feedback-credit-07",
            Owner(twoDescriptor),
            "archive then notify",
            EvidenceOf("run-credit-99", Owner(twoDescriptor))));
        Assert.False(otherRun.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.AnswerFromAnotherRunErrorCode,
            otherRun.ErrorCode);

        // There was no training: both refusals happened BEFORE it.
        Assert.Equal(0, writer.TrainCalls);
        Assert.False(Directory.Exists(journalRoot));
    }

    // CREDIT-BINDING. Requirement 1: the owner's version is a part of the binding, a stale one is rejected BEFORE fit.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task StaleSelectedVersionRefusesBeforeFit()
    {
        // In the directory the owner already lives with its SECOND version.
        var directory = new StubAddressedCorrectionDirectory();
        var liveDescriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v2", 5);
        directory.Put(liveDescriptor, new StubAddressedCorrectionUnit("archive then notify"));
        var writer = new StubAddressedCorrectionWriter();
        var journalRoot = NewJournalRoot("credit-binding");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The lesson came with the FIRST version: it referred to a state that has already been replaced.
        var staleOwner = Owner(Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2));
        var stale = await coordinator.ApplyAsync(
            Request("run-credit-05", "feedback-credit-08", staleOwner, "archive then escalate"));
        // The refusal must be precisely "stale chosen version".
        Assert.False(stale.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.StaleSelectedVersionErrorCode,
            stale.ErrorCode);
        // There was no training: the refusal happened BEFORE it.
        Assert.Equal(0, writer.TrainCalls);
        Assert.False(Directory.Exists(journalRoot));
    }

    // CREDIT-IDEMPOTENT. Requirement 4: the same lesson repeated is not applied a second time.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task CompletedDeliveryDoesNotTrainAgain()
    {
        // The second owner lives in the directory with its first version.
        var directory = new StubAddressedCorrectionDirectory();
        var descriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(descriptor, new StubAddressedCorrectionUnit("archive"));
        var writer = new StubAddressedCorrectionWriter();
        var journalRoot = NewJournalRoot("credit-idempotent");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The actual input of the shown output. The same text with another input is already another material.
        var shownContext = new[] { "shown-credit-input" };
        // The first delivery passes and pays for one training.
        var first = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then notify",
                inputPredicateIds: shownContext));
        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        // The first receipt is created now, not re-read.
        Assert.False(first.Value!.ReusedCompletedDelivery);
        // The fake boundary received the context of the registered output, as its own copy.
        Assert.Equal(shownContext, writer.HandedOverInputPredicateIds);
        Assert.NotSame(shownContext, writer.HandedOverInputPredicateIds);
        Assert.Equal(shownContext, writer.HandedOverMaterial!.InputPredicateIds);

        // Successful replay remains valid after the live version has advanced.
        var liveAfterPublication = Descriptor(descriptor.UnitId, "v2", 3);
        directory.Put(liveAfterPublication, new StubAddressedCorrectionUnit("archive then notify"));

        // THE SAME feedback repeated, with the same context, does not train a second time and returns the FORMER receipt.
        var second = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then notify",
                inputPredicateIds: shownContext));
        Assert.True(second.IsSuccess, second.ErrorMessage);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        // This receipt is read from disk.
        Assert.True(second.Value!.ReusedCompletedDelivery);
        // And this is exactly the same receipt by all the significant fields.
        Assert.Equal(first.Value.DeliveryKey, second.Value.DeliveryKey);
        Assert.Equal(first.Value.PublishedVersion, second.Value.PublishedVersion);
        Assert.Equal(first.Value.PublishedRegistrationOrder, second.Value.PublishedRegistrationOrder);

        // The exact repeat is accepted PRECISELY by the unchanging material: the binding is there in the receipt, and it is the
        // same. Without this assertion the former success would be returned by the composite key alone.
        Assert.NotNull(first.Value.MaterialBinding);
        Assert.Equal(first.Value.MaterialBinding, second.Value.MaterialBinding);

        // A changed answer under the same feedback conflicts without changing the accepted receipt.
        var receiptPath = AddressedCorrectionDeliveryJournal.ResolvePath(journalRoot, first.Value.DeliveryKey);
        var savedReceipt = File.ReadAllBytes(receiptPath);
        var changed = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then escalate",
                inputPredicateIds: shownContext));
        Assert.False(changed.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.ReplayMaterialConflictErrorCode, changed.ErrorCode);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        Assert.Equal(savedReceipt, File.ReadAllBytes(receiptPath));
        Assert.Equal(first.Value, second.Value with { ReusedCompletedDelivery = false });

        // The same text and the same confirmation but another input context: a refusal BEFORE training.
        var differentContext = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then notify",
                inputPredicateIds: ["other-credit-input"]));
        Assert.False(differentContext.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.ReplayMaterialConflictErrorCode, differentContext.ErrorCode);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        Assert.Equal(savedReceipt, File.ReadAllBytes(receiptPath));

        // An explicitly empty context is not the same material as the non-empty input of the shown output.
        var knownEmpty = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then notify",
                inputPredicateIds: []));
        Assert.False(knownEmpty.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.ReplayMaterialConflictErrorCode, knownEmpty.ErrorCode);
        Assert.Equal(1, writer.TrainCalls);

        // A context that was not passed does not equal an explicitly empty one and does not prove an exact repeat.
        var omittedContext = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then notify",
                omitInputContext: true));
        Assert.False(omittedContext.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.AnsweredMaterialContextUnknownErrorCode,
            omittedContext.ErrorCode);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(savedReceipt, File.ReadAllBytes(receiptPath));

        // ANOTHER feedback of the user is not considered a duplicate: it trains anew.
        var otherFeedback = await coordinator.ApplyAsync(Request(
            "run-credit-06",
            "feedback-credit-10",
            Owner(liveAfterPublication),
            "archive then escalate"));
        Assert.True(otherFeedback.IsSuccess, otherFeedback.ErrorMessage);
        Assert.Equal(2, writer.TrainCalls);
        Assert.Equal(2, writer.PublishCalls);
        Assert.False(otherFeedback.Value!.ReusedCompletedDelivery);

        // The former v2 mark describes only its own fields. The context from the new request is not added to it.
        var v2Text = File.ReadAllText(receiptPath).Replace(
            "format\t" + AddressedCorrectionDeliveryJournal.FormatVersion + "\n",
            "format\t" + AddressedCorrectionDeliveryJournal.ContextFreeDeliveryFormatVersion + "\n",
            StringComparison.Ordinal);
        File.WriteAllText(receiptPath, v2Text);
        var loadedOldDelivery = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, first.Value.DeliveryKey);
        Assert.True(loadedOldDelivery.IsSuccess, loadedOldDelivery.ErrorMessage);
        Assert.True(loadedOldDelivery.Value!.Found);
        Assert.False(loadedOldDelivery.Value.Receipt!.MaterialBindingIncludesInputContext);
        Assert.NotNull(loadedOldDelivery.Value.Receipt.MaterialBinding);
        var oldDeliveryReplay = await coordinator.ApplyAsync(
            Request(
                "run-credit-06",
                "feedback-credit-09",
                Owner(descriptor),
                "archive then notify",
                inputPredicateIds: shownContext));
        Assert.False(oldDeliveryReplay.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.ReplayMaterialContextUnknownErrorCode,
            oldDeliveryReplay.ErrorCode);
        Assert.Contains("прежнее применение сохранено", oldDeliveryReplay.ErrorMessage, StringComparison.Ordinal);
        Assert.Equal(2, writer.TrainCalls);
        Assert.Equal(2, writer.PublishCalls);
        var stillApplied = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, first.Value.DeliveryKey);
        Assert.True(stillApplied.Value!.Found);
        Assert.False(AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(journalRoot, first.Value.DeliveryKey).Value!.Found);

        // The former v1 attempt record does not prove identity either and does not open a second Train.
        // This is still "training performed, application not confirmed", not an applied lesson.
        var oldAttemptRequest = Request(
            "run-credit-06",
            "feedback-credit-old-attempt",
            Owner(descriptor),
            "archive then notify",
            inputPredicateIds: shownContext);
        var oldAttemptKey = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(
            oldAttemptRequest.RunId,
            oldAttemptRequest.FeedbackId,
            oldAttemptRequest.Owner);
        var markedAttempt = AddressedCorrectionDeliveryJournal.MarkTrainedAttempt(
            journalRoot,
            new AddressedCorrectionTrainedAttempt(
                oldAttemptKey,
                oldAttemptRequest.RunId,
                oldAttemptRequest.FeedbackId,
                oldAttemptRequest.CorrectedExampleId,
                first.Value.MaterialBinding,
                AddressedCorrectionDeliveryJournal.TrainingCompletedStage,
                AddressedCorrectionDeliveryJournal.UnitRegistrationUnknownStage,
                AddressedCorrectionDeliveryJournal.OwnerLessonsUnknownStage,
                AddressedCorrectionDeliveryJournal.PublicationRefusedOutcome,
                "STUB_PUBLICATION_REFUSED")
            {
                MaterialBindingIncludesInputContext = true
            });
        Assert.True(markedAttempt.IsSuccess, markedAttempt.ErrorMessage);
        var attemptPath = AddressedCorrectionDeliveryJournal.ResolveAttemptPath(journalRoot, oldAttemptKey);
        var attemptV1 = File.ReadAllText(attemptPath).Replace(
            "format\t" + AddressedCorrectionDeliveryJournal.AttemptFormatVersion + "\n",
            "format\t" + AddressedCorrectionDeliveryJournal.ContextFreeAttemptFormatVersion + "\n",
            StringComparison.Ordinal);
        File.WriteAllText(attemptPath, attemptV1);
        var loadedOldAttempt = AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(journalRoot, oldAttemptKey);
        Assert.True(loadedOldAttempt.IsSuccess, loadedOldAttempt.ErrorMessage);
        Assert.True(loadedOldAttempt.Value!.Found);
        Assert.False(loadedOldAttempt.Value.Attempt!.MaterialBindingIncludesInputContext);
        Assert.Equal("train-completed", loadedOldAttempt.Value.Attempt.TrainingStage);
        Assert.Equal("publication-refused", loadedOldAttempt.Value.Attempt.PublicationOutcome);
        Assert.False(AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, oldAttemptKey).Value!.Found);
        var oldAttemptReplay = await coordinator.ApplyAsync(oldAttemptRequest);
        Assert.False(oldAttemptReplay.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.ReplayMaterialContextUnknownErrorCode,
            oldAttemptReplay.ErrorCode);
        Assert.Contains("обучение этого материала уже выполнено", oldAttemptReplay.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("publication-refused", oldAttemptReplay.ErrorMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("прежнее применение сохранено", oldAttemptReplay.ErrorMessage, StringComparison.Ordinal);
        Assert.Equal(2, writer.TrainCalls);
        Assert.Equal(2, writer.PublishCalls);
        Assert.False(AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, oldAttemptKey).Value!.Found);

        // Temporary runs clean up; explicit evidence runs retain their receipts.
        FinishJournal(journalRoot);
    }

    // CREDIT-AFTER-SUCCESS. Requirement 4, the word "AFTER": with a FAILED application no deduplication
    // mark appears, and the lesson stays applicable.
    //
    // This is the trap of the original experimental prototype: it filled the set of deliveries already at the decision, BEFORE
    // training, and so lost the lesson silently. A pure check: 0 native trainings.
    [Fact]
    public async Task FailedApplicationLeavesLessonApplicableWithoutDedupMark()
    {
        // The second owner lives in the directory with its first version.
        var directory = new StubAddressedCorrectionDirectory();
        var descriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(descriptor, new StubAddressedCorrectionUnit("archive"));
        // The writer is ordered to fail the PUBLICATION after an already paid training.
        var writer = new StubAddressedCorrectionWriter { FailPublication = true };
        var journalRoot = NewJournalRoot("credit-after-success");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);
        // The request of the "publication refusal" path: training is paid for by it, but the application does not complete.
        var publicationRequest = Request("run-credit-07", "feedback-credit-11", Owner(descriptor), "archive then notify");
        // The request of the "training refusal" path goes under ITS OWN user feedback.
        //
        // Why its own and not the same one. After a publication refusal a record of the observed outcome
        // "training performed, application not completed" stays under the former key, and a repeat of the same
        // material deliberately no longer reaches the training boundary. Checking "a training refusal
        // leaves the lesson applicable" on an already trained key would mean checking another rule.
        var trainingRequest = Request("run-credit-07", "feedback-credit-15", Owner(descriptor), "archive then escalate");

        // The first case: the publication failed AFTER training.
        var failedPublication = await coordinator.ApplyAsync(publicationRequest);
        // The delivery did not take place, and the reason is the publication refusal. The first call still returns
        // the code of the publication boundary itself, not an internal code of the journal.
        Assert.False(failedPublication.IsSuccess);
        Assert.Equal("STUB_PUBLICATION_REFUSED", failedPublication.ErrorCode);
        // Training was paid for once, there was one publication and it refused.
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        // The key of this delivery is computed by the same product rule as in the coordinator.
        var keyAfterFailure = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(
            publicationRequest.RunId, publicationRequest.FeedbackId, publicationRequest.Owner);
        // THE KEY assertion of this check: there is NO APPLICATION MARK.
        //
        // Formerly "no journal folder appeared at all" stood here. That assertion described
        // the implementation, not the contract: now the record of the observed outcome of a completed
        // training legitimately lies in the same folder. The contract is exactly what is checked below: a failed
        // publication is NOT marked as applied. The new assertion did not become weaker, because
        // it catches a false application mark directly, not through the absence of a folder.
        var lookupAfterFailure = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, keyAfterFailure);
        Assert.True(lookupAfterFailure.IsSuccess, lookupAfterFailure.ErrorMessage);
        Assert.False(lookupAfterFailure.Value!.Found);
        // And there is no application mark on disk as a separate file either.
        Assert.False(File.Exists(AddressedCorrectionDeliveryJournal.ResolvePath(journalRoot, keyAfterFailure)));
        // While the observed outcome of the completed training is there, and it names the paid training.
        var attemptAfterFailure = AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(journalRoot, keyAfterFailure);
        Assert.True(attemptAfterFailure.IsSuccess, attemptAfterFailure.ErrorMessage);
        Assert.True(attemptAfterFailure.Value!.Found);
        Assert.Equal("train-completed", attemptAfterFailure.Value.Attempt!.TrainingStage);
        Assert.Equal("publication-refused", attemptAfterFailure.Value.Attempt.PublicationOutcome);
        // The outcome of the unit registration and the outcome of fixing the owner's lessons are recorded as UNKNOWN:
        // the coordinator does not see them, and what happened is not called a full rollback.
        Assert.Equal("unit-registration-unknown", attemptAfterFailure.Value.Attempt.UnitRegistrationStage);
        Assert.Equal("owner-lessons-unknown", attemptAfterFailure.Value.Attempt.OwnerLessonsStage);

        // Replay the exact failed publication using a new coordinator over the saved attempt.
        var retry = await new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot)
            .ApplyAsync(publicationRequest);
        Assert.False(retry.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.TrainedNotAppliedAfterPublicationFailureErrorCode, retry.ErrorCode);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        Assert.False(AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, keyAfterFailure).Value!.Found);

        // The second case: training failed. There is neither an application mark nor an outcome record.
        writer.FailPublication = false;
        writer.FailTraining = true;
        var failedTraining = await coordinator.ApplyAsync(trainingRequest);
        Assert.False(failedTraining.IsSuccess);
        Assert.Equal("STUB_TRAINING_REFUSED", failedTraining.ErrorCode);
        // There was no publication at all in the second case: training did not reach it.
        Assert.Equal(2, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        // The key of the second feedback is its own.
        var trainingKey = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(
            trainingRequest.RunId, trainingRequest.FeedbackId, trainingRequest.Owner);
        // There is no application mark.
        var lookupAfterTrainingFailure = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, trainingKey);
        Assert.True(lookupAfterTrainingFailure.IsSuccess, lookupAfterTrainingFailure.ErrorMessage);
        Assert.False(lookupAfterTrainingFailure.Value!.Found);
        // And there is no outcome record either: training did not take place, writing "training performed" would be
        // a lie, and there was no paid training here that has to be protected from a repeat.
        var attemptAfterTrainingFailure = AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(journalRoot, trainingKey);
        Assert.True(attemptAfterTrainingFailure.IsSuccess, attemptAfterTrainingFailure.ErrorMessage);
        Assert.False(attemptAfterTrainingFailure.Value!.Found);

        // The third case: after a TRAINING REFUSAL the lesson STAYED APPLICABLE. The same delivery passes
        // after the refusals are removed.
        writer.FailTraining = false;
        var recovered = await coordinator.ApplyAsync(trainingRequest);
        // The same delivery took place: the training failure did not eat the lesson.
        Assert.True(recovered.IsSuccess, recovered.ErrorMessage);
        Assert.False(recovered.Value!.ReusedCompletedDelivery);
        // The third training and the second publication are the application that took place.
        Assert.Equal(3, writer.TrainCalls);
        Assert.Equal(2, writer.PublishCalls);
        // And only NOW did the application mark appear on disk.
        Assert.True(File.Exists(AddressedCorrectionDeliveryJournal.ResolvePath(
            journalRoot, recovered.Value.DeliveryKey)));

        // Temporary runs clean up; explicit evidence runs retain their receipts.
        FinishJournal(journalRoot);
    }

    // CREDIT-RESTORE. Requirement 3: after the mark is raised FROM DISK the addressed delivery goes on
    // working, and the binding of the domain, the model and the version is kept.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task FreshLoadKeepsOwnerAndDeliveryIdentity()
    {
        // There is one journal folder for the whole check: it is exactly what survives the "restart".
        var journalRoot = NewJournalRoot("credit-restore");
        var descriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        // One and the same request is applied before and after the "restart".
        var request = Request("run-credit-08", "feedback-credit-12", Owner(descriptor), "archive then notify");

        // The first life of the process: its own owner directory, its own writer, its own coordinator.
        var firstDirectory = new StubAddressedCorrectionDirectory();
        firstDirectory.Put(descriptor, new StubAddressedCorrectionUnit("archive"));
        var firstWriter = new StubAddressedCorrectionWriter();
        var firstCoordinator = new KnnAddressedCorrectionCoordinator<string>(
            firstDirectory, firstWriter, journalRoot);
        var applied = await firstCoordinator.ApplyAsync(request);
        Assert.True(applied.IsSuccess, applied.ErrorMessage);
        Assert.Equal(1, firstWriter.TrainCalls);

        // The application mark lies precisely on disk and is read back with the same values.
        var markPath = AddressedCorrectionDeliveryJournal.ResolvePath(journalRoot, applied.Value!.DeliveryKey);
        Assert.True(File.Exists(markPath));
        var readBack = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, applied.Value.DeliveryKey);
        Assert.True(readBack.IsSuccess, readBack.ErrorMessage);
        Assert.True(readBack.Value!.Found);
        // The binding of the domain, the model and the version is saved in the mark itself.
        Assert.Equal(AddressedCorrectionNativePanel.Domain, readBack.Value.Receipt!.DomainTag);
        Assert.Equal(AddressedCorrectionNativePanel.Domain, readBack.Value.Receipt.Profile);
        Assert.Equal(AddressedCorrectionNativePanel.OwnerTwoId, readBack.Value.Receipt.UnitId);
        Assert.Equal(AddressedCorrectionNativePanel.Role, readBack.Value.Receipt.UnitRole);
        Assert.Equal("v1", readBack.Value.Receipt.SelectedVersion);
        Assert.Equal("v2", readBack.Value.Receipt.PublishedVersion);

        // The second life of the process: a COMPLETELY new owner directory, writer and coordinator over the same folder.
        var freshDirectory = new StubAddressedCorrectionDirectory();
        freshDirectory.Put(descriptor, new StubAddressedCorrectionUnit("archive"));
        var freshWriter = new StubAddressedCorrectionWriter();
        var freshCoordinator = new KnnAddressedCorrectionCoordinator<string>(
            freshDirectory, freshWriter, journalRoot);

        // The same lesson, after the mark is raised from disk, is not applied a second time.
        var afterRestore = await freshCoordinator.ApplyAsync(request);
        Assert.True(afterRestore.IsSuccess, afterRestore.ErrorMessage);
        // The new writer has ZERO trainings: the mark came from disk, not from the memory of the previous coordinator.
        Assert.Equal(0, freshWriter.TrainCalls);
        Assert.Equal(0, freshWriter.PublishCalls);
        Assert.True(afterRestore.Value!.ReusedCompletedDelivery);
        // The former receipt is restored in full, together with the binding.
        Assert.Equal(applied.Value.DeliveryKey, afterRestore.Value.DeliveryKey);
        Assert.Equal(applied.Value.UnitId, afterRestore.Value.UnitId);
        Assert.Equal(applied.Value.SelectedVersion, afterRestore.Value.SelectedVersion);
        Assert.Equal(applied.Value.PublishedVersion, afterRestore.Value.PublishedVersion);

        // The proof that the sign lives ON DISK and not in the memory of the process: after the mark
        // file is deleted the same lesson becomes applicable again, and the new coordinator applies it.
        File.Delete(markPath);
        var afterMarkRemoved = await freshCoordinator.ApplyAsync(request);
        Assert.True(afterMarkRemoved.IsSuccess, afterMarkRemoved.ErrorMessage);
        Assert.Equal(1, freshWriter.TrainCalls);
        Assert.False(afterMarkRemoved.Value!.ReusedCompletedDelivery);

        // The check deletes its own temporary folder.
        Directory.Delete(journalRoot, recursive: true);
    }

    // Requirement 2: the publication of ANOTHER owner is rejected even if training passed.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task PublicationOfAnotherOwnerIsRefused()
    {
        // Both owners live in the directory.
        var directory = new StubAddressedCorrectionDirectory();
        var oneDescriptor = Descriptor(AddressedCorrectionNativePanel.OwnerOneId, "v1", 1);
        var twoDescriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(oneDescriptor, new StubAddressedCorrectionUnit("review"));
        directory.Put(twoDescriptor, new StubAddressedCorrectionUnit("archive"));
        // The writer is ordered to declare the FIRST owner published instead of the second.
        var writer = new StubAddressedCorrectionWriter
        {
            PublishAs = Owner(oneDescriptor) with { Version = "v2", RegistrationOrder = 3 }
        };
        var journalRoot = NewJournalRoot("credit-published-other");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The lesson is addressed to the second owner, while the publication names the first.
        var request = Request("run-credit-09", "feedback-credit-13", Owner(twoDescriptor), "archive then notify");
        var applied = await coordinator.ApplyAsync(request);
        // The refusal must be precisely "another owner is published".
        Assert.False(applied.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.PublishedOtherOwnerErrorCode,
            applied.ErrorCode);
        // Incomplete application has an attempt record, never an applied receipt.
        var key = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(request.RunId, request.FeedbackId, request.Owner);
        var appliedLookup = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, key);
        Assert.True(appliedLookup.IsSuccess, appliedLookup.ErrorMessage);
        Assert.False(appliedLookup.Value!.Found);
        var attempt = AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(journalRoot, key);
        Assert.True(attempt.IsSuccess, attempt.ErrorMessage);
        Assert.True(attempt.Value!.Found);
        Assert.Equal("train-completed", attempt.Value.Attempt!.TrainingStage);
        Assert.Equal("publication-outcome-unknown", attempt.Value.Attempt.PublicationOutcome);
        Assert.Equal("unit-registration-reported-another-owner", attempt.Value.Attempt.UnitRegistrationStage);
        Assert.Equal("owner-lessons-unknown", attempt.Value.Attempt.OwnerLessonsStage);
        Assert.Null(attempt.Value.Attempt.PublicationErrorCode);
        var retry = await coordinator.ApplyAsync(request);
        Assert.False(retry.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.TrainedNotAppliedUnknownPublicationErrorCode, retry.ErrorCode);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(1, writer.PublishCalls);
        Assert.False(AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, key).Value!.Found);
        FinishJournal(journalRoot);
    }

    // A temporary second lookup failure must preserve completed training before returning.
    [Fact]
    public async Task TransientOwnerRecheckFailureDoesNotTrainAgain()
    {
        var directory = new StubAddressedCorrectionDirectory { RefuseOnResolveCall = 2 };
        var descriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(descriptor, new StubAddressedCorrectionUnit("archive"));
        var writer = new StubAddressedCorrectionWriter();
        var journalRoot = NewJournalRoot("credit-transient-recheck");
        var request = Request("run-credit-transient", "feedback-credit-transient", Owner(descriptor), "archive then notify");
        var first = await new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot).ApplyAsync(request);
        Assert.False(first.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.OwnerMovedBeforePublicationErrorCode, first.ErrorCode);
        Assert.Contains("Owner lookup temporarily unavailable.", first.ErrorMessage);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(0, writer.PublishCalls);

        // The same owner is available again; a fresh coordinator must read the durable outcome.
        var retry = await new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot).ApplyAsync(request);
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(0, writer.PublishCalls);
        Assert.False(retry.IsSuccess);
        Assert.Equal("ADDRESSED_CORRECTION_TRAINED_NOT_APPLIED_PUBLICATION_NOT_STARTED", retry.ErrorCode);
        var key = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(request.RunId, request.FeedbackId, request.Owner);
        var attempt = AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(journalRoot, key);
        Assert.True(attempt.IsSuccess, attempt.ErrorMessage);
        Assert.True(attempt.Value!.Found);
        Assert.Equal("train-completed", attempt.Value.Attempt!.TrainingStage);
        Assert.Equal("publication-not-started", attempt.Value.Attempt.PublicationOutcome);
        Assert.Equal("unit-registration-not-started", attempt.Value.Attempt.UnitRegistrationStage);
        Assert.Equal("owner-lessons-not-started", attempt.Value.Attempt.OwnerLessonsStage);
        Assert.NotNull(attempt.Value.Attempt.MaterialBinding);
        Assert.Null(attempt.Value.Attempt.PublicationErrorCode);
        var applied = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, key);
        Assert.True(applied.IsSuccess, applied.ErrorMessage);
        Assert.False(applied.Value!.Found);
        FinishJournal(journalRoot);
    }

    // This literal follows the v1 serializer in c012121, without a materialBinding line.
    [Fact]
    public async Task LegacyReceiptWithoutMaterialBindingRefusesReplay()
    {
        const string legacyReceipt =
            "format\tknn-addressed-correction-delivery-v1\n" +
            "deliveryKey\t8963e7d2ef4eb47a333d442a04ccdcfab45819df26982ba8108e8b5e2be31e41\n" +
            "runId\trun-credit-legacy\n" +
            "feedbackId\tfeedback-credit-legacy\n" +
            "domainTag\tcredit-domain\n" +
            "profile\tcredit-domain\n" +
            "unitId\tunit-credit-owner-two\n" +
            "unitRole\tcredit-writer\n" +
            "selectedVersion\tv1\n" +
            "selectedRegistrationOrder\t2\n" +
            "publishedVersion\tv2\n" +
            "publishedRegistrationOrder\t3\n" +
            "correctedExampleId\trow-approve-report\n" +
            "fieldsDigest\te973fc8f6cd32288afbbbbda3d4587166adbd546cf1f77e6ff533b37b82bde0e\n";
        var journalRoot = NewJournalRoot("credit-legacy");
        var descriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        var request = Request("run-credit-legacy", "feedback-credit-legacy", Owner(descriptor), "archive then notify");
        var key = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(request.RunId, request.FeedbackId, request.Owner);
        Assert.Equal("8963e7d2ef4eb47a333d442a04ccdcfab45819df26982ba8108e8b5e2be31e41", key);
        Directory.CreateDirectory(journalRoot);
        var path = AddressedCorrectionDeliveryJournal.ResolvePath(journalRoot, key);
        File.WriteAllText(path, legacyReceipt);
        var bytesBefore = File.ReadAllBytes(path);
        var restored = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, key);
        Assert.True(restored.IsSuccess, restored.ErrorMessage);
        Assert.True(restored.Value!.Found);
        Assert.Null(restored.Value.Receipt!.MaterialBinding);
        Assert.Equal("v2", restored.Value.Receipt.PublishedVersion);
        Assert.Equal(3, restored.Value.Receipt.PublishedRegistrationOrder);
        var directory = new StubAddressedCorrectionDirectory();
        directory.Put(Descriptor(descriptor.UnitId, "v2", 3), new StubAddressedCorrectionUnit("archive then notify"));
        var writer = new StubAddressedCorrectionWriter();
        var retry = await new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot).ApplyAsync(request);
        Assert.False(retry.IsSuccess);
        Assert.Equal(KnnAddressedCorrectionCoordinator<string>.ReplayMaterialBindingMissingErrorCode, retry.ErrorCode);
        Assert.Equal(0, writer.TrainCalls);
        Assert.Equal(0, writer.PublishCalls);
        Assert.Equal(bytesBefore, File.ReadAllBytes(path));
        var after = AddressedCorrectionDeliveryJournal.TryLoadApplied(journalRoot, key);
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.True(after.Value!.Found);
        Assert.Null(after.Value.Receipt!.MaterialBinding);
        FinishJournal(journalRoot);
    }

    // Requirements 1 and 4: another writer replaced the owner between training and publication.
    // The publication is cancelled, there is no repeated training, there is no application mark.
    // A pure check: 0 native trainings.
    [Fact]
    public async Task OwnerMovedBetweenTrainingAndPublicationRefusesPublication()
    {
        // The second owner lives in the directory with its first version.
        var directory = new StubAddressedCorrectionDirectory();
        var descriptor = Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2);
        directory.Put(descriptor, new StubAddressedCorrectionUnit("archive"));
        // Before the coordinator's SECOND access to the directory another writer substitutes the owner.
        directory.BeforeResolve = call =>
        {
            // The second access is the re-check before publication.
            if (call == 2)
                directory.Put(
                    Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v9", 77),
                    new StubAddressedCorrectionUnit("archive by another writer"));
        };
        var writer = new StubAddressedCorrectionWriter();
        var journalRoot = NewJournalRoot("credit-owner-moved");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The delivery starts from the live version, but by the publication the owner has already changed.
        var applied = await coordinator.ApplyAsync(
            Request("run-credit-10", "feedback-credit-14", Owner(descriptor), "archive then notify"));
        // The refusal must be precisely "the owner was replaced before publication".
        Assert.False(applied.IsSuccess);
        Assert.Equal(
            KnnAddressedCorrectionCoordinator<string>.OwnerMovedBeforePublicationErrorCode,
            applied.ErrorCode);
        // Training was paid for once, there is no repeated training, there is no publication at all.
        Assert.Equal(1, writer.TrainCalls);
        Assert.Equal(0, writer.PublishCalls);
        // There is no application mark: the lesson stays applicable.
        Assert.False(Directory.Exists(journalRoot));
    }

    // CREDIT-KEY. The delivery key is encoded UNAMBIGUOUSLY: the length of a field before its bytes, not a concatenation
    // through a separator. Otherwise two DIFFERENT deliveries would get one key, and the second, not yet
    // applied, would silently be considered applied.
    // A pure check: 0 native trainings.
    [Fact]
    public void DeliveryKeyIsLengthPrefixedNotAmbiguousConcatenation()
    {
        // The owner's identity is one and the same in both deliveries.
        var owner = Owner(Descriptor(AddressedCorrectionNativePanel.OwnerTwoId, "v1", 2));

        // Two DIFFERENT deliveries for which a concatenation through a vertical bar would give one string:
        // "run|part" + "feedback" against "run" + "part|feedback".
        var left = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey("run|part", "feedback", owner);
        var right = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey("run", "part|feedback", owner);
        // The keys must differ: the boundary between fields cannot be shifted by the content of a field.
        Assert.NotEqual(left, right);

        // The same for the boundary between the feedback and the owner's domain.
        var leftDomain = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(
            "run", "feedback|credit", owner with { DomainTag = "domain", Profile = "domain" });
        var rightDomain = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(
            "run", "feedback", owner with { DomainTag = "credit|domain", Profile = "credit|domain" });
        Assert.NotEqual(leftDomain, rightDomain);

        // An absent field does not match an empty one: these are different deliveries.
        var emptyFeedback = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey("run", string.Empty, owner);
        Assert.NotEqual(emptyFeedback, AddressedCorrectionDeliveryJournal.ComposeDeliveryKey("run", "x", owner));

        // One and the same composition of fields must give one and the same key: otherwise deduplication
        // would not work at all.
        Assert.Equal(
            AddressedCorrectionDeliveryJournal.ComposeDeliveryKey("run|part", "feedback", owner),
            left);
    }

    // The ordinary flow records a known empty context, and the ledger gives a separate snapshot of the array.
    //
    // There is no native training, prediction or evaluation here: the unit and the writer are fake.
    // The fake counter TrainCalls becomes 1 only for the one successful confirmation.
    [Fact]
    public async Task OrdinaryFlowRecordsKnownEmptyContextAndLedgerReturnsSeparatePredicateSnapshot()
    {
        // The domain of this check. It does not replace the role: the address of a unit is its identity.
        const string DomainTag = "shown-context-domain";
        // The role and the identity that the ordinary flow itself puts into the unit's request.
        const string UnitId = DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole;
        // A non-empty feature of the shown output. Corrupting the returned arrays must not erase it.
        const string ShownPredicate = "SHOWN_PREDICATE";
        // Another feature of the same confirmation. It must get a refusal, not replace the expectation.
        const string OtherPredicate = "OTHER_PREDICATE";
        // The answer of the fake unit. Native prediction is not called for it.
        const string UnitAnswer = "archive";
        // The corrected answer of the only successful confirmation.
        const string CorrectedAnswer = "archive then notify";
        // The lesson row of this confirmation.
        const string CorrectedRowId = "shown-row";
        // The feedback of the successful confirmation. A repeat with another context uses it too.
        const string ShownFeedbackId = "fb-shown-predicate";

        // The unit is already fake in the preparation: it has no Train of its own.
        var unit = new StubAddressedCorrectionUnit(UnitAnswer);
        // The directory holds the same object that the flow will pass to the ledger.
        var directory = new StubAddressedCorrectionDirectory();
        directory.Put(
            new LogicalUnitDescriptor(
                UnitId,
                UnitId,
                DomainTag,
                "v1",
                LogicalUnitTrustState.Trusted,
                true,
                typeof(string),
                typeof(string),
                1),
            unit);
        // The fake writer remembers the material and does not call native training.
        var writer = new StubAddressedCorrectionWriter();
        // Its own journal, so that the marks of this check do not mix with the neighbouring ones.
        var journalRoot = NewJournalRoot("known-empty-context");
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);
        // The product output ledger. The wrapper only remembers the argument and the return of Record.
        var ledger = new KnnAnsweredDeliveryLedger<string>(directory, coordinator);
        var capture = new FlowRecordCapturingLedger(ledger);
        // The ordinary flow of a trained capability. The recipient is a fake unit, not a trained model.
        var flow = new GeneratedCapabilityFlow(
            "4",
            "4.1",
            "Backend Services",
            ["software-development"],
            ["IMPLEMENT"],
            DomainTag,
            unit,
            topology: null,
            originalPrompt: "approve report",
            deliveryLedger: capture);
        // The run flags are empty: choosing the unit here does not require the trained path of the registry.
        var flags = new LogicalExecutionFlags();

        try
        {
            // A request without the feature key. The flow must record its own known empty array.
            var missing = await ServeAsync(flow, flags, "run-missing-predicate", "flow-missing-predicate",
                new Dictionary<string, object>(StringComparer.Ordinal));
            // The unit and the ledger received one and the same empty snapshot, not null.
            var missingSeen = Assert.IsType<string[]>(unit.SeenPredicateCarrier);
            Assert.True(unit.SawPredicateKey);
            Assert.Empty(missingSeen);
            Assert.Same(missingSeen, capture.ArgumentPassedToRecord);
            var missingDeliveryId = missing.Metrics["answered_delivery_id"];
            var missingFound = ledger.FindDelivery("run-missing-predicate", missingDeliveryId);
            Assert.True(missingFound.IsSuccess, missingFound.ErrorMessage);
            Assert.NotNull(missingFound.Value!.InputPredicateIds);
            Assert.Empty(missingFound.Value.InputPredicateIds);
            // The return of a search is a separate array, not the snapshot that the unit saw.
            Assert.NotSame(missingSeen, missingFound.Value.InputPredicateIds);

            // A request with a permissible null. This is also a known empty array, not an unknown context.
            var nullMetadata = new Dictionary<string, object>(StringComparer.Ordinal);
            nullMetadata["predicate_ids"] = null!;
            var allowedNull = await ServeAsync(flow, flags, "run-null-predicate", "flow-null-predicate", nullMetadata);
            var nullSeen = Assert.IsType<string[]>(unit.SeenPredicateCarrier);
            Assert.True(unit.SawPredicateKey);
            Assert.Empty(nullSeen);
            Assert.Same(nullSeen, capture.ArgumentPassedToRecord);
            var nullFound = ledger.FindDelivery("run-null-predicate", allowedNull.Metrics["answered_delivery_id"]);
            Assert.True(nullFound.IsSuccess, nullFound.ErrorMessage);
            Assert.NotNull(nullFound.Value!.InputPredicateIds);
            Assert.Empty(nullFound.Value.InputPredicateIds);
            Assert.NotSame(nullSeen, nullFound.Value.InputPredicateIds);

            // An unsupported carrier does not become an empty array either in the unit or in the ledger.
            object unsupportedCarrier = 42;
            var unsupportedMetadata = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["predicate_ids"] = unsupportedCarrier
            };
            var unsupported = await ServeAsync(
                flow,
                flags,
                "run-unsupported-predicate",
                "flow-unsupported-predicate",
                unsupportedMetadata);
            Assert.Same(unsupportedCarrier, unit.SeenPredicateCarrier);
            Assert.IsNotType<string[]>(unit.SeenPredicateCarrier);
            var unsupportedFound = ledger.FindDelivery(
                "run-unsupported-predicate",
                unsupported.Metrics["answered_delivery_id"]);
            Assert.True(unsupportedFound.IsSuccess, unsupportedFound.ErrorMessage);
            // There is a record, but the context is unknown: no empty array is substituted here.
            Assert.Null(unsupportedFound.Value!.InputPredicateIds);

            // An old record that did not store the context. Null stays null and does not reach training.
            var historical = ledger.RecordDelivery(
                "run-historical-unknown",
                "delivery-historical-unknown",
                unit,
                UnitId,
                UnitId,
                DomainTag,
                "historical question",
                UnitAnswer,
                "historical shown",
                null);
            Assert.True(historical.IsSuccess, historical.ErrorMessage);
            Assert.Null(historical.Value!.InputPredicateIds);
            var historicalFound = ledger.FindDelivery("run-historical-unknown", "delivery-historical-unknown");
            Assert.True(historicalFound.IsSuccess, historicalFound.ErrorMessage);
            Assert.Null(historicalFound.Value!.InputPredicateIds);
            var historicalApply = await ledger.ApplyConfirmedCorrectionAsync(
                "run-historical-unknown",
                "delivery-historical-unknown",
                "fb-historical-unknown",
                "historical-row",
                CorrectedAnswer);
            Assert.False(historicalApply.IsSuccess);
            Assert.Equal(
                KnnAddressedCorrectionCoordinator<string>.AnsweredMaterialContextUnknownErrorCode,
                historicalApply.ErrorCode);
            // The refusal of an unknown context happened before the fake training.
            Assert.Equal(0, writer.TrainCalls);

            // One materialisation of a non-empty sequence. A second reading of the source would fail.
            var enumerations = 0;
            var shownMetadata = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["predicate_ids"] = OneShot()
            };
            var shown = await ServeAsync(flow, flags, "run-shown-predicate", "flow-shown-predicate", shownMetadata);
            // The source is read once, and this same array went both to the unit and to the ledger.
            Assert.Equal(1, enumerations);
            var shownSeen = Assert.IsType<string[]>(unit.SeenPredicateCarrier);
            Assert.Equal(new[] { ShownPredicate }, shownSeen);
            Assert.Same(shownSeen, capture.ArgumentPassedToRecord);
            var returnedByRecord = capture.ReturnedByRecord;
            Assert.NotNull(returnedByRecord);
            Assert.NotNull(returnedByRecord!.InputPredicateIds);
            Assert.Equal(new[] { ShownPredicate }, returnedByRecord.InputPredicateIds);
            Assert.NotSame(shownSeen, returnedByRecord.InputPredicateIds);
            // Corrupting the array that Record returned. The saved row must not see this.
            returnedByRecord.InputPredicateIds[0] = "MUTATED_RECORD";
            var shownDeliveryId = shown.Metrics["answered_delivery_id"];
            var foundAfterRecordMutation = ledger.FindDelivery("run-shown-predicate", shownDeliveryId);
            Assert.True(foundAfterRecordMutation.IsSuccess, foundAfterRecordMutation.ErrorMessage);
            Assert.Equal(ShownPredicate, Assert.Single(foundAfterRecordMutation.Value!.InputPredicateIds!));
            Assert.NotSame(returnedByRecord.InputPredicateIds, foundAfterRecordMutation.Value.InputPredicateIds);
            // Corrupting the array that Find returned. The next reading shows the former value again.
            foundAfterRecordMutation.Value.InputPredicateIds[0] = "MUTATED_FIND";
            var foundAgain = ledger.FindDelivery("run-shown-predicate", shownDeliveryId);
            Assert.True(foundAgain.IsSuccess, foundAgain.ErrorMessage);
            Assert.Equal(ShownPredicate, Assert.Single(foundAgain.Value!.InputPredicateIds!));
            Assert.NotSame(foundAfterRecordMutation.Value.InputPredicateIds, foundAgain.Value.InputPredicateIds);

            // The confirmation goes by the saved output. The writer receives the former feature, not the corruption.
            var applied = await ledger.ApplyConfirmedCorrectionAsync(
                "run-shown-predicate",
                shownDeliveryId,
                ShownFeedbackId,
                CorrectedRowId,
                CorrectedAnswer);
            Assert.True(applied.IsSuccess, applied.ErrorMessage);
            Assert.Equal(1, writer.TrainCalls);
            Assert.Equal(new[] { ShownPredicate }, writer.HandedOverInputPredicateIds);
            Assert.Equal(new[] { ShownPredicate }, writer.HandedOverMaterial!.InputPredicateIds);
            Assert.NotSame(foundAgain.Value.InputPredicateIds, writer.HandedOverInputPredicateIds);
            // A repeated reading of the source was not needed: the ledger already had the snapshot.
            Assert.Equal(1, enumerations);

            // The same confirmation key with another context still refuses before a new training.
            var stored = ledger.FindDelivery("run-shown-predicate", shownDeliveryId);
            Assert.True(stored.IsSuccess, stored.ErrorMessage);
            var owner = stored.Value!.Owner;
            var mismatched = await coordinator.ApplyAsync(new AddressedCorrection<string>(
                "run-shown-predicate",
                ShownFeedbackId,
                owner,
                new AddressedCorrectionResponseEvidence(
                    stored.Value.RunId,
                    owner.UnitId,
                    owner.DomainTag,
                    owner.Version,
                    owner.RegistrationOrder,
                    owner.TrainedStateIdentity),
                new AddressedCorrectionAnsweredMaterial<string>(
                    stored.Value.DeliveryId,
                    stored.Value.OriginalQuery,
                    stored.Value.UnitAnswer,
                    stored.Value.ShownText,
                    [OtherPredicate]),
                CorrectedRowId,
                CorrectedAnswer));
            Assert.False(mismatched.IsSuccess);
            Assert.Equal(
                KnnAddressedCorrectionCoordinator<string>.ReplayMaterialConflictErrorCode,
                mismatched.ErrorCode);
            // The expectation of the conflict is not replaced. The fake training is not called a second time.
            Assert.Equal(1, writer.TrainCalls);
            Assert.Equal(new[] { ShownPredicate }, writer.HandedOverInputPredicateIds);

            // A separate feedback without a context stays unknown. Null did not become an empty array.
            var stillUnknown = await coordinator.ApplyAsync(new AddressedCorrection<string>(
                "run-shown-predicate",
                "fb-still-unknown",
                owner,
                new AddressedCorrectionResponseEvidence(
                    stored.Value.RunId,
                    owner.UnitId,
                    owner.DomainTag,
                    owner.Version,
                    owner.RegistrationOrder,
                    owner.TrainedStateIdentity),
                new AddressedCorrectionAnsweredMaterial<string>(
                    "delivery-still-unknown",
                    stored.Value.OriginalQuery,
                    stored.Value.UnitAnswer,
                    stored.Value.ShownText,
                    null),
                CorrectedRowId,
                CorrectedAnswer));
            Assert.False(stillUnknown.IsSuccess);
            Assert.Equal(
                KnnAddressedCorrectionCoordinator<string>.AnsweredMaterialContextUnknownErrorCode,
                stillUnknown.ErrorCode);
            Assert.Equal(1, writer.TrainCalls);
            Assert.Equal(ShownPredicate, Assert.Single(foundAgain.Value.InputPredicateIds));

            // A single-use sequence: a second enumeration is an error, so it cannot be hidden.
            IEnumerable<string> OneShot()
            {
                // Each enumeration is counted before the value is given.
                enumerations++;
                // A repeated reading would mean that the flow materialised the source twice.
                if (enumerations > 1)
                    throw new InvalidOperationException("predicate sequence was enumerated twice");
                // The only value of this shown output.
                yield return ShownPredicate;
            }
        }
        finally
        {
            // The check cleans up the folder of its marks after itself.
            FinishJournal(journalRoot);
        }
    }

    // One call of the ordinary flow. The metadata dictionary comes as it is, without features being substituted.
    private static async Task<LogicalFlowResult> ServeAsync(
        GeneratedCapabilityFlow flow,
        LogicalExecutionFlags flags,
        string runId,
        string flowId,
        IReadOnlyDictionary<string, object> metadata)
    {
        // The answer is taken from the flow, not from the coordinator and not from the native model.
        var served = await flow.ExecuteAsync(new LogicalFlowRequest<string>(
            runId,
            flowId,
            "generated-capability-context",
            "approve report",
            flags,
            metadata));
        // A flow refusal here would be a breakage of the preparation, not an observed context.
        Assert.True(served.IsSuccess, served.ErrorMessage);
        // What goes out is a result that carries the output identity.
        return served.Value!;
    }
}
