# The check of the saved evidence of experiment 11 and an exact byte repair

What I am doing: I check whether what experiment 11 recorded about itself can be believed;
the experiment was finding out whether the training signal reaches the very first table of the model (the embedding table:
it turns every byte of the text into a vector of numbers) and whether it reaches exactly the place where it must.
I did not repeat the experiment and did not train the model: I read its saved files, derived from them anew myself
those numbers that can be derived, and checked that the bytes of these files were not corrupted.

Why: to close the next row of the check of the recorded experiments (row 012 of the queue of experiments,
the experiment "reachability of embedding, bias, pool and normalize") by the same method by which the
three previous rows (009, 010, 011) are already accepted: "a check of the saved evidence and an exact byte repair".

Done 9 of 9:
1. the mandatory contracts and skills were read (with an honest note of what exactly was read in full);
2. all saved files of the experiment were inventoried, 23 files;
3. the byte-for-byte preservation of each of the 23 files is proven;
4. both shared trained starts to which the experiment refers were checked;
5. the pinning of the sources was independently rechecked, 24 fingerprints;
6. all numeric statements of the recorded result were compared with the saved data;
7. 11 statements were derived anew from the saved bytes and not retold;
8. 4 negative controls of the checker were carried out on separate copies;
9. the host of the experiment and the product dependencies were built on today's source.

What remains: nothing within this assignment. The publication is up to the parent (Git stays with the parent).
The native acceptance of the experiment stays not passed, the transfer into the product stays held.

Problems/blockers: two. The first is my own defect: I wrote the evidence
with Windows line ends, and thereby blocked the publication; I repaired it myself, in the scripts themselves, the proof is below.
The second is not mine and outside my write scope: the shared trained start of another owner
(`p11-embedding-r29/v1/S1.weights.bin`) is still damaged; the details and the address of the owner are below.

The files (all new, in this check's own directory
`experiments-v2/RP01-MICRO/P1101/results/codex-review-2026-11-08/`):
`codex-report.md`, `codex-evidence.json`, `codex-source-pin-recheck.json`,
`codex-negative-controls.json`, `check-saved-evidence.ps1`, `check-source-pins.ps1`,
`verify-saved-claims.ps1`, `run-negative-controls.ps1`, the directory `negative-controls/` with four
corrupted copies of the inputs. Not one file of the experiment itself and not one card was changed.

Where this is recorded: the row of the queue of experiments "reachability of embedding, bias, pool and normalize"
(number 012 in the file of the single index of experiments `docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md`,
the row of the table of the queue) and the passport of the experiment (card `P11-autograd-reachability.md`, the section
"P11-PRIMARY-01: embedding reachability in a real SFT").

---

## 1. What exactly was checked and what this is not

The recorded result of the experiment is commit `a680a8453b3615097f0abdcbe538baae5d777be3`. The experiment itself was not repeated.

| Four different statements | What this check says about it |
|---|---|
| **Observation** (such behaviour of this build was really observed) | Confirmed: the saved files are intact, their numbers are internally consistent, and 11 statements are derived anew from the saved bytes |
| **Mastering** (the presented training material is mastered) | Not confirmed, and the experiment did not claim it: the accuracy is 2 right answers of 4 before and after in both arms |
| **Generalization** (the skill was carried over to new examples) | Not confirmed: both exam rows after the training receive one and the same constant answer "plus" |
| **Restoration** (the state can be loaded anew and give the same answers) | Cannot be checked: the experiment did not save the full state of the model. This is recorded honestly by the experiment itself |

## 2. The inventory of what is saved: 23 files, all intact

The checker: `check-saved-evidence.ps1`, exit code **0**, divergences **0**.
The method: for every file the raw bytes from disk were compared with what the history of the project stores.
The identifier of the object was computed locally (SHA-1 of the header `blob <length>` plus the content),
therefore line ends could not hide a substitution; this is exactly how the losses of bytes were caught in the previous rows of the queue.

| Group | Files | Verdict |
|---|---|---|
| The data of the attempt (`results/attempt-0001/`): the panels before and after, the arms, the metrics, the oracle, the pinning of the sources, the state, two logs, the report | 10 | all intact byte for byte |
| The correction of the 29th check (`attempt-0001/audit-correction-r29/`): the corrected receipt and its report | 2 | intact byte for byte |
| The sources of the host of the experiment (`Program.cs`, `Experiment.csproj`, `Run-Experiment.ps1`, six files in `src/`, the adapter of the vocabulary) | 11 | intact byte for byte |
| **Total** | **23** | **divergences 0, pointers of large files 0, byte order marks 0, all JSON parses** |

Checked separately: the working tree matches the published head completely for these files,
and the difference from the commit of the original result is explained by one later accepted commit
`9e91fdb1a6d`: this is the correction of the 29th check (it added the corrected receipt and its builder
and supplemented `Program.cs`). Nothing is lost, there are no deletions.

## 3. The exact byte repair: it was not required, and this is a checkable fact and not an oversight

In the three previous rows of the queue (009, 010, 011) the repair came down to one and the same thing:
every experiment had its own weight file `S1.weights.bin` in which two bytes of a carriage return were lost
(320620 → 320618), and it was restored with the exact original bytes.

**This experiment has no such file at all.** Checked by two independent methods:
- a search over the whole subtree of the experiment: binary files of weights or state, zero;
- the passport of the experiment itself says it directly: "There is no full S1 for a restore in the attempt; hashes/after.json are not a model"
  (card `P11-autograd-reachability.md`, the paragraph of the recorded result).

Therefore there is nothing to restore. Inventing the content or recreating a "similar" artifact is forbidden, and I did not do it.
The honest wording: **none of this experiment's own bytes were found lost or damaged; a repair was not required.**

### The shared trained starts: one is intact, the other is damaged and does not belong to this experiment

| Shared start | Expected | Read now | Verdict |
|---|---|---|---|
| `h64-rms-row/v1/S0.weights.bin`, **the start from which this experiment really began** | 320620 bytes, fingerprint `8721dd57…6d58fdec` (from the passport of the experiment) | 320620 bytes, the fingerprint matched | **intact** |
| `p11-embedding-r29/v1/S1.weights.bin`, a start of **another owner** | 320620 bytes, fingerprint `e5c01297…b2b010a37` | 320618 bytes, fingerprint `9f66a357…13d87722` | **damaged, two bytes are lost** |

The second file is not a part of the evidence of this row of the queue and is outside my write scope.
Its repair is already assigned to the existing owner: it is the owner "29-D3" and repair plan 88,
under the contract "after POSTQ003" (number 157 in the file
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-157-postq003-executor-context-repair-2026-11-04.md`,
the section "Two saved starts: a repair with zero training updates").
I confirm only one thing: **as of today it is still not restored.**
This stays an obstacle for a future reuse of the permanent tests of the trainability of embeddings,
but it does not influence the already recorded result of this experiment, because the experiment took another start.

## 4. The comparison of the recorded result with the saved data

The checker `verify-saved-claims.ps1`: **30 controls, all passed, exit code 0.**
The main thing here is not that "the figures matched the figures" but that I **derived anew** some of the statements
from the saved bytes, without looking at what the experiment recorded about itself.

### 4.1. The independent rederivations, the strongest part of this check

A lesson presents the model with a line of text; every byte of it addresses its own row of the embedding table.
So the set of the touched rows must follow from the training requests themselves. The requests are saved
in the panel together with the character codes, therefore this can be computed independently.

| What is derived anew | How | Recorded by the experiment | Agrees |
|---|---|---|---|
| Which rows of the table exactly must change | from the character codes of the two training requests | the same 17 rows: 32, 35, 45, 52, 57, 58, 61, 67, 101, 103, 105, 108, 110, 114, 115, 116, 117 | yes, the sets matched completely |
| How many times each row is presented | a count of the repetitions in the same requests | all 17 multiplicities (row 32 eight times, row 115 four times, the others twice each) | yes, all 17 matched |
| How many numbers must change | 17 rows x 64 columns | 1088 | yes, exactly 1088 |
| The size of the whole table | 256 rows x 64 columns | 16384 | yes |
| The accuracy of arm A after the training | a recomputation from the answers of the panel themselves | 2 of 4 | yes |
| The accuracy of arm B after the training | a recomputation from the answers of the panel themselves | 2 of 4 | yes |
| The limit of a constant answer "plus" | a count of the rows where the reference is "plus" | 2 of 4 | yes |
| The constancy of the answer of arm B | distinct answers after the training | one, "plus" | yes, confirmed |
| The agreement flag of the finite difference | a recomputation from its own tolerance for every coordinate | 9 of 9 | yes, for all nine |
| The main forward passes of the model | 8 training + 16 generations + 16 evaluating | 40 | yes |
| The full dose | 40 main + 19 control = 59 forward; 8 + 1 = 9 backward | 59 and 9 | yes |

### 4.2. The other recorded numbers are compared but cannot be rederived

These quantities can be given only by the run itself; the experiment did not save the full weights, therefore they cannot be recomputed from outside.
They are **compared between the files** for internal consistency and are recognized as recorded and not as proven anew:

| Recorded | Saved value | Status |
|---|---|---|
| Arm A changed 0 numbers of 16384 | 0 coordinates, the length of the vector of the change 0, the largest change 0 | consistent in all files |
| Arm B changed 1088 numbers in 17 rows | 1088 and 17, rows outside the reachable ones 0 | consistent; 17 x 64 = 1088 is checked arithmetically |
| Length of the vector of the change 0.0606851 | 0.06068508505283887 | only recorded |
| The largest change of one number 0.00396260 | 0.0039625950157642365 | only recorded |
| The loss of the first lesson 1.1465623 in both arms | 1.1465623 in both places | consistent |
| The independent oracle of addition: divergences 0 of 16384, the largest difference 0, nonzero rows 17 expected and 17 obtained | exactly so | the verdict is recorded; I derived the number 17 independently, and it matched |
| The finite difference: the largest relative divergence 0.0773 | 0.0773404372203988 | confirmed by a recomputation over the saved coordinates |
| The build 25.2 s with a limit of 600; the run 2.66 s with a limit of 1200 | exactly these numbers are in the logs | recorded |

### 4.3. The correction of the 29th check is checked separately

The seven mandatory controls are present, all are passed, the list of refusals is empty, the overall flag of acceptance agrees
with the actual number of controls not passed. The correction itself is made **without a single access to the model**
(in its receipt: calls of the model 0, updates of the optimizer 0), that is, it is a recomputation from the saved files,
as was required. The eight transitions of the rows of the panel are recorded separately:
retained, not learned, not learned, retained for arm A; retained, not learned, **corrected**, **spoiled** for arm B.

## 5. The negative controls: the checker is really able to refuse

A checker that accepts everything proves nothing. Therefore four **separate copies** of the inputs were made
(the original files of the attempt were not changed), one minimal corruption with an expected refusal
**named in advance** was introduced into each, and all four were run through **the very same** working checker.
The summary: `codex-negative-controls.json`, exit code **0** (all behaved as expected).

| Corruption | The refusal expected | Fact |
|---|---|---|
| The number of changed numbers of the table is understated from 1088 to 1080 while the 17 rows stay the same | `ROWS_TIMES_COLUMNS_MATCH_COORDINATES` | a refusal, exit code 2; in addition the divergence from the file of the state is caught |
| One mandatory control is declared not passed, but the overall flag of acceptance is left unchanged | `MANDATORY_CONTROL_ACCEPTANCE_CONSISTENT` | a refusal, exit code 2. This is exactly the class of defect that the 29th correction repaired |
| In arm A one logarithm of a probability in the panel "after" is substituted, as if the state had shifted | `ARM_A_PANEL_IDENTICAL_BEFORE_AFTER` | a refusal, exit code 2, diverging rows 1 |
| In a training request one character code is substituted: 57 ("nine") is replaced by 56 ("eight") | `REACHABLE_ROWS_FROM_PROMPT_BYTES` | a refusal, exit code 2: 18 rows are derived against the recorded 17, the multiplicities diverged too, and so did the comparison with the oracle |

The last case is the most important one: it proves that I really derive the set of rows from the bytes of the request
and do not copy it from the code being checked. The honest run on the final version of the checker stays passed (exit code 0).

## 6. An independent recheck of the pinning of the sources: 24 fingerprints, all honest

The checker `check-source-pins.ps1`, exit code **0**, dishonest fingerprints **0**.
The experiment recorded two fingerprints for each of twelve product files, "the snapshot of the design" and "what was on disk during the run".
I did not believe these lines and asked the history of the project myself for the identifiers of the same files at three points.

- All **12** recorded fingerprints of the snapshot of the design `6e58d068db4` are truthful.
- All **12** recorded fingerprints from the time of the run (the head `97d2d2cb6f`, the same as in the log of the experiment) are truthful.
- The recorded total "12 checked, 11 matched, 1 differs" is truthful. What differs is
  `00.TensorCore/Core/TensorOps.cs`: in it the branch of the permutation of the axes is narrowed, which is declared as preserving the values
  element for element. The experiment named this, evaluated it and recorded it in the raw data and did not hide it.

**A new fact that is neither in the row of the queue nor in the card.** From the time of the run to today
three of the twelve product files changed, `04.TrainingLoop/Trainer.cs`, `09.Inference/TextGenerator.cs`,
`01.Tokenizer/BpeTokenizer.cs`, and the host of the experiment itself grew: `Program.cs` from 94 552 to 100 743 bytes
(this is the accepted correction of the 29th check). The practical conclusion: **a repetition of this experiment today would not reproduce
the same environment.** This is an additional ground not to repeat the run and to keep the transfer held.

## 7. What I found in addition: six clarifications, not one refutation

Not one recorded number turned out to be false. Below are the places where the saved data are **more exact** than the short wording
of the row of the queue, or where the wording requires a reservation.

1. **The losses of the lessons of arm B grew and did not fall.** Step by step: 1.1465623 → 1.9326441 → 1.3124774 → 1.6663141.
   In arm A they repeat exactly (1.1465623 / 1.2087754 twice): the state did not move.
   So the training signal reached the table (this is what was checked), but on these four lessons
   it made the prediction **worse**. The row of the queue does not mention this; it does not change the conclusion
   but independently supports the honest "there is no subject gain".
2. **Behind "2 of 4 before and after" in arm B stand one gain and one loss** and not immobility:
   the exam row "8−3" is corrected from a wrong to a right answer, and the row "3−8" is spoiled
   from a right to a wrong one. In the receipt this is recorded with the words "corrected" and "spoiled"; in the row of the queue it is not.
   The zero balance comes out only because the answer became a constant "plus".
3. **The ninth coordinate of the finite difference is trivial.** For row 43 (this is the code of the character "plus", and it is not in the training
   requests) both sides equal zero, that is, the agreement there is structural. The nontrivial coordinates are 8 of 9.
   This **matches** the wording of the row of the queue "on eight nontrivial coordinates"; I only confirm
   that "9 of 9" must not be read as nine substantive comparisons.
4. **The words "repeated rows" have two different meanings in the saved data**: in the panel "before" it is 17
   (all reachable rows are presented not fewer than two times), and in the oracle it is 2 (only rows 32 and 115
   are presented more than two times). Both numbers are right, but the denominators are different, and they are easy to confuse.
5. **"There is no copy of the product algorithm" is right, but the way of entering the fork is worth naming.**
   The fork being checked is really a product one: in arm A the output of the layer does not require a gradient, in arm B it does.
   But the entry into it is made **by a substitution of two private fields of product types through reflection**,
   `TensorCore.Layers.Embedding.<Weight>k__BackingField` and `TensorCore.Core.Tensor.<Storage>k__BackingField`.
   This is not a public switch of the product. The experiment itself does not hide the reflection: all three touched members
   are listed in its raw data. The product code was neither changed nor copied in the process.
6. **Three different time meters.** The run: 1676.8 ms according to the metrics, 1693.4 ms according to the file of the state,
   2.66 s according to the external launcher. The build: 23.44 s according to the builder against 25.2 s according to the launcher.
   The row of the queue takes the numbers of the launcher (25.2 and 2.66): this is admissible, but these are different timers and not one number.

## 8. A real check and not "not launched"

| Check | Command | Exit code |
|---|---|---|
| The build of the host of the experiment and of nine product projects on **today's** source | `dotnet build experiments-v2/RP01-MICRO/P1101/Experiment.csproj -c Release` | **0**, 0 warnings, 0 errors, 22.09 s |
| The byte integrity of the 23 saved files and the two shared starts | `pwsh -File .../check-saved-evidence.ps1` | **0**, divergences 0 |
| The independent recheck of the 24 fingerprints of the sources | `pwsh -File .../check-source-pins.ps1` | **0**, dishonest 0 |
| The comparison and the rederivation of the statements, 30 controls | `pwsh -File .../verify-saved-claims.ps1` | **0** |
| Four negative controls through the same checker | `pwsh -File .../run-negative-controls.ps1` | **0** (every mutant is rejected with code 2) |

The build was checked on the final source and not on an old library: it rebuilt the current
`TensorCore`, `TransformerModel`, `TrainingLoop`, `Inference`, `LoRA`, `Tokenizer`, `Core`,
`DatasetPipeline`, `SemanticCompiler` and the host of the experiment itself.

**The experiment's own checker was not launched, honestly UNRUN.** The host of the experiment has a mode of recomputing
the receipt from the saved data without accesses to the model (`Program.cs`, lines 125–126). I did not call it
for two reasons: launching the host of the experiment is not among the commands permitted to me, and this mode writes
**inside the live directory of the result**, that is, it would overwrite the already accepted receipt.
For a future assigned repair the right command is to direct it at an isolated copy of the directory
and not at `attempt-0001`. At the same time I rechecked the key invariant of this mode by my own means
independently: negative control No. 2 proves that a mandatory control that is not passed must bring the overall result down.

I did not launch the tests `dotnet test`: this assignment has no assigned test filter,
and the permanent tests of the trainability of embeddings **first train a model in their own environment**
(contract 157, the section "Why the existing save test cannot simply be launched"), which is directly forbidden by this work order.

## 9. My own format defect and its repair

The parent caught a real defect in my work: two of my evidence files were written
with Windows line ends, because of which the gate `git diff --cached --check` exited with code 2 and blocked the publication.
The cause: in PowerShell writing through `Set-Content` puts a carriage return by default.
This is a defect of the worker who created it, therefore I repaired it, and not by editing the result but **in the scripts themselves**:
the writer `Write-EvidenceText` is added to all three scripts; it outputs UTF-8 without a byte order mark,
LF line ends and no trailing spaces; then all the checks were **relaunched**, so that the evidence
was produced by the final version of the scripts and not patched afterwards.

The first bytes of each of my files and the result:

| File | Before | After |
|---|---|---|
| `codex-evidence.json` | `7b 0d 0a`, carriage returns 423 | `7b 0a 20`, carriage returns 0 |
| `codex-source-pin-recheck.json` | `7b 0d 0a`, carriage returns 214 | `7b 0a 20`, carriage returns 0 |
| `codex-negative-controls.json` | `7b 0d 0a`, carriage returns 41 | `7b 0a 20`, carriage returns 0 |
| `check-saved-evidence.ps1` | `23 20 d0`, carriage returns 0 | no changes, it was already right |
| `check-source-pins.ps1` | `23 20 d0`, carriage returns 0 | no changes, it was already right |
| `verify-saved-claims.ps1` | `23 20 d0`, carriage returns 0 | no changes, it was already right |
| `run-negative-controls.ps1` | `23 20 d0`, carriage returns 0 | no changes, it was already right |
| four corrupted copies of the inputs | four of them had carriage returns | all have 0 |

The total over all **27** of my files: byte order marks 0, carriage returns 0, trailing spaces 0,
all JSON parses.

The proof by the gate, the exact commands and the exit codes:

- `git diff --check -- <my 27 files>` → **exit code 0, not one remark**. The working tree is clean.
- `git diff --cached --check -- <my 27 files>` → **exit code 1, the remarks remained.**

The second command still complains not about my present files but about the fact that **my old versions lie in the index**,
which the parent had time to prepare for the publication before the repair. The proof is byte for byte:

| File | In the index (prepared before the repair) | In the working tree (after the repair) |
|---|---|---|
| `codex-evidence.json` | object `5afe81b8c2`, 18 158 bytes, carriage returns 423, the first bytes `7b 0d 0a` | 18 638 bytes, carriage returns 0, the first bytes `7b 0a 20` |
| `codex-source-pin-recheck.json` | object `89b980d457`, 9 968 bytes, carriage returns 214, the first bytes `7b 0d 0a` | 9 754 bytes, carriage returns 0, the first bytes `7b 0a 20` |

**What is needed from the parent:** prepare my files for the publication anew (the command that adds to the index is forbidden to me,
Git stays with the parent). After this the gate of the index will become clean: the content of the working tree is already checked.

Two reservations, so as not to pass off the desired as done:
- for `codex-source-pin-recheck.json` the difference is exactly 214 bytes, that is, exactly the number of carriage returns removed:
  the content was not changed, only the line ends, as was required;
- for `codex-evidence.json` the content **changed in addition**, and I say this directly: in the course of the relaunch
  I found and corrected my own error in the scope of the check. The first version counted 29 files as "saved files of the experiment",
  because it also picked up my own files of the check, and gave 6 false divergences.
  Now the scopes are separated: the 23 files of the experiment itself are checked for unchangeability, my 6 files of this check
  are excluded from this scope and named separately. The verdict after the correction: divergences 0, exit code 0.

I did not touch foreign files. In particular, about 299 captured logs in `qa-results/q03-execution/`
are not mine, and I did not touch them.

## 10. The limits of the conclusion

- **The native acceptance is UNRUN.** No native loading of the state, no repeated run of the experiment,
  no tests of the product were performed in this assignment.
- **The transfer into the product is held.** The recorded conclusion of the experiment "no edit of the product is required, the link being checked
  works correctly" is not refuted by this check, but it is not turned into a permission for a transfer either.
  The experiment's own receipt says: "not admitted at or below the limit of a constant answer".
- **Reproducibility today: no.** Three product files and the host of the experiment changed after the run (section 6).
- **One run, one seed.** The experiment did not evaluate the spread; it did not measure a separate cost of the arms.
  An independent check of the original run by another worker was not performed: this is recorded by the experiment itself.
- **The damaged shared start of another owner is not restored** and stays an obstacle for a repeated
  use of the permanent tests of the trainability of embeddings (section 3).

---

## The service fields

```text
subagent_id_or_NONE: UNKNOWN_IN_SUBAGENT
identity_instruction: do not use NONE
queue_row: Q012 / P11-PRIMARY-01
verdict: ROOT_ACCEPTED_SAVED_EVIDENCE_AND_BYTE_REPAIR_CANDIDATE
         (the decision about the acceptance is taken by the parent architect personally)

saved_artifact_inventory:
  experiment_saved_files: 23 / all exist / all are equal byte for byte to the published head
  lfs_pointers_instead_of_payload: 0
  bom_or_crlf_or_trailing_ws_in_saved_evidence: 0
  json_parse_failures: 0
  own_weight_or_checkpoint_files: 0  (the passport: "There is no full S1 for a restore in the attempt")
  donor_h64_rms_row_S0_weights: 320620 bytes, sha256 8721dd57…6d58fdec = the expected one, INTACT
  donor_p11_embedding_r29_S1_weights: 320618 bytes (320620 expected), DAMAGED, the owner is 29-D3 / plan 88, outside the scope of this task

byte_repair: NOT REQUIRED in the scope of this task.
  None of the experiment's own bytes were found lost or damaged: 23/23 files are intact,
  the experiment has no weight file of its own at all (this is recorded in the passport).
  The only damaged related file belongs to another owner and another write scope;
  its bytes were not restored, the content was not invented. The hashes before/after are not given,
  because not one byte of the evidence of the experiment was changed; the proof of this: mismatch_count=0.

new_model_or_native_calls: 0
  the proof by a difference: the counters in the saved file of the state (8 calls of the optimizer,
  59 forward and 9 backward passes of the model, 16 generations, 16 evaluating passes) are the same bytes
  as in the history of the project, before and after my work; the repeated byte check after all actions
  gives mismatch_count=0 over all 23 files, no new files appeared in attempt-0001;
  not one call of dotnet run / Start-Process / the host of the experiment / native Load was made.

checker_command:
  pwsh -NoProfile -File .../codex-review-2026-11-08/check-saved-evidence.ps1      -> exit 0
  pwsh -NoProfile -File .../codex-review-2026-11-08/check-source-pins.ps1         -> exit 0
  pwsh -NoProfile -File .../codex-review-2026-11-08/verify-saved-claims.ps1       -> exit 0 (30/30)
  pwsh -NoProfile -File .../codex-review-2026-11-08/run-negative-controls.ps1     -> exit 0 (4/4 mutants are rejected with exit 2)
  dotnet build experiments-v2/RP01-MICRO/P1101/Experiment.csproj -c Release       -> exit 0
own_checker_of_experiment: UNRUN: the mode of recomputing the receipt in Program.cs:125–126 was not launched
  (launching the host of the experiment is outside the permitted commands; besides, it writes into the live directory of the result).
discovery_proof: not applicable: dotnet test is not assigned in this assignment and was not launched;
  the permanent tests of the trainability of embeddings first train a model in their own environment (contract 157).

files_changed: only new files in experiments-v2/RP01-MICRO/P1101/results/codex-review-2026-11-08/
  codex-report.md, codex-evidence.json, codex-source-pin-recheck.json, codex-negative-controls.json,
  check-saved-evidence.ps1, check-source-pins.ps1, verify-saved-claims.ps1, run-negative-controls.ps1,
  negative-controls/mutant-1-coordinate-count/**, negative-controls/mutant-2-failed-control-hidden/**,
  negative-controls/mutant-3-arm-a-moved/**, negative-controls/mutant-4-lesson-prompt-byte/**
  (the build also refreshed the ignored bin/ and obj/ inside P1101)
experiment_card_modified: false
product_source_modified: false
agent_or_skill_files_modified: false
other_experiment_folders_touched: false

evidence_text_format: UTF-8 without BOM, LF, without trailing spaces, all JSON parses: 27/27 of my files
git diff --check -- <my files>: exit 0, remarks 0
git diff --cached --check -- <my files>: exit 1: the index contains my versions from BEFORE the repair,
  prepared by the parent earlier; a repeated preparation for the publication by the parent is required

native_acceptance: UNRUN
transfer_status: HOLD
git_authority_seen: parent_only
git_commands_run: read-only: git status, git diff, git log, git show, git cat-file, git rev-parse, git ls-files
git_write_or_ref_commands_run: false
git_directives_emitted: false
verification_blocked: NONE

claim_scope:
  PROVEN: the saved evidence of the experiment is intact byte for byte (23/23); both recorded fingerprints
    of each of the 12 product sources are truthful (24/24); 11 numeric statements are derived anew
    from the saved bytes and matched; 30 controls of consistency are passed; the checker is able
    to refuse (4 negative controls); today's source of the host of the experiment builds.
  NOT PROVEN: the mastering of the training material (2 of 4 before and after); generalization (the constant answer "plus");
    the restoration of the state (the experiment did not save the full weights); reproducibility today
    (three product files and Program.cs changed after the run); the native acceptance; the admission of the transfer;
    the quantities that only a run can give (1088 coordinates, 0.0606851, 0.00396260, the verdict of the oracle):
    they are compared for consistency but cannot be rederived from outside.
```
