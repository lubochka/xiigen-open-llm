# E-DPO-VALID-LENGTH: to compute only the non-empty tail of the exact DPO side

The domain: the documentation of code. The executor is the default model of the session; a checker was not involved.

**execution_status: COMPLETED.** The producer and the consumer went through with the code 0; the actual budget equals the assigned one; the consumer has zero common updates and common readings.

**learning_validity: VALID_FOR_NAMED_UNIT.** The common start is qualified (both rows false→true), the arms start from weights that are the same bit for bit, both lessons go through the real native chain of preferences, the active target positions in the arms match.

**hypothesis_status: SUPPORTED_IN_VALID_COMPARISON.** The tail of the filler is a pure price: its execution does not contribute to the training, and the taking off preserves the signal within a boundary set in advance.

| Passport | Value |
|---|---|
| Training unit | policy `rp01-csharp-small/v1`, adapters q/v, rank 8 |
| Common start | `h512-pad-segmented/v1`, 1000 lessons with a teacher, 40.2 min, qualified, step 1000 |
| Restoration | the weights and the generator are from the package; the optimiser of preferences is fresh, step 0 in both arms |
| Budget per arm | 2 updates, 8 training passes, 4 backward ones, 4 diagnostic readings, generations 0 |
| Factor | arm A: both sides on the aligned length; arm B: each side on its own |
| Raw data | `A/metrics.json`, `B/metrics.json`, `pair-summary.json`, `inputs.json`, the checkpoints of the arms |

## The preparation of the common start (paid separately, once)

| Row | NLL W0 | right W0 | rank W0 | NLL S0 | right S0 | rank S0 |
|---|---:|---:|---:|---:|---:|---:|
| PAD1 | 7,20918 | 0/33 | 294,2 | 0,000185 | 33/33 | 1 |
| PAD2 | 7,43995 | 0/69 | 316,7 | 0,000276 | 69/69 | 1 |

## What was changed

The only factor is the kind of the execution of an already checked side: in arm B the prefixes of the identifiers and of the target mask are built by the own length of the side. The carrier, the masks, the fingerprint, the admission and the profile of the execution do not change, the causal prefix is preserved. The difference of the copies of the trainer is two methods and two helpers; arm A is native byte for byte. The observer is the same in both arms.

| Pair | prompt | chosen | rejected | aligned | empty tail | targets chosen/rejected |
|---|---:|---:|---:|---:|---:|---:|
| PAD1 | 91 | 124 | 148 | 148 | 24 in chosen | 33 / 57 |
| PAD2 | 91 | 160 | 124 | 160 | 36 in rejected | 69 / 33 |

The surplus of the filler for the pair of arms is **60 positions** of the 616 executed in arm A.

## The negative control is passed

| Comparison | Result |
|---|---|
| Starting weights of the arms | matched, `578a29150153…` |
| Active targets at both steps | equal |
| Length of the full side (Lside=T) | B has the same as A: 148 at step 1, 160 at step 2 |

## What came out

| Step | Lengths A chosen/rejected | Lengths B | Loss A | Loss B | Margin A | Margin B |
|---|---|---|---:|---:|---:|---:|
| 1 (PAD1) | 148 / 148 | **124** / 148 | 5,8157034 | 5,8157063 | −4,404846 | −4,404848 |
| 2 (PAD2) | 160 / 160 | 160 / **124** | 5,563154e−13 | 5,563154e−13 | 28,492544 | 28,492544 |

| Axis of equivalence | Result |
|---|---|
| Loss, margin, the active logits | within the boundary at both steps |
| Norms of the gradients of the 16 bindings | the maximal relative divergence 2.0e−10 (step 1) and 5.1e−7 (step 2) |
| Final change of the weights from the start | L2 0.0038733904916 (A) and 0.0038733904915 (B); max \|Δ\| is the same, 1.69277e−05 |
| Bit-for-bit equality of the final weights | **no** |

| Training panel | PAD1 before→after | PAD2 before→after |
|---|---|---|
| Arm A | 0.000185 → 0.000185; 33/33 | 0.000276 → 0.000277; 69/69 |
| Arm B | 0.000185 → 0.000185; 33/33 | 0.000276 → 0.000277; 69/69 |

| Price | A | B | delta |
|---|---:|---:|---:|
| Time of the training, ms | 36 605 | 17 934 | −51.0% |
| Bytes allocated | 4 455 460 456 | 4 110 381 856 | −7.75% |
| Peak of the working set, bytes | 1 348 935 680 | 1 714 892 800 | +27.1% |

## The gains and the deteriorations

The gain: arm B executes 60 positions fewer (−9.7%) and allocates 7.75% less memory with the training signal preserved. The retention of both rows is the same: 33/33 and 69/69, the error did not change.

The deteriorations next to it: the final weights do not match bit for bit (a divergence in the tenth digit of the norm of the change); the peak of the working set of B is higher by 27%, one start; at step 1 loss diverges by 2.9e−6. The difference in time of −51% is disproportionate to the 9.7% of the positions taken off and is recorded as an observation without an established causality.

## The limit of the conclusion and the candidate of a change

One A/B, a fresh process per arm, a fixed order, without a warm-up and repetitions. Proved on this root, carrier and two pairs with different lengths of the sides: an execution by the own length of a side preserves the signal of the training within the set boundary and takes off superfluous positions. Not proved: a causal gain in time, the behaviour with equal lengths of the sides, with large batches, another number of updates and held-out examples. A free generation and an examination were not measured.

The candidate is in `candidate.md` next to it. The product code did not change, there were no new starts for the sake of the report.
