# Session handover note — 25.11.2026

For the next managing session. Written at the owner's direct instruction to close the round.
Branch `codex/dpo-implementation`, working root `C:\Projects\llm_mvp_core`.

## Addition of the receiving session — 25.11.2026

At the owner's new direct instruction, this short round is closed with a handover
note. No transfers or corrections were started in it; no executors were started,
the product code and checks were not changed, and builds and tests were not run.

Confirmed in this session: before this addition the head of the branch was
`54db6cdf3863f52e8936bc856257189c04dabeb9`, and the working tree was clean;
`git pull --ff-only` finished with code 0 and the message `Already up to date`.
This note and the composition of the named commit were read: five files, including
the unfinished edit `Tests/DpoPairTransactionRegressionTests.cs` and its base evidence.
The content of the product code and the results of the checks of the previous round were not
verified anew. The table «five of eight» below is evidence handed over by the previous
session, not a new acceptance by the receiving session. The absence of a change to the product
file does not by itself prove the absence of errors in the product or in the checks.

The goal was read from disk:
`C:\Users\usr01\.codex\attachments\44f5e9e7-63b3-4fd0-887c-7cfe3afada39\goal-objective.md`.
The owner's last clarification for the executor: **Astra 6, extra high**
(`gpt-6-astra`, `xhigh`). The main priority stays with the transfer cards;
incoming audits do not cancel the main list. Proving experiments again is not required.

The full loading of the mandatory instructions **is not complete**: the attempt to read
the canonical `AGENTS.md` and `CLAUDE.md` returned truncated output; the mandatory skills
were not fully loaded. This is not a full reload. The initial encoding error of the
Python output was removed with the parameter `-X utf8`, but this does not remove the truncation.
The next session must read the mandatory files in consecutive full
parts, load all the required skills, then read the index and the actual code
before choosing a card. Repeat the loading before each card/correction
and at least once every 30 minutes. The historical requirements below on extended checks
should not be automatically turned into a repeated proof of experiments;
the current card and the owner's direct instruction on minimal checks apply.

Open work stays open: the unfinished edit of task 6, task 7 and
the remaining traversal of the transfers. This addition completes the handover, not these tasks.

## What this round was

The work followed the queue of the handed-over publication audit of 25.11.2026 (the mark
`TRANSFER-AUDIT-20261125-980a4b40` in the cards). The queue has eight tasks.

## State of the audit queue: five of eight closed

Checked against the live code and the history, not against the text of the audit.

| Queue task | State | Acceptance commit |
|---|---|---|
| 1. Reconciling the restored checkpoint with supervised-only training | closed | `26ee2409477` |
| 2. The weight and learning-rate budget took effect | closed | `fe81bc4efc7` |
| 3. Publication of the lesson checkpoint and its read-back | closed | `58ab2ea2d2b`, `86e8b2b11a4` |
| 4. The server entry point and its registration | closed | `c9f5179e8b2` |
| 5. Aligning the two arms of the context-dictionary check | closed | `80de5a7ee66` |
| 6. Unknown saved version at the disk boundary | **in progress, not finished** | — |
| 7. The Q06 write and adjacent restorations: the format of the real writer and the ordinary reader | not started | — |
| 8. Continuing the traversal of the transfer registry with a check of the freshness of former remainders | partly (traversals `ea17acb96c1`, `d7f952c16c1`, `972ced6c053`, `5a38548b4c9`) | — |

**Important for choosing work:** the text of the audit and the state column in the registry lag behind
the live code. The five tasks above looked open according to the text but were already done.
Before any work order, open the named method itself and read its body.

## Task 6: what exactly is unfinished

Card: `17-dpo-sft-correction-collision.md`, section
«Audit of 25.11.2026: check the saved version at the disk boundary» (the very top of the file). Read it first.

**The essence of the gap.** The check `CorrectedCandidate_RestoresByStoredVersion_AndRefusesUnknownVersion`
(`Tests/DpoPairTransactionRegressionTests.cs`, declared on line 424) promises by its name
a refusal on the saved version, but its negative case changed the version on the input seed
of the **request**. In the product `14.ContinuousLearning/Feedback/FileDpoPairStore.Transactions.cs` there are
two different version checks: of the request (around 1982) and of the domain seed saved on disk
(around 2000). Both return **one and the same** refusal code — the constant is declared once,
on line 56. Therefore an assertion on the refusal code does not distinguish which one fired;
the first one fired, and control never reached the second.

**The executor's finding, verified by the architect against the live code.** The saved transaction
is protected by the record's own fingerprint: reading recomputes the fingerprint and on a
mismatch returns a store-corruption refusal (`:3461–3467`). Therefore a simple
substitution of the version bytes in the file would give NOT that refusal. The lawful path is already accepted in the same
check file: rewriting the record with the fingerprint recomputed in the same way as the
product computes it — the techniques are declared on lines 1026 and 1068 of the same check file and are already
used on 762, 795, 809. The record stays correctly serialized.

**The distinguishing instrument.** The check of the saved seed stands before the reconciliation
«recorded seed against declared» (`:2003`). When this check is bypassed, control reaches the reconciliation and
returns a visibly different refusal code. So bypassing the second check must turn
the new case red on its own assertion, while bypassing the first must leave it green.
This is the only instrument that distinguishes two checks with a common refusal code.

## What lies in the tree at the moment of handover

- `Tests/DpoPairTransactionRegressionTests.cs` — the executor's edit, 65 added,
  12 deleted. **Not run, not read by me line by line, not accepted.** This is a snapshot
  of unfinished work, published at the owner's order not to lose a single byte.
- `artifacts/fbe/FIX-MC/stored-seed-version-boundary-2026-11-25/` — evidence: the base
  measurement by names before the edit (18 names, all green, 0 failures), the run output.
- The product file **was not changed**: there is no temporary breakage of the product in the snapshot.

## What to do next on task 6

1. Read freshly the project rules, the agent rules file and the assigned skills.
2. Read the top audit of card 17 first, before searching for callers.
3. Read the edit in the check file line by line and decide: finish it or redo it.
4. Run the addressed filter by the class `DpoPairTransactionRegressionTests`.
5. Two sensitivity controls: bypassing the second check — red on its own
   assertion; bypassing the first — stays green. Restore the product byte by byte with
   a fingerprint check and a **forced** rebuild (`--no-incremental`):
   a byte-by-byte restore keeps the modification time, and an ordinary build does not recompile.
6. Preservation measurement by names against the base measurement from the evidence: 18 names, 0 lost.
7. An independent check, then the architect's personal check of the diff, then publication.

## Instruments and traps checked in this round

- A full search over the whole tree hits the time limit; search over tracked
  files (`git grep`).
- There are more than twenty copies of `FileDpoPairStore.Transactions.cs` in the tree (experiment projects).
  There is exactly one product path: `14.ContinuousLearning/Feedback/`.
- `cd` in a command shifts the working directory of the session — give absolute paths.
- Run the gates before a commit as separate commands with a check of the return code:
  in a chain via `&&` a search without matches breaks the chain, and the gate is silently not executed.
- Run `git push` as a separate command: in a chain with a pipe it gives a false failure.
- The limit of active time in a work order: compute it from the protocol of the work order, not from habit.
  For a protocol with two forced rebuilds ten minutes are unreachable;
  instead of a timer, require interim reports.
- A status request to the executor eats its whole move — do not ask, wait for the report.
- A flat processor load of the build does not prove a hang: the executor's reading and thinking
  do not consume the build's processor.
