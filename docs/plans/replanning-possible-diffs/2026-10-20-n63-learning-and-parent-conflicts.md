# N63: training, restoration and the parent of the next launch

**A historical snapshot before Luba's clarification about the uncompleted No. 08.** Its queue 42/NEXT10 N63C and the gap-only P02.PARENT/PC01/H32 no longer apply. The error of the decision and the replacement are described in [the current correction](2026-10-20-parent-repair-and-corrected-08.md): PARENT-ADOPTION-01 → N63-INGRESS-LENGTH-LEARNED-01 → N63C; the training goal No. 08 OPEN. Below the former evidence/receipt and the history of the conclusion are kept, not a current work order. The receipt of this snapshot did not check the later changes.

20 October 2026. Phase: READ_ONLY_RESEARCH + correction of documents only in C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs. There were no experiments, inference, tests, builds, publication of a checkpoint and Git writes in this work.

## The queue of the former snapshot — replaced

[The index](experimets/cards/00-execution-index.md) and [the machine registry](2026-10-20-card-reconciliation/0ea-execution-contract.json) take into account the saved No. 09. In total 42 unique IDs: 7 former completed, 2 consumed, 33 not used yet. No. 08 and No. 09 are not started again; the next unused one is No. 10 N63-CORRECTION-COLLISION. The number does not confirm the readiness of a separate axis of measurement.

The passports of [No. 08](experimets/cards/N63-ingress-length.md) and [No. 09](experimets/cards/N63-replay-capacity.md) state the exact original data, the saved results, the count of the updates and the limits. The old commands of No. 09 are withdrawn, its future output is removed from the registry. Separate probes are not added to the queue and not disguised as a free readout. The executor uses the default model of its session; the architecture of the Student is fixed separately.

## Resolved contradictions

| Statement from the material that was sent | Primary data and correction |
|---|---|
| Two steps are a limit set by the user | This is the former author's recipe. A minimal set of data and a minimal number of updates are different requirements. The number 1000 is the first chosen successful point of a separate probe, not an established minimum |
| 0→0 means a broken algorithm or a successful training thanks to a smaller NLL | The training verdict in the absence of right response tokens is LEARNING_VERDICT_INVALID_ZERO_TO_ZERO; NLL/rank and the mechanical results remain separate observations |
| No. 09 is still to be started | N63R/results/n63-ar-cap.json and execution.claim already exist. The original 9updates/32readouts are kept; a repetition is forbidden |
| The probe of No. 09 costs as much as the original experiment | N63R-PROBE separately executed 4600updates and 40scoring forwards; this is another schedule with a third arm |
| B requires 50% more time and memory | By the raw B/A:updates+50%, input tokens +86.79%, allocated+106.77%, wall+131.86%; one order A→B→C, a causal resource effect is not established |
| All Step1/parent=null are untrained; a native acceptance is absent | The first ordinary trained root can also have Step1/parent=null. Publish, LoadLatestCompatible, PrepareStart and recovery exist in the sources; the special role InitialBaselineNoUpdate is defined separately |
| Any saved SFT binary can be made a native parent | The present native manifest requires a real DPO applied identity and a source continuation bundle. The H16/H32 SFT probes have no such proof; fictitious preference rows must not be substituted |
| A cold restore without Train does not belong to training | [P25](experimets/cards/P25-cold-restore.md) is corrected: the reading of a previously trained state by the regular consumer belongs to training, 0 new updates are admissible |

The conclusions that were sent are checked against the raw files, the runner source and the native API. The old external report/candidate outside the allowed folder were not rewritten. Their erroneous conclusions are replaced in the acting cards and in one record of [required-changes](required-changes.md#n63-ar-cap).

## What is really learned and saved

H16 RESTORE-MINIMAL-SET: TRAIN3/40 right response tokens after 1000updates; after the fresh-object reload the same full raw panel; after another 200updates — 4/40. Full exact answers 0/2, EXAM correct0. The parent and the researcher separately compared the full equality of the saved panels; a narrower bool from the runner is not passed off as this check. Import=true/step1000 and the state hash do not prove a bitwise identity of all m/v.

H32 N63R-PROBE: the common WA has 45/92 right response tokens on A01/A07, 0/2 full exact answers. For A07/49 the value 22 became A2/B15/C4; EO02/49:15→1/15/3. At the same time A01/43:23→2/1/2; the new N01/N02 are worse in B. All 40readouts have whole-response exact=false. This is a limited retention of a partial behaviour, not a general restoration of the algorithms.

The W0 files of the original No. 09 and of the probe coincide in bytes. These are saved files that were read, not a new launch. C equalizes the number of updates with B, but changes the curriculum and the token volume; a common causal conclusion does not follow from this comparison. TrainedTokens in Program.cs counts sequence.Count; the shifted targets Count−1 are recorded separately.

## The former nearest card — now No. 12

[N63-CORRECTION-COLLISION](experimets/cards/N63-correction-collision.md) keeps the exact T1/Q1/Q2,canonical B0 and 4updates/36readouts. Written directly are simulation-owner/capability, native publication callbacks, optimizer/RNG sidecars and a single N63C/results; the retired N62 does not serve as an executable instruction. The intermediate S1 allows to separate the influence of DPO and of the next SFT. The comparison of the margin, of separate tokens and of the whole answer has different verdicts. A separate pretrained checkpoint and additional training are not assigned. The researcher checked the native API and the absence of a host; the future CLI is not passed off as built.

## The former uncompleted design of the SFT parent — replaced by a repair card

[Primary evidence](2026-10-20-parent-adoption-primary-evidence.md) contains the exact native paths/lines and the limits of the check. [Contract 29](experimets/29-learned-start-and-parent-continuation.md) and [P02.PARENT](2026-10-20-card-reconciliation/parent-continuation-contract.json) assign H32 WA, the exact weights/optimizer and a future isolated PC01/results. The executor does not need to choose a model, a checkpoint or a folder.

The status NEEDS_TRUTHFUL_SFT_PARENT_CONTRACT belongs to the new native SFT-parent design. Before an executable command the author needs to close an honest SFT publication schema, a full continuation source bundle, private owner/entry and a limited comparison. The entry is absent; a working command is not invented. This is not a proof of a breakage of the native DPO and not a ban on Unit/kNN/BPE or P25. The native START was not called in the research: its preparation may change the custody.

For 15 future neural comparisons the status DESIGNED_UNQUALIFIED_LEARNING_SIGNAL separates the exact design from a proven result. The acquisition and the resource measurements from the assigned start do not require a previously trained checkpoint. The Retention/restore conclusion requires a positive before; otherwise RETENTION_NOT_ESTABLISHED, at 0→0 the training verdict is invalid. This is a limit of the conclusion, and not a new ban on a launch. The concrete source/host/entry are kept; an additional Train, a search for an alternative and training until a PASS are not assigned.

## Coverage and origin of the check

The Git snapshot: core81141d57b847bc050881c2fabba8302ac18c0f8a; planning0ea8f0b0094e234ffe7734adfa95e2a9e53203f5. N63R/N63R-PROBE are found among the external runtime artifacts; their presence was not derived from HEAD alone. The late EXISTS_OR_UNKNOWN in cycle.log does not prove the uniqueness of all former attempts.

[The current receipt](2026-10-20-card-reconciliation/n63-learning-parent-readback.json):64text/source/log files, including the last attachment; 13 structured files are fully parsed. Additionally the bytes of 6 binary files are read only for the SHA256/size, without a deserialization of the model. This is a file coverage, not 64 semantic reviews of all transitive dependencies. The former packets remain taken into account in [the registry of the comparison](2026-10-20-card-reconciliation/README.md); their historical receipts are not declared newly obtained results.

The researcher /root/rp01_primary_evidence returned [the packet of primary sources](2026-10-20-parent-adoption-primary-evidence.md):39textsource in its list, 22 matches with the pinned Git; the overlap with the parent reading is not summed. In a separate limited review it read in full protocol 24, contract 29 and the passport N63R, P25 by address; it compared Program.cs318 lines, NativeLearner239 lines, csproj and the full JSON N63R-PROBE. Its three remarks — consumed NEXT/observer, the denominators and the scope of learned-start — are applied in the documents. After the application the researcher returned [the final addressed readback of five documents](2026-10-20-parent-adoption-primary-evidence.md:180): N63C by address, protocol 24/contract 29/N63R in full, P25 by address; no essential remainders are found in this snapshot. Additionally the source grammar N63C-A/B is confirmed. This is not an approval of the whole corpus and not a runtime acceptance.

The static check covered 324Markdown, 163 cards, 133 embedded P-prompts and 8 separate prompts; 663JSON are parsed. Missing local links and violations of the checked default-model/STOP/NEXT rules are not found. The volume and the results are recorded in the receipt. It does not confirm the compilation of the future hosts, the ABI or the result of training. The product, real hosts, datasets, weights, raw files, AGENTS and skills were not changed by this work.

