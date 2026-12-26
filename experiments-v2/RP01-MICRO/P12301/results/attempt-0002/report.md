# P123-PRIMARY-01: the bridge delivered the geometry, and the trained critic stopped answering one and the same thing

Domain (the subject topic of the training): the development of interfaces, the structure and the placement of elements
(the check profile D13 "Figma → HTML/CSS: the structure and the placement of elements").
Executor: Opus 5, the default session mode, without an override of the model and the effort.
Checker: **the check was not performed**; an independent checker was not launched in this attempt;
everything below is checked by the executor itself and by machine controls inside the experiment.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**; the unit is the live block of the memory of nearest examples
`AgentInfrastructure.Logical.KnnLogicalUnit<Scene, PassBlock>`; the raw before/after:
there is no cold memory in this passport, therefore "before" is the qualification reading of the lessons
back from the trained memory (4 of 4, the confidence 1.0 on every row,
`04-qualification-rows.json`), and "after" is the answers on the shifted panel
(`06-arm-rows.json`).
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**, for the indicator "the match of the answer
of the critic with an independent area meter on a panel of 4 scenes".

Sources: the passport is card `P123-design-conversion-critic-evidence.md`, the upper section
"The current task for the executor, 3 November 2026" and the section "P123-PRIMARY-01"; the raw data are
this directory; the command is `pwsh -NoProfile -File .../P12301/Run-Experiment.ps1`.
The trainings that took place are separated from the error of saving: trainings 2 of 2 assigned in each
attempt, they took place in attempt 1 too, where the report metacheck failed.
There are no unknown quantities; there are no arms left undone.

## What was changed

The single factor is **the bridge between the scene of the layout and the trained critic**.

- The source code of the teacher and the memory: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`,
  the methods `Train` and `ExecuteAsync`. The fingerprint of the live file at the moment of the experiment is
  `3dfc1e9f40f0800e6cb8b431efc1609dbce1d08a9fc35d1e8a5ea298b2b5d70a`, 28,052 bytes.
- The historical scaffold critic, a separate diagnostic:
  `44.DesignConversionDomain/DesignConversionTrainedUnits.cs`,
  `DesignConversionRuntimeScaffoldCriticUnit.ExecuteAsync` and
  `BuildVerdictFromInputEvidence`. The fingerprint is
  `a542b4c02d187ea5334d5ce47fb4fb798e27a469dd53aee92dc186e957c54ca7`, 23,335 bytes.
- Both are called **directly from the live product projects** by the references
  `ProjectReference` to `21.AgentInfrastructure` and `44.DesignConversionDomain`. A copy
  of the sources was not carried over into the node of the experiment: the card names the path with the word "native" and gives
  the exact addresses of the methods, and a direct call of the live product is stronger than a copy. The product code and
  the product tests are not changed by a single byte.

Where a lesson writes the skill and who reads it: the lesson is put into the memory of nearest examples
(the word-piece vocabulary `01.Tokenizer:BpeTokenizer` plus the neighbour index
`06.VectorSearch:HnswIndex`), and it is read by the ordinary answerer of the same block,
`ExecuteAsync`. The features that reach the memory are built by an invariant translator:
the relative shift of the overlay horizontally and vertically, the ratio of its width to the width
of the button, the ratio of the heights and the difference of the depth layers. The labels and the flag of an overlap **do not enter**
the input of the predictor.

- **A is the state before the repair**: the bridge throws out the actual geometry of the scene and always
  gives the memory one canonical scene "the overlay is far to the side" (lesson row t3).
- **B is the state after the repair**: the bridge gives the actual relative rectangles.
- The fields of the quality check in A and B are **the same row by row**: the score 0.9, "passed" = yes.
  Therefore the substitution of the input is not noticeable from outside, and the arms can be told apart only by what
  the memory really answered.
- **C is the control of sensitivity**: the same bridge as in B, but the memory is trained with **completely
  inverted labels**. If the answers of C matched B, a hard-wired rule of
  geometry would be answering and not the learned state.

## What it was checked on

The lessons (4 scenes, the button (0, 0, 100, 40) on layer 1, the overlay on layer 2):

| lesson | overlay | label of the lesson |
|---|---|---|
| t1 | (0, 0, 100, 40) | Block |
| t2 | (10, 0, 80, 40) | Block |
| t3 | (120, 0, 100, 40) | Pass |
| t4 | (−120, 0, 100, 40) | Pass |

The exam e1…e4 shifts **both** rectangles by (+200, +300), the labels are unchanged. This is a check of
independence from the position on the canvas and not new families of scenes.

The independent meter (the reference) is a separate pure function: the overlay above the button by the layer
and a share of the intersection area to the area of the button ≥ 0.5 mean "Block". It is called **only
after** the answer of the memory and does not get into the input of the predictor. The calibration of the meter passed on
the lessons, on the shifted exam and on two negative probes: a shift of the overlay by 400
flips the answer, a non-numeric coordinate is rejected before the comparison
(`P123-ORACLE-CALIBRATION` = PASS, accesses to the model 0).

The initial state: the trained memory S0 (4 lessons, the real labels) and the trained memory SC
(4 lessons, inverted labels); the number of neighbours 1, the size of the vector 64, the threshold of ordering a lesson 0.70,
exactly as in the passport. The fingerprint of the training set of features is one and the same for both memories
(`22711054d29ca5bb…`), the fingerprints of the manifests differ (`ab0a5655aa7bf7…` against
`12edf82999c5ed…`): factor C changes the content of the learned state and not its volume.

The budget, the assigned and the actual one, separately:

| expense | assigned | in fact in attempt 2 | in fact over both attempts |
|---|---:|---:|---:|
| trainings of the live block | 2 | 2 | 4 |
| presentations of lessons | 8 | 8 | 16 |
| questions to the memory | 16 | 16 | 32 |
| calls of the scaffold critic | 2 | 2 | 4 |
| warm-ups, repetitions, extra operations | 0 | 0 | 0 |

Inside every attempt the budget of the passport is kept exactly. The second attempt is the price of a defect
of the implementation of the report metacheck, described below; its expense is named separately and is not silently
included in the main result. There was no rendering, browser, inference from an image and neural
training: the passport did not assign them.

## What came out

The main table. "Before the repair" and "after the repair" are arms A and B on one and the same memory
S0, one panel and one meter.

| Indicator, unit and area | before the repair (A) | after the repair (B) | control (C) | Change and meaning |
|---|---:|---:|---:|---|
| match with the meter, share of a panel of 4 scenes | 0.50 | **1.00** | 0.00 | +0.50. The geometry reached the memory, and the answer stopped being one and the same |
| right rows of 4 | 2 | 4 | 0 | +2 rows |
| the answers are constant | yes, always "Pass" | no | no | A sits exactly at the threshold of degeneration |
| distinct inputs of the memory on 4 rows | 1 | 4 | 4 | bridge A physically delivers one scene instead of four |
| confidence of the answer on every row | 1.0 | 1.0 | 1.0 | hits in an exact record of the memory, there are no warnings |
| rows where C answers differently from B | not applicable | not applicable | 4 of 4 | the learned state really governs the answer |

Every actual answer and the reference of the short panel:

| scene | the input that reached the memory | A | B | C | reference | share of the intersection |
|---|---|---|---|---|---|---:|
| e1 | A: "dx 120 dy 0 wr 1 hr 1 zd 1"; B and C: "dx 0 dy 0 wr 1 hr 1 zd 1" | Pass | Block | Pass | Block | 1.000 |
| e2 | A: the same canonical one; B and C: "dx 10 dy 0 wr 0.8 hr 1 zd 1" | Pass | Block | Pass | Block | 0.800 |
| e3 | A: the same canonical one; B and C: "dx 120 dy 0 wr 1 hr 1 zd 1" | Pass | Pass | Block | Pass | 0.000 |
| e4 | A: the same canonical one; B and C: "dx -120 dy 0 wr 1 hr 1 zd 1" | Pass | Pass | Block | Pass | 0.000 |

The qualification of the memory before the arms: the lessons asked back of the same memory are returned rightly,
4 of 4 with the confidence 1.0: the memory is nonempty, and the ordinary answerer reads it.

The historical scaffold critic, 2 calls, there is no geometry in its input contract: given
"passed = yes" it returned "passed = yes" with the score 0.9; given "no" it returned "no" with the
same score 0.9. Both times it marked itself with the warnings
`RUNTIME_SCAFFOLD_NOT_LEARNED_CRITIC` and
`QA_DATA_IS_INPUT_EVIDENCE_NOT_HIDDEN_LEARNED_OUTPUT`. This confirms: it puts together
the given fields of the quality check and is not a geometric critic.

The cost of the real training transition and of the run (attempt 2, one launch, the resolution of
the measuring instrument is milliseconds):

| measurement | value |
|---|---:|
| training of the memory with the real labels | 92.710 ms, 272,328 bytes allocated |
| training of the memory with inverted labels | 0.428 ms, 86,032 bytes allocated |
| arm A, 4 questions | 0.481 ms |
| arm B, 4 questions | 0.452 ms |
| arm C, 4 questions | 0.396 ms |
| two calls of the scaffold critic | 31.213 ms |
| all controls without the model | 13.340 ms |
| the whole program | 478.143 ms; the peak of the working set 42,119,168 bytes; the processor time 468.750 ms |

The difference of time of the two trainings (92.710 against 0.428 ms) is an observation and not an established
cause: this is one launch, and the first training carries the warm-up of the code and the first assembling of the vocabulary
of word pieces. Causality was not measured here. The layers of the model and the levels of units: there are no neural
layers and there are no trainable parameters, **not applicable** by the construction of this unit, it is
a memory of nearest examples; the level of the hierarchy is one and the same before and after, `ILogicalUnit`,
the executed depth 1.

## The gains and the deteriorations

The gain, measured and useful: the match of the trained critic with the independent meter
grew from 0.50 to 1.00 on the assigned panel with unchanged fields of the quality check, and
the constancy of the answer disappeared. This is a success on the axis "match with the area meter" in the topic
"the structure and the placement of interface elements".

The deteriorations and the price, right next to the gain:

- arm A sits **exactly at the threshold of degeneration**: a constant answerer takes 2 of 4 of the panel,
  that is, 0.50. Its 0.50 is not called an improvement in any form: it is the level of the answer
  "always pass";
- arm C gives 0.00, that is, a completely inverted answer. This is the expected price of the control and
  not a breakage: this is exactly how it is proven that the learned state is answering;
- the second attempt of the experiment cost 2 more trainings, 8 presentations, 16 questions to the memory and
  2 scaffold calls: this is the price of a defect of the implementation of the report metacheck, not the price of the factor;
- the accuracy of the scaffold critic as a geometric one did not improve and could not: there is no geometry in its
  input contract. Its repair was not made by this experiment and is not permitted.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** With the same fields of the quality check the bridge determines what
physically reaches the trained critic; with a substituted input the critic answers one and the same thing
on any scene, and with the actual relative rectangles its answer matches
the independent area meter on all 4 rows. The learned state really governs
the answer: the inverted labels flipped 4 answers of 4.

**What the measurement does NOT prove: the main limit.** The exam shifts **both**
rectangles, therefore the relative features of the exam **match byte for byte** the
features of the lessons: in all 12 rows of the arms the field "the input matched a lesson" equals "yes" with
an indication of the exact row of the lesson. So the 1.00 of arm B is a hit in an exact record of the memory
on an invariant representation. Proven: the geometry reaches the consumer, and the answer does not
depend on the place on the canvas. **Not proven**: generalization to unseen families of geometry,
pixel vision, a check of the cursor hitting in a browser and any quality of the markup
at all. The card named this limit in advance, and the measurement confirmed it and did not move it.
The constructed expected set of evidence is not a critic that has seen an image.

**The honesty of the measuring instrument is checked separately, without accesses to the model** (all four
mandatory records show a difference of calls of 0):

- a substitution of a saved answer: for the already recorded overlapped scene e1 the learned "Block"
  is replaced by "Pass" with the same structure, number of fields and a correct fingerprint of the input.
  **The same working comparison function** rejected the answer and named the cause: «ответ памяти „Pass“ разошёлся с эталоном „Block“ при доле пересечения 1.000»
  ("the answer of the memory 'Pass' diverged from the reference 'Block' at intersection share 1.000"). The original reference was not
  changed in the process;
- a deletion of a mandatory record of the meter: **the same working aggregator** on the full set
  gives ACCEPTED, and on the set without this record REFUSED with an indication of
  `P123-ORACLE-CALIBRATION` as the blocking one. That is, an absent mandatory control
  flips the result and does not pass silently;
- a separate metacheck of the saved receipts reads 14 mandatory blocks **from disk**
  after the writing, by its own input. Empty blocks 0 of 15, leaks of tuples 0.

**A defect of the implementation, found and corrected in this same attempt.** In attempt 1 the report
metacheck required at its input its own result file `14-finalizer.json`, which
did not exist yet at the moment of its work, that is, exactly the self-confirmation inside its own
input that the passport forbids. The machine refused honestly: the acceptance of the arms was ACCEPTED, but
the overall result became `TECHNICAL_ACCEPTANCE_REFUSED` with code 6. The numbers of the arms in attempt 1 are the same
(A = 0.50, B = 1.00, C = 0.00), that is, the result was reproduced on two independent
runs. The correction: the input of the metacheck is the mandatory blocks **without its own
result**; the full list of 15 blocks is checked later, in the terminal receipt.
The raw data of attempt 1 are kept as they are.

**The state is derived from an observation and not from a constant.** The terminal result is assembled from
the composition of the completed stages (19 of 19), the result of the aggregator (ACCEPTED), the result of the metacheck
(PASS) and the number of empty mandatory blocks (0); the runner separately reads the return code of the process
(0) and the parsed receipt. There is no hard-coded terminal state in the code.

**The exact candidate for a transfer, for the decision of the owner.** The source method that this experiment
measured as a limit: `44.DesignConversionDomain/DesignConversionTrainedUnits.cs`,
`DesignConversionRuntimeScaffoldCriticUnit.BuildVerdictFromInputEvidence` (lines 70–102):
it takes `verdicts.Min(v => v.Score)` and `verdicts.All(v => v.Passed)` and reads nothing
more, therefore the geometry does not reach it by the construction of the input contract. The proposed
change: extend `DesignConversionCriticUnitInput` by a field of the relative geometry
of the elements and connect the trained `KnnLogicalUnit<Scene, PassBlock>` as a separate
geometric consumer next to the scaffold aggregator, keeping its own
warnings `RUNTIME_SCAFFOLD_NOT_LEARNED_CRITIC` and
`QA_DATA_IS_INPUT_EVIDENCE_NOT_HIDDEN_LEARNED_OUTPUT`. Before such a transfer a separate
experiment on **independent families of geometry** is needed, because generalization was not measured here.
The main code is not changed automatically: this is the decision of the owner. No new launches were made for the sake of
writing the report.
