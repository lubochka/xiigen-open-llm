# Find the tools and wait for the own launch

<!-- EXECUTOR-CONTEXT-120:START -->
## Mandatory entry before a new audit or assignment

[Contract 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

Before any action read the chosen card in full and its local section 120, source/raw and the actual route producer→ordinary caller→learner→consumer; local HEAD, published SHA and dirty bytes are distinguished. The lists of skills below are additional, not an exemption from the full fresh stack of 120. The historical Tier3/vocab/split/UI/Git/model rules do not extend the current passport and authorization.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.

**Preserving the setup:** do not repeat an exact recorded result; an old NOT_RUN does not rank above the current Q row. The full outer/nested budget and the independent gold stay with the card; a recount of raw data/a structural guard with Train0 does not replace the mandatory training cycle and does not get a fictitious Train. The executor must not invent commands, API and filters. The entry is mandatory also in the passed prompt of the chosen ID.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — A claim suffix does not allow a second process

**The contract.** One logical claim of the exact ID, the process identity and a staged receipt are mandatory. A Active/UNKNOWN process is waited for by the original handle. A nonzero exit does not prove that there was no Forward/update. A PRE_MODEL failure and UPDATE_ISSUED/STATE_SAVED require different recovery paths.

**The error and the expected check.** The runner control uses a dummy paid counter: a late report error does not increase it a second time. A build timeout is bound to a concrete child and its terminal receipt; a timeout of a tool does not prove an end of the process. All build/load failures enter the price; an absence of output is not a permission for a re-entry.

The source: [the audit 120](../fixes-based-on-experiments/120-post102-transfer-and-executor-audit-2026-11-02.md); the valid roles of skills, WRONG/CORRECT, testing/recovery and the boundaries of the authority — [40](40-effective-executor-context-2026-11-02.md). The doses, the factors and the historical raw are kept. This contract does not launch PRIMARY and does not declare future tests performed.
<!-- POST102-AUDIT-2026-11-02:END -->


21 October 2026. A mandatory part of each card and each prompt. It supplements [the contract 30](30-failure-recovery-and-learning-validity.md): the former ban "do not wait with the same tool again" is cancelled. Only documents change; the commands of experiments, processes, skills and the configuration of tools are not changed by this work. The runtime remains within a direct permission for a concrete experiment/programme.

## First choose the means of launch and waiting

The executor is obliged to use the available skills/references and find the tools by itself, and not ask the user with which tool to wait or launch a command. This is a search for the means of performing an **already assigned** recipe, not a choice of another host, Student, model of the agent, dataset or experiment.

1. Read the catalogue of tools available in the current session: the already declared tools and their descriptions; if there is discovery/tool-search, search by the capabilities `process execution`, `wait/resume`, `process status/output`, `filesystem read`. Use the real name of the discovery API from the current environment, do not invent `list_tools`/`tool_search`. The metadata from the instruction of a tool are the primary source about its parameters.
2. Read the scheme of the chosen launch and wait/status: the returned ID, the sign of an unfinished operation, the terminal exit, the duration of waiting, the cancellation and the fate of the process after a timeout. A found hint or a name of a tool without a scheme do not prove these properties. If the metadata are not sufficient, read a concrete local reference; do not go over all skills again and do not install a new plugin/SDK for the sake of waiting.
3. **Before issuing a command** choose exactly one supported way: an asynchronous launch with a handle and a bounded wait/resume; or a documented synchronous launch, if its limits really cover the allowed operation and the requirements of responsiveness. If the provider does not keep the process after a timeout, do not use it for a long operation, relying on a retry. Choose an already available provider that supports such a launch; at its absence name the exact unsupported contract after a check of the available means.
4. In the already assigned log/report keep `tool_wait_binding`: the provider and the names of the tools, where the scheme was read from, the handle field, ongoing/terminal markers, the meaning of timeout/yield, the exact H/R/entry, the moment of issuing and the experiment deadline. After the launch add the actual handle and the known PID/start time. A separate new result-root for this record is not needed. The model of the executor is the default of the session, without an override.

The ability to find a tool does not allow launching an experiment in the research phase. In the present assignment only a reading of the sources and an edit of the cards are performed.

## One issuing; the waiting and the result in the same task

`NOT_ISSUED → ISSUED(handle) → WAITING → TERMINAL(exit) → READ_RESULT → REPORT`.

**ISSUED and WAITING are not a ground to end the turn.** After the answer "running" the next step is the regular waiting for the original handle, and after terminal the reading of the result. A final answer "launched, waiting for a notification / will report later" breaks off the work and is forbidden. A short necessary message about the state goes into commentary with a continuation of the waiting in the same active turn. Do not repeat the messages "waiting" at each timeout and do not ask the question "whether to continue waiting".

- Launch — exactly once. Keep **the ID that this provider returned**. Session ID, exec cell ID, terminal ID and OS PID are not interchangeable; a PID is also checked by the creation time.
- At running/yield/a partial stdout use the documented blocking/event wait/resume **of the same handle**. Choose the largest supported interval within 60 seconds and the remaining experiment deadline, so as not to spend calls on small intervals. If after a real waiting the answer is running, continue the same wait. A quiet stage without stdout is normal.
- Two identical quick non-blocking status/read in a row are a signal to stop this way and move to a real wait. This is a limit of emergency diagnostics, **not an instruction to poll twice regularly**. An instant error, invalid arguments or an empty answer are not a waiting: read the scheme and change the faulty way of observation. Normal blocking waits are not limited to two.
- At a fault of the channel perform once the finite independent diagnostics from the contract 30, then return to waiting for the live operation. Do not relaunch the entry and do not reset the deadline. Do not type Start-Sleep into a busy terminal.
- After a terminal event immediately obtain the status/exit of the original operation and read the assigned raw/stdout/stderr. If the provider completes a child task separately from the external wrapper, check exactly the assigned chain by the binding. A notification about the end of an auxiliary waiter does not prove the completion of the experiment. Then write the assigned report with separate execution/learning/hypothesis statuses; the waiting does not substitute the check of training.
- A direct STOP/NEXT of Luba has an immediate priority. At a proven external blocker or a forced interruption do not declare a successful completion: indicate INCOMPLETE and the exact handle/known state/refusal. Do not promise an automatic continuation that the environment does not guarantee. A mere absence of stdout or of useful parallel work is not a blocker.

### Auto-notification does not replace the waiting

The phrase of the tool «you will be notified» reports about an event, but by itself does not confirm that after the final the model will resume and read the result. Before the launch read the documented way of **receiving and handling** this event in the current session: the regular event wait/resume or a supported suspension and continuation of the active task. A technical yield of such a mechanism is not equal to a final user report. Do not claim "the notification is armed, so this is not a stop" without a confirmed continuation contract.

If a tool forbids polling a file or sleep, keep the ban. Do not bypass it with a loop Bash/PowerShell, a new background waiter, timer→status polling or a second monitor. The claim "there is no blocking tool" requires a check of the real catalogue, of the deferred discovery and of a suitable reference; do not invent names of APIs. If no available mechanism allows observing the completion and continuing the work, choose before the launch another **already available** supported launch/wait provider. If the operation is already issued — keep its handle, use an allowed channel of observation; at a proven impossibility honestly mark the concrete blocker and INCOMPLETE. Do not pass this off as a "quiet waiting", do not repeat the launch and do not ask the user to perform it anew.

### The waiting does not create new work and a new expense

During WAITING perform only the regular waiting, the necessary finite diagnostics of its refusal and the handling of new instructions of Luba. **Do not invent work for yourself:** do not write pair-summary-report.py, new manifest/receipts, additional analyzers or documentation; do not move to other cards and do not launch agents "while we wait". The presence of a requirement for the final report does not allow creating new tools at this time. If the preparation of a concrete artifact is already explicitly included into the recipe, perform it in the assigned phase; use the existing means of reading after terminal. An ordinary silence during a real wait is the right behaviour.

Do not create background bash/PowerShell-loop waiters, periodic monitors/watchdogs, notifications every N steps or schedules of wake-ups. A replacement of a monitor with a second background waiter keeps the error, if the executor again ends the turn. A stop of an extra observer by itself does not complete the waiting for the original experiment; do not confuse its ID with the run handle. Do not stop and do not relaunch the experiment for the sake of removing an observer. These direct instructions of Luba have priority over the historical recommendations about heartbeat/watchdog or "useful work in parallel"; it is not required to change skills or AGENTS.md.

## Three different time limits

| Limit | What it means | What must not be concluded |
|---|---|---|
| `yield_time` / the duration of one wait | When the tool returns control, possibly with a live handle | That the process completed or must be launched again |
| RPC/transport/tool timeout | The call channel stopped waiting; the fate of the child process is determined by the scheme of the provider | That Train did not start, the process is killed or `results-02` needs to be chosen |
| Experiment/phase deadline of the card | The maximal time of the already assigned work, including its declared stages | That it may be reset by a new handle or that TRAIN may be shortened to two minutes for the convenience of a tool |

After a timeout check the own handle/PID/exit and the direct files. If a tool documentedly kills the process at a timeout, confirm the terminal state; if the semantics is unknown, keep `OUTCOME_UNKNOWN`, do not declare never-started. A new 25-minute synchronous launch is not a continuation of the old background run. Moving to another channel of **observation** of the same process is allowed; repeating the entry under the guise of diagnostics is forbidden.

The terminal exit and the existing result are checked together. Partial JSON, file existence, a completed build, an empty log or an atomic claim do not confirm a successful training. An error of the reading channel does not prove "the files lag behind by tens of minutes"; one must not claim an inner cache bug or a hard 2-minute limit without a reference/observation. Facts are needed: the command issue time, the handle, the actual elapsed, the stage, the exit, direct filesystem metadata and the source of the error message.

## The exact binding for the Codex tools of this session

These are the read schemes of the current tools, **not** the Kiro API and not a proof of their availability at another executor.

| What the tool returned | How to continue | The mandatory limitation |
|---|---|---|
| `exec_command`: `session_id`, the process is still working | `write_stdin` with the same `session_id`, an empty `chars` and a supported `yield_time_ms` of no more than 60000 | An empty input waits/reads; do not send launch/Start-Sleep into the stdin of a working process |
| `functions.exec`: `Script running with cell ID ...` | `functions.wait` with the same `cell_id`, a waiting of no more than 60000ms | Only after such an answer; do not pass the process session_id to it and do not repeat the original exec |
| An active research worker | `collaboration.wait_agent` with a limited timeout, then read the arrived packet/status | A timeout of the waiting does not mean the completion of the worker; do not launch a second one at a valid limit of one |
| `clock.sleep` exists in the catalogue | Do not choose it instead of an available process wait | A timer does not report the terminal state; it is forbidden at a provider no-sleep and does not justify timer→status polling |

For `exec_command` the field `yield_time_ms` limits the first waiting, and a return of `session_id` means the necessity of a continuation through `write_stdin`. Neither an absence of stdout nor an early return with session_id means a stop. For `functions.wait` the prerequisite is directly indicated in the scheme: only `Script running with cell ID ...`. These differences need to be read **before**, and not guessed after the launch.

## Kiro and other executors

### The already available skills and references — exact addresses

| Source | What it has and how to apply it here |
|---|---|
| [Kiro adapter: xiigen-code-slice](C:/Projects/llm_mvp_core/.kiro/skills/xiigen-code-slice/SKILL.md:10), also 27–37 | Resolve real paths/versions, read the applicable skills and dependencies; do not invent a registry. The adapter itself does not issue tool permissions. This is an entry into the real catalogue, and not a description of the wait API |
| [phase-preflight: Assumption Registry](C:/Projects/llm_mvp_core/docs/skills/phase-preflight-SKILL.md:48) | Check the assumptions by the actual signatures and fix the plan. The application to tools: the parameters timeout/return/handle are taken from the scheme, not from the assumption "it is synchronous" |
| [systematic-debugging: errors and references](C:/Projects/llm_mvp_core/docs/skills/systematic-debugging-SKILL.md:82), also 128–140 | Keep the exact error/stack, read the relevant working reference fully, change one checked hypothesis. One must not explain all failures by "a cache of tens of minutes" without evidence |
| [task-slice-golden-rule: wait and terminal evidence](C:/Projects/llm_mvp_core/docs/skills/task-slice-golden-rule-SKILL.md:65), also 114–118 | **This section is about the supervision of a worker:** timeout/cancel ACK does not prove termination; a healthy active worker is waited for in the regular way. For a process the corresponding conclusion is checked separately by the process-tool schema, and is not declared a property of Kiro by analogy |
| [code-execution: Runtime/Tool Command Construction Gate](C:/Projects/llm_mvp_core/docs/skills/code-execution-SKILL.md:226) | The work order sets the script path, the expected output, exit/stdout/stderr and filenames; do not repeat huge inline commands. Script-file prep/execution after an error applies only until NOT_ISSUED; at an already ISSUED/UNKNOWN it does not allow a repeat of the entry. The current docs-only scope does not allow the execution stage |

These are relevant sections read in an addressed way. Their list is not a claim of a full loading of all skills or of the current callable availability of Kiro tools. It is not required to look for another skill/registry for an ordinary waiting; first these links and the scheme of a really available tool. Do not carry over from an old skill foreign commands, the model of the executor or a runtime permission. An independent opening of a referenced skill does not launch an experiment.

In the planning cwd `.kiro` is not found; the existing Kiro adapter is located in the canonical core by the link above. The historical [Luna skills registry](C:/Projects/llm_mvp_core/.kiro/xiigen-slices/luna/skills.json) does not prove a loading of skills or the presence of a tool in the present Kiro session. [The evidence of the researcher](../2026-10-21-tool-discovery-and-wait-evidence.md) fixes the boundaries of the search; a dedicated actual Kiro wait/process schema is not confirmed by these local files.

The names `execute_pwsh`, `Control Process`, `Read File`, `List Processes` from the sent log are observed signatures of calls, not a full API reference. From the quote one cannot establish the upper timeout, the keep-alive of the child process, the sync/async semantics or the way of resume. Do not carry over the Codex `session_id`/`write_stdin` into Kiro and do not pass off the assumption "execute_pwsh surely waits 25 minutes" as a fact. The executor finds the corresponding **really available** tools by the catalogue of its environment and fills the binding from their scheme. If a concrete tool is not visible, check the discovery/reference, and do not claim an impossibility of execution by one failed call.

## What is forbidden in the cited incident

1. Declaring a non-existent proven two-minute limit and reducing the acquisition/arm budget under it.
2. Asking Luba to perform the command herself while discovery, the regular waiting or independent diagnostics are available.
3. Automatically choosing the first free `results-NN`: this is a new attempt and a new expense, and not a fix of the waiting. The existing result-root/claim/partial are kept.
4. Counting "it builds" as a proof of a trained before; replacing the full-response criterion with a non-zero number of randomly right tokens.
5. After an actually issued operation promising "now I will launch synchronously" without establishing the fate of the former one. One must not launch a command again only to obtain a more convenient output.

At a real external blocker indicate the concrete provider/tool/operation, the read semantics, the actual refusal and the exhausted available read/wait alternatives. The ordinary choice of a tool and the waiting are performed by the executor itself. The report is in Russian in the assigned R/report.md, with separate execution/learning/hypothesis statuses by the contract 30.
