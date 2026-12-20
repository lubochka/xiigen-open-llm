# The search of tools and waiting: confirmed local links

21 October 2026. Worker `/root/rp01_primary_evidence`; READ_ONLY_RESEARCH + this Markdown. Experiments, builds/tests/Train/inference, changes of skills/AGENTS/config/runner/raw and the management of others' processes were not executed. Checked were the documents and the available descriptions of tools, and not the workability of a future Kiro launch.

## The conclusion and a concrete corrected error

Local skills for the check of assumptions, the reading of real signatures and the supervision of active work exist. However in the checked folders a separate `tool-router`/`framework-discovery`/`context-discovery` skill or a full Kiro process/wait API reference is not found. This is a limited result of a search, not a statement about the absence of such means in the whole computer or in Kiro. The statement of the executor about a hard two-minute limit is **not proven**. A timeout of the channel, a yield of the tool and exit/kill of the process are different events; the fate of the process is established by the actual schema of the provider and its receipts, and not by the name of a button.

In the former [contract 30](experimets/30-failure-recovery-and-learning-validity.md:7) the rule "two identical answers — change the diagnostics" was too wide: a normal bounded wait can return running without stdout, although the process is computing properly. The finding is passed to the parent. The addressed readback after its edit confirmed:

- :7–9 exclude a real blocking/event wait from the limit of two fast snapshot/read; a repeated wait goes by the same handle.
- :16 distinguishes the maximum of one wait for responsiveness and the common experiment deadline; timeout/yield is not declared an exit.
- :18 forbids auto `results-NN`, a shortening of the training under the unproven two minutes and a repeated issuing of the command "now synchronously for 25 minutes".

This closes a concrete contradiction with :16 of the former version, which already allowed waiting for a live process until the assigned deadline. My former [evidence](2026-10-21-n63c-rng-learning-evidence.md:48) supported the limitation of useless diagnostics, but did not separate the regular wait explicitly enough. Its narrow conclusion is specified here; it did not prove the impossibility of waiting in Kiro.

## Real local skills and the limit of their applicability

| Checked source | Exact useful rule | What the source does not prove |
|---|---|---|
| [Kiro one-slice adapter](C:/Projects/llm_mvp_core/.kiro/skills/xiigen-code-slice/SKILL.md:10), :10–13,27–37 | The adapter does not give tool permissions; read the real applicable dependencies; resolve paths/versions on the current checkout, do not invent a registry. An inventory does not mean a loading of every skill for every role. | The presence of the launch/wait API in a concrete Kiro session and its parameters. |
| [Kiro always steering](C:/Projects/llm_mvp_core/.kiro/steering/xiigen-continuous-development.md:9), :9–10,22–24 | Keep the actual permission boundaries; the repository text does not allow paid calls/training/environment changes. | The right to execute an experiment from the present research task. |
| [Kiro manual steering](C:/Projects/llm_mvp_core/.kiro/steering/xiigen-luna-through-s02.md:17), :17–20 | The queue does not give a permission, manual steering does not prove a choice of model. | An override of the model of our research or of the future executor. |
| [Kiro Luna adapter](C:/Projects/llm_mvp_core/.kiro/skills/xiigen-luna-through-s02/SKILL.md:7), :7–15 | Read the real start/skills/role packet; do not replace the principal skills by the adapter; an activation does not allow operations. | The tool schema and a proof of runtime recovery. |
| [Kiro skills registry](C:/Projects/llm_mvp_core/.kiro/xiigen-slices/luna/skills.json:3), :3–4,62–77,90–142 | `observed_ref` and the inspected ranges are the origin of an old reading, not a current full loading; routing/dependencies are bound to the role. The JSON is parsed in full, the text of 144 lines is read. | A registry of tools. This is a registry of skills, not a list of the API of a process. |
| [Phase Preflight](C:/Projects/llm_mvp_core/docs/skills/phase-preflight-SKILL.md:48), :48–69,75–100 | Check every assumption by the real signature/interface, at a mismatch change the plan. | The presence of a concrete function in Kiro by analogy with Codex. |
| [Systematic Debugging](C:/Projects/llm_mvp_core/docs/skills/systematic-debugging-SKILL.md:78), :78–85,124–140,167–188 | Read the exact error and the chain; compare with the acting reference; do not pass off the unknown as known; do not repeat random fixes. | The right to reproduce an experiment, to add instrumentation/tests in READ_ONLY_RESEARCH. The commands of the examples are not executed now. |
| [Task Slice Golden Rule](C:/Projects/llm_mvp_core/docs/skills/task-slice-golden-rule-SKILL.md:63), :63–69,109–118 | Timeout/cancellation ACK does not prove termination. A healthy active worker requires a supported wait/status/checkpoint; do not replace live work by a second one. | A coincidence of the worker lifecycle with any OS-process provider; the exact runtime parameters are taken from the schema. |
| [Code Execution](C:/Projects/llm_mvp_core/docs/skills/code-execution-SKILL.md:226), :226–242 | For a complex command assign a script file, stdout/stderr/exit and exact evidence; an oversized inline retry does not cure a tooling failure. | An automatic permission to start a new script after an already issued experiment. The unconditional application of the old phrase :237 "prep/execution" is forbidden here by the current scope/consumed-attempt rule. |
| [Reconnaissance Gate](C:/Projects/llm_mvp_core/docs/skills/reconnaissance-gate-SKILL.md:173), :173–196 | DESIGN_DOC differs from implementation and reconciliation; the text of a skill does not prove "works". | The readiness of the Kiro runtime; numerical review/read floors from other orders do not create new cycles of the current bounded search. |
| [Infrastructure Discovery](C:/Projects/llm_mvp_core/docs/skills/infrastructure-discovery-SKILL.md:70), :70–81 | Check the live boundaries/signatures, do not rely on memory. | Its Step0 :50–55 with full tests is not applicable now: the research phase does not allow tests. This is not a suitable tool-wait reference. |

The check of the presence of `C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/.kiro` returned the absence of the folder. The adapters above are in the canonical `C:/Projects/llm_mvp_core/.kiro`, not in the planning cwd. They must not be called auto-loaded by a concrete external executor without separate evidence.

## What exactly is confirmed by the schemas of the current Codex

The source of this section is the declared tools of **this** session, and not a found file with a Kiro API. For discovery `ALL_TOOLS` with name/description and `tools` in `functions.exec` are available; by the metadata context-mode tools are found. The mere finding of a name does not replace the reading of the schema of a concrete call. One should not invent `list_tools` when the environment does not declare it.

| Contract of the current tool | Semantics |
|---|---|
| `exec_command` | Returns the output and at a continuing process `session_id`. `yield_time_ms` is the maximum of the first wait; the current Windows schema gives the range 10000–30000ms. This limit is not called the duration of the process. |
| `write_stdin` | Accepts **the same** `session_id`; an empty `chars` reads/waits for the continuing process. For an empty poll the schema admits 5000–300000ms; the current working limit of a separate wait ≤60000ms is narrower, to stay responsive. Do not enter a repeated launch command into stdin. |
| `functions.exec` / `functions.wait` | Only the answer `Script running with cell ID ...` gives `cell_id` for `functions.wait`. This is the ID of an orchestration cell, not an OS PID and not `exec_command.session_id`. A repetition of `functions.exec` is not a resume of the old cell. |
| `clock.sleep` | Waits for an interval, may end at a new input; returns elapsed. This is a timer, not a proof of an exit. |
| `collaboration.wait_agent` | Waits for an update of the mailbox. A timeout does not mean the completion of the worker and does not allow a second worker against the limit. This is a lifecycle separate from the process. |

From these contracts follows only the supported way of waiting in the current Codex. The parameters and names must not be transferred to Kiro. No long demonstration process was started here to "prove" the abilities of the API.

## What is not established in Kiro and the right limit of the conclusion

The names from the incident like `execute_pwsh`, `Control Process`, `Read File`, `List Processes` are signatures of calls, not full documentation. They establish neither a maximal wait, nor the keeping of a child process after an RPC timeout, nor the presence of a separate resume. An independent reference of the real Kiro schema is not presented in the checked local snapshot. One can claim neither "exactly two minutes" nor "will surely endure synchronous 25 minutes".

The executor in its environment must, before the already allowed issuing of the command, read the available launch/wait/status/file tools and assign one `tool_wait_binding`: provider/tool, the source of the schema, the type of the handle, ongoing/terminal markers, timeout semantics, original deadline. This is a choice of a technical channel for a ready recipe; not a choice of another experiment/model/dataset and not a request to Luba to execute the command. If the schema does not cover a long operation, first check another **already available** provider; record the absence of the needed contract exactly, do not install runtime/plugins and do not inflate the permissions on its own.

After ISSUED the known handle is kept. A quiet wait returns to wait until the original deadline. A fast repeated snapshot without waiting switches to the regular wait; a faulty wait/contradicting channels switch to one independent file check and one process/exit check. An unknown fate remains UNKNOWN, not never-started. `results-NN`, a restart for 25 minutes or a shortening of the steps to 120 seconds are not a diagnostics.

## An addressed readback of the new common documents

[Contract 31](experimets/31-tool-discovery-and-wait.md) is first read in full in the 64-line version, then after the addition of refs in full in the 78-line version. The current :9–12 require the actual provider schema/binding; :20 separates the IDs; :21–24 admits a repeated real wait and a timer fallback for a provably stable handle; :31–35 separates three times; :41–50 limits the Codex schema; :58–68 adds 5 real skill refs and explicitly separates the worker supervision from the process schema, without inventing a Kiro API; :72–76 forbids claimed2min, user-run and auto results-NN. No essential remaining contradictions are found in this narrow snapshot. This is a review of documents, not a check of the execution of Kiro/Codex and not a semantic review of all cards.

The recommended links for the common contract31 are Kiro adapter :10–13/27–37, registry :3–4/62–77, Phase Preflight :48–69, Systematic Debugging :82–85/128–140, Task Slice :65–67. They complement the real schema of tools; they do not replace it. The parent owns contract30/31 and the mass card edits; the worker did not change them.

## The actual coverage

- Read in full are the current contract30 (64 lines), the previous N63C evidence (62 lines), contract31 (first 64, then 78 lines), Systematic Debugging (197 lines), four Kiro skill/steering files (42/15/24/20 lines), Kiro skills.json (144 lines, a full JSON parse).
- Read by address are Code Execution :180–250, Task Slice :49–140, Phase Preflight :41–100, Infrastructure Discovery :41–82, Reconnaissance :80–210; these readings are not called full loadings of the skills.
- The installed `C:/Users/usr01/.codex/plugins/cache/context-mode/context-mode/1.0.169/skills/context-mode/SKILL.md` is read in full for the route of the big analysis. One readonly context-mode search is executed; its index/matches are not counted as a semantic review of all found files. Then the exact sources were read by address, without a new experiment. A big initial search caught historical work/results; its truncated output is not used for a claim of full coverage.
- `C:/Users/usr01/.codex/skills/.system/openai-docs/SKILL.md` is read as an available catalogue source, but not used as a Kiro reference. The Web was not used by the limit of this order; the current Codex statements are limited to the provided schema.
- The names/API were searched for in canonical docs/skills, .kiro/skills, .kiro/steering; the exact search tool-router/framework-discovery/context-discovery also looked through the names of the local skills and canonical AGENTS/CLAUDE. A full semantic loading of these huge governance files and of the whole skills corpus is not declared here. Secrets and values of the configuration were not printed.

The only record of the worker in this snapshot is this evidence Markdown. There are no new runtime results, no proven Kiro API schema, no claim of all skills/all-card review or measurement of a saving from context-mode.

## The final selective check of the application

After the message of the parent a fresh readback is executed of section 1 of contract30 (:1–22), of the whole contract31 (:1–78), of the top :1–45 of the card [N63-correction-collision.md](experimets/cards/N63-correction-collision.md:6) and of the whole standalone [SFT-EXP-REUSE-01-executor.md](experimets/prompts/SFT-EXP-REUSE-01-executor.md:6) (:1–33). The truncated parts of the joint output are read separately; the presence of the text is not passed off as a runtime capability.

Both samples :6/:8 require a discovery by the real schema and a repeated normal wait of the same handle; :14/:16 keep the docs-only scope and the priority of the new block. Additionally the current N63C :29 and the embedded prompt :193 are read after a concurrent edit of the parent: the former wide limit read/poll is replaced by "two fast empty → wait"; the regular silent/running waiting continues. There is no surviving ban on waiting more than twice in the checked concrete paragraphs. N63C remains consumed partial; the instruction about waiting does not assign a repetition of its launch.

In this addressed snapshot not found are an invented Kiro API, an equating of yield with exit, a transfer of 60 seconds onto the whole experiment or a permission of auto results-NN. This is **a limited no-findings on the named documents and two samples**, not a check of the parent counters 209/155/12 and not 181 independent semantic reviews. The remainder is as before: the actual Kiro schema of the executor and the runtime workability of its wait are not checked here.
