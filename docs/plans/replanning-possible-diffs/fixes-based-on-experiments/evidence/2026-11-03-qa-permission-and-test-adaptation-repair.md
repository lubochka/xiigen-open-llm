# Why the executor did not run the tests and how the QA context was corrected

3 November 2026. This is an audit of the instructions and their edit at Luba's direct request. Product builds/tests were not run in this work; the correction of the test set made by another operational session is not attributed to this work.

## Confirmed cause: two different constraints

**The technical refusal was real.** The parent read the primary tool_result in [the Claude log](C:/Users/usr01/.claude/projects/C--Projects-llm-mvp-core/8793fc8d-1332-4588-8161-7473318bae55.jsonl:11168):

| Record | What is confirmed |
|---|---|
|11168, 05:13:10.595Z|The Bash hook rejected the command by the pattern Bash(dotnet build *)|
|11718, 06:07:35.358Z|The same refusal by Bash(dotnet test *)|
|11733, 06:07:55.737Z|Four deny rules for build/test in Bash and PowerShell were removed; seven other bans were left|
|11740, 06:08:15.094Z|build --help was shown successfully; this is not a build of the project and not a test run|

The four refusals claimed in the retelling were not each attested separately; the two named refusals and the record of the removal of the four rules were checked directly. The current C:/Projects/llm_mvp_core/.claude/settings.local.json also does not contain build/test in deny; run/tatoeba/Start-Process remain. **This configuration was not changed in this work.** The old refusal must neither be declared invented nor go on being used as a current ban after its removal. A possible different future refusal is checked on the basis of its actual result.

Subagent /root/post117_card_review independently found the mechanism: context-mode routing.mjs:712–716 returns a refusal under the security policy; security.ts:370 loads the project settings. Its answer is a check of sources, not a runtime execution.

**The textual error was separate:** the global AGENTS assigned audit evidence to the research ban on builds/tests; the local AGENTS kept the research phase and the September «current» assignment. The executor of a new repair order could inherit someone else's old phase. The live global/local AGENTS and the canonical AGENTS/CLAUDE now distinguish an assigned code audit/QA/repair from an explicitly limited search/documentation.

## Corrected decisions in the skills

- QA no longer blocks a diagnostic build because an old completion package is absent, and does not use the tail of a log as proof of a run.
- Triage leaves an unknown baseline unknown; it is not equated with a new test. The place of the exception before/after Act is a hint, not a proven class of cause.
- Bug-to-tests and test-integrity permit a justified adaptation of a wrong assertion according to an independent, already approved contract. A change of the user's requirement is separated from an ordinary edit of a test; fitting expected to a broken actual is forbidden.
- Systematic-debugging does not require three red tests for every correction and does not propose --no-build before a fresh build.
- Integration-testing distinguishes the main test project from the explicitly assigned Checks of an experiment; it does not take the number of neighbours alone for KNN correctness.
- Debug-session keeps the original handle, the identity of the version and the validity of a constraint; an old ban does not become indefinite.
- The main skills of architecture/planning/code review/code execution and the entries 03/40/45/120 lead to [the live contract 46](../../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md). It contains the table «stage → skill → application», commands, examples of a correct/incorrect repair and a short prompt for the executor.

## What TRX files and geometry tests do not prove

The first snapshot of the TestResults folder is the baseline. Even a later new file/mtime does not prove a new test: a copy of an old TRX, an intermediate result and a foreign process are possible. A link between the command/handle, the run directory, the internal TestRun id/Times, terminal/exit and the build is needed. The claim «after the first poll all signals are real» is corrected as logically insufficient.

In VisualCriticSeesSceneGeometryTests, according to the source, there are eight methods: five intended distinguishing cases, two guard cases and one characterisation of the old rule. Their actual red/green must not be claimed without running the corresponding versions. The registry keeps the owner's acceptance of a narrow change of the contract, but the removed ban does not justify a further absence of acceptance. The path through Flow to the critic and the ordinary producer of geometry are different proofs. When the producer is absent, the ordinary E2E must not be declared connected; an untrained scaffold does not become trained because of a new field.

## Limits of reading and checking

QA-session-type, test-failure-triage, systematic-debugging, debug-session, integration-testing, bug-to-tests and test-integrity (the last one read to the end in ranges after the truncation of the first output), prompt-patch-authoring, human-communication-GLOSSARY and skill-creator were reread in full. The local AGENTS was read in full. The large canonical AGENTS/CLAUDE, the architecture/planning/code-review skills and verification-before-completion were read in a targeted way; this work does not claim a full repeated reading of the whole main stack.

The new contract and the changes are live instructions, not proof that another executor has already followed them. The status of builds, the numbers of passed tests and the readiness of the product are not attested by this documentary work.

## Independent application of the rules to situations

Worker /root/post117_card_review read 46 in full and applied it to three textual situations: an audit after int→long with an unknown baseline; an explicitly documentary order with an old test command inside a card; a new mtime with old Times in the TRX. The results were, respectively, an assigned QA execution with adaptation according to the contract, keeping the documentary boundary, and a refusal to count the artifact as a fresh PASS. This is a check of decisions according to the instruction, not three runtime runs.

The review revealed remaining contradictions of old examples. Corrected: a new failing test no longer proves a regression without a former PASS; the QA example gets a unique results-directory; bug-to-tests uses an explicit project/configuration and a filter through a vertical bar, not a literal OR, and does not unconditionally require two red cases. The later check of the text and links refers to these changes; a result of executing the product according to them is not claimed.

The spread of the old quota of three red cases was also corrected in pipeline-bug-taxonomy, self-extension-session and session-scope-resolution. In the QA example, the substitution of the number of actual DPO rows by the number of grep matches in the sources was removed. In 45, an isolated correction of the training fixture of an assigned regression test according to an already approved premise is explicitly permitted; a new scientific programme remains a separate assignment. A check of the 29 changed live files found no missing local targets of Markdown links and no conflict markers; this is not a check of all internal anchors and not a product run. The original BOM markers of the canonical files are kept, and no new ones were added.
