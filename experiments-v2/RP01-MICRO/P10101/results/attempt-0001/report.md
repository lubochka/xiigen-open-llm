# The hundred and first experiment: a hundred updates were enough to learn a training row and at the same time to break an examination one

The topic of the training (domain): a programming language.
The task, the profile of the check: given the prompt `C# result sign: 9-4 =`, give one sign,
"plus" or "minus".
The recipient of the training: four tensors of trainable adapters of rank 4 (896 numeric
values) at the projections of the query and of the value of the only layer.
The mechanism: continued preference training with an exact sum over the tokens of the answer,
the updater of the weights AdamW, the learning rate one hundred-thousandth.
The measured factor: **the training budget**, a hundred updates with checkpoints
at 0, 10, 25, 50 and 100, where arm A is the snapshot at fifty, arm B is
the continuation of the same trajectory to a hundred.

The executor: Opus 5 (the internal name of the model `claude-opus-5`), the default mode of
the session.
The checker: **the check was not performed.** There was no independent checker;
a self-check does not close it.

**execution_status: COMPLETED.** A hundred updates were executed, the budget matched
the assigned one exactly, the exit code 0, the build 10.0 s, the run 8.7 s against
the limits of 600 and 1200 s.

**learning_validity: VALID_FOR_NAMED_UNIT.** The fingerprint of the trainable weights
changed, the fingerprint of the moments of the updater changed, the step of the updater grew from 400
exactly to 500, the frozen weights did not change by a single byte. The reading did not change
a single marker at any of the five points (0 of 5).

**hypothesis_status: SUPPORTED_WITH_AN_UNPREDICTED_REGRESSION.** The split
answer was confirmed: the training goal passed its threshold, the subject quality did not grow
on average. But the experiment found a third thing, not predicted: **the budget was enough
to learn a training row, and at the same time it was enough to spoil
an examination one.**

## The hypothesis in one paragraph

The hundredth experiment on this same start showed: four updates at a rate of one
thousandth decreased the loss on both training rows and did not change a single answer.
The card asks how many updates and what rate are needed for the training
goal to turn into subject quality. A hundred updates at a rate
of one hundred-thousandth are assigned: the accumulated dose is four times **less** than the dose of the hundredth. Therefore before
the build it was predicted: the internal goal will pass the threshold, the subject answer will not
change anywhere. The first half came true. The second turned out to be wrong, and this is
the main result.

## The subject answers at the checkpoints

Next to each number of the correctness are the threshold of degeneration and the result of the trivial
rule; they are also written as the fields `degeneracy_threshold`, `trivial_rule`,
`trivial_rule_result`, `metric_degenerate`.

| Indicator | 0 | 10 | 25 | 50 (A) | 100 (B) | Threshold of degeneration and the trivial rule | Meaning |
|---|---:|---:|---:|---:|---:|---|---|
| Subject accuracy of the panel, right of 4 | 2 | 2 | **1** | **1** | 2 | 2 of 4; "always plus" gives 2 | On average without changes, but **degenerate** and hides a change of the composition |
| Retention, right of 2 training ones | 1 | 1 | 1 | 1 | **2** | 1 of 2; "always plus" gives 1 | **A gain: the row "4-9" is learned.** At the hundredth point it is NOT degenerate |
| Generalisation, right of 2 examination ones | 1 | 1 | **0** | **0** | **0** | 1 of 2; "always plus" gives 1 | **A deterioration: a right answer is lost.** Degenerate |

**The average deceives.** At zero and at a hundred it equals 2 of 4, but at zero this is
"training 1 and examination 2", and at a hundred "training 1 and training 2". One
right answer is acquired, another is lost. Had the executor looked only at the average,
it would have reported "nothing changed", and this would have been **a lie with a right number**.

| Row | Prompt | Reference | At zero | At a hundred | What happened |
|---|---|---|---|---|---|
| Training 1 | `C# result sign: 9-4 =` | plus | plus (right) | plus (right) | holds, the gap grew from 1.861 to 2.247 |
| Training 2 | `C# result sign: 4-9 =` | minus | plus (wrong) | **minus (right)** | **acquired**: the gap flipped from +0.198 to −0.165 |
| Examination 1 | `C# result sign: 8-3 =` | plus | minus (wrong) | a fragment of a byte | was wrong, became wrong in another way |
| Examination 2 | `C# result sign: 3-8 =` | minus | minus (right) | **a fragment of a byte** | **lost** |

"A fragment of a byte" is the identifier 182: a single byte of an unfinished
multi-byte sequence, by itself it does not form a readable character.

## The mechanism: how the training spoiled an examination answer

The row "9-4" teaches the model to prefer "plus" and to reject "minus"; the row "4-9" is
the other way round. Both are presented at each update, so **each of the two signs
is rejected somewhere**, and the training pushes both down wherever it cannot distinguish them.
The examination prompts do not take part in the training:

| Logit on examination 2 ("3-8 =") | 0 | 10 | 25 | 50 | 100 | Change |
|---|---:|---:|---:|---:|---:|---:|
| "plus" (43) | 3.8133 | — | — | — | 3.0802 | **−0.7331** |
| "minus" (45, the right one) | 4.1994 | 4.1789 | 4.1267 | — | 3.7989 | **−0.4005** |
| the fragment of a byte (182) | 4.0673 | 4.0906 | 4.1366 | 4.1993 | 4.2586 | **+0.1913** |

Both named signs fall, the fragment of a byte **grows monotonically**: it does not take part
in any pair and is not pushed down by anything. Between the eleventh and the twenty-fifth
update it overtakes the right "minus". On examination 1 it is the same: "plus" −0.7104,
"minus" −0.3964, the fragment of a byte **+0.2491**.

**This is the substantive answer about the sufficiency of the budget.** The boundary does not run
between "few" and "many" steps but along three axes that cross at different points:
between the 11th and the 25th update an examination answer breaks; by 50 the goal
of the preferences passes the threshold; between 51 and 100 a training row is learned.

## The training goal really improved

| Indicator | 0 | 10 | 25 | 50 | 100 |
|---|---:|---:|---:|---:|---:|
| Loss (the scoring path, the product calculation) | 0.6931472 | 0.6918392 | 0.6888679 | 0.6838322 | 0.6745932 |
| Loss (the training path, with the density of the vector) | 0.7509095 | 0.7494924 | 0.7462736 | 0.7408183 | 0.7308093 |
| Preference margin | 0 | 0.0026177 | 0.0081652 | 0.0187175 | 0.0374592 |
| Correctness of the pair | 0 | 1 | 1 | 1 | 1 |

The decrease over a hundred updates: **0.0185541** on the scoring path and **0.0201002** on
the training path, almost linearly (the first fifty 0.0100912, the second 0.0100090). These
numbers were computed by **product** code: the public `EvaluateMany`
(`11.DPO/DpoTrainer.cs`, lines 850–894), which does not require a permission.

## The price of the budget

| What we count | A, 50 updates | B, 100 | Additional payment for the second fifty |
|---|---:|---:|---:|
| Time of the training | 2484.26 ms | 3852.15 ms | **+1367.89 ms, +55.1 %** |
| Tokens of the training | 8 800 | 17 600 | +8 800 |
| Step of the updater | 450 | 500 | +50 |
| Decrease of the loss | 0.0100912 | 0.0201002 | +0.0100090 |
| Preference margin | 0.0187175 | 0.0374592 | +0.0187417 |
| Accuracy, right of 4 | 1 | 2 | **+1** |
| Generalisation, right of 2 | 0 | 0 | 0 |

The second fifty bought one learned training row and **did not return**
the examination ones: by the fiftieth they were already lost. The whole run took 8.02 s, the peak
of the working set is 64 638 976 bytes, 2 128 599 312 bytes were allocated in all, for the training
1 820 881 744. Layers 1, trainable tensors 4, values 896. The levels of the architectural
hierarchy are **not applicable:** the unit is a neural one.

## The budget matched the assigned one exactly

Updates 100 of 100; pair presentations 200 of 200; forward passes of the training 800 with
a limit of 800; backward ones 400 with a limit of 400; greedy generations 20 of 20; scoring
passes 20 of 20; calls of the updater 100; the step 400 → 500.

**Beyond the budget there are 88 forward passes,** named at once: 48 for the product scoring
of the training goal and 40 for the reconciliation of the copy with the product; not one changes the weights.
Separately, the repair pass: 20 forward passes, 0 calls of the updater, 0 updates.
The memory of the answers of the reference did not reduce the budget: with the public constructor it
is created with a capacity of zero (`11.DPO/DpoTrainer.cs`, line 433), hence exactly 800.

## The measuring instrument was checked on references BEFORE it was trusted

| What was checked | Reference | Result |
|---|---|---|
| Correctness of an answer, 9 cases | "plus"/"plus" is right; "minus", "plus-plus", empty, " plus", "plus-minus", "minus-plus", "equals" are not right | all 9 agreed; **a check by a search for a piece of text would have been wrong on 4 of 9** |
| Training goal, 6 cases with an analytical answer | with a zero margin 0.6931472 and the derivative −0.5; with ±1 0.3132617 and 1.3132617; with ±5 0.0067153 and 5.0067153; with +100 the tail cannot be distinguished from zero | all 6 within 1·10⁻⁶ |
| Logarithm of a probability, 2 cases | on the logits [0, ln2, 0] with a shift the answer is −ln2 = −0.6931472 | both agreed |
| Tokenization of the training rows with the vocabulary | a match with the material in all 22 identifiers | matched; 43 is "plus", 45 is "minus" |

## The training is real: in two independent ways, plus a third one

| Marker | Before | After the reading | After the training | Conclusion |
|---|---|---|---|---|
| Fingerprint of the trainable weights | `0f8cf5d3…` | without changes | `aa15a1d1…` | the training changes it, the reading does not |
| Moments of the updater and its step | `19a9d330…`, 400 | without changes | `a353f19f…`, 500 | the training changes them, the reading does not |
| State of randomness | `613915f7…` | restored after the reading | `3f27b719…` | the third marker |
| Frozen weights | `3f5828d2…` | without changes | `3f5828d2…` | **did not change over the run** |

Points with a change of the state from the reading: **0 of 5.** The reference at each point
matched the original one.

## What is closed in the product: measured and not read

The card assigns the path `11.DPO/DpoTrainer.cs::StepVector`; it requires a live
server permission, which an outside host has no way to get. This is measured in **two
independent ways.**

**By execution.** A real product trainer, built by the public
constructor (lines 419–443), refused on the call `StepVector` with the exception
`DpoMutationAdmissionException` with the code
`DPO_TRAINER_MUTATION_ADMISSION_CAPABILITY_REQUIRED`. The fingerprints of the weights and of the moments
before the refusal and after it matched: not one weight changed.

**By compilation.** The probe accessed seven links of the closed chain and got
exactly seven errors: the only factory of the server permission (`CS0117`),
`DpoTrainer.CreateForProjectLora` (`CS0117`), the recipient of the training
`DpoProjectLoraRecipient` (`CS0122`), `DpoExecutionProfile.Capture` (`CS0117`),
`DpoExactPairMaterial.CreateBatch` (`CS0117`),
`DpoMutationAdmissionCapability.Issue` (`CS0117`), an attempt to implement the internal
interface of the issuer of the permission (`CS0122`).

The hundredth experiment honestly recorded that it had established the inaccessibility only by reading
the code, "no compilation attempt with a substitution was made". **That weakness is closed
here.**

**What it was trained with.** With a copy of the **sequence of the calls** of the product step (lines
941–1074) in the file `src/DpoStepCopy.cs`, where the source file and the lines
are named for each piece. **This is called a copy.** Only the sequence is copied: the forward
pass is the product one (`03.TransformerModel/LlmModel.cs::Forward`), the backward one
is the product one (`00.TensorCore/Core/Tensor.cs::Backward`), the updater of the weights
is the product one (`04.TrainingLoop/Optimizers/AdamW.cs::Step`, line 57), the preparation
of exact pairs with exact masks of the answer is the product one
(`18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs`, lines 14–21,
explicitly declared "for limited experimental runs").

**The copy is calibrated byte for byte.** At all five points the unscaled loss
of the copy matched the product one: 0.6931472 — 0.69183916 — 0.6888679 — 0.6838322 —
0.67459315. The rewards of the sides, the margin and the correctness of the pair matched too.

## The analysis of the misses of the prediction down to the mechanism

The prediction is written before the first build and before the first access to the trained
state, 26 items. **15 were confirmed completely, 5 with a clarification of the mechanism, 4
missed, 2 remained not measured.**

### The first miss: the density of the training vector

An empty training vector and a density of one were predicted. **This is not right.** The product
preparer gives out a vector 60 slots long, 5 nonzero, the density is
`1 + 5/60 = 1,0833334` (lines 1290–1296). The weight of a pair in the training path is not 0.5 but
0.5416667; the multiplier in the backward pass is not ±0.025 but ±0.0270833.

**This is checked in a second independent way.** The first: the field of the density in the raw data
equals 1.0833334. The second: the ratio of the loss of the training path to the loss of the scoring
0.75090945 / 0.6931472 = 1.0833334: the same density from completely different numbers.
The third, a side one: the unscaled loss of the copy matched the product one
byte for byte at all five points, that is, the divergence is explained entirely
by the density.

**How this is useful to the product.** The loss of the training path and the loss of the scoring path are **not
directly comparable:** the first carries the density of the training vector, the second does not.
The unscaled one must be compared. The product knows this: next to it in the code there is
an explanation that the unscaled sum exists exactly so that the threshold of the stopping
guard does not depend on the density of the data. But a reader who takes the ordinary loss
of a training step and compares it with the loss of the scoring will see a difference of 8.3 % and
take it for a deterioration.

### The second miss, the main one: a subject answer changed

It was predicted that none of the four answers would change anywhere, that retention
would stay 1 of 2 and generalization 1 of 2 everywhere and that arms A and B would give the same
answers. **All four statements are wrong.** Two answers changed: the training row "4-9"
became right, the exam row "3-8" became wrong; arm A gives 1 of 4, arm B
gives 2 of 4.

**Verified by a second independent method, a repair.** A ban on the identifiers
that do not form a whole character returns the right "minus" at points 25 and 50, and
generalization is 1 of 2 again. This proves that the deterioration is caused precisely by the fragment
of a byte and not by a change of the order between "plus" and "minus".

**Why a miss is more useful than a hit.** Had the executor stopped at "nothing
will change", it would have reported the same as experiment 100, and the number 2 of 4 would have
confirmed it. It would have seen neither the gain nor the loss. The experiment showed that "the average
indicator did not change" and "nothing changed" are **different statements**.

### A clarification of the mechanism: the acceleration of the training step

It was predicted that the **first** moment inherited from step 400 pulls the first steps in
the old direction with a decay of 0.9 to the power of the step. The phenomenon was confirmed,
**the mechanism is clarified:** the growth of the margin per update accelerates from 0.000101 to
approximately 0.000394 and reaches a plateau in ~40 steps: this is the memory of the **second**
moment (at 0.95 the characteristic time is 20 steps) and not of the first one (at 0.9 it is 10
steps).

**Verified by a second independent method, from the bytes of the weights,** without using the loss or
the margin:

| Interval | Mean shift of a coordinate per update | Share of the limit step |
|---|---:|---:|
| 0 → 10 | 4,543·10⁻⁶ | **0,454** |
| 10 → 25 | 7,331·10⁻⁶ | 0,733 |
| 25 → 50 | 8,213·10⁻⁶ | 0,821 |
| 50 → 100 | 8,301·10⁻⁶ | **0,830** |

The first ten updates moved the weights by less than half of a full step.
The accumulated shift of a coordinate is 7.757·10⁻⁴; the order 1·10⁻³ was predicted,
a hit in order of magnitude, overestimated by 22 %. A plateau at 0.830 and not at one
means that the sign of the gradient of a coordinate is not ideally constant.

## The correction of what was found and a repeated measurement from two sides

**Found:** on the exam rows the top place is taken by identifier 182,
a single byte of an unfinished sequence that is absent from every training
pair.

**The repair:** admit to the answer only identifiers that form a whole character.
The rule is written in **two independent formulations,** and their agreement is measured:
by the range (below 0x80) and by a round trip through the product vocabulary
(encoding the decoded text gives the same single identifier). **Divergences
over all 256 identifiers: zero;** 128 are admitted. The pass only reads the
snapshots: 20 forward passes, 0 calls of the updater, 0 updates.

**The side "catches what is needed".** Of the 20 rows that were read, in 6 the top one turned out to be
an identifier that does not form a character. The repair turned **2** into right ones:
exam 2 at points 25 and 50; generalization there returned from 0 of 2 to 1 of 2.

**The side "does not break what is legitimate", byte for byte.** In the other 14 rows the top
identifier was legitimate. The repair chose **the same identifier and the same byte
of the logit in all 14; 0 divergences.**

**The limit of the repair itself, measured.** At the hundredth point the repair does **not** return
the right answer: having excluded the fragment of a byte, it takes identifier 42, the asterisk,
a legitimate character but a wrong answer. By the hundredth update "minus" had sunk below
the asterisk: the damage went deeper than the fragment of a byte. **The repair cures at 25 and 50 and
does not cure at 100.**

## An edit of the product sources during the experiment

**This is said directly.** A parallel transfer edited two files that had been promised to stay
untouched and that belong to the measured set:
`01.Tokenizer/BpeTokenizer.cs` (the vocabulary, +2 909 bytes) and
`09.Inference/TextGenerator.cs` (the generator, +2 537 bytes). The edit happened
**after** the main run: the run ended at 04:14:36, the generator was edited at
04:28:08, the vocabulary at 04:28:25.

The main run is not affected: the inventory taken right after the run gave **0** product
divergences from the pre-build one.

The influence is **measured, not assumed.** The first pass of the repair was built **before**
the edit, the second one **after** it; both compute the same thing from the same snapshots of the weights.
21 numbers were compared, **0 changed.** This proves that the edit of the vocabulary did not
change a single measured number on these inputs. About the generator it proves
nothing: the pass of the repair does not call the generator.

About the two files from the coordination warning, in numbers: the renamed
feature and threshold have **0** occurrences in the projects that are built into this host;
references to the type of the trainable neighbour memory with a word boundary: **0**. The contract
of the features occurs 3 times, all three in
`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`, a file that this
path does not call.

## What is NOT proved by this

- It is not proven that a hundred updates are few or many in a general sense: only about
  the learning rate of one hundred-thousandth, this start, this pair of training rows and this topic.
- It is not proven that continued preference training worsens generalization in general:
  two exam rows on one template of the prompt were measured. This is **not a
  held-out sample**.
- It is not proven that the repair gives the right answer: it is measured that it returns it
  on 2 rows of the 6 damaged ones and does **not** return it at the hundredth point.
- It is not proven that the edit of the text generator is safe for this measurement:
  the influence is **not measured.**
- It is not proven that the copy of the step is identical to the product one: it is proven that it gives
  byte for byte the same numbers of the training goal as the product scoring, at five points.
  The publication of snapshots, the reservation of a name and the rollback of the transaction of the product step
  are not reproduced by the copy at all.
- The cause of the plateau at 0.830 instead of one is not proven: one run of one
  trajectory.
- Nothing was checked about the product tests, the build of the solution and the publication.
- There was **no** independent check by another executor.

The separation of honesty: **"not executed"** (a real zero): weight updates
over all the readings 0; calls of the updater in the repair pass 0; hits in the memory of
the reference 0; git commands 0; the product `StepVector` did not change a single weight.
**"Not measured"** (there is no number at all): the bias corrections of the moments; the separate
contribution of the weight decay; the influence of the edit of the generator; the behaviour at other learning
rates; the uniformity of the repair on a long sequence.

## Candidates for a change of the product

The decision is the owner's; the main code is not changed automatically.

1. **`09.Inference/Sampler.cs` and the path of reading the answer: the admission of unfinished
   multi-byte sequences.** Candidate: when one token of the answer is
   read, limit the choice to identifiers that encode back into themselves.
   The proof of the need: 6 rows of 20 with an invalid top, 2 get corrected, and on
   14 legitimate rows the edit changes nothing, byte for byte. Experiment 100 had already noted
   the same byte 182 as the second candidate: the gap is reproduced in two independent
   experiments.
2. **`11.DPO/DpoTrainer.cs`, the training goal (lines 1010–1037).** Measured: the pair
   "preferred against rejected" governs only the relative order
   of the two named answers and **does nothing to hold the third, unnamed one**. This is the direct
   cause of the loss of the right exam answer. Candidate: a separate experiment about an
   anchor of the absolute mass.
3. **`11.DPO/DpoTrainer.cs`, the difference of the two losses (lines 1028–1032 and 886–889).**
   The loss of the training path carries the density of the training vector, the scoring loss
   does not. Candidate: print both quantities side by side in the receipt of the step with an explicit label.
4. **The availability of the product training step for experiments.** An external host cannot
   obtain a server permission: seven links are closed, which is measured by the
   compiler. Candidate: open a narrow path of issue for the hosts of experiments or
   add them to the friend assemblies. Without it every experiment about continued preference training
   will be forced to copy the sequence of calls.
5. **The shared trained start.** It holds a description of the vocabulary and not a loadable artifact;
   the candidate is the same as in experiment 100.

## A check of the numbers of experiment 100 against the live code

**13** statements of the predecessor were checked, and **not a single divergence was
found**: the substitution of the sampler is closed; the fingerprints of the generator `0438819a…` and
of the vocabulary `6cb6cc3e…` matched byte for byte; the fingerprint of the vocabulary artifact;
the fingerprint of the weights of the start; the step of the moments 400 and 4 records; 896 trainable values in 4
tensors, confirmed by an independent calculation; both decreases of the loss of experiment 100
(0.004269 and 0.005128); "plus" on exam 1 is only the fourth, which was confirmed;
two right of four before training, and the composition by rows matched too; **the distribution
of the admissions 35, 35, 30, 22, 13, 5, 0, 0 is reproduced by an independent analytical
enumeration of combinations**, all eight numbers exactly; and its conclusion "training did not change
a single answer" agrees: its dose gave approximately 13 % of the needed gap.

## This experiment's own defects, found and repaired

1. **A carriage return in the raw data.** Six text files received byte
   thirteen: three receipts one each, three logs 27, 28 and 97. It was found
   **by a direct count of byte thirteen** and not by a search pattern. Repaired;
   it is proven that only the line ends changed: the fingerprint of the normalized file
   matched the fingerprint of the original from which only the bytes thirteen are cut out, for
   all six. In the entry script the writing is switched to writing line feeds
   only; after the edit the script was parsed by the parser: 0 errors.
2. **The experiment's own instrument for measuring inaccessibility undercounted.** The first probe gave one
   distinguishable error instead of seven: the probe of the forgery stood in one block with
   the others, and its error at the level of the type cut off the binding of the members of the same
   class. **From the first run one could have decided by mistake that the internal
   factories are accessible.** Repaired by separating the flags and by two separate
   builds; the first measurement is kept as it is, the corrected one lies next to it.

## The inventory of fingerprints and the integrity

| Inventory | When | Files | Divergences |
|---|---|---:|---|
| the first | before the coordination warning | 73 | — |
| the second | right after the warning | 73 | **0 from the first** |
| the final pre-build one | immediately before the first build | 79 | 0 in the product ones |
| right after the run | before the edit by the transfer | 79 | **0 in the product ones** |
| after the passes of the repair and the probe | the end of the work | 79 | 2 product files, edited by the transfer after the run |

Of its own 6 files, 5 changed, for each the reason is named, and none of them changes
the measured numbers. **Not a single Git command was run.**

## The reading of the mandatory files: by number and by criterion

The project instructions: **4373 of 4373 lines, in full**, compared by the first and the
last lines and by the full list of all 73 headings. "Generated code
review": **859 of 859, in full**. "Output readability": **1013 of
1013, in full**. The mandatory dictionary of human communication: **46 of 46,
in full**. "Plan review": 52 of 4273 (the sections about the two states of acceptance
of a trained unit). "Planning session startup": 40 of 2372 (the honesty of
statements: the claimed count against the number of independent pieces of evidence).
"Architect behaviour": 42 of 1967 (a pseudo-trainable mechanism and overclaiming).
The agent rules: 185 lines of the operational index of 8705.

**The five named skills were not read in full:** 2 of 5 in full, the other 3
in sections, **2006 of 10 484 lines, that is, 19.1 %**. The criterion: in full those two
that fit into the window together with the work and directly govern the result; of the three
large ones only the sections that directly govern the statements of this experiment, plus
the full list of the headings of each, so that it is known what exactly was not
read. A partial reading is not passed off as a full one.

**A separate finding about the rules themselves,** which continues the finding of experiment 100.
A search in the three large skills for a rule about the threshold of degeneration and the trivial rule:
**zero matches**; the requirement comes from the architect and the execution contract, not from
the skills. The second one, and it is more important: the skill of accepting a trained capability lists
a checkpoint, numbers on a held-out sample, an ablation, a fresh load and a
continuation of training, but **there is no requirement to measure the answers that are not named in
the training**, and that is exactly where the damage of this experiment hid. Both gaps are worth
closing in the skills.

## The personal check of the architect

The numbers are accepted on the basis of the raw files and not of the executor's packet.

`status.json`: a hundred real updates, the step of the updater 400 → 500, 800 forward and
400 backward passes of training; the accuracy 2 → 1 → 2 of four; the field "at least one
subject answer changed" is **true**; the decrease of the loss 0.0201002; **the product
training step refused without a permission** with a named code; and the field "the copy
is calibrated against the product" is **false**, that is, the executor did not pass the copy off as
a checked one where there was nothing to check it with.

`metrics.json`: every indicator of correctness has the fields of the threshold of degeneration,
of the trivial rule and of the degeneracy flag; for the average indicator the flag of
degeneracy is true, and next to it is written that it hides the change of the composition.

I note separately what makes this experiment the strongest in the series. The executor **closed
a weakness of its predecessor**: experiment 100 established that the substitution is closed off only
by reading the code, while experiment 101 proved it **by compilation**: seven probes, seven exact
error codes. It **checked thirteen numbers of the predecessor and found zero
divergences**, including an independent reproduction of the distribution of the admissions
by an analytical enumeration. It **found two of its own defects itself**, and the second is especially
valuable: its own instrument for measuring inaccessibility undercounted, and from the first run
one could have decided that the closed factories are accessible; that is, it caught a false
result that would have been **advantageous** to it. And it **refused to believe the average
indicator**: two of four before and two of four after hid the gain
of one answer and the loss of another, and exactly this, and not the number, became the main
result.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
