# Two closed acceptance items of the transfer card: the "before" arm from the snapshot and a fresh load in a new process

Date of the runs: 9 November 2026, Greenwich time 08:12–08:14.
Branch: codex/dpo-implementation. Published head at the time of the runs: a1b3fa16ab9.
The product code was not changed by a single letter: the proof is the section "What did not change" below.

## Why the product needs this

The translation unit can accept a verified correction and change its answer; this
was already published. But the transfer card requires two more things, without which the trained
state cannot be called savable and transferable:

1. The comparison arms "before" and "after" must be obtained **by saving and loading a state snapshot**,
   not by two independently trained cold machines. Otherwise the comparison
   proves only the repeatability of training, not that the state is saved at all.
2. The saved state snapshot **after** the correction must open in a **new process**,
   where there was no training at all, and give out both corrected translations. Otherwise
   the correction lives only in the memory of one running process and disappears with it.

Both items are now closed by actual runs.

## Item 1. The "before" arm is obtained by loading the saved snapshot

What was done, step by step: a cold machine was trained with eight common lessons; both queries
were read by the real product reader; the state snapshot was saved to disk **before**
delivery; two confirmed corrections were delivered; both queries were read again;
the saved "before" snapshot was **loaded** back, and both queries were read on the loaded
state.

| Query | Live answer before delivery | Live answer after delivery | Answer of the "before" arm from the snapshot | Verified correct |
|---|---|---|---|---|
| Anna did not open the window | «Анна не открыла дверь» (Anna did not open the door) | «Анна не открыла окно» (Anna did not open the window) | «Анна не открыла дверь» (Anna did not open the door) | «Анна не открыла окно» (Anna did not open the window) |
| Boris did not open the door | «Анна не открыла дверь» (Anna did not open the door) | «Борис не открыл дверь» (Boris did not open the door) | «Анна не открыла дверь» (Anna did not open the door) | «Борис не открыл дверь» (Boris did not open the door) |

The loaded "before" arm returned the former wrong answer **character for character** on both
rows, and this answer equals neither the verified correct one nor the answer of the "after" arm.

How this differs from a second cold machine, and how the difference is checked. A second
cold machine trained with the same eight lessons would give the same eight correct
training answers, and the substitution could not be told apart. Therefore the check requires two conditions
at once: the loaded arm answers with exactly the same texts that the live machine
gave out before delivery, **and** it retains all eight learned training rows (8 of 8).
A cold untrained machine does not meet the second condition, and repeated training does not
reproduce the former wrong answers as a consequence of the loading specifically.

In addition, in the same run: the "after" snapshot was loaded from its file and also gave out both
verified correct translations; after all the loads the live machine remained in the "after"
state: loading into other machines did not touch its state.

The save and load path is the standard product path, the one the card names:
saving the state snapshot of the translation machine to disk and loading the snapshot from disk, not
a transfer of metadata alone.

## Item 2. A fresh load in a new process without a single training call

The state snapshot **after** delivery, written by the first process, was read **by a second, separate process**,
in which there was no training at all.

| What was measured | Value |
|---|---|
| Number of the reading process | 7116 |
| The reading process started (Greenwich) | 2026-11-09T08:13:36.0020813Z |
| The snapshot was written (Greenwich) | 2026-11-09T08:13:02.6632138Z |
| Answer to «Anna did not open the window» | «Анна не открыла окно» (Anna did not open the window), the verified correct one |
| Answer to «Boris did not open the door» | «Борис не открыл дверь» (Boris did not open the door), the verified correct one |
| Retention of training rows | 8 of 8 |

Why this is a **new** process and not the same execution. The check itself compares two
values and fails if the comparison does not hold: the write time of the snapshot file is strictly
earlier than the start time of the reading process. The difference here is 33.3 seconds. That is, the trained
state was certainly not created in this process: when it started, the file was already lying on
disk. The fresh-load check class is kept separate and does not contain a single training
call: this is visible from its source code as a whole.

The snapshot file that the check reads:
`artifacts/fbe/R34-FB/attempt-0002/after-delivery.checkpoint.json`,
size 11264 bytes, SHA-256 fingerprint
`688f74c849895b7756d9e8e602269c137a334cb250e172a47703dc828d73e9ea`.

## What was checked by an actual run, not by reading the source code

| Run | What was checked | Numbers | Evidence files |
|---|---|---|---|
| Build of the test project | the test project builds on the final source code | errors 0, warnings 241, exit code 0 | `build.stdout.txt` |
| Process 1 — arms through the snapshot | acceptance item 1 | 1 of 1 passed, exit code 0 | `p1-arms-producer.stdout.txt`, `p1-arms-producer.trx` |
| Process 2 — fresh load | acceptance item 2 | 1 of 1 passed, exit code 0 | `p2-fresh-load-new-process.stdout.txt`, `p2-fresh-load-new-process.trx` |
| Discovery check | both new names are really found and not skipped | 13 names in the list, 2 of them new | `p3-discovery.stdout.txt` |
| Narrow regression | 11 published transfer checks plus 2 new ones | 13 of 13 passed, exit code 0 | `p3-narrow-regression.stdout.txt`, `p3-narrow-regression.trx` |

The build configuration is Debug, the same as in the previous attempt of this same card, so that
the numbers are comparable with the former ones. The launches ran with `--no-build` only after a successful build
of exactly this state.

## What did not change and what proves it

The product code is untouched. The published test file is untouched too: its SHA-256
fingerprint matches the fingerprint of the same version in the published commit a1b3fa16ab9:
`c41595a16d70c53ed46c08d9d7f71f913c64dee0c6970b4f277a6d8fab4bcdd4`. All the new check
code is in one new file `Tests/TranslationCorrectionSnapshotArmsTests.cs`.

The expectations were not tailored to the actual answers: the fingerprints of both test files were taken
**before** the first run and **after** the last one, and they matched. The comparison is in the files
`test-file-fingerprints-before-run.txt` and `test-file-fingerprints-after-run.txt`.

The checks write nothing into tracked evidence: the working snapshots of the run are written into a
temporary folder outside the project's working folder
(`%TEMP%\r34fb-attempt-0002`), and the snapshot file in the check's evidence folder is only read.

## What these two checks do not prove

* The general feedback mechanism is not declared ready: one verified
  pair is delivered to one assigned unit of the English→Russian direction.
* An automatic link between the pair producer and the domain recipient is not created here.
* There is no generalisation on held-out data here. After the correction the two rows became
  training rows, and reading them again is reading a learned correction, not a transfer
  of the construction to new examples.
* Saving and reopening the snapshot is a transfer of the trained state, not a new
  training launch and not a measurement of training quality. There are no training metrics here.
* The idempotence of a repeated delivery of one lesson identifier remains an explicitly open
  precondition: the recipient's contract does not name it yet.
* The two pre-existing red cases of the common base of checks were not repaired by this slice and are not part of
  the narrow filter; they are described in the evidence of the previous attempt
  `artifacts/fbe/R34-FB/attempt-0001/preexisting-baseline-failures.md`.

## What is left

This work closes exactly the two named acceptance items of the transfer card and nothing
more. Publication (committing into the version repository) was not performed by this executor:
there were no write commands of the version repository in the work order.
