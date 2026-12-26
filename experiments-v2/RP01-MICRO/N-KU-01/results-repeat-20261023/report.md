# Row 01: a repetition of the full cycle: it was reproduced word for word, but first the build had to be mended

23 October 2026. A repetition of experiment `N-KU-01` ("the label of the do-while loop in the trained decision table")
following the procedure written down by the author of the experiment: `-Step all -Out <новая папка>` (a new folder). The original run
of 20 October is not touched; this one wrote into its own directory.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

## Why a repetition

What had to be checked was not the hypothesis of the experiment, it is already measured, but **the reproducibility**: whether
the same input gives the same answers three days later. This is the only node of the queue whose author left
a procedure for a repetition into a new folder; for the others a repetition is either impossible or would have overwritten the previous
readings.

## What was discovered at once: the common project of the experiments did not build

The first attempt of the repetition failed at the build: **39 640 errors**. The cause is not in the experiment.

The project `35.ExperimentsV2` does not list its files but picks them up with the default pattern,
that is, it takes **everything** that lies under it. Over the time of the work copies of the sources
accumulated under it inside the directories of the experiments:

| What | How many |
|---|---|
| Code files under the project in all | 1220 |
| Of them copies inside the directories of the experiments | **1106** |
| The project's own code | 114 |

Eleven full copies of one and the same library of continuous learning, and also copies
of the training loop, of the preference trainer and of the tensor core in the directories of the arms gave
collisions of identical types: `уже содержит определение Trainer` (already contains a definition of Trainer), `уже определяет Dispose` (already defines Dispose),
`повторный атрибут` (a repeated attribute).

This concerns not only the experiments: the same project is referenced by **the product model of the orchestrator**
(`15.OrchestratorModel`) and **the set of tests of the project** (`Tests/LlmFromScratch.Tests.csproj`).
As long as the project does not build, they do not build either.

## The mending

The copies inside the directories of the experiments do not belong to this build: each isolated node of an experiment
lists its copies explicitly and builds them itself. Exactly one rule is added: exclude
the subtree of the copies, with one exception to the exception: the variants that belong to the experiment about the loop label
are needed by that experiment's launcher, which takes them exactly from here.

| Measurement | Before the mending | After |
|---|---:|---:|
| Build errors of the common project of the experiments | **39 640** | **0** |
| Errors after the first, partial edit | 2 106 | — |

Not one line of the code of the experiments is changed; only the list of the files that this project
takes changed. The copies on the disk remained the same byte for byte.

## The repetition of the experiment after the mending

All the steps returned a zero code: the build 25.0 s, arm A 1.78 s, arm B 0.43 s, the comparison 0.26 s.

| State | Right of 4 | Empty answers | False "add a loop" | Recall of "add a loop" |
|---|---|---|---|---|
| A0 (before the training) | 0 | 4 | 0 | 0 |
| A1 (after the lesson "add a loop") | 1 | 0 | **3** | 1 |
| B0 (before the training) | 0 | 4 | 0 | 0 |
| B1 (after the lesson "add a method") | **3** | 0 | **0** | 0 |

Arm A was trained on the label "add a loop" where there already is a loop, and got three false pieces of advice out of
four; arm B was trained on the label "add a method" and gave three right answers of four without a single
false one. Before the training both arms answered all four questions with emptiness.

## The reproducibility: what exactly matched

A comparison of the summary of the new run with the summary of 20 October over all fields:

| What | Value |
|---|---|
| Fields compared | 185 |
| **Matched** | **172** |
| Diverged | 13 |

All the substantive blocks matched **word for word**: the description of the experiment, the rule of the assessment, the states and
the answers to each question, the learned lessons, the counters of the calls, the difference between the copy and the product,
the equivalence to the product generator of labels.

Exactly two groups diverged:
1. **The fingerprint of the rebuilt assembly** of the common project of the experiments: expected, I changed the list of its
   files;
2. **The measurements of the expense**: the time, the processor time, the allocations, the peak memory. For example the training
   of arm A 195.8 → 59.8 ms, the queries of arm B 26.1 → 12.0 ms. This is a difference of the conditions of the machine and not
   of the result: all the answers and counters are the same.

## The limits

1. **This is a repetition and not a new hypothesis.** Experiment 01 was already measured on 20 October; here
   the reproducibility is checked and the build that hindered any repetition is mended.
2. **The difference in the expense was not analysed** and is not declared a speed-up: the runs went at different
   times with a different load of the machine.
3. **The mending of the build touches a common project** referenced by the product model
   of the orchestrator and the set of tests. I checked only that the project itself builds with zero
   errors; a full run of the tests of the project was not performed.
4. **There was no independent check.**
5. The card did not change, the original run is not touched, the logic of the experiments is not changed.
