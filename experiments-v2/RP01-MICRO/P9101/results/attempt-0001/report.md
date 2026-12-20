# Experiment 91: the predictor was given back the same training set as the baseline of the comparison

The passport `P91-PRIMARY-01`, the subcase `P91.1`, the same training pairs for the baseline
of the comparison and for the predictor, the check profile `D02`, the structure and classification
of code in C#. The card: `docs/plans/replanning-possible-diffs/experimets/cards/P91-method-pair-split.md`.
The host of the experiment: `experiments-v2/RP01-MICRO/P9101`, the attempt `attempt-0001`.
The subject matter of the training: the recognition of the structure and of the roles in C#.
The outcome: completed, the exit code zero at the first attempt. The training is valid for
the named unit. The hypothesis is confirmed for the named measure.
No independent check **was performed**: this is a self-check of the executor.

## What the mechanism is and what was changed

The frequency baseline of the comparison learns on the first 80 % of **the pairs**. The predictor got
the first 80 % of **the methods** and guessed the pairs anew by this cut list,
by the rule "the same file and a neighbouring number". The two boundaries are counted from different
quantities, and this is the whole defect.

- The source of the defect: `35.ExperimentsV2/Experiments/E13MethodLevelKnn.cs`, the line
  71 — `knn.Train(allMethods.Take((int)(allMethods.Count * 0.8)).ToList())`;
  next to it, in lines 51–52, the baseline of the comparison takes `pairs.Take((int)(pairs.Count * 0.8))`.
- The restoration of the pairs by the list of methods: `12.SemanticCompiler/Prediction/MethodKnn.cs`,
  the method `MethodKnnPredictor.Train`, lines 231–242.
- The reader of what was learned: `Predict`, lines 295–308: the nearest neighbour by the measure
  of Jaccard over the set of shortened kinds of nodes of the parse tree, then a vote.

**Arm A** is the original code literally. **Arm B** is the only change of
the experimental copy: a mechanical seam of the acceptance of a ready list of pairs over the same
native storage. The algorithm of the answer, the measure of the distance, the number of neighbours, the vote
and the rule of the kind of a method did not change. The product code did not change.

## What it was checked on

The set is assembled literally by the templates of the passport: the first file is 2 methods (a return,
a loop), the second 5 loops, the third 4 guards. The pairs between files are excluded by the rule
of the neighbourhood.

Actually: 11 methods, 8 pairs inside the files, the boundary of the training is 6 pairs (this is also 8
methods). The examination is 2 pairs from the third file, the right answers are "guard, guard".

The initial state: both memories are empty. Neural updates, the state of
an optimiser and a generator of randomness are **not applicable**: the passport directly
excludes them for this mechanism, the calculation is deterministic. The parser is the native Roslyn
4.12.0, the same version as in the product project.

**The budget: the plan and the fact separately.** By the plan: 2 trainings of the predictor, 1
training of the baseline of the comparison, 4 answers, 2 decisions. Actually: 6 trainings
of the predictor, 4 trainings of the baseline of the comparison, 16 answers, 8 decisions, 0 neural
calls. What is beyond the plan is listed separately and is not included in the main result:
a cold questioning of an untrained memory (2 answers), for the columns "before"; a probe of
the constancy of the answer (2 trainings, 6 answers), a direct requirement of the owner and
a control assigned by the card; an ablation with five neighbours (2 trainings, 4
answers), which shows the limit of the conclusion. The baseline of the comparison is recounted inside
the copied order of the run in each arm, therefore there are 4 trainings of it and not 1;
the result is identical, this is a difference of the accounting.

The time: the build 44.86 s of 600, the run 1.85 s of 1200, the entrance 115.11 s of 1800.

## What came out

**The threshold of degeneration of this panel equals 1.0000.** The examination has one class: both
right answers are "guard", therefore the constant answer "guard" gives exactly
1.0000. This is said **before** the run, in the recorded prediction, and not after
the result.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Accuracy on the examination, of 2 (the threshold of degeneration **1.0000**) | 0.0000 | 0.0000 | 0.0000 | **1.0000** | The growth equals the threshold, therefore by itself it does not distinguish the correction from a constant answer |
| Accuracy of the frequency baseline of the comparison | — | 0.0000 | — | 0.0000 | Its constant answer is "loop": in the training pairs there are five loops against one guard |
| Trained pairs in the memory | 0 | 5 | 0 | **6** | The training took place in both arms |
| Training pairs missed | — | **1** | — | **0** | A loses the only pair "guard→guard", that is, 17 % of the training set |
| Bit-for-bit match of the training set with the baseline of the comparison | — | no | — | **yes** | The main oracle of the passport is passed only by arm B |
| Leak of the examination into the training, pairs | — | 0 | — | 0 | The target methods of the examination did not get into the training in either arm |
| Kinds of an answer reachable from the memory | 1 | **1** ("loop") | 1 | **2** ("guard", "loop") | A physically cannot answer "guard" |
| Whether the answer is constant (a probe of 3 questions outside the examination) | — | **yes**: loop, loop, loop | — | **no**: guard, loop, loop | A non-degenerate observation |
| Average distance to the nearest neighbour | — | 0.5000 | — | **0.0000** | In B the nearest neighbour matches literally |
| Accuracy with five neighbours (beyond the budget) | — | 0.0000 | — | **0.0000** | At the default value the correction does not show itself |

The expense is taken over the whole run, including the controls beyond the plan: 7 099 232 bytes
allocated, the peak of the working set 45 850 624 bytes. The times: arm A 3.5804
ms for the baseline of the comparison and 17.0431 ms for the predictor; arm B 0.0676 ms and
0.2577 ms. **No causality in time is established:** these are single measurements,
the warm-up was not controlled, the first arm carries the one-time preparation of the parsing.
A separate price of the arms is not measured.

Row by row: the first question (right "guard"): A answered "loop", B answered
"guard"; the second question (right "guard"): A "loop", B "guard". Before the training
both arms answered with the default answer.

## The prediction against the fact

The prediction is recorded in `prediction.json` before the build and is counted by hand by
the live code that was read. **It came true completely, including four digits after
the point:** 11 methods, 8 pairs, the boundary 6 against 8; 5 pairs in A with the loss of exactly
the pair "guard→guard"; 6 pairs in B with a bit-for-bit match; the distances 0.5000 and
0.0000; the accuracies 0.0000 and 1.0000; the threshold of degeneration 1.0000; the reachable answers
one against two; the probe of the constancy; the ablation with five neighbours 0.0000 in both;
the actual expense on all four counters. Not one condition of refutation
came.

The reason why it came true is named by the executor directly: the deciding detail
of the mechanism, which nodes of the parse tree get into the set of features and that a parameter
of a method lies **outside** its body, he read in the live code **before** the calculation and did not
guess.

## What this does NOT prove

- **A generalisation is not proved.** Both hits of arm B are obtained at a distance of
  **0.0000**, that is, by a literal match of the set of features with a training pair.
  This is a hit by an exact memory and not a generalisation: all the methods of a guard in the set
  are assembled by one template and are therefore identical by the features.
- **The accuracy on this panel distinguishes nothing.** The threshold of degeneration equals
  1.0000: the constant answer "guard" gives the same 1.0000 as arm B.
  The correction is distinguished only by three non-degenerate observations: the bit-for-bit
  match of the training set, the number of reachable answers and the probe of the constancy.
  In the raw data this is recorded by a number: `accuracy_delta_vs_degeneracy_threshold = 0`.
- **The workability at the default number of neighbours is not proved.** With five
  neighbours the effect disappears: the pair of a guard (the distance 0), the pair of a return
  (0.5000) and three pairs of a loop (0.7143) vote, four votes "loop" against one
  "guard".
- **A benefit beyond this set is not proved**: the set is an artificial one,
  eleven methods of three kinds.
- **The assigned edge "a file with one method" is not proved.**
- **An independence of the family of files is not proved**: this is a separate subcase, it was not
  assigned and not started.
- **A separate price of the arms is not proved**, the reason of the difference of the times is not established.
- **Nothing is proved about the saving and the transfer of the state**: a checkpoint
  is not assigned by the passport.
- **No independent check is performed.**

## The divergences found in the card (I did not change the card)

1. **The edge "a file with one method" is assigned, but it is not in the set.** The profiles
   require a file with one method at the input, and the set assigned by the passport sets
   files with two, five and four methods. The control is not measured. It is curious that
   this edge itself arises **inside** arm A as a consequence of the cutting: the third file
   is shortened to one method and gives zero pairs; this is what the mechanism
   of the defect consists in.
2. **The assigned number of neighbours is a bearing condition of the observability and not
   a setting.** The passport writes "one neighbour", and in the product both the order of the run and
   the predictor have a default value equal to five, and with five the effect disappears
   entirely. This is not noted in the card as a condition.
3. **The planned number of trainings of the baseline of the comparison is understated:** the passport writes one, and
   the copied order of the run counts it inside each arm.
4. **The numbering of the files in the passport and in the code diverges by one**: the passport
   numbers from one, the code from zero.
5. **The obligatory record into the register and the obligatory report in the directory of the results
   contradict a live instruction of the owner**, by which the executor is forbidden
   to write files of reports and to edit the register. The executor fulfilled the live instruction.

## The origin of the copy

The bytes of the working tree, not the published head. The product file of the mechanism
differs from the head by 38 lines added and 2 deleted: this is **our own
edit of the eighty-third experiment** about a method written in one line through
an arrow. It does not influence what is measured, and this can be checked: all the methods of the set have
a block body, and for a block body both versions compute exactly
`method.Body.DescendantNodes()`. The second file of the mechanism matches the head
bit for bit.

The literalness of the copy is checked by a comparison line by line: **0 lines of the original
are lost**, 21 are added, the seam of arm B and the reading of the state. The inventory of the fingerprints
is taken **before the first build** and **again after the run**: sources changed:
**zero**.

## The personal check of the architect

The numbers are accepted by the raw files: `control-oracle.json` (the training pairs: the baseline
of the comparison 6, arm A 5, arm B 6; a bit-for-bit match with the baseline of the comparison
is true for B and false for A; pairs missed 1 in A and 0 in B; superfluous pairs 0 in both;
leaks of the examination 0 in both; the boundaries are not combined in this set) and
`comparison.json` (the growth of the accuracy with one neighbour equals one, **the growth
above the threshold of degeneration equals zero**).

The last field is the main thing in this experiment. The executor recorded in the raw data
**by a number** that his gain in the accuracy does not exceed the threshold of degeneration, instead
of declaring the growth from zero to one a success. Exactly for this reason the experiment is accepted:
its conclusion rests not on the accuracy but on three non-degenerate observations.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
