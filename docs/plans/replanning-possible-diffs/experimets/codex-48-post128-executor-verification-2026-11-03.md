# After the audit P128: which property to check and what to count as completion

Date: 3 November 2026. A valid addition to [QA46](46-qa-execution-test-repair-and-fresh-results-2026-11-03.md), [plan 146](../fixes-based-on-experiments/codex-146-post128-addressed-repair-plan-2026-11-03.md) and the cards named in them. Basis: the audit of core `94423d92f01`, planning `33186b6bed` and the subsequent result Q129 in core `abf83ee797b`. This is a correction of the context of the executors; new experiments and product changes are not performed by this document.

## The current step and the saved result

The queue of transfers: [Q01 / 135-R01-CONCURRENCY](../fixes-based-on-experiments/01-registry.md#executor-next), then Q02 → Q03 → Q06. Keep byte-writer b4 and R17; close the observed CAS version, the late cancellation of Evaluate, the ordinary connection of the store and the restoration of the losing candidate by another process. These boundaries are not closed by the former 36 targeted tests.

The queue of experiments: the [live index](cards/00-execution-index.md#experiment-next). At abf83ee 129 of 131 are recorded; Q130 is not recorded, then Q131. Do not launch Q129 again because of the old DESIGNED_NOT_RUN. Its [report](../../../../experiments-v2/RP01-MICRO/P12901/results-01/report.md) shows an exact reproduction of the two presented phrases: the cold machine 0/2, the trained base 1/2, after corrected 2/2 for A and B, after loading by another process also 2/2. After a refusal both models kept 1/2 without a rollback; an improvement of atomicity is not shown. B saved one native call and one discarded training iteration; on corrected the allocated bytes 734432 → 775064 (+5.53%, one observation). The transfer HOLD is kept; a generalisation is not proven.

## Pass the skills together with the concrete application

Before each new work order read anew in full local/canonical AGENTS, CLAUDE and the full [main stack 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md). Indexing, a hash and a found paragraph are not equal to a full rereading. At a truncation read the rest. The model of the executor is its current default model, without an independent replacement. Below are additional applications, not a shortened replacement of the stack.

| When | What to read and apply |
|---|---|
| Before the work order | [Architecture](../../../skills/architect-behavior-classifier-SKILL.md), [start of planning](../../../skills/planning-session-startup-SKILL.md), [plan review](../../../skills/plan-review-SKILL.md): name what is already accepted, one remainder, the real consumer and the basis of expected |
| Before a change and at review | [Code execution](../../../skills/code-execution-SKILL.md), [code examination](../../../skills/code-examination-SKILL.md), [code review](../../../skills/generated-code-review-SKILL.md): go from the regular entry to the changed state and the final decision |
| When composing a copied assignment | [Prompt patch](../../../skills/prompt-patch-authoring-SKILL.md): own WRONG/CORRECT, a named check and the absence of a conflict with the valid passport |
| Before and after a test edit | [QA](../../../skills/qa-session-type-SKILL.md), [test integrity](../../../skills/test-integrity-SKILL.md), [integration](../../../skills/integration-testing-SKILL.md): the reached path, an independent reference, the original and the final build, exact test names |
| At a failure | [Failure triage](../../../skills/test-failure-triage-SKILL.md), [systematic debugging](../../../skills/systematic-debugging-SKILL.md), [debug session](../../../skills/debug-session-SKILL.md), [defect into a test](../../../skills/bug-to-tests-SKILL.md): keep the symptom, determine the cause and correct the corresponding layer |
| Before the report | [Readability](../../../skills/output-readability-gate-SKILL.md), [human architecture](../../../skills/human-readable-architecture-audit-SKILL.md), [glossary](../../../skills/human-communication-GLOSSARY.md): explain in Russian the effect, accuracy, deteriorations and the limit of the proof |

## Three different results of a check

Before the execution each mandatory check receives one type. The order and the budget of the primary experiment are kept.

| Type | Good example | Bad substitution | What changes the result |
|---|---|---|---|
| Integrity of the procedure | The full saved package really contains the mandatory answers/states; one corruption reaches the needed check | A missing answer, a false correct=true or a mismatched state are recorded, but the process is successful | Procedure INVALID and a non-zero exit; the scientific observations are kept with a limitation |
| Scientific result | With a correct procedure B is not better than A; this is an honest zero/negative result | Replace the actual wrong answer of the model to obtain PASS | The procedure may stay VALID and exit0; hypothesis_result negative. This is not an automatic admission of a transfer |
| Acceptance of the transfer | The assigned product path fulfils its contract and a sufficient regression | The result of the experimental copy is attributed to the acting product, or a mandatory refusal is skipped | A violation of the product contract is an unclosed acceptance; its mandatory test fails |

A wrong answer of the model and a wrongly recorded answer are different things. In a study of quality a wrong answer is data. In a check of the preservation of an already learned answer its loss violates the declared restore guarantee. For each test this is assigned in advance, not chosen after the result. Any measured improvement of a useful indicator is recorded as a success of this indicator/domain; the neighbouring deteriorations are stated next to it. The admission of a transfer is determined by the user's rule of benefit and regressions, including the CPU exception, not by one general PASS.

## The refusal must reach the needed check

The control records the original passing package, one corruption, the expected stage, the expected reason, the actually reached stage and the external result. An error of parsing, of the JSON type or of the hash before Load does not confirm a check of the loaded state. A refusal before the needed predicate is a useful separate control, but the needed boundary stays open.

A concrete example Q129: [SavedEvidence.cs](../../../../experiments-v2/RP01-MICRO/P12901/SavedEvidence.cs), the line with `confidence = "NaN"`, creates a string instead of a number. In [validation.json](../../../../experiments-v2/RP01-MICRO/P12901/results-01/validation.json) the refusal happens at String→Double. This is a type check; the reaching of `double.IsFinite` is not proven by it. With an assigned QA check finite/range on an admissible typed input, with separate finite values outside [0,1] and non-numeric doubles on the numerical layer. Do not try to write an inadmissible JSON and call an early parse refusal a check of the numerical branch.

## From the result to the external launch

The matrix 0/0, 9/0, 0/9, 9/9 checks two codes of the producer and the reader. If a verifier takes part, also 0/0/0 → 0 and 0/0/9 → non-zero are mandatory. For each other mandatory child process the same boundary applies. Do not turn a missing process or timeout into zero.

In Q129 the [four recorded combinations](../../../../experiments-v2/RP01-MICRO/P12901/checks-exit-01/results.json) and the [successful terminal](../../../../experiments-v2/RP01-MICRO/P12901/results-01/terminal-shell.json) are kept. The main runner already passes the third exit and ends the shell. Repeating the Say-only repair is not required. However, the helper matrix and the expected mutants inside a successful verifier do not prove an executed negative path of the real verifier process through the external entrypoint.

In an assigned QA a full positive package and one damaged copy of it, fed to the real verifier process, are needed; then the same external consumer of exit must return a refusal. This is a check of saved data and of the launch, Train/Flow/Load=0. Do not call the PRIMARY runner for the sake of a negative exit. If there is no separate mode for this, first implement separate input/output and a safe QA entry within the boundaries of the assigned repair. Before that do not publish an invented command and do not pass off a helper as the full chain.

## A repeated check keeps the old evidence

In the work order name separately `input_root` of the existing package and the new `verification_output_root`. The historical package, including validation/terminal/metrics, is available only for reading. Keep the full list of files and SHA256 before/after; new reports refer to the original run and are written only into a new output. Do not delete former experiments.

In the current P129 `SavedEvidence.Run` reads `Evidence.Root` and writes validation.json into the same place. So the former command `verify results-01` is not a safe repeated viewing. In the future assigned repair separate the input/output; until this possibility appears, read the saved data without calling the writer. For tests keep the own unique folder from QA46; a change of the folder by itself does not prove that the inner writer stopped writing into the old root.

## What to do at a failure of a test

The assigned transfer/QA includes build, discovery, targeted tests and a justified repair of tests. A missing completion report does not forbid a diagnostic build. The commands and projects are taken from the assigned section 146/QA46; `--no-build` is admissible only after a matching fresh build. A change of the source requires a new build. Wait for the original handle with blocking waits until terminal; do not end the round with the word «жду» (waiting) and do not multiply polling processes.

Before changing the expected keep the input, expected/actual, the full log/TRX, command, process exit, source/dirty manifest, DLL hash and the stage. If the independent contract justifies the expected, mend the cause. If the test contradicts the contract, adapt the test and keep the distinguishing negative control. If the user's requirement itself is disputable, pass a concrete decision with variants to the architect; do not ask the general question «may we test?».

A lineage example: two Train rows of one family with identical text and different IDs must keep both identities at a permutation of the trusted list. Replacing FORBIDDEN_CONTENT_OVERLAP with an early LINEAGE_CONTRADICTS_CONTENT without checking the lawful duplicate means hiding a defect of the resolver. The separate Train/Dev and Train/Test flags are checked by four combinations, not by a common OR. The basis and the native addresses: 146/R128-03.

## The mandatory insertion into the passed prompt

> Read the main stack 120 and the table of skills of this addition. Take the queue, the stable ID, what is already accepted and the one remaining section from the live row; do not repeat the old launch. Name the own source/consumer, the type of each mandatory check and the independent expected. Pass a full positive example and one addressed corruption through the same predicate; do not count an early refusal for a late branch. For an assigned QA build the final source, perform discovery and the needed tests, wait for the original handle. Correct a wrong test by the contract; do not fit it to the actual. Direct the check of saved outputs into a separate output without Train/Flow/Load and without overwriting the history. Distinguish the helper exit, the real verifier exit and the external result. The report in Russian: what improved, what remains, what got worse, which checks were really executed and what is open. STOP/NEXT of the user are immediate; after an accepted slice perform the user's git add --all (for a read-only worker the parent does this). By the live index continue only inside the already assigned programme, without returning to the old assignment; the index itself does not permit the next experiment.
