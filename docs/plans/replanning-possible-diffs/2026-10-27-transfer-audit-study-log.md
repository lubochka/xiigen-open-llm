# Research log of the transfers: P02, P08, P09

27 October 2026. The current request is an audit of the execution of the transfers and an edit of the plans/cards. Phase READ_ONLY_RESEARCH + Markdown. New C#, runner, dataset, state, builds, tests and model calls were not created and not started; git commit/push were not performed.

## The sources that were read and the conclusions

* HEAD dd5d786879ea0e92d471eb84eb4fa0b252458127; P02 reporting commits8370a1f70a9/be1c9e56da1, P08 f4dcf691cf2, P09 239d7557f46. This is a concrete slice, not a promise of the actuality of a future HEAD.
* P0201 Program, the acting PreferenceSeparationReport, DpoMetrics, tests and the saved test log: alias/builder are really added, but the external writer confuses the unit pair/step and writes an unknown SFT time 0. The saved 103 tests are another's run performed earlier. The mathematical counterexample [+1,-3] separates the pair rate and the positive-step-mean rate without new model calls.
* P0801 source/raw and native Sampler/TextGenerator: the useful T1 probability effect is kept, the consumer A/B through the generators is not performed yet; the cost is not measured. The boundary r=0 violates the support statically. The independent worker Astra ultra `/root/p08_transfer_audit` wrote [the source audit](fixes-based-on-experiments/reviews/2026-10-27-p08-generation-transfer-source-audit.md), checked source/state hashes, then reviewed plan 85. This is one addressed worker, not a full repetition of all audits.
* P0901 Program/report/metrics/arms-logits and CacheAwareForwardTests/LlmModel: a repeated comparison of the saved 21 504 numbers gave 0 differences, without inference. Existing empty/full and chunked tests already exist; a strengthening by a learned fixture is needed. The allocations window includes the wrapper and does not set a constant of one Forward.

## The document result and the limits

[Audit 84](fixes-based-on-experiments/84-reporting-sampling-cache-transfer-audit-2026-10-27.md), [repair 85](fixes-based-on-experiments/85-reporting-sampling-cache-repair-plan-2026-10-27.md), [applicability 86](fixes-based-on-experiments/86-reporting-sampling-cache-card-coverage-2026-10-27.md). In all 56 owner files of 62 IDs the requirements of the applicable category are added; this is a coverage of the requirements of the documentation, not 62 runtime checks. The common contract, the navigation, P02 and six H64-RD cards are corrected. The historical attempts are kept.

The available context-mode MCP were absent; the reading/processing were performed by the Node filesystem and read-only git/rg, the writes by the native apply_patch. Partial readings of governance/skills are not called a full loading. The parts relevant to the task of architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, prompt-patch-authoring, output-readability-gate, human-readable-architecture-audit and the communication glossary were read; the application is limited to research and documents.

The independent document review `/root/p08_transfer_audit` confirmed the P08 sections 85 and the correspondence of all 56 owner blocks to the map of 62 IDs. The last clarification P75/P100 (direct prefill without Sample) was entered by the parent and read back together with table 36. 467 local links of the chosen new surfaces were checked without absent targets; git diff --check of the chosen tracked docs exit 0. This is a static check of the documentation, not product tests.

The operational works 85 and the former 80/82/83 are open. They are not performed without a separate order. The next research trigger is new source changes/receipts of the executor; absent test results or unmeasured resource controls are not declared PASS.
