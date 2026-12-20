# The experiment "a training at a right but weak choice" (the card WIKI-MARGIN-01, number 14) is performed: a defect is found, there was no training at all

**What this was.** The condition under which a lesson gets to a real update of the weights was checked. The present logic skips a lesson if the predicted class already matched the expected one. On a zero model all the scores equal zero, and the first maximum is the label with the index 0, that is, exactly "training of the router of wiki requests". For a lesson of this same class the condition is fulfilled at once, the lesson is skipped, and so for all 18 epochs. Arm A is the present logic; arm B is the same update but by the margin: the best score among all the classes except the expected one is taken, and if the difference is less than 0.10, the update is performed. One factor, the rest is the same (15 labels and their order, 18 epochs, the rate 0.14, the same features, the reader and the thresholds of the inference). The threshold 0.10 is set in advance and was not selected by the examination.

**The main fact.** Arm A made **0 updates over 36 presentations**: the state remained zero (features 0, non-zero parameters 0), and all four examination rows got a refusal with zero confidence. This is not a failure of the start, the arm went through completely. This is precisely the measured defect: at an "already right" answer no trained state arises.

**The result (4 held-out rows, the training from a zero state).**

| Indicator | A (the present logic) | B (by the margin) |
|---|---:|---:|
| Real updates of the weights | **0** | **1** |
| The state changed | no | yes |
| Right choice of the route and of the target unit | 0 of 4 | 2 of 4 |
| Erroneous choice | 0 of 4 | **2 of 4** |
| Refusal of a decision | 4 of 4 | 0 of 4 |
| The group "training of the router" | 0 right of 2 (refusals) | **2 right of 2** |
| Negative domains (translation, trip) | refusals | **both wrong** |
| Parameters of the state | 15 (all zero) | 240 |

**The gain:** the training became an actual one, one update, and the target group is decided rightly 2 of 2 with a margin of 0.23–0.24. The edit does not "train more": after one update the margin exceeded the threshold, and the other 35 presentations were skipped; it trains where otherwise nothing is trained at all.
**The deteriorations next to it:** both outside domains went from a safe refusal to a confident wrong choice (0 → 2 erroneous). The decrease of the refusals from 4 to 0 is not considered a success: the safe refusals were replaced by wrong decisions. The state and the consumption grew: parameters 15 → 240, the snapshot 1 256 → 4 474 bytes, the allocations +3 072 bytes, the peak of the process +20 480 bytes. The time of the arms must not be compared: A made not one update, its 2.70 ms against 2.05 ms of B is a different work and not a speed-up. The processor time of both is 0 ms, below the resolution of the measuring instrument.

**The three statuses separately:** the execution is COMPLETED (all the stages, the exit code 0, both arms are executed); the validity of the training is VALID_FOR_NAMED_UNIT (B was trained from a zero state, the reader is the same as in the training run; the result 0 → 0 of A is the measured defect of the criterion and not an arm not executed); the hypothesis is SUPPORTED_FOR_NAMED_METRIC for the group "training of the router" and for the very fact of the training, but **not** as a readiness for an integration, because of the regression of the outside domains.

**What is written to the disk** (into the assigned directory `experiments-v2/RP01-MICRO/WM01/results`): the Russian report `report.md`, the candidate of a transfer `candidate.md`, this report for you, the raw data of both arms, the snapshots of the states before and after, the comparison and all the logs. Plus one record in the register of necessary changes. There was one start (the handle of the background task `bkgkup2qn`, the issue at 06:13:25), the waiting is one blocking waiting for the same handle. By your rule I removed the check of the checksums of the copies from the scenario; this is recorded in the technical report as a deviation from the recipe of the card. I did not touch the card itself, other experiments and the product code.

**What the experiment did not prove:** the fitness of the edit for sets mixed by classes; the preservation of the behaviour on outside domains, which is broken here; the cost in a real volume (here one update of 36 possible ones worked); a benefit for the common product router. A one-class training set by itself inclines any classifier that has been trained to the only class, therefore the regression of the negative domains is expected and is not separated from the effect of the set; for it a separate experiment with a balanced set is needed.

**About Git.** I did not commit: the card forbids the executor of the experiment to work with the history of commits, push and CI. The files are tracked and are not ignored, the branch is `codex/dpo-implementation`. Say so, and I will commit both experiments in one slice.

**The next one.** By the index this card is followed by the experiment "the admission of a negative lesson → the learned rules of the checker" in the domain of translation (N60-E1, number 15). Say "go on", and I will proceed.
