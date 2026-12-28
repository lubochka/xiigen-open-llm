# The result of the analysis for the parent

An analysis of the saved experiment "the key of a translation: topic, language, register and operators"
(the fifty-first row of the queue of experiments, the identifier P51-PRIMARY-01).
10 November 2026. Nothing was started, nothing was edited.

## A short conclusion

The experiment is done conscientiously. Its main result holds: with the address of a cell
"only the source" one of the three lessons is lost, and the system begins to answer confidently
to an unfamiliar topic; with the address "topic + source" all three
lessons are kept, and an honest silence appears. This is measured, recounted by me
independently, confirmed by a second carrier and stable against a check for tailoring.

But "the result is recorded" is not "the quality is proved". There is no generalisation to held-out
examples in the experiment at all (the examination consists of the same training rows), and
a reload of the state, which the positive acceptance of the card itself
requires, was not made in this attempt. Plus eight inaccuracies in the report and
the summary, two of them significant.

## What holds firmly

1. Of 31 checked numbers **27 matched to the last digit** with my
   independent recount from the row-by-row answers. Not a single number rigged
   in favour of a success was found.
2. The main numbers are independently repeated by a second artifact, the output log
   of the run `run-stdout.log`, recorded at the moment of the work: 6 (+9), 18 (+16),
   8 (+12), the limit 1 of 4, cold 1 of 4, A 2 of 4, B 4 of 4, the component
   A 2 of 4, B 4 of 4, "the metric fell", exit code 0.
3. The main risk of the comparison is closed: arm B is executed on a copy, therefore
   the difference could have been a merit of the copy and not of the factor. Beyond the budget the executor
   carried out a control of the fidelity of the copy: the same copy with the factor switched off gave
   **all four answers, all four path names and the size of the memory word for word as
   the product arm A, discrepancies 0**.
4. A check for the absence of tailoring is performed: with the labels of the topics swapped the metric
   of arm B falls from 4 of 4 to 2 of 4 both in the answers and in the reading of the component.
5. All the operations beyond the budget are declared with a number and a reason and not hidden:
   9 lessons, 16 calls, 12 readings of the component. My independent recount from
   the raw files gave exactly these numbers.
6. The report itself withdraws three possible exaggerations: it does not call the difference in
   time a speed-up, does not attribute a saving of memory to the factor and admits that
   the honest refusal at the level of the whole flow rested on the threshold of two common words and
   not on the factor.
7. The key mechanical reference is confirmed by the live code: the threshold "at least two
   common meaningful words" on the path of nearest neighbours exists
   (the constant equals 2, the check and the dropping of low-information words are
   in place).
8. The receipt of the experiment is **byte for byte equal to the published one**: the size and two fingerprints
   matched the reconciliation registry of 2 November, and I recounted the repository object hash
   myself by arithmetic, without git commands.

## The defects of the report and of the summary

| No. | What is wrong | Where | Weight |
| --- | --- | --- | --- |
| 1 | Something that was not measured is claimed as measured: "the side writes into the neighbour memory… are the same in both arms". In the evidence there is only the number of arm B (9) and of the cold copy (0); the host of the experiment reads only these two counters, **the number of arm A does not exist anywhere** | report.md lines 139–140; Program.cs lines 1159–1160 | medium |
| 2 | Four references to lines of the product are not confirmed today at the stated address: the field "`_exactSourceMap` line 251", "the record line 413", "the reading lines 266–268", "the topic is not used in `Execute` at all". The reason is the introduction of the topic into the key **after** the experiment; and the root correctable defect is that **the report did not name the snapshot of the code** to which its line numbers refer | report.md lines 15–20, 194 | medium |
| 3 | A wrong reference to a source: "the passport…, the block P51-PRIMARY-01, lines 1–33". The block takes lines 59–90 | report.md line 8 | small |
| 4 | Two different numbers for one quantity: the time of the training of arm A is 60.7491 ms against 63 ms. The discrepancy is 2.25 ms (3.6 %), not explained | metrics.json against arms.json | small |
| 5 | The machine field about the mutation of arm A ("the permutation of the topics is not observable for it") is wrong for the state and the row-by-row answers: the map of arm A changed, E1 became right, E2 wrong. The text of the report is stricter here than the machine field | metrics.json, the field `note` | small |
| 6 | A pair of fields of the budget counts in different units: planned 26 (only the calls and the readings) against actually 32 (the lessons plus the calls plus the readings). This is disclosed in the report, not in the JSON itself. The full expense with the operations beyond the budget (15 lessons, 34 calls, 20 readings, 69 operations) is not totalled anywhere | metrics.json, the block `budget` | small |
| 7 | "Exactly three places are changed, marked with «ФАКТОР A/B» (THE FACTOR A/B)": there are **four** marked places in the code (the address builder, the read, the refusal on the topic, the write), plus an unmarked measurement harness | report.md lines 26–28 | small |
| 8 | A gap in the accounting of what was acquired and lost: the transition "honestly kept silent → confidently lied with the confidence 0.99" (the row E1 of arm A) got neither into "acquired" nor into "lost" | metrics.json, the block `gained_lost` | small |

Among these eight there is one exaggeration towards success (No. 1). The others are
drift of the line numbers, inexact wordings and gaps in the exposition.

## Setup defects: for the author of the card, not for the executor

| No. | What is wrong | Where | Weight |
| --- | --- | --- | --- |
| 9 | A contradiction inside the card: line 66 sets the examination as "the same three training rows plus an unknown topic", and line 75 requires an "independent EXAM". The executor rightly fulfilled line 66 and did not invent data, but the demand of line 75 remained unfulfilled and is not marked anywhere as unfulfilled | the card, lines 66 and 75 | medium |
| 10 | The positive acceptance of the card requires "two meanings of bank under two topics are kept and **are read after a reload**". There is no reload in this attempt, that is, the acceptance line is not closed by the attempt, and neither the report nor the index row mentions this. The figures "addressed 8/8, fresh load 4/4" from the block of 1 November refer to the integration into the product and to the repair runs and not to this attempt | the card, lines 52 and 26 | medium |
| 11 | The work order calls the card a 508-line one; actually 509 lines | the work order | small |

## What is proved and what is not proved

In detail in `05-claim-boundaries.md`. In short:

- **an observation of the answers of this build** is proved;
- **an assimilation of the three presented lessons** is proved for the named unit
  (3 of 3 writes, the change of the fingerprint of the state, a result above the limit
  of a constant answer, the sensitivity to a permutation of the topics);
- **a generalisation to held-out examples** is not proved at all: there are no held-out
  examples in the experiment, the examination matches the training material;
- **a restoration of the state, a fresh load** was not measured;
- **a recognition of the topic from a text** was not checked, the topic comes as a ready
  field;
- **a speed-up of the training and a saving of memory** are measured, but the reason is not
  established, they are not attributed to the factor;
- **the state of the product exact map**: the experiment does not prove this, and the block
  of the acceptance of the card says this itself.

## A proposal on the transfer

In detail in `06-transfer-candidate.md`. In short:

Under the owner's rule the ground for a transfer is fulfilled **twice**:
(1) a gain many times greater than 5 % on four useful indicators at once
(right answers 50 % → 100 %, right ones on the training rows 66.7 % → 100 %,
false acceptances 1 → 0, lessons kept 2 → 3) without measured deteriorations
on this panel; (2) an explicit logical error of saving: three lessons give two
cells, the first lesson is silently overwritten.

But **the transfer has already been performed in the product**: the live code uses a typed
key "topic + source", a key schema version and a paired map in the snapshots, and does not silently rename
old records without a topic (this is stricter than the report proposed).
Therefore I propose not to draw up the candidate anew but to record the transfer
as completed, with an acceptance **not from this attempt**, and to leave two
product questions open:

1. an observable outcome "no match for the topic" on the exact path: in the live code
   a miss goes further silently, the fallback path is hidden, and the card requires
   it to be logged separately;
2. protection of the nearest-neighbour path for an unknown topic: today an honest
   silence rests on the threshold of two common words, and on a long request of many words
   the path of neighbours can give out an arbitrary one of the two learned
   translations.

Third, separately: a documentary edit of the card for defects 9 and 10 and recording
the code snapshot in the report of the experiment for defect 2.

## The proposed verdict to the parent

**To accept the analysis.** All seven assigned files are written, the numbers are recounted
by my own arithmetic, the references are checked against the live code, the limits of the assertions
are kept apart, the integrity of the bytes is checked to the extent to which a
source exists, the proposal on the transfer is worded as a proposal.

What the analysis does NOT give and what must not be expected from it: this is not an acceptance of the quality
of the experiment and not an admission of a transfer: these are rendered by the architect-parent personally. Nor is this
an acceptance of the repair runs of the integration, I did not check them.

## The next bounded step (the parent decides)

One of two, not both:
- either a personal acceptance of this analysis by the parent and an edit of index row Q051
  based on its result (the edit is made by the parent and not by me);
- or a separate bounded work order for a check of whether the repair
  runs of the integration (`FIX-P51-TOPIC-attempt-0001` of 1 November and
  `attempt-0002` of 9 November) close the acceptance line 52 of the card about the reading after
  a reload.

## My own errors in the course of the work

1. I made the first check of carriage returns with an unsuitable method (by a count of
   the lines that contain the character), and it gave a deceptive answer, as if there were returns
   in each line. An exact count of the bytes showed that there is not a single one of them.
   The right number got into the conclusions, but the method was chosen wrongly.
2. I recorded the conclusion "there is no source for the comparison 'before/after'" **before** I
   read index row Q051. It turned out to contain a reference to the reconciliation registry with
   the fingerprint of the receipt, and the conclusion had to be corrected. The right order was
   the reverse one: first the index row, then the conclusion about the bytes.
3. Twice I crashed the printing because of the console encoding: an oversight in the method
   of output; it does not affect the evidence or the numbers.

## The limits of this analysis

- Nothing was started: neither the build, nor the tests, nor the experiment, nor a single call of a model.
  Everything is a reading of saved evidence and a reading of the live code.
- The history of the branch was not read: git commands are forbidden by this work order. Because of this
  I cannot prove "how the code looked on 30 October" and do not pretend that I can.
  I will note a contradiction inside the work order itself: as the first action it requires
  the head of the branch to be recorded, which is impossible without a reading of git. I performed exactly two
  readings of the head (at entry and at exit, both gave
  `e83985475161c0a9648234867edb779b96303fc9`) and not a single git command more.
- The product, the card, the index row and the six files of evidence were not changed.
  The fingerprints of the six files after the work matched the fingerprints before the work
  completely.
- Not a single command of publication was performed: the commit and the publication belong to
  the parent.
