# Small plan of the previous slice `98c4239e4a0c`

**For the current execution use [plan 14](14-next-small-transfers.md).** The narrow Wiki routed entry is already implemented, the shared restore has a separate draft proof; the new C2/C3/S1 and the exact small observations are in plan 14. Below, the former task setup and its source pin are kept.

**Product slice:** core `98c4239e4a0c6f333ad326bfbab478326d0c7202`; planning `54881728696ffb087ac1f0d9b910229124190906`. Window: 5 October to 16 November 2026. Accepted transfers are kept. This plan clarifies [the former one](04-minimal-repair-plan.md) and does not assign its whole historical list again.

## Already done: remove from the nearest task

In Q11 the three real recipients are connected, the server metadata are protected (`f9444f5ccc15`), the recipient's own metrics/evidence are kept (`98c4239e4a0c`). The saved 9/9 and 8/8 relate to these boundaries. There is no need to repeat the wrapper, add a new envelope or retrain the selector for these corrections. [The checked result](07-current-head-followup.md).

The Q01 CAS/candidate store and its 29/29, the direct Q22, the P56 signature matcher, the narrow Q60 guard, the two static Wiki targets and the early gradient fixes are also kept. Old results do not turn into fresh acceptance of new cases.

<a id="next-step"></a>
## The nearest step: Q60 source-marker reader

The ordinary `TranslationStructuredBatchBuilder.BuildGeneralBatch` sends `translated quality marker` to `_requiredTermsBySourceMarker`. There a substring comparison remains. In `QualityVerifierUnit.Verify`, replace only the predicate inside the existing `Any` with the ready `ContainsRequiredTermAsWholeWords`.

Keep the **alternatives** calmly / serenely. Requiring both at once is a change of the meaning of the lesson. Reuse the existing Q60 fit of three pairs and the two former reads; add one candidate `She uncalmly closed the window.`: it does not contain an acceptable whole word and must be rejected. This is a proposed acceptance, not a result obtained here. A new fit beyond the existing fixture, a repeat of P56 and a check of all morphological forms are not needed.

Stop after the transfer of the predicate, a targeted native run in an available .NET environment and an ordinary read of the existing small state. In this audit .NET is absent; product code was not changed.

## The next small stages

The order below is a practical queue of addressed repairs, not a requirement to finish all checks before any further transfer. A direct assignment of the owner by the user has priority.

| Stage / existing owner | Change | Sufficient additional check | Stopping point |
|---|---|---|---|
| V1 + V2 / card 11 | In the concept rule keep the roles of the named fields and take `src` into account together with `ctx` | One real FAIL lesson through the existing `TrainOnExample`; a check of the named pair from the resulting state, two reads with and without context on other canonical keys without interception by signature/marker. A ready rule is enough only for the reader of V1 | The writer and the reader keep one contract; one lesson and two reads, no separate research of generalization |
| C1 / Q01, R128-01 | Evict the cache entry before each actual mutation in the Tatoeba runner, return it after a successful Save | One small batch, one refused write, a repeated entry and a successful save; the former answer and the consistency of the new row with the cursor | The old durable checkpoint is not represented by a changed object in the cache; CAS/29/29 are not repeated as a new project |
| Q11 / current Wiki-training | Route the real admission decision into the existing training composition | On the current non-admitted state, one deferred request and 0 trainer calls | The refusal came from the real composition; a positive gate is not invented |
| Q11 / common composition and restore | Use one selector and the same three recipients, then restore them in the standard way | One familiar request of each topic before/after restore; a ready state, otherwise one minimal fit of the three former lessons | The answers and their own evidence/metrics arrived through the common composition; three independent single-topic fixtures are not counted |
| Q11 / ordinary product entry | Connect this composition to the real HTTP/assistant entry according to the current card 20 | One familiar request through the real entry from a ready state; this is not a new fit | The consumer that the product uses is checked |
| Q12 / card 74 | Bring the output address and the state of the original owner to its own writer | One familiar answer, one correction, the corrected answer and one preserved neighbour | The transformer-backed owner is not replaced by a new generic KNN; the common ledger is already accepted |
| Q20 | Join the current revision of the target with the features and the issued body | One correction A→B1, one compatible B2 and addressed reads | Compatible lessons relate to the corrected target; without a campaign of repeats |
| 115 / P120 | Connect the ready negation policy to the ordinary tokenizer of its own project | The existing small corpus, two negations and one preserved transition | The ordinary consumer is checked; no new PPL A/B is needed |
| 121 / P123 | Feed a real scene through the common encoder into the existing trainable memory of the critic | A ready state; if there is none, four published lessons of one fit and two familiar opposite scenes | The trained critic is read; the diagnostic geometry alone does not close the transfer |
| Q04 / card 14, after its dependency is done | Learned Labels 15→17 and the named snapshot migration | The minimal two new targets and a preserved old target according to the existing card | The static predicate 11→13 is not executed again; the former held gate is not cancelled by a document |

V1/V2 relate to the concept lessons/checkpoints in use, C1 to the enabled cache of the public API. These areas must be named when the task is issued; they must not be described as a failure of every default batch. [Reasons and exact sources](08-state-and-context-transfer-findings.md). The old Q12/Q20/P120/P123 stay addressed remainders of [the previous plan](04-minimal-repair-plan.md), not three new defects of this pass.

## How to strengthen the other cards without a growth of tests

For the affected boundary, write a short connected chain: which ordinary builder creates the lesson, which state changes, which reader uses it and what the user gets. A test name, a trainer call or a successful Save without this chain do not prove the transfer.

1. **Address and condition:** named roles are not derived from the enum order; context, direction and owner are read where they were written. Apply only to cards that pass such fields.
2. **Model and continuation:** if there is a cache of a mutable machine and a durable cursor, they describe one saved state. A refused Save must not be masked by a cache hit. Do not extend this scenario to mechanisms without such a cache.
3. **Proof of the needed branch:** one tiny lesson really changes the memory that is checked; an alternative signature/marker reader does not create a false PASS. Correct the existing input, do not add a full parallel suite.
4. **Accepted scope:** name the executed commit and the remaining concrete boundary. The old HOLD and the old "next step" become history after an accepted repair.

In each small stage, first use a ready state and the existing helpers; if a training mutation is needed, one minimal batch. A further extension of the check is justified by a found discrepancy, not by a coverage percentage. There is no requirement here of bit-for-bit reproducibility of the ML model.

## Check of experiments and execution in this pass

The full previous historical inventory of 1 251 commits was reused; seven new distinct commits give **1 258** on the product slice. This is coverage of history, not an independent audit of every patch and not 124 successfully transferred capabilities. The new documents of this pass are not added to the count of the product slice.

The saved Q11 TRX 9/9 and 8/8, the Q60 TRX 2/2 and P56 report/metrics were read again. P56 checked the signature reader; marker/concept branches are not proven by this result. The main measure of P56 was 3/4→4/4, edge 2/4→4/4, false admission 1→0; this is a small distinguishing experiment, not the overall accuracy of the translator. The early numerical fixes keep the restored gradient path while the answer result stays at 0/24. The concept-roundtrip case is additionally limited by the actual PASS lesson without a concept rule, as analysed in finding V1.

New native runs, builds, training and product changes in this session: **0**. The sources, the primary saved results, the contracts and the publication of the documents were checked. This is a finished addressed audit and plan, not a claim of product readiness or of executed proposed repairs.
