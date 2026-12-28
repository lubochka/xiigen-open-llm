# The journal of the independent check of the eighteenth row of the queue (Q018, the card P17)

Checker: Opus 5, the max mode (requested `opus-5` / `max`). The check is read-only.
Date: 8 November 2026. The folder of the check: `results/claude-row18-20261108/`.
Not one file of the experiment is changed: all the writes go only to this folder.

## Packet 1 of 3: what was read

- The card `docs/plans/replanning-possible-diffs/experimets/cards/P17-tokenizer-refit.md`: yes, entirely, 518 lines.
- The row of the queue: yes, line 206 of the file `cards/00-execution-index.md`, the identifier Q018.
- The recorded report `results/attempt-0001/report.md`: yes, entirely, 9471 bytes.
- Contracts 45 (73 lines) and 46 (138 lines): yes, entirely.

The assigned subcase is the reindexing after a new splitting (P17.1 in the card).
The budget of the card: 10 presentations of lessons, 3 fits of the splitting, 2 rebuilds of the index, 50 requests.

## Packet 2 of 3: the integrity of the bytes and the core claim about the drift of the memory

### The integrity of the bytes: there is no corruption

The finding about the modification time (22 files with the time 1 November against 28 October) is **checked and
explained; it is not a corruption**:

- The git setting does not convert line endings: `core.autocrlf = false`, `core.eol` is not set,
  the attributes `text`/`eol` are not set for the files of the experiment. Therefore the byte-for-byte comparison is honest.
- All 47 tracked files of the experiment (without the build folders) are **equal byte for byte** to their
  objects in the history. The working tree is clean, the pointers of the index equal the pointers of the commit.
- Over the whole history **exactly one** commit touched the folder of the experiment, `12d13b460d4` of 28.10.2026
  ("P17: a full re-encoding preserved 8/8 against 6/8; the price of rebuild +145%"). There is no
  shrinking commit for this folder at all, not in any branch (`git log --all` by the path).
- The set of files with the time 1 November **matches exactly** the set of files
  that contain carriage-return bytes (22 files). That is, their carriage returns are
  in place and not cut out; their contents equal the original commit. The intervention of 1 November
  rewrote these files with the same contents or only changed the time.
- The files with the actual answers and splittings (`*.outputs.jsonl`, `*/tokenizer.json`,
  `*/index.json`) kept the time 28 October, contain only line feeds and are also
  equal to the history byte for byte. The line about the drift of the memory rests on authentic bytes.

The conclusion on the line of integrity: not one supporting file of the eighteenth experiment is affected by the class
of cut-out carriage returns. There is nothing to restore here, and I changed nothing.

### The core claim about the drift of the old memory: confirmed completely

Recomputed from the actual answers of both arms and not from the text of the report:

| What is claimed | What the bytes showed | Agrees |
|---|---|---|
| The original state: the training part 8 of 8, the exam 4 of 4 | 8 of 8 and 4 of 4, 12 of 12 in all | yes |
| The first arm retains 6 of 8 | 6 of 8 (the exam 4 of 4, the new lesson 1 of 1, 11 of 13 in all) | yes |
| The second arm retains 8 of 8 | 8 of 8 (13 of 13 in all) | yes |
| Exactly the fifth and the sixth lessons are lost | exactly u5 and u6 are wrong, and only they | yes |
| Two lessons acquired, zero lost | acquired [u5, u6], lost [] | yes |
| There are no refusals and no invalid outputs | 0 refusals, 0 error codes in all three runs | yes |

What exactly the first arm answered instead of the right one: on u5 and u6 (the right answer is
"build first", the order "implement, review") it gave "review first",
attracted to the new lesson u9 with a similarity of 0.6 in both cases. The second arm on the same
two rows gave the right answer with its own records u5 and u6 at a similarity of 1.

The mechanics of the drift is confirmed by the coordinates in the indexes:

- The first arm kept **all 8** old vectors equal to the original state byte for byte.
- The second arm re-encoded, and the coordinates changed in **exactly five** records:
  u1, u2, u3, u5, u6, exactly as said in the report. For u4, u7, u8 the new splitting
  gave the same bag vector, therefore they matched; this is not a defect but a property of the data.
- The splitting after the refit is **one and the same** in both arms: the objects
  `A/tokenizer.json`, `A/refitted-tokenizer.json`, `B/tokenizer.json`,
  `B/refitted-tokenizer.json` have one and the same pointer `ae64c85c…`, and it differs
  from the original `ec91fa62…`. So the single-factor rule is kept: the refit is the same,
  only the policy of re-encoding the memory differs.
- The request in both arms is encoded by the new splitting (the sets of the numbers of word pieces in the outputs
  of A and B match and differ from the original ones). Therefore in the first arm the request lives in the new
  space and the memory in the old one; this is the drift.
- All nine identifiers are present exactly once, the width is 64, the search parameters
  are the same in all three states (8 / 64 / 32).

### The negative control of the measuring instrument is performed

Under the rule of a negative search the comparator was checked on an object known to differ:
in a copy of the second arm **in memory, without a single write to disk** one vector was replaced by its
variant from the first arm. The identifier u1 was chosen, where the coordinates really
differ. The comparator detected a mismatch of the full vector with unchanged
identifiers, number of records and width; on the unchanged copy it reported equality.
The identifier u4, where the coordinates of the arms match, was deliberately **not** used: on it
the control would have been non-discriminating.

## Packet 3 of 3: the counters, the product code, the build today

- **The counters of the experiment** all agreed: the sum over the arms equals the upper total, and this is 10 presentations,
  3 fits of the splitting on 26 corpus rows, 1 initial build and 2 rebuilds,
  26 additions, 64 vectorizations, 38 native requests, 12 cold ones, 50 observations in all.
  Stronger: the experiment itself requires these numbers by mandatory checks (lines 66–69 of its program),
  therefore exit 0 was possible only if they were actually met.
- **The percentages are recomputed by hand:** the allocations 26944 → 66128 bytes give 145.427553 %, which when
  rounded to three digits gives the published 145.428 %. The rebuild time +0.1849 ms
  (+19.901 %), the common window −12.1107 %: this agrees too.
- **The native full re-encoding is found:** the file `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`,
  the method `Train` (the overload with the policy of owning the answer, declared on line 160): line 250
  creates a new splitting, 252 trains it, 255 creates a new neighbour index, the loop 259–282
  goes over all the rows, 281 puts the vector computed by the new splitting. The reference of the report to
  line 137 is inexact: that line holds the comment of the first overload.
- **The build today:** exit 0, errors 0, 14.53 s, but **2 warnings** CS0618 about the obsolete
  flag `LogicalExecutionFlags.UseConfidenceFloor` instead of zero on 28 October. The cause is an edit
  of 2 November (the commit `d3df5e25723`) that added an obsolescence mark to
  `00.Core/LogicalContracts.cs:95`. This is not a defect of the experiment.
- **A repeated launch is impossible:** a trial launch of the built assembly failed in 0.932 s on the protection
  against a repeat (`runtime.claim` already exists, line 23 of the program, the protection stands outside
  the protected section). The fingerprints of sizes and times of all the files of the original attempt before and after:
  changed 0, added 0. A repeat was not required anyway: the training is confirmed.
- The edits in other experiments (the weight files of P7801 and P8101) visible in the state of the repository are
  **not mine**: this is the work of a parallel executor doing a restoration. I did not touch the folder of this
  experiment.
