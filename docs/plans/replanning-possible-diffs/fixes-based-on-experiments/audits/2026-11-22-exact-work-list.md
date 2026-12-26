# Exact work list for 22 November 2026

## The current refinement of the audit · 22 November 2026 · slice 299656ac7a

This note refines the current work after the commits f62dd996f8 and 299656ac7a; all former slices and results below are kept as history.

- **Q33 / FIX-RPE:** the native limited reuse is already switched on in training=true attention. Creating GetTrainingFrequencies again is not needed. One record serves the last length 1–64; alternating different lengths does not promise reuse.
- **Q43 / FIX-MS:** TrainSupervisedNextTokenStepMasked is already implemented. What remains is described in card 23 material/mode/byte-boundary/executor/composition/lesson-identity; the ordinary executor still calls the old step. The absence of the whole implementation is no longer the current status.
- **36 + 60:** a separate next short repair: spread the already accepted scratch factor to BackwardSelectedLogProbs. The old recipient 60 is done; the exclusion of the selected branch is openly recorded by the executor. This is a remainder of the plan composition, not a gradient error. One local array after the cnt-guard and before the loop, one tiny check of two selected rows.
- **23 + 55:** connect the ready masked step and the native series owner in the existing MC work. One series owner passes the chosen target material; do not reimplement the ready primitives.

The former limits and resource numbers are not a new permission request. The current owner authorization acts; do not repeat the historical experiments, do not add bitwise gates. The other six code items of the queue ae1629e664 and the five assigned checks are kept in their original order; this refinement does not declare them rechecked.

[The audit of 17 commits and the full list of next actions](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-22-transfer-audit-and-next-actions.ru.md).


## Closed and published on this day

All twelve works below passed the architect's personal check against the actual diff,
the sensitivity control and the preservation control of the existing checks, and
were published as separate commits with a read-back of the fingerprint from the server.

| Work | What the product does now | Commit |
|---|---|---|
| Scope in which the shortened pass of preference training is enabled (group 1, item 1) | the shortened pass only when neuron dropout is known to be zero; otherwise the former padded one | `54992a2edbf` |
| Ownership of the learned method label (group 1, item 2) | the label of the pair belongs to the predictor; an external edit of the material does not change it | `fca7561471f` |
| Distinguishing feature of a static field (group 1, item 3) | the recipient fact goes through a separate channel; the feature vector did not change | `f19fdcfa180` |
| Narrow reading of the optimizer step number (group 3) | the step number is read without assembling the accumulated quantities | `0d6686c3138` |
| First gradient contribution without an extra copy (group 3) | one copy instead of two | `c2b41120827` |
| Initial gradient of the backward pass without an extra copy (group 3) | one copy instead of two; the self-seeding is kept | `72e0775b6e1` |
| The immutable matrix of the linear layer is not transposed again (group 3) | the transposition is computed once per series; outside the frozen region, as before | `99d413555c7` |
| The output projection computes only the evaluated rows (group 3) | both sides of the pair go through the pass over the selected rows; with an empty row map the former full pass remains | `9f279e53517` |
| Normalization does not allocate an index array (group 3) | the address inside the second tensor is computed by arithmetic; there is no coordinate array per element | `a7aa6ec3163` |
| Pair choice in the encoder by actually executable merges (group 3) | an explicit counting target appeared, and the choice can follow it; the former behaviour remains available | `7d1e0aa5949` |
| The working array of the backward pass is reused (group 3) | the array is created once per call, before the loop over rows | `2d5b44cd7eb` |
| A single word and a pair of words have different keys (group 3) | by default, separate key encoding with namespaces applies; previously saved snapshots are read with the former merged encoding | `2b9f34b0c3d` |

> **Note of 22 November 2026 (executor):** the number of works in the sentence before the table
> was brought to the actual one — twelve rows — under the direct permission of the architect of
> 22 November 2026. This is the only replacement of existing text in this file.
> The six original rows of the table themselves did not change: only six rows of the
> other works, closed and published on the same day, with the fingerprints of their commits, were added to them.
> Each added row was reconciled with the live code at the head 2b9f34b0c3d; the reconciliation journal is
> `artifacts/fbe/registry-status-sweep/2026-11-22/console.txt`.

The other lines below keep their wording and order.

## The remainder of the work

Slice: branch `codex/dpo-implementation`, head `c9724300fc5`. Build of the whole solution in
Release mode: 0 errors. At the moment of the examination the working tree was clean and published.

The ground of the list is the owner's order of **15 November 2026**, recorded in the contract
of checks and execution (file `03-test-and-execution-contract.md`, lines 153–180): every
card is approved by the very fact of being in the folder, asking permission for a card
is forbidden, hold labels mean only unclosed parts of the implementation, the «return condition»
is read as a list of the remaining parts, **a measured price is a defect that must be closed,**
**not a number that one must agree with**, and placing such cards into the buckets «remains»,
«blocked», «waits for the owner» or «suspended» is forbidden in any report.

Therefore there is not a single «pending» row below: all 59 are named as work. Separate from this
stands your live instruction not to start execution until you permit it; it refers to
the start of work in this session, not to the approval of the cards.

Total unclosed rows: **59** of 124. Below they are all listed, by group, with what
exactly to do. No work has been started.

## Group 1. Three confirmed defects in code that is already transferred

This is the cheapest and the most harmful: the transfer is done, but the logic is wrong. Each defect
was checked by reading the live code, not from a report.

**1.1 The shortened pass of preference training is enabled more widely than the proven scope.**
Work item «preference training does not compute the empty tail of the sequence»
(number Q25; measured price: peak memory +27.13%).
Where: `11.DPO/DpoTrainer.cs`, lines 1390–1400, the method that selects the useful length of a side.
What now: only the version of the exact material and its presence are checked; there is no condition at all on
the probability of neuron dropout in the overlay.
What to do: limit the shortened pass to the already established conditions of applicability; outside
them keep the former pass with padding.
How to prove it: one small check of the path choice — at a positive dropout probability
the former pass is taken, at zero the shortened one. A repeat of the scientific experiment is not needed.

**1.2 The learned method label lives in a mutable set owned by someone else.**
Work item «the label of a method describes its own body» (number Q17; price: allocations in
training grew from 1 112 to 2 136 bytes, +92.09%).
Where: `12.SemanticCompiler/Prediction/MethodKnn.cs`, lines 319–320.
What now: the saved label of the next pair is the same set object as in the source
material; the check pins this with a reference comparison.
What to do: at the boundary where the pair is written, hold its own or an immutable target state.
How to prove it: one external change of the source set, after which the learned label
must be preserved.

**1.3 The trainable consumer is not given the distinguishing feature of a static field.**
Work item «a static field does not get a false null-check label» (number Q18;
price: preparation +9171.46% in time, allocations +3817.21%).
Where: `12.SemanticCompiler/Prediction/FileActionKnn.cs`, the feature vector in lines 206–227,
the set of syntax kinds from line 228 onwards; the static-field distinction exists only in the
labeller, lines 195–205.
What now: a static access and an access through an instance have the same feature
vector while their correct labels differ.
What to do: bring the already established semantic fact to the consumer **through a separate**
**typed channel next to the feature vector, without changing the vector itself**.

The decision was made on 22 November after reading the card's constraints, and it cancels my first
version of this item, where it was proposed to add the feature at the end of the fixed set.
Reason for the cancellation: the card on the training label of the null guard, in line 248, explicitly requires
keeping the native feature vector, the native training, the native cosine and the fixed order,
and says separately that the label correction does not require changing the vectors; and the boundary of
the result of its experiment in line 84 rests on the fact that each check request has **the same**
**thirty-dimensional vector** as the three training rows of its family, and line 128 confirms
this from the saved source data. Adding a dimension would shift the cosine
distances, break this family recognition and 32 checks of the feature vector, that is,
it would break the experiment that is already measured and published.

Rejected variants: add the feature at the end of the set — breaks the measured family
recognition; insert it in the middle — breaks both the order and the recognition; leave it as is — the defect
remains, and the consumer keeps learning on contradictory examples.

Boundary of the decision: if the fact cannot be carried through a separate channel without changing the vector,
the executor must stop and return the finding with quotes, and must not break the experiment by force.
The decision to break a measured experiment is made by the owner, not by the executor and not by me.

How to prove it: the same two sources from the existing check — an access to a confirmed
static field and an access to an instance field — give different answers through the ordinary facade of training and
prediction; the preservation control shows that the existing checks
of the static field and of label narrowing stayed green, that is, the vector and the family recognition did not
shift. An additional corpus is not needed.

## Group 2. Three positions that were formerly counted as decisions of the owner

Reassigned to the architect on 22 November 2026. Now this is ordinary work.

**2.1 A whole answer in Unicode encoding becomes the default behaviour.**
Work item «generation keeps a whole Unicode answer» (number Q10).
Ground: whole readable output in UTF-8 encoding without corrupted characters is a standing requirement
of the project; there is nothing to choose.
What to do: enable the valid-Unicode mode by default and bring the expectations of four
neighbouring checks to the corrected behaviour. The former owners are named in the card:
`01.Tokenizer/BpeTokenizer.cs` (encoding and decoding),
`09.Inference/TextGenerator.cs`, `09.Inference/Sampler.cs` and the check of reading the answer with
incomplete character identifiers.
How to prove it: an answer with a multibyte character is not cut off; the four neighbouring checks are green
with the new expectations. Fitting the expectations to the defect is forbidden; here the defect is removed.

**2.2 The right to change live weights stops being a comparison of an assembly name.**
Work item «the admission to changing live weights stops being a name check» (number 117).
Where it is now, checked against the live code (the former registry pointer to line 1407 is outdated; that line
is empty): the boundary of the change — `11.DPO/DpoTrainer.cs`, lines 1770–1858; issuing the right —
`11.DPO/DpoMutationAdmissionCapability.cs`, lines 109–119, where only the non-emptiness of the issuer
is checked; openness by assembly names without a public key — `11.DPO/DPO.csproj`,
lines 18–28, and the acknowledgement of this in the code `DpoTrainer.cs`, lines 1786–1788; a blanket right when
a capability has no declared owner — `DpoMutationAdmissionCapability.cs`, lines 141–142,
and the condition `DpoTrainer.cs`, line 1820. The assembly name already works as a key: 15 check classes
act as the issuer themselves, and 135 experiment projects carry one of the three permitted names.
What to do: close issuing without a declared owner; pin the pair
«project — weight set» with the issuer's data at the moment of issuing, not on the first move; after an optimizer step, reconcile
the actually changed bytes with the recipient's bindings. Support: the already existing owner accounting
of the server-side authority, the project recipient, the weight fingerprints and the step snapshot.
Separately: the variant with a strong name or a signature of the assembly requires a private key — who
owns it, where it is stored, how it is rotated. This is the only part that goes to the owner, and
it is not needed for the mending.
How to prove it: a foreign assembly with a fitting name does not get the right; the lawful recipient
gets it; the changed bytes are reconciled with the owner.

**2.3 The supplier of the verdict on the final pair.**
The card on the transfer of material provenance (file
`codex-132-p112-material-lineage-transfer-2026-11-02.md`).
Where it is now: `27.TranslationDomain/TranslationDpoTrainingHandoff.cs` (the ordinary builders do not
pass the verdict), `27.TranslationDomain/TranslationDpoTrainerBridge.cs` (the consumer
refuses with code `DPO_PAIR_JUDGMENT_MISSING` before training).
Ground for closing: external paid models and services are forbidden by default, and creating
a new judge is forbidden. So the source is searched for only among what is already saved in the repository.
What to do: check the existing candidate named in the card itself —
`DpoPairReferencePreferenceMatchingRule.Evaluate` — for whether its contract can be satisfied
(its own reference and the subject matcher) and, if the contract can be satisfied on an already saved
admissible pair, pass the verdict through the ordinary builder with a binding to the exact final
texts. Substituting a fictitious matcher is forbidden.
How to prove it: one already admissible saved pair passes the ordinary path up to training. If
the contract cannot be satisfied, record that the honest refusal before training remains the correct
behaviour of the product; this counts as completed work, not as a defect.

## Group 3. Twenty transfers with an unclosed measured defect

**The owner's decision of 22 November 2026, verbatim: all cards are approved, there is no need to wait or postpone,**
**the price is acceptable.** This refers to all rows of this group.

Therefore the work on each row is one and the same: **perform the transfer with a minimal change according to its**
**card.** The recorded number remains a known and accepted fact. It is not a gate, not a reason
for suspension, not a reason for a measurement and not a reason to ask the owner. Re-measuring it
is forbidden, and so is discussing its acceptability: the decision has been made.

What the executor is forbidden to do on these rows: set up counters to check the price, compare
arms, compute medians, stop because of a recorded deterioration, return it as a
question to the owner, or reason whether it is the price of the defect or of the candidate. The proof of the transfer
remains minimal: one small check through the ordinary caller, the sensitivity control
and the preservation control of the existing checks.

The order inside the group runs from the cheapest and most local to the most expensive.

| Work | Measured defect that must be closed |
|---|---|
| Reading the step number does not copy the whole optimizer state (number Q57) | peak memory +6.35% |
| Writing the gradient does not make an extra copy (number Q30) | heap right after the step +6.74% |
| Remove the extra copy of the initial gradient (number Q28) | peak memory +8.89%, wall-clock time +19.41% |
| The immutable multiplication matrix is not transposed again (number Q29) | training time +9.18% |
| The output projection computes only what is needed (number Q37) | training time +12.83% |
| A training batch uses one tokenizer snapshot (number Q26) | peak memory +13.17%, preparation +146.48% |
| The working array of preference training is reused (number Q58) | peak memory +15.91% |
| Normalization does not allocate an index array (number Q38) | training time +16.46% |
| Rotary positions are reused (number Q33) | training time +18.44% |
| The norm of the nearest-neighbour query is computed once (number R14) | main timing +22.83% |
| A single word and a pair of words have different features (number Q59) | allocations +42.89%, heap afterwards +6.73% |
| Continuing training with saved optimizer moments (number Q04) | peak memory +49.51% |
| Pair choice in the encoder by actually useful length (number Q39) | on the comment profile 5→9 tokens, +80% |
| The replay buffer keeps the last lesson (number Q21) | loss of correct tokens up to 18.18%, allocations +106.77% |
| Gradient of the mean over the last axis (number R09) | time +5.07% |
| The direction of a link is kept in the decomposition (number R05) | the total retained state is doubled |
| The checker extracts the whole requirement (number Q61) | false refusals 0/5 → 2/5 |
| A loop with the condition at the end gets the correct training label (number Q62) | recognition of the needed loop 1/1 → 0/1 |
| Training on the answer in the assigned mode (number Q43) | preference margin on the first set −75.13% |
| The wiki router knows the missing keys (number Q63) | the negative control deteriorated; the saved state does not pass the threshold |

Three rows of this group are already transferred and contain a defect; they were moved to group 1
(numbers Q25, Q17, Q18), therefore there are twenty here, not twenty-three.

## Group 4. Twelve narrow remainders inside already accepted transfers

| Work | What exactly remains |
|---|---|
| A prompt reaches the chosen domain (number Q11) | the format of a dedicated publisher of the path to the saved policy state; a repeat of the reading and of the previously accepted parts is not assigned |
| The nearest-neighbour unit receives the correction (number Q12) | the restored writer does not get the seal; the writer after training keeps the capability of an already closed operation |
| A new paraphrased lesson is kept (number Q20) | distinguishing a withdrawn participant of a revision from an ambiguous former history |
| A correcting answer becomes a lesson (number Q22) | a user call outside the handler was not checked |
| The learned signal takes part in the choice (number Q23) | the regular execution of the body by the working orchestrator was not measured |
| The checker does not learn to reject what is correct (number Q60) | the repeat of the repair and of the training is withdrawn; its own quality boundary remains |
| The full key also checks proximity (number R25) | limit the conclusion to the observed intersection filter |
| The verified contrast is delivered (number R26) | the reaction to an unfamiliar entry remains an observation of the harness; a mandatory refusal does not follow from it |
| The query dimension matches training (number R29) | keep the different contracts of the index and of the text unit |
| Full retraining re-encodes everything (number R31) | state who returned the steps: the live unit or the check's dictionary |
| The stop reason is measured for two calls (number R37) | the third caller is counted after the transfers |
| Negation survives compression (number 115) | at a future edit, choose the answer projection; the full class contains five trainings |

## Group 5. Three partly accepted transfers

| Work | What remains |
|---|---|
| The feature and the lesson label use the same names (number Q40) | there is no proof of a regular user call of table training |
| Causal attention does not compute the query an extra time (number R07) | four further updates and the resource expense were not measured |
| Normalization sums the last axis (number R08) | the resource panel of the product is open |

## Group 6. One dependent work

The separate entry of a short supervised-training lesson (number Q05) is performed after
the continuation of training with optimizer moments is restored (number Q04): the length is already
checked by the existing trainers; what remains is its own entry.

## Group 7. Ten readings of measurements already obtained

The product does not change in this; the result is an explained conclusion, not a code edit.

| Work | What to read and explain |
|---|---|
| The evaluator notices real corruption (number Q52) | separately reconcile the remaining 16 conditions against the real entry of the ordinary executor |
| One criterion of correctness (number Q53) | use the published analysis of the saved rows |
| The search reports the actual visit (number Q54) | capture the event in the search itself: attempt, candidates, admitted answers, selected branch |
| The similarity counter counts real calls (number Q55) | count each physical call at the common point, separating the admission from the check grid |
| The common report reads the addressed correction (number Q56) | connect the loader and the reader to the real construction of the report, keeping the raw value next to it |
| Coinciding lesson keys are not written twice (number Q64) | distinguish a late correct case from a technical remainder |
| A numerical projection with a checkable error (number Q65) | check 32 comparison outputs, a finite deliberate corruption and an honest synthetic entry |
| The two nearest-neighbour channels are consistent (number Q66) | execute on 32 saved records, three finite and three non-finite deliberate corruptions |
| A zero weight excludes the pair before computation (number R18) | its own finisher, only on saved data: finiteness, the full ledger of the pass, the budget |
| The first supervised-training step at warm-up changes the weights (number R42) | the file has already been returned and the fingerprint matches; its own remainder of work remains |

## Group 8. Eight separate training checks

These are checks of training itself, each with its own set; they do not change product code.

| Work | What to build |
|---|---|
| Check of restoring repeated training (number Q44) | take the declared bytes and the ready pair from planning |
| Check of the order of parts of speech (number Q45) | the repair is accepted; the source sheet is available for analysis |
| Check of the next node of the parse tree (number Q46) | the sheets are kept; a separate evaluation of the two families through the facade |
| Check of the order of training stages (number Q47) | coverage of the stages from the prescribed restored state; keep the production order |
| Check of the context dictionary (number Q48) | two explicit entries and two different contexts; check the selected translation |
| Check of the translation memory (number Q49) | its own panel before and after and at a cold start, without replacing the answers by a saved reference |
| Check of the routing of sets (number Q50) | six pinned source lessons and four exam lessons, with provenance and the native extractor |
| Coverage of a warm start with the same training set (number Q51) | 600 and 60 steps from the same initial state; the existing original loader must not be presented as this coverage |

## Accompanying works, not from the 124 rows

1. ~~Bring the introductory block of the card registry to the current head.~~ **Done on 22 November:** at
   the beginning of the registry a block of the current authorization was entered, with a link to the card protocol of
   15 November, and the former introductory block of 18 November was marked as the history of that day. In the same place
   all outdated labels were withdrawn: «the common mode is held» — 0, «an owner decision is needed» — 0,
   «The owner decides» — 0, «The choice is made by the project owner» — 0; all 124 rows are in place.
   The same verdicts were entered into five more carriers: the plan for mending Unicode reading, the card
   of material provenance, two analyses after the hundred-and-twenty-eighth record and the session journal.
2. Add a dated note to the card about the useful length of preference training: its
   last note ends with the words «No commit was made», although the commit is published.
3. Correct the numbering mismatch: the audit and the commit caption call the work on the static
   field «card 51», while the file with that number is devoted to another work; the contract lies in the
   file `39-null-guard-training-label.md`.
4. A stray file `C:\Projects\llm_mvp_core-s04-local-diff.patch` next to the project: it is not
   a copy of the repository and not a working copy, and it does not break the single-directory rule;
   whether to delete it is decided by the owner.
5. **Note of 22 November 2026 (executor, found while reconciling the registry statuses with the live**
   **code):** the neighbouring path of selected rows keeps the former behaviour: the working array
   is created inside its loop. The card on the working array of the backward pass explicitly
   forbids introducing its transfer together with the transfer of the shortened output projection,
   therefore extending the same hoisting to this path is a separate work that nobody has
   assigned so far. Location: `11.DPO/DpoTrainer.cs`, the method of the backward pass over
   selected rows, line 1979. This is not a shortcoming of the work
   «the working array of the backward pass is reused» (number Q58): the defect named in its registry row is
   closed and verified against the live code.

## The limits of this list

The list was compiled by reading the card registry, the live code for the three defects, the owner's order of
15 November in the execution contract and the audit files that were sent. It does not prove the quality
of training: not a single training run was started. For the twenty rows of group 3 the price number
was not re-measured — proving an already proven experiment again is forbidden — but under the order of
15 November the price itself remains a defect to be closed, not a number one agrees with.

The three positions of group 2 were decided by the architect. The first and the second were checked against the live code
by an independent architect check; for the third, about the supplier of the verdict on the final pair,
the code check is still under way, therefore its wording may be clarified as regards whether the
contract of the existing candidate can be satisfied.

**Not a single work from this list has been started. I am waiting for the owner's permission.**

## Reconciliation of the registry status cells with the live code of 22 November 2026: a queue of thirteen works

This section was added by the executor on 22 November 2026 at the end of the file and changes nothing above: neither numbers,
nor tables, nor wording. It was obtained by reconciling eighteen status cells of the transfer registry with
the live code at the head `347488bb1d4` of the branch `codex/dpo-implementation`. The verdict on each row
was obtained by reading exactly the place that the cell named, not from the commit title and not from
the work title.

Result of the reconciliation: two rows closed fully and got an addition in the registry, one closed
partly, in thirteen the defect stands in the live code, and two turned out to be a flaw of the selection criterion: their
cells have long been up to date, and the words «not implemented» stand in them inside a preserved historical
quotation. The reconciliation journal with all the places read and the instrument readings is
`artifacts/fbe/registry-status-sweep/2026-11-22-part2/console.txt`.

The queue below is divided into two kinds of work, because they are different work: first the defects in the
code itself, then the missing training checks.

### Part one. Eight defects in the code itself

| Work | Exact file and place | What is not right there now |
|---|---|---|
| Rotary positions reuse the frequencies (number Q33) | `03.TransformerModel/Layers/CausalSelfAttention.cs` lines 148 and 219; the rebuilding in `03.TransformerModel/Layers/RotaryEmbedding.cs` lines 51-72 | there is no frequency cache at all: every forward pass calls the frequency retrieval anew, and inside it the frequency array, the position array, the outer product, the cosine and the sine are built anew |
| Supervised training learns on the answer in the assigned mask mode (number Q43) | `04.TrainingLoop/Trainer.cs` lines 73-77 (step signature), 108-111, 142 and 149 | the step signature has neither the answer mask nor the target mode: the targets are built for every position, one after another, and the loss and the backward pass go over all targets with the weight and the sequence length |
| The search reports the actual visit of the nearest-neighbour memory (number Q54) | `experiments-v2/RP01-MICRO/P6601/Program.cs` line 841 | the visit flag is derived from the name of the selected adapter; when there is no name it is false, and a search attempt that did take place is recorded nowhere — the read record has no separate field for the attempt |
| The similarity counter counts real calls (number Q55) | `experiments-v2/RP01-MICRO/P6601/Program.cs` line 159 against lines 173 and 175-177 | the counter grows by exactly the number of training rows, while the grid calls the product word-overlap measure twice for every pair «presented row — training row», and none of these calls is added to the counter |
| The checker extracts the whole requirement from the quotes (number Q61) | `27.TranslationDomain/TranslationTrainedUnits.cs` lines 1717-1719 | parsing the claim cuts the line at an apostrophe and takes the second piece, checking only that there are at least three pieces, so an inner apostrophe cuts off the required term; the later mending in the same method concerns the roles of concepts and did not touch this place |
| A loop with a postcondition gets the correct training label (number Q62) | `12.SemanticCompiler/Prediction/FileActionKnn.cs` lines 202-205 | the loop-presence flag lists only the collection traversal, the counting loop and the loop with a precondition; the kind «loop with a postcondition» has not a single occurrence in the file, and the same omission is in the list of target node kinds in lines 321-322 |
| Coinciding lesson keys do not write the pair again (number Q64) | `27.TranslationDomain/TranslationTrainedUnits.cs` lines 612-619 and `27.TranslationDomain/TranslationUnitContracts.cs` lines 225-235 | three lesson keys call the addition of the pair one after another and without reconciling with each other, and the addition entry itself unconditionally appends the pair to the end of the bucket, therefore when two signatures coincide, one and the same pair lands in one bucket twice |
| The two channels of the nearest-neighbour memory have a consistent scale (number Q66) | `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` lines 614-619, with the channel weights in lines 600 and 609 | both halves of the vector are divided by one common norm over the whole vector at once; the only weight that distinguishes the channels is a hard-coded two against one, the common norm does not even it out, and there is no separate balance policy |

### Part two. Five missing training checks

| Work | Exact file and place | What is not right there now |
|---|---|---|
| Training check of restoring a damaged state (number Q44) | the `Tests` directory; the native trainer `04.TrainingLoop/Trainer.cs` | the assigned set of checks and its setup have not a single occurrence in the whole tree; a similar name occurs only in the experimental probes in `experiments-v2/RP01-MICRO`, while the native trainer remains open to a call |
| Training check of the order of the preference-training and supervised stages (number Q47) | the `Tests` directory; both stages in `14.ContinuousLearning/Training/IncrementalTrainer.cs` lines 38 and 40 | the assigned check of the stage order and its setup have not a single occurrence in the whole tree, although the executors of both stages themselves are in place in the code |
| Training check of the context dictionary (number Q48) | `Tests/SemanticCompilerTests.cs` lines 213-230 | both existing checks take the default dictionary and require only a non-empty string; adding an entry does not occur even once in the `Tests` directory, although the product has this entry point: `12.SemanticCompiler/Translation/ContextualDictionary.cs` line 27 |
| Coverage of a warm start with the same training mode (number Q51) | the `Tests` directory; the dose and the learning rates in `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs` lines 43, 47 and 55 | the assigned warm-start check has not a single occurrence; training on old and new data exists, but its dose is its own (shares of the training set 0.10, 0.25, 0.50 and 1.0 with five passes) and its learning rates are its own and different: 0.01 for the warm source against 0.02 for the cold start |
| A numerical projection with a checkable error (number Q65) | `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs` lines 184-205 | the prediction still sums scalarly in both the hidden and the output layer; there is no separate projection and no error tolerance in the file; there is also no assigned check of forty-four comparisons, and the closest by name is a set for another probe |

### Part three. One partly closed row

| Work | Exact file and place | What is closed and what remains |
|---|---|---|
| A training batch uses one tokenizer snapshot (number Q26) | `11.DPO/Models/DpoExactPairMaterial.cs` lines 79-90 and 124-160; caller `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` lines 2222 and 2985-2999 | the code is closed by the commit `d82cbe9f9cc`: the preparation takes the tokenizer snapshot once, and the ordinary exact pairs of one preparation share one copy. The named part remains: the test path of the observer deliberately keeps the former behaviour «one pair — its own save and load». The price numbers recorded in the card (peak memory +13.17% and preparation time +146.48%) were accepted by the project owner on 22 November 2026; they are not gates and do not serve as the reason why this row is unclosed |

### The limits of this reconciliation

The reconciliation proves only the state of the places named by the cell in the live code at the head
`347488bb1d4`. The executor did not start a single build, a single run of checks or a single training run,
therefore no price number is confirmed or refuted by this reconciliation.
The five rows of part two are the absence of assigned training checks, not a breakage of the product:
the product code itself works in those places; what remains unverified is its behaviour.

**No work of this section has been started. The addition was made only by an insertion at the end of the file.**

## Two findings of 23 November 2026, found while running two tracks

Both were found not by a search over the cards but during the personal check of the executors' work: one test name
of the preservation control could not be run, and the cause turned out not to be in the product.

| Work | Exact file and place | What the instruments established |
|---|---|---|
| A leftover test directory with denied access blocks one test name of the preservation control | `TestResults/executor-pre-fix-temp-4d184b44393c4402b224f753e8787fc7/1b1d16f3613f4498adc6c7dcceee9e01/a4-1-preflight-default-step/candidate-payload-custody` and `TestResults/executor-pre-fix-temp-4d184b44393c4402b224f753e8787fc7/47c7fc2eced14dea9c4b740073670a7b/a4-1-preflight-enabled/candidate-payload-custody` | The root of the leftover was created on 8 November 2026 at 18:51. Both named paths are directories. Listing the contents fails with an unauthorized-access exception; reading the access list itself also fails. Taking ownership was refused with the words «the current user does not have ownership rights»; granting rights through the access-control-list tool did not process 9 files; deleting the nested directory with the parent's right was refused; recursive deletion fails exactly on these paths. The session user `HOST_NAME\usr01` is **without elevated rights**, whereas the built-in administrators group has full access on the parent directory. Not a single tracked file in the whole tree refers to the name `executor-pre-fix-temp`, that is, this is a leftover of a run, not evidence required by the contract. It blocks exactly one test name: the check of the contract on the low-confidence signal, case «no product file turns the signal into a refusal» (`LowConfidenceLessonSignalContractTests.NoProductionFileTurnsTheSignalIntoARefusal`). It is removed by one deletion with elevated rights; it does not affect the rest of the tree |
| The check descends into the directory of run results, therefore any leftover in it breaks the check | the check of the contract on the low-confidence signal, case «no product file turns the signal into a refusal»; the directory `TestResults` at the root of the project | The named test failed exactly on the access denial inside the directory of run results, which is ignored by the version control system and holds the output of runs, not source code. This **indicates** that the tree traversal in this check descends to where there is no source code. A separate careful work should establish from the code whether the traversal really descends there and, if so, limit it to the source-code directories. Until this is established, the cause of the named test's failure is considered to be the leftover from the row above, not a defect of the check itself. The work matters because with the present behaviour any future leftover in the results directory will break this test again, and the failure will look like a product defect |

**The limits of these two rows.** The first row is fully proven by instruments, except for one thing:
the deletion requires elevated rights, which this session does not have, therefore the leftover stayed on the disk
and is named a blocker rather than kept silent. The second row is an **indication**, not
a proof: the tree traversal in the check has not yet been read in the code. Neither of the two works
has been started. The addition was made only by an insertion at the end of the file.

## Two work items of 23 November 2026, deferred by the architect's decision

Both arose during the analysis of the card on the observable work of the neighbour search
(`codex-127-postmerge-addressed-repair-plan-2026-11-02.md`, sections «Visiting the search»
and «Counting the calls»). The decision on both was made by the architect: the current
task is done without them, and they are taken out separately.

| Work | Exact file and place | What was established and why it is deferred |
|---|---|---|
| Real identification of a lesson in the nearest-neighbour memory | `27.TranslationDomain/TranslationUnitContracts.cs:221` (memory cell), `:235` (write entry), `:282` (search return); executor snapshot `27.TranslationDomain/TranslationCheckpointContracts.cs:106` | There is no identification of a lesson in the neighbour memory at all: the cell holds only the pair «source and target», the write entry does not accept an identification, the search return does not give it out, the executor snapshot does not store it. Therefore the receipt field that the card calls the identification of the selected lesson **cannot** be filled honestly today. In the current task its place is taken by the address of the selected **record**, derived from its own saved source at the moment of selection; this is not a lesson number and does not prove the uniqueness of the lesson, because two different lessons with the same source text will give one address. Real identification requires a field in the memory tuple, in the write entry and in the search return — that is, **a change of the schema of the saved state and of the positional form of the existing record**. This is not a minimal transfer and puts former saved states at risk, therefore it is taken out as a separate work |
| Switching the test bench of the search experiment to the real event producer and counter | `experiments-v2/RP01-MICRO/P6601/Program.cs` (a guess that the search was reached, made from the final identification of the adapter) and, in the same place, the line that adds the expected number instead of the physical calls; the same places in the neighbouring test benches P62, P63, P64, P65, P117 and `P6501/Program.cs` | The event producer and the counting wrapper are placed at the real host in `27.TranslationDomain`, and this is the current task. But the experiment test bench itself lies in the directory of experiment test benches, which a direct instruction of the owner forbids to the executor, therefore switching the test bench to the new sources is impossible in this task. The card allows this: it speaks of a **future** event producer and of counting **for a future measurement**. Until the switch happens, the test bench continues to derive the search-reached flag from the final answer, that is, to guess; the numbers it recorded remain facts accepted by the owner and are not re-measured |

**The limits of these two rows.** The first row is proven by reading the code at the four
named places. The second is a boundary of scope, not a product defect: the ban on
experiment test benches was set by the owner, and the work waits for the owner's separate word. Neither
of the two works has been started. The addition was made only by an insertion at the end of the file.

## Finding of 23 November 2026: a filter by full name silently does not find a third of the checks

Found twice in one day by two different executors, the second time
by the instrument that reconciles what was requested with what was executed, and this is the only thing that caught it.

| Work | Exact file and place | What the instruments established |
|---|---|---|
| A run filter by full name with a namespace prefix silently drops checks declared without a namespace, and the runner reports success | the `Tests` directory: **189 files of 543** in its root contain no namespace declaration; the example on which the trap fired is `Tests/AdamWOptimizerStateRecoveryTests.cs` | The full name of a check in such a file **does not have** the prefix `LlmFromScratch.Tests`, therefore a filter composed with this prefix matches not a single name in it. The runner meanwhile does not count such a name as skipped: it executes only the matched ones and outputs success with exit code 0. Measured case: the filter asked for 8 names, 3 were executed, the runner reported «passed 3 of 3», exit code 0. Without reconciling the number of requested names with the number of executed ones, the executor would have claimed a preservation that it had not run. This is a trap of the measuring instrument, not a product defect, and it is dangerous precisely because it looks like success |

**What follows from this for work orders.** The requirement
«count the coverage with two instruments, one's own parse of the names in the results file and the runner's counters, and the number of requested names must match the number of executed ones»
stops being
over-insurance: without it the green colour of the preservation control means nothing.
A separate work, if the owner wants to assign it: bring the declarations of
namespaces in the checks directory to one form, or compose filters by the
short class name with the method instead of the full name. Neither has been started.

**The limits of this row.** The number 189 of 543 was measured by searching for files without a namespace
declaration line in the root of the checks directory; nested subdirectories are not part of
this count. What exactly will break for each of the 189 files was not
checked: one measured case and the mechanism common to all are proven.
The addition was made only by an insertion at the end of the file.

## Two findings of 23 November 2026 during the coverage of restoring a damaged memory

| Work | Exact file and place | What the instruments established |
|---|---|---|
| The working binary donor does not match the one declared in the card | the working `after-sft.bin` of the restoration experiment; the declared values are in the entries section of the card `59-collision-repair-transfer.md`; the intact copy is an object of the local large-file store `.git/lfs/objects/30/82/3082a9c8c9ecad597986205e78e26ff91fd6c5f93c1d8068ba08e262058ac889` | Declared: 47 899 519 bytes with a fingerprint starting with `3082a9c8`; the actual working file is **47 899 153 bytes**, its fingerprint starts with `2677581f`, the difference is **366 bytes**. The large-file store object is intact: its size and fingerprint equal the declared ones. The setup file `correction-collision.json` meanwhile matched fully: 1 135 bytes and fingerprint `fcf2e07a…ff1992`. The cause of the substitution was already established by the provenance record: the commit «local bin files» of 2 November 2026 replaced **6 240 binary files**. The current restoration check does not load the weights, therefore its result is not affected by the substitution. **But any future work that loads these weights must take the bytes from the store object, not from the working file**, or first restore the working file. The fitness of the present bytes of the working donor has not been measured |
| Six contract cases of the restoration card remained unimplemented | `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/59-collision-repair-transfer.md`, the section of addressed checks (not the entries section) | The work order of 23 November gave the executor items 1–4 of the entries section, and they are closed. Six cases from another section of the same card — stage budget, unfinished receipt, comparison of receipts without a model — were **not part of** the work order and were not done. So the card is closed **partly**: its training check of restoration exists, while the contract cases wait for a separate work order. Narrowing the scope is the architect's decision, and it is named here so that the card is not considered closed as a whole |

**The limits of these two rows.** The first was measured by the sizes and fingerprints of three files; the cause of the substitution was taken from the existing provenance record and was not established anew. The second is a boundary of the work order's scope, not a defect: the six cases themselves were not assessed for necessity. Neither of the two works has been started. The addition was made only by an insertion at the end of the file.

## The fifth of the five training checks of the audit queue is NOT assigned by its card

Four of the five missed training checks of the audit queue were closed and
published on 23 November 2026. The fifth cannot be closed, and the reason lies not in
difficulty but in assignment.

| Work | Exact file and place | What reading the card established |
|---|---|---|
| Training check of a numerical projection with a checkable error | card `codex-130-p110-numeric-projection-disposition-2026-11-02.md`, the section of the current transfer entry of 3 November 2026; the product place is the prediction in the trial neural network of the experiment test bench | The card itself limits its current order, verbatim: «**The present order is a correction of the documentation; the execution of a product repair requires its own direct assignment**». And separately: «A new check with a model is admissible only in an assigned runtime slice with a finite budget; **the current edit of documents does not permit it**». Therefore the training check of this row is **not assigned** by its card, and building it now would mean replacing the approved card with a task derived from the architect's own conclusion. The architect did not do this and did not write out an assignment for itself |

**What the card already says about the future check, so that it is not searched for again.**
Good example: finite values pass an **independent** calculation within the source
tolerance, and non-numeric values and a wrong type are rejected **before** the comparison.
Bad example: the tolerance or the expectation is taken from the very receipt that
is being checked; the common scalar matched although the output was wrong. Required: units, formula,
precision and price, and a pure calculation is **not** called a measurement of the speed of the whole
training.

**A recorded data defect that the future check must take into account.** A false
admission of a non-numeric value has already been reproduced by analysis R03 of plan 135. The file
of the saved scalar comparison holds the full outputs of the two arms and of the oracle, but of the
tolerances only the declared minimum and maximum: the per-coordinate vector
of tolerances and the full second weight matrix are **not** there. Therefore the future setup
must not read a non-existent field, substitute the maximum for all the
per-coordinate tolerances or restore the weights from a fingerprint.

**What is needed from the owner.** One direct assignment: permit an execution slice with
a finite budget for this training check. Without it the work remains
unassigned, not forgotten. The architect does not make the decision for the owner: the card
itself leaves it to a direct assignment.

**The limits of this row.** Established by reading the card as a whole (120 lines) and its
section of the current entry. The product code for this row was neither read nor changed,
the check was not written, and the numbers of former experiments were not re-measured. The work has not been started.
The addition was made only by an insertion at the end of the file.

## Two findings of 24 November 2026, found while running the card on whole characters and the card on the admission to changing weights

Both were found by the architect during the personal acceptance of two cards; neither had been
reported before. The addition was made only by an insertion at the end of the file; no cell
above was overwritten.

### Finding one. A check writes a non-deterministic number into a tracked file that is closed to comparison

**Where.** The check of preparing the snapshot of the subword tokenizer
(`Tests/ExperimentFixes/Q26TokenizerSnapshotPrepareTests.cs`, around line 170)
writes the measured number of allocated memory into the evidence file
`artifacts/fbe/FIX-TS/q26-snapshot-console.txt`.

**What was observed.** During one shift the number took four values: in
the published head 226192, then 206816, then 304912, then 222608. That
is, the value depends on the run, not on the code.

**Why this is a defect, not noise.** The path is marked in the repository attributes as
binary (no text and no comparison), therefore the usual comparison gates
**do not examine** it. Every commit on this branch carries an extraneous
non-deterministic edit that no check sees, and the working tree
cannot be clean after any run.

**What to do.** The measured number must not get into a tracked file: either
write it to a run path outside tracking, or put it into the evidence of
the concrete run, and leave in the tracked file only what does not depend on the
run.

**How to prove it.** Two consecutive runs do not change a single
tracked file; the working tree after a run is clean.

**The limits.** The numbers were observed personally in the file and in the index. The product code of this
check was not changed; the work has not been started.

### Finding two. The run of checks adds weight artifacts to the tracked tree without limit

**Where.** The run of the preference-trainer checks creates directories with random
names under the directory of engineering checks
(`training-artifacts/engineering-checks/dpo-zero-weight-exclusion-20261102/`), and
each of them holds a binary weight-policy file and a step record.

**Numbers as of 24 November 2026.** In this one dated folder there are 54 files; under
the directory of engineering checks 741 files are already tracked; the run of one card
added two new directories.

**The verdict on the ignore rule, checked by the text of the pattern, not by the return**
**code.** The winning pattern is a negating one (`!/training-artifacts/**`, line
37 of the ignore-rules file); it begins with an exclamation mark, so
the path is **NOT ignored** and enters the commit when «everything» is collected. The owner's law on
not ignoring the training-artifacts directory must not be broken, and this finding does
not propose breaking it.

**Why this is a defect.** This is not an overwrite of one value but an unlimited growth of the
repository: every run adds new files forever.

**The decision is given by the owner's law itself, verbatim.** If a future runtime-only file is
unsafe to version, it must not be placed under the training-artifacts
directory; choosing a different path for the run is a separate product task. That
is, the outputs of engineering checks with random names are moved to a run path,
and the non-ignore rule stays untouched.

**How to prove it.** After two runs no new tracked files appear under the
training-artifacts directory.

**What this work does NOT solve, and why.** The fate of the 741 files already tracked: these are
published bytes, and deleting them remains a direct decision of the owner. The work
closes only further growth.

**The limits.** The numbers were obtained by counting over the tree, and the ignore verdict by reading
the text of the winning pattern. The product code was not changed; the work has not been started.

## Two more findings of 24 November 2026, revealed during the acceptance of a documentation edit

An addition at the end of the file; no cell above was overwritten.

### Finding three. A comment block in the trainer contradicts itself after the admission card

**Where.** `11.DPO/DpoTrainer.cs`, lines 2228–2234, one comment block above one condition.

**What was observed.** Lines 2228–2231 state in English that the former path without
a declared owner is kept whole and that with an empty declaration the condition is false. Lines
2232–2234, directly below them, state the opposite in Russian: the condition narrowed to the presence of the
capability itself, and the former check of a non-empty declaration was exactly the door of the blanket right. Both
statements stand in one block above one and the same `if`.

**Why this is a defect, not style.** Under the project rule a comment is part of the product code, and
the rule requires a human explanation on every product line. A self-contradictory block
is worse than a missing one: the next reader will believe the first paragraph and build an edit on it. The former
paragraph meanwhile is not marked as history, although the card made it false.

**What to do.** Mark the former English paragraph as the state before 24 November 2026 in the same
way as it was done in the contract reference, or rewrite the block so that it says
one thing. Do not delete the former text: the rule says to append a note, not to replace text.

**How to prove it.** No two mutually exclusive statements remain in the block; the former text is in
place with a dated note.

**How this defect passed acceptance, said plainly.** The architect read the diff for the behavioural
correctness of the changed lines and treated the unchanged context lines as background. The edit flipped the
condition and thereby made the neighbouring comment false, but the check
«which neighbouring statements did my edit make false» was not part of reading the diff. This was found by the executor of the documentation edit, and
not by the architect. The method rule for the future: when an edit flips a condition, reread the whole
comment block around it for statements that the edit made false.

**The limits.** Observed by direct reading of the file line by line. The code was not changed; the work has not been started.

### Finding four. The consumers of the preference trainer were not run on the changed code

**Where.** The admission card changed `11.DPO/DpoTrainer.cs`. The preference trainer is referenced by
the projects of continuous training, capability training, the trainable router and the translation
domain; ten files of product code create it.

**Numbers as of 24 November 2026.** The card's runs covered five families of trainer checks (137
checks). An additional run of the neighbours covered three families (297 executed, 280 passed, 17
failed — none of the three new refusal codes among them, reconciled with the log). Meanwhile
36 check files reference capability training and 39 reference the trainable router; they were part of neither
run.

**Why this is a residual risk, not a defect.** A full run of the project was not ordered by the work order, following
the owner's direct instruction on minimal coverage and a fast transfer. Therefore a regression in the
uncovered consumers is proven in neither direction — it simply was not measured.
This is a named boundary of acceptance, not a hidden debt.

**What to do.** One narrow run over the check families that reference capability
training and the trainable router, on the already published code. Do not change the code.

**How to prove it.** The run numbers of these families at the published head and the list of failed checks with an
analysis: whether the three refusal codes of the admission card are among the causes.

**The limits.** The numbers were obtained by counting references over the tree and by reading the log of the additional
run. The run was not done; the work has not been started.

### Finding five. The work registry describes the state BEFORE two already accepted cards

**Where.** `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md`,
work item «generation keeps a whole Unicode answer» (number Q10, row 218 of the registry):
the evidence column says «In TextGenerator an optional valid-Unicode mode is accepted». This is
the state before the card. The mode is enabled by default and published by the commit `92b40c0cca0`. The same
check must be done for the work item
«the admission to changing live weights stops being a name check» (number 117), accepted by the commit `aedc9261789`.

**Why this is a defect.** The project rule calls this a stale status carrier: after a work is closed,
the status and evidence columns of the row owner and of its consumers are swept in the same
acceptance step or marked as history with the current verdict nearby. Two live contradicting
records about one fact are a forbidden double live state. The next reader will see
«an optional mode is accepted» and may redo what is already done.

**What to do.** In both registry rows, mark the evidence column as the state before the date of
acceptance and name the current state with the publication fingerprint. Do not delete the former text.

**How to prove it.** In the registry, for each of the two rows, there are no two mutually exclusive live
statements; each names the acceptance date and the publication fingerprint.

**How this passed my acceptance, said plainly.** I performed the acceptance of the card against the product code,
the checks and the run evidence, but did not sweep the status carriers in the registry — although the rule requires
sweeping them in the same step. Missed twice, on both cards.

**The limits.** Observed by reading the registry line by line. The registry was not changed; the work has not been started.

## Two more findings of 24 November 2026, revealed during the check of the wiring that passes the verdict

An addition at the end of the file; no cell above was overwritten.

### Finding six. The verdict passing was published with a one-word message and an empty body

**Where.** The commit `3684c16620d` on the branch `codex/dpo-implementation`. The title of the publication is one
word, «latest»; the body is empty.

**What it changed.** The file of the translation training handoff (`27.TranslationDomain/TranslationDpoTrainingHandoff.cs`),
the checks of the training run and the translation evaluation (`Tests/TranslationDpoTrainEvaluateRunnerTests.cs`) and
the contract of checks — that is, the semantic wiring that passes the verdict on the final pair, not
cosmetics.

**Why this is a defect, not style.** The project rule explicitly forbids a generic publication message
for new work and separately requires a message body according to the human template: what is being done, why,
how much is done, what remains, which files are affected. The one word «latest» does not answer a single one
of these questions, and an empty body is a direct violation of the body requirement. The next reader of the history
cannot learn from the publication either what was changed or why.

**What to do.** Do not rewrite history. Append the missing explanation into the body of the **next**
permitted commit as a separate line of the form «Тело для 3684c16620d: …» ("Body for <hash>: …"), following the same human
template.

**How to prove it.** The body of the next permitted commit has the line «Тело для 3684c16620d: …» ("Body for <hash>: …") with
an explanation according to the template; the history is not overwritten.

**The limits.** Observed by reading the publication message and the list of files it changed. The history was not
changed; the work has not been started.

### Finding seven. The same verdict passing was published without a green gate

**Numbers at the published head of 24 November 2026.** The check family of the training run and the translation
evaluation: 72 executed, 42 passed, 30 failed (these 30 cases fall on 28 different checks).
The check family of the training acceptor itself is green: 36 of 36. The check project was built anew by a
forced rebuild, 0 errors.

**What the analysis of the 30 failures showed.** All 30 are explained by the already accepted contract on the verdict on the final
pair: the acceptor lawfully refuses a training row that has no verdict. Classes: 16 checks
expect success of the ordinary run and get a lawful refusal; 13 cases expect their own refusal
and get the refusal for the missing verdict before it; 1 check fails indirectly — the refusal comes
before the place where its probe stands. Real product breakages: zero. The analysis with the names of the checks,
the line numbers of the assertions and the observed values is saved as evidence
(`artifacts/fbe/DPO-PAIR-JUDGMENT/attempt-0002/baseline-30-failures-breakdown.md`).

**Why this is a publication defect.** The project rule requires a green gate of checks before
publishing a code slice. The commit `3684c16620d` published the passing wiring with 30 red ones in
the check family it directly affects, that is, the publication itself is not covered by a green gate.

**What to do.** A separate work: bring the fixtures of these scenarios to the already accepted contract on the
verdict on the final pair. Fitting expectations to a product defect is forbidden; here the contract has already been
accepted by the architect, and the scenario fixtures lag behind it, therefore this is bringing the fixtures to the
accepted contract, not fitting them to a defect. The work is split along the three named classes.

**How to prove it.** The numbers of the same check family at the head after the fixtures are brought into line, and the list of
the remaining failed checks with an analysis of the causes.

**This work is not part of the current slice** — the architect deferred it to a separate slice; in the current slice
not a single check and not a single line of product code was changed.

**The limits.** The numbers were obtained by a build and two runs of the named filters at the published
head; the analysis of the causes by reading the results file and the check files. The work has not been started.

### Finding eight. Of thirty failures, only one is mended from the harness; the other twenty-nine are a product gap

> **Note of 24 November 2026 (executor).** This work item mends nothing and does not start work.
> It records the mechanism that cancels the intention «bring all thirty fixtures to the accepted contract»
> and names the actual nature of the twenty-nine failures. No cell above
> was changed.

**What turned out.** Of the thirty failures of the check family of the training run and the translation evaluation, exactly one can lawfully be mended
from the harness — the check of transferring the teacher passport and the authorship of the sides
(`BuildRepositoryOwnedHandoff_PreservesTeacherGovernanceAndSideAuthorship`, declaration on line
2153 of the file `Tests/TranslationDpoTrainEvaluateRunnerTests.cs`, the failed success assertion is
line 2197). Only this check builds the training handoff itself: through a harness helper that can
carry the decision supplier into the ordinary builder from a saved set (lines 4163–4183 of the same
check file). The other twenty-nine failures go through the runner of training and translation evaluation,
and there the ordinary builder is called not by the scenario but by the runner itself, so the harness has nothing with which to pass the verdict
«with the same builder that the scenario uses».

**The mechanism that proves this** is a reading of the file
`27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs`:

| What was checked | What was observed |
|---|---|
| Mentions of the decision on the final pair in the whole runner file | zero: no supplier, no carrier field, no wiring |
| Four call sites of the ordinary training-row builders inside the runner — lines 651, 732, 767 and 3031 | none of the four calls passes the last argument with the decision supplier; everywhere the default value «empty» is in effect |
| The settings record of the ordinary training and evaluation run (declaration on line 15) | there is no field for the decision supplier |
| The settings record of the run of the snapshot life cycle (declaration on line 175) | there is no field for the decision supplier |

**The ground on which substituting the verdict from the harness on the runner path is explicitly forbidden.** In the
same check file, lines 158–162, directly above the green check about the refusal
(`Run_WithoutFinalPairJudgmentRefusesBeforeTrainingLeaseAndWritesNoReport`), stands a recorded
decision: «Accepted contract after commit 8994fe439dc:»
«the ordinary path of the runner does not train the final pair without an explicit decision about it.»
«The source of the decision on saved data is not assigned (card 132),»
«therefore the ordinary path must refuse, not train. The claim about real training of 12 pairs remains a named open debt:»
«substituting the verdict from the harness for the sake of a green colour is forbidden here.»

**The conclusion, plainly.** These twenty-nine failures are a product gap under a recorded decision, not a debt
in the check fixtures. The check family of the training run and the translation evaluation will not become green until
the source of the decision on the final pair on saved data is assigned (the card on assigning the source of the
decision, number 132). Refusal as product behaviour is already pinned and proven: the green check about
the refusal already exists in the project. Therefore the red twenty-nine guard nothing in addition, and
they are closed by assigning the decision source, not by editing the fixtures.

**How it was proven.** By reading the named files at the cited lines and by a run of the named filter
of the family after bringing the only mendable scenario into line: 72 executed, 43 passed, 29 failed (before
the edit: 42 passed, 30 failed). Evidence of the run and the build: the directory
`artifacts/fbe/DPO-PAIR-JUDGMENT/attempt-0003/`.

**The limits.** Observed by reading the product code and the check file and by runs of the named filter.
The product code was not changed, no field was added to the runner, and the fixtures of the twenty-nine failing
scenarios were not touched. This work item mends nothing and does not start work.
