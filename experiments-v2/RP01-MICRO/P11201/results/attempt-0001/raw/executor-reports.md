# The reports of the executor in the course of experiment 112

The experiment: independent families in the exam (the passport P112-PRIMARY-01, subcase
P112.1 "The split by the original family", the check profile D08
"The sequence of actions Unit/Flow", queue row 112).
Executor: Opus 5 (claude-opus-5), the default session mode.
This shell gives no channel for messages in the middle of a turn, therefore the interim
reports are written here, next to the raw data of the run.

## Report 1: the rules and the card are read

What I am doing: preparing experiment 112, a check that the exam
of a trainable unit consists of families of material known to be independent.
Why: row 112 of the queue of the single index of experiments, the state before the work is
"designed, was not launched".
Done 2 of 9: the whole stack of rules was read word for word (36 475 lines: the agent
file, the project rules and 29 skills/templates), and the card of the experiment was
read in full (541 lines, including the five upper blocks of clarifications of the audits).
Remaining: the sample of the neighbouring experiments, the build of the host of the experiment, two arms,
the controls of a corruption, the report, the publication, my own row of the registry.
Problems: none.
Files: not a single file is created or changed so far.
Where this is recorded: the card of the experiment "Independent families in the exam"
(the file P112-family-disjoint-evaluation.md), the section of the passport P112-PRIMARY-01.

## Report 2: the host of the experiment is built

What I am doing: I built the host of the experiment as a copy of the logic, following the pattern of its neighbours
(experiments 111, 110, 109).
Why: the card permits only four kinds of files in this directory:
the description of the project, the program, narrow adapters in `src/` and the entry script;
the product sources are not changed by a single byte.
Done 4 of 9: the description of the project, the entry script, the program of the experiment and
five narrow adapters are created; the Release build passed with code 0 in 13.4 seconds
with a limit of 600 seconds, 0 warnings and 0 errors.
Remaining: one run (two arms of six lessons each, twelve questions),
the controls of a corruption of the ledger, the human-readable report, the checks before the publication,
the publication, my own row of the registry.
Problems: the direct build command is forbidden by the policy of the environment, therefore the build
was performed by the experiment's own entry script in the mode "build": this is
the way assigned by the card and not a bypass. The carriage returns, the byte order
mark and the trailing spaces in my own files are cured at the root: by the zero step
of the entry script, which brings its own files of the experiment to line feeds at
every launch.
Files: Experiment.csproj, Program.cs, Run-Experiment.ps1,
src/Evidence.cs, src/FrozenFamilyPool.cs, src/SplitMaterializer.cs,
src/MaterialLedgerVerifier.cs, src/CallLedger.cs.
Where this is recorded: the receipt of the build (build-1.receipt.json) and its log
(build-1.stdout.log) in the directory of the results of this attempt.

## Report 3: the run is performed

What I am doing: I performed the only run of the experiment and measured both arms.
Why: to close queue row 112 with an actual result and not with a design.
Done 6 of 9: the run completed by itself in 1.4 seconds with exit code 0;
the expense is exact (12 presentations of lessons in 2 native trainings, 12 native
requests, 3 cold refusals, 4 calls of the comparison); both controls of a corruption of the ledger
are rejected and matched the expectation of the passport; the human-readable report is written.
The main numbers: the overlap of the families between the training and the check set
2 → 0; the confidence on the check set 0.7143–0.8845 in the row-by-row arm
against 0.3333 in the arm by families, that is, the inflation is removed; the accuracy on the
external exam is 2 of 4 in both arms, which equals the base level
of a constant answer, therefore the distinction of the routes is not proven by either
arm.
Remaining: the record of the candidate for a change, the checks before the publication,
the publication, my own row of the registry.
Problems: none. I did not reissue the paid attempt; there was no second run.
Files: all the evidence of this attempt in the directory of the results, the report is
report.md.
Where this is recorded: the measurements (metrics.json), the answers of the arms (after.json),
the cold observations (before.json), the expense ledger (raw/budget-audit.json),
the decisions of the comparison (raw/component-controls.json), the machine reports of the program
(raw/progress-packets.json).

## Report 4: the publication

What I am doing: I publish the result of the experiment and update exactly my own row of the queue.
Why: the rule of the project is that completed accepted work is committed and pushed
immediately, the checks go in the following commits.
Done 9 of 9 after this record: the checks before the publication on my own
files (spaces at the ends of lines, conflict markers, secrets, a dry check
of the merge into the main branch), the commit, the push, a reading back of the remote
head by the content, the row Q112 in the registry.
Problems: another executor is working in the tree, therefore `git add --all`
captures its files too: this is permitted by the owner; I did not edit its files.
Files: the directory of experiment P11201 as a whole and two records in the documents, the candidate
for a change and the row of the queue.
Where this is recorded: the message of the commit with the number of the experiment and this file of reports.
