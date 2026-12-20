# An honest count of the transfer queue, derived from the files: 9 November 2026

This is a count computed anew from zero over two files. Not a single former number from the correspondence
is used as a basis: in particular, the number "done 44 of 131" is not reproduced
and is not confirmed below: it mixed two different queues (transfers and experiments), which have
different denominators (117 and 131).

## The short answer: two numbers

**The first number is the transfer queue: 37 of 117 rows are closed.** The remaining 80 rows are open:
49 partial with a named remainder, 30 not done or waiting for a decision, 1 ambiguous.

**The second number is the experiment queue: 131 of 131 rows have a recorded result**, but
60 of them inside their own text directly name a remainder, a repeat or unprovenness.
A recorded result of an experiment is not an accepted transfer.

The main warning: these two numbers must not be added and must not be divided one by the other.
These are two different queues with different units of accounting. Recording the result of an experiment transfers
nothing into the product.

## The counting method: how exactly I counted

### What turned out to be wrong in the setting of the task

The task assumed that the registry rows carry a state class in prose in a field of the form
"class: **transfer done**". **This is not so, and I did not fit the count to this expectation.**
Verbatim, `класс:` (class:) occurs in the registry only **4 times** (of them "a bounded product
piece" twice, "the narrow part is transferred, the generalization is closed" and "transfer done" once
each), and none of these four cases is a field of a queue row: they are explanations
in the prose of the sections.

The real structure is different. The registry is not one big table, but a document of many
sections. The executable queue lives in one section "All work items: one action for each
row" (file lines 128–244), and the state of each row is carried by **two separate columns**:

- the column "Executor action and transition": what to do now, in capital letters;
- the column "What already exists in the code": what is implemented as of today;

plus **late notes of personal acceptance**, appended on 8 and 9 November, which override
both columns and directly say that the former text is kept as historical.

Therefore I counted by the action column, corrected by the acceptance notes, and separately
gave the raw count by the column "what already exists in the code", so that the divergence is visible.

### The boundaries of the queue

There are exactly **117** rows in the executable table: these are 66 rows of the first group of addresses
(Q01–Q66), 48 rows of the second group (R01–R48) and three late added rows of November
(addresses 122, 123, 124). The sum 66 + 48 + 3 = 117 agrees. Of them 114 are the original
subject list, which the registry itself describes in the section "What the original 114
rows mean"; the three November rows are added beyond it.

## All encountered wordings: verbatim, as they are

### Wordings of the action column (13 of them, 117 rows in total)

| Wording verbatim | Rows |
|---|---:|
| «ДЕЛАТЬ НАЗВАННЫЙ ОСТАТОК.» (DO THE NAMED REMAINDER.) | 35 |
| «ПРИОСТАНОВЛЕНО.» (SUSPENDED.) | 24 |
| «ЗАКОНЧИТЬ АДРЕСНУЮ ПРИЁМКУ.» (FINISH THE ADDRESSED ACCEPTANCE.) | 20 |
| «ПРОПУСТИТЬ: ПРИНЯТУЮ ЧАСТЬ СОХРАНИТЬ.» (SKIP: KEEP THE ACCEPTED PART.) | 20 |
| «СВЕРИТЬ СОХРАНЁННОЕ.» (RECONCILE THE SAVED.) | 4 |
| «ДЕЛАТЬ.» (DO.) | 3 |
| «ДЕЛАТЬ ТОЛЬКО УЗКИЙ СРЕЗ.» (DO ONLY THE NARROW SLICE.) | 3 |
| «СОХРАНИТЬ ПРИНЯТОЕ И ПРОПУСТИТЬ.» (KEEP THE ACCEPTED AND SKIP.) | 2 |
| «ДЕЛАТЬ НАЗВАННЫЙ РЕМОНТ.» (DO THE NAMED REPAIR.) | 2 |
| «СОХРАНИТЬ ПРИНЯТУЮ ЧАСТЬ И ПРОПУСТИТЬ.» (KEEP THE ACCEPTED PART AND SKIP.) | 1 |
| «ИСПРАВИТЬ ПОТЕРЮ РАЗЛИЧИЯ ОТВЕТОВ.» (FIX THE LOSS OF THE DISTINCTION OF ANSWERS.) | 1 |
| «ДЕЛАТЬ НАЗНАЧЕННЫЙ РЕМОНТ ФАЙЛА.» (DO THE ASSIGNED REPAIR OF THE FILE.) | 1 |
| «ЖДЁТ Q04.» (WAITS FOR Q04.) | 1 |
| **Total** | **117** |

Agreement check: 35 + 24 + 20 + 20 + 4 + 3 + 3 + 2 + 2 + 1 + 1 + 1 + 1 = **117**, it agrees.

### Wordings of the column "what already exists in the code" (8 of them, 117 rows in total)

| Wording verbatim | Rows |
|---|---:|
| «Не реализовано.» (Not implemented.) | 49 |
| «Механизм реализован.» (The mechanism is implemented.) | 46 |
| «Частично реализовано.» (Partially implemented.) | 16 |
| «Назначенный механизм и его проверка выполнены.» (The assigned mechanism and its check are done.) | 2 |
| «Механизм реализован; опубликована авторская приёмка.» (The mechanism is implemented; the author's acceptance is published.) | 1 |
| «В работе с 8 ноября 2026, прогон на новом основании идёт.» (In work since the November date, a run on a new basis is going on.) | 1 |
| «Испорчено в опубликованном дереве.» (Corrupted in the published tree.) | 1 |
| «Уже написано:» (Already written:) | 1 |
| **Total** | **117** |

Agreement check: 49 + 46 + 16 + 2 + 1 + 1 + 1 + 1 = **117**, it agrees.

### Wordings of the notes of personal acceptance (15 rows)

There are exactly **15** notes of personal acceptance by the parent architect, of three kinds verbatim:

- «названный остаток ПРИНЯТ лично — ROOT_ACCEPTED» (the named remainder ACCEPTED personally), «ПРИНЯТО лично — ROOT_ACCEPTED» (ACCEPTED personally),
  «строка ПРИНЯТА лично — ROOT_ACCEPTED» (the row ACCEPTED personally): 3 rows;
- «ROOT_ACCEPTED 8/9 ноября 2026 (родитель-архитектор, личная проверка фактического диффа, только чтение)»
  (ROOT_ACCEPTED with the November dates; parent architect, personal check of the actual diff, read only): 11 rows;
- «ROOT_ACCEPTED_МЕХАНИЗМ 9 ноября 2026, **НО СТРОКА ОСТАЁТСЯ ОТКРЫТОЙ**» (ROOT_ACCEPTED for the mechanism with the November date, **BUT THE ROW STAYS OPEN**): 1 row.

The last wording is the only one that directly contradicts itself in the sense of the
grouping: the mechanism is accepted, while the row is declared open. I did not hide this row in
a convenient group, but moved it into the group "ambiguous".

## Table of numbers number one: the transfer queue, 117 rows

Grouping by the action column, corrected by the notes of personal acceptance.

| Group by meaning | Rows | What it consists of |
|---|---:|---|
| Transfer done | **37** | 23 rows with the action removed ("skip, keep the accepted part" 20, "keep the accepted and skip" 2, "keep the accepted part and skip" 1) + 14 rows with a personal acceptance of 8–9 November |
| Transfer partial with a named remainder | **49** | "do the named remainder" without acceptance 23, "finish the addressed acceptance" 20, "do the named repair" 2, "do only the narrow slice" without acceptance 2, "assigned repair of the file" 1, "fix the loss of the distinction of answers" 1 |
| Transfer not done or waiting for a decision | **30** | "suspended" 24, "reconcile the saved" 4, "waits for Q04" 1, the row with corrupted bytes in the published tree 1 |
| Ambiguous | **1** | the row about the domain functions of neighbour search, where the mechanism is accepted, while the row is declared open (address Q12, file line 142) |

**Agreement check: 37 + 49 + 30 + 1 = 117, it agrees.**

### The only decision left to my judgement, and the number under the other decision

In the group "transfer done" 14 rows are accepted by a note of 8–9 November. For two of them
(the row about distinguishing the build and the launch, address Q03; the row about accounting for a doomed child
by the parent's record, address 123) it is directly written "the current state of the row: accepted".
For the other 12 it is written "accepted personally by the actual diff", but the action column
still reads historically, as "do the named remainder".

I counted these 12 as a done transfer, because the personal acceptance of the parent architect
by the actual diff is exactly the binding verdict, while 9 of the 15 rows have a direct
note next to them that the former text is historical. **But this is a decision, not a fact from the file, therefore**
**I also name the second number: if only the named part is counted as accepted, and the row is left**
**open, then 25 are done, 61 partial, and the sum 25 + 61 + 30 + 1 = 117 also agrees.**

Here are these 12 rows, so that you can check the decision yourself (addresses and file lines):
Q06 (136), Q07 (137), Q08 (138), Q09 (139), Q10 (140), Q13 (143), Q14 (144), Q15 (145),
Q16 (146), Q19 (149), Q20 (150), and also the row about the search for the real shell host,
address 122 (131).

### The raw divergence, which I did not hide

If one counts strictly by the column "what already exists in the code", only
49 rows look done (46 "the mechanism is implemented" + 2 "the assigned mechanism and the check are done" +
1 "the author's acceptance is published"), while 49 rows are "not implemented". This divergence
is not an error of the file: for all 15 accepted rows the state column **is outdated**: it describes
the state before the acceptance. The rows themselves say so. Therefore the state column is not fit
as a scale of completion, while the action column corrected for the acceptance is fit.

## Table of numbers number two: the experiment queue, 131 rows

| What I counted | Rows |
|---|---:|
| Total rows of the table starting with an experiment designation | **131** |
| Carry a mark of a recorded result | **131** |
| Inside their own text directly name a remainder, a repeat, unprovenness or an open boundary with the words «требует» (requires), «повтор» (repeat), «не доказано» (not proven), «остаток» (remainder) | **60** |
| Contain only a pointer to the next experiment («NEXT»), without remainder words | **8** |
| Carry neither a remainder word nor a pointer: only a recorded result | **63** |

**Agreement check: 60 + 8 + 63 = 131, it agrees.** And separately: rows with a recorded
result are 131 of 131, that is, rows without a result mark: **there is not a single one**.

A reservation about the counting method: the word «NEXT» in this file is almost always a navigation
pointer to the next experiment, not a sign of a remainder. Therefore I counted it as a separate
row of the table, rather than dumping it into the remainders: if «NEXT» is counted as a sign of a remainder, as it was
in the setting of the task, then the remainders come to 68, and the clean records 63, and 68 + 63 = 131
also agrees. The first split is more honest.

The conclusion on this queue: "131 of 131 recorded" is the completeness of **the log**, not the completeness
of the transfer. The experiments file itself directly calls itself a queue of experiments, not a queue of transfer.

## Reconciliation with the publication history: what moved last

By the twenty last snapshots of the canonical branch (all of 9 November 2026) it is visible that
the work goes **in parallel over two queues, and there are fewer transfers into the product in them**
**than records about experiments**:

| What was published | Snapshots of 20 |
|---|---:|
| Rows of the experiment index (the experiment queue file) | 8 |
| Rows of the transfer registry | 6 |
| Product code together with a registry row | 4: the translation area (3) and the code-meaning area (1), plus the project wiki area (1 of the six registry ones) |
| Rules and proofs, without product code | 3 |
| Acceptance of a card and other things without an edit of either queue | 3 |

The three latest snapshots in time are the mending of my own violation of the pre-commit
check, an addition to the owner's rules and the restoration of the test directory, that is,
**not a transfer**. The last product transfer in these twenty is the delivery of a verified
correction to the translation unit as a lesson.

## The list: the next candidates for transfer by the owner's rule

The rule is applied verbatim. The first queue is a significant improvement of more than five percent
without a significant deterioration on other axes, where a growth of processor time is not counted
as a hindrance; or the correction of an obvious logical error of diagnostics, of saving and
of restoring the right answers. The second queue is a small improvement without a significant
deterioration, especially in accuracy, training time, memory, disk space, speed of
restoration and speed of writing.

All ten are from among the open rows; the rows already accepted and the suspended ones are excluded.

| No. | Human name | Registry row | Queue and why | Measurement that confirms it |
|---:|---|---|---|---|
| 1 | The hierarchical lesson contains the right last target | address R04, file line 200 | First: corrects an obvious logical error of the right answer, and the improvement is large | Accuracy 10/16 → 16/16 (+37.5 points); with the reading permuted 4/16 → 16/16 (+75 points); the trained state and the allocations of training and of reading are equal in both arms |
| 2 | Names of languages and technologies are the same at writing and at search | address R03, file line 199 | First: corrects a logical error of saving and searching for what was learned | Accuracy 2/4 → 4/4 (+50 points); refusals to find what was learned 2 → 0; state 426 → 426 bytes. Reservation of the file: before training the reading allocations are +48.44%, but this is a different measurement window, not one and the same memory percentage |
| 3 | The project wiki trainer prepares the features once per training | address R16, file line 212 | First: the improvement is much more than five percent, there are no deteriorations | Allocations 1 321 440 → 150 656 bytes (−88.60%); time 23.2227 → 10.5390 ms (−54.62%); accuracy 0/4 → 4/4 in both arms; state 59 834 → 59 834 bytes; the peak went down |
| 4 | A missing merge of word parts does not copy the whole fragment | address R11, file line 207 | First: the memory improvement is much more than five percent; the only deterioration is processor time, which the rule does not count as a hindrance | Allocations on documentation 3 904 664 → 1 126 744 bytes (−71.14%), on translation 2 892 824 → 893 656 bytes (−69.11%); the reverse parse is exact 4/4; processor time +50% (permitted exception); training time and the peak went down |
| 5 | The training readers of text sets use shared settings | address Q41, file line 171 | First: the memory improvement is more than five percent, the deterioration of the peak is below the significance threshold | Allocations 873 496 → 334 336 bytes (−61.72%); accuracy in both arms 0/24 → 19/24, difference between the arms 0; peak +3.05% |
| 6 | Causal attention does not compute the forbidden half of the matrix | address R07, file line 203 | First: the improvement is more than five percent, there is no significant regression in the measurement | Score cells 7 056 → 3 696 (−47.62%); time 110.3624 → 85.2964 ms (−22.71%); allocations of 13 642 776 bytes and processor time of 93.75 ms are equal |
| 7 | The loop order of the matrix gradient uses memory better | address Q36, file line 166 | First: the improvement is much more than five percent, the deterioration is negligible | Kernel time 558.9 → 209.1 ms (−62.59%) and 570.5 → 224.4 ms (−60.67%); allocations +0.00086%; both training rows 33/33 → 33/33. Reservation of the file: the kernel explains only about 350 ms of the gain, the rest is not attributed to the factor |
| 8 | The training loss does not compute one exponential twice | address Q35, file line 165 | First: the improvement is more than five percent, the deterioration is negligible | Time 39.6467 → 27.2809 ms (−31.19%); allocations +0.12%; partially learned tokens, gradients and weights are preserved. Reservation of the file: the order of cold launches limits the conclusion about speed |
| 9 | The logits of the fixed reference model are computed once | address R06, file line 202 | First by allocations: this is exactly the ground of admission in the row itself; the whole training transition is faster | Allocations 7 331 104 632 → 6 010 567 464 bytes (−18.01%); the whole training transition 23 096.6 → 19 375.9 ms. Reservation of the file: the policy pass +18.86% and the optimizer +6.87% with identical work; the held-out exam was not measured |
| 10 | The permutation of the attention axes is done directly | address R10, file line 206 | First: the memory improvement is more than five percent; the time growth is below the threshold, the growth of processor time is not counted as a hindrance | Allocations 13 640 016 → 12 457 296 bytes (−8.67%); time +3.57%; processor time +33.33% (permitted exception); the peak went down; logits and weights matched |

### What comes next, already beyond the ten

These rows are also open and admitted, but did not get into the ten. I name them so that the list does not
look exhaustive: the accelerated work of the log-softmax over the last axis
(address R08, line 204): allocations −4.80% and time −32.32% with the peak +0.59%; the row itself
is assigned by the registry to the second queue by the stable resource axis, although by time it
would pass into the first. The reuse of the computed exponential in the smoothing
function (address Q34, line 164): time −9.96% with allocations +0.43%. The check of
duplicates of training addresses without a full enumeration (address Q42, line 172): training
−13.35% and restoration −9.48% with a growth of the whole phase by 3.52%.

The second queue by the owner's rule: no extra copies when checking the values of the
softmax (address Q32, line 162): time only −2.64% with processor time −20%;
a single parse of the feature and the label of a lesson (address Q40, line 170): allocations −0.765% with
a growth of processor time; integrity checks of preference training without extra
objects (address Q27, line 157): the percentage of a stable acceleration is not directly
established by the file.

### Where there is no measurement

Among the open rows there is a group of corrections of a logical error of diagnostics for which
I **did not read the measurement block in this work order** and therefore name neither numbers nor the absence
of numbers: verdicts are computed from observations (address R47), the distinction of a scientific zero and an unfit
measurement (address R38), the match of the query dimension with the trained index (address R29),
the check of the threshold by both loads before the state changes (address R20), the check of the proximity
of the source by the full key (address R25), the snapshot of the router does not issue a permission to itself
(address R19), the first step of training with a teacher during the warm-up changes the weights (address R42), and five
rows about real corruption, a single criterion of the right answer, the actual visit of
the neighbour search, real calls of the similarity counter and the reading of the addressed correction by the common
report (addresses Q52–Q56). By the owner's rule they belong to the first queue as
corrections of an obvious logical error of diagnostics and of saving the right answers, and they
are worth considering together with the ten above, but I cannot claim anything about their measurements,
because I did not read them.

## What was read fully, what partially, and why

| File | State of reading |
|---|---|
| Transfer registry (file `01-registry.md`, 2729 lines, 767 058 bytes) | **Read fully by structure, partially by text.** Read fully: the header and all 35 section headings; the section on the meaning of the original 114 rows; the section on the convergence of the sum of work; the section on reading the decisions; the section on six entries of another purpose; the section on the handover to the executor. All 117 rows of the executable table are parsed into fields over all five columns, including the acceptance notes. The measurement blocks are read for 17 work items named in the list of candidates. **Not read verbatim**: the bodies of the remaining roughly 97 numbered benefit sections and the catalogue of 143 documents: ten minutes were not enough for them. |
| Experiment index (file `00-execution-index.md`, 935 lines, 1 168 720 bytes) | **Read partially.** All 131 rows of the experiment table are parsed into fields, all 29 section headings and the first row of the table are read verbatim. **Not read verbatim**: the bodies of the sections outside the experiment table, including the mathematical passes and the history sections. The reason is the size of 1.17 megabytes with a budget of ten minutes. |
| The dictionary of human communication | **Read fully** (46 lines, printed in full). |
| Project rules `CLAUDE.md` | **Read fully**: passed in full as the project instructions. |
| Output readability skill (1013 lines) | **Found, not read.** This is an execution defect, which I name directly rather than hide. |
| Plan review skill (4279 lines) | **Found, not read.** The same defect. |

About the two unread skills: the task itself calls a partial reading of mandatory skills
a defect of past work orders, therefore I did not pretend to read them by sampling pieces and did not
record them as read. The ten minutes went to the two large target files. The remainder
of the work under the work order is exactly these two skills and the verbatim bodies of the benefit sections.

## What this count does not prove

The count is derived from what **is written in the two files**, not from a check of the code. A row
marked as accepted is counted here as accepted; I did not re-check it against the product
code, builds and runs: the work order directly forbade this. The number 37 is "so many rows
the queue declares closed", not "so many transfers I personally confirmed in the code".
