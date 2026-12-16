// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The transfer of the ANSWER ownership contract into the second nearest-neighbour unit, the one
// that looks for a neighbour by the embeddings of a transformer
// (TransformerEmbeddingKnnLogicalUnit in the project 18.CapabilityTraining).
//
// Why this is needed, in human terms. The experiment of the twentieth row of experiments measured on live
// code: when a nearest-neighbour unit gives out the same answer object
// that lies in its memory, an outside change of this object corrupts
// the trained lesson. The arm without the protection gave nine right answers out of twelve,
// the arm with a copy twelve out of twelve. In the first unit (the ordinary
// nearest-neighbour block in the project 21.AgentInfrastructure) the protection was already in place: there
// is an answer ownership contract there with the variants "a known immutable type",
// "explicitly declared shared access" and "a copy by a function", and a refusal by default
// for mutable types. In the second unit there was no protection at all: the answer
// was stored and given out by the same reference that the caller gave, although
// right next to it, in the same return, two arrays of descriptions were already being copied.
//
// What is checked here. Exactly one contract, to whom the value of the answer belongs:
// (1) the memory does not shift when the caller changes its answer object
//     AFTER the training (the hole on intake);
// (2) the memory does not shift when the recipient changes an answer already given
//     to it (the hole on output);
// (3) the former convenient overload without a contract, on a mutable answer type,
//     REFUSES with a clear named code and does not silently give out a reference;
// (4) the negative control: with explicitly declared shared access the same attack
//     PASSES; this proves that the attack is real and that the checks above do not
//     "turn green by themselves";
// (5) the positive control: the former callers with a string answer
//     go on working without edits, including on the order with a catalogue
//     of ranking rules.
//
// The budget of these checks. One trained vocabulary of word pieces and one tiny
// model for the whole class, one or two lessons per training. Zero supervised trainings,
// zero preference pairs, zero writes to disk.
//
// What this coverage does NOT prove. It does not improve the accuracy of nearest neighbours:
// this is an ownership contract and not the quality of the answers. It does not make an arbitrary
// mutable answer type safe, it only forbids a silent consent to it. It
// says nothing about saving the trained unit to disk: the path of the snapshot
// of trained memory (TeachingRegistryPersistence) was not part of this transfer.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

public sealed class TransformerKnnAnswerOwnershipTests
{
    // The named refusal code of the DEFAULT RESOLVER: the former overload without
    // a contract must refuse on a mutable answer type precisely with it.
    private const string DefaultPolicyRefusalCode = "KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED";

    // The named refusal code on an empty contract. This is another, separate case.
    private const string NullPolicyRefusalCode = "ANSWER_SNAPSHOT_REQUIRED";

    // The area for which the unit is trained and the profile of the rule catalogue.
    private const string Profile = "RU";

    // The identity of the only lesson of the memory.
    private const string LessonId = "S01";

    // The text of the lesson: the embedding is computed from it and the question is built from it.
    private const string LessonText = "Задание: продолжи действие. Префикс: каждый день я";

    // The question repeats the text of the lesson, so the nearest neighbour will be that same lesson.
    private const string Question = "Задание: продолжи действие. Префикс: каждый день он";

    // The original parts of the mutable answer are written as separate strings. The expectation
    // is taken from them and not from the object that the check is going to corrupt:
    // otherwise the attack would change the "expected" value together with the checked one.
    private const string OriginalDestination = "SECURITY";
    private const string OriginalFirstStep = "validate-token";
    private const string OriginalSecondStep = "check-scope";

    // The literally expected fingerprint of the whole saved answer.
    private const string OriginalFingerprint = "SECURITY|validate-token>check-scope";

    // The expected string answer of the positive control.
    private const string OriginalStringOutput = "хожу";

    // One vocabulary of word pieces, trained on the words of this panel, for the whole class:
    // the training of the unit does not change it, it only computes embeddings by it.
    private static readonly Lazy<BpeTokenizer> SharedTokenizer = new(() =>
    {
        // The same corpus and the same vocabulary size of 320 as in the neighbouring checks
        // of this unit, so that the two coverages do not argue about the vocabulary.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(
            "Задание продолжи действие Префикс каждый день вчера завтра прошлой ночью я он хожу ходил пойду спал текст запрос",
            320);
        return tokenizer;
    });

    // One and the same tiny model for the whole class: the training of the unit does not
    // change it, it only computes vectors by it.
    private static readonly Lazy<LlmModel> SharedModel = new(() => new LlmModel(new ModelConfig
    {
        VocabSize = 512,
        ContextLen = 64,
        HiddenDim = 16,
        NumLayers = 1,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 32
    }));

    // ACCEPTANCE 1 (the hole on intake). The caller keeps its answer object and
    // changes it AFTER the training. The memory must answer with the former lesson, because
    // on intake it took ITS OWN copy of the value. Without the change the memory would store
    // a foreign reference, and the answer would move along with it, without learning anything.
    [Fact]
    public async Task StoredAnswer_DoesNotFollowCallerMutationAfterTraining()
    {
        // The answer object that stays in the caller's hands.
        var callerAnswer = new RouteAnswer(OriginalDestination, [OriginalFirstStep, OriginalSecondStep]);

        // Training one lesson with the typed contract "a copy by a function".
        var unit = TrainRouteUnit(
            "knn-transformer-answer-ownership-storage",
            callerAnswer,
            KnnAnswerSnapshot.FromCopy<RouteAnswer>(static answer => answer.Copy()));

        // Access 1 of 2: the answer before any attack.
        Assert.Equal(OriginalFingerprint, (await AnswerRouteAsync(unit)).Fingerprint);

        // The attack: the caller changes both the top object and the nested list of steps.
        callerAnswer.Destination = "ATTACKED-BY-CALLER";
        callerAnswer.Steps.Add("drop-all-checks");

        // Access 2 of 2: the memory must not have shifted together with the foreign object.
        // There is no retraining between the accesses.
        Assert.Equal(OriginalFingerprint, (await AnswerRouteAsync(unit)).Fingerprint);

        // What turned out corrupted is precisely the caller's object: this proves
        // that the attack really changed the object and did not write past it.
        Assert.Equal("ATTACKED-BY-CALLER|validate-token>check-scope>drop-all-checks", callerAnswer.Fingerprint);
    }

    // ACCEPTANCE 2 (the hole on output). The recipient changes an answer already given to it.
    // The memory must answer with the former lesson, because a copy goes out.
    // This check catches the case when the copy is made only on intake while the memory
    // itself is still given out.
    [Fact]
    public async Task IssuedAnswer_MutationDoesNotRewriteTrainedMemory()
    {
        // Training one lesson with the same typed contract.
        var unit = TrainRouteUnit(
            "knn-transformer-answer-ownership-read",
            new RouteAnswer(OriginalDestination, [OriginalFirstStep, OriginalSecondStep]),
            KnnAnswerSnapshot.FromCopy<RouteAnswer>(static answer => answer.Copy()));

        // Access 1 of 3: the first answer given out.
        var first = await AnswerRouteAsync(unit);
        Assert.Equal(OriginalFingerprint, first.Fingerprint);

        // The attack: the recipient changes the top object and the nested list of the answer given out.
        first.Destination = "ATTACKED-BY-RESULT";
        first.Steps.Add("skip-authorization");

        // Access 2 of 3: the next answer must be the former lesson.
        var second = await AnswerRouteAsync(unit);
        Assert.Equal(OriginalFingerprint, second.Fingerprint);

        // Each answer carries an object of its own: a common object for two answers
        // would again open the same door that this transfer closes.
        Assert.NotSame(first, second);
        Assert.NotSame(first.Steps, second.Steps);

        // Attack 2: now the second answer given out is corrupted.
        second.Steps.Clear();

        // Access 3 of 3: the memory still answers with the original lesson.
        Assert.Equal(OriginalFingerprint, (await AnswerRouteAsync(unit)).Fingerprint);

        // What turned out corrupted are precisely the copies given out and not the memory.
        Assert.Equal("ATTACKED-BY-RESULT|validate-token>check-scope>skip-authorization", first.Fingerprint);
        Assert.Equal("SECURITY|", second.Fingerprint);
    }

    // ACCEPTANCE 3. The former convenient overload without a contract, on a mutable answer
    // type, must refuse with the named code of the default resolver and not
    // silently consent to shared access to the memory.
    [Fact]
    public void DefaultOverloadWithMutableAnswer_IsRefusedWithANamedCode()
    {
        // Training through the former overload: no contract is passed.
        var trained = TransformerEmbeddingKnnLogicalUnit<RouteAnswer>.Train(
            "knn-transformer-answer-ownership-default",
            "generated-capability",
            Profile,
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<RouteAnswer>(
                LessonId,
                LessonText,
                new RouteAnswer(OriginalDestination, [OriginalFirstStep, OriginalSecondStep]),
                [Profile],
                [Profile])]);

        // The refusal comes in the ordinary envelope, not as an exception.
        Assert.False(trained.IsSuccess);
        Assert.Equal(DefaultPolicyRefusalCode, trained.ErrorCode);
        // No partially assembled unit is given out.
        Assert.Null(trained.Value);
        // The message names the answer type so that the caller is not left at a dead end.
        Assert.Contains(typeof(RouteAnswer).FullName!, trained.ErrorMessage);
    }

    // ACCEPTANCE 4. An empty contract is a separate case with its own code: this is an error
    // of assembling the call and not a property of the answer type.
    [Fact]
    public void ExplicitOverloadWithNullPolicy_IsRefusedWithItsOwnCode()
    {
        var trained = TransformerEmbeddingKnnLogicalUnit<RouteAnswer>.Train(
            "knn-transformer-answer-ownership-null-policy",
            "generated-capability",
            Profile,
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<RouteAnswer>(
                LessonId,
                LessonText,
                new RouteAnswer(OriginalDestination, [OriginalFirstStep, OriginalSecondStep]),
                [Profile],
                [Profile])],
            (IKnnAnswerSnapshot<RouteAnswer>)null!);

        Assert.False(trained.IsSuccess);
        Assert.Equal(NullPolicyRefusalCode, trained.ErrorCode);
        Assert.Null(trained.Value);
    }

    // THE NEGATIVE CONTROL. With explicitly declared shared access ownership is NOT
    // claimed, and the same attack must PASS. This check proves that the attacks
    // in acceptances 1 and 2 are real: if the unit always copied the answer, independently
    // of the contract, the fingerprint would not change here and the check would fail.
    [Fact]
    public async Task DeclaredSharedAccess_IsNotOwnership_SoTheSameAttackGetsThrough()
    {
        // The answer object that stays in the caller's hands.
        var callerAnswer = new RouteAnswer(OriginalDestination, [OriginalFirstStep, OriginalSecondStep]);

        // Shared access is named by the caller explicitly: this is a legitimate door but not
        // an owning one, and the manifest of the trained model calls it by its own name.
        var unit = TrainRouteUnit(
            "knn-transformer-answer-ownership-declared-shared",
            callerAnswer,
            KnnAnswerSnapshot.DeclaredShared<RouteAnswer>());

        // The state of ownership is visible in the manifest and not only in the code.
        Assert.Contains("knn-answer-snapshot:declared-shared", unit.Manifest.IngredientIds);
        Assert.DoesNotContain("knn-answer-snapshot:known-immutable", unit.Manifest.IngredientIds);

        // Before the attack the answer is the former one.
        Assert.Equal(OriginalFingerprint, (await AnswerRouteAsync(unit)).Fingerprint);

        // The very same attack as in acceptance 1.
        callerAnswer.Steps.Add("drop-all-checks");

        // And it passes: shared access is not ownership, and this is honestly visible.
        Assert.Equal(
            "SECURITY|validate-token>check-scope>drop-all-checks",
            (await AnswerRouteAsync(unit)).Fingerprint);
    }

    // THE POSITIVE CONTROL. The former callers with a string answer work
    // without a single edit: a string is in the closed list of types known to be
    // immutable, so the default resolver answers with the identity policy and not with
    // a refusal. Both orders of going through the candidates are checked, the native one and the one with
    // a catalogue of ranking rules.
    [Fact]
    public async Task StringAnswers_KeepWorkingThroughTheOldOverload_OnNativeAndRankedOrders()
    {
        // Training through the former overload, exactly as in the existing callers.
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "knn-transformer-answer-ownership-string",
            "generated-capability",
            Profile,
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<string>(
                LessonId,
                LessonText,
                OriginalStringOutput,
                [Profile],
                [Profile])]);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        var unit = trained.Value!;

        // The memory owns the string answer without a copy, and this is named in the manifest.
        Assert.Contains("knn-answer-snapshot:known-immutable", unit.Manifest.IngredientIds);
        // The former component parts of the manifest are in place: nothing is lost.
        Assert.Contains("05.Embeddings:EmbeddingModel", unit.Manifest.IngredientIds);
        Assert.Contains("E34V2:BM25_KNN_FUSION", unit.Manifest.IngredientIds);

        // The native order answers with the former value and the former descriptions.
        var native = await AnswerStringAsync(unit);
        Assert.Equal(OriginalStringOutput, native.Output);
        Assert.Equal(Profile, Assert.Single(native.PredicateIds));
        Assert.Contains(LessonId, native.EvidenceIds);

        // The same trained module with a connected rule catalogue: the memory is one and
        // the same, there is no retraining, only the order of going through the candidates changes.
        var catalog = KnnCandidatePrincipleCatalog.Create(
            Profile,
            [KnnDomainCandidatePrincipleProfiles.RussianTimeFrame()]);
        Assert.True(catalog.IsSuccess, catalog.ErrorMessage);
        var ranked = unit.WithCandidatePrinciples(catalog.Value!);
        Assert.True(ranked.IsSuccess, ranked.ErrorMessage);

        // The order with the rule catalogue answers from the same unchanged memory.
        Assert.Equal(OriginalStringOutput, (await AnswerStringAsync(ranked.Value!)).Output);
        // The promise of answer ownership did not change together with the order of the candidates.
        Assert.Contains("knn-answer-snapshot:known-immutable", ranked.Value!.Manifest.IngredientIds);
    }

    // Training one lesson with a mutable answer under a given ownership contract.
    private static TransformerEmbeddingKnnLogicalUnit<RouteAnswer> TrainRouteUnit(
        string unitId,
        RouteAnswer answer,
        IKnnAnswerSnapshot<RouteAnswer> answerSnapshot)
    {
        var trained = TransformerEmbeddingKnnLogicalUnit<RouteAnswer>.Train(
            unitId,
            "generated-capability",
            Profile,
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<RouteAnswer>(
                LessonId,
                LessonText,
                answer,
                [Profile],
                [Profile])],
            answerSnapshot);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        return trained.Value!;
    }

    // One ordinary question to the unit with a mutable answer through an ordinary request envelope.
    private static async Task<RouteAnswer> AnswerRouteAsync(TransformerEmbeddingKnnLogicalUnit<RouteAnswer> unit)
    {
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-knn-transformer-answer-ownership",
            "knn-transformer-answer-ownership",
            "generated-capability",
            Profile,
            Question,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        // The very same lesson of the memory, otherwise the comparison of the fingerprints means nothing.
        Assert.Contains(LessonId, answer.Value!.EvidenceIds);
        return answer.Value!.Output;
    }

    // One ordinary question to the unit with a string answer.
    private static async Task<LogicalUnitResult<string>> AnswerStringAsync(TransformerEmbeddingKnnLogicalUnit<string> unit)
    {
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-knn-transformer-answer-ownership-string",
            "knn-transformer-answer-ownership-string",
            "generated-capability",
            Profile,
            Question,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        return answer.Value!;
    }

    // A mutable route answer: the top object can be rewritten, and the nested
    // list of steps too. Exactly such an answer is what broke in the experiment of the twentieth row.
    private sealed class RouteAnswer
    {
        // The route is assembled from a destination and its own steps.
        internal RouteAnswer(string destination, IEnumerable<string> steps)
        {
            // The destination is stored as a mutable property: it is substituted in the attack.
            Destination = destination;
            // The steps are copied on assembly, so that the route itself owns its list.
            Steps = [.. steps];
        }

        // The destination of the route; mutable deliberately.
        internal string Destination { get; set; }

        // The steps of the route; the list is mutable deliberately, this is a nested collection.
        internal List<string> Steps { get; }

        // The fingerprint of the whole answer: by it the check sees both a substitution of the
        // destination and a substitution of the nested list of steps in one comparison.
        internal string Fingerprint => $"{Destination}|{string.Join(">", Steps)}";

        // An independent copy: a new top object AND a new nested list.
        // It is precisely such a copy function that the answer ownership contract requires.
        internal RouteAnswer Copy() => new(Destination, Steps);

        // The text form is needed by the fingerprint of the corpus content: without it the fingerprint
        // would see only the type name, and a substitution of the answer would go unnoticed.
        public override string ToString() => Fingerprint;
    }
}
