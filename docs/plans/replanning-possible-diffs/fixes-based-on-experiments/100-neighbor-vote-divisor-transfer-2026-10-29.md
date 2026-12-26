# 100. The transfer into the product: the majority of votes by the actually found number of neighbours — 29 October 2026

<!-- ADDRESSED-TRANSFER-QA-20261112 -->
**12 November: a common kNN requires a contract of all callers.** Before an edit of the denominator list the real calls, the returned neighbours, the aliases, the duplicates and the tie rules; the main positive case and an insufficient number of independent neighbours must reach the ordinary consumer. A check of only a helper method does not close the choice of the route and the restoration. If a common API is changed, the discovered and mandatory cases include all affected classes, among them the additional classes of the same file. The assigned QA executor repairs the filter and the preparation by this contract and makes a fresh build; [the waiting for a shared resource](audits/2026-11-12/executor-context-and-index-repair.md#resource-wait-20261112) does not forbid the transfer. The paired answers are kept even when the overall accuracy stays the former one; the former PRIMARY is not repeated for the sake of the report.

<!-- EXECUTOR-CONTEXT-20261112-BB1 -->
**For the executor, 12 November: [CTX12-SCOPE/METRIC](audits/2026-11-12/executor-context-and-index-repair.md).** Before an edit of a common kNN list the real callers and their returned-neighbor/alias/tie rules. The requested k, the physical slots, the independent lessons and the votes are different denominators. An equal accuracy count does not close a change of answers; compare the paired outputs and the lawful positive. A repair of the report does not assign a repetition of PRIMARY. The coverage of a helper is not carried over to an ordinary consumer or a restore without a separate result.

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks ROUTE:** On the named router/catalogue check writer→trained memory→ordinary route/payload and the card's own positive/negative rows; a label without the chosen payload does not close the route. Exact recall, a simple baseline and the subject topic separately. An additional dynamic same-functions factor is admissible only if assigned by the passport and if it checks the speed of the native Train.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


## What is transferred and why

The router of data sets chooses a data bucket by a majority of the votes of the nearest neighbours: it takes several most similar learned examples and looks at which buckets they vote for. The divisor of this "majority" was the **given** number of neighbours, and not the **actually found** one.

When fewer examples lay in the memory than neighbours were given, the bar of the majority stayed high, while so many votes physically could not be gathered. With three given neighbours and one learned example the threshold required no fewer than two votes, and there was exactly one vote: the only right learned answer did not pass, and the router answered with a **refusal**, an empty set of buckets. The answer was in the memory; it was lost at the reading.

The transfer changes the divisor to the actually found number of neighbours. The branch of the empty memory is not touched.

## Where the result comes from

| What | Value |
|---|---|
| Experiment | the thirty-fifth, subcase "majority by the actual number of neighbours" (P35-PRIMARY-01 / P35.1) |
| Commit of the experiment | `7e0710d52e298ce690703928b739712e51986f74`: "Dividing the votes by the found number of neighbours returns the only learned answer, which the former rule lost" |
| Report of the experiment | `experiments-v2/RP01-MICRO/P3501/results/attempt-0001/report.md` and `metrics.json` |
| Narrow copy of the reading | `experiments-v2/RP01-MICRO/P3501/src/P3501VoteReader.cs`, exactly one line is changed: 45 |
| State of the experiment | performed completely; the training is recognised as valid for the named unit; the hypothesis is supported on the named indicator |

The main table of the experiment, the part inside the changed rule (`k = 3`, the query of features is one and the same):

| Memory | What is in it | Reference | Former rule | New rule |
|---|---|---|---|---|
| one lesson | (x, "CSharp") | "CSharp" | **refusal: the answer is lost** | "CSharp" |
| two lessons | (x, "CSharp") and (x, "BugFix") | refusal | refusal | refusal |
| three lessons | (x, "CSharp") ×2 and (x, "BugFix") | "CSharp" | "CSharp" | "CSharp" |

Inside the changed rule the former rule gave 2 right of 3, the new one 3 of 3, with a limit of the constant answer of 2. The former rule stood **exactly at the limit**: the same result is given by an answer that does not look into the memory at all. The new one is above the limit by one. A memory of one lesson is acquired; nothing is lost.

## By which rule of the owner the transfer is permitted

The owner of the project permitted, for transfer in the first queue, the experiments that correct evident logical errors in the restoration of right answers. This is exactly such a case: the right answer existed in the trained memory and was lost at the reading because of the divisor. The transfer does not introduce a new training mechanism and does not change what is remembered and how: it changes only the rule of reading what is already learned.

## Which line of the product changes

File: `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, method `Predict`.

It was, line 45:

```csharp
result[index] = votes > _k / 2;
```

It became, line 51, plus the new line 43 with the calculation of the actual number of neighbours:

```csharp
var actualNeighbourCount = neighbours.Length;
...
result[index] = votes > actualNeighbourCount / 2;
```

The integer division is kept exactly as it was: otherwise two changes would be compared, not one, and a tie would cease to be a refusal. The actual number of neighbours is counted once before the loop over the buckets, because it does not depend on the number of the bucket.

The branch of the empty memory, lines 33-34, is not touched.

## Where the behaviour differs and where it does not

`Take` gives out fewer rows than given only when there are fewer examples in the memory than neighbours are given. Therefore the difference arises strictly at "the memory is smaller than the given number of neighbours", and only there. The analysis with three given neighbours, the division is an integer one:

| Rows in the memory | Former threshold | New threshold | Difference |
|---|---|---|---|
| 1 | 1: no fewer than two votes are needed, and there is only one neighbour | 0: one vote passes | **there is one** |
| 2 | 1 | 1 | none |
| 3 and more | 1 | 1 | none |

With one given neighbour the actual number always equals the given one, both thresholds are equal to zero: there is no difference at any size of the memory.

## Who calls the router and whom the transfer affects

| Who | How it trains | Is it affected |
|---|---|---|
| Experiment twenty-two, the choice of a data bucket (`35.ExperimentsV2/Experiments/E22DatasetRouter.cs`) | a share of 80% of no fewer than four examples, three neighbours given → there are always no fewer than three rows in the memory | no |
| Experiment twenty-four, the labelling of the parts of a query (`35.ExperimentsV2/Experiments/E24AttributedRouter.cs`) | the same rule of the share | no |
| The labeller of the parts of a query by buckets (`35.ExperimentsV2/Compatibility/AttributedRouter.cs`) | gets an already trained router from outside, does not manage its own memory | affected only if the calling side passes a memory smaller than the given number of neighbours; in the current checks one neighbour is given, therefore there is no difference |

## Which checks prove this

The new class of permanent coverage: `Tests/ExperimentFixes/DatasetRouterNeighbourVoteDivisorTests.cs`. Four memories repeat the panel of the experiment with three given neighbours.

| Check | What it proves | On the former rule | On the new rule |
|---|---|---|---|
| one lesson with three given neighbours returns the only learned label | the very invariant of the transfer | **fails** | passes |
| two opposing lessons remain a refusal | the tie did not change | passes | passes |
| an empty memory answers with the former default "take everything" | the branch of the empty memory is not touched | passes | passes |
| a memory no smaller than the given number of neighbours gives the former answer | the transfer did not affect a full memory | passes | passes |

The launch scripts and the saved journals: `experiments-v2/_runners/R35-TRANSFER-attempt-0001/`. A direct call of the build and of the run of the checks from the shell is forbidden by a policy, therefore everything goes through script files, and the ordinary output, the error output and the return code are saved side by side.

| Run | What was started | Outcome | Return code |
|---|---|---|---|
| `new-rule` | the new class on the new rule | 4 of 4 green | 0 |
| `old-rule-sensitivity` | the same class on the temporarily returned former rule | 3 of 4; exactly the invariant failed: "CSharp" was expected, a refusal was received | 1 |
| `new-rule-restored` | the same class after the restoration of the new rule | 4 of 4 green | 0 |
| `controls-tie-and-empty-memory` | separately the two controls: the tie and the empty memory | 2 of 2 green | 0 |
| `existing-after-transfer` | eleven already existing checks of the router and of both product consumers | 11 of 11 green | 0 |

Not one expectation of an existing check was fitted to the new behaviour: all eleven passed as they were.

A separate record about our own error in the selection: the first run of the existing checks matched zero checks and still returned code 0, because the selection named the class `ExperimentsV2Tests`, while the checks lie in the class `E21E22E23E24Tests` inside a file with the same name. The journal of that miss is saved. After the correction of the selection a protection was added to both scripts: if the run reports "not one check matched the selection", the script replaces the return code with a non-zero one, so that an empty run cannot be taken for a green one.

## What remained unchecked

1. **One value of the given number of neighbours is checked: three.** The transfer did not measure and does not claim the behaviour with other values.
2. **All training rows both in the experiment and in the new check have the same features.** Therefore all distances are equal to zero, and the order of the neighbours is the order of the addition. About a memory with different features, where the selection of neighbours really chooses, neither the experiment nor this check says anything.
3. **Generalisation was not measured at all.** The reading query literally matches the features of the training rows, that is, the right answer here is an exact return of what was learned, and not an answer to a new input.
4. **The price of the change on large memories was not measured.** The times of the experiment must not be compared: the order of the arms was fixed, and almost the whole gap is the first compilation on the fly.
5. **The real labelled data sets of the product were not rechecked.** Both product consumer experiments train the router with a memory no smaller than the given number of neighbours, therefore by the analysis their answers do not change, but this transfer did not make a separate run on the real sets.
6. **An independent check of this transfer by another agent was not carried out.**

## Findings of the examination of the trainable code (findings, not performed work)

The examination was required by the code-examination skill for trainable places. This transfer did not change the architecture.

| What is found | Where | Inside a permitted level of the architecture? |
|---|---|---|
| The Jaccard measure `JaccardDistance` | `PredicateDatasetRouter.cs`, line 90, a private static one | **outside**: the class does not implement any of the five permitted levels |
| The search of the nearest neighbours: ordering by the measure and taking the first `_k` | in the same place, lines 36-39 | **outside**, for the same reason |
| The trainable memory `_train`, a list of pairs "features → buckets"; the writer `Train` clears the memory entirely | in the same place, lines 15 and 25-29 | **outside** |
| The deterministic labeller `AutoLabel` and the feature `NeedsNullCheck`: sixteen checks of the occurrence of a substring that assign buckets by keywords | in the same place, lines 57-87 | **outside**; this is a deterministic helper of the labelling, and not a trained decision |

There are no counter dictionaries of the kind "string → number" and no regular expressions in this file.

The class is declared as an ordinary sealed class and does not implement `ILearningMachine`, `ILogicalOrchestrator`, `ILogicalFlow`, `ILogicalUnit` or `ILearningMachinePair`. Not one of its four consumers wraps it into a permitted level: the labeller of the parts of a query is also an ordinary sealed class.

A consequence for the reporting, and not for this slice: until the router is wrapped into a permitted level with a passport, saving, reopening and a continuation of the training, it must not be called a trained unit of the product. It remains a memory of examples with a rule of reading. The transfer repairs the rule of reading and claims nothing about the architectural level.

A separate limit of the contract: the public method `Predict` returns a bare array of bucket flags, and not the common result envelope, as the first rule of the project requires. The signature must not be changed here: this would break all four consumers and would go far beyond the limit of the transfer of one divisor. It is recorded as a finding for a separate work.


## Addressed strengthening of the acceptance — the audit of 12 November 2026

**The accepted transfer of the denominator is preserved.** This addition does not cancel the published acceptance and does not assert the presence of a new defect in PredicateDatasetRouter. It closes a gap in the setup for the neighbouring kNN transfers. The ground is [the audit](audits/2026-11-12/codex-product-review.md) and a separate check that the confirming neighbour belongs to the chosen route in the current package.

At any further change of this card record four different numbers for one query: the requested k, the actually returned neighbours, the different logical lessons among them and the votes of the chosen class. The denominator of the accepted majority contract is the actually returned set; this is not a permission to deduplicate independent lessons unnoticed or to replace it with the number of classes.

| Mandatory distinguishing case | Independent expectation and limit |
|---|---|
| Fewer than k admissible neighbours | The accepted FIX uses the real size of the list; the existing test that turns red at the reverse mutation remains |
| One lesson is available by two alias keys | Preserve the physical slot count and the logical lesson count; if the duplicate influences the choice, first prove the path of its appearance, then single out a separate contract. The correction of the denominator does not by itself remove the duplicate |
| Equal distances at the boundary of Take(k) | Name the order at equality in advance and check permutations of the input records. A stable order inside an already cut list does not prove the stability of its composition |
| There are no neighbours / there are neighbours, but there is no informative intersection | Check these states separately through the real router. The existing contract of the empty set "all datasets" is preserved until a different fallback is assigned by a separate decision |
| A confirming lesson of another class or route | State whether it can raise the confidence of the chosen result by the current contract. The FlowRef limitation from another domain must not be transferred automatically |

For every case input, the exact neighbor IDs, score, the order before/after Take(k), vote numerator/denominator and the actual public result are needed. Do not calculate the gold by a call of the same selector. The acceptance of a resource compares the same caller and the same bounds of the counter, and does not divide the price of a helper by somebody else's overall cost.

These are future addressed checks of related changes. They do not add new performed tests, scientific training or expense to the historical acceptance of this card after the fact.
