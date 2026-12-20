# A reading of the card and of the evidence: questions 1, 2 and the question about two attempts

An analysis of the fifty-second row of the queue of experiments (the identifier Q052), the experiment "what is created from a right translation pair" (the card P52, the subcase "marks of the rules from the rejected variant against verified marks of the right side", the designation P52.1, the acting experiment P52-PRIMARY-01).

I started nothing. Everything below is a reading of saved files and of the live code.

## Question 1. What the experiment asked

**The hypothesis (in the words of the card).** "The annotation of the rejected side must not set the correct training address". In human words: a training pair has two sides, the correct translation and the rejected one (deliberately wrong as an illustration, with the tag "why it is wrong", for example `[RULE: TENSE_PRESENT]`). A lesson is put into the memory by an address (a signature string), and the rule tag is appended to this address. If the tag is taken from the rejected side, then for a pair about tense it names the OPPOSITE tense, and the lesson will land at an address with a wrong label.

Evidence: the card, line 114 "Hypothesis / limit of the conclusion: P52.1: the annotation of the rejected side must not set the correct training address" -> read.

**The factor (the only thing that changes between the arms).** The source of the rule tag that is appended to the address of a lesson.

**The arms.**
- Cold: an untrained machine (the control "what the machine can do without training").
- A: the product builder of the training package as it is (the tags are extracted by a regular expression from the text of the rejected variant).
- B: the same builder, but the tags are taken from a pinned list of verified tags of the correct side (t1: TENSE_PAST, t2: TENSE_PRESENT).

Evidence: the card, lines 119–121 "The assigned comparison: A native Structural-mode builder. B changes only the source of RuleTags to a pinned manifest verifiedTags of these two TRAIN rows; chosen/rejected/word mappings/order as before" -> read.

**The data.** Training: two pairs: «Он проверил файл» -> "He checked the file" (rejected: "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]") and «Он проверяет файл» -> "He checks the file" (rejected: "He checked the file [WRONG: tense] [RULE: TENSE_PAST]"). The exam: the same two rows and the same two with a closing full stop; the reference is the tense of the verb and the full correct translation.

Evidence: the card, lines 116 and 121; `attempt-0001/before.json` fields `train_pairs` and `exam_panel` -> they match word for word.

**The budget.** 12 unit lessons (2 arms × 2 pairs × 3 records), 12 calls of the flow (4 cold + 4 A + 4 B), 2 readings of the parse per arm = 4.

Evidence: the card, line 123 "Budget: 2 arms×2 pairs×3 records=12 Unit-lessons;4 cold+4 A+4 B=12 Flow. 2 native Tokenize readbacks per arm=4; 16 readings in all" -> read.

**What counts as a confirmation (the controls and the criteria of the card, line 125).** To show the actual signatures of the training rows and the reading of the parse after the training; the mere appearance of the right tag string does not equal a correct translation, exact answers are counted separately; "Source tokenization already distinguishes the tenses: NO_CONTRAST is possible, this is not a reason to change the data"; "Any measured improvement of a useful indicator is a success of this indicator and of the domain, with the deteriorations next to it. 0→0 without an acquired skill is not a training result".

**The acceptance line (the block "Acceptance after the audit of 30 October 2026", lines 56–62).** "P5201 is done: address labels 0/2→2/2, mutation 0/2; an exact translation 4/4 in all the compared trained arms. By the text this is KEY_SHAPE_ONLY/NO_CONTRAST; production BuildRuleTags(pair.Rejected) is not changed by this experiment." Plus three checks:
- P52-ADDRESS-VS-TRANSLATION: the positive one: a correct verified tag gives the assigned address with the sides of the pair unchanged, known requests keep their text; the negative one: a substituted tag changes the address but does not increase the "quality gain".
- P52-CHECKPOINT-BYTES: the full state is saved as bytes/structure, a hash alone does not allow it to be imported; a new process restores the records and the answers.
- P52-SINGLE-USE-ENTRY: one atomic launch, the claim (execution.claim) is not removed unconditionally.

**Is the acceptance line fulfilled.**
- The numbers of the line "0/2→2/2, mutation 0/2, 4/4" are fulfilled by the first attempt (see `02-numeric-recheck.md`, all are recounted).
  Evidence: `attempt-0001/metrics.json` -> `address_label_correct_a=0`, `address_label_correct_b=2`, `address_label_correct_b_mutated=0`, `scores.a.Exact=4`, `scores.b.Exact=4`.
- P52-ADDRESS-VS-TRANSLATION: the positive and the negative acceptance are fulfilled by the first attempt: B gives the right address 2 of 2 with the same sides of the pair; the substitution of the tags drops the address 2→0 and does not change the answers 4→4.
  Evidence: `attempt-0001/metrics.json` section `mutation_sensitivity` -> `address_label_before=2`, `address_label_after=0`, `exact_before=4`, `exact_after=4`.
- P52-CHECKPOINT-BYTES is NOT fulfilled by either attempt: the evidence has no bytes of the state, only SHA-256 fingerprints and counters of the records; there is no restoration by a fresh process.
  Evidence: the keys of an arm in `attempt-0001/arms.json` that contain the word State/Checkpoint/Export -> exactly `StateSha256Before`, `StateSha256After`, `StateChanged`; in `attempt-0002` there are only the counters `TokenizerMemoryCells`, `ExecutorExactMemoryCells`.
  Limitation: this criterion was added to the card on 30.10 after the run (the block itself says "the already paid receipt and its source data are preserved"), that is, it is retroactive.
- P52-SINGLE-USE-ENTRY: the claim `execution.claim` is preserved (pid 2776, start 2026-10-30T06:32:11Z), the script records the start and the end of the process (`Run-Experiment.ps1` lines 218, 226). I neither launched nor checked the admission mechanism itself.

## Question 2. Exit code 9

**Where it is set.** `experiments-v2/RP01-MICRO/P5201/Program.cs`, line 891: `var exitCode = problems.Count == 0 ? 0 : 9;`. The list `problems` is filled by the guards of the program (lines 777–884): a mismatch of the copy, a shortfall of lessons, an empty memory, the absence of an acquired skill, the limit of a constant answer not exceeded, an unreachable address, insensitivity to a substitution, the number of records, the absence of signatures. Separately: 8 is an exception (lines 731–742, status FAILED), 2 means that the results directory was not passed (line 715). The launch script passes the code of the child process outwards without changes (`Run-Experiment.ps1`, lines 224, 228, 280) and writes it to `run-exitcode.txt`.

Evidence: `sed -n '891p' Program.cs` -> the line above; `xxd run-exitcode.txt` -> `39 0a` ("9" and a line feed).

**Which guards fired.** Exactly two (lines 864 and 875):
1. «адресный путь не достигнут ни одной строкой экзамена ни в одном плече» ("the address path is not reached by any exam row in any arm"): the full address of a lesson with the appended tag is unreachable by an ordinary request (0 of 4 in A and in B);
2. «проверка чувствительности не уронила метрику плеча B» ("the sensitivity check did not drop the metric of arm B"): with permuted tags the answers are 4→4 and the tense 4→4, although the address label fell 2→0. The guard deliberately counts only the answers (`mutationSensitive = mutationDroppedExact || mutationDroppedTense`, line 873), so that a contrast by the address cannot be passed off as a contrast by the answers.

Evidence: `attempt-0001/status.json` field `problems` -> exactly these two texts; `run-stdout.log` -> «проблем: 2» (the number of problems), «код выхода: 9» (the exit code).

**An honest signal or a breakage.** An honest signal, not a breakage: the status is COMPLETED, all five arms were executed, all six evidence files are written, the error stream is empty (0 bytes), the build succeeded. The meaning of code 9 is exact: "the measurement is completed, but the assigned comparison by the answers is insensitive to the factor, and nobody reads the recorded address". This is NOT "the hypothesis was not confirmed" as a whole: on the axis of the address the hypothesis is confirmed (A 0 of 2, B 2 of 2); it is not confirmed on the axis of the text of the translation, and the program refused to call such a comparison sensitive.

Evidence: `run-stderr.log` size 0 bytes (sha256 of an empty file e3b0c442…); `status.json` `execution_status=COMPLETED`.

Limitation: the heading of the index row "exit_code=9; no contrast in the final answers" is literally true, but without an explanation it reads as a failure of the run. There is no explanation either in the row or in the card.

## The question about the two attempts

| | The first attempt (attempt-0001) | The second attempt (attempt-0002) |
|---|---|---|
| Date of completion | 2026-10-30 06:35 UTC | 2026-11-09 09:52 UTC |
| Publication commit | cbf3b1d834c (30.10) | 8095693765f (09.11) |
| Snapshot of the product code | 703e3c5dd3a (from `_runners/.../head.txt`) | the parent of commit 8095693765f; it already contains the transfer 1c6eb412af3 (01.11) and the reconciliation of the tags 0213a843012 (09.11) |
| Host of the run | `Program.cs` through `Run-Experiment.ps1`, a separate process | the test class `Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs` through `dotnet test` |
| The arm "as it was" | the product builder as it is (the tag from the rejected side: the product of that time) | a copy of the tag extractor REMOVED from the product (`src/RejectedAnnotationAddressArms.cs`), its result is fed into the field of the verified tag of the PRESENT product builder |
| Controls | the limit of a constant answer; a copy with the factor switched off; a permutation of the tags (B-MUT); 16 address probes | a cold panel; the control "one source, one address"; a neutral pair; an empty body of a tag. There is NO permutation of the tags and NO control of the copy |
| Main result | address: A 0 of 2, B 2 of 2; answers 4/4 in both; code 9 | address: before 1 of 4, after 3 of 4 (the limit of a constant answer is 2 of 4); answers 4/4 in both; code 0 |
| State | only SHA-256 and counters | only counters |
| Second carrier | the logs of the run in `_runners/` (tracked by git) | `raw/run-train.stdout.txt`, written by the same test |

Evidence: `git log -- results/attempt-0001` -> the only commit cbf3b1d834c; `git log -- results/attempt-0002 src` -> the only commit 8095693765f; `git merge-base --is-ancestor 0213a843012 8095693765f` -> yes; `git merge-base --is-ancestor 1c6eb412af3 ...` follows from the date 01.11 < 09.11 and from the history of the builder file.

**Which attempt is current.** The second: it is the last completed measurement for the row, with the real product builder and with the units trained by their own method, with exit code 0 and a confirmation of the hypothesis by the named indicator (the address). The first is not cancelled: it alone contains the control of the fidelity of the copy and the permutation of the tags, that is, the proof that the axis of the answers is blind to the factor. Both must be visible from the row.

**Does the index row point to the right attempt.** No, not fully. Row 252 refers only to the receipt of the first attempt and says "All attempts/digests: reconciliation 116", while the register of the reconciliation (dated 01.11) contains exactly one receipt of this row, that of the first attempt. Neither the index row nor the card says a word about the second attempt.

Evidence: `grep -c 'P5201' registry-reconciliation.json` -> 1, the path `.../attempt-0001/status.json`; `grep -i -E 'attempt-0002|втор(ая|ой) попытк|8095693' P52-semantic-annotation.md` (it also searches for the words "second attempt") -> empty.

Limitation: this is a gap in the documents and not a scientific one. The second attempt does not contradict the first but supplements it with the reason for the absence of contrast (the exact memory answers before the address does).

A separate subtlety of the second attempt, important for the limits of the claims: its arm "before the correction" is not the historical product byte for byte. The tag bodies extracted from the rejected side are fed into the field `VerifiedRuleTags` of the present builder, which canonicalizes them and reconciles them with the parse (it removes features that are meaningful only in the past tense). In the first attempt the product did not remove such features: the address kept `RU:TENSE:PAST|RU:VERB_GENDER:MASC|...` next to the contradicting `RULE:TENSE_PRESENT`.

Evidence: `src/RejectedAnnotationAddressArms.cs` lines 150–155 `armPairs.Add(pair with { VerifiedRuleTags = harvested.Value! })`; the live builder lines 115–136 (the canonicalization and `ReconcileTrainedTags`); `attempt-0001/after.json` -> `address_labels.a[0].StoredSignature` contains both `RU:TENSE:PAST` and `RULE:TENSE_PRESENT`.
