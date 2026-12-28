# An independent check of the eighteenth experiment: the training is real, the drift of the old memory is confirmed

Checker: Opus 5, the mode of maximum effort (requested `opus-5` / `max`).
Date of the check: 8 November 2026. The experiment being checked is "A new lesson, the splitting and the drift of the old
memory", the card of the refit of the splitting (the passport P17-PRIMARY-01), the row of the queue
that is the eighteenth in the order of continuation (line 206 of the single index, the identifier Q018).
The result being checked was recorded on 28 October 2026 in `results/attempt-0001`.

The check is performed **read-only**. Not one file of the experiment is changed or added; all
my writes lie in a separate folder `results/claude-row18-20261108`. The machine
proofs are next to it, in `01-machine-evidence.json`; the course of the check is in `00-progress-log.md`.

## The main answer: the training was real

Yes. This is not a retelling of the report: I checked against the saved state, the experiment's own
counters and its source code.

The owner asked me to separate three different things. I separate them:

1. **Saving and rereading of the data** took place: the states and the neighbour indexes of the original
   point and of both arms are written and read back, there are exactly two restorations (one
   per arm).
2. **A change of the trained state** took place: ten presentations of lessons, three fits
   of the splitting, twenty-six additions of records, and in the second arm the coordinates of
   five saved records actually changed. This is not a label in a description but other numbers in
   the saved arrays.
3. **A real launch with measurements** took place: exit 0, the working time 1.9962109 s, the build
   17.1571611 s without warnings, the process identifier 27720.

The decisive proof, which is stronger than any report: **the experiment itself refused to finish
successfully if the numbers did not agree**. There are mandatory checks in its program:
before the intervention it is required that all eight original lessons be mastered and that the answers
not be one constant route (the program of the experiment, lines 55–56); then exactly
ten presentations, three fits, one initial build, two rebuilds, twenty-six
additions, thirty-eight requests, twelve cold observations, eight encodings
of the control and sixty-four vectorizations are required (lines 66–69). Exit 0 was physically possible
only with all of this fulfilled. The acquired and the lost lessons are not written in
by hand either: they are computed by comparing the observations of the two arms (lines 70–71), and the recognition
of the benefit is derived by a calculation from the nonempty list of the acquired ones and not declared.

The starting point is honest: before the training there was no unit at all, there were twelve observations with
the state "there is no trained unit" and empty answers, zero native requests. The report says exactly
this, without passing it off as "zero of twelve right answers of the model".

The experiment need not be repeated: the condition of a repeat, "there is no training or it cannot be confirmed", did not
occur.

## The core claim: the drift of the old memory is confirmed completely

I recomputed from the actual answers of both arms and not from the text of the report. It agrees verbatim.

| The statement of the row of the queue | What the bytes showed | Agrees |
|---|---|---|
| The original point: the training part 8 of 8, the exam 4 of 4 | 8 of 8 and 4 of 4, 12 of 12 in all | yes |
| The first arm retains 6 of 8 | 6 of 8; the exam 4 of 4; the new lesson 1 of 1; 11 of 13 in all | yes |
| The second arm retains 8 of 8 | 8 of 8; 13 of 13 in all | yes |
| Two lessons acquired, zero lost | the fifth and the sixth acquired, nothing lost | yes |
| The exam 4 of 4 and the new lesson 1 of 1 in both | yes in both | yes |
| There are no refusals and no invalid outputs | zero refusals, zero error codes in all three runs | yes |

**Which lessons exactly the first arm lost and what it answered instead of the right one.** Lost are
exactly two, the fifth and the sixth, and only they. The right answer for both is "build first",
the order "implement, review". The first arm gave "review first" on both,
attracted to the **new** lesson (the ninth) with a similarity of 0.6 in both cases. The second arm on
the same two rows answered right, hitting its own records of the fifth and the sixth lesson with
a similarity of 1. That is, the second arm really returned them.

**Why this happened, checked against the coordinates and not against words.** The first arm kept
all eight old vectors equal to the original point byte for byte. The second re-encoded, and
the coordinates changed in exactly five records: the first, the second, the third, the fifth and the sixth, exactly
as said in the report. For the fourth, the seventh and the eighth the new splitting gave the same
bag vector, therefore they matched; this is a property of the data and not a flaw. The inner
counters of the experiment say the same in plain text: the first arm has eight reused old vectors,
the second zero; the rows re-encoded at the rebuild are one in the first arm
and nine in the second.

**The single-factor rule is kept.** The splitting after the refit is one and the same
object in both arms (the common content pointer `ae64c85c…` for the working and the saved splitting of both
arms), and it differs from the original `ec91fa62…`. So the arms differ only in the policy
of re-encoding the memory. The request in both arms is encoded by the new splitting: the sets of the numbers
of word pieces in the outputs of both arms match each other and differ from the original ones. Hence
the drift: in the first arm the request lives in the new space, while the memory stayed in the old one.
All nine identifiers are present exactly once, the width is 64, the search parameters
are the same in all three states.

## The controls: the measuring instrument is checked, the negative result is not declared blindly

- **The control without a refit** kept 8 of 8 vectors exactly, with zero fits,
  rebuilds and requests. I did not believe the mark "equal": I recomputed the equality anew from
  the saved arrays of the original and the re-encoded coordinates; all eight were confirmed,
  there are no divergences.
- **The control of a constant answer**: if one always answers "review first", one gets
  4 of 8 on the old training part, 5 of 9 after the lesson is added and 2 of 4 on the exam;
  a constant refusal does not solve a single row. So the gain of the second arm is not explained by
  the luck of a constant.
- **The negative control of my own measuring instrument** (the rule of a negative search):
  in a copy of the second arm **in memory, without a single write to disk** I replaced one vector by its
  variant from the first arm. I chose the first lesson, a record where the coordinates really
  differ. The comparator detected a mismatch of the full vector with unchanged
  identifiers, number of records and width; on the unchanged copy it reported equality.
  The record where the coordinates of the arms match (the fourth lesson) I deliberately did **not** use:
  on it the control would have been non-discriminating and would have proven nothing.
- **The honest reservation of the report is checked and right**: in the second arm the ninth lesson hit
  the record of the second lesson, because their vectors are equal. I confirmed this: in the second arm
  the ninth and the second vectors are equal, in the first they are not. So the right answer of the second arm on
  the new lesson does not prove a separate generalization, and the report writes exactly this.

## The other numbers: all are confirmed

1. **The original point** is 8 of 8 on the training part and 4 of 4 on the exam. Confirmed.
2. **The allocations during the encoding and the rebuild** are 26944 → 66128 bytes. The difference is 39184 bytes.
   A recomputation of the percentage by hand: 39184 / 26944 = 1.45427553, that is, **145.427553 %**.
   Published is "+145.428 %". **The rounding agrees** (the third digit is obtained from 145.4275…
   by an ordinary rounding up). The accompanying numbers agreed too: the rebuild time
   0.9291 → 1.114 ms, that is, +0.1849 ms and +19.901 %; the allocations of the whole training window
   651392 → 572504 bytes, that is, −12.1107 %, published "−12.111 %".
3. **The recognition of the benefit** is exactly what the data show, **without overstatement**. The report
   asserts a benefit only for the preservation of two right answers (+25 percentage points
   of the retention of the old training part), directly puts the price next to it (+145 % of allocations on the window
   of the encoding and the rebuild), directly says that the price exceeds the five-percent threshold, and
   directly refuses to consider the gain of the common window and of the speed causal, because the order
   of the runs is fixed and there were no repeats. The exam accuracy did not grow, and this is how it
   is written, and the similarity on two exam rows in the second arm is even lower than the original one.
   There is no "the training improved in general" in the record. A transfer into the product is **not**
   requested: it is said "there is no new correction".
4. **The native training really performs a full re-encoding.** The file
   `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `Train`, that overload of it
   which accepts the policy of owning the answer (declared on line 160). Inside: line
   250 creates a **new** splitting, line 252 trains it on the whole text of the set, line 255
   creates a **new** nearest-neighbour index, the loop of lines 259–282 goes over **all** the rows
   of the set, and line 281 puts into the index the vector computed by the **new** splitting. Therefore
   the state of the first arm (old vectors next to a new splitting) is unreachable through the native
   training: there is nothing to correct. The conclusion of the report is right.
   **An inexactness that I name directly:** the report refers to line 137 of this file, while there
   is a comment inside the *first* overload (declared on line 120). The actual
   re-encoding is lines 250–281 of the second overload. This is an error of the reference, not an error of the conclusion.
5. **The exit and the time.** Exit 0, the working time 1.9962109 s, the build 17.1571611 s, zero warnings
   and zero errors: everything is confirmed from the receipts and the build log of 28 October.

### Does the experiment build today, and about the warnings separately

I built it myself, today: `dotnet build "experiments-v2/RP01-MICRO/P1701/Experiment.csproj"
-c Release`, from the root of the solution. Exit 0, errors 0, 14.53 s. But there are already **two** warnings, while
on 28 October there were zero of them. Both are one and the same: an access to the obsolete flag
"use the confidence threshold" (`LogicalExecutionFlags.UseConfidenceFloor`, the compiler
warning CS0618), in the copy of the unit inside the experiment (line 242) and in its program
(line 144).

**The cause is exactly the same as in the previous experiment, and this is not a defect of this experiment.** An edit of
2 November (the commit `d3df5e25723`, "local cs files") added an obsolescence mark to
`00.Core/LogicalContracts.cs`, line 95: the name of the flag was recognized as deceptive, because this is
not a minimum of confidence but a request for a lesson at low confidence. The experiment did not change: what changed is
the product contract under it. I name this directly, as the owner asked.

### A repeated launch: impossible and not required

I tried honestly: `dotnet experiments-v2/RP01-MICRO/P1701/bin/Release/net9.0/P1701Experiment.dll`.
The process failed in 0.932 s with the error "file `runtime.claim` already exists" on line 23
of the program of the experiment, exit code 3762504530. This protection stands **before** the protected section, therefore
the failure happened before any write: I took the fingerprints of sizes and times of all the files of
`attempt-0001` before and after, the changed ones are zero, the added ones are zero. A repeat into the same folder
is impossible without a change of the experiment itself, and the card directly forbids this. I did not run the script
of the experiment also because inside it uses a process launch that my work order
forbids.

## The limit of the conclusion

- The check rests on authentic bytes: all 47 tracked files of the experiment (without the build
  folders) are **equal byte for byte** to the only commit that created them, `12d13b460d4` of
  28 October. The working tree for this folder is clean, the pointers of the index equal the pointers
  of the commit, the setting does not convert line endings (`core.autocrlf = false`, the attributes
  of line endings are not set), therefore the comparison is honest.
- **The class of cut-out carriage returns did not affect this experiment.** The twenty-two files with
  the modification time 1 November are exactly the files that **contain** carriage returns, and their
  contents equal the original commit. There is no shrinking commit for this folder in any
  branch. The files with the actual answers and splittings kept the time 28 October, contain
  only line feeds and are also equal to the history byte for byte: yes, this is confirmed by a byte-for-byte
  comparison, as the owner asked. There is nothing to restore here, and I changed nothing.
- The experiment checks the refit of the splitting on nine very close paraphrases of one
  template of the order of actions, with the width 64, one neighbour and a zero threshold. This proves
  the loss and the return of two concrete answers in this setup; it does **not** prove either
  a generalization to new wordings, or the behaviour on large sets, or the cause of the gain in
  total memory and speed.
- The product code on which the experiment depends changed after 28 October (the protection of the trained
  memory from an external change on 29–30 October, the obsolescence mark on 2 November and further).
  The recorded tip of the history of the experiment `709ba04652…` is an ancestor of the current `281083be5e…`. Therefore
  a fresh run today does not have to reproduce the same resource numbers.
- Three different numbers of the working time in the files are not a contradiction, but I will name them: inside the metrics
  0.9195678 s, in the final counters 0.9525988 s, in the external receipt of the process 1.9962109 s.
  The report gives the external one, and for "the working time" this is right; the inner windows are about
  half as large.
- I did not perform a full run of the tests of the solution, did not check the card for edits, did not touch
  Git for writing and did not launch other executors.

## Verdict

The record of the eighteenth row of the queue **is confirmed**. The training is real; the core claim about
the drift of the old memory is right down to which two lessons exactly the first arm lost and
what it answered instead of the right one; all the published numbers and percentages are reproduced;
the recognition of the benefit is worded no stronger than the data allow.

Two divergences from the record, both small, and neither changes the conclusion:
the reference to line 137 points to a comment and not to the code of the re-encoding (it is on lines
250–281); the build today gives two warnings about an obsolete flag instead of zero, because of
a product edit of 2 November and not because of the experiment.

The decision on the acceptance is made by the owner personally on the basis of the bytes.
