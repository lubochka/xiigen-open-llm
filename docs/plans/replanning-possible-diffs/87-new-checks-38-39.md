# An addition to the catalogue: P81–P91, the intake 38/39 and a specification of E13

16 October 2026. **DESIGN_ONLY / NOT_RUN.** All rules of [81](81-validation-program.md), [82](82-result-reporting-and-examples.md), [83](83-check-catalog-and-prompts.md) and the domain protocols [85](85-domain-protocols.md) act here. The numbers set a starting discriminating pilot, not a guarantee, quota or timeout. The prompts are executed only after a direct authorization of the corresponding experiment. The applicable sections of the helper texts are read for the design (`plan-source-read`); new primary-source confirmations, proxy, native runs and training are not claimed.

The new questions are taken from the planning intake `1f42ba7c89→30f2078122`, the file-by-file register [86](86-helper-30f20781-intake.md) and the mapping [84](84-check-source-coverage.md). The exact path of 86 is reconciled at the acceptance of the packet. The E13 fair training P91 additionally closes a separate old item of report 11, which cannot be replaced by the new expression-body check.

## P81 — Whether the preference depends on the source or only on the text of the answer

- **Hypothesis/source:** an identical answer prior may hide under a growth of the DPO margin; [N38 counterfactual, the metrics section][n81].
- **Domain/recipient/category:** D01/CD, separately D04/TR at a fitting checkpoint; the actual native scoring B0/C50; **C**, without an optimizer. New forward calls are not a R/read-only assessment of an already saved text.
- **A/B/input:** compare B0 and C50 on the same 6–12 pairs of sources q0/q1 with one changed law and opposite right y0/y1. Inside each checkpoint only the replacement of q is checked. The control is a framing-only admissible prompt; negative — a meaning-preserving variable rename; edge — a different length of y.
- **Pilot/metric:** 6 counterfactuals ×2 checkpoints ×2 prompts ×2 response scores. `d(M,q)=logP(y0|q)−logP(y1|q)`; `C(M)=d(M,q0)−d(M,q1)`; `G=C(C50)−C(B0)` in log-probability units. The main subject measure is the number of pairs with **d(q0)>0 and d(q1)<0** /6 ↑. Sum is fixed, mean is only a length diagnostics. The price is native forward calls, ms/pair.
- **Refutation/limit:** C>0 without two right signs is a weak signal; a shift of the checkpoint does not isolate each training factor. If the native score is not available, there is no result of this check.
- **Prompt:** "After the permission of C/P81 compute the signed scores on the same q0/q1/y0/y1, without an update and generation; show both signs, G and the framing-only control".
- **GOOD/BAD:** "4/6 pairs distinguish both laws after C50" / "The average margin grew, so the answers depend on the program".

## P82 — E09: one file on both sides of the split

- **Hypothesis/source:** a node-prefix split may divide one file between train/val; [N38 E09, H38-B and MICRO][n82].
- **Domain/recipient/category:** D02, the E09 actual AST extractor/predictor; R at saved node maps, **C** for a new Roslyn parse, L-memory for new training; U only with a separate production caller.
- **A/B/input:** one fixed unseen-file panel, same codec/k/distance; node-prefix training against whole train-only files with a matched number of transitions. Cross-file edges are removed identically in both arms, this is another P27. Negative — a split exactly between files; edge — a file crosses the 80% boundary.
- **Pilot/metric:** the original manifest for the historical reconstruction; a new pilot4train/4exam files, 16 lawful transitions. File overlap/count, macro correct next-kind by files ↑; the price is train rows, parse ms, memory.
- **Refutation:** the historical file list is absent — `NOT_RECONSTRUCTABLE`; at a sequential concat usually one boundary file straddles, not the whole panel.
- **Prompt:** "P82: first show the cumulative node boundaries and the actual overlap; do not call the new corpus the restored historical one".
- **GOOD/BAD:** "One boundary file is shared; the influence on the quality is separate" / "The whole historical PASS is false by the split formula".

## P83 — The E13 expression body turns into Empty

- **Hypothesis/source:** a Body-only extractor loses expression-bodied methods; [N38 E13 expression, source proof/MICRO][n83].
- **Domain/recipient/category:** D02, MethodExtractor→MethodKnnPredictor; C→L-memory→U at a caller. D01 only if its consumer really reads this result.
- **A/B/input:** the current Body-only against an ExpressionBody fallback at unchanged codec/k/pairs. `async Task<int> Fetch()=>await ReadAsync();` and `int Get()=>Calculate();`; positive counterparts — a block body; edge — `=>` with a null/guard expression.
- **Pilot/metric:**4 native syntax fixtures, then 12train methods/12source-disjoint exam; Empty bags/methods ↓, semantic next-method correct/12 ↑; the price is the extractor ms, feature bytes, errors of the block controls.
- **Refutation:** the native version gives another AST or a gain only in train — mechanism/overfit; do not change the labels at the same time.
- **Prompt:** "P83: output BodyIsNull, ExpressionBody, real kinds and bags; change only the body extraction path".
- **GOOD/BAD:** "The expression body became distinguishable without a change of the block outputs" / "The JS bag proxy proved the quality of the Roslyn consumer".

## P84 — The lambda family and the kept arity

- **Hypothesis/source:** SimpleLambda/ParenthesizedLambda separate a common semantics, but the arity may be essential; [N38 E13 lambda H38-L][n84].
- **Domain/recipient/category:** D02 MethodKnn; C→L-memory. D10 only with its own AST parser.
- **A/B/input:** the current categories against a common Lambda at fixed other features. A second independent contrast is the addition of the arity to an already canonicalized category. `x=>x+1`/`(x)=>x+1`; negative — `(x,y)=>x+y`, where the arity influences the overload; edge — an async lambda.
- **Pilot/metric:**8train contexts,8new contexts; correct next-type/8 ↑, unsafe arity conflations/controls ↓; the price is feature bytes, query time.
- **Refutation:** a common marker worsens a significant arity — record the price, do not require an unconditional unification.
- **Prompt:** "P84: B1 only the family, B2 the arity by a separate A/B; do not mix both changes in one explanation".
- **GOOD/BAD:** "The canonical family helps equivalent forms, the arity keeps an important contrast" / "All lambdas are identical in meaning".

## P85 — A single label is sufficient only for its own contract

- **Hypothesis/source:** the canonical Guard hides Await if the downstream requires both; [N38 E13 H38-C][n84].
- **Domain/recipient/category:** D02/D08, the actual method-label consumer; C→L-memory→U.
- **A/B/input:** an unchanged legacy label plus optional composite obligations versus legacy-only; the gold is chosen by the requirement of the consumer, and does not rewrite the valid old E13. `{If,Ret}`, `{If,Ret,Await}`, `{Try,Await}`; negative — the consumer requires only the priority class; edge — Loop+Await+Guard.
- **Pilot/metric:**6 composite cases+4single controls; fulfilled required obligations/required ↑, correct route/cases; the price is extra labels, memory/latency.
- **Refutation:** the downstream does not require composite — NOT_APPLICABLE, the legacy top1 remains legal.
- **Prompt:** "P85: prove the need of the consumer for two properties; assess the full set of requirements separately from the original single-label accuracy".
- **GOOD/BAD:** "Guard is right as a class, but the async obligation is lost downstream" / "The old gold Guard is always wrong".

## P86 — The fractional legacy mask: the forward and the backward of one function

- **Hypothesis/source:** the weighted mean forward and the positive-position mean backward diverge; [N38 fractional mask, the mathematics/boundaries][n86].
- **Domain/recipient/category:** only the actual legacy DPO caller; S→C, L-neural separately. The current RP01 exact-v2 binary is a control of inapplicability.
- **A/B/input:** same logits[-1,+1], mask[.25,1]; the analytic gradient versus a finite difference of the real loss. Negative — [1,1], exact-v2; edge — zero upstream, zero mask admission. Do not mix a fix of the backward with a change of the objective.
- **Pilot/metric:**2 coordinates ×3 masks ×3 epsilon scales; the derivative error by the P10 rule ↓, sign agreement; the price is forward calls. No optimizer on C; one real update is already L-neural.
- **Refutation:** the upstream does not admit fractional masks — a latent contract only; binary parity does not prove a fractional support.
- **Prompt:** "P86: show the native forward score, the mask normalization and the numerical derivative; do not touch the guarded exact-v2 for the sake of a legacy edge".
- **GOOD/BAD:** "At a fractional mask there is an error, the binary control passes" / "This legacy edge explains the RP01 exact campaign".

## P87 — Two objectives in one optimizer transaction

- **Hypothesis/source:** the generic StepMany may mix the legacy mean and the exact sum; [N38 mixed objective, G0–G3][n87].
- **Domain/recipient/category:** a real generic DPO caller; C admission/gradient, L-neural if the optimizer; CD/TR only with compatible material.
- **A/B/input:** the same admitted semantic pairs, all-exact versus one exact/one legacy; first the guarded profile, then the permitted generic path only if it exists. Negative — two exact; edge — ObjectiveVersion null, different lengths. Reference/LR/permit are identical.
- **Pilot/metric:**2pairs, 1transaction; reject-before-mutation/mixed ↑ for the guarded contract; per-pair gradient norm/share, version attribution, params changed/count; the price is calls/time. Quality requires separate 8domain cases, not an aggregate mixed loss.
- **Refutation:** the guarded RP01 rejects legacy — the protection works; the generic is never reached — not a product cause.
- **Prompt:** "P87: establish who accepts the mix, show the loss separately by objective and the point of refusal before the update".
- **GOOD/BAD:** "The generic route admits the mix, the current RP01 forbids it" / "The average loss of different objectives shows an improvement".

## P88 — Whether T35 gets a new context or outputs the former oracle

- **Hypothesis/source:** fixed packets are useful for parity, but may be wrongly taken for a general input-sensitive Unit; [N38 T35, 1–4][n88].
- **Domain/recipient/category:** D08, T34TransitionDomainSplitterUnit and T34LogicalFlowAdapter separately; C/U, without a training claim.
- **A/B/input:** the canonical PhaseContextPacket against the same packet with the decision of the dynamic runtime removed; the second contrast is a contradictory decision. The flags are unchanged. Negative — UseContextCarryForward=false; edge — a new domain without an oracle packet.
- **Pilot/metric:**canonical+2counterfactual+1gate control; source-supported fields/all returned ↑, invented covered decisions/count ↓; the price is the processing time. Confidence0.92 is described as a constant, not an empirical accuracy.
- **Refutation:** the product promises only a fixed canonical scenario — the narrow parity is valid, the generalization requirement is inapplicable.
- **Prompt:** "P88: show the output difference when the upstream evidence is removed and separately the preserved original parity".
- **GOOD/BAD:** "Outside the canonical scenario unsupported packets appeared" / "T35 means that all Units of the project do not learn".

## P89 — The density of the teaching vector changes the stop decision through the loss scale

- **Hypothesis/source:** density→reported weighted loss→absolute-delta stop; [N38 gaps, N38.02][n89], [30](30-teaching-vector-adamw-and-current-recipient.md), [70](70-embedding-pool-and-dpo-stop-consumers.md).
- **Domain/recipient/category:** the generated capability monitor, not the direct RP01; S→C, L-neural for a real training effect.
- **A/B/input:** first an identical saved unweighted loss trajectory and different lawful density scales; only the monitor input scale changes. A native L separately changes the density at a fixed data/state, shows a simultaneously changed gradient and loss — it does not pass this off as a clean stop-only effect. Negative — a normalized trajectory; edge — the delta exactly at the threshold.
- **Pilot/metric:**5step traces×2scales; the stop step, actual updates saved, ms-to-same-quality;8law cases only in L. The price is extra updates/prematurely lost quality.
- **Refutation:** the real caller does not use this monitor/keeps a normalized score — inapplicable; the AdamW scale invariance does not have to be exact.
- **Prompt:** "P89: separate a clean monitor replay and real density learning; show the path of the concrete loss field to the stop".
- **GOOD/BAD:** "On the same trajectory another scale changed the stop" / "The density also changed the gradients, but the whole effect was attributed to the monitor".

## P90 — E47: exact tags and a real fallback without tags

- **Hypothesis/source:**12 tag-friendly cases do not check the need for the BM25 fallback; [N39 E47, scope/MICRO][n90].
- **Domain/recipient/category:** D07, the ModelHubSearcher/BM25EpisodeMatcher actual path; R/C/U.
- **A/B/input:** an exact tag baseline against a conditional fallback only in the absence of an unambiguous exact hit. BM25-only is a separate comparator. Original12 cases as a regression, the new tag-absent and ambiguous ones frozen before choosing the threshold; negative — an unrelated topic; edge — a security+mobile query.
- **Pilot/metric:**12existing+10new(no-tags)+5ambiguous; top1/top3 by each group ↑, unsafe route/ambiguous ↓; the price is no-hit/abstain, ms/query and RAM.
- **Refutation:** the fallback does not help even on tag-absent — no support in this scope; do not erase the historical12→11 and do not extend it to all retrieval.
- **Prompt:** "P90: prove the absence of literal/normalized tags in the new group and compare the exact-preserving fallback on one panel".
- **GOOD/BAD:** "The fallback improved no-tag queries at the price of latency" / "BM25 lost 12tag cases — the whole semantic retrieval is useless".

## P91 — E13: identical training pairs for the baseline and kNN

- **Hypothesis/source:**80% of the methods and 80% of the pairs of neighbouring methods give different learned material; [11, section 9](11-new-helper-source-reconciliation.md).
- **Domain/recipient/category:** D02, E13MethodLevelKnn; R at a sufficient historical manifest, C extraction, L-memory comparison.
- **A/B/input:** the current unequal construction against one train-pair list materialized in advance for both methods; the same sealed exam panel. Negative — a set where the boundaries coincide; edge — single methods/the last pair of a file. The Features/label codec without changes.
- **Pilot/metric:**4files,12methods,8fixed next-method cases; train-pair overlap/count and macro correct/8; the price is the number of available examples/bytes. The old 5/7vs2/7 remain a receipt of their own mode.
- **Refutation:** the exact48methods are unavailable — the historical leakage count is unknown; the new control does not refute the archive automatically.
- **Prompt:** "P91: show the actual train pair IDs of the two algorithms before the quality comparison and do not mix this with expression-bodyP83".
- **GOOD/BAD:** "The difference of the composition is removed, the usefulness of kNN remained" / "Any found split risk cancels the positive memory".

[n81]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-RP01-INPUT-INSENSITIVITY-COUNTERFACTUAL-DPO-2026-10-16.md>
[n82]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-E09-WITHIN-FILE-HOLDOUT-LEAKAGE-2026-10-16.md>
[n83]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-E13-EXPRESSION-BODY-COLLAPSE-2026-10-16.md>
[n84]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-E13-LAMBDA-FAMILY-AND-COMPOSITE-LABEL-2026-10-16.md>
[n86]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-LEGACY-FRACTIONAL-RESPONSE-MASK-GRADIENT-MISMATCH-2026-10-16.md>
[n87]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-MIXED-EXACT-LEGACY-DPO-OBJECTIVE-IN-SAME-STEP-2026-10-16.md>
[n88]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-NEW-T35-UNIT-INPUT-ERASURE-AND-CONFIDENCE-2026-10-16.md>
[n89]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/38-CODEX-NEW-CAUSAL-GAPS-GENERIC-KNN-DPO-LOSS-REPLAY-FUSION-2026-10-16.md>
[n90]: <C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/39-NEW-E47-LEXICAL-ORACLE-CONFOUND-AND-DOMAIN-ROUTING-2026-10-16.md>
