# State of the preparation for the release under AGPL-3.0-only — 3 December 2026

The record was made when the task was stopped at the owner's word: "for now you can slow down
this task". The branch is `codex/dpo-implementation`, the working root is
`C:\Projects\llm_mvp_core`. The head at the moment of the record is `d690e20bd51`.

## The task (three requirements of the owner)

1. No secret tokens and no connection strings.
2. All explanatory comments in the code are in English.
3. All skills, instructions and documentation are in English.

Plus: the AGPL-3.0-only license everywhere.

**The area of application is not the whole repository.** The plan says: the requirements apply to
the set of files prepared for the release ("Inspect all content prepared for
release", "Done when: the exact prepared file set has been checked"), that is, to
what will get into `xiigen-open-llm`.

## The open question to the owner: the main one, because of which the task is suspended

**What is included in the release?** Neither I nor the plan have this set. I measured the volume of the work
over the whole tree of the repository, and this may turn out to be an overestimate by several times: if
the project wiki domain, the layout conversion domain and the tests are not included in the release,
the comments in them need not be translated at all.

Without an answer to this question, continuing requirement 2 means risking doing the work
in vain.

## The license: done

`LICENSE` = GNU AFFERO GENERAL PUBLIC LICENSE Version 3. Mentions of `GPL-3` without
"A" in md/cs/json/csproj and in the license file: **zero**. Checked with an instrument with
a negative lookbehind (`(?<!A)GPL-3`) and not by a substring search: the pattern
`GPL-3` catches `AGPL-3` and gives a false list. There are no separate license fields in
the project files; adding them is not included in the minimum volume.

## Requirement 2 (comments): the measured volume

The instrument: `git grep -c -P '//.*[\x{0400}-\x{04FF}]'`: Cyrillic **after the comment
sign**, with the exclusion of `.kiro`, `artifacts`, `experiments-v2`,
`35.ExperimentsV2`, `34.Experiments`, `qa-results`.

| What | Value |
|---|---|
| Comment lines in the product code in total | 110 632 |
| of them Russian | **44 895** (≈ 41 %) |
| Files with comments | 1 760 |
| of them with Russian ones | **438** (≈ 25 %) |
| Russian lines in the tests | 37 905 in 320 files |
| Russian lines in the product | 6 990 in 118 files (after what is published) |

**The reason of such a volume is a rule of the project and not negligence.** Rule 3 requires
an explanation in plain language on every line of the product code; the explanations were written
in Russian. Therefore requirement 2 means rewriting the whole
explanatory layer of the project in English.

**An unfit measurement that must not be used:** `git ls-files '*.cs'` with
path exclusions gave 43 757 files: the exclusions were not applied. The number is false.

**The former figure "43 paths" is understated by several times.** It came from one reconnaissance
run of the past session. Do not rely on it.

### The remainder in the product, by projects

| Project | Files | Russian comment lines |
|---|---:|---:|
| 42.ProjectWikiDomain | 24 | 1 607 |
| 44.DesignConversionDomain | 35 | 993 |
| 15.OrchestratorModel | 6 | 781 |
| 18.CapabilityTraining | 2 | 622 |
| 25.ModelServer | 3 | 586 |
| 50.ProductHost | 4 | 415 |
| 14.ContinuousLearning (remainder) | 12 | ≈ 960 |
| other small things | ≈ 32 | ≈ 1 026 |

### What is published (seven commits of this round)

| Commit | Content |
|---|---|
| `1b305ce6968` | a snapshot of a batch interrupted by an external error: 5 files, 284 lines |
| `0f560eee131` | the fourth batch is proven: 12 files of 14, 858 lines |
| `cfb065e8779` | an independent check: a loss of content is found, the verdict NEEDS_FIX |
| `be26085d3ae` | mending: the dropped subordinate clause is back, a blurred reference is removed |
| `d2204063aa9` | the analysis of the meaning of the second step: the instrument is built and tested, 3 losses |
| `e7c9d39f8fb` | mending of three losses of content |
| `83a0114212f` | trained translation units: 454 lines |
| `a5eb6903cf5` | the translation machine: 610 lines, the batch is closed 14 of 14 |
| `67fbe05b278` | the inventories of the checkpoint and of the lesson set: 1 098 lines |
| `d690e20bd51` | four files of continuous learning: 1 548 lines |

In total about 5 000 lines of explanations in 20 files are translated and proven.

## Requirement 3 (documentation and skills): NOT started

There are 197 instruction files with Cyrillic, including `AGENTS.md` and `CLAUDE.md` themselves.

**An important restriction that must not be violated:** in these files many Russian
lines are **identification literals of an exact check**, which `CLAUDE.md` directly
requires to be kept as anchors. The rule of the translation: the explanations into English, the literals
and the triggers stay in place byte for byte.

A separate small living defect: in the plan review skill line 1167 has a field
with the name of an old model (`requested_model_gpt_5_5_present`), which contradicts
the current model policy at the beginning of the file.

## Requirement 1 (secrets): almost not moved, and this is the most release-blocking one

The census `qa-results/agpl-current-census-20261126/` has passed **1 061 paths of
174 707**; 173 646 are not involved. The census itself says: "zero findings in this
prefix do not prove the absence of secrets". The continuation is from index 1061,
the instrument is `scan_current.py` + `check_current.py` in the same directory.

Done earlier for this requirement: 42 captured application profiles are deleted
(`fe8517d5913`), the database paths are kept (`ff3b2543893`).

## The instruments are built, tested; reuse them, do not rewrite

| Instrument | Path | What it proves |
|---|---|---|
| Unchangedness of the executable part | `qa-results/agpl-comments-batch4-20261203/check.ps1` | identity of the lexemes, the bytes outside comments, the number/kind/line/column of the comments, the form of the documentation, the diagnostics of the parser |
| Loss of content | `qa-results/agpl-comments-batch4-semantic-review-20261203/semantic-loss-probe.py` | the structure of the statements: subordinate clauses, contrasts, conditions, negations, capitals, numbers |

The instrument for the loss of content is **tested by spoiling**: 13 removals of eleven classes,
13 caught; it is separately proven that it catches an already known defect in the historical
state `0f560eee131` and is silent on the mended `be26085d3ae`.

**The limit of the instrument, named directly:** it counts segments by commas and dashes, while
English often does not require a comma where Russian must have one. A part of the suspicions is
a false alarm by the design of the measuring instrument. **Adding commas and dashes for the sake of making
the counter agree is forbidden**: this is fitting the text to the measuring instrument.

## The recipe of a slice that works (five proofs)

1. SHA-256 fingerprints and the physical number of lines before and after; the map of replacements is checked
   for completeness **before** the application and once more after it (original + replacements = the file
   byte for byte).
2. The unchangedness of the executable part: by an instrument limited to the files of the slice.
3. The instrument for the loss of content, with an analysis of **every** suspicion by eye.
4. **Only a forced rebuild** (`--no-incremental`), in the strongest form
   on one tree: return the Russian bytes by reading the history, rebuild, apply
   the map anew with a comparison of the fingerprint, rebuild again. Compare **the set of
   the lines themselves** of the warnings and not the total number.
5. The whitespace gate as a separate command, with a reading of its own return code.

Plus a separate **pass over the strength of the bans**: «нельзя», «запрещено», «не имеет права»
("must not", "is forbidden", "has no right") → `must not` / `may never` / `is forbidden` and not `is not allowed` /
`should not`; «обязан» ("is obliged") → `must`, not `should`. But distinguish: where «нельзя»
means an impossibility and not a ban to the addressee, the right word is `cannot`.

The size of a slice: 550 → 1 098 → 1 548 lines per cycle, all successful. The expensive part,
the instruments, is built once, therefore an enlargement is advantageous.

## Traps of the instruments, experienced first-hand

- The pattern `GPL-3` catches `AGPL-3` by a substring: a negative lookbehind is needed.
- The return code after a pipe into `head` is the code of `head` and not of the search. Run the gates
  as **separate commands** and read their own return code.
- `grep -P '[\x{0400}-\x{04FF}]'` in this build fails with "character value too
  large" and gives **an empty counter that is printed as zero**. The working instrument is
  `git grep -P`.
- A naive search for comments does not see the **trailing** ones (`code; // explanation`).
- `grep -o '"[^"]*"'` catches quotes **inside comments** and not only
  literals. More reliable: the code projection `sed 's://.*::'` plus a separate check
  that no literal contains `//`.
- `git diff --check` is blind to paths with the mark `-text -diff`; check the format of the evidence
  by **reading the bytes**.
- The output of `dotnet build` on Windows carries Windows line endings: write the evidence logs
  in the Unix format at once.
- An ordinary build after an edit prints zero warnings and **falsely
  reassures**: the line "project → path" is printed also for a project that was not built.
- `bc` is absent in this shell.
- There is zero tracked interpreter cache in the repository; eight directories
  `__pycache__` in `.kiro`, `experiments-v2` and `tools` are untracked,
  ignored by the rule `.gitignore:15:**/__pycache__/`, months old. This is
  **not** a hard violation. Do the cache cleaning only inside your own directory.

## Defects of the work orders that I allowed: do not repeat

- **An acceptance condition inexpressible by the instrument.** I demanded that after the mending
  the suspicions of the instrument disappear. The executor computed and showed that an honest
  mending will not remove them. The right condition: the set of suspicions after the edits is
  **the same** as before them, there are no new ones, the numbers have not got worse.
- **An intermediate packet as a separate turn.** A sub-agent cannot resume itself:
  having interrupted the turn, it delivers the packet and waits. It cost 25 minutes of idle time.
  Demand one final packet, do not interrupt the turn.
- **An incomplete list of permitted commands** for an instrument that I myself ordered
  to reuse (`git branch --show-current`, `git diff --no-ext-diff
  --binary`, `git hash-object` without `-w`). Extend the list in advance.
- **Reading the input after the edit.** Put the requirement "read the input before the first edit"
  at the top as a separate paragraph and demand a confirmation in the packet.

## What was found and mended in substance

Four losses of content in the published translations: the translation lost the refining
member: "about what happened", "of the edit", "in the dictionary", "they removed the mark anyway
themselves". Each is provably an oversight: the same author in the same file translated the same construction
completely. Plus one weakening of a ban: `is not allowed` where
the Russian says «нельзя» ("must not").

No instrument catches a loss of content by itself: it was found by eye and
by an independent check, and only after that the instrument was built.

## Another open track, do not mix it with this one

The queue of the handed-over audit by the cards of corrections based on experiments: tasks 6,
7 and 8 are not closed. The handover note is
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-25/session-takeover.md`.
Task 6 (an unknown saved version at the disk boundary) has
a published but **unchecked** snapshot of the edit in the file of checks.
