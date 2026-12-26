# Continuation of the XIIGEN audit — 11 November 2026

Main document: [check of the execution, clarified plan and working cards](02-audit-and-repair-addendum.md).

## What is part of the package

| Material | Purpose |
|---|---|
| [Audit of the continuation](02-audit-and-repair-addendum.md) | Reconciliation of F01–F13 and of the current board B01–B16, current limits and the order of repair |
| [Repair plan](../repair-plan.md) | 14 steps, supplemented with atomic claim, trusted receipts, PairId/import and finalizer |
| [Map of the cards](03-card-acceptance-matrix.md) | 18 changed existing documents: 14 core cards/contracts, the plan, 3 planning setups |
| [Manifest of insertions](document-change-manifest.json) | Base/new blobs, SHA256 and proof that the old bytes are preserved |
| [Product calculations](product-recomputation.json) | P54 oracle/DP, WC01 replay, P49/P52, scalar loss |
| [Evidence review](evidence-review.md) | Sink/finalizer, raw guard TRX, full-suite console and ROW124 |
| [Evidence calculations](evidence-review-portable-recomputed.json) | Recounts with 50 pinned inputs |
| [Late delta B01/F02](05-late-b01-delta.md) | The helper already exists without wiring; the new resource denominator and the absolute caps were checked |
| [Independent review](final-review.md) | Defects found in the plan itself and a check of their removal |
| [Check of the package](04-validation.md) | Links, bytes, scope and publication limits |

Product code/tests and historical raw were not changed. Native tests were not run: the .NET SDK and PowerShell are absent. All new numerical calculations are separately named Python/analytical; no new Train/Predict/Flow/Load were performed.

## How to reproduce the calculations

You need Python with the standard library and core files that match the pin 55cfd9d00bbebdeae04da7c505b84d0b1cb9b747. The scripts are in this directory; the core checkout for the inputs may be separate. Both outputs must be new paths, outside the published raw.

    python <audit-dir>/recompute_product_measurements.py --core <pinned-core-root> --output <new-product-result.json>
    python <audit-dir>/recompute_evidence_followup_portable.py --core <pinned-core-root> --output <new-evidence-result.json>

The first script reads [source-manifest.json](source-manifest.json), the second contains the expected blobs inside. A mismatch of the source SHA, disabled Python assertions or an existing output do not give a silent new PASS. Both re-check that the inputs are unchanged. They do not download missing raw and do not run models/C#/PowerShell.

P54 is checked only as a limited synthetic interval model. WC01 repeats the source-equivalent method of the former replay. ROW124 recounts the text receipts, not the binary transformations. The main full-suite TRX was not obtained; its XML parse is not claimed.

The late check of the moving branch has a separate pin05caa and two new receipts:

    python <audit-dir>/recompute_delta_allocations.py --core <core-with-05caa-inputs> --output <new-delta-result.json>

This third script uses explicit runtime checks and does not depend on Python assert. It recounts the saved planner allocations; it does not perform the whole-product/native check.

## Intermediate saves

- [8322da46](https://github.com/lubochka/llm_mvp_core/commit/8322da463bf3b40bb07f0cb6f4cfc025abbdde11) — the scope and the pinned sources of the continuation.
- [0b2cca56](https://github.com/lubochka/llm_mvp_core/commit/0b2cca56c69d524f6057d82a1cc2828e05e9377e) — reproducible product calculations.
- [405e7e5b](https://github.com/lubochka/xiigen-planning/commit/405e7e5bcfc245c4f68980175e57912dfd108b96) — the real N28/N29/N60-01 strengthenings and the planning checkpoint.

The parallel publications of the previous session d9fc526b/3fb0519e are preserved. The final core publication and the planning closing note are checked by reading from the commit SHA; the absence of the file's own commit ID before the commit is created is not replaced by an invented receipt.
