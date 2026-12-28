# P2101: the preservation of a trained memory at a wrong Add

Phase: AUTHORIZED_SEQUENTIAL_EXPERIMENT_EXECUTION. One assigned P21-PRIMARY-01 (Q022), the executor /root/sequential_experiment_executor, gpt-6-astra xhigh. The parent /root checks source/raw; there are no nested agents.

One native Train on eight U-OR lessons, BPE320/64d/k1/floor0/HNSW8/64/32. Cold12 is NO_TRAINED_UNIT, then 12 S0 requests. The saved native index/tokenizer and the immutable output mapping are independently restored in A/B. In every arm there is an Add of a copy of the actual u1 vector, truncated 64→63, ID bad; immediately after it 12 ordinary ExecuteAsync of the same memory. No restoration after the fault. A is native Add; B is a shape/finite preflight before the mutations. NaN, alias, a longer vector and a general rollback are not tested.

The budget: 1 fit,8lessons,1BPE,8valid training Adds,2invalid Add attempts,2restores,36Execute/Search attempts,44Vectorize+12cold observations. The accepted bad is not a lesson. The expected runtime is 2–10s; build≤600s/run≤900s. Run-Experiment.ps1 creates an exclusive claim before the build; the original handle is awaited by the regular write_stdin≤60000ms until exit. No repeated runtime for the sake of writing the report.

The native KnnLogicalUnit/HnswIndex did not change between pinned6e58d068 and HEADc3ff4bab: the same-turn git diff is empty. The originals and the actual diffs are saved in source/. The static native Random is not replaced by seed42. The saved S0 graph is the same before the intervention; the RNG is not restored, bad A consumes RandomLevel, B refuses earlier.

Before this experiment the following were completely read anew:
- cwd AGENTS; canonical AGENTS/CLAUDE; C:/Users/usr01/.codex/RTK.md; context-mode SKILL.
- docs/skills: architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, code-execution, output-readability-gate, human-readable-architecture-audit, human-communication-GLOSSARY, conversation-intent-and-self-reflection, experiment-design.
- the final applicable dependencies: skill-injection, task-slice-golden-rule, implementation-integrity, trainable-architecture-decision, verification-before-completion, three-level-verification, integration-testing, dna-compliance-guard, dpo-triple-format, planning-dpo-authoring, phase-completion-packager, goal-delivery-completeness, claim-verification, audit-protocol, prompt-patch-authoring; DPO-KNOWLEDGE-MAP-v1.
- DECISIONS-LOCKED; RUSSIAN-STATUS-AND-EXECUTION-LOG-TEMPLATE.
- the contracts 30/31/32/34/36/03/00-execution-policy and P-SERIES-CONTINUE; the full card P21 (65548chars).
- native KnnLogicalUnit/HnswIndex and source N30-A failed Add; the chosen template filesP18/P20.
In a targeted way, not in full: U-OR35 lines 50–67; 37 criteria 1–30+P21row; live Q022/Q023 and pointer. The truncated parts of plan-review/policy and the lost goal-reading were read to the end. The historical programmes of a multi-cycle review are not activated.

The code of the product, the card and other experiments are not changed. Generic suites/checksums are not performed. The Russian report is results/attempt-0001/report.md. After terminal, only the executor's own record in the queue/NEXT/registry and the explicitly assigned git add --all/commit/push are allowed.

