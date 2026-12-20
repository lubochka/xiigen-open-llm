# The cards after the packets eaed and d7

**The historical slice of 40 ID.** The current [slice 0ea](2026-10-20-0ea-applied.md) adds ATTN/JSON and updates the queue of 42; below the state before it is kept.

20 October 2026. The edits are applied only in C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs. This is research and documentation: hosts, sources of the experimental projects, fixture, salt, weights and runtime state were not created. Builds, tests, Train and inference were not started.

**The next one not completed is [No. 08 N63-INGRESS-LENGTH](experimets/cards/N63-ingress-length.md).** [The index](experimets/cards/00-execution-index.md) contains 40 unique IDs: 7 saved and 33 future. [The single contract](experimets/26-output-and-entry-contract.md) and [its machine version](2026-10-20-card-reconciliation/d7-execution-contract.json) assign one R, the full path of the card, entry and NEXT to every future ID. The model of the executor is the current default model of the session without an override; the Student is set separately.

## First the training

Four new factors are transferred into the acting cards with their data and budgets kept:

| ID / queue | Section of the real training | The only placement under core/experiments-v2/RP01-MICRO |
|---|---|---|
| [GRAD-ACCUM-COPY-01, No. 35](experimets/cards/GRAD-ACCUM-COPY-01.md) | The first AccumulateGrad: to remove the external copy, keeping the TensorStorage copy | AGC1/src, AGC1/host, AGC1/results; host/Run.ps1 |
| [FROZEN-BROADCAST-MAP-01, No. 36](experimets/cards/FROZEN-BROADCAST-MAP-01.md) | Not to create a backward index map with both RequiresGrad=false in the DPO forward | FBM1/src, FBM1/host, FBM1/results; host/Run.ps1 |
| [VT-APOSTROPHE-01, No. 37](experimets/cards/VT-APOSTROPHE-01.md) | Builder→native Train→required-term memory→Verify: to keep brother's | QVA01/src, QVA01 host, QVA01/results/a01; launch.ps1 |
| [RMS-ROW-REDUCE-01, No. 38](experimets/cards/RMS-ROW-REDUCE-01.md) | SumAlongAxis of the last axis inside SFT/LoRA, the former float order | RD01/a001; results inside it; Python314 run.py |

GRAD and FROZEN have separate A/B pairs: one native DPO update per arm and four full-response diagnostic forwards per ID. This is not the saved LF first-token panel. [Their independent contract](experimets/27-tensor-learning-execution-contract.md) contains a fixed closure of 114 source files, four local libraries, the ABI boundary, loader/pins, the exact request fields and one study owner. The live N62 runtime is withdrawn and does not serve as an instruction for the preparation.

VT keeps two TRAIN pairs, 4 Unit updates and 32 Verify. Q7/Q8 with a paraphrase/U+2019 remain admissible: a possible reduction of false accept is shown together with a growth of false reject. The forecast 6/8→6/8 is not recorded as a measurement; the full Translation Flow is not declared. RMS keeps 8 SFT updates and 16 readouts; the source and the kernel differ from RMS-COORD/FROZEN. Measured gains of the new four factors are absent so far.

In [P78](experimets/cards/P78-loss-plateau.md), [P89](experimets/cards/P89-density-stop.md), [P119](experimets/cards/P119-learning-dynamics.md) an independent gap E-METRIC-PHASE is added: the caller gives back the monitor loss computed before the optimizer. Window 1→5 and weighted→normalized are other factors. For a phase-only experiment the model/data/host are not yet assigned by the author; status NEEDS_INPUT_FOR_RECIPE, without an invented launch.

## Conflicts and the current limits

All new C:/xg and C:/xexp output assignments are replaced by internal ones. The old claim/partial on the former path is kept and does not allow a repetition after the transfer. Before the build an early host claim; before learner/readout/Train an arm claim; R reserves exactly one regular owner. A Timeout/unknown outcome does not lead to a002 or a rerun. STOP/NEXT are immediate, even when the report is not finished.

FROZEN→VT→RMS→IDENTITY39→KN40 are agreed in the cards, prompts and registries. SKNN remains an alias of AST. The old source snapshots36/38 and NEXT LF are marked as historical. The seven saved experiments do not get a new panel and are not repeated. The EOPT/LF raw metadata/custody gaps are kept in the former errata; the R1/R2 useful gains and regressions remain candidates.

In [P54](experimets/cards/P54-phrase-composition.md) the distinction between a guard before all routes and SourceSpanFrames only before the phrase return is specified. Seven P54 recipes remain NEEDS_INPUT with concrete absent snapshots/contracts. Successful historical Unit/kNN results and nonzero RP01 margins are not declared a proof of a correct generation of their own or of the only cause of the failures.

## What was read and what was checked

Intakes: eaed 61 files plus a pointer; d7 another 58 files plus the common README. Both publication summaries are taken into account, and ebaf repeats the old 53cb snapshot with an outdated NEXT. The full file/JSON reading is separated from the addressed semantic and primary analysis. All 14 attachments of the correspondence are part of the cumulative registry. Historical reviews of others, hundreds of ledger rows and the Source manifest are not counted as our independent reviews or launches.

[The evidence of the helper /root/rp01_primary_evidence](2026-10-20-eaed-evidence.md) records the coverage, the primary symbols, the source pins and the limits of the conclusion. The static readback of the queue, the links, defaults/STOP, the output contracts and the new source closure is kept in card-reconciliation. This is not a compilation and not a confirmation of the runtime ABI. There are no new numerical experimental results in this session.
