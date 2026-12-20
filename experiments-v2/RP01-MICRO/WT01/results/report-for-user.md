# The experiment "new subjects of the domain" (the card WIKI-TAXONOMY-01) is performed: the training worked

**What this was.** It was checked why the trainable choice of a route in the documentation of the project is not able to learn new subjects. The reason is found in the code: a lesson is written into the coordinate of the class taken from the list of labels, and two new subjects are not in this list, therefore their lessons physically went into the coordinate "this is not our domain". Arm A is the present logic with 15 outputs, arm B is the same 17 outputs with two labels at the end, an explicit index of the negative class and two branches of the decoder. One factor, the other conditions are the same (18 epochs, the rate 0.14, the same features and order of the lessons).

**The numbering, a divergence worth knowing.** You named "No. 11", but in the single index another experiment stands under the number 11 (the corrected setting of the selection of input files), and WIKI-TAXONOMY-01 is number **13**. This is a trace of the outdated pointer "next No. 11", which the author already deleted from the neighbouring card. I took the card by its name; it is unambiguous, and the card of the collision of corrections says directly: at a direct instruction to proceed the next ID is exactly WIKI-TAXONOMY-01.

**The result (6 held-out rows, the training from a zero state).**

| Indicator | A (15 classes) | B (17 classes) |
|---|---:|---:|
| Right choice of the route and of the target unit | 2 of 6 | **4 of 6** |
| Erroneous choice | 4 of 6 | **1 of 6** |
| New subjects (boundaries of the system + a cross-level graph), 4 rows | 0 right, 4 confidently wrong | 3 right, 1 postponed |
| The old subject "tracing of code" | right | right |
| The negative control "translation" | right | **wrong** |
| Updates of the model | 3 | 7 |

**The gain:** the new subjects became trainable and were really learned; the errors became four times fewer; the old positive class is preserved.
**The deteriorations next to it:** the negative control broke, the request for a translation drove off into a new subject; one refusal of a decision appeared; the state grew (parameters 570 → 935, the snapshot 9 224 → 14 885 bytes, the allocations +7 024 bytes). The time and the processor time must not be compared: a difference of 0.02 ms is noise, and "0 ms against 15.6 ms" is exactly one tick of the system timer, that is, the limit of the resolution.

**The three statuses separately:** the execution is COMPLETED (all the stages, the exit code 0); the validity of the training is VALID_FOR_NAMED_UNIT (a zero state → a trained one, there are updates, the reader is the same as in the training run); the hypothesis is SUPPORTED_FOR_NAMED_METRIC by the share of right and of erroneous choices.

**What is written to the disk** (into the assigned directory `experiments-v2/RP01-MICRO/WT01/results`): the Russian report `report.md`, the candidate of a transfer `candidate.md`, the raw data of both arms, the snapshots of the states before and after, the comparison and all the logs. Plus one record in the register of necessary changes, as the card requires at a useful measured gain. There was one start (the handle of the background task `bsbpvdkfq`, the issue at 05:57:15), the waiting is one blocking waiting for the same handle; there were no repetitions. The temporary file that I used for the addition to the register is deleted, this is checked by a reading.

**What the experiment did not prove:** a generalisation beyond the English paraphrases of commands; the fitness for the common product router (it still calls a static choice); the preservation of old snapshots at a loading by position. The regression of the negative control is a separate open question, not noise.

**About Git.** I did not commit: the card directly forbids the executor of the experiment to work with the history of commits, push and CI. The files lie tracked and are not ignored, the branch is `codex/dpo-implementation`. Say so, and I will commit and push in one slice.

**The next one.** By the index this card is followed by the experiment "an update of the trainable state at a right but weak choice" (WIKI-MARGIN-01, number 14). Its attempt is also a one-time one, therefore I start by your word: say "go on", and I will proceed.
