# The experiment "the next lesson does not erase an earlier learned plan" (card RETENTION-M1-01, number 17) is performed: the loss of a skill is reproduced and removed

**What this was.** The domain is orchestration: the model chooses which learned plan of handling a query to output. A real corruption of the memory was checked: when for one and the same route a **second** lesson with another wording comes, the previous connection is overwritten, because the features of the route are assigned as a whole and not merged. The arm "control" is the original logic; the arm "change" is the same logic, but the input features of a route are merged by taking the maximum for each token. One factor: two places of one training method; the second changed file is identical byte for byte in both arms.

**The old skill was shown before the intervention**: this is an obligatory condition of an experiment on retention. After two common lessons both arms answer the retention task right, and their states are **identical byte for byte** (one semantic hash). Only after the third lesson do the states diverge.

**The result (4 tasks, 8 answers per arm).**

| Task | Control: before → after the third lesson | Change: before → after |
|---|---|---|
| RQ1, retention of the old plan | right → **wrong**: answered with the route of another task, LAB-B, and with another task's plan body | right → **right** |
| RQ2, the new paraphrase (acquisition) | wrong → right | wrong → right |
| RQ3, the competing route | right → right | right → right |
| RQ4, the negative query | right → right | right → right |
| **Right of 4 in total** | 3 → **3** | 3 → **4** |
| Input features of the route, tokens | 0 → 8 → **8** (the old ones are overwritten) | 0 → 8 → **12** (merged) |

**The gain:** after the next lesson of the same route the original logic **loses** the old plan: to a query about the journal of approvals it outputs a plan about receipts. The edit keeps this skill and in the process does not hinder learning the new wording and breaks neither the competing route nor the negative query: 4 of 4 against 3 of 4. The mechanism is confirmed not only by the count of the answers but also by the structure of the state: in the control the number of the input features remained 8, in the change it became 12.

**An important observation about the measurement:** the total share **hides** the loss. In the control it is "3 of 4" both before and after: the acquisition of the new paraphrase compensates for the loss of the old one in the sum. The loss can be seen only from the transition of the task RQ1 itself. This is exactly what the card warned about.

**The deteriorations and the limits, honestly:** the price of the edit is a growth of the memory of the features (here +4 tokens per route), and it will grow with each new paraphrase. In time the differences are within tens of milliseconds in one process: the training 47.7 against 51.6 ms, the answers 49.8 against 75.6 ms, while the allocations of memory over the training turned out to be **smaller** in the change (47 448 against 70 896 bytes), although there is more work. Such a contradiction means that at this scale the meter is dominated by the start-up and the just-in-time compilation and not by the factor: I record these axes as observations and not as a proved price. Only the structural price measured by the number of the features is reliable. And the main limitation in meaning: the experiment covers **two agreed** wordings of one plan; if the next lesson **corrects** the previous one, the merging may keep what is outdated: this is a separate task.

**Three statuses separately:** the execution is COMPLETED for both arms, the budget matched exactly (3 lessons, 8 answers and 3 snapshots per arm; an assessment with an outside rubric, the saving and the loading of a state, the optimizer, a warm-up and repetitions are 0); the validity of the training is VALID_FOR_NAMED_UNIT (the skill is shown before the intervention, the states of the arms are identical before the third lesson, the lesson writes the memory and the answer reads it); the hypothesis is SUPPORTED_FOR_NAMED_METRIC on the retention of the old skill.

**How it is assembled.** The copy of the logic is in the project of the experiments: five files of the wiki domain plus the operation result and seven records of the contracts of the core word for word; in the copy of the machine only the base interface of the learning machine and one unused method are removed: the bodies of the training, of the answer, of the admission and of the snapshot are not touched. The two arms are built as separate executable files, each knows its own variant and refuses to start under the other one.

**What is written to the disk** (`experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01`): [the technical report](experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report.md), [the candidate of the transfer](experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/candidate.md), this report, and for each arm all 8 raw answers with the full result, three snapshots of the state with the semantic hashes, the receipts of the training, the costs and the passport of the run. I did not touch the card, other experiments and the product code; I did not check the checksums, under your rule; the subcase "the conformity of the chosen flow" (IDENTITY-M1-01) was not started: it was not assigned.

**The next.** According to the index, the next experiment after this card is "the recording of the context of a word in training the dictionary of translations" (T-TRAIN-CONTEXT-01, number 18). Say "go on" and I will go.
