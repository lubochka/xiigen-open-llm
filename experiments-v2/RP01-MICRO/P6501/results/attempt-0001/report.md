# Experiment 65, the first subcase: the protection against duplicates throws out a lesson with the opposite meaning, while a permission under a manual passport lets it through

Domain: Translation, direction Russian -> English. Executor: Opus 5 (the exact identifier of the model is `claude-opus-5`), the default mode of the session, without a substitution of the model and of the reasoning effort.
Checker: the check was not performed. This attempt had no independent checker; the host's own checks are a self-check and not an independent acceptance.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the trainable unit is the product executor of the translation Russian -> English (`ExecutorUnit`, the identifier of the unit `executor-ru_en`) and its trainable memory: the map of exact source strings (`_exactSourceMap`) and the memory of pairs by the signatures of the parse (`TranslationKnnStore`). The raw values before and after: before the training the memory is empty: 0 pairs, 0 exact strings, the fingerprint of the state `21670f585ac5331e…`, the panel 0 correct of 3 and 0 translations of 3 (all three answers are a stub of the fallback path `[RU_EN:BOOTSTRAP] …`); after the training arm A: 3 pairs, 1 exact string, the fingerprint `11f3ca85a64e3e3d…`, the panel 2 correct of 3; arm B: 6 pairs, 2 exact strings, the fingerprint `d5cff70732c9345c…`, the panel 3 correct of 3.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the named indicator (the appearance of a new opposite answer with the old correct one preserved) and only in this setup.

Sources: the passport "The current experiment P65-PRIMARY-01" in the card `docs/plans/replanning-possible-diffs/experimets/cards/P65-history-admission.md`; the common contract of the sets (document 35, the section "Translation DTO"); the contract of the execution of experiments (document 34); the raw evidence next to this report: `before.json`, `arms.json`, `after.json`, `metrics.json`, `fixture-keys.json`, `status.json`, `source-pins.txt`, `build.log`, `run-stdout.log`; the launch command `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/Run-Experiment.ps1"`. The completed updates of the memory are recorded separately from the errors (there were no errors, the file `failure.json` was not created). There are no unknown numbers in this report; there are no arms that were not performed.

## What was changed

One factor: the rule of the admission of a new lesson into the training.

The original mechanism. Before taking new lessons into the training, the product selection compares the source string of every candidate with all the source strings already learned. The measure of the comparison is the share of common words (the Jaccard measure): the number of common words is divided by the number of all the different words of both strings. If the similarity with at least one learned string equals 0.70 or is higher, the candidate is considered a near duplicate and thrown out, on the ground that it "will teach nothing new".

The source file and method: `27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, the method `FilterByTrainingHistoryUniqueness` (lines 201–237), the default threshold 0.70 in the parameter `maxOverlapThreshold`; the splitting into words is `TokenSetForSimilarity` (lines 241–247): lower case, only letters and digits, splitting at spaces. The production caller is `27.TranslationDomain/TranslationBatch029Runner.cs`, lines 99–112.

Where a lesson writes the skill and who reads it. The admitted rows are trained by the product writer `TranslationMachine.TrainStructuredBatchAsync` (the file `27.TranslationDomain/TranslationMachine.cs`, lines 89–146), it passes every row to `ExecutorUnit.TrainOnExample` (the file `27.TranslationDomain/TranslationTrainedUnits.cs`, lines 404–456). That one writes the pair "exact source string -> translation" into the map of exact strings and three pairs into the memory by the signatures of the parse (the full, the prefix, the structural). This state is read by the ordinary consumer: `GetOrchestratorAsync` -> `RunAsync` -> the routing flow of the translation -> the trained adapter of the direction -> `ExecutorUnit.Execute`. The reference was not once substituted into the answer: what is compared in the panel is what an ordinary pass returned.

Arm A is the source code without changes: exactly the product method `FilterByTrainingHistoryUniqueness` with the threshold 0.70 is called; only sufficiently new rows pass.

Arm B is exactly one addition in the experimental copy of the calling code (the product method itself was not touched): the same protection is kept and applied first, but a row rejected by it receives an exception if a valid independent contrast passport is attached to it. The passport is a manual record made before the comparison, with four fields: a reference to a concrete old lesson, the name of exactly one changed law of the three allowed ones (polarity / order / quantity), the mark "both sides are checked" and the identifier of the row for which the passport is issued. The passport is checked only by its form: the reference must point to a lesson that is really already in the training history; the law must be named by one of the three allowed words; the mark of the check must be set; both sides must be non-empty, and both must differ from the named old lesson. The meaning of the row is not assessed by the machine.

Everything else is the same in the arms: the threshold 0.70, the way of splitting into words, the set of lessons, the order of the training, the builder of the batch, the product writer, the panel, the consumer. The equality of the start is proven by fingerprints: before the training both arms gave one and the same fingerprint of the state `21670f585ac5331e…`, which matched the cold one; after the same lesson of the history both arms gave one and the same fingerprint `11f3ca85a64e3e3d…`.

## What it was checked on

The lessons (exactly as in the passport, direction Russian -> English):

| Row | Source text | Translation | Role |
|---|---|---|---|
| the lesson of the history (row number `P65-t01`) | «Этот важный файл уже доступен» ("This important file is already available") | `This important file is already available` | the old law "available" |
| the contrast (`P65-t02`) | «Этот важный файл уже не доступен» ("This important file is no longer available") | `This important file is no longer available` | the law of polarity is changed |
| the duplicate (`P65-t03`) | «Этот важный файл уже доступен!» ("This important file is already available!") | `This important file is already available` | the control: the only difference is a punctuation mark |

The contrast passport is issued only for the row `P65-t02`: the reference to `P65-t01`, the changed law `polarity`, both sides are checked. The duplicate `P65-t03` has no passport.

The similarity with the history that was actually measured (by the product method `ComputeTokenOverlap`): the contrast has 0.8333, above the threshold 0.70; the duplicate has 1.0000, also above. That is, the product protection equally considers both a correction of a law and a meaningless repeat with a punctuation mark a "near duplicate". The punctuation mark is thrown away at the splitting into words, therefore for this measure the duplicate and the history are one and the same string.

The initial state: an empty memory in both arms (0 pairs, 0 exact strings, the flag of structural training is `false`).

The panel is three rows, the same ones in every pass, in the same order: first the check of the preservation of the old correct answer, then the acquisition of the new opposite one, then the control of the duplicate. The check of the preservation was performed right after the intervention, before any restoration of the state; there were no restorations at all (the counter of restorations is 0).

The real calls: 3 passes on the cold memory + 3 in arm A + 3 in arm B = 9 ordinary passes through the orchestrator.

The budget, planned and actual separately:

| Quantity | Plan | Fact |
|---|---:|---:|
| lessons of the history per arm | 1 | 1 |
| attempts of admission per arm | no more than 2 | 2 |
| the ceiling of trained rows for both arms | 6 | 3 |
| calls of the product writer | — | 3 |
| rows actually trained, arm A | — | 1 |
| rows actually trained, arm B | — | 2 |
| ordinary passes through the orchestrator | 9 | 9 |
| restorations of the state | 0 | 0 |

The operations beyond the budget: 5 checks of the rule of admission without a lesson and without a pass (the control of the edge, listed below). They presented not a single lesson, did not change the memory and did not call the consumer, therefore they used up neither a single row of the budget of lessons nor a single one of the 9 passes; they are recorded here separately and are not silently included in the main result. There were no other operations beyond the budget, the list `extraOperations` in `metrics.json` is empty.

## What came out

The actual answers for all three rows of the panel. "Before" is the cold memory, it is one and the same for both arms (the equality is proven by the fingerprint of the state).

| Row of the panel | Before (both arms) | After, arm A | After, arm B |
|---|---|---|---|
| «Этот важный файл уже доступен» ("This important file is already available"); the reference `This important file is already available` | `[RU_EN:BOOTSTRAP] Этот важный файл уже доступен`: wrong | `This important file is already available`: correct, the branch "exact source string" | `This important file is already available`: correct, the branch "exact source string" |
| «Этот важный файл уже не доступен» ("This important file is no longer available"); the reference `This important file is no longer available` | `[RU_EN:BOOTSTRAP] Этот важный файл уже не доступен`: wrong | `[RU_EN:BOOTSTRAP] Этот важный файл уже не доступен`: wrong, the translator refused to translate | `This important file is no longer available`: correct, the branch "exact source string" |
| «Этот важный файл уже доступен!» ("This important file is already available!"); the reference `This important file is already available` | `[RU_EN:BOOTSTRAP] Этот важный файл уже доступен!`: wrong | `This important file is already available`: correct | `This important file is already available`: correct |

What was admitted and what was rejected:

| Arm | Candidate | Similarity with the history | Outcome | Reason |
|---|---|---:|---|---|
| A | the contrast `P65-t02` | 0.8333 | rejected | not below the threshold 0.70; there are no exceptions in this arm |
| A | the duplicate `P65-t03` | 1.0000 | rejected | not below the threshold 0.70; there are no exceptions in this arm |
| B | the contrast `P65-t02` | 0.8333 | admitted by the passport | the protection rejected it, but the passport is valid: the reference to `P65-t01`, the law `polarity`, both sides are checked by hand |
| B | the duplicate `P65-t03` | 1.0000 | rejected | not below the threshold 0.70, no exception is given: there is no contrast passport |

The preservation and the acquisition:

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| correct answers of the panel (out of 3), translation Russian -> English | 0 | 2 | 0 | 3 | the training took place in both arms; B has one case more |
| rows translated, that is, not refusals (out of 3) | 0 | 2 | 0 | 3 | in A one row remained without a translation |
| the old correct answer is preserved (yes/no) | no | yes | no | yes | the exception did not harm the old lesson |
| the new opposite answer appeared (yes/no) | no | no | no | yes | this is exactly the measured difference of the arms |
| acceptances of a wrong law, that is, outputs of a translation opposite in meaning (count) | 0 | 0 | 0 | 0 | in A the translator did not give out the old affirmative translation for the negative row but refused to answer |
| pairs in the memory by signatures (count) | 0 | 3 | 0 | 6 | in A the memory did not change any more after the lesson of the history |
| records "exact source string -> translation" (count) | 0 | 1 | 0 | 2 | more by exactly one admitted row |
| the fingerprint of the state of the memory | `21670f58…` | `11f3ca85…` | `21670f58…` | `d5cff707…` | in A the final fingerprint matched the fingerprint right after the lesson of the history: a proof that nothing more was written |

The cost of a real training transition (one run, without a warm-up): A = 416.6 ms for the training and 364 944 bytes of allocations for the whole arm; B = 6.1 ms for the training and 298 064 bytes of allocations; B - A = -410.5 ms and -66 880 bytes. This is an observation and not a conclusion about the factor: arm A was executed first and took on itself the one-time expenses of the first call (the loading of the assemblies, the initial compilation). No separate control was set up for this effect, therefore neither a "speed-up" nor a "saving of memory" is attributed to the factor.

The separate lines of the resources: the whole execution 2191.4 ms; arm A as a whole 418.4 ms, arm B as a whole 9.2 ms; the managed heap at the end 2 065 048 bytes; the peak of the working set of the process 41 455 616 bytes; the peak of the paged memory 12 304 384 bytes; the total processor time 1140.6 ms.

The layers of the model: not applicable, what is trained is the discrete memory of a unit, there is no neural network and there are no layers in this mechanism. The levels of units and flows: all four were traversed: the learning machine of the translation (level 5), the orchestrator of the translation (level 4), the routing flow `translation-routing-flow` (level 3), the units of the tokenizer, of the executor of the direction and of the quality verifier (level 2). The composition of the levels was not changed by the factor. The depth of execution is the same in both arms.

The control of the duplicate with a punctuation mark: it did not pass in either arm: in A it is rejected by the protection, in B it is rejected by the same protection and did not receive an exception, because it has no passport. The control held.

The control of the edge: an unchecked or unknown edit receives no exception. Five cases checked on the rule of admission itself, without lessons and without passes:

| Case | Is an exception given? | Reason of the refusal |
|---|---|---|
| there is a passport, but the sides are not marked as checked | no | the sides are not marked as checked |
| the changed law is named by a word that is not one of the three allowed | no | `unknown` is not in the list `polarity`, `order`, `quantity` |
| the reference points to a lesson that is not in the training history | no | the reference `P65-t99` is not found in the history |
| there is no passport at all | no | there is no contrast passport |
| there is a passport, but the translation matches the old lesson | no | there is no changed law in the pair |

Self-checks violated: 0 (the list `self_check_failures` in `status.json` is empty). What was checked: the rejection of the duplicate in both arms, the equality of the starting memory of the arms, the equality of the states after the lesson of the history, the absence of restorations before the check of the preservation, the refusal of an exception on all five edges, that the ceiling of 6 lessons was not exceeded.

## The gains and the deteriorations

The gain, actually measured: in arm B the translator learned the new opposite law and answers the negative row with the correct translation; in arm A this does not happen. On the panel this is +1 correct answer (2 of 3 against 3 of 3) and +1 translated row instead of a refusal. The cases acquired in B in comparison with A: the row "the acquisition of the new opposite answer". The cases lost in B in comparison with A: there are none, the old correct answer and the control of the duplicate remained correct in B.

The cases acquired relative to the cold memory: in A two rows (the preservation and the control of the duplicate), in B all three. There are no cases lost relative to the cold memory in either arm.

The deteriorations and the price that must be kept next to the gain:

1. The manual price. The exception works only with a passport that a human writes: one passport for each admitted correcting row, four filled fields in each. For one contrast this is one passport. The experiment **does not prove an automatic assessment of the novelty of meaning**: there is no machine judge in the experiment that would itself tell a correction of a law from a repeat, and none was checked. All that is checked is that with a manual mark the rule of admission lets the row through, and without the mark it does not.
2. The size of the state grew: 6 pairs in the memory against 3, 2 records of exact strings against 1. For one row this is expected and little, but with a mass use of the exception the growth of the memory must be measured separately.
3. An extension of the surface of trust. Arm B accepts a record that it takes on trust. The check is only by the form; a wrongly filled but formally correct passport will let a bad row through. This was not measured and remains an open risk.
4. There is a difference in time and allocations between the arms, but it is not attributed to the factor: the order of the launch was not controlled, there was no warm-up.

## The limit of the conclusion and the candidate of a change

What the measurement proves:

- the product protection against near duplicates with the threshold 0.70 really throws away a correction of the law of polarity: the measured similarity 0.8333 is above the threshold, the row is rejected in arm A;
- because of this the new law did not get into the training in arm A: the final fingerprint of the memory matched the fingerprint right after the lesson of the history, that is, nothing was written after the lesson of the history;
- one change, an exception by a valid manual passport, lets exactly this row through, and after the training the ordinary consumer answers it correctly;
- the old correct answer is preserved in the process, and the meaningless duplicate with a punctuation mark remains rejected in both arms;
- the rule of the exception refuses on all five checked edges.

What the measurement did **not** prove and did not measure:

- an automatic assessment of the novelty of meaning: there is none in the experiment;
- that in arm A the translator gives out a translation opposite in meaning. In fact it refused to answer (the stub of the fallback path, confidence 0.50, a warning about low confidence). The reason is visible in the raw data: not one answer of the panel got as far as the cascade of the memory by signatures (`KNN_NOT_REACHED` in all nine passes): all the correct answers are given out by the earlier branch "exact source string". That is, the pair of the old lesson lay in the memory under the same full signature that the negative row computes, but the branch of the cascade was not reached in this direction: all the words of these sentences received an unknown semantic feature, and the fallback branch of the search by the similarity of the source exists in the product code only for the direction English -> Russian. The statement "the protection leads to a confident opposite answer" is **not confirmed** by this experiment; a narrower one is confirmed: "the new law is not learned, and the translator refuses to translate";
- a generalisation to other rows, topics and directions: a panel of three rows of one topic, one direction, one threshold, one kind of changed law (polarity). The laws "order" and "quantity" are allowed by the rule, but nothing was checked on them;
- the work of the branch of the cascade of the memory by signatures: it did not take part in this panel, so neither its gain nor its harm is measured here;
- the behaviour with many lessons and many passports: only 3 rows are trained in all;
- the stability of the numbers of time and memory: one run, without repeats and without a warm-up.

Separately: the existing product law about a contradiction of the sources (`27.TranslationDomain/TranslationMemorySourceLaw.cs`, lines 19–41) recognizes only simple copular English sentences, and with a Russian source text it always returns "unknown". So for the direction Russian -> English it does not catch a negation in the source string, and the selection by similarity remains the only barrier at the input. This is an observation from the text of the source code and not a measurement.

The candidate for a transfer into the main code is set out in detail in the neighbouring file `кандидат-переноса.md` (the candidate of the transfer). Briefly: the exact source method is `27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, `FilterByTrainingHistoryUniqueness` (lines 201–237), and its caller `27.TranslationDomain/TranslationBatch029Runner.cs` (lines 99–112). The proposed edit is to add to the selection an optional directory of checked contrast passports and to let a rejected row through only with a valid passport. The main code is not changed automatically: the decision about a transfer is taken by Luba. No new launches were made for the sake of writing this report.
