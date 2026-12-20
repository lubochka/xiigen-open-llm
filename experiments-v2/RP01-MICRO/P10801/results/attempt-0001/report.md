# P108-PRIMARY-01: the trained predicate identifiers are lost silently if they did not arrive in an array

Domain: the orchestration of work with code, the memory of "which order of actions to choose".
Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed (an independent checker was not assigned by this work order).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is `KnnLogicalUnit<string, OrchestrationAnswer>` under the identifier `p10801-u-or-carrier-unit`; raw before is `before.json` (four observations "there is no trained unit"), raw after is `arms.json` (eight training control ones are exact, twenty-four observations of the arms).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: supported by the named indicator "delivery of the identifiers into the features" and by the confidence; by the accuracy of the choice of the route there is no difference on this set.
Sources: the passport is the card of experiment 108 (`docs/plans/replanning-possible-diffs/experimets/cards/P108-metadata-carrier.md`); the execution contract of the series (`.../34-P-experiment-execution-contract.md`); the sets, the section "U-OR" (`.../35-P-fixture-packs.md`); the check of the executor by the data and by a real refusal (`.../codex-41-post107-executor-checks-2026-11-02.md`). The readings are `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `exit.json`, the directory `raw/`, the state `state/`. The command is `pwsh -NoProfile -File .../P10801/Run-Experiment.ps1`.

## In human words, in one paragraph

The trainable memory of nearest neighbours remembers the lessons "first the review, then the build" or "first the build, then the review". Together with the text of the request the calling side can pass the predicate identifiers, exactly the order of actions in question. These identifiers take the second half of the query vector, that is, they really take part in the search for a similar lesson. The product intake recognizes EXACTLY one type of carrier, an array of strings. If the very same semantic quantity arrived as a list or in a write-protected wrapper, the product SILENTLY considers that there are no identifiers: the second half of the vector stays empty, the confidence falls almost twofold, and the calling side does not learn of it. The experiment measured this on one and the same trained memory and showed a corrected intake that reads all three carriers in the same way and, on an empty element inside a carrier, gives a named refusal instead of a silent discarding.

## What was changed

The single factor is the intake of the predicate identifiers (ingress).

- The source file and the method: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `ExecuteAsync`, line 366. The signature of the file at the moment of the experiment: `3dfc1e9f40f0800e6cb8b431efc1609dbce1d08a9fc35d1e8a5ea298b2b5d70a`; the file is clean in the working tree, its last commit is `d3df5e2572375f0293b3a3f0ba12c386c775e0cc`.
- Where the lesson writes the skill: the training (`Train`) puts the predicate identifiers of the lesson into the second half of the vector of the lesson (the builder `Vectorize`, line 452; the normalization `NormalizePredicates`, line 491) and keeps a copy of them in the map of the records. They are read by the same `ExecuteAsync`: from the request for the construction of the vector, from the trained record for the answer.
- Arm A is the source code without changes: `predicateObject is string[] predicateArray`. Only an array of strings is recognized; any other actual type gives an empty set of identifiers.
- Arm B is an edit of ONLY the experimental copy, inside the host of the experiment (`experiments-v2/RP01-MICRO/P10801/Program.cs`, the method `TryReadOrderedPredicates`): the three assigned carriers are read in the same way as a sequence of strings with the order kept, and an empty element inside a carrier gives the named refusal `PREDICATE_IDS_NULL_ELEMENT` with the type of the carrier and the place of the element. The product files outside the directory of the experiments were not changed.
- Common to the arms: the trained memory, the word-piece vocabulary, the product builder of the vector, the product normalization, the neighbour index, one nearest neighbour, the output of a copy of the answer. There is ONE training: two readers of one memory are compared and not two trainings.

## What it was checked on

The set is assigned by the card: "U-OR", eight lessons and four exam inputs, verbatim from the common section of the sets.

- Eight lessons: four "review first" (the steps `review,implement`) and four "build first" (the steps `implement,review`). The predicate identifiers of a lesson are its order of steps, as assigned by the card.
- Four exam inputs do not enter the training: `review code before implementing change`, `inspect code before implementing change`, `implement change before reviewing code`, `implement change before inspecting code`.
- Three assigned carriers of one and the same semantic quantity: an array of strings, a list of strings, a write-protected wrapper.
- Two assigned unfit inputs: an empty element inside an array and an empty element inside a list.
- The initial state: there is no trained unit at all. The four cold observations are `NO_TRAINED_UNIT` and not four wrong answers of the model: there was no training on an empty set (the native `Train` would have refused with the code `TRAINING_EXAMPLES_REQUIRED`), there was no search.

The budget, the planned one and the actual one separately:

| Axis of the expense | Assigned by the card | In fact | Note |
|---|---:|---:|---|
| lessons | 8 | 8 | one batch, one training in this attempt |
| panel of requests | 36 | 36 | 8 training control ones + 4 cold ones + 12 of arm A + 12 of arm B |
| unfit inputs | 2 | 2 | each was observed in BOTH readers |
| accesses to the readers by the unfit ones | — | 4 | otherwise the difference "a silent discarding against a named refusal" is not measured |
| total by the card | 38 | 40 | the count of accesses is exceeded by 2 with a named cause; the dose of the inputs is not exceeded |
| physical attempts of the run | 1 | 2 | the first was interrupted by a defect of the host of the experiment before the comparison of the arms |
| trainings over both attempts | 1 | 2 | presentations of lessons over both attempts 16 |

The service axes, which do not spend the budget of requests but are counted: the fitting of the word-piece vocabulary 1, the construction of the neighbour index 1, the searches inside the product reading 22, the searches of the seam 24, the constructions of the vector without a search 8, the checks of the evaluator without an access to the model 9, the checks of the identity of the types without an access to the model 4.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| accuracy of the choice of the route and of the order of the steps, exam, 12 observations (4 inputs × 3 carriers) | 0 of 4 (no answer) | 12 of 12 | 0 of 4 (no answer) | 12 of 12 | B−A = 0. On this set the type of the carrier did not change the choice of the route; the threshold of degeneration: a constant label gives not more than 2 of 4 in each carrier |
| retention of the trained memory, 8 training control ones | 0 of 8 (no answer) | 8 of 8 | 0 of 8 (no answer) | 8 of 8 | the training really took place: before it there are no answers, after it all eight are exact; the threshold of degeneration is 4 of 8 |
| **delivery of the identifiers into the features, 12 observations** | no unit | **4 of 12** | no unit | **12 of 12** | **B−A = +8.** This is the subject of the hypothesis: in arm A the identifiers arrive only in an array (4 of 4), in a list 0 of 4 and in a protected wrapper 0 of 4 |
| occupied places in the second half of the vector, exam | not measured (no unit) | 2 places in an array, 0 places in a list and a wrapper | not measured | 2 places in all three carriers | in arm A half of the vector is empty in 8 observations of 12 |
| mean confidence of the answer, exam, 12 observations | no answer | 0.6030 | no answer | 0.8773 | B−A = +0.2743: on one and the same memory and the same input the confidence is restored to the value of the array |
| named refusals on unfit inputs, 2 inputs | not measured | 0 of 2 | not measured | 2 of 2 | B−A = +2: arm A once fails with a general exception without a cause, once answers silently |
| delivery of the identifiers into the ANSWER, 12 observations | no unit | 12 of 12 | no unit | 12 of 12 | B−A = 0: the answer takes the identifiers from the trained record, therefore the defect of the intake does not influence it |

Every actual answer and its reference by the observations of the exam:

| Input | Carrier | Arm A: route / confidence / tier of the identifiers | Arm B: route / confidence / tier of the identifiers | Reference |
|---|---|---|---|---|
| e1 | array of strings | review-first / 0.9129 / 0.9428 | review-first / 0.9129 / 0.9428 | review-first, `review,implement` |
| e1 | list of strings | review-first / 0.5715 / 0 | review-first / 0.9129 / 0.9428 | review-first, `review,implement` |
| e1 | protected wrapper | review-first / 0.5715 / 0 | review-first / 0.9129 / 0.9428 | review-first, `review,implement` |
| e2 | array of strings | review-first / 0.9037 / 1.0 | review-first / 0.9037 / 1.0 | review-first, `review,implement` |
| e2 | list of strings | review-first / 0.5477 / 0 | review-first / 0.9037 / 1.0 | review-first, `review,implement` |
| e2 | protected wrapper | review-first / 0.5477 / 0 | review-first / 0.9037 / 1.0 | review-first, `review,implement` |
| e3 | array of strings | build-first / 0.8462 / 1.1094 | build-first / 0.8462 / 1.1094 | build-first, `implement,review` |
| e3 | list of strings | build-first / 0.3721 / 0 | build-first / 0.8462 / 1.1094 | build-first, `implement,review` |
| e3 | protected wrapper | build-first / 0.3721 / 0 | build-first / 0.8462 / 1.1094 | build-first, `implement,review` |
| e4 | array of strings | build-first / 0.8462 / 1.1094 | build-first / 0.8462 / 1.1094 | build-first, `implement,review` |
| e4 | list of strings | build-first / 0.3721 / 0 | build-first / 0.8462 / 1.1094 | build-first, `implement,review` |
| e4 | protected wrapper | build-first / 0.3721 / 0 | build-first / 0.8462 / 1.1094 | build-first, `implement,review` |

Two assigned unfit inputs, an empty element inside the carrier:

| Input | Carrier | Arm A | Arm B |
|---|---|---|---|
| e1 | array of strings with an empty element | a refusal without a named cause: the code `KNN_LOGICAL_UNIT_INFERENCE_FAILED`, the text "Object reference not set to an instance of an object."; it describes the place of the failure and not the unfitness of the input | the named refusal `PREDICATE_IDS_NULL_ELEMENT`: «Опознание предиката на месте 1 пустое; переносчик `System.String[]`. Пустой элемент не выбрасывается молча: запрос отклонён до построения вектора» ("The predicate identifier at place one is empty; the type of the carrier is named. An empty element is not discarded silently: the request is rejected before the construction of the vector") |
| e3 | list of strings with an empty element | **there is no refusal at all**: the route `build-first` was output, the whole carrier together with the empty element was discarded silently | the named refusal `PREDICATE_IDS_NULL_ELEMENT` with the type of the carrier `System.Collections.Generic.List` of `System.String` and the place of the element |

The cost of the real transition of training: A is the same as B; B is the same as A; B−A = 0, because there is one training and the arms only read.

| Resource | Value |
|---|---|
| time of the training | 88.2236 ms |
| bytes allocated during the training | 448,072 |
| time of the whole run | 0.4469 s |
| bytes allocated over the run | 3,334,904 |
| peak of the working set | 43,114,496 bytes |
| processor time | 0.5469 s |
| retained heap | not measured: this host did not make a separate measurement of the retention |
| layers of the model | N/A with the reason: a memory of nearest neighbours has no neural layers and no optimizer |
| levels of Unit/Flow | the level Unit (`ILogicalUnit`), the executed depth 1; the level Flow is not involved |
| preparation effort | the build of the host of the experiment 9.5 s in the successful attempt (28.5 s in the first one), the run 1 s |

## The controls: why this is not a false success

| Control | Result | What it excludes |
|---|---|---|
| calibration of the single evaluator before the first access to the model, 5 cases | all 5 matched the expectation | "a right route, reversed steps" will not pass as a success; "there is no answer" will not pass as a success |
| control of the evaluator by a corruption of real data | the verdict changed | neither the name of the corruption nor the expected outcome was passed to the evaluator; there is no ready sign of a mutation in it. The result itself was corrupted: the steps of the answer were reversed, the order of the delivered identifiers was reversed |
| proof of the product path of arm A | 12 of 12 observations | arm A is a real product reading: the answering record and the confidence of the product `ExecuteAsync` matched what is given by the vector restored by the product rule in the same neighbour index |
| independence of the features from the ORDER of the identifiers, 8 constructions of the vector without a search | the order does not get into the features | the order of the identifiers is not a leak of the reference into the features: the product normalization puts the identifiers into a set, and the vector with the reversed order matches byte for byte |
| identity of the types of the carriers, without an access to the model | an interface over an array stays an array | a cast to the interface `IReadOnlyList<string>` does not create a new runtime type, therefore a check by the interface proves nothing; exactly for this reason the card assigned a protected wrapper as the third carrier |
| signature of the state before and after both arms | the signature of the vocabulary and the numbers of the records are the former ones | there was no second training, the weights and the signature were not changed; the identity of the state is `SAME_LIVE_OBJECT_READ` |

## The gains and the deteriorations

The gains measured on this set and in this domain:

1. The delivery of the identifiers into the features: 4 of 12 in arm A against 12 of 12 in arm B (plus eight observations). This is the direct subject of the hypothesis.
2. The confidence of the answer: the mean 0.6030 in arm A against 0.8773 in arm B (plus 0.2743) on one and the same trained memory and the same inputs. The fall of the confidence in arm A is a consequence of the empty second half of the vector and not a property of the data.
3. Named refusals on unfit inputs: 0 of 2 in arm A against 2 of 2 in arm B.

The deteriorations and the zero changes, named side by side:

1. The accuracy of the choice of the route and of the order of the steps did not change: 12 of 12 in both arms, the difference 0. On the set "U-OR" the set of identifiers is the same for all eight lessons (`REVIEW` and `IMPLEMENT`), therefore the second half of the vector adds one and the same component to all lessons and does not distinguish the route. The conclusion "the correction of the intake raises the accuracy" is NOT obtained by this experiment.
2. The delivery of the identifiers into the answer is the same (12 of 12): the answer takes the identifiers from the trained record and not from the request, therefore the defect of the intake does not influence the answering part. The wording "the carrier keeps the predicate identifiers" is confirmed as a problem only for the features, not for the answer.
3. The first physical attempt of the run failed with code 3 because of a defect of the host of the experiment (not of the product): its expense is counted, the readings are kept whole in `raw/aborted-run-1` together with the cause in `why.json`.
4. The retained heap is not measured.

## The limit of the conclusion and the candidate of a change

What the measurement proves: on one and the same trained memory the product intake of the predicate identifiers really depends on the actual type of the carrier; a list and a protected wrapper silently lose the identifiers, the second half of the vector stays empty, the confidence falls (for example 0.8462 against 0.3721 on input e3); an empty element inside an array gives a general exception without a named cause, and an empty element inside a list gives no refusal at all. The corrected intake in the experimental copy restores the delivery (12 of 12) and gives a named refusal (2 of 2) without changing the trained state.

What the measurement did NOT do and does not prove:

1. A transfer into the product: `KnnLogicalUnit` has no product callers, therefore the ordinary consumer here is the product method of reading of the unit itself and not a product flow. The field `transfer_status` is: not proven.
2. A restoration in a new process and a load into a new object: the unit has no native loading point, the experiment read one live object (`SAME_LIVE_OBJECT_READ`).
3. The influence of the carrier on the CHOICE of the route outside the set "U-OR": on this set the set of identifiers is the same for all lessons. A set in which the identifiers distinguish the lessons is a separate assignment.
4. A generalization to other subject topics, other sets, other sizes of the vector and another number of neighbours.
5. Noise and the influence of dynamic compilation: there was no separate control of repetitions, therefore the values of time and memory are explained neither by noise nor by the warm-up; they are given as single measurements.

The exact source method and the proposed candidate for a change, for the decision of Luba; the main code was not changed by this experiment.

The file `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `ExecuteAsync`, line 366, now:

```csharp
var queryPredicates = request.Metadata.TryGetValue("predicate_ids", out var predicateObject) && predicateObject is string[] predicateArray
    ? NormalizePredicates(predicateArray)
    : new HashSet<string>(StringComparer.Ordinal);
```

The proposed candidate (the decision is Luba's, it was not brought into the product by this experiment):

```csharp
// The predicate identifiers can arrive in any carrier of strings: an array,
// a list, a write-protected wrapper. The meaning of the quantity does not depend on the type of the
// carrier, therefore the intake must be the same and must not recognize one type.
var queryPredicates = new HashSet<string>(StringComparer.Ordinal);
if (request.Metadata.TryGetValue("predicate_ids", out var predicateObject) && predicateObject is not null)
{
    // An unfit carrier is named directly and is not counted as an absence of identifiers.
    if (predicateObject is not IEnumerable<string> predicateSequence)
        return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(
            $"Predicate ids carrier of type '{predicateObject.GetType().FullName}' is not a sequence of strings.",
            "PREDICATE_IDS_CARRIER_UNSUPPORTED"));

    var predicateList = predicateSequence.ToList();

    // An empty element is not discarded silently: the calling side learns the place.
    for (var position = 0; position < predicateList.Count; position++)
        if (predicateList[position] is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(
                $"Predicate id at position {position} is null; carrier '{predicateObject.GetType().FullName}'.",
                "PREDICATE_IDS_NULL_ELEMENT"));

    queryPredicates = NormalizePredicates([.. predicateList]);
}
```

The limits of the candidate: it changes only the intake of the identifiers in `ExecuteAsync`; the normalization and the builder of the vector stay the former ones; the order of the identifiers still does not get into the features, because the normalization puts them into a set. If it is needed that the ORDER of the identifiers influence the features, this is a separate hypothesis and a separate assignment: today's experiment showed directly that the order does not get into the vector.

## What is next in the queue

After this report the next identifier of the queue is experiment 109 (`P109-PRIMARY-01`), by the entry of the execution register (`docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md`). The success of this experiment does not permit edits of the product, the tests and the continuous build.
