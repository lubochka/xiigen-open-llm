# Subject check of the final audit: experiments and the correction plan

Date: 12 November 2026. Checker: `/root/experiment_audit`. One limited review; the author's final documents were not changed. The model is inherited from the parent session. No new native runner, C# training or Save/Load were run.

## Scope and conclusion

Checked: the experimental claims of `codex-audit.md`, their doses and the table B01–B16; sections R03/R04/R09/R10 of `codex-repair-plan.md`; the fresh `codex-cross-check.py/json` and its two pinned sources. The numbers P48/P49/P52/P58 were compared with the audit's own v2 recomputation from 32 inputs. The check of the board table is limited to the consistency of status, evidence provenance and next action: none of the product and infrastructure rows was audited again.

**The numeric conclusions, the scope of the source-derived budget and the split of P58 by literal Source agree with v2.** One concrete clarification was needed in the computational order of the R09 formula, so that the proposed loss repair does not lose precision with a large common shift of the logits. The author corrected it during this review; the disposition is recorded below. The other reviewed sections do not contain a substantial contradiction to the checked experimental data.

## Checked slice of documents

The SHA256 values were recorded before the remark was handed to the author; the later correction of R09 forms a new slice and is not attributed to this record.

| File | SHA256 |
|---|---|
| `codex-audit.md` | `9be1012ba3a0663d822bf833df89b10a8aeec87a8482a5218bac2676527cf6ba` |
| `codex-repair-plan.md` | `a1519adcabdb0e3d936ff62db57385e7d0049278c21899c5fcac5301383ccb28` |
| `codex-cross-check.py` | `68c330642df28b8b9b0edfd2858f3ae7c2a64d9d9f657f4361a6b608982d9fc9` |
| `codex-cross-check.json` | `884ea43102367d6c7785144d7ed16eb696d5dd45bd1a43665de71b5f2acd3298` |
| `codex-post-admission-recomputed-v2.json` | `31eb50b2389b480d4e70a11b1979e1f8fe29bb66cfb619026daf5bbf5aee3fd3` |

## Confirmed in the named scope

- P48: 12/16 and 12/16, six different answers, three gains and three losses. An equal aggregate is not called the preservation of all outputs.
- P49: cold EXAM is distributed as 2 exact-pair /1 seen-input-new-target /1 unseen-input; warm+new as 4/0/0. The gain on `c-f3-p2` refers to an already presented new-TRAIN pair, not to an unknown input.
- P52: cold 0/4 and the independent constant ceiling2/4 are separated; the answers 4/4 of both arms and the address 1/4→3/4 are not mixed.
- P58: 1 corrected row and 7 other literal Source are separated without a claim about the absence of aliases, identical model keys and source-family overlap. The exact assimilation of e1 is not turned into an independent held-out result. The usefulness of the counterexample stays a separate axis.
- P58 261/104 and P52 36/28 are called conditional arithmetic of a fully successful single class selection. 16/2 are Fact declarations, not discovery, pass count, historical execution or the number of unique pairs. In R04, the actual ledger after execution is separated from the budget before execution.
- R03 is directed at the real outcome producer and the actual process exit. The changed guard is evaluated by an artificial fixture without additional training; the historical saved attempt is not rewritten. `sweepIsMonotoneRising` is correctly separated from a comparison of only the endpoints.
- R10 separates component guards and ordinary overhead, requires identical windows and the actual route, and does not take 27 proper phrases for an already executed native state. Wiki7 updates/4 active/14 zero epochs are called an inherited replay. The stop after the first complete zero epoch is not replaced by a hardcode of four active epochs.
- In the table B01–B16, the accepted A07 wiring is not reopened; B02/B07/B08/B10/B11 are not presented as a new native check. B03/B15/B16 agree with v2. The new check of the formula B04 and the source counterexample B14 are separated from native acceptance.

## Additional recomputation of P50 and loss

`codex-cross-check.py --core /workspace/scratch/103883e796f3/core --output /workspace/scratch/103883e796f3/experiment-audit/codex-cross-check-peer-recomputed.json` was executed again. Exit0; the output **matched byte for byte** the checked `codex-cross-check.json`. Git blobs checked:

- `experiments-v2/RP01-MICRO/P5001/attempt-0002/Program.cs`: `2e044e23aab485f7e653d6cd170573716ed8be45`.
- `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`: `ccef82f6577df962ac439d33971a78b9cd1e861f`.

The corresponding source branches of P50 were read: the guard at 759–762, the verdict at 769–786, the write and return0 at 953–967. For loss, forward/backward was read at 71–169, including the clipped loss at 104 and `p−y` at 107–108. The artificial 9 lessons instead of 8 are indeed admitted through the conversion of this verdict into VALID/SUPPORTED on guard failure; this is not a claim about a really executed ninth lesson. The Python double check of logits `[0,-20]` repeats clipped 16.11809565, stable 20.000000002, clipped derivative 0 and the consistent stable derivative of approximately −1; the native float network and all its blocks are not checked by this.

## Remark ER-FINAL-01: the computational order of R09

The reviewed R09 proposes `max(logits) + log(sum(exp(logits−max))) − logit_target`. As a real-valued formula this is correct. If it is executed left to right in the C# float used, adding the small log term to the large max loses this term before the subsequent subtraction.

A distinguishing example with the same target class 1: logits `[100000000,100000000]`. The correct CE equals ln2≈0.69314718. Sequential float32 rounding of the written order gives 0. The order `(max−logit_target) + log(sum(exp(logits−max)))` gives 0.6931471824645996.

An independent arithmetic control that was performed, without a C# run:

```python
import math, struct
f32 = lambda x: struct.unpack('f', struct.pack('f', x))[0]
m = f32(100000000.0)
log_sum = f32(math.log(f32(2.0)))
written_order = f32(f32(m + log_sum) - m)  # 0.0
reordered = f32(f32(m - m) + log_sum)      # 0.6931471824645996
```

**Addressed correction:** name a safe computational order with a preliminary `max−target`; add a common-shift control `[0,0]` and `[1e8,1e8]`, the same target, CE≈ln2 within a tolerance chosen in advance. The check `[0,-20]` stays a separate saturation control. This is not a new scientific dose and not a change of the target `p−y`; it is a clarification of the numeric execution of the already assigned repair. The author was notified. The other conclusions of this review do not depend on the removal of this remark.

**Disposition — resolved in the plan of 12 November 2026.** The author changed R09 to `(max−target)+log(sum(exp(logits−max)))`, explained the loss of the small addend and included `[1e8,1e8]→ln2` with invariance to a common shift. This changed fragment was read; the SHA256 of the plan file after the correction is `d77a0c5721d16eab65da437bdff0bce7d882380bb666d95bce4d2daa6d4510cc`. The target and the gradient are kept. No new product run or new acceptance of the implementation was performed. In the reviewed experimental scope, no unclosed remarks on the documents remain.
