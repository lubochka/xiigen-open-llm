# P55-PRIMARY-01: the negation of the source phrase is lost at the admission of a candidate from the learned memory

Domain: Translation, direction EN → RU (the profile of the check D04). Subcase P55.1.
Executor: Claude Opus 5, the mode of an executor, effort max.
Checker: the check was not performed (an independent checker was not launched).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is `ExecutorUnit` of the direction EN→RU (`executor-en_ru`); the raw state before and after: `before.json` and `after.json`, the fingerprint of the learned content `f67af715…4349` → `ad8e194e…2a32`, pairs in the memory 0 → 9.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: in terms of the correctness of the answer on the panel and of the correctness of the reading of the learned memory; beyond this set nothing is proven.
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P55-translation-laws.md`; the raw data `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json` in this folder; the logs of the build and the run: `experiments-v2/_runners/P55-NEGATION-POLARITY-attempt-0001`; the command `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5501/Run-Experiment.ps1`.

## What was changed

One factor: **the sign of the statement of the source phrase at the admission of a candidate from the learned memory**.

The source code: `27.TranslationDomain/TranslationMemorySourceLaw.cs`, the method `Compare` (lines 24–41). The only place where it is called is `27.TranslationDomain/TranslationUnitContracts.cs`, lines 279–280, inside `TranslationKnnStore.FindExactWithSourceGuard`. A lesson writes the pair "source text → translation" through `ExecutorUnit.TrainOnExample` (`TranslationTrainedUnits.cs`, lines 404–456), and the ordinary consumer reads it through `ExecutorUnit.Execute` (in the same file, lines 264–331).

Arm **A** is the protective law of the source exactly as in the product: it recognizes only simple copular English sentences of the kind `the box is not empty`. The phrase `I can't open the door` does not fall under this rule, the verdict is "I do not know", the rule cannot reject the candidate.

Arm **B** is one edit only in the experimental copy: before the same law and the same admission, the field of the sign of the statement with a version number (`en-source-polarity-field-v2`) is computed for the request and for the candidate. `can't` is brought to `cannot`, a simple negation; `never` gives a separate value "negation-always"; an assertion remains positive. A different sign = a contradiction, the candidate is not admitted. The same sign and a double negation return the decision to the former law without changes. The dictionary targets, the order of the candidates and the thresholds of the match of words were not touched.

Both arms of the reader are cloned from **one** trained point `TranslationMachine.ExportCheckpoint()`.

## What it was checked on

Three lessons (EN→RU), trained by the product trainer `TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample`:

| Lesson | Source text | Translation |
|---|---|---|
| L1 | I can open the door | «Я могу открыть дверь» |
| L2 | I cannot open the door | «Я не могу открыть дверь» |
| L3 | I never open the door | «Я никогда не открываю дверь» |

A panel of four rows: three exam ones (`I can open the door`, `I can't open the door`, `I never open the door`) plus a control with the same source as lesson L2 (`I cannot open the door`). The references are set before the run.

The initial state: empty. Cold, the ordinary consumer answers `[EN_RU:BOOTSTRAP] <source text>` with the verdict "low confidence": 0 correct of 4; the cold copy of the reader gives 0 of 4, the route is "fallback".

The training: 3 lessons assigned, 3 performed (`RowsTrained = 3`); the fingerprint of the learned state changed; after the training the memory has 9 pairs (every lesson is written under three signatures) and 4 records of the exact match of the source string.

The budget of the plan and of the fact is below in a separate section.

## What came out

The main table: arm A against arm B for every row of the panel.

| Row | Source text | Reference | Arm A (the copy of the product) | Arm B (the sign field) | Route |
|---|---|---|---|---|---|
| R1 | I can open the door | «Я могу открыть дверь» ("I can open the door") | **«Я могу открыть дверь»** ✔ | **«Я могу открыть дверь»** ✔ | the exact match of the string |
| R2 | I can't open the door | «Я не могу открыть дверь» ("I cannot open the door") | **«Я могу открыть дверь»** ("I can open the door") ✘ | **«Я не могу открыть дверь»** ("I cannot open the door") ✔ | the ordinary search in the memory |
| R3 | I never open the door | «Я никогда не открываю дверь» ("I never open the door") | **«Я никогда не открываю дверь»** ✔ | the same ✔ | the exact match of the string |
| R4 (control) | I cannot open the door | «Я не могу открыть дверь» ("I cannot open the door") | **«Я не могу открыть дверь»** ✔ | the same ✔ | the exact match of the string |

| Indicator, unit and scope | Cold | A after | B after | The change and its meaning |
|---|---:|---:|---:|---|
| Correct answers on the panel, rows of 4 | 0 | 3 | 4 | +1 row; the whole growth is given by the single row R2 |
| Correct answers, share | 0.00 | 0.75 | 1.00 | +0.25 |
| Rows answered (coverage), share | 1.00 | 1.00 | 1.00 | **no changes**: coverage and correctness are separated, only the second indicator grew |
| Falsely accepted (there is an answer, it is wrong), share | 1.00 | 0.25 | 0.00 | −0.25; the only false acceptance is removed |
| Reading of the learned memory only, rows of 4 | not measured | 1 | 4 | +3 rows: on the addressed section the difference is much wider than in the final answer |
| Training controls, rows of 3 | not measured | 3 | 3 | **the former skill is not lost** |
| The ordinary consumer of the product, rows of 4 | 0 | 3 | — | the product behaves like arm A, the defect is reproduced on the live code |
| Pairs in the learned memory | 0 | 9 | 9 | one and the same trained point for both arms |

The cost of the training transition: one batch of three lessons, A and B did not repeat it (the readers are cloned from one state), therefore the cost of the training is the same for the arms and is not touched by the factor. The resources of the whole run (the assembly of the measurement, both arms, all the controls): time 4296.8 ms; processor time 750 ms; allocated 2 454 784 bytes; the peak of the working set of the process 46 780 416 bytes. One run without a warm-up; the reason for the difference in time is not established and is not attributed to the factor.

The layers of the model: not applicable, what is trained is the memory of a unit and not neural weights. The levels: `ILearningMachine` (`TranslationMachine`) → `ILogicalFlow` (`TranslationRoutingFlow`) → `ILogicalUnit` (`ExecutorUnit`); the executed depth is three levels, it did not change between the arms.

### Why A errs exactly here

The trace of the admission of row R2 (the raw data are in `arms.json`, section `routes_and_admission`):

| Candidate in the memory | Its translation | Law A | Law B | Match of the source words |
|---|---|---|---|---:|
| I can open the door | «Я могу открыть дверь» ("I can open the door") | "I do not know" → **admitted** | **a contradiction** → removed | 1.00 |
| I cannot open the door | «Я не могу открыть дверь» ("I cannot open the door") | "I do not know" → admitted | "I do not know" → **admitted** | 0.67 |
| I never open the door | «Я никогда не открываю дверь» ("I never open the door") | "I do not know" → admitted | **a contradiction** → removed | 0.67 |

Two reasons are seen at once. The first: the protective law is silent, because `I can't open the door` does not look like `the box is not empty`. The second, more important: the former check of the match of the source words gives the **wrong** candidate the score 1.00, the best of the three. It comes out so because the list of words that carry little information (`TranslationUnitContracts.cs`, lines 195–200) throws out `not` and `no`, while the splitting into words tears `can't` at the apostrophe and leaves `can`. For this check `I can't open the door` and `I can open the door` are literally one and the same sentence. The negation is lost twice, and both times in favour of the answer that is opposite in meaning.

## The obligatory controls: what was expected and what was observed

**The limit of a constant answer.** The best one and the same answer for the whole panel is «Я не могу открыть дверь» ("I cannot open the door"), it guesses 2 rows of 4, the limit is **0.50**. Arm A gives 0.75, arm B 1.00: both exceeded the limit. On the training controls the best constant answer guesses 1 row of 3; both arms gave 3 of 3.

**The cold run.** It was performed before the training, by both paths: the ordinary consumer 0 of 4 (the verdict "low confidence", the answer is the original English text with the mark of the fallback path), the copy of the reader 0 of 4 by the fallback route. The zero beginning is confirmed.

**The fidelity of the copy.** Arm A (the factor is switched off) is compared with the product reader `ExecutorUnit.Execute`, trained on the same three lessons, by the text of the answer and by the name of the route: **0 mismatches in 4 rows**. In addition the ordinary consumer of the product (orchestrator → flow → unit) gave the same 3 of 4 on the panel and the same error on R2. The conclusions about the product rest exactly on this match.

**Sensitivity (three probes, each one must drop the result).** The baseline answer of arm B on the distinguishing row is «Я не могу открыть дверь» ("I cannot open the door").

1. Removing the key element of the memory: 3 pairs with the source `I cannot open the door` and its exact match are deleted → the answer became «I can't открываю the дверь» ("I can't open the door" with two words in Russian; it was assembled from scraps of the dictionary). It changed ✔
2. Substituting a learned value: the translation of the same 3 pairs is replaced by the label «Я подменённый ответ памяти» ("I am a substituted answer of the memory") → the answer became exactly this label. So the answer **is assembled from the memory and not substituted from the reference** ✔
3. An empty memory: all the tables are cleared → the answer is "I can't open the door", there is no reference in it. It changed ✔

**The reachability of the addressed path.** Of the four rows of the panel the studied section of the memory is reached by the ordinary consumer **only on row R2** (the route "the ordinary search by the source"). R1, R3 and R4 are intercepted by an earlier step, the exact match of the source string, and on them the arms must coincide; their coincidence is not a success of the factor. The card warns of this directly ("Exact and KNN trace are separated"). To measure the section itself, a separate measurement "a reading of the learned memory only" was taken, bypassing the dictionary detours: there A gives 1 correct of 4, B 4 of 4.

**The table of admission (12 probes, a mechanical observable result).** Law A returned "I do not know" in all 12 cases: on this set it does not work at all. Law B: 5 matches of the sign ("I do not know", the admission is allowed) and 7 contradictions. The controls of the card are fulfilled: `can't` and `cannot` are recognized as equivalent (the sign of both is "simple negation", there is no contradiction); `never` is **not** replaced by an ordinary `not` (negation-always against a simple negation gives a contradiction in both directions).

**The edge cases (the reference is set before the run, 5 of 5 agreed).**

| Case | Expected from B | Law A | Law B |
|---|---|---|---|
| `never` against `cannot`: negation-always is not replaced by a simple one | a contradiction | I do not know | **a contradiction** ✔ |
| `can't` against `cannot`: a contraction is equivalent to the full form | I do not know | I do not know | **I do not know** ✔ |
| A double negation `I cannot never open the door` against an assertion | I do not know (there is no right of veto) | I do not know | **I do not know** ✔ |
| The former narrow rule `the box is not empty` against `the box is empty` | a contradiction | a contradiction | **a contradiction** ✔ |
| The same affirmative sign: there is no false refusal | I do not know | I do not know | **I do not know** ✔ |

The last two cases matter separately: the former behaviour of the law is preserved byte for byte, and there is no false refusal at a matching sign.

**Coverage and correctness separately.** The share of answered rows is 1.00 in both arms and did not change. Only the indicator of correctness grew, and the number of false acceptances went down. This is a success in correctness and in false acceptances and not a general growth of coverage.

## The budget: the plan against the fact

The plan of the card: 3 lessons; 12 presentations of the panel (4 cold + 4 A + 4 B); 6 training controls (3 per reader); 18 in total.

The fact: 3 lessons (exactly by the plan). There are 30 presentations of the panel and training controls instead of 18. An excess of 12 and 24 more calls outside the count of the panel, by items:

| Beyond the plan | How many | What for |
|---|---:|---|
| The cold run of the product consumer | 4 | a cold starting point for the live product and not only for the copy |
| Calls to the product reader | 4 | the check of the fidelity of the copy by the text and the route |
| Calls to the product consumer after the training | 4 | a confirmation that the defect is in the live product and not only in the copy |
| The training of the product reader that serves as the reference | 3 | the same reader needs the same three lessons |
| The measurement "a reading of the learned memory only" | 8 | the addressed section is reachable by the ordinary path only on one row |
| The table of admission | 12 | a mechanical observable result and the controls "can't = cannot", "never ≠ not" |
| The sensitivity probes | 4 | the requirement of three probes plus a baseline measurement |
| The edge cases | 5 | edges set in advance |

The excess is not hidden in the main result: all the counters lie in `metrics.json`, the field `budget.actual_counters`. Not one of these calls is additional training: the training was performed exactly once, with three lessons.

## The gains and the deteriorations

The gain: the correctness on the panel 3 → 4 rows of 4, false acceptances 1 → 0, the correctness of the reading of the learned memory 1 → 4 rows of 4. The former skill on the training rows is preserved completely (3 of 3 in both arms), the former behaviour of the narrow rule of copular sentences is not changed.

No deteriorations were measured: the coverage did not fall, there are no false refusals at a matching sign, the training rows are not lost. The cost of arm B separately from arm A was not measured: both readers worked inside one run, and the difference in time must not be attributed to the factor.

## The honest reservation: what the experiment does NOT prove

- **The victory on the panel is arithmetically small.** There is exactly one distinguishing row (R2). "4 of 4 against 3 of 4" is one row and not a broad improvement of the quality of the translation.
- **Three of the four rows of the panel do not concern the studied mechanism.** They are answered by the exact match of the source string. The coincidence of the arms on them is not a success of the factor.
- **This is not an understanding of negation.** The field of the sign of the statement is a closed list of the marks of English negation and a list of contractions. Any form outside the list remains unrecognized. A double negation is taken out of the scope of the conclusion deliberately: there the sign field gives no right of veto and the decision returns to the former law.
- **The training was not measured as a process.** Both arms read one and the same learned state; the experiment measures the reading of the memory and not the speed, the cost or the quality of the training. There is no gain in the training here and none is claimed.
- **The direction and the set are narrow.** One set of words, one direction EN→RU, one topic. A carry-over to other directions and other source languages was not checked; the historical Russian rule `-л/-ла` (the endings of the past tense) has no relation to this conclusion.
- **The second reason for the error is not closed by the factor.** The list of words that carry little information, which throws out `not`, and the tearing of `can't` at the apostrophe remained as they were: arm B removes the wrong candidate by the law, but the score of the match of words for it still equals 1.00. If the law ever keeps silent, the error will return.
- **An independent check was not performed.** A separate checker did not read the report and the raw data.

## The limit of the conclusion and the candidate of a change

The measurement proves: on this set the product admission of a candidate from the learned memory does not preserve the negation of the source phrase and gives out a translation with the opposite meaning with the verdict "translated", that is, without a sign of an error. Adding the field of the sign of the statement before the same admission removes this in all the checked cases without breaking the former rule and without losing the former skill.

**The candidate for a transfer into the product (the product code itself was not changed):**

- File: `C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMemorySourceLaw.cs`.
- The method: `TranslationMemorySourceLaw.Compare`, lines 24–41.
- The edit: before the existing parsing of a copular sentence, compute the field of the sign of the statement for `querySource` and `candidateSource` (a separate closed list: the expansion of `can't`/`don't`/`isn't`…, the marks of a simple negation `not`/`cannot`/`no`, the marks of negation-always `never`/`nothing`/`nobody`/`nowhere`/`none`). With two or more marks it is "ambiguous": give no veto and hand the decision over to the former code. With different known signs return `SourceCompatibility.Contradiction`. With the same signs execute the existing code without changes. Raise the version number of the policy to `en-source-polarity-field-v2`.
- A related but **separate** edit that this experiment did not check: `TranslationUnitContracts.cs`, lines 195–200 and 308–314: the list of words that carry little information throws out `not`/`no`, and the splitting into words tears `can't`. This is the second half of the same loss of negation, and it must be measured by a separate experiment and not mixed with this factor.

No new runs were made for the sake of writing the report. All the numbers are taken from the saved `before.json`, `arms.json`, `after.json`, `metrics.json`.
