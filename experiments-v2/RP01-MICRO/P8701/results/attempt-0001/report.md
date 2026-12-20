# Experiment 87: mixed targets are rejected before the first mutation

The domain: documentation of C#, the sign of the result of an integer difference.
The executor: the default model of the session. The checker: was not performed.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT: the update in arm A is a real one and is measured.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: the refusal on mixed targets comes before the first mutation.

The sources: the passport of the card (the version from the published head, the fingerprint
`2695466ad991415f1d5863f3434b9483fee3d586ddc5fd14036e3e82a5f7faf8`), the common
trained start `h64-rms-row/v1`, the preference training `11.DPO/DpoTrainer.cs`
(the fingerprint `a597ca52916fce736005f30bf55150c417e197ffeefa5c31e74f6e87976eed20`),
the raw data next to it: `preflight.json`, `before.json`, `arms.json`, `after.json`,
`metrics.json`, `status.json`, `run.log`.

## In a separate line: the pinned input was spoiled and restored

Before the run the preflight **stopped the experiment before a single call of the model**: the fingerprint
of the weights of the common trained start did not match the pinned one. The analysis showed that
nine files of thirteen in this frozen start had been overwritten by
a batch normalisation of the line endings during the session, and among them
**the binary file of the weights**, which lost exactly 2 bytes (320618 instead of 320620) and
ceased to match its own pointer in the storage of large files
(`8721dd57…`). The input was restored byte for byte by the owner of the frozen area;
the acceptance is the equality of the fingerprints and sizes with the published state over all
thirteen files.

The run was performed **on the restored input with confirmed fingerprints**, and
this is proved by the run itself: it recorded the fingerprints that it saw, and all
four matched the published ones: the weights `8721dd57…`, the bundle `5d790b1f…`,
the description of the material `0f20c602…`, the description of the vocabulary `65fbb593…`.

This is not noise. The pinning of the fingerprints of the sources before the first call of the model is
a working protection: in two attempts it worked twice and saved the budget twice.
An experiment of this family **without** such a comparison would silently train on spoiled weights, and
there would be nothing to notice this with: binary weights shorter by two bytes look like
ordinary weights.

## The main number and its limit

**Sensitive families of the state: 4 of 6**: the key parameters, the moments
of the optimiser, the counter of the steps of the optimiser, the published signature of the state.
This is proved by arm A: a real update went through there, and exactly these four
families shifted.

**Two families are vacuous by construction, their equality proves nothing.**
The reference is unchangeable: it is a separate frozen copy of the start. The generator
of randomness cannot shift, because at a zero dropout the forward pass
returns the input at once and **takes no randomness at all**
(`00.TensorCore/Layers/Dropout.cs:56-57`), and the snapshot of the generator at a zero
probability is a constant (`:35-36`).

An honest wording of the result: **the full equality of the state in arm B
is proved on four sensitive families of six; the equality of the two
others does not confirm the atomicity by itself.**

### A defect of the measuring instrument found before the publication of the result

The machine file `metrics.json` recorded "5 sensitive families" and included in
them the generator of randomness. **This is an error of the measuring instrument and not a finding.** The snapshot
of the generator calls the capture of the state with the number of the step, therefore in arm A, where the step
changed from 400 to 401, the fingerprint of the generator changed together with the number of the step,
not because the generator shifted.

The proof lies in the same raw data, no repeated run was needed:

| Check | Result |
|---|---|
| arm B, step 400 before and after | the fingerprint of the generator **matches** |
| the edge, step 400 before and after | the fingerprint of the generator **matches** |
| arm A, step 400 into 401 | the fingerprint "changed" |
| the snapshot of arm A before equals the snapshot of arm B before | **yes**, `613915f7fa69466b` |

The raw machine files are deliberately not rewritten: they honestly record what
the measuring instrument counted. Only the interpretation in this report is corrected. The right
mending of the measuring instrument, to count the fingerprint of the generator at a fixed number
of the step, is recorded as a row of the works and was not made in this slice.

## What is measured

| Indicator | Arm A (exact + exact) | Arm B (exact + former format) |
|---|---:|---:|
| Refusal | no | **yes** |
| Code of the refusal | — | `DPO_CONTINUATION_PROFILE_MISMATCH` |
| Permissions for a mutation: the constructor | 1 | 1 |
| Permissions for a mutation: **the step** | 1 | **0** |
| Reservations of a publication | 1 | **0** |
| Takings of the lock of the policy | 1 | **0** |
| Counter of the steps of the optimiser | 400 into **401** | 400 into **400** |
| Key parameters | changed | **equal byte for byte** |
| Moments of the optimiser, the 1st | 2.705560 into **3.373333** | 2.705560 into 2.705560 |
| Moments of the optimiser, the 2nd | 0.999999 into **1.044894** | 0.999999 into 0.999999 |
| Published signature | changed | **equal** |
| Reference | did not change | did not change |
| Updates of the optimiser | 1 | **0** |

### The phase reached by each row: the warning of the card was confirmed

| Arm | Row | Version of the material | Phase reached |
|---|---|---|---|
| A | exact 1 | `segmented-byte-BPE-v2` | the update is applied |
| A | exact 2 | `segmented-byte-BPE-v2` | the update is applied |
| B | exact 1 | `segmented-byte-BPE-v2` | the material is captured, the profile matched |
| B | **the carrier of the former format** | `legacy-full-sequence-mean-v1` | the material is captured, **the profile rejected it** |

The card warned: "a syntactically readable carrier by itself does not mean
a compatible objective". It was confirmed literally. The carrier of the former format
**passes** the check of the material (`11.DPO/Models/DpoExactPairMaterial.cs:107-111`:
the branch of the former format returns the snapshot as it is) and is rejected by **the next**
step, the capture of the profile of the execution (`11.DPO/DpoTrainer.cs:136`, then `:151`),
called inside the capture of the batch (`:1094`) during the eager check of the whole list
before the first mutation (`:778`).

### The distinction between "did not begin" and "rolled back"

Equal states give both outcomes, therefore an equality alone is not enough. Three
counters answer directly: in arm B there are **zero** permissions for a mutation in the phase of the step,
**zero** reservations of a publication, **zero** takings of the lock of the policy. The permission
in the phase of the constructor equals one in both arms, because the constructor
of the trainer takes it itself (`11.DPO/DpoTrainer.cs:529`); for this reason the counter is divided
by phases.

Zero reservations of a publication mean that no snapshot for a rollback was taken and the path
of a restoration did not begin. This is **a conclusion** from the construction of the entrance into the publication and
not a direct measurement of the snapshot: the snapshot has no separate hook. The two other
counters are product hooks of the observer of the publication
(`11.DPO/DpoTrainer.cs:3946-3947`) and not a guess.

## The edge, beyond the budget, by a separate count

The limit of the card of 4 presentations remained untouched for the arms A and B. The edge is
declared to be beyond the budget and is counted separately: 2 presentations, **0** calls
of the model, **0** forward and backward passes, **0** updates.

| What | Code of the refusal |
|---|---|
| Arm B (the carrier of the former format) | `DPO_CONTINUATION_PROFILE_MISMATCH` |
| The edge (the version of the target is not declared) | `DPO_EXACT_MATERIAL_INVALID` |

**The codes are different: the requirement of the card about a separate code of the refusal for the edge
is fulfilled.**

## The readings of the model

The generation by the product path: one new token, a zero temperature, without a selection
by the top and by the mass, the marker of the end is not checked, the gold is not passed
into the generation. Both conditional scores of the sides are taken from the logits of the same forward pass,
therefore no separate scoring passes were needed: 0 instead of the limit 16.

| Point | Right of 4 | Gap logP(gold) minus logP(error) by rows |
|---|---:|---|
| arm A, the common start | 2 | +1.8612 / −0.1984 / −0.4789 / +0.3862 |
| arm A, after the update | 2 | +1.8620 / −0.1972 / −0.4799 / +0.3873 |
| arm B, the common start | 2 | +1.8612 / −0.1984 / −0.4789 / +0.3862 |
| arm B, after the refusal | 2 | +1.8612 / −0.1984 / −0.4789 / +0.3862 |

The shift of the gaps from one real update in arm A: +0.000726, +0.001222,
−0.001090, +0.001124. **The level of the answer did not change: 2 of 4 at all the points.**
This is a measured outcome and not an absence of a training: one step at a rate of training of
1e-5 moves the gaps by thousandths, which is not enough to turn over
the chosen token. In arm B the readings match the common start to the last
digit: one more confirmation that the state is not touched.

## The budget

4 presentations of 4 allowed, 1 update of 2, 16 generations of one
token each, 16 prefill passes, 0 decoding passes, 0 scoring
passes. The edge beyond the budget is counted in a separate row.

## The gains and the deteriorations

The gain: the atomicity of the protected entrance on mixed targets is proved on four
sensitive families of the state, with the distinction between "did not begin" and
"rolled back", and a separate code of the refusal for the edge is confirmed. This is an integrity
of the admission and not a growth of the accuracy.

The deteriorations: the accuracy did not grow (2 of 4 before and after); the examination row E1
sank slightly by the gap (−0.001090). A defect of the own measuring instrument is found and
named. No independent check was performed.

## The limit of the conclusion and the candidate of a change

What is checked is the atomicity of **this** protected entrance and of the refusal on mixed targets on
this start, this model and these four rows. The success does not close late
errors of the scoring or of the checkpoints of other owners, does not mean a growth of
the accuracy and does not extend to other entrances of the trainer. The equality of the generator
of randomness and of the reference in arm B is vacuous. The conclusion "there was no snapshot for a rollback" is
a conclusion from the construction of the code and not a direct measurement.

The candidate of a transfer into the main code: absent. The invariant being checked is already
fulfilled by the production code; the experiment proposes no changes of the product.
The card in the working tree is outdated by 13 lines of the block of the audit; the measurement went by
the version from the published head, its fingerprint is stated above.

The report is made more exact: the number of sensitive families is corrected from 5 to 4, the defect
of the measuring instrument is named and a separate line about the spoiled and restored input is added;
the data and the experiment did not change.