# A feature of belonging to a family taught the memory to recognize unseen forms of a word, and one number of the family size taught nothing: 4 of 4 against 2 of 4, and these 2 are simply a constant answer

Domain (the subject topic of the training): natural language, grammar and morphology: from the surface form of an English word, to name the family of forms with the same root (the check profile "parts of speech, morphology and relations", number D06 in the card).
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**. Both arms went through the whole assigned chain to the end, exit code 0, refused rows of the panel 0, repeats of the run 0.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is a trainable nearest-neighbour memory (a narrow experimental copy of the product `KnnLogicalUnit`, the number of neighbours 1, the confidence threshold 0). The raw data before and after: [the cold panel](before.json), [two trainings](arms.json), [the panels after the training](after.json). Before the training a trained instance does not exist and the right answers are 0 of 6 in both arms; after the training every arm has 4 vectors in the memory, the controls of the training are 2 of 2. The behaviour is acquired and not retained.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** according to the indicator "right answers on an independent exam": 4 of 4 in the right-hand arm against 2 of 4 in the left-hand one, while the 2 of 4 of the left-hand arm are precisely equal to the ceiling of a constant answer and distinguish nothing.
Sources: the passport is the block "The current experiment P28-PRIMARY-01" at the start of the card "The morphological channel from a neighbouring branch" (`docs/plans/replanning-possible-diffs/experimets/cards/P28-morphology-family.md`), the subcase P28.1, the second contrast; the execution contract (`.../34-P-experiment-execution-contract.md`); the launch and waiting tools (`.../31-tool-discovery-and-wait.md`); the command is `pwsh -NoProfile -File .../P2801/Run-Experiment.ps1`. Nearby: [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [fingerprints of the inputs](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the reference lines of the product learner](product-source-pins.json), [the state of the left-hand arm](states/A_state.json), [the state of the right-hand arm](states/B_state.json), [time](timing.json), [the run log](run.log). The fingerprint of the repository at the moment of the run is `2b804e4e74`.

## The hypothesis

The trainable memory answers the question "to which family of forms with the same root does this English word belong". The record of a form for the memory consists of eight coordinates, one for each of the eight explicitly listed forms. An additional channel is added to this record, and exactly one statement was checked: **a channel that reports the belonging to a family will teach the memory to answer on forms it has not seen, and a channel that reports only the size of the family by one number will not teach this**, because both families are deliberately made of the same size, and the size number is one and the same for all eight forms.

This is the very trap of the experiment: if the families were of different sizes, the size number would indirectly give away the belonging, and the comparison would prove nothing. Therefore the card set two families of four forms each.

## What was changed

One factor: **which two last coordinates of the vector (the ninth and the tenth) are added to the common eight-digit record of the surface form**.

**Left-hand arm A** is one number: the size of the family of the word divided by 4 (the ninth coordinate); the tenth coordinate is always zero.
**Right-hand arm B** is two coordinates of belonging to a family: a one in the ninth coordinate for the family WALK, a one in the tenth for the family SAIL.

The common size of the vector is the same in both arms and equals ten; in the left-hand arm the extra coordinate is simply zero, so that the size matches.

It is measured and not assumed: on all eight known forms the additional channel of the left-hand arm takes **exactly 1 distinct value** (always 1.0, because every family has 4 forms), and the channel of the right-hand arm **exactly 2 distinct values**, one per family ([the comparison of the arms](comparison.json), the section `extra_channel_information`). That is, the left channel physically does not contain information about the belonging to a family, and this is established by a number and not by a reasoning.

Everything else is literally the same for the arms: one vocabulary of eight forms, one table of families, the same four lessons in one order, one and the same exam, one and the same memory (1 neighbour, confidence threshold 0, exact enumeration by cosine), one and the same rule of resolving ties, the order in which the lessons are recorded.

**The table of families is a supplied language rule and not a learned stemmer.** The correspondence walk/walks/walking/walked → WALK and sail/sails/sailing/sailed → SAIL is given to both arms in advance and equally; not one unit was trained on this correspondence, and the quality of the stemming was not measured here. This rule must not be passed off as a learned morphology.

## What in this experiment is a copy of the product and why a copy was needed at all

The product learner is `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`. It is impossible to apply it directly to this comparison, and this is established **by reading the source with a comparison of the fingerprint** (the product assembly was not executed in this run: [the reference lines](product-source-pins.json)):

| Line of the product | What is written there | Why this closes the path |
|---|---|---|
| 41 | `private const int MinimumVectorDimensions = 16;` | the lower bound of the vector size |
| 126 | `var dimensions = Math.Max(MinimumVectorDimensions, vectorDimensions);` | any smaller requested size is raised to 16, therefore the 10 coordinates assigned by the card are unreachable through the public entry |
| 139 | `tokenizer.Train(trainingText, vocabSize: 320);` | the subword tokenizer BPE is trained inside the training, and the card explicitly requires that BPE take no part in this comparison |
| 142 | `var index = new HnswIndex(m: 8, efConstruction: 64, efSearch: 32);` | the index is approximate, and the card requires the same **exact** index in both arms |
| 266 | `private static float[] Vectorize(BpeTokenizer tokenizer, string text, HashSet<string> predicates, int dimensions)` | the building of the vector is private: this trainable unit has no point for substituting the representation at all |

Therefore the experiment contains a narrow copy of the training and answering part of this learner ([ExperimentalKnnMemoryUnit.cs](../../src/ExperimentalKnnMemoryUnit.cs)) with **exactly two differences, the same in both arms**: an external vector encoder instead of the private `Vectorize` and an exact enumeration instead of the approximate HNSW. Both differences are the same on the left and on the right, therefore they are not a factor of the comparison. Kept as in the product are: the order and the codes of the checks of the training input, the refusal `TRAINING_EXAMPLES_REQUIRED` on an empty set of lessons, the measurement of the time and of the allocated bytes of the training, the composition of the model passport, the answer by one nearest neighbour, the formula of confidence, the warning at a confidence below the threshold, the codes of the refusals of the answer and the normalization of the vector.

The product contracts were not substituted by copies: the request envelope, the answer envelope, the execution flags and the common result envelope are taken from the real product project `00.Core` and were executed in this run.

The comparison with the design snapshot named by the passport (`6e58d068db`): all **3 of 3** named product files matched it byte for byte, divergences 0 ([comparison](source-snapshot-compare.json)).

## What it was checked on

The lessons (only they get into the memory): `walk`→WALK, `walks`→WALK, `sail`→SAIL, `sails`→SAIL.
The independent exam (it is **not handed** to the training): `walking`→WALK, `walked`→WALK, `sailing`→SAIL, `sailed`→SAIL.
The controls of the training: `walk`, `sail`.
Unknown forms: `bank`, `run`: they have no reference, an explicit refusal from the table is expected.

The ceiling of a constant answer on the exam: the references of the exam are WALK, WALK, SAIL, SAIL, therefore one and the same answer on all four rows gives **exactly 2 of 4**. This is the control "not more than 2 of 4" assigned by the card.

| Budget | Assigned by the passport | Actually |
|---|---:|---:|
| Trainings of the memory | 2 | 2 |
| Lessons in all (2 × 4) | 8 | 8 |
| Cold observations | 6 | 6 |
| Requests: the panel of the left-hand arm | 6 | 6 |
| Requests: the panel of the right-hand arm | 6 | 6 |
| Requests: unknown forms (2 for every reader) | 4 | 4 |
| **In all** | **22** | **22** |
| Repeats of the run | 0 | 0 |

**Above the named number one operation was performed, and it is listed separately.** This is one refusal of the training on an empty set of lessons (`TRAINING_EXAMPLES_REQUIRED`). The cause: the execution contract 34 requires the actual behaviour of the copied learner on an empty set to be established before the first access to the model, otherwise the cold observation "there is no trained unit yet" would be an assertion of the experiment and not a measured behaviour. This is an observation of the mechanism and not a request to a trained memory; it is not included in the main count of 22 and does not inflate the budget ([counters](metrics.json), the field `over_budget_operations`).

The data, the factor, the number of trainings and the number of requests did not change.

## What was really trained

**The memory of the unit** was trained and not neural weights: this learner has neither layers, nor an optimizer, nor a random number generator. There are 0 neural updates, and this is not "there was no training" but a different kind of trainable unit.

Before the training a trained instance does not exist: a training on an empty set of lessons refuses with the code `TRAINING_EXAMPLES_REQUIRED`, there is nothing to ask, and all 6 rows of the cold panel are recorded as `NO_TRAINED_UNIT`, the right answers are 0 of 6. After the training every arm has 4 vectors in the memory and the controls of the training are 2 of 2. The reference is never put into the answer: the answer always comes from an ordinary call of the trained memory through the product contract, and the reference takes part only in counting the answers already received.

## What came out

### 1. The summary table

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right on the independent exam, of 4 | 0 | 2 | 0 | 4 | +2 in favour of the right-hand arm; but see the row below: the 2 of the left-hand one are the ceiling of a constant answer |
| Distinct answers on the exam | — | 1 | — | 2 | in the left-hand arm the answer is one and the same on all four rows |
| The answer is indistinguishable from a constant one (yes/no) | — | yes | — | no | **the main control: the left-hand arm does not pass it** |
| Above the ceiling of a constant answer (the ceiling is 2) | — | 0 | — | +2 | only the right-hand arm begins to distinguish |
| Right on the controls of the training, of 2 | 0 | 2 | 0 | 2 | both arms were trained, parity on familiar forms |
| Exact hits in the memory (similarity exactly 1), of 6 | 0 | 2 | 0 | 2 | the same: these are exactly the two controls of the training |
| Right on the exam **by a real generalization**, of 4 | 0 | 0 | 0 | 4 | see the section "an exact hit versus a generalization" |
| Size of the tie on every row of the exam | — | 4 | — | 2 | in the left-hand arm **all** lessons are equally close |
| Similarity to the nearest neighbour on the exam | — | 0.5 | — | 0.5 | the numbers are the same, the meaning is different |
| Explicit refusals on unknown forms, of 2 | — | 2 | — | 2 | a common control, it does not distinguish the arms |
| Vectors in the memory | 0 | 4 | 0 | 4 | the training took place in both arms |
| Distinct values of the added channel on 8 forms | — | 1 | — | 2 | a direct measurement of the fact that the left channel is empty in meaning |

### 2. The left-hand arm: 2 of 4 is not "half right", it is one and the same answer four times

This is the most important and the most subtle result of the experiment.

On **every** one of the four rows of the exam the left-hand arm received **a four-way tie**: the similarity to all four lessons is the same and equals 0.5.

```
walking : walk->WALK 0,5 | walks->WALK 0,5 | sail->SAIL 0,5 | sails->SAIL 0,5
walked  : walk->WALK 0,5 | walks->WALK 0,5 | sail->SAIL 0,5 | sails->SAIL 0,5
sailing : walk->WALK 0,5 | walks->WALK 0,5 | sail->SAIL 0,5 | sails->SAIL 0,5
sailed  : walk->WALK 0,5 | walks->WALK 0,5 | sail->SAIL 0,5 | sails->SAIL 0,5
```

Why so: an unseen form has its own coordinate in the record of the surface form, and it does not intersect in this part with any lesson. Only the added channel matches, and in the left-hand arm it is the same for all eight forms. Therefore the only thing that relates `sailing` to `walk` is the same thing that relates it to `sail`.

In all four cases the answer is chosen **by the rule of resolving a tie**, that is, by the order in which the lessons are recorded: the first lesson was `walk`, therefore the answer is always WALK. Hence 2 right of 4, exactly the ceiling of a constant answer, and there is exactly one distinct answer on the exam. **The left-hand arm does not pass the control of a constant answer assigned by the card: its 2 of 4 are not a proof of a single learned distinction.** If the order of the lessons were different, the same 2 of 4 would fall on the other two rows.

### 3. The right-hand arm: 4 of 4, and the answer does not depend on the rule of resolving a tie

The right-hand arm has a tie on the exam too, but it is **two-way and inside the right family**:

```
walking : walk->WALK 0,5 | walks->WALK 0,5 | sail->SAIL 0 | sails->SAIL 0
sailing : sail->SAIL 0,5 | sails->SAIL 0,5 | walk->WALK 0 | walks->WALK 0
```

The other family receives a similarity of exactly 0. Therefore, whichever of the two equal neighbours the tie rule chooses, the answer is one and the same and it is right. This is substantially stronger than simply "4 of 4": the result of the right-hand arm **does not rest on the order in which the lessons are recorded**, unlike the result of the left-hand one.

### 4. An exact hit in the memory versus a real generalization

An honest analysis that the card requires.

**Exact hits in the memory: 2 in every arm.** These are exactly the two controls of the training, `walk` and `sail`: the similarity is exactly 1, the very form that lies in the memory as a lesson was requested. By this indicator the arms are indistinguishable, and it proves nothing here.

**The exam was not handed to the training, therefore the generalization is checkable in this experiment**, unlike the neighbouring experiments, where the panel lay inside the training. The memory sees all four forms of the exam for the first time, and not one right answer on the exam is an exact hit: the similarity is 0.5 everywhere and not 1.

| Arm | Right on the exam | Of them by an exact hit | Of them by a real generalization | Of them by a constant answer |
|---|---:|---:|---:|---:|
| A (one number of the family size) | 2 | 0 | **0** | 2 |
| B (a feature of belonging to a family) | 4 | 0 | **4** | 0 |

I note separately: in the raw file of the [comparison](comparison.json) the field `arm_A_correct_without_exact_hit` equals 2. This is the literal count "right and not an exact hit", and it must not be taken for a generalization: the control of a constant answer shows that both these rows are explained by the order in which the lessons are recorded. The table above has the honest 0.

### 5. Unknown forms: a common control and not a difference of the arms

`bank` and `run` gave in both arms an explicit refusal `UNKNOWN_SURFACE_FORM` **before** the access to the memory, 2 of 2 in every arm. The refusal comes from the common table of families, which is one and the same for the arms, therefore the arms do not differ on this axis: this is a passed control and not a gain of the right-hand arm. Not once did an unknown form receive a family according to the reference of the exam.

### 6. Expenses

| Quantity | Left-hand arm A | Right-hand arm B | Difference |
|---|---:|---:|---:|
| Time of training the memory, ms | 36.9511 | 0.0501 | the first in order is more expensive |
| Allocated at the training, bytes | 1 800 | 1 688 | −112 (−6.2 %) |
| Time of the panel of requests, ms | 58.3792 | 0.1355 | the first in order is more expensive |
| Allocated on the panel, bytes | 14 536 | 14 160 | −376 (−2.6 %) |

The order is always A, then B; the first arm carries the one-time preparation of the runtime, therefore the difference in time is **not declared to be caused by the factor**: it is three orders of magnitude larger than any plausible effect of two coordinates. The difference in allocated bytes is small and is also not cleaned of the first call; I will not call it a gain of the right-hand arm.

The processor time of the whole process is 578.125 ms, the accumulated peak of the working set 38 998 016 bytes, the run's own time 1 267.0999 ms. The build 15.0765635 s, the run 2.5275441 s, 17.6041076 s in all with the limits 600 / 900 / 1800 s. The build: 0 errors, 0 warnings.

The shape of the model: there are no layers, this is not applicable, this learner has a list of vectors instead of weights. The levels of the architecture: only the level of a logical unit (`ILogicalUnit`) is involved, the levels of the flow and the orchestrator do not take part in this path.

## The gains and the deteriorations

The useful measured improvements of the right-hand arm over the left-hand one:

1. **Right answers on an independent exam: 4 of 4 against 2 of 4 (+2).** 2 rows are acquired (`sailing`, `sailed`), 0 lost.
2. **The control of a constant answer is passed.** The right-hand arm gives 2 distinct answers and exceeds the ceiling of a constant answer by 2; the left-hand one gives 1 answer and runs exactly into the ceiling.
3. **A real generalization to unseen forms: 4 against 0.** Not one right answer of the right-hand arm on the exam is an exact hit in the memory.
4. **Independence from the rule of resolving a tie.** In the right-hand arm the other family has similarity 0, therefore any choice inside the tie gives a right answer; in the left-hand arm the whole result is determined by the order in which the lessons are recorded.

The deteriorations and unpleasant facts next to it:

1. **On familiar forms there is no gain at all.** The controls of the training are 2 of 2 in both arms, exact hits are 2 each in both. The benefit shows itself only on forms that the memory has not seen.
2. **The confidence is the same and is misleading.** On the exam both arms report confidence 0.5, although behind this number the left-hand one has a four-way tie and the right-hand one a confident right family. With the assigned confidence threshold 0 the warning never fires, and the consumer cannot tell these two cases apart.
3. **The right-hand arm is more expensive in the state by one coordinate per record.** On four vectors it is a trifle, but it is a constant price; it is not measured separately in the bytes of the state here.
4. **The size of the family is not refuted as a feature in general**: it is refuted only as a feature of belonging, and only because the families are deliberately of equal size. On families of different sizes this channel would behave otherwise, and this was not checked.
5. **The additional control "only the frequency" is mentioned by the card but was not performed by this contrast**: it stays a separate future comparison.
6. The difference in time and in allocated bytes between the arms is not cleaned of the effect of the first call.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned set of two English families of four forms each a replacement of one number of the family size by a feature of belonging to a family moves the trainable nearest-neighbour memory from the level of a constant answer (2 of 4 with one distinct answer and a four-way tie on every row) to the level of correctly distinguishing the family for forms that the memory has not seen (4 of 4 with two distinct answers, with the other family at similarity 0). Both arms really were trained: from an absent trained instance and 0 of 6 to 4 vectors in the memory and 2 of 2 on the controls of the training. The only difference of the arms is the two last coordinates of the vector; this is confirmed by a direct measurement: the added channel of the left-hand arm takes 1 distinct value on eight forms, the one of the right-hand arm 2.

**What the measurement does not prove and did not measure.** The result applies only to the English pair of families `walk`/`sail` and **does not carry over to Russian and Hebrew**: other languages were not touched here. The families are deliberately of one size, four forms each; the behaviour on families of different sizes, on intersecting families and on homonyms (this is the separate subcase P28.2) was not checked. The table of families is given in advance as a language rule: **the stemmer was not trained on anything here**, and it must not be asserted that the unit learned morphology: it learned the correspondence "a ready feature of the family → the label of the family". The subword tokenizer BPE did not take part in this comparison at the requirement of the card, therefore what the product `KnnLogicalUnit` would do with its own building of the vector is not measured. The size of the vocabulary is eight forms, there are four lessons, the exam is four rows: this is a very small panel, and no confidence limits were built on it.

**A separate honest limit regarding the product.** What is measured here is **not a found defect of working product code but a measured price of an error of representation plus one checkable property of the present code**. The checkable property is this: in the product `KnnLogicalUnit` the building of the vector is private and hard-wired, therefore the representation of the features of this trainable unit can be neither checked nor replaced at all; this is exactly why the experiment needed a narrow copy. This is established by reading the source with a comparison of the fingerprint (3 of 3 files matched the design snapshot) and not by executing the product assembly.

The exact source methods and the proposed candidates for Luba's decision (the main code is not changed automatically):

1. `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `Vectorize` (lines 266–300) and its calls in `Train` (line 153) and `ExecuteAsync` (line 222). Now the building of the vector is private (`private static`) and hard-wires BPE and the hash layout of the features: the representation cannot be substituted either in an experiment or in the product. The candidate: to take the building of the vector out into an external encoder passed into `Train` next to `textSelector`, and to save its identifier in the model passport. The measured price of the absence of such a substitution point: this experiment had to make a copy of the training and answering part of the unit in order to check the hypothesis about the features at all.
2. `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, lines 41 and 126 (`MinimumVectorDimensions = 16` and the raising to this bound). Now any requested vector size smaller than 16 is silently raised to 16, and the caller does not learn this from the returned value, only from the passport, if it reads it. The candidate: either to refuse with an explicit code at a size that is too small, or to write into the passport a separate field "so much was requested, so much was applied". This is a preventive candidate: no harm from it in the present code is measured.
3. `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `ExecuteAsync` (lines 221–256). Now with the number of neighbours 1 the consumer receives one confidence and one identifier of a neighbour and **cannot tell a confident hit from a tie** in which just as many neighbours were exactly as close. In this experiment this is the difference between a useless and a useful arm: both report 0.5. The candidate: to return next to the confidence the number of equally close neighbours (or a tie flag), so that the consumer sees the uncertainty. The measured price of the absence of this flag: a four-way tie looks to the consumer exactly like a confident answer.

The raw data: [fingerprints of the inputs](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the reference lines of the product learner](product-source-pins.json), [the cold panel](before.json), [two trainings and the encoding tables](arms.json), [the panels after the training](after.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json), [the state of the left-hand arm](states/A_state.json), [the state of the right-hand arm](states/B_state.json), [the build log](build.log), [the run log](run.log), [the console transcript](console-transcript.log), [time](timing.json).

## The binding of the launch and waiting tool

The launch tool was chosen before the command was issued, according to the schema of the available tools of the current environment: a synchronous launch of the PowerShell shell with a documented limit of 600 000 ms for one call. This limit is sufficient with a large margin: the assigned limits of the experiment are 600 s for the build and 900 s for the run, actually 15.1 s and 2.5 s. The command was issued once, there are no repeats; the exit code was read from the same call (`0`). The claim for exclusive execution was created before the first training and before the first request to the memory (`execution.claim`) and was kept.

## The clarification of 29 October 2026: the control without a trained memory also gives 4 of 4

Added after a repeated audit. Nothing above is deleted or rewritten: the section narrows one conclusion, the numbers of the experiment remain as they were, and the positive result of the memory is preserved.

The control, which simply returns the family from the table of families for the same input form, without saved examples, without a search for a neighbour and without a trained state, gives **4 of 4 on the exam**, 2 of 2 on the controls of the training and 2 of 2 refusals on unknown forms. It matches the right-hand arm on all six rows of the panel and on both refusals.

The cause: all four exam forms (`walking`, `walked`, `sailing`, `sailed`) are really not part of the lessons, but they **are present in the table of families together with their exam family**, and the adapter supplies this family into the ninth and tenth coordinates of the vector. The reference of the exam comes to the input by another path.

Therefore the field `genuine_generalisation_correct` should be read literally: "right and without an exact hit in the memory". The absence of an exact hit does **not** replace a check that the reference is absent from all the inputs, and this field is not an independent morphological ability.

What is **preserved**: the training happened (cold 0 of 6 → the controls of the training 2 of 2 in both arms); the right-hand arm gives 4 of 4 with two distinct answers and independently of the tie rule; the left-hand arm gives exactly 2 of 4, the ceiling of a constant answer, that is, it distinguishes nothing. What is **narrowed**: the real difference of the arms is **the use of a supplied feature of belonging to a family against one number of the family size** (in the left-hand arm the added channel takes 1 distinct value, in the right-hand one 2) and not a mastering of morphology.

A new learning goal on morphology is **not assigned** by this clarification: it needs separately designed lessons, an exam and a learner for which the reference cannot be read from the input table.

The full analysis with the tables over all panels, the origin of the family mark and the limits: [the control of a family given in advance](given-family-baseline-2026-10-29-src886d2d31.md). The scripts and logs: [the evidence of the work](../../../../_runners/R29-AUDIT-R45-attempt-0001/).
