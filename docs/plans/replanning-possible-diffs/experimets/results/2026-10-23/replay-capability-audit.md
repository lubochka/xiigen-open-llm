# Can the nodes of the queue be run anew at all: a check by their own code

23 October 2026. Checker: Claude Opus 5 in Claude Code, the default model of the session.

The question was put directly: why for most rows of the queue a repeated full
cycle in one session is not shown. The answer below is not a reasoning, but a reading of **the input code of the nodes themselves**: what
each of them does if the result already exists.

## The outcome

Of the thirty-three checked nodes:

| What was found | How many | What this means |
|---|---|---|
| **There is no input at all** | 13 | There is nothing to launch: an executable input does not exist in the node |
| **An explicit refusal at an existing result** | 6 | The node itself refuses to be repeated |
| **A fixed output path; it does not allocate a new one** | 14 | A repeated run would overwrite the recorded evidence |
| **Allocates a new attempt itself** | 0 | — |
| **Accepts the output directory as a parameter** | 1 | A repetition is possible: row 01 |

## A correction of 23.10, after checking in practice

The first edition of this record claimed that **not one** node can do a fresh attempt. This
was incomplete, and the check in practice showed it. The node of row 01 does not allocate a new attempt itself,
but it accepts the output directory as a parameter, and **the author of the experiment wrote down the repetition procedure** in its
own command file: `-Step all -Out <new folder>`. The repetition was performed, the original run was not touched,
the result: [the repetition report](../../../../../experiments-v2/RP01-MICRO/N-KU-01/results-repeat-20261023/report.md):
172 matching fields of 185; only the fingerprint of the rebuilt assembly and the cost measurements diverged.

Along the way this repetition revealed that the common experiment project did not build at all: 39 640 errors,
because it picked up by a pattern 1106 copies of sources from the experiment directories. Fixed; together with
it the product orchestrator model and the project test set did not build either.

The right wording of the outcome is this: **exactly one node of the queue can do a fresh attempt without destroying the former
one — row 01, and it is performed.** The only
tool in the whole set built for repeated runs is the instrument of row 12
(`N63C-PROBE`): it chooses the first free directory `results-NN` itself. That is exactly why row
12 could be closed by a real new run of both arms, and not only by reading the old one.

## The exact refusals read in the code

| Node | Refusal line/sign |
|---|---|
| AST01 | `if (Test-Path -LiteralPath $Out) { throw 'ATTEMPT_EXISTS_NO_REPLAY' }` |
| BR01 | `ATTEMPT_EXISTS_NO_REPLAY` |
| NH01 | `ATTEMPT_EXISTS` |
| N63I, N63R, N63C | `EXISTS_OR_UNKNOWN` |
| SEXP01, N63IL | `ALREADY_ATTEMPTED` (nodes of this session, the same rule) |
| HNQ01 | `EXISTS_OR_UNKNOWN` |

## Nodes without an executable input

N-KU-01, N60-E1-VERIFIER-ADMISSION, N61-MODE1, KHC, KHE, KGB, RMS01, TS01, BW01, WK01, WC01,
MKSC01, RPE01: the node directory has not a single launch script. Their runs were performed
by former sessions differently; there is nothing to reproduce them with "the same input".

## Nodes with a fixed output path

BPE01, N62-R1, N62-R2, E-OPT-STEP, LF-03, WT01, WM01, N61-REF-CACHE, T-TRAIN-CONTEXT-01, MS01,
MC01, PD01, OR01, NG01: they write into a preset directory (`results`,
`results/attempt-0001`, `results/2026-10-20/<ID>` and the like). A repeated launch would write
over the already recorded readings.

## Why this cannot be bypassed

Three rules forbid a bypass, and all three are not mine:

1. **The cards**: "any already existing results root means ALREADY_ATTEMPTED:
   keep it and do not launch", "do not delete, do not choose a new suffix", "do not delete old
   experiments".
2. **The owner's instruction**: "do not touch other experiments and logic".
3. **The substantive one**: deleting a result destroys the only proof that
   the experiment took place, and after that there would be nothing to check or compare it with.

## What was done instead of repeated runs

- Four rows that really **did not pass** were closed by a full cycle in this session:
  10 (run, but without a report and verdict), 11 (the node did not exist), 12 (arm B was not
  executed), 45 (recorded as "not started").
- For all other rows the check was made by the commit and by the measured numbers of two arms; it is written in
  [rows 01–36](execution-verification-01-36.md) and [rows 37–56](execution-verification-37-56.md).
- A search for direct admissions of incompleteness over all nodes finds nothing more.

## Three independent signs — all three are checked

So that the conclusion does not depend on one look, the repeatability was checked by three different signs.
I missed the second of them at first, and it is exactly the one that gave row 01; the third was checked after that.

| Sign | How it was checked | Result |
|---|---|---|
| 1. The node itself allocates a free attempt directory | a search in the input code for patterns like "the first free `results-NN`" | only the instrument of row 12 |
| 2. The node accepts the output directory as a parameter | a search for an output parameter in the scripts and programs of the nodes | row 01 |
| 3. The experiment has a repetition path written in its results | a search for the section "How to repeat" over all reports and command files | row 01 (the command file of 20.10) |

By the third sign three files matched: the command file of row 01, my own report about its
repetition and an overview of someone else's check of 18.10, not related to the rows of the queue.

**The outcome after all three checks:** without destroying the former evidence exactly
two positions can be repeated: row 01 (through the path written by the author) and row 12 (through its instrument). Both
were performed in this session. For the other rows a repetition would mean deleting the recorded
result.

## The fourth sign and the analysis of row 02 down to the launcher itself

After checking the three signs a fourth one remained: the wrapper can hard-code the directory, while
the underlying launcher accepts it as a parameter. That is exactly how it was with row 01.

Checked on row 02 (its node is nested in LFT01). The wrapper `Run.ps1` really hard-
writes into an occupied directory, **but** its launcher accepts the results root as a parameter:
`run.py --results-root <directory>`. That is, by the fourth sign row 02 looked
repeatable.

The analysis of the launcher to the end showed that it is not. There is one more protection in it:

```python
for old_build in (artifact/'bin', artifact/'obj'):
    if old_build.exists():
        raise SystemExit('BUILD_ARTIFACT_ALREADY_EXISTS: preserve it; no cleanup or rebuild')
```

The built files of the original run exist. The launcher refuses intentionally: it protects
exactly the binary file with which the result was obtained. Deleting it means destroying
the binary proof of the run, and that is exactly what must not be done.

**The outcome after four signs did not change:** without destroying the former evidence
exactly two positions can be repeated: rows 01 and 12, both performed.
