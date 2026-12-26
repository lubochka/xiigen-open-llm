# P01–P125: the grounds of the documentary promotion, 27 October 2026

The phase is READ_ONLY_RESEARCH and Markdown changes. Worker `/root/transfer_math_audit` read the catalogue of 125 P files, their headers, the chosen A/B subcases and the addressed sources; these are not 125 independent code reviews. Runtime, builds, tests, training and inference were not launched. The original snapshot of these setups is `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; at the completion the worker read already `dc8eb29bd3a8fa0429d0263cb056799b3ae25f25` in the shared working copy. A full audit of the differences of these commits is not claimed. The former transfer audit was pinned to `4ce8bdd0dd3942a20b32c569c2b0f0c37894dd23` and does not replace these snapshots.

## A non-overlapping map of all 125

| Group | P numbers | Number | The real recipient |
|---|---|---:|---|
| A — neural/DPO/serving | 1,2,4,5,6,7,8,9,10,11,12,13,15,24,68,75,76,78,81,86,87,89,98,99,100,101,102,105,114,119,121 | 31 | LlmModel/DpoTrainer/Trainer, a trained tokenizer, or a consumer of the saved trained state |
| B — evidence/evaluation | 3,14,57,66,71,77,79,80,82,85,91,93,109,112 | 14 | The same real learner and its data, admission, scorer or learned-output consumer |
| C — Unit/retrieval | 16,17,18,19,20,21,22,23,25,29,30,31,32,69,74,90,107,108,110,113,115,122 | 22 | The trainable memory/index and the ordinary Execute/Flow |
| D — routing | 33,34,35,36,37,38,39,40,41,42,72,73 | 12 | The trained router and the actual route consumer |
| E — algorithms | 26,27,44,45,46,47,48,49,50,83,84,116,120 | 13 | A concrete native statistical learner |
| F — translation | 28,43,51,52,53,54,55,56,58,59,60,61,62,63,64,65,67,104,106,117,125 | 21 | TranslationMachine and the trainable Units, not an arbitrary LoRA |
| G — orchestration | 88,92,94,95,96,97,111 | 7 | A real capability/Flow bridge with a separate contract |
| H — product consumers | 70,103,118,123,124 | 5 | A named final consumer; the absence of a learner is not hidden by a fake SFT |

The sum and the uniqueness of this map were checked arithmetically: 125 different P numbers, no gaps in 1–125. This is an inventory, not performed experiments. Initially the worker owned 45 cards A+B. Then the parent passed P88, P95, P97, P123, P124 and DPO-TERMINAL-TARGET-QUALIFIED-02 too: in total 50 P passports and one separate qualification passport; the parent owns the other 75 P, the common contract and the index.

## The existing primary evidence

- [P11 component report](../results/2026-10-18/P11-embedding-bias-01/report.md): native autograd and controlled finite differences, without training a model. [P11](../cards/P11-autograd-reachability.md) additionally refers to the saved `embedding-sft8-01`; the component result must not be passed off as heldout quality.
- [P86a report](../results/2026-10-18/P86a-mask-01/report.md): native score/backward at fractional masks, zero training; the final Release result must be distinguished from the preliminary Debug error. Git `a392b6be8f8` then fixed embedding/bias/weighted DPO. The present code is not automatically the historical A.
- [P125 report](../results/2026-10-18/P125-enru-memory-01/report.md): real training of the translation memory and the ordinary Flow, 16 lessons in total for B/C, 144 Flow calls; B 0/24→19/24 strict. This is a saved result, and not one more setup to execute.
- [P25 report](../results/2026-10-18/P25-enru-cold-01/report.md): 0 new Train, one load of the P125 B state, 24 ordinary Flow; parity 24/24 and strict 19/24. The original state SHA256 `125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c`.
- [h64 learned donor](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/bundle.json): COMPLETE, 400 updates, only T1 acquired. T2 does not become a proven skill. The bundle pins the weights, optimizer, RNG, tokenizer and material; the new PRIMARY does not reuse the old mutation permission.

A search for P-prefixed artifacts in limited roots and the Git history does not prove the absence of an alias run. For each new PRIMARY the status will be `DESIGNED / SHALL_IMPLEMENT`; this is a claim about the new assigned ID/host, not "the whole P family was never launched". The existing results are kept and counted before a future launch.

## Dependencies that must not be hidden in a template

1. `DpoProjectLoraRecipient` limits the actual trainable recipient. For P01 rank/alpha may be assigned concretely; a trainable lm_head requires a separate bridge/allowlist and is not assumed to work because of the presence of Linear.
2. `02.DatasetPipeline/DatasetBuilder.cs::BuildAsync` writes a token stream+EOF; the stride is in `DataLoader.NextBatch` (`_pos++`). P68 must change this caller, keeping the target alignment, and not an invented parameter of Builder.
3. S0 weights-only do not equal continuation. For DPO/SFT: params, optimizer moments/step, RNG, reference identity; for the cache lifetime/rollback; for the memory state/schema and the ordinary consumer. The topology rank4/rank8 requires an explicitly new zero-adapter start, not a repacking of the trained rank8.
4. P71/P77/P79/P80/P82/P91 have concrete E-family learners. The new readout/paired seam is described as an experimental adapter, not as an already existing production API. An inter-alphabet PPL and a change of the denominator are not called a growth of model quality.
5. P75/P76/P99/P100/P121 belong to the use of the trained state. A real trained consumer is needed; a synthetic boundary is an additional control, and not a replacement of its answers. The same formal SFT must not be added to all mechanisms.
6. The former map does not establish a ready neural learner for P92/P123/P124: the scaffold critic/QA evidence and the literal failure discriminator are not a trainable system by themselves. P123/P124 were later passed to the worker and got explicit new native-KNN prototypes. P92 stayed with the parent; its bridge must also be explicitly assigned, and not declared found.

The new passports follow [the common contract](../34-P-experiment-execution-contract.md). They supersede only the chosen PRIMARY recipe; the old sources, the other subcases and the results stay visible. In the current phase only documents are created; no assigned H/entry/fixtures are implemented.

## The recorded result of the documentary work

Worker `/root/transfer_math_audit` wrote a PRIMARY at the beginning of the following 50 live cards: P01, P02, P03, P04, P05, P06, P07, P08, P09, P10, P11, P12, P13, P14, P15, P24, P57, P66, P68, P71, P75, P76, P77, P78, P79, P80, P81, P82, P85, P86, P87, P89, P91, P93, P98, P99, P100, P101, P102, P105, P109, P112, P114, P119, P121, P88, P95, P97, P123, P124. Each has assigned concrete native writer/reader, TRAIN/EXAM/gold, state, A/B, control, finite costs, H/R/entry and the command of the future execution. On a static readback the first 27 lines of each card were read: all 50 have exactly the expected top BEGIN/END, the needed eight fields and the corresponding exact command. This is authorship and a self-readback, not 50 independent reviews and not 50 launches. The historical bodies are kept; in P123.1 the wrong link to the absent `occlusionDetected` was fixed by address to the real `QaResults[0].Verdict.Passed` at an unchanged Score .9.

P01 was fixed after the parent's remark: zero-output adapters of different ranks get 400 native SFT updates each; only at an acquired T1 of both arms 4 DPO each are allowed. A maximum of 808 updates, 16 DPO pair presentations, 16 800 SFT next-token targets. An unlearned start is INVALID_START; the size of the adapters does not become a bypass success. P76 keeps the original H64 state and gets one common preparation of 400 SFT for the new RU labels; optimizer step 400→800. Before the decoder A/B at least one full newly rightly reproduced RU TRAIN answer is needed; synthetic UTF8 controls do not replace this condition.

P88, P95, P97 assign new narrow KNN/typed-Flow bridges with a real native Train and a change of the saved corpus. P123 is a new geometry-conditioned KNN with a translation of both rectangles and a swapped-label control, and not vision by pixels. P124 is a new named-case KNN prototype over literal contract fields; the old P3 BaseService discriminator is not renamed as training. The scope of each new setup is separated from the historical hypothesis.

In [DPO-TERMINAL-TARGET-QUALIFIED-02](../cards/DPO-TERMINAL-TARGET-QUALIFIED-02.md) the full TTQ02 is written: the existing `N63C-PROBE/results-03/authority-acquired.bin`, SHA256 `59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f`, and the original W0. The actual configuration V629/H512, not V256; 12 frozen Forward are assigned = 2 states × 3 rows × 2 framing views; there are no new Train/SFT/DPO/Generate. The exact-DPO framing is primary, the joint-LF acquisition view diagnostic. This is a future qualification of this donor, not a proof of its fitness now and not an alias of the failed SC02. The identities binary/config/tokenizer/fixture were read from the disk; a new host was not created.

A separate addressed review of **the parent's** P42/P64/P92/P94/P111/P118 and the common 34/35 is kept in [the review package](2026-10-27-p-primary-targeted-review.md). It does not count as an independent check of the own 50 passports. After the fixes a substantive readback of the affected top blocks was performed; the execution of commands, the build, numerical qualification and reproducibility of future hosts were not checked.
