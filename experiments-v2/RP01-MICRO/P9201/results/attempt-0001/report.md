# Experiment 92: a lesson from the memory of the order of actions reached the real factory of the flow

The passport `P92-PRIMARY-01`, the subcase `P92.1`, the check profile `D08`,
the sequence of actions. The card:
`docs/plans/replanning-possible-diffs/experimets/cards/P92-dpo-memory-flow-bridge.md`.
The host of the experiment: `experiments-v2/RP01-MICRO/P9201`, the attempt `attempt-0001`.
The subject matter of the training: orchestration, the order of actions "first check" or
"first do".
The outcome: completed, the build 61.5 s and the run 6.48 s with the exit code zero.
The training is valid for the named units: two native learners were trained,
the set of merges of the tokenizer on eight training inputs and the discrete memory of the module,
eight lessons in one call of the writer. There are zero neural updates, as the
passport intends, and the freezing of the encoder is **proved** by the match of the fingerprint of the snapshot
of the weights before and after the run, and of the fingerprint of the tokenizer too.
The hypothesis is confirmed on the availability of the trained memory to an ordinary consumer and is
**not confirmed** on the quality of the order of actions.
No independent check was performed.

## What was changed: exactly one factor

The factor: **whether the subject of the training of the module is passed to the factory of the flow.**

The live product code, `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`,
line 7317: if the subject is not passed, the factory puts in the name of the subphase:
`_unitDomainTag = string.IsNullOrWhiteSpace(unitDomainTag) ? subPhaseId : unitDomainTag;`.
The subphase here is "plan", and the subject of the trained module is "orchestration". The registry compares
the subject **strictly, without a normalisation** (`21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs`,
lines 269–279), therefore the trained module is not found and the flow silently goes into
the regular fallback path.

The measured classes of the product **were not copied**: the card requires a real
factory and a real flow obtained, therefore the host of the experiment refers to the project
of the training of abilities. Only the sequence of the calls of
the product is transferred as a copy, with the source stated: the mapping of the fields of a lesson (lines 3508–3516),
the call of the writer of the memory (977–983), the registration in the registry (1139–1147), the creation
of the factory (1081–1088).

## What it was checked on

The set is taken literally from the file of the sets: eight lessons (four "first check",
four "first do") and four exams (two and two). In each arm there are first
eight controls of the preservation of the memory, then four independent exams:
the preservation is checked right after the intervention, before any restoration.
The tokenizer saw only the eight training inputs; the right answers did not get into its training
and were not substituted into the answers of the arms.

The negative control of a cold start: the native training of the memory on an empty list
refused with a named code: there really is no trained instance before the training.

**Four probes of the registry without an execution of the flow** are the root of the defect in its pure form:
an empty registry for the subject "plan": not found; an empty one for "orchestration": not found;
**a registry with the trained module for the subject "plan": NOT FOUND**; the same registry for
"orchestration": found.

## What came out

| Indicator, unit, scope | Arm A (the fallback path) | Before the correction | After the correction | Threshold of degeneration |
|---|---:|---:|---:|---:|
| Type of the executed flow | the fallback one of nine nodes, 12 of 12 | the fallback one, 12 of 12 | the trained path of the memory, 12 of 12 | — |
| Module chosen | none | none | the trained one, 12 of 12 | — |
| Controls of the preservation of the memory | 0 of 8 | 0 of 8 | **5 of 8** | **4 of 8** |
| Independent exam | 0 of 4 | 0 of 4 | **3 of 4** | **2 of 4** |
| Constant answer | no | no | no, two different answers | — |
| Confidence | not given out | not given out | 0.86–0.94 | — |

The margin above the threshold of degeneration is **exactly one case** on both panels. In terms of
accuracy, this is a weak result, and it is named weak.

**The structure of the errors is not accidental, and this is measured.** After the cutting off of the endings and
the throwing out of a stop word the normaliser of roots gives bags of roots
that match in pairs: each input has a verbal twin with **the opposite** right
answer. Three pairs of four in the controls stuck together on one answer (so exactly
one right of two), one pair was divided; hence exactly 5 of 8. On the exam
one pair was divided rightly, the other stuck together; hence 3 of 4.

The resources: 2.48 s of its own time, 1.016 s of the processor, 33 230 520 bytes allocated,
the peak of the working set 51 470 336 bytes; the training of the memory 146.2 ms, the training
of the tokenizer 73.3 ms. One run, no causality of the differences in time is
established.

**The budget: plan and actual separately, the excess is named.** 20 calls to the encoder,
exactly the planned limit. 36 executions of the flow against the planned 24, 3 calls
of the factory against 2. The reason is named: the passport planned two arms, and the owner
separately required measuring before the correction and after it, therefore there are three arms.

## The prediction against the fact

The prediction is recorded in a separate file **before the first build** and was computed from the live
code. Of ten items eight hit exactly, one hit a named alternative,
one missed.

Exactly: the fallback path in arm A; the complete indistinguishability of the arm "before the correction" from
the fallback path; the trained path and the choice of the trained module after the correction;
the confidence of the exam below 0.99; the proved freezing; the whole budget; the refusal on
an empty list with exactly the named code; the four probes of the registry "no, no, no, yes".

**The miss:** 8 of 8 on the controls were predicted with a confidence of exactly 0.99, proceeding from
the idea that a literal repetition of a lesson gives its own example a score of one on the vector, on
the words and on the sample, that is, a sum of exactly 1.00. Actual: 5 of 8 and a maximum of 0.94.

**And the analysis of this miss gave the main finding of the experiment.** This is how a prediction must
work: it is valuable not because it comes true but because its failure points to
the place where the model of the mechanism is wrong.

## Three findings read in the code

**The first, the main one: the writer and the reader of the memory write and ask with different
text.** The writer puts into the index an embedding of the field "text" of a lesson
(`21.AgentInfrastructure/Logical/LlmIngredientLogicalUnits.cs`, line 152), and
the reader asks not with the original request but with its **canonical form**
(`DefaultLogicalCapabilityTrainer.cs`, lines 7397–7398), which appends to
the text a list of features and labels of the domain and of the stack
(`23.SemanticCompilerAdapter/SemanticTeachingPromptCompiler.cs`, lines 39–48).
In the product the gap is wider: the training text of a lesson is a long concatenation of the canonical form,
the result of the branch, the name of the subphase, the compressed form and sixty numbers of the training
vector (`21.AgentInfrastructure/Logical/LogicalCapabilityTrainingPreferenceProjector.cs`,
lines 117–131), and they ask with one canonical string. Therefore **a literal
repetition of a lesson in principle does not give an exact hit in the index**, neither in this
experiment nor in the product.

Why this explains the miss: the sample classifier inside the decision of the memory is
a pure function, and no word of the set is part of its list of actions, therefore
all the inputs get one class, and the summand of the sample equals one for all
the candidates. So only the vector and the words could distinguish the candidates. If
the index held an embedding of exactly the text with which they ask, the sum would be
1.00 and the confidence 0.99; the observed maximum of 0.94 corresponds to this.
**An honest limitation:** the mismatch of the texts is established **by a reading of the code**, and
the numbers of the confidence only agree with it; a direct probe (to record the name of the example
that won and the three summands) **was not performed**, because the card directly forbids
adding additional probes of closeness to this attempt.

**The second: the confidence is unfit as a guard for this ability.** The highest
confidence after the correction (0.94) went to **a wrong** answer, and
the lowest (0.86) to a right one. A threshold of the confidence on this path will cut off the right
answers earlier than the wrong ones.

**The third: an indicator in the metrics of the flow names things the wrong way round.** The flow of the trained
ability writes "the trained module is not chosen" and at the same time "the module of retrieval
is chosen" (`DefaultLogicalCapabilityTrainer.cs`, lines 7440–7444) when the module
is chosen. A person reading the first field will draw a false conclusion.

## The divergences in the card (I did not change the card)

The card refers to lines 7303 and 7312–7335, and in the working tree these are 7317 and
7331–7341. **The reconciliation settles the question:** in the snapshot named by the card line 7303 is
exactly the line that puts in the name of the subphase, that is, the card is **exact against
its own snapshot**, and the shift by fourteen lines appeared from later edits.
This resolution is better than declaring the card wrong.

The second: the card permits three files of the host, and the contract of execution additionally
permits a narrow copy of the native method being changed; here the contrast lives in the place
of the call, therefore three files were enough.

## The origin of the copy

The bytes of the working tree. The differences from the published head on the path being measured are
three files, and **not one influences what is measured**, which is checked line by line: in
the file of logical units the edits begin below the measured memory; in the factory
only explaining comments of the observer of convergence are changed, and the factory itself
did not change; **our own** refusal of the constructor at
a non-positive width of the building and checks of the path of the loading are added in the index of neighbours, and the index of this
experiment is built with a width of 32 and loads nothing. The source manifest is taken before the first
build and again after the run: not one source changed over the time of the experiment.

## The gains and the deteriorations

The gain is proved on one axis: the correction of **one argument** turns
"the trained memory is unavailable to an ordinary consumer" (0 of 12 choices of the module) into
"the memory is chosen and its own saved answer is returned" (12 of 12), and this
raises the accuracy from 0 of 8 and 0 of 4 to 5 of 8 and 3 of 4. The price: the arm before
the correction spends zero calls to the encoder, after the correction twelve;
this is the price of the memory working at all.

The deteriorations and weaknesses next to it: on three of the eight literal repetitions of a lesson the memory
returns **the opposite** order; the confidence in this case is high and not
connected with the rightness; the margin above the threshold of degeneration is one case.

## What this experiment does NOT prove

- **That the memory learned the concept of the order of actions.** Something else is proved: it literally
  keeps an answer and chooses the nearest example, and the verbal part of the choice is in principle
  blind to the order, because the bags of roots match in pairs with opposite
  answers.
- **That 5 of 8 and 3 of 4 will be reproduced.** The constructor of the model does not accept a seed
  of randomness, the weights of this run are random and are pinned only by the saved
  snapshot; a second initialisation may give other numbers. There were no repeated
  runs.
- **That the mismatch of the text of the writer and the reader is a proved reason of the errors
  of the choice.** This is a conclusion from a reading of the code that agrees with the numbers; a direct probe
  is forbidden by the card for this attempt.
- **That the correction is fit for the product.** One path of one profile is measured on
  twelve inputs; the product admission, the preference training, the projector of the passport
  and the live node of the application were not touched.
- **That the fallback path is bad.** It honestly worked through all twelve inputs and did not once
  pretend that it knows the order: zero of eight is an absence of an attempt
  to answer and not a wrong answer.
- **An independent check was not performed.**

## A defect of the host of the experiment itself, named by the executor

The captured output of the run lost the Russian letters: the child process wrote into
the redirected stream in the encoding of the console. All the numbers and conclusions are saved in the files
of the data, which are checked and contain clean Russian without damage. The exact mending for
the next host is named: one line that sets the encoding of the output. The executor did not make
an already paid attempt again for the sake of this: the contract forbids
issuing a run that took place again, and this is the right decision.

## The personal check of the architect

The numbers are accepted on the basis of the raw files: `comparison.json`: arm A and the arm before
the correction have zero of eight and zero of four at the thresholds **four of eight** and
**two of four**; after the correction five of eight and three of four, the answer is
not constant, two different answers, four probes of the registry; `status.json`: the outcome is
completed, eight lessons of the memory, zero neural updates.

I note separately what makes this experiment strong: its main finding grew
**out of the failure of its own prediction**, and the executor did not tailor an explanation
to the result but found in the code the reason why its model of the mechanism was
wrong. In the process the executor itself named the limit: the causality is established by a reading and not
by a probe, because a probe is forbidden by the card.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
