# The separate build and launch of P108–P113

Six `Run-Experiment.ps1` call one `ExperimentLauncher.psm1`.
A claim with exclusive access is held from the entrance to the final record.
Even a ready successful result is read only after the claim is captured.
The build writes a separate receipt `experiment-build/v1`, the source fingerprints
and the identity of the artifact. `BUILT_ONLY` does not finish the experiment and does not erase its refusal.
Every entrance/stage is saved in a separate `invocations/<id>`.

`all`, `build`, `run` keep the purpose and the former limits of the owners.
P108: 600/900/1500 s; P110: 600/1200/1800 s. P109/P112 has the stages
600/1200 s, P111/P113 has 600/900 s; a zero common limit means
that the former owner had no separate common limit.
P108 `verify-saved` still calls `--verify-saved` with separate
directories of the source result and of the repair. This is not a repetition of PRIMARY.
The old `selftest-launcher` requires a new explicit QA entrance below: the file of the
historical child process and the old results of the repair are not overwritten.
There is no longer a normalization of Program.cs, projects or other files at the entrance.

The terminal receipt `experiment-terminal/v1` is checked by types,
experiment/attempt/stage, obligatory outcomes and the consistency of the code.
A non-zero code of the child is saved separately and is returned outside.
A measurement FAIL with child0 returns 21, a budget FAIL returns 22, an unknown outcome 11,
a concurrent entrance 12, a stage deadline 124, a common deadline 125,
an unconfirmed stop of the tree 126. A scientific zero is not an error.
The old P107 budget7/P108 budget8 are not renamed.

The old exit/run/status are read by six explicit schemas from one buffer per file.
A known consistent failure7 stays 7. Process0 of the old P108/P109
does not close unknown obligatory outcomes: 11 is returned without a new
callback. P110–P113 can return 0 only as consistent saved
testimony, without a fresh scientific re-attestation. History is not rewritten.

## Isolated QA without a model

`qa/Invoke-LauncherAcceptance.ps1 -OutputRoot <a new qa-results/q03-execution/...>`
calls the real six wrappers in the mode `-Mode qa`. The explicit QaStage,
QaAttemptId, QaOutputRoot and QaFixture change the command of the child and the directory,
while the claim, deadlines, adapters, terminal validator and finalizer stay common.
The full passport and the independent expected IDs are in the directory of the concrete QA.
Not a single command of the experiment/dotnet/Train/Forward/Generate is called in this mode.

The declared identity fixture is fixed before the claim. The child process reports the
SHA/size of exactly the buffer it parsed; the common finalizer compares it with the
saved identity. This is a check of the input of the imitator and not a proof of the closure of
real model inputs. The neighbouring `New-RunBinding.ps1` has its own lifecycle
and a synchronous dotnet API; its source-closure guarantees are not ascribed to this helper.

The stop of the tree is confirmed for the observed PIDs and start times.
Only a candidate that began not earlier than its
parent is accepted into the tree: Windows keeps the number of the parent after its death, therefore a foreign
surviving process can point to a number that was later given to our child.
A provably earlier start means a substitution of the number and not an unstopped
descendant; an unreadable start time stays in the tree, because this way the check is
only stricter. Without this rule a fully stopped tree looked
unstopped, and the technical recovery was blocked while a foreign
process was alive. An absent observation or a live descendant do not give a PASS. The negative
control intentionally stops only the root; the original FAIL is fixed before a
separate emergency cleanup. Such a cleanup does not change the outcome of the stop check.

A spawned process is counted by the record of the parent and not by the file that the child
writes about itself. The parent records the spawning right on its success and only by the
process number: the number is available unconditionally at the moment of the return, and the count
needs only it. The start time goes as a separate field where possible, with an explicit
mark "not read" when the process has already exited; it is needed for matching
during the traversal of the tree and not for the count. Reading the identity never decides whether the
spawning is recorded. The reason: a child that the check has to kill cannot also be
a witness of its own existence: it would have to win a race with its
death. The child's self-record is kept as a diagnostic and as a second independent
side: for children that the check does not kill, the number of the parent's records and the number of
self-records are compared by the process number, therefore neither of the
sides can diverge unnoticed. The comparison goes by the number and not by the identity, because an
unread start time is a lawful outcome for an already exited process and would give a
false divergence; and within one directory of a case, because over the whole
run a number reused by the system would give the reverse error, a false
match, when a present self-record of one case covers a lost
self-record of another. The scope of the comparison is recorded in the result: how many receipts of
stages are really compared by two sides and how many are counted only by the
record of the parent.

The distinguishing ability of the new count is proven by the file
`counting-basis-discrimination.json` in the root of the acceptance run. It is derived from the data of
the same run: three numbers are recorded for every role: how many spawnings the new
basis gave, how many of them have a self-record at all and how many spawnings the former
basis would have lost under the very conditions for the sake of which the basis was changed, that is,
if not a single doomed child had won the race with its death. A doomed one is
the number of a process that the stage did not reap by an exit code: its own
child with a deadline outcome, a descendant found by the traversal of the tree, or a process finished off
by a separate emergency cleanup of the check. This number agrees with the scope of the comparison in the same
result: there are as many doomed children of stages as receipts counted only by the
parent, and all grandchildren are added to them, therefore two numbers of one run cannot
diverge unnoticed. For entrances the
counterpart number is taken from the check's own memory, because the former count of
entrances was it and not the child's self-record. The file is a proof and not a condition of the
verdict: lost records of the parent already turn red through the counters of categories and through the
comparison of the two sides. The remainder of the risk is recorded there too: the key by the process number lets in the
reverse error, and therefore the comparison is narrowed to one directory of a case. The same difference
is printed by the line `Q03 discrimination new/old_if_race_lost`.

The counters of processes are derived from the call points of the imitator itself and not fitted
to the observation: the derivation is recorded next to every constant, how many entrances
every loop gives and which stage spawns a child. A refusal names the diverged
category itself: the first line prints the verdict, the exit code and the reason, then the
observed and expected value for every category and the list of the diverged
keys. The same analysis is saved in `count-reconciliation.json` next to
`qa-result.json`, therefore a divergence is visible without a manual comparison of two maps of
counters inside a large result.
