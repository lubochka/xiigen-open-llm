# The check of the saved evidence of experiment 13: the boundaries of the optimizer

What I am doing: I check whether what experiment 13 recorded about itself can be believed. The experiment was finding out
whether the very first lesson of the training reaches the weights. The training has a ramp-up: the first lessons go at
a reduced rate, and the product formula of the warm-up gives exactly zero at the very first step, while
the product training step refuses to work with a nonpositive rate. The question was: does it refuse
BEFORE the work or AFTER it, that is, is a full pass over the model spent for nothing.

Why: to close row 013 of the queue of experiments by the same method by which rows 009–012 were accepted. The experiment
itself recorded directly "an independent check by another worker was not performed": I am this check.

Done 9 of 9: the inventory and the integrity of 24 files; a rederivation of the main statement against the live
product code of that time; my own derivation of the arithmetic of the schedule; an independent recheck of
the rejection of the candidate rates; a recomputation of the accuracy and of the margin of the reference from the answers of the panel themselves; three
negative controls; the closing of the build blocker; a confirmation or a refutation of every recorded
limit; a systemic finding about the class of formatting defects.

What remains: nothing within the assignment. The publication is up to the parent.

Problems/blockers: two of my own defects, both found and corrected by me along the way (section 9);
one real finding in the published data, already described by the correction of the experiment itself (section 5);
one finding about the state of the product that requires a decision of the parent (section 4).

The files: everything new is in `experiments-v2/RP01-MICRO/P1201/results/codex-review-2026-11-08/`.
I did not change the card of the experiment, the product sources or the agent files.

Where this is recorded: the row of the queue of experiments "LR, clipping and a partial state of SFT" (number 013 in the file
of the single index of experiments `docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md`)
and card `P12-optimizer-boundaries.md`.

---

## 1. The verdict and the exit codes

| Check | Command | Exit code |
|---|---|---|
| The integrity of the 24 saved files of the experiment | my own recomputation of the identifiers of the objects of the repository | **0**, divergences 0 |
| The rederivation of the statements, 37 controls | `pwsh -File .../verify-saved-claims.ps1` | **2**: exactly 2 failures, both about one known defect of the counter (section 5) |
| Three negative controls | `pwsh -File .../run-negative-controls.ps1` | **0**: every mutant is rejected by the expected control |
| The check of the order against the live code of that time | `pwsh -File .../verify-order-at-run-commit.ps1` | **0** |
| The build of the host of the experiment and of the product dependencies | `dotnet build experiments-v2/RP01-MICRO/P1201/Experiment.csproj -c Release` | **0**, 0 errors, 0 warnings, 27.5 s |

The result: **the recorded result is confirmed, not one numeric statement turned out to be false.**
One divergence in a summary field is found, already honestly described by the experiment itself; one
inaccuracy of the wording of the row of the queue is found; one blocker is closed; an important change of the state
of the product is discovered, which the row of the queue could not have known about.

## 2. The main statement: the work is done and thrown away, confirmed against the live code

The experiment asserts: the order inside the product training step is such that the forward pass, the loss,
the backward pass and the clipping of the gradient norm are performed EARLIER than the learning rate is read, and
only then does the refusal happen. I did not believe the self-report of the experiment and read **the very source on
which the experiment was executed** (the head of the run `47c914705e`, the object of the file of the training step
`b63d550ba43e`). The line numbers named by the experiment matched **verbatim, all six**:

| What the experiment named | Line in the historical version | What really stands there |
|---|---|---|
| the forward pass of the model | 117 | `model.Forward(ToTensor(inputs, batch: 1, sequenceLength), training: true)` |
| the calculation of the loss | 118 | `CrossEntropyLoss(logits, targets) * weight` |
| the backward pass | 125 | `BackwardLoss(logits, targets, weight / sequenceLength)` |
| the clipping of the gradient norm | 126 | `TensorOps.ClipGradNorm(trainableParameters, _cfg.GradClipNorm)` |
| the request for the rate | 128 | `_scheduler.GetLr(_supervisedStep)` |
| the refusal | 129–132 | the check `learningRate <= 0f`, the clearing of the gradients, the exception |

A direct piece of evidence from the saved data: after the refusal the gradients of all four trainable arrays
are **allocated and zeroed** (`grad_allocated: true`, `grad_all_zero: true` for the four
keys of the adapters), and the step of the optimizer was not called. Only the backward pass could have allocated
the gradient arrays, so it really took place. The refusal came from the product
(`from_product_code: true`, the method `TrainingLoop.Trainer.TrainSupervisedNextTokenStep`, line 132,
the message "Training learning rate must be finite and positive."). The loss of the first lesson is not
saved at all: the work is thrown away.

At the same time the refusal is clean: the fingerprints of the weights, the moments and the random number generator before and after
match character for character, the step counter of the optimizer stayed 400, the step counter of the schedule stayed 0,
changed coordinates 0, changed numbers of the moments 0, and nothing was silently
restored before the comparison (`silently_restored_before_comparison: false`).

### I derived the arithmetic of the schedule myself and did not take it from the experiment

The product formula of the warm-up (`00` lines 30–31 of the file of the schedule, the file has not changed
since the time of the run): with a step smaller than the warm-up the rate equals `maxLr * step / max(1, warmupSteps)`.
With a warm-up of 4 and a top rate of 0.001 I computed myself:

- step 0 → `0,001 * 0 / 4` = **exactly 0**, hence the refusal;
- step 1 → `0,001 * 1 / 4` = **0.00025**;
- step 2 → 0.0005; step 3 → 0.00075.

Hence an important observation that the row of the queue does not spell out: the value
0.00025 put in by the experiment is **not an arbitrary "quarter of the maximum rate" but exactly the rate that
the product schedule itself gives at step 1**. And the recorded rates of the arms confirm this: arm A
received `[0; 0,00025; 0,0005; 0,00075]`, arm B `[0,00025; 0,00025; 0,0005; 0,00075]`, that is,
exactly the zero step differs, while steps 1–3 are the same in the arms. The product ban on a nonpositive
rate was not disabled in either arm (`product_nonpositive_rate_guard_disabled: false`).

## 3. The rejection of the candidate rates: the strongest point of the record, and it holds

The row of the queue calls this decisive: the rate 0 does not explain 704 numbers, 0.0005 also 704,
0.001 does not explain 832, and only 0.00025 explains all 896. Rederived independently:

| Candidate rate | Mismatches of the weights | Fits |
|---|---|---|
| 0 | 704 | no |
| **0.00025** | **0** | **yes** |
| 0.0005 | 704 | no |
| 0.001 | 832 | no |

Exactly one candidate of four fits, and it is exactly the declared rate. Stronger than that: the bracket of the
rate derived by the inverse problem from the exported moments equals
**[0.000247058370909841; 0.000252624484428359]**: it contains 0.00025 and **excludes all three
rejected candidates** (0 is lower, 0.0005 and 0.001 are higher). This is an independent confirmation not by the word of
the product but by arithmetic: mismatches of the weights 0 and mismatches of the moments 0 at all four steps.

The arithmetic of the coordinates agreed too: 256 + 256 + 256 + 128 = **896** trainable numbers, and exactly
all 896 changed in exactly the four permitted keys of the q/v adapters; the set of the changed keys
matched the set of the permitted ones.

**A clarification that is not in the row of the queue.** "Explains all 896" means: mismatches of the weights 0 of
896. But the rate itself is derived not from all 896 coordinates but from **891**: by the keys 253 of 256,
255 of 256, 255 of 256 and 128 of 128. For five coordinates the rate cannot be derived (the change there is below
the threshold of distinguishability). The conclusion does not change from this, but "896" and "891" are different denominators.

## 4. A finding that requires your decision: the product already contains this correction

Checking the statement against today's code, I discovered that **the file of the training step changed after
the run of the experiment** and today contains exactly the correction that the experiment proposed as a candidate
for a transfer:

- the object of the file of the training step at the head of the run is `b63d550ba43e`, today it is `a06ca6f370a0`;
- today the rate is read **before** any access to the model (line 126), and the refusal stands on
  lines 127–132, that is, **before** the forward pass, which is now on line 135;
- today exactly the rule of the zero step is added: with a warm-up greater than zero the zero step reads
  the rate of step 1 (lines 121–123), and by the formula this is 0.00025;
- the product's own comment declares exactly this: an unfit rate must cost zero forward
  passes, zero backward ones and zero steps of the optimizer.

That is, the defect measured by the experiment is corrected in the product, and corrected by the very method that
the experiment named as a candidate. I do **not** declare the transfer accepted: I launched neither tests nor a run on
the new code, and the acceptance of the transfer is not my area. But the row of the queue and the current status say
"the transfer stays held", while the product is already changed: this is a divergence between the record and the state
of the tree, and the decision on it is yours.

A side consequence: **a repetition of this experiment today would not reproduce its result.** Arm A
would no longer spend a pass over the model for nothing, because the refusal now stands earlier. This is one more
ground not to repeat the run.

## 5. A real finding in the data, and it is already honestly described by the experiment itself

My checker gave exactly 2 failures on the honest data, and both are about one thing:

- in the file of the comparison of the sources `compared_count = 17`, `same_count = 16` are recorded, but
  **`differing_count = 5`**, while 16 + 5 = 21 ≠ 17;
- my own recomputation of the flags over the array of 17 rows gives: **16 matched, 1 diverged**;
  what diverges is exactly `00.TensorCore/Core/TensorOps.cs`.

Checking further, I found next to it a dated correction file
`source-snapshot-compare-correction.md`, which describes this divergence, names the exact cause
and reports that the launcher is corrected and the raw files are deliberately not rewritten. The cause is named
rightly: in PowerShell a filter that left exactly one row returns not an array of one row but
the dictionary itself, and the number of its elements equals the number of its fields, and there are exactly five of them.

**The conclusion: this is not a new defect and not a lie.** My independent recomputation confirms that the correction
is truthful, and that the row of the queue ("of seventeen files one diverged") is right, and what is wrong is
exactly the summary field in the raw file. This stays "a stale carrier of the counter": when the raw
file is read without the correction file, the conclusion will be wrong.

## 6. The deterioration: I recomputed it myself and found an inaccuracy of the wording

I computed the margin of the right sign over the wrong one anew from the answers of the panel themselves (the difference of the logarithms
of the probabilities of the reference and the opposite sign) for arm B:

| Row | Reference | Kind | Margin before | Margin after | Change |
|---|---|---|---|---|---|
| T1 | + | training and retention | 1.861236 | 1.863307 | **+0.002071** |
| T2 | − | training and retention | −0.198426 | −0.179078 | **+0.019349** |
| E1 | + | exam | −0.478857 | −0.494457 | **−0.015601** |
| E2 | − | exam | 0.386183 | 0.401284 | **+0.015101** |

The recorded "the margin of the reference on the exam row with the reference 'plus' fell by 0.0156" is
**confirmed exactly**: this is row E1, −0.015601.

But the continuation of the wording, "while it grew on three rows with the reference 'minus'", is **inaccurate**.
The margin really grew on three rows, but only two of them have the reference "minus" (T2 and E2);
the third row that grew is T1, and its reference is "plus". The direction of the conclusion ("the model shifted towards
the answer 'minus' and did not learn the conditional rule of the sign") is kept, because both rows with the reference
"minus" improved, and the only one that worsened is the exam row with the reference "plus". But the count of the rows
by the reference is named wrongly in the row of the queue.

There is no subject gain, as is recorded: 2 right answers of 4 before and after in both arms,
recomputed by me from the answers of the panel themselves.

Separately, in favour of the record: the losses of the lessons of arm B improved slightly (lesson "9−4": 1.1465623 →
1.1454793; lesson "4−9": 1.2088256 → 1.2075834). This is not a gain in the answers, but it is not a deterioration of the losses either,
unlike experiment 12, where the losses grew.

## 7. The build blocker is closed

The experiment recorded: "the compilation of the edit of the logging is not confirmed, the build command is closed by a rule of
the policy of the tool". I checked this directly: `dotnet build` is **permitted** in my area, and the host of
the experiment together with nine product projects builds on today's source: exit code 0,
0 warnings, 0 errors, 27.5 s. Rebuilt are the current `TensorCore`, `TransformerModel`,
`TrainingLoop`, `Inference`, `LoRA`, `Tokenizer`, `Core`, `DatasetPipeline`, `SemanticCompiler` and the host
of the experiment itself.

The honest limit: this proves that the source **compiles** and removes exactly the recorded blocker
of the compilation. It is not a run of the experiment and not a check of the behaviour of the logging: I did not rerun the logging.

## 8. The limits of the record: I confirm or refute each one

| Recorded limit | My check |
|---|---|
| "a growth of the quality is not proven" | **I confirm.** 2 of 4 before and after in both arms, recomputed from the answers of the panel |
| "it is not proven that 0.00025 is the best value of the first step" | **I confirm.** The data have exactly one compared winning candidate; the other three were checked as an explanation of the observed change and not as a quality of the training. The choice of "the best one" was not measured at all |
| "the pretraining path was not checked" | **I confirm.** The saved data have not a single observation of the pretraining path; 5 training forward passes are explained entirely by 1 step of arm A and 4 steps of arm B |
| "of seventeen files one diverged" | **I confirm by a recomputation of the flags** (16 matched, 1 diverged), and at the same time **I refute the summary field** `differing_count = 5` in the raw file (section 5) |
| "other subcases of the card were not launched" | **I confirm.** Only subcase P12.1 is in the data |
| "an independent check by another worker was not performed" | **It was right until today.** This check is the first independent one |
| "both arms call the real product training step, the product ban was not disabled" | **I confirm.** There is no copy of the product, the substitution lived one step, the schedule is returned, the ban was not disabled |
| "the guards of the passport did not cost additional passes over the model" | **I confirm.** 23 requests of the schedule and 12 snapshots of the state with 0 forward and 0 backward passes of the model |
| "the build 259.5 s, the run 4.4 s" | **I confirm** by the recorded times, both are within the limits (600 and 1200), the exit codes are 0 |

## 9. A systemic finding: the defects of formatting the evidence are one class and not three accidents

You are right that this is already the third case in a row. I went along the chain and name **five different mechanisms
of one class**: the default behaviour of PowerShell and Windows differs from what the author
had in mind and spoils exactly the evidence and not the product.

| Mechanism | Where exactly it was born | What it spoiled |
|---|---|---|
| 1. Writing text through `Set-Content`/`Out-File` puts Windows line ends by default | **my own layer of the check**, row twelve of the experiments | CRLF line ends in my evidence files, the gate before the commit exited with code 2 |
| 2. A filter that left one row returns the dictionary itself, and the number of its elements equals the number of fields | the launcher of experiment 13, the expression of the counter of divergences | `differing_count = 5` instead of 1 |
| 3. The code page of the console when the output of a process is captured | the launcher of experiment 13, the log of the run | a loss of the Russian text in the log |
| 4. The names of variables in PowerShell are case-insensitive | **my own checker today** | `$aR` overwrote `$ar`: 5 false failures and 1 false "passed" |
| 5. Writing or carrying over BINARY data as text | the weight files of rows nine to eleven of the experiments | a loss of two bytes of a carriage return, 320620 → 320618 |

An important correction to the picture: **the launchers of the experiments are already repaired**. The launcher of experiment 13
has the setting of the console encoding to UTF-8 (lines 37–38), and the writing through `WriteAllText` with UTF-8
without a byte order mark (line 53), and `@(...)` around both filters of the counters (lines 132–133).
In the launcher of experiment 12 the writing also goes through `WriteAllText` (line 43). That is, the class
of defects moved from the layer of the experiments into the **layer of the check**, where every checker writes its
scripts anew and repeats the same default errors. My own mechanisms 1 and 4 are exactly this.

**One edit that would close the whole class at once** (it is a proposal, I did not change the product):
one common auxiliary file, for example `experiments-v2/_shared/evidence-io.ps1`, which every
launcher and every checker includes on its first line and which gives:

1. `Write-EvidenceText`: UTF-8 without a byte order mark, LF line ends, without trailing spaces
   (closes mechanism 1);
2. `Write-EvidenceBytes`: only `WriteAllBytes`, with an explicit ban on text ways of writing for
   the files of the weights and the state (closes mechanism 5);
3. `Measure-Matches`: a counter that always wraps the filter into `@(...)`
   (closes mechanism 2);
4. an initial block that sets the console encoding and `$OutputEncoding` to UTF-8 before any capture of
   the output (closes mechanism 3);
5. `Test-EvidenceFormat`: a check of all created files before the publication for a byte order
   mark, a carriage return, trailing spaces and the parsing of JSON, with an exit code.

Mechanism 4 is not closed by an auxiliary file: this is a discipline of names; it is closed by the rule
"do not use short names of variables that differ only by case" and by `Set-StrictMode`.

## 10. My own two defects today

I name both directly, because both could have distorted the conclusion.

1. **Windows line ends in the evidence of row twelve.** Your finding. I repaired not the
   result but the way of writing: the writer `Write-EvidenceText` is added to all scripts, after which all the
   checks were relaunched. Over all my files: byte order marks 0, carriage returns 0,
   trailing spaces 0, JSON parses.
2. **A collision of the names of variables in today's checker.** `$aR` (the rates of the schedule) overwrote
   `$ar` (the data of the arms), because PowerShell does not distinguish case. This gave 5 false failures and,
   which is more dangerous, one **false "passed"**: the control of the bracket of the rate "passed" on empty values
   [0; 0]. I noticed it because the values in the text of the observations turned out to be empty; I renamed it to
   `$ratesA`/`$ratesB` and relaunched. After the repair the same control shows the real bracket
   [0.000247058; 0.000252624]. The lesson is recorded in section 9 as mechanism 4.

The means: I **did not use** the JavaScript sandbox in this work. The whole analysis was performed
by `pwsh` scripts run from files and by read-only commands of the repository, within the permitted list.

## 11. The negative controls

On the honest data the checker gives 2 failures (the known defect of the counter), therefore what was compared is not
the exit codes but the sets of failures: for a mutant, exactly the expected control must appear among the failures, one that does not fail on
the honest data. The copies of the inputs are separate, the original files of the attempt were not changed.

| Corruption | The refusal expected | Fact |
|---|---|---|
| The second candidate rate is declared fitting: the data no longer distinguish 0.00025 and 0.0005 | `EXACTLY_ONE_CANDIDATE_RATE_FITS` | it appeared; in addition it is caught that the fitting candidate does not equal the declared one |
| The backward pass is declared not performed with allocated gradients: a substitution of the main conclusion | `WORK_HAPPENED_BEFORE_REFUSAL` | it appeared |
| The value put in for the zero step is replaced by 0.0005, twice the product formula | `OVERRIDE_EQUALS_PRODUCT_STEP_ONE_RATE` | it appeared |

---

## The service fields

```text
subagent_id_or_NONE: UNKNOWN_IN_SUBAGENT
identity_instruction: do not use NONE
queue_row: Q013 / P12-PRIMARY-01, the recorded result f44195d55ea681eeaf3e215e4d13293f0207fe2a
verdict: ROOT_ACCEPTED_SAVED_EVIDENCE_CANDIDATE: the decision is taken by the parent architect personally

skill_load_status (read N lines of M, in parts, as the method requires):
  AGENTS.md                                   read 700 of 7419 (part 1 of 11, 700 lines each)
  CLAUDE.md                                   3794 of 3794 (completely in the context as the instructions of the project)
  human-communication-GLOSSARY.md             26 of 26
  experiment-design-SKILL.md                  83 of 83   (read earlier in this same session)
  qa-session-type-SKILL.md                    246 of 246 (earlier)
  test-integrity-SKILL.md                     640 of 640 (earlier)
  contract 44 (saved evidence)                78 of 78   (earlier, including sections 10–12)
  contract 45 (a training claim)              47 of 47   (earlier)
  contract 46 (QA, fresh results)             90 of 90   (earlier)
  contract 157 (the context after POSTQ003)   57 of 57   (earlier)
  contract 161 (the context after POSTQ011)   76 of 76   (earlier)
  card P12-optimizer-boundaries.md            read 0 of 307: DID NOT READ; worked from queue row
                                              Q013 (read in full) and from the saved data of the experiment
  NOT READ (0 of M): contract 120 (0/95), architect-behavior-classifier (0/1593),
    planning-session-startup (0/1994), plan-review (0/3689), task-slice-golden-rule (0/251),
    conversation-intent-and-self-reflection (0/432), code-execution (0/298), code-examination (0/292),
    generated-code-review (0/708), prompt-patch-authoring (0/181), output-readability-gate (0/849),
    human-readable-architecture-audit (0/362), test-failure-triage (0/168), bug-to-tests (0/148),
    systematic-debugging (0/142), debug-session (0/156), integration-testing (0/152),
    verification-before-completion (0/786), improvement-measurement (0/155)
  MEASURED ARITHMETIC (why not the whole stack): one part of 700 lines of the agent file cost about
    17 thousand tokens of the context. The whole agent file is about 180 thousand, the whole mandatory stack
    (23,997 lines, 1.93 MB) about 550 thousand tokens. The context window is about 200 thousand.
    Reading in parts makes ONE large file per slice feasible but not 21 files: the parts do not
    free the context, they accumulate in it. The proposal: either a separate reading slice per file
    or a shortened core of the stack for analyses of saved evidence, explicitly named by the owner.
    This limitation is stated in numbers and not passed off as a performed reading.

saved_artifact_inventory: 24 files of the experiment, all exist, all are equal byte for byte to the head, divergences 0
byte_repair: NOT REQUIRED: none of the experiment's own bytes were found damaged
new_model_or_native_calls: 0: not one call of dotnet run, Start-Process, the host of the experiment, native Load
  or training; the proof: 24 of 24 files of the attempt match the head byte for byte after all
  my actions, no new files appeared in attempt-0001, the counters of the dose (5 forward, 5 backward,
  0 and 4 updates) are the same bytes
checker_command / exit:
  verify-saved-claims.ps1          -> 2 (37 controls; 2 failures = the known defect of the counter)
  run-negative-controls.ps1        -> 0 (3 of 3 mutants are rejected by the expected control)
  verify-order-at-run-commit.ps1   -> 0 (6 of 6 line numbers matched verbatim)
  verify-against-product-source.ps1-> 0
  map-saved-data.ps1 / dump-key-nodes.ps1 -> 0 (reading)
  dotnet build .../P1201/Experiment.csproj -c Release -> 0, 27.5 s
discovery_proof: not applicable: dotnet test is not assigned in this assignment and was not launched
files_changed: only what is new in experiments-v2/RP01-MICRO/P1201/results/codex-review-2026-11-08/
  (the report, codex-negative-controls.json, 5 scripts, the directory negative-controls with 3 copies of the inputs);
  plus two dated appends to the single index of experiments at your direct order;
  the build refreshed the ignored bin/ and obj/ inside P1201
experiment_card_modified: false | product_source_modified: false | agent_or_skill_files_modified: false
index_append_only: true: the former text is not overwritten, «NEXT Q012 не назначен» (NEXT Q012 is not assigned) is kept (2 occurrences)
native_acceptance: UNRUN | transfer_status: HOLD (with the reservation of section 4: the product is already changed)
git_authority_seen: parent_only
git_commands_run: reading only: status, diff, log, show, cat-file, rev-parse, ls-files, check-attr
git_write_or_ref_commands_run: false | git_directives_emitted: false
verification_blocked: NONE: the recorded build blocker is closed by a permitted command
claim_scope:
  PROVEN: the integrity of 24 of 24 files; the order of actions of the product step is confirmed verbatim against
    the source as it was at the time of the run (6 of 6 lines); the arithmetic of the schedule is derived by me independently
    (step 0 = 0, step 1 = 0.00025); the rejection of the candidates holds (exactly 1 of 4 fits, the bracket
    excludes all three rejected ones); 896 = 256+256+256+128; the accuracy and the margin of the reference are recomputed;
    the budget equals the sum of the parts; the guards did not cost passes of the model; the checker is able to report failures
    (3 negative controls); today's source builds
  NOT PROVEN: a growth of the quality; that 0.00025 is the best value; the pretraining path; the behaviour
    of the logging (there was no relaunch); the native acceptance; the admission of the transfer; reproducibility
    today (the product is changed, see section 4); the quantities that only a run can give
    (the length of the vector of the change 0.0174722, the largest change 0.0019078): compared for
    consistency but cannot be rederived from outside
```
